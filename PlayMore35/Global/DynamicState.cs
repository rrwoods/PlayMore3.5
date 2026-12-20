using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Global {
    /// <summary>
    /// Immutable whole-cloth evaluation of PhysicalState against IRulesCatalog.
    /// </summary>
    internal sealed class DynamicState {
        private static readonly Dictionary<int, decimal> WeightFactors = new Dictionary<int, decimal> {
            [-4] = 0.1m, [-3] = 0.1m, [-2] = 0.1m, [-1] = 0.5m, [0] = 1, [1] = 2, [2] = 5, [3] = 8, [4] = 12
        };

        public Equipped EquippedItems { get; }
        public EffectPool Effects { get; }
        public decimal TotalWeight { get; }
        public decimal EquippedWeight { get; }
        public int NormalSizeCategory { get; }
        public CarryingCapacityStatus CarryingCapacity { get; }
        public IReadOnlyList<AttackRoutine> AllRoutines { get; }
        public IReadOnlyList<ToggleView> ControllableFlags { get; }
        public IReadOnlyList<ParamView> ControllableParameters { get; }

        private DynamicState(
            Equipped equippedItems,
            EffectPool effects,
            decimal totalWeight,
            decimal equippedWeight,
            int normalSizeCategory,
            CarryingCapacityStatus carryingCapacity,
            IReadOnlyList<AttackRoutine> allRoutines,
            IReadOnlyList<ToggleView> controllableFlags,
            IReadOnlyList<ParamView> controllableParameters) {
            EquippedItems = equippedItems;
            Effects = effects;
            TotalWeight = totalWeight;
            EquippedWeight = equippedWeight;
            NormalSizeCategory = normalSizeCategory;
            CarryingCapacity = carryingCapacity;
            AllRoutines = allRoutines;
            ControllableFlags = controllableFlags;
            ControllableParameters = controllableParameters;
        }

        public static DynamicState Derive(PhysicalState physical, IRulesCatalog catalog) {
            if (physical == null) throw new ArgumentNullException(nameof(physical));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            Character character = physical.Character;
            var effects = new EffectPool(character);
            effects.ReadJson(catalog.CoreRulesJson);
            effects.GenerateCharacterEffects();

            Race race = catalog.GetRace(character.race);
            effects.GenerateRaceEffects(race);
            int normalSizeCategory = race.SizeCategory;

            var classLevels = character.SummarizeClassLevels();
            foreach (var classAndLevel in classLevels) {
                CharacterClass @class = catalog.GetClass(classAndLevel.Key);
                effects.GenerateClassEffects(@class, classAndLevel.Value);
                for (int level = 0; level < classAndLevel.Value && level < @class.ClassFeatures.Count; level++) {
                    var classSlot = ProgressionSlotKey.Class(classAndLevel.Key, level + 1);
                    foreach (Effect feature in @class.ClassFeatures[level]) {
                        var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                            cf.Slot.Equals(classSlot) &&
                            string.Equals(cf.FeatureId, feature.Name, StringComparison.OrdinalIgnoreCase));
                        if (feature.Choices.Any() || (assignment != null && assignment.Choices.Count > 0)) {
                            var (_, choiceValues) = BuildClassFeatureChoices(character, catalog, classSlot, feature, assignment);
                            effects.AddEffect(choiceValues.Count > 0 ? feature.ApplyChoices(choiceValues.ToArray()) : feature);
                        } else {
                            effects.AddEffect(feature);
                        }
                    }
                    if (level < @class.Flags.Count) {
                        foreach (FlagDefinition flag in @class.Flags[level]) {
                            effects.AddFlag(flag);
                        }
                    }
                }
                effects.AddStats(@class.NewStats);
            }

            var equippedItems = HydrateEquipped(character, catalog);

            foreach (var fa in character.feats) {
                ProgressionSlotKey featSlot = fa.Slot;
                string featName = fa.Feat;
                if (string.IsNullOrWhiteSpace(featName)) continue;
                var featDef = catalog.GetFeat(featName);
                if (featDef == null) continue;

                var (choicesDict, featChoicesList) = BuildFeatChoices(character, catalog, fa, featDef);

                effects.GenerateFeatEffects(featDef, featChoicesList);

                if (featDef.ClassSkills.Any()) {
                    int acquisitionLevel = Math.Max(1, GetFeatSlotLevel(character, catalog, featSlot));
                    foreach (var template in featDef.ClassSkills) {
                        string skill = catalog.ResolveTemplate(template, choicesDict);
                        if (!string.IsNullOrEmpty(skill)) {
                            effects.GrantClassSkill(skill, acquisitionLevel);
                        }
                    }
                }
            }

            if (catalog.Subsystems != null) {
                var env = new SubsystemEnvironment(effects, equippedItems, character, catalog);
                foreach (var subDef in catalog.Subsystems.Values) {
                    var engine = new SubsystemEngine(subDef);
                    character.Subsystems.TryGetValue(subDef.Id, out var state);
                    if (engine.IsActive(state, env)) {
                        engine.ContributeEffects(state, effects, env, character.Timeline);
                    }
                }
            }

            foreach (var extName in character.externalEffects) {
                var ext = catalog.GetExternalEffect(extName);
                effects.GenerateExternalEffect(ext);
            }

            equippedItems.ContributeEffects(effects);

            equippedItems.UnequippedWeight = character.inventory.Values
                .Where(x => x.weighs)
                .Select(x => WeightAtLocation(x, catalog))
                .Sum();

            decimal totalWeight = equippedItems.TotalWeight();
            decimal equippedWeight = equippedItems.EquippedWeight();

            int lightLoad = effects.GetStatistic(LIGHT_LOAD, equippedItems).Value;
            int mediumLoad = effects.GetStatistic(MEDIUM_LOAD, equippedItems).Value;
            int heavyLoad = effects.GetStatistic(HEAVY_LOAD, equippedItems).Value;

            LoadCategory category;
            if (totalWeight > heavyLoad) {
                category = LoadCategory.Overloaded;
            } else if (totalWeight > mediumLoad) {
                category = LoadCategory.Heavy;
            } else if (totalWeight > lightLoad) {
                category = LoadCategory.Medium;
            } else {
                category = LoadCategory.Light;
            }

            bool isEncumberedByArmor = equippedItems.DonnedArmor != null
                && equippedItems.DonnedArmor.Type != Armor.WeightCategory.LIGHT;

            var carryingCapacity = new CarryingCapacityStatus(
                totalWeight,
                equippedWeight,
                lightLoad,
                mediumLoad,
                heavyLoad,
                category,
                isEncumberedByArmor);

            int sizeChange = effects.stats[SIZE_CATEGORY].GetValue(effects, equippedItems).value - normalSizeCategory;
            var allRoutines = AttackRoutineEvaluator.EvaluateRoutines(effects, equippedItems, sizeChange).AsReadOnly();

            var controllableFlags = effects.controllableFlags.Values
                .Select(f => new ToggleView(
                    f.Name,
                    f.Category,
                    f.Description != null ? f.Description.FillStatValues(effects, equippedItems) : "",
                    f.On,
                    f.Show.On(effects, equippedItems),
                    f.Resource))
                .ToList()
                .AsReadOnly();

            var controllableParameters = effects.controllableParameters.Values
                .Select(p => new ParamView(
                    p.Name,
                    p.Category,
                    p.Description,
                    p.Value))
                .ToList()
                .AsReadOnly();

            return new DynamicState(
                equippedItems,
                effects,
                totalWeight,
                equippedWeight,
                normalSizeCategory,
                carryingCapacity,
                allRoutines,
                controllableFlags,
                controllableParameters);
        }

        internal static Equipped HydrateEquipped(Character character, IRulesCatalog catalog) {
            var equipped = new Equipped();
            if (character.equipped.PrimaryHandWeapon != null) {
                equipped.PrimaryHandWeapon = WeaponFromChoice(character.equipped.PrimaryHandWeapon, catalog);
            }
            if (character.equipped.OffHandWeapon != null) {
                equipped.OffHandWeapon = WeaponFromChoice(character.equipped.OffHandWeapon, catalog);
            }
            if (character.equipped.DonnedArmor != null) {
                equipped.DonnedArmor = ArmorFromChoice(character.equipped.DonnedArmor, catalog);
            }
            if (character.equipped.OffHandShield != null) {
                equipped.OffHandShield = ShieldFromChoice(character.equipped.OffHandShield, catalog);
            }
            foreach (var itemRef in character.equipped.SlottedItems) {
                Item item = catalog.GetItem(itemRef.Value);
                equipped.SlottedItems[itemRef.Key] = item;
            }
            foreach (string itemName in character.equipped.SlotlessItems) {
                Item item = catalog.GetItem(itemName);
                equipped.SlotlessItems.Add(item);
            }
            return equipped;
        }

        internal static Weapon? WeaponFromChoice(WeaponChoice? choice, IRulesCatalog catalog) {
            if (choice == null) return null;
            if (!catalog.TryGetWeapon(choice.Name, out var baseWeapon)) {
                throw new KeyNotFoundException($"Saved character references nonexistent weapon '{choice.Name}'.");
            }
            Weapon weapon = new Weapon(baseWeapon) {
                SizeCategory = choice.SizeCategory,
            };
            weapon.Weight *= WeightFactors[weapon.SizeCategory];

            foreach (string property in choice.MeleeProperties) {
                if (!catalog.TryGetWeaponProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent weapon property '{property}'.");
                }
                weapon.Melee?.atk.Properties.Add(prop);
            }
            foreach (string property in choice.SecondHeadProperties) {
                if (!catalog.TryGetWeaponProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent weapon property '{property}'.");
                }
                weapon.SecondHead?.atk.Properties.Add(prop);
            }
            foreach (string property in choice.ThrownProperties) {
                if (!catalog.TryGetWeaponProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent weapon property '{property}'.");
                }
                weapon.Thrown.Properties.Add(prop);
            }
            foreach (string property in choice.ProjectileProperties) {
                if (!catalog.TryGetWeaponProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent weapon property '{property}'.");
                }
                weapon.Projectile?.atk.Properties.Add(prop);
            }

            return weapon;
        }

        internal static Armor? ArmorFromChoice(ArmorChoice? choice, IRulesCatalog catalog) {
            if (choice == null) return null;
            if (!catalog.TryGetArmor(choice.Name, out var baseArmor)) {
                throw new KeyNotFoundException($"Saved character references nonexistent armor '{choice.Name}'.");
            }
            Armor armor = new Armor(baseArmor) {
                SizeCategory = choice.SizeCategory
            };
            armor.Weight *= WeightFactors[armor.SizeCategory];

            foreach (string property in choice.ArmorProperties) {
                if (!catalog.TryGetArmorProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent armor property '{property}'.");
                }
                armor.Properties.Add(prop);
            }
            if (choice.Spiked) {
                var spikes = catalog.GetWeapon("armor spikes");
                armor.ArmorSpikes = new AttackMode(spikes.Melee?.atk);
                foreach (string property in choice.MeleeProperties) {
                    if (!catalog.TryGetWeaponProperty(property, out var prop)) {
                        throw new KeyNotFoundException($"Saved character references nonexistent weapon property '{property}'.");
                    }
                    armor.ArmorSpikes.Properties.Add(prop);
                }
            }
            return armor;
        }

        internal static Shield? ShieldFromChoice(ArmorChoice? choice, IRulesCatalog catalog) {
            if (choice == null) return null;
            if (!catalog.TryGetShield(choice.Name, out var baseShield)) {
                throw new KeyNotFoundException($"Saved character references nonexistent shield '{choice.Name}'.");
            }
            Shield shield = new Shield(baseShield) {
                SizeCategory = choice.SizeCategory
            };
            shield.Weight *= WeightFactors[shield.SizeCategory];

            foreach (string property in choice.ArmorProperties) {
                if (!catalog.TryGetArmorProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent armor property '{property}'.");
                }
                shield.Properties.Add(prop);
            }
            shield.Spiked = choice.Spiked;
            foreach (string property in choice.MeleeProperties) {
                if (!catalog.TryGetWeaponProperty(property, out var prop)) {
                    throw new KeyNotFoundException($"Saved character references nonexistent weapon property '{property}'.");
                }
                shield.ShieldBash.Properties.Add(prop);
            }
            return shield;
        }

        internal static decimal WeightAtLocation(InventoryLocation location, IRulesCatalog catalog) {
            return
                location.weapons.Select(x => WeaponFromChoice(x, catalog)?.Weight ?? 0).Sum() +
                location.armor.Select(x => ArmorFromChoice(x, catalog)?.Weight ?? 0).Sum() +
                location.shields.Select(x => ShieldFromChoice(x, catalog)?.Weight ?? 0).Sum() +
                location.items.Select(x => {
                    if (!catalog.TryGetItem(x.Key, out var item)) {
                        throw new KeyNotFoundException($"Saved character references nonexistent item '{x.Key}'.");
                    }
                    return item.Weight * x.Value;
                }).Sum();
        }

        internal static SortedDictionary<int, List<ProgressionSlotKey>> GetFeatSlots(Character character, IRulesCatalog catalog) {
            int level = character.classLevels.Count;
            var feats = new SortedDictionary<int, List<ProgressionSlotKey>>();
            var race = catalog.GetRace(character.race);
            foreach (var feat in race.BonusFeats) {
                if (feat.Value <= level) {
                    AddFeatSlot(feats, ProgressionSlotKey.Race(character.race, feat.Value), feat.Value);
                }
            }
            if (catalog.CoreFeatSlots != null) {
                foreach (var feat in catalog.CoreFeatSlots) {
                    if (feat.Value <= level) {
                        AddFeatSlot(feats, ProgressionSlotKey.Advancement(feat.Value), feat.Value);
                    }
                }
            }
            List<(string, int)> classLevels = character.DetailClassLevels();
            for (int levelIndex = 0; levelIndex < character.classLevels.Count; levelIndex++) {
                (string @class, int classLevel) = classLevels[levelIndex];
                var classDef = catalog.GetClass(@class);
                foreach (var feat in classDef.BonusFeats) {
                    if (feat.Value == classLevel) {
                        AddFeatSlot(feats, ProgressionSlotKey.Class(@class, classLevel), levelIndex + 1);
                    }
                }
            }
            return feats;
        }

        private static void AddFeatSlot(SortedDictionary<int, List<ProgressionSlotKey>> feats, ProgressionSlotKey slotKey, int level) {
            if (feats.TryGetValue(level, out var list)) {
                list.Add(slotKey);
            } else {
                feats[level] = new List<ProgressionSlotKey> { slotKey };
            }
        }

        internal static int GetFeatSlotLevel(Character character, IRulesCatalog catalog, ProgressionSlotKey slot) {
            if (slot == null) return 0;
            foreach (var levelEntry in GetFeatSlots(character, catalog)) {
                if (levelEntry.Value.Contains(slot)) {
                    return levelEntry.Key;
                }
            }
            if (slot.Kind == SlotKind.Class) {
                var detailed = character.DetailClassLevels();
                for (int i = 0; i < detailed.Count; i++) {
                    if (string.Equals(detailed[i].Item1, slot.Source, StringComparison.OrdinalIgnoreCase) &&
                        detailed[i].Item2 == slot.Level) {
                        return i + 1;
                    }
                }
            }
            return 0;
        }

        internal static object? ResolveChoiceValue(
            Character character,
            IRulesCatalog catalog,
            ProgressionSlotKey slot,
            ChoiceDescriptor descriptor,
            IReadOnlyDictionary<string, string>? savedChoices) {
            if (descriptor == null) return null;
            if (string.Equals(descriptor.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase)) {
                return ResolveClassChoice(character, catalog, slot, descriptor, savedChoices);
            }

            string? rawChoice = null;
            string choiceKey = descriptor.Id;
            if (savedChoices != null) {
                if (!string.IsNullOrEmpty(choiceKey) &&
                    savedChoices.TryGetValue(choiceKey, out var val) &&
                    !string.IsNullOrWhiteSpace(val)) {
                    rawChoice = val;
                } else if (savedChoices.TryGetValue("", out var defaultChoice) &&
                           !string.IsNullOrWhiteSpace(defaultChoice)) {
                    rawChoice = defaultChoice;
                }
            }
            if (string.IsNullOrEmpty(rawChoice) && !string.IsNullOrEmpty(descriptor.Fallback)) {
                rawChoice = descriptor.Fallback;
            }

            if (string.IsNullOrEmpty(rawChoice)) return null;

            if (string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase) && catalog.Subsystems != null) {
                foreach (var subDef in catalog.Subsystems.Values) {
                    if (subDef.Elements.TryGetValue(rawChoice!, out var elem)) {
                        return elem;
                    }
                }
            }

            return rawChoice;
        }

        internal static object? ResolveFeatChoice(Character character, IRulesCatalog catalog, ProgressionSlotKey slot, ChoiceDescriptor descriptor) {
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            return ResolveChoiceValue(character, catalog, slot, descriptor, assignment?.Choices);
        }

        internal static string ResolveClassChoice(
            Character character,
            IRulesCatalog catalog,
            ProgressionSlotKey slot,
            ChoiceDescriptor descriptor,
            IReadOnlyDictionary<string, string>? savedChoices = null) {
            if (descriptor == null) return "";
            int level = GetFeatSlotLevel(character, catalog, slot);
            var eligibleClasses = GetEligibleClassesAtLevel(character, catalog, level, descriptor.Filter);

            string choiceKey = descriptor.Id;
            var choices = savedChoices ?? character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot))?.Choices;
            if (choices != null && !string.IsNullOrEmpty(choiceKey) &&
                choices.TryGetValue(choiceKey, out var chosenClass) &&
                !string.IsNullOrWhiteSpace(chosenClass)) {
                var matched = eligibleClasses.FirstOrDefault(c => string.Equals(c, chosenClass, StringComparison.OrdinalIgnoreCase));
                if (matched != null) return matched;
                if (!string.IsNullOrEmpty(descriptor.Fallback) && string.Equals(chosenClass, descriptor.Fallback, StringComparison.OrdinalIgnoreCase)) {
                    return descriptor.Fallback!;
                }
                return chosenClass;
            }

            if (eligibleClasses.Count == 0) {
                return descriptor.Fallback ?? "";
            }
            return eligibleClasses[0];
        }

        internal static bool IsClassEligible(IRulesCatalog catalog, string className, string? filter) {
            if (string.IsNullOrEmpty(filter)) return true;
            if (catalog.TryGetClass(className, out var cls)) {
                if (cls.Tags != null && cls.Tags.Any(t => string.Equals(t, filter, StringComparison.OrdinalIgnoreCase))) {
                    return true;
                }
                if (cls.Subsystems != null && cls.Subsystems.ContainsKey(filter!)) {
                    return true;
                }
            }
            return string.Equals(className, filter, StringComparison.OrdinalIgnoreCase);
        }

        internal static IReadOnlyList<string> GetEligibleClassesAtLevel(Character character, IRulesCatalog catalog, int level, string? filter = null) {
            int cappedLevel = Math.Min(level, character.classLevels.Count);
            if (cappedLevel <= 0) return new List<string>().AsReadOnly();
            var candidateClasses = character.classLevels
                .Take(cappedLevel)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(filter)) {
                return candidateClasses.ToList().AsReadOnly();
            }

            return candidateClasses
                .Where(c => IsClassEligible(catalog, c, filter))
                .ToList()
                .AsReadOnly();
        }

        internal static int GetGrantMinimumPrerequisite(Character character, IRulesCatalog catalog, ProgressionSlotKey? grantSlot) {
            if (grantSlot == null) return 0;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(grantSlot));
            if (assignment == null || string.IsNullOrWhiteSpace(assignment.Feat)) return 0;
            var featDef = catalog.GetFeat(assignment.Feat);
            if (featDef?.Choices == null || featDef.Choices.Count == 0) return 0;
            return featDef.Choices.Where(c => c != null).Select(c => c.MinimumPrerequisiteCount).DefaultIfEmpty(0).Max();
        }

        internal static IReadOnlyList<ClassFeatureSlotDescriptor> GetClassFeatureSlots(Character character, IRulesCatalog catalog, int levelIndex) {
            if (character == null || catalog == null || levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                return Array.Empty<ClassFeatureSlotDescriptor>();
            }

            var detailed = character.DetailClassLevels();
            if (levelIndex >= detailed.Count) {
                return Array.Empty<ClassFeatureSlotDescriptor>();
            }

            (string className, int classLevel) = detailed[levelIndex];
            if (string.IsNullOrWhiteSpace(className) || !catalog.TryGetClass(className, out var cls)) {
                return Array.Empty<ClassFeatureSlotDescriptor>();
            }

            int idx = classLevel - 1;
            if (idx < 0 || idx >= cls.ClassFeatures.Count) {
                return Array.Empty<ClassFeatureSlotDescriptor>();
            }

            var slot = ProgressionSlotKey.Class(className, classLevel);
            var result = new List<ClassFeatureSlotDescriptor>();
            foreach (var feature in cls.ClassFeatures[idx]) {
                var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                    cf.Slot.Equals(slot) &&
                    string.Equals(cf.FeatureId, feature.Name, StringComparison.OrdinalIgnoreCase));
                if (feature.Choices.Any() || (assignment != null && assignment.Choices.Count > 0)) {
                    result.Add(new ClassFeatureSlotDescriptor(
                        slot,
                        className,
                        classLevel,
                        feature.Name,
                        feature.Choices.ToList().AsReadOnly(),
                        assignment?.Choices ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)));
                }
            }
            return result.AsReadOnly();
        }

        private static (Dictionary<string, object> ChoicesDict, List<string> ChoiceValues) BuildClassFeatureChoices(
            Character character,
            IRulesCatalog catalog,
            ProgressionSlotKey slot,
            Effect feature,
            ClassFeatureAssignment? assignment) {
            var choiceValues = new List<string>();
            var choicesDict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            if (assignment != null) {
                foreach (var kvp in assignment.Choices) {
                    choicesDict[kvp.Key] = kvp.Value;
                }
            }

            if (feature.Choices.Any()) {
                foreach (var ch in feature.Choices) {
                    object? val = ResolveChoiceValue(character, catalog, slot, ch, assignment?.Choices);
                    if (val != null) {
                        string strVal = val.ToString();
                        if (!string.IsNullOrEmpty(strVal)) {
                            choicesDict[ch.Id] = val;
                            choiceValues.Add(strVal);
                        }
                    }
                }
            } else if (assignment != null && assignment.Choices.Count > 0) {
                string singleChoice = assignment.Choices.Values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "";
                if (!string.IsNullOrWhiteSpace(singleChoice)) {
                    choiceValues.Add(singleChoice);
                    choicesDict[""] = singleChoice;
                }
            }

            return (choicesDict, choiceValues);
        }

        private static (Dictionary<string, object> ChoicesDict, List<string> FeatChoicesList) BuildFeatChoices(
            Character character,
            IRulesCatalog catalog,
            FeatAssignment fa,
            SubsystemElement featDef) {
            var featChoicesList = new List<string>();
            var choicesDict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in fa.Choices) {
                choicesDict[kvp.Key] = kvp.Value;
            }

            if (featDef.Choices.Any()) {
                foreach (var ch in featDef.Choices) {
                    object? val = ResolveFeatChoice(character, catalog, fa.Slot, ch);
                    if (val != null) {
                        string strVal = val.ToString();
                        if (!string.IsNullOrEmpty(strVal)) {
                            choicesDict[ch.Id] = val;
                            featChoicesList.Add(strVal);
                        }
                    }
                }
            } else {
                string? singleChoice = null;
                string choiceDesc = featDef.GetProperty<string>("choice", "");
                if (!string.IsNullOrEmpty(choiceDesc) && fa.Choices.TryGetValue(choiceDesc, out var namedChoice)) {
                    singleChoice = namedChoice;
                } else if (fa.Choices.TryGetValue("", out var emptyChoice)) {
                    singleChoice = emptyChoice;
                } else if (fa.Choices.Count == 1) {
                    singleChoice = fa.Choices.Values.First();
                }
                if (!string.IsNullOrWhiteSpace(singleChoice)) {
                    featChoicesList.Add(singleChoice);
                    choicesDict[""] = singleChoice;
                    if (!string.IsNullOrEmpty(choiceDesc)) {
                        choicesDict[choiceDesc] = singleChoice;
                    }
                }
            }

            return (choicesDict, featChoicesList);
        }

        internal static void ReconcileSubsystems(Character character, SubsystemEnvironment env, bool trimToCapacity = false) {
            IRulesCatalog catalog = env.Catalog;
            if (catalog.Subsystems == null) return;

            Equipped hydratedEquipped = env.EquippedItems ?? HydrateEquipped(character, catalog);
            var activeGrants = new List<(string Subsystem, string SlotGroup, string Element, string Source, ProgressionSlotKey GrantSlot, int MinimumPrerequisiteCount)>();

            foreach (var fa in character.feats) {
                ProgressionSlotKey featSlot = fa.Slot;
                string featName = fa.Feat;
                if (string.IsNullOrWhiteSpace(featName)) continue;
                var featDef = catalog.GetFeat(featName);
                if (featDef == null) continue;
                var (choicesDict, _) = BuildFeatChoices(character, catalog, fa, featDef);

                foreach (var passiveEffect in featDef.GetEffects("passive")) {
                    if (passiveEffect?.Slots == null) continue;
                    foreach (var slotGrant in passiveEffect.Slots) {
                        string subsystem = catalog.ResolveTemplate(slotGrant.Subsystem, choicesDict);
                        string slotGroup = catalog.ResolveTemplate(slotGrant.SlotGroup, choicesDict);
                        string element = catalog.ResolveTemplate(slotGrant.Element, choicesDict);
                        string source = catalog.ResolveTemplate(slotGrant.Source, choicesDict);

                        if (!string.IsNullOrEmpty(subsystem) &&
                            !string.IsNullOrEmpty(slotGroup) &&
                            !string.IsNullOrEmpty(element) &&
                            !string.IsNullOrEmpty(source)) {
                            int minPrereq = featDef.Choices
                                .Where(c => c != null && !string.IsNullOrEmpty(c.Id) &&
                                            slotGrant.Element != null &&
                                            slotGrant.Element.IndexOf("{" + c.Id + "}", StringComparison.OrdinalIgnoreCase) >= 0)
                                .Select(c => c.MinimumPrerequisiteCount)
                                .DefaultIfEmpty(0)
                                .Max();
                            if (minPrereq == 0 && featDef.Choices.Count > 0) {
                                minPrereq = featDef.Choices.Where(c => c != null).Select(c => c.MinimumPrerequisiteCount).DefaultIfEmpty(0).Max();
                            }
                            activeGrants.Add((subsystem, slotGroup, element, source, featSlot, minPrereq));
                        }
                    }
                }
            }

            foreach (var classAndLevel in character.SummarizeClassLevels()) {
                CharacterClass @class = catalog.GetClass(classAndLevel.Key);
                for (int level = 0; level < classAndLevel.Value && level < @class.ClassFeatures.Count; level++) {
                    var classSlot = ProgressionSlotKey.Class(classAndLevel.Key, level + 1);
                    foreach (Effect feature in @class.ClassFeatures[level]) {
                        if (feature.Slots == null || feature.Slots.Count == 0) continue;
                        var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                            cf.Slot.Equals(classSlot) &&
                            string.Equals(cf.FeatureId, feature.Name, StringComparison.OrdinalIgnoreCase));
                        var (choicesDict, _) = BuildClassFeatureChoices(character, catalog, classSlot, feature, assignment);
                        foreach (var slotGrant in feature.Slots) {
                            string subsystem = catalog.ResolveTemplate(slotGrant.Subsystem, choicesDict);
                            string slotGroup = catalog.ResolveTemplate(slotGrant.SlotGroup, choicesDict);
                            string element = catalog.ResolveTemplate(slotGrant.Element, choicesDict);
                            string source = catalog.ResolveTemplate(slotGrant.Source, choicesDict);
                            if (!string.IsNullOrEmpty(subsystem) &&
                                !string.IsNullOrEmpty(slotGroup) &&
                                !string.IsNullOrEmpty(element) &&
                                !string.IsNullOrEmpty(source)) {
                                int minPrereq = feature.Choices
                                    .Where(c => c != null)
                                    .Select(c => c.MinimumPrerequisiteCount)
                                    .DefaultIfEmpty(0)
                                    .Max();
                                activeGrants.Add((subsystem, slotGroup, element, source, classSlot, minPrereq));
                            }
                        }
                    }
                }
            }

            var activeSlottedItems = hydratedEquipped.DonnedArmor == null
                ? hydratedEquipped.SlottedItems.Values
                : hydratedEquipped.SlottedItems.Where(x => x.Key != Equipped.Slot.BODY).Select(x => x.Value);
            foreach (var item in activeSlottedItems.Concat(hydratedEquipped.SlotlessItems)) {
                if (item?.ItemEffect?.Slots != null) {
                    foreach (var slotGrant in item.ItemEffect.Slots) {
                        if (!string.IsNullOrEmpty(slotGrant.Subsystem) &&
                            !string.IsNullOrEmpty(slotGrant.SlotGroup) &&
                            !string.IsNullOrEmpty(slotGrant.Element)) {
                            var itemSlotKey = ProgressionSlotKey.Item(item.ItemEffect.Name);
                            activeGrants.Add((slotGrant.Subsystem, slotGrant.SlotGroup, slotGrant.Element, slotGrant.Source ?? "Item", itemSlotKey, 0));
                        }
                    }
                }
            }

            var detailedLevels = character.DetailClassLevels();
            var classLevelCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var (clsName, clsLvl) in detailedLevels) {
                if (!string.IsNullOrEmpty(clsName)) {
                    classLevelCounts[clsName] = clsLvl;
                }
            }

            foreach (var subDef in catalog.Subsystems.Values) {
                var engine = new SubsystemEngine(subDef);
                bool hadState = character.Subsystems.TryGetValue(engine.Id, out var state) && state != null;
                var engineGrants = activeGrants
                    .Where(g => string.Equals(g.Subsystem, engine.Id, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (!hadState && engineGrants.Count == 0 && !engine.IsActive(null, env)) {
                    continue;
                }

                state ??= new SubsystemState();
                engine.PruneOrphanedSwaps(state, classLevelCounts, env);

                var grantKeys = engineGrants
                    .Select(g => (g.SlotGroup, g.Source, g.GrantSlot))
                    .ToList();

                foreach (var (clsName, clsLvl) in detailedLevels) {
                    if (catalog.TryGetClass(clsName, out var clsDef) &&
                        clsDef.Subsystems != null &&
                        clsDef.Subsystems.TryGetValue(engine.Id, out var feature) &&
                        feature.Progression != null) {
                        var classKey = ProgressionSlotKey.Class(clsName, clsLvl);
                        foreach (var rule in feature.Progression) {
                            grantKeys.Add((rule.SlotGroup, clsName, classKey));
                        }
                    }
                }

                engine.PruneStaleGrantedSlots(state, grantKeys);

                foreach (var g in engineGrants) {
                    engine.GrantSlot(state, g.SlotGroup, g.Element, g.Source, g.GrantSlot, g.MinimumPrerequisiteCount, env);
                }

                if (trimToCapacity) {
                    engine.TrimSlotsToCapacity(state, env);
                }

                if (engine.IsActive(state, env) || hadState) {
                    character.Subsystems[engine.Id] = state;
                }
            }
        }
    }
}
