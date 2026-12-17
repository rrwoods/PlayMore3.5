using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Global {
    public class CharacterSession : ICharacterSession, ICharacterContext {
        private readonly Character character;
        private readonly IReadOnlyCharacter readOnlyCharacter;
        private readonly IRulesCatalog catalog;
        private EffectPool effects;
        private Equipped equippedItems;
        private readonly Dictionary<string, SubsystemEngine> _subsystems = new Dictionary<string, SubsystemEngine>(StringComparer.OrdinalIgnoreCase);
        private int normalSizeCategory;

        private readonly Dictionary<ProgressionSlotKey, FeatAssignment> rememberedFeats = new Dictionary<ProgressionSlotKey, FeatAssignment>();
        private readonly ConcurrentDictionary<(int level, bool includeEquipped, bool includeFeats), ICharacterSession> _levelSessionCache =
            new ConcurrentDictionary<(int level, bool includeEquipped, bool includeFeats), ICharacterSession>();
        private int _batchDepth;
        private bool _batchDirty;

        private sealed class BatchScope : IDisposable {
            private readonly CharacterSession _session;
            private bool _disposed;

            public BatchScope(CharacterSession session) {
                _session = session;
            }

            public void Dispose() {
                if (_disposed) return;
                _disposed = true;
                _session.EndBatch();
            }
        }

        public IReadOnlyCharacter Character => readOnlyCharacter;
        public Timeline Timeline => character.Timeline;
        public IRulesCatalog Catalog => catalog;
        public IEnumerable<SubsystemEngine> Subsystems => _subsystems.Values;

        public SubsystemEngine? GetSubsystem(string? id) {
            if (string.IsNullOrEmpty(id)) return null;
            return _subsystems.TryGetValue(id!, out var engine) ? engine : null;
        }

        public string CreatureType => effects.CreatureType;
        public IReadOnlyList<string> SubTypes => effects.SubTypes.AsReadOnly();
        public decimal TotalWeight => equippedItems.TotalWeight();
        public decimal EquippedWeight => equippedItems.EquippedWeight();

        public CarryingCapacityStatus GetCarryingCapacityStatus() {
            decimal totalLoad = TotalWeight;
            int lightLoad = GetStatistic(Constants.LIGHT_LOAD).Value;
            int mediumLoad = GetStatistic(Constants.MEDIUM_LOAD).Value;
            int heavyLoad = GetStatistic(Constants.HEAVY_LOAD).Value;

            LoadCategory category;
            if (totalLoad > heavyLoad) {
                category = LoadCategory.Overloaded;
            } else if (totalLoad > mediumLoad) {
                category = LoadCategory.Heavy;
            } else if (totalLoad > lightLoad) {
                category = LoadCategory.Medium;
            } else {
                category = LoadCategory.Light;
            }

            bool isEncumberedByArmor = equippedItems.DonnedArmor != null
                && equippedItems.DonnedArmor.Type != Armor.WeightCategory.LIGHT;

            return new CarryingCapacityStatus(
                totalLoad,
                EquippedWeight,
                lightLoad,
                mediumLoad,
                heavyLoad,
                category,
                isEncumberedByArmor);
        }

        // ICharacterContext explicit / collaborator implementation
        Character ICharacterContext.Character => character;
        EffectPool ICharacterContext.Effects => effects;
        Equipped ICharacterContext.EquippedItems => equippedItems;
        Timeline ICharacterContext.Timeline => Timeline;
        IRulesCatalog ICharacterContext.Catalog => catalog;

        SubsystemEngine? ICharacterContext.GetSubsystem(string? id) => GetSubsystem(id);
        IEnumerable<SubsystemEngine> ICharacterContext.Subsystems => Subsystems;
        int ICharacterContext.GetGrantMinimumPrerequisite(ProgressionSlotKey? grantSlot) => GetGrantMinimumPrerequisite(grantSlot);

        public int GetGrantMinimumPrerequisite(ProgressionSlotKey? grantSlot) {
            if (grantSlot == null) return 0;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(grantSlot));
            if (assignment == null || string.IsNullOrWhiteSpace(assignment.Feat)) return 0;
            var featDef = catalog.GetFeat(assignment.Feat);
            if (featDef?.Choices == null || featDef.Choices.Count == 0) return 0;
            return featDef.Choices.Where(c => c != null).Select(c => c.MinimumPrerequisiteCount).DefaultIfEmpty(0).Max();
        }

        public CharacterSession(Character character, IRulesCatalog catalog) {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.character = character ?? throw new ArgumentNullException(nameof(character));
            this.readOnlyCharacter = new ReadOnlyCharacter(this.character);

            this.character.Timeline.Context = this;

            equippedItems = new Equipped();
            effects = new EffectPool(this.character);

            if (this.catalog.Subsystems != null) {
                foreach (var subDef in this.catalog.Subsystems.Values) {
                    var engine = new SubsystemEngine(subDef, this);
                    _subsystems[subDef.Id] = engine;
                }
            }

            SyncCollectionInvariants();

            Recalculate();
        }

        private void SyncCollectionInvariants() {
            int levelCount = character.classLevels.Count;

            while (character.rolledHitDice.Count < levelCount) {
                character.rolledHitDice.Add(0);
            }
            if (character.rolledHitDice.Count > levelCount) {
                character.rolledHitDice.RemoveRange(levelCount, character.rolledHitDice.Count - levelCount);
            }

            foreach (var skill in character.skillRanks.Values) {
                while (skill.Count < levelCount) {
                    skill.Add(0);
                }
                if (skill.Count > levelCount) {
                    skill.RemoveRange(levelCount, skill.Count - levelCount);
                }
            }

            int bonusLanguageCount = GetBonusLanguageCount();
            while (character.bonusLanguages.Count < bonusLanguageCount) {
                character.bonusLanguages.Add("");
            }
            if (character.bonusLanguages.Count > bonusLanguageCount) {
                character.bonusLanguages.RemoveRange(bonusLanguageCount, character.bonusLanguages.Count - bonusLanguageCount);
            }
        }

        private void InvalidateLevelSnapshots() {
            _levelSessionCache.Clear();
        }

        public IDisposable BeginBatch() {
            _batchDepth++;
            return new BatchScope(this);
        }

        private void EndBatch() {
            if (_batchDepth <= 0) return;
            _batchDepth--;
            if (_batchDepth == 0 && _batchDirty) {
                _batchDirty = false;
                CommitMutationCore();
            }
        }

        private void CommitMutation() {
            character.Timeline.Context = this;
            SyncCollectionInvariants();
            if (_batchDepth > 0) {
                _batchDirty = true;
                return;
            }
            CommitMutationCore();
        }

        private void CommitMutationCore() {
            InvalidateLevelSnapshots();
            Recalculate();
        }

        public void SetIdentity(string name, string alignment, string gender, string race) {
            character.name = name ?? "";
            character.alignment = alignment ?? "";
            character.gender = gender ?? "";
            character.race = race ?? "";
            CommitMutation();
        }

        public void SetAssignedAbilityScore(string ability, int score) {
            if (string.IsNullOrWhiteSpace(ability)) throw new ArgumentException("Ability name cannot be null or empty.", nameof(ability));
            character.assignedAbilityScores[ability] = score;
            CommitMutation();
        }

        public void SetBonusLanguage(int index, string language) {
            if (index < 0 || index >= character.bonusLanguages.Count) {
                throw new ArgumentOutOfRangeException(nameof(index), $"Bonus language index {index} is out of range.");
            }
            character.bonusLanguages[index] = language ?? "";
            CommitMutation();
        }

        public void SetClassLevel(int levelIndex, string className) {
            if (levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            character.classLevels[levelIndex] = className ?? "";
            CommitMutation();
        }

        public void SetAbilityIncrement(int level, string ability) {
            if (level < 1 || level > character.classLevels.Count || !IsAbilityIncrementLevel(level)) {
                throw new ArgumentOutOfRangeException(nameof(level), $"Level {level} is not an eligible ability increment level.");
            }
            if (string.IsNullOrWhiteSpace(ability)) {
                character.abilityScoreIncrements.Remove(level);
            } else {
                character.abilityScoreIncrements[level] = ability;
            }
            CommitMutation();
        }

        public void SetRolledHp(int levelIndex, int roll) {
            if (levelIndex < 0 || levelIndex >= character.rolledHitDice.Count) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            if (roll < 0) {
                throw new ArgumentOutOfRangeException(nameof(roll), "Rolled HP cannot be negative.");
            }
            character.rolledHitDice[levelIndex] = roll;
            CommitMutation();
        }

        public void SetSkillRanks(string skill, int levelIndex, int ranks) {
            if (string.IsNullOrWhiteSpace(skill)) {
                throw new ArgumentException("Skill name cannot be null or empty.", nameof(skill));
            }
            if (levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            if (ranks < 0) {
                throw new ArgumentOutOfRangeException(nameof(ranks), "Skill ranks cannot be negative.");
            }
            if (!character.skillRanks.TryGetValue(skill, out var list)) {
                list = Enumerable.Repeat(0, character.classLevels.Count).ToList();
                character.skillRanks[skill] = list;
            }
            list[levelIndex] = ranks;
            CommitMutation();
        }

        public void AddXpSession(XpSessionEntry entry) {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            character.sessions.Add(entry);
            CommitMutation();
        }

        public void RemoveXpSession(XpSessionEntry entry) {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (character.sessions.Remove(entry)) {
                CommitMutation();
            }
        }

        public void AddGpTransaction(GpTransaction transaction) {
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));
            character.transactions.Add(transaction);
            CommitMutation();
        }

        public void RemoveGpTransaction(GpTransaction transaction) {
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));
            if (character.transactions.Remove(transaction)) {
                CommitMutation();
            }
        }

        public void RenameInventoryLocation(string oldName, string newName) {
            if (string.IsNullOrWhiteSpace(oldName)) throw new ArgumentException("Old location name cannot be null or empty.", nameof(oldName));
            if (string.IsNullOrWhiteSpace(newName)) throw new ArgumentException("New location name cannot be null or empty.", nameof(newName));
            if (string.Equals(oldName, newName, StringComparison.Ordinal)) return;
            if (!character.inventory.TryGetValue(oldName, out var location)) {
                throw new KeyNotFoundException($"Inventory location '{oldName}' does not exist.");
            }
            if (character.inventory.ContainsKey(newName)) {
                throw new InvalidOperationException($"Inventory location '{newName}' already exists.");
            }
            character.inventory.Remove(oldName);
            character.inventory[newName] = location;
            CommitMutation();
        }

        private static readonly Dictionary<int, decimal> weightFactors = new Dictionary<int, decimal> {
            [-4] = 0.1m, [-3] = 0.1m, [-2] = 0.1m, [-1] = 0.5m, [0] = 1, [1] = 2, [2] = 5, [3] = 8, [4] = 12
        };

        private Weapon? WeaponFromChoice(WeaponChoice? choice) {
            if (choice == null) return null;
            if (!catalog.TryGetWeapon(choice.Name, out var baseWeapon)) {
                throw new KeyNotFoundException($"Saved character references nonexistent weapon '{choice.Name}'.");
            }
            Weapon weapon = new Weapon(baseWeapon) {
                SizeCategory = choice.SizeCategory,
            };
            weapon.Weight *= weightFactors[weapon.SizeCategory];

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

        private Armor? ArmorFromChoice(ArmorChoice? choice) {
            if (choice == null) return null;
            if (!catalog.TryGetArmor(choice.Name, out var baseArmor)) {
                throw new KeyNotFoundException($"Saved character references nonexistent armor '{choice.Name}'.");
            }
            Armor armor = new Armor(baseArmor) {
                SizeCategory = choice.SizeCategory
            };
            armor.Weight *= weightFactors[armor.SizeCategory];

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

        private Shield? ShieldFromChoice(ArmorChoice? choice) {
            if (choice == null) return null;
            if (!catalog.TryGetShield(choice.Name, out var baseShield)) {
                throw new KeyNotFoundException($"Saved character references nonexistent shield '{choice.Name}'.");
            }
            Shield shield = new Shield(baseShield) {
                SizeCategory = choice.SizeCategory
            };
            shield.Weight *= weightFactors[shield.SizeCategory];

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

        public decimal WeightAtLocation(string location) {
            if (!character.inventory.ContainsKey(location)) {
                return 0;
            }
            return WeightAtLocation(character.inventory[location]);
        }

        private decimal WeightAtLocation(InventoryLocation location) {
            return
                location.weapons.Select(x => WeaponFromChoice(x)?.Weight ?? 0).Sum() +
                location.armor.Select(x => ArmorFromChoice(x)?.Weight ?? 0).Sum() +
                location.shields.Select(x => ShieldFromChoice(x)?.Weight ?? 0).Sum() +
                location.items.Select(x => {
                    if (!catalog.TryGetItem(x.Key, out var item)) {
                        throw new KeyNotFoundException($"Saved character references nonexistent item '{x.Key}'.");
                    }
                    return item.Weight * x.Value;
                }).Sum();
        }

        private void ComputeWeight() {
            equippedItems.UnequippedWeight = character.inventory.Values
                .Where(x => x.weighs)
                .Select(x => WeightAtLocation(x))
                .Sum();
        }

        public virtual void Recalculate() {
            equippedItems = equippedItems ?? new Equipped();
            effects = new EffectPool(character);
            effects.ReadJson(catalog.CoreRulesJson);
            effects.GenerateCharacterEffects();

            Race race = catalog.GetRace(character.race);
            effects.GenerateRaceEffects(race);
            normalSizeCategory = race.SizeCategory;

            var classLevels = character.SummarizeClassLevels();
            foreach (var classAndLevel in classLevels) {
                CharacterClass @class = catalog.GetClass(classAndLevel.Key);
                effects.GenerateClassEffects(@class, classAndLevel.Value);
                for (int level = 0; level < classAndLevel.Value && level < @class.ClassFeatures.Count; level++) {
                    foreach (Effect feature in @class.ClassFeatures[level]) {
                        effects.AddEffect(feature);
                    }
                    if (level < @class.Flags.Count) {
                        foreach (FlagDefinition flag in @class.Flags[level]) {
                            effects.AddFlag(flag);
                        }
                    }
                }
                effects.AddStats(@class.NewStats);
            }

            ReconcileFeats();

            equippedItems = new Equipped();

            if (character.equipped.PrimaryHandWeapon != null) {
                equippedItems.PrimaryHandWeapon = WeaponFromChoice(character.equipped.PrimaryHandWeapon);
            }
            if (character.equipped.OffHandWeapon != null) {
                equippedItems.OffHandWeapon = WeaponFromChoice(character.equipped.OffHandWeapon);
            }
            if (character.equipped.DonnedArmor != null) {
                equippedItems.DonnedArmor = ArmorFromChoice(character.equipped.DonnedArmor);
            }
            if (character.equipped.OffHandShield != null) {
                equippedItems.OffHandShield = ShieldFromChoice(character.equipped.OffHandShield);
            }

            foreach (var itemRef in character.equipped.SlottedItems) {
                Item item = catalog.GetItem(itemRef.Value);
                equippedItems.SlottedItems[itemRef.Key] = item;
            }
            foreach (string itemName in character.equipped.SlotlessItems) {
                Item item = catalog.GetItem(itemName);
                equippedItems.SlotlessItems.Add(item);
            }

            var activeGrants = new List<(string Subsystem, string SlotGroup, string Element, string Source, ProgressionSlotKey GrantSlot, int MinimumPrerequisiteCount)>();

            foreach (var fa in character.feats) {
                ProgressionSlotKey featSlot = fa.Slot;
                string featName = fa.Feat;
                if (string.IsNullOrWhiteSpace(featName)) continue;
                var featDef = catalog.GetFeat(featName);
                if (featDef == null) continue;
                var featChoicesList = new List<string>();
                var choicesDict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var kvp in fa.Choices) {
                    choicesDict[kvp.Key] = kvp.Value;
                }

                if (featDef.Choices.Any()) {
                    foreach (var ch in featDef.Choices) {
                        object? val = ResolveFeatChoice(featSlot, ch);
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

                effects.GenerateFeatEffects(
                    featDef,
                    featChoicesList
                );

                if (featDef.ClassSkills.Any()) {
                    int acquisitionLevel = Math.Max(1, GetFeatSlotLevel(featSlot));
                    foreach (var template in featDef.ClassSkills) {
                        string skill = catalog.ResolveTemplate(template, choicesDict);
                        if (!string.IsNullOrEmpty(skill)) {
                            effects.GrantClassSkill(skill, acquisitionLevel);
                        }
                    }
                }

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

            var activeSlottedItems = equippedItems.DonnedArmor == null
                ? equippedItems.SlottedItems.Values
                : equippedItems.SlottedItems.Where(x => x.Key != Equipped.Slot.BODY).Select(x => x.Value);
            foreach (var item in activeSlottedItems.Concat(equippedItems.SlotlessItems)) {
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

            foreach (var engine in _subsystems.Values) {
                if (character.Subsystems.TryGetValue(engine.Id, out var state) && state != null) {
                    engine.LoadState(state);
                }

                engine.PruneOrphanedSwaps(classLevelCounts);

                var engineGrants = activeGrants
                    .Where(g => string.Equals(g.Subsystem, engine.Id, StringComparison.OrdinalIgnoreCase))
                    .Select(g => (g.SlotGroup, g.Source, g.GrantSlot))
                    .ToList();

                foreach (var (clsName, clsLvl) in detailedLevels) {
                    if (catalog.TryGetClass(clsName, out var clsDef) &&
                        clsDef.Subsystems != null &&
                        clsDef.Subsystems.TryGetValue(engine.Id, out var feature) &&
                        feature.Progression != null) {
                        var classKey = ProgressionSlotKey.Class(clsName, clsLvl);
                        foreach (var rule in feature.Progression) {
                            engineGrants.Add((rule.SlotGroup, clsName, classKey));
                        }
                    }
                }

                engine.PruneStaleGrantedSlots(engineGrants);

                foreach (var g in activeGrants.Where(g => string.Equals(g.Subsystem, engine.Id, StringComparison.OrdinalIgnoreCase))) {
                    engine.GrantSlot(g.SlotGroup, g.Element, g.Source, g.GrantSlot, g.MinimumPrerequisiteCount);
                }

                if (engine.IsActive || character.Subsystems.ContainsKey(engine.Id)) {
                    character.Subsystems[engine.Id] = engine.ExportState();
                }
                if (engine.IsActive) {
                    engine.ContributeEffects(effects);
                }
            }

            character.externalEffects.ForEach(x => {
                var ext = catalog.GetExternalEffect(x);
                effects.GenerateExternalEffect(ext);
            });

            equippedItems.ContributeEffects(effects);

            ComputeWeight();
        }

        public Equipped.Slot SlotForItem(string itemName) {
            return catalog.TryGetItem(itemName, out var item) ? item.ItemSlot : Equipped.Slot.SLOTLESS;
        }

        public void CountWeight(string locationName, bool weighs) {
            if (character.inventory.ContainsKey(locationName)) {
                character.inventory[locationName].weighs = weighs;
                CommitMutation();
            }
        }

        private WeaponChoice? RemoveEquippedWeaponCore(bool primary) {
            WeaponChoice? removed = primary ? character.equipped.PrimaryHandWeapon : character.equipped.OffHandWeapon;
            if (primary) {
                character.equipped.PrimaryHandWeapon = null;
            } else {
                character.equipped.OffHandWeapon = null;
            }
            return removed;
        }

        private ArmorChoice? RemoveDonnedArmorCore() {
            ArmorChoice? removed = character.equipped.DonnedArmor;
            character.equipped.DonnedArmor = null;
            return removed;
        }

        private ArmorChoice? RemoveEquippedShieldCore() {
            ArmorChoice? removed = character.equipped.OffHandShield;
            character.equipped.OffHandShield = null;
            return removed;
        }

        public int RemoveItem(string from, string itemName, int quantity) {
            if (!character.inventory.ContainsKey(from) || !character.inventory[from].items.ContainsKey(itemName)) {
                return 0;
            }

            int maxQuantity = character.inventory[from].items[itemName];
            if (quantity >= maxQuantity) {
                quantity = maxQuantity;
                character.inventory[from].items.Remove(itemName);
            } else {
                character.inventory[from].items[itemName] -= quantity;
            }

            if (quantity > 0) {
                CommitMutation();
            }
            return quantity;
        }

        public void RemoveThing(string from, object thing) {
            if (!character.inventory.ContainsKey(from)) return;

            if (thing is WeaponChoice weapon) {
                if (character.inventory[from].weapons.Remove(weapon)) {
                    CommitMutation();
                }
            } else if (thing is ArmorChoice armor) {
                bool removed = armor.IsShield
                    ? character.inventory[from].shields.Remove(armor)
                    : character.inventory[from].armor.Remove(armor);
                if (removed) {
                    CommitMutation();
                }
            } else if (thing is string itemName) {
                RemoveItem(from, itemName, 1);
            }
        }

        public void AddLocation(string location) {
            if (string.IsNullOrWhiteSpace(location)) {
                throw new ArgumentException("Location name cannot be null or empty.", nameof(location));
            }
            if (character.inventory.ContainsKey(location)) {
                throw new InvalidOperationException($"Inventory location '{location}' already exists.");
            }
            character.inventory[location] = new InventoryLocation();
            CommitMutation();
        }

        public void RemoveLocation(string location) {
            if (character.inventory.Remove(location)) {
                CommitMutation();
            }
        }

        private void UnequipWeaponCore(string to, bool primary) {
            WeaponChoice? unequipped = RemoveEquippedWeaponCore(primary);
            if (unequipped != null) {
                character.inventory[to].weapons.Add(unequipped);
            }
        }

        public void UnequipWeapon(string to, bool primary) {
            if (string.IsNullOrEmpty(to) || !character.inventory.ContainsKey(to)) {
                return;
            }

            WeaponChoice? current = primary ? character.equipped.PrimaryHandWeapon : character.equipped.OffHandWeapon;
            if (current == null) {
                return;
            }

            UnequipWeaponCore(to, primary);
            CommitMutation();
        }

        private void UndonArmorCore(string to) {
            ArmorChoice? removed = RemoveDonnedArmorCore();
            if (removed != null) {
                character.inventory[to].armor.Add(removed);
            }
        }

        public void UndonArmor(string to) {
            if (string.IsNullOrEmpty(to) || !character.inventory.ContainsKey(to)) {
                return;
            }

            if (character.equipped.DonnedArmor == null) {
                return;
            }

            UndonArmorCore(to);
            CommitMutation();
        }

        private void UnequipShieldCore(string to) {
            ArmorChoice? removed = RemoveEquippedShieldCore();
            if (removed != null) {
                character.inventory[to].shields.Add(removed);
            }
        }

        public void UnequipShield(string to) {
            if (string.IsNullOrEmpty(to) || !character.inventory.ContainsKey(to)) {
                return;
            }

            if (character.equipped.OffHandShield == null) {
                return;
            }

            UnequipShieldCore(to);
            CommitMutation();
        }

        private void UnequipItemCore(Equipped.Slot from, string to) {
            var items = character.equipped.SlottedItems;
            if (!items.ContainsKey(from)) return;

            string removed = items[from];
            items.Remove(from);
            AddItem(to, removed, 1);
        }

        public void UnequipItem(Equipped.Slot from, string to) {
            if (string.IsNullOrEmpty(to) || !character.inventory.ContainsKey(to)) {
                return;
            }

            if (!character.equipped.SlottedItems.ContainsKey(from)) {
                return;
            }

            UnequipItemCore(from, to);
            CommitMutation();
        }

        private void UnequipSlotlessItemCore(string to, string item) {
            character.equipped.SlotlessItems.Remove(item);
            Item toRemove = equippedItems.SlotlessItems.FirstOrDefault(x => x.ItemEffect.Name.Equals(item));
            if (toRemove != null) {
                equippedItems.SlotlessItems.Remove(toRemove);
            }
            AddItem(to, item, 1);
        }

        public void UnequipSlotlessItem(string to, string item) {
            if (string.IsNullOrEmpty(to) || !character.inventory.ContainsKey(to)) {
                return;
            }

            if (string.IsNullOrEmpty(item) || !character.equipped.SlotlessItems.Contains(item)) {
                return;
            }

            UnequipSlotlessItemCore(to, item);
            CommitMutation();
        }

        private void EquipWeaponCore(string from, bool primary, WeaponChoice weaponChoice) {
            character.inventory[from].weapons.Remove(weaponChoice);
            UnequipWeaponCore(from, primary);
            if (primary) {
                character.equipped.PrimaryHandWeapon = weaponChoice;
            } else {
                character.equipped.OffHandWeapon = weaponChoice;
                if (equippedItems.OffHandShield != null && equippedItems.OffHandShield.AttackRollPenalty == null) {
                    UnequipShieldCore(from);
                }
            }
        }

        public void EquipWeapon(string from, bool primary, WeaponChoice weaponChoice) {
            if (string.IsNullOrEmpty(from) || weaponChoice == null) {
                return;
            }

            if (!character.inventory.ContainsKey(from) || !character.inventory[from].weapons.Contains(weaponChoice)) {
                return;
            }

            EquipWeaponCore(from, primary, weaponChoice);
            CommitMutation();
        }

        private void DonArmorCore(string from, ArmorChoice armorChoice) {
            character.inventory[from].armor.Remove(armorChoice);
            UndonArmorCore(from);
            character.equipped.DonnedArmor = armorChoice;
        }

        public void DonArmor(string from, ArmorChoice armorChoice) {
            if (string.IsNullOrEmpty(from) || armorChoice == null) {
                return;
            }

            if (!character.inventory.ContainsKey(from) || !character.inventory[from].armor.Contains(armorChoice)) {
                return;
            }

            DonArmorCore(from, armorChoice);
            CommitMutation();
        }

        private void EquipShieldCore(string from, ArmorChoice shieldChoice) {
            character.inventory[from].shields.Remove(shieldChoice);
            UnequipShieldCore(from);
            character.equipped.OffHandShield = shieldChoice;
            Shield? shield = ShieldFromChoice(shieldChoice);
            if (shield != null && shield.AttackRollPenalty == null) {
                UnequipWeaponCore(from, false);
            }
        }

        public void EquipShield(string from, ArmorChoice shieldChoice) {
            if (string.IsNullOrEmpty(from) || shieldChoice == null) {
                return;
            }

            if (!character.inventory.ContainsKey(from) || !character.inventory[from].shields.Contains(shieldChoice)) {
                return;
            }

            EquipShieldCore(from, shieldChoice);
            CommitMutation();
        }

        private void EquipItemCore(string from, Equipped.Slot to, string itemName) {
            if (to == Equipped.Slot.SLOTLESS) {
                character.equipped.SlotlessItems.Add(itemName);
                RemoveItem(from, itemName, 1);
            } else {
                string? previouslyEquipped = character.equipped.SlottedItems.ContainsKey(to)
                    ? character.equipped.SlottedItems[to]
                    : null;
                character.equipped.SlottedItems[to] = itemName;
                RemoveItem(from, itemName, 1);

                if (previouslyEquipped != null) {
                    if (character.inventory[from].items.ContainsKey(previouslyEquipped)) {
                        character.inventory[from].items[previouslyEquipped] += 1;
                    } else {
                        character.inventory[from].items[previouslyEquipped] = 1;
                    }
                }
            }
        }

        public void EquipItem(string from, Equipped.Slot to, string itemName) {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(itemName)) {
                return;
            }

            if (!character.inventory.ContainsKey(from)) {
                return;
            }

            if (!character.inventory[from].items.ContainsKey(itemName) || character.inventory[from].items[itemName] <= 0) {
                return;
            }

            if (!catalog.TryGetItem(itemName, out var item) || item.ItemSlot != to) {
                return;
            }

            EquipItemCore(from, to, itemName);
            CommitMutation();
        }

        private void SwapWeaponsCore() {
            WeaponChoice swapChoice = character.equipped.PrimaryHandWeapon;
            character.equipped.PrimaryHandWeapon = character.equipped.OffHandWeapon;
            character.equipped.OffHandWeapon = swapChoice;
        }

        public void SwapWeapons() {
            if (character.equipped.PrimaryHandWeapon == character.equipped.OffHandWeapon) {
                return;
            }

            SwapWeaponsCore();
            CommitMutation();
        }

        public void MoveItem(string from, string to, object item, int quantity) {
            if (!character.inventory.ContainsKey(from) || !character.inventory.ContainsKey(to)) {
                return;
            }

            using (BeginBatch()) {
                if (item is string itemName) {
                    if (character.inventory[from].items.ContainsKey(itemName)) {
                        quantity = RemoveItem(from, itemName, quantity);
                        AddItem(to, itemName, quantity);
                    }
                } else if (item is WeaponChoice weapon) {
                    if (character.inventory[from].weapons.Remove(weapon)) {
                        character.inventory[to].weapons.Add(weapon);
                        CommitMutation();
                    }
                } else if (item is ArmorChoice armor) {
                    if (armor.IsShield) {
                        if (character.inventory[from].shields.Remove(armor)) {
                            character.inventory[to].shields.Add(armor);
                            CommitMutation();
                        }
                    } else if (character.inventory[from].armor.Remove(armor)) {
                        character.inventory[to].armor.Add(armor);
                        CommitMutation();
                    }
                }
            }
        }

        public void AddWeapon(string to, string weaponName, List<string> properties) {
            if (!character.inventory.ContainsKey(to)) return;
            character.inventory[to].weapons.Add(new WeaponChoice {
                Name = weaponName,
                SizeCategory = GetSizeCategory(),
                MeleeProperties = properties ?? new List<string>()
            });
            CommitMutation();
        }

        public void AddArmor(string to, string armorName, List<string> properties) {
            if (!character.inventory.ContainsKey(to)) return;
            character.inventory[to].armor.Add(new ArmorChoice {
                Name = armorName,
                SizeCategory = GetSizeCategory(),
                ArmorProperties = properties ?? new List<string>()
            });
            CommitMutation();
        }

        public void AddShield(string to, string shieldName, List<string> properties) {
            if (!character.inventory.ContainsKey(to)) return;
            character.inventory[to].shields.Add(new ArmorChoice {
                Name = shieldName,
                SizeCategory = GetSizeCategory(),
                ArmorProperties = properties ?? new List<string>(),
                IsShield = true
            });
            CommitMutation();
        }

        public void AddItem(string to, string itemName, int quantity = 1) {
            if (!character.inventory.ContainsKey(to)) return;
            if (character.inventory[to].items.ContainsKey(itemName)) {
                character.inventory[to].items[itemName] += quantity;
            } else {
                character.inventory[to].items[itemName] = quantity;
            }
            CommitMutation();
        }

        private void AddFeatSlot(SortedDictionary<int, List<ProgressionSlotKey>> feats, ProgressionSlotKey slotKey, int level) {
            if (feats.ContainsKey(level)) {
                feats[level].Add(slotKey);
            } else {
                feats[level] = new List<ProgressionSlotKey> { slotKey };
            }
        }

        public SortedDictionary<int, List<ProgressionSlotKey>> GetFeatSlots() {
            int level = character.classLevels.Count;
            SortedDictionary<int, List<ProgressionSlotKey>> feats = new SortedDictionary<int, List<ProgressionSlotKey>>();
            var race = catalog.GetRace(character.race);
            foreach (var feat in race.BonusFeats) {
                if (feat.Value <= level) {
                    AddFeatSlot(feats, ProgressionSlotKey.Race(character.race, feat.Value), feat.Value);
                }
            }
            if (effects.featSlots != null) {
                foreach (var feat in effects.featSlots) {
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

        private void ReconcileFeats() {
            var activeSlots = new HashSet<ProgressionSlotKey>();
            foreach (var levelSlots in GetFeatSlots().Values) {
                foreach (var slot in levelSlots) {
                    activeSlots.Add(slot);
                }
            }

            // 1. Clean up active slots: if explicitly cleared to empty/whitespace AND has no choices, remove and clear memory
            var activeAssignments = character.feats.Where(fa => activeSlots.Contains(fa.Slot)).ToList();
            foreach (var fa in activeAssignments) {
                if (string.IsNullOrWhiteSpace(fa.Feat) && fa.Choices.Count == 0) {
                    character.feats.Remove(fa);
                    rememberedFeats.Remove(fa.Slot);
                } else {
                    rememberedFeats.Remove(fa.Slot);
                }
            }

            // 2. Deactivate: move inactive slots and inlined choices from Character to session memory
            var inactiveAssignments = character.feats.Where(fa => !activeSlots.Contains(fa.Slot)).ToList();
            foreach (var fa in inactiveAssignments) {
                if (!string.IsNullOrWhiteSpace(fa.Feat) || fa.Choices.Count > 0) {
                    rememberedFeats[fa.Slot] = fa;
                }
                character.feats.Remove(fa);
            }

            // 3. Restore: for active slots not currently chosen, restore from remembered memory if present
            foreach (var slot in activeSlots) {
                if (!character.feats.Any(fa => fa.Slot.Equals(slot))) {
                    if (rememberedFeats.TryGetValue(slot, out var remembered) && (!string.IsNullOrWhiteSpace(remembered.Feat) || remembered.Choices.Count > 0)) {
                        character.feats.Add(remembered);
                        rememberedFeats.Remove(slot);
                    }
                }
            }
        }

        public int GetFeatSlotLevel(ProgressionSlotKey slot) {
            if (slot == null) return 0;
            foreach (var levelEntry in GetFeatSlots()) {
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

        public string? GetFeat(ProgressionSlotKey slot) {
            if (slot == null) return null;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            return assignment?.Feat;
        }

        public void SetFeat(ProgressionSlotKey slot, string feat) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            var existing = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (existing != null) {
                if (!string.Equals(existing.Feat, feat, StringComparison.OrdinalIgnoreCase)) {
                    existing.Feat = feat ?? "";
                    existing.Choices.Clear();
                }
            } else {
                character.feats.Add(new FeatAssignment(slot, feat ?? ""));
            }
            if (string.IsNullOrWhiteSpace(feat)) {
                rememberedFeats.Remove(slot);
            }
            CommitMutation();
        }

        public string? GetFeatChoice(ProgressionSlotKey slot, string choiceId) {
            if (slot == null) return null;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (assignment == null) return null;
            if (assignment.Choices.TryGetValue(choiceId ?? "", out var val)) {
                return val;
            }
            if (!string.IsNullOrEmpty(assignment.Feat)) {
                var featDef = catalog.GetFeat(assignment.Feat);
                string choiceDesc = featDef?.GetProperty<string>("choice", "") ?? "";
                if (!string.IsNullOrEmpty(choiceDesc)) {
                    if (string.IsNullOrEmpty(choiceId) && assignment.Choices.TryGetValue(choiceDesc, out var descVal)) {
                        return descVal;
                    }
                    if (string.Equals(choiceId, choiceDesc, StringComparison.OrdinalIgnoreCase) && assignment.Choices.TryGetValue("", out var emptyVal)) {
                        return emptyVal;
                    }
                }
            }
            if (assignment.Choices.Count == 1) {
                return assignment.Choices.Values.First();
            }
            return null;
        }

        public void SetFeatChoice(ProgressionSlotKey slot, string choiceId, string value) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (assignment == null) {
                assignment = new FeatAssignment(slot, "");
                character.feats.Add(assignment);
            }
            assignment.Choices[choiceId ?? ""] = value ?? "";
            CommitMutation();
        }

        public void ClearFeat(ProgressionSlotKey slot) {
            if (slot == null) return;
            character.feats.RemoveAll(fa => fa.Slot.Equals(slot));
            rememberedFeats.Remove(slot);
            CommitMutation();
        }

        public string ResolveFeatTargetSource(ProgressionSlotKey? slot) {
            if (slot != null) {
                var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
                if (assignment != null && !string.IsNullOrWhiteSpace(assignment.Feat)) {
                    var featDef = catalog.GetFeat(assignment.Feat);
                    var classChoice = featDef?.Choices?.FirstOrDefault(c => string.Equals(c.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase));
                    if (classChoice != null) {
                        return ResolveClassChoice(slot, classChoice);
                    }
                }
            }

            int level = slot != null ? GetFeatSlotLevel(slot) : 0;
            var adeptClasses = GetEligibleClassesAtLevel(level, "adept");

            if (slot != null) {
                var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
                if (assignment != null && assignment.Choices.TryGetValue("class", out var chosenClass) && !string.IsNullOrWhiteSpace(chosenClass)) {
                    var matched = adeptClasses.FirstOrDefault(c => string.Equals(c, chosenClass, StringComparison.OrdinalIgnoreCase));
                    if (matched != null) return matched;
                    if (string.Equals(chosenClass, "Feats", StringComparison.OrdinalIgnoreCase)) return "Feats";
                    return chosenClass;
                }
            }

            if (adeptClasses.Count == 0) {
                return "Feats";
            }
            return adeptClasses[0];
        }

        public object? ResolveFeatChoice(ProgressionSlotKey slot, ChoiceDescriptor descriptor) {
            if (descriptor == null) return null;
            if (string.Equals(descriptor.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase)) {
                return ResolveClassChoice(slot, descriptor);
            }

            string? rawChoice = null;
            string choiceKey = descriptor.Id;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (assignment != null) {
                if (!string.IsNullOrEmpty(choiceKey) &&
                    assignment.Choices.TryGetValue(choiceKey, out var val) &&
                    !string.IsNullOrWhiteSpace(val)) {
                    rawChoice = val;
                } else if (assignment.Choices.TryGetValue("", out var defaultChoice) &&
                           !string.IsNullOrWhiteSpace(defaultChoice)) {
                    rawChoice = defaultChoice;
                }
            }
            if (string.IsNullOrEmpty(rawChoice) && !string.IsNullOrEmpty(descriptor.Fallback)) {
                rawChoice = descriptor.Fallback;
            }

            if (string.IsNullOrEmpty(rawChoice)) return null;

            if (string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                foreach (var engine in _subsystems.Values) {
                    var elem = engine.GetElement(rawChoice!);
                    if (elem != null) return elem;
                }
            }

            return rawChoice;
        }

        public string ResolveClassChoice(ProgressionSlotKey slot, ChoiceDescriptor descriptor) {
            if (descriptor == null) return "";
            int level = GetFeatSlotLevel(slot);
            var eligibleClasses = GetEligibleClassesAtLevel(level, descriptor.Filter);

            string choiceKey = descriptor.Id;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (assignment != null && !string.IsNullOrEmpty(choiceKey) &&
                assignment.Choices.TryGetValue(choiceKey, out var chosenClass) &&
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

        public bool IsClassEligible(string className, string? filter) {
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

        public IReadOnlyList<string> GetEligibleClassesAtLevel(int level, string? filter = null) {
            int cappedLevel = Math.Min(level, character.classLevels.Count);
            if (cappedLevel <= 0) return new List<string>().AsReadOnly();
            var candidateClasses = character.classLevels
                .Take(cappedLevel)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(filter)) {
                return candidateClasses.ToList().AsReadOnly();
            }

            return candidateClasses
                .Where(c => IsClassEligible(c, filter))
                .ToList()
                .AsReadOnly();
        }

        private IReadOnlyList<ValidationWarning> EvaluateDualPass(
            int evalLevel,
            Func<CharacterSession, IReadOnlyList<ValidationWarning>> evaluate,
            ProgressionSlotKey? validatingSlot = null,
            IEnumerable<FeatAssignment>? overlayAssignments = null,
            IReadOnlyDictionary<string, string>? currentChoices = null,
            string? validatingSlotGroup = null,
            int? validatingSlotIndex = null) {
            int totalLevels = character.classLevels.Count;
            bool hasOverlay = overlayAssignments != null && overlayAssignments.Any();
            bool hasChoices = currentChoices != null && currentChoices.Any();

            if (evalLevel >= 0 && evalLevel <= totalLevels) {
                var intrinsicSnapshot = (hasOverlay || hasChoices || validatingSlot != null)
                    ? CreateSessionAtLevel(evalLevel, includeEquipped: false, validatingSlot, overlayAssignments, currentChoices, validatingSlotGroup: validatingSlotGroup, validatingSlotIndex: validatingSlotIndex)
                    : (CharacterSession)GetSessionAtLevel(evalLevel, includeEquipped: false);
                var intrinsicWarnings = evaluate(intrinsicSnapshot);

                if (intrinsicWarnings.Count == 0) {
                    return Array.Empty<ValidationWarning>();
                }

                var equippedSnapshot = (hasOverlay || hasChoices || validatingSlot != null)
                    ? CreateSessionAtLevel(evalLevel, includeEquipped: true, validatingSlot, overlayAssignments, currentChoices, validatingSlotGroup: validatingSlotGroup, validatingSlotIndex: validatingSlotIndex)
                    : (CharacterSession)GetSessionAtLevel(evalLevel, includeEquipped: true);
                var equippedWarnings = evaluate(equippedSnapshot);

                var results = new List<ValidationWarning>();
                foreach (var w in intrinsicWarnings) {
                    bool satisfiedInEquipped = !equippedWarnings.Any(ew => ew.Category == w.Category && string.Equals(ew.Message, w.Message, StringComparison.Ordinal));
                    if (satisfiedInEquipped && w.Category == ValidationCategory.Prerequisite) {
                        results.Add(new ValidationWarning(w.Message, WarningKind.ItemDependent, w.Category));
                    } else {
                        results.Add(w);
                    }
                }
                return results.AsReadOnly();
            }

            return evaluate(this);
        }

        public IReadOnlyList<ValidationWarning> ValidateProgressionChoice(ProgressionChoiceContext context) {
            if (context == null || string.IsNullOrWhiteSpace(context.ChoiceValue)) {
                return Array.Empty<ValidationWarning>();
            }

            if (context.Domain == ProgressionChoiceDomain.Class) {
                return ValidateClassProgressionChoice(context);
            }

            if (context.Domain == ProgressionChoiceDomain.Feat && context.Descriptor == null && catalog.TryGetFeat(context.ChoiceValue, out _)) {
                return Array.Empty<ValidationWarning>();
            }

            // ProgressionChoiceDomain.Feat or Subsystem
            int slotLevel = context.Slot != null ? GetFeatSlotLevel(context.Slot) : 0;
            int totalLevels = character.classLevels.Count;
            int acquisitionLevel = context.AcquisitionLevel > 0
                ? context.AcquisitionLevel
                : (slotLevel > 0 ? slotLevel : totalLevels);

            List<FeatAssignment> overlayAssignments = context.OverlayAssignments != null
                ? new List<FeatAssignment>(context.OverlayAssignments)
                : new List<FeatAssignment>();

            if (context.Domain == ProgressionChoiceDomain.Feat && context.Slot != null) {
                var assignment = overlayAssignments.FirstOrDefault(fa => fa.Slot.Equals(context.Slot))
                    ?? character.feats.FirstOrDefault(fa => fa.Slot.Equals(context.Slot));
                var overlay = assignment != null
                    ? new FeatAssignment(assignment.Slot, assignment.Feat, assignment.Choices)
                    : new FeatAssignment(context.Slot, "");

                if (context.Domain == ProgressionChoiceDomain.Feat && context.Descriptor == null) {
                    overlay.Feat = context.ChoiceValue;
                } else if (context.Descriptor != null) {
                    if (string.IsNullOrEmpty(overlay.Feat)) {
                        var parentFeat = catalog.FindFeatByChoiceDescriptor(context.Descriptor);
                        if (parentFeat != null) {
                            overlay.Feat = parentFeat.Name;
                        }
                    }
                    if (!string.IsNullOrEmpty(context.TargetSource) && !overlay.Choices.ContainsKey("class")) {
                        overlay.Choices["class"] = context.TargetSource!;
                    }
                    if (!string.IsNullOrEmpty(context.Descriptor.Id)) {
                        overlay.Choices.Remove(context.Descriptor.Id);
                    }
                }
                overlayAssignments.RemoveAll(fa => fa.Slot.Equals(context.Slot));
                overlayAssignments.Add(overlay);
            }

            var warnings = EvaluateDualPass(
                acquisitionLevel,
                s => s.EvaluateSubsystemWarnings(context.Descriptor, context.ChoiceValue, context.TargetSource, context.Slot, context.SlotIndex),
                validatingSlot: context.Slot,
                overlayAssignments: overlayAssignments,
                currentChoices: context.CurrentChoices,
                validatingSlotGroup: context.Descriptor?.SlotGroup,
                validatingSlotIndex: context.SlotIndex);

            string? ejectionSubsystemId = FindUniqueProgressionSubsystemId(context);
            if (!string.IsNullOrEmpty(ejectionSubsystemId)) {
                int? laterLevel = FindEarliestLaterSelectionLevel(ejectionSubsystemId!, context.ChoiceValue, acquisitionLevel);
                if (laterLevel.HasValue) {
                    var list = new List<ValidationWarning>(warnings) {
                        new ValidationWarning(
                            $"Selected at Level {laterLevel.Value} — selecting here will remove it from Level {laterLevel.Value}.",
                            WarningKind.Advisory,
                            ValidationCategory.SourceConflict,
                            tagText: $"At Lvl {laterLevel.Value}")
                    };
                    return list.AsReadOnly();
                }
            }

            return warnings;
        }

        private string? FindUniqueProgressionSubsystemId(ProgressionChoiceContext context) {
            foreach (var engine in _subsystems.Values) {
                if (!engine.IsActive) continue;
                if (context.Descriptor != null &&
                    !string.Equals(context.Descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(context.Descriptor.Domain, engine.Id, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                if (engine.GetElement(context.ChoiceValue) == null) continue;

                if (!string.IsNullOrEmpty(context.Descriptor?.SlotGroup)) {
                    if (engine.Definition.SlotGroups.TryGetValue(context.Descriptor!.SlotGroup!, out var targetGroup) &&
                        !targetGroup.AllowDuplicates) {
                        return engine.Id;
                    }
                    continue;
                }

                if (!string.IsNullOrEmpty(context.TargetSource) &&
                    catalog.TryGetClass(context.TargetSource!, out var clsDef) &&
                    clsDef.Subsystems != null &&
                    clsDef.Subsystems.TryGetValue(engine.Id, out var feature) &&
                    feature.Progression != null &&
                    feature.Progression.Count > 0) {
                    if (feature.Progression.Any(rule =>
                        engine.Definition.SlotGroups.TryGetValue(rule.SlotGroup, out var progGroup) &&
                        !progGroup.AllowDuplicates)) {
                        return engine.Id;
                    }
                    continue;
                }

                if (engine.Definition.SlotGroups.Values.Any(g => !g.AllowDuplicates)) {
                    return engine.Id;
                }
            }
            return null;
        }

        private int? FindEarliestLaterSelectionLevel(string subsystemId, string elementName, int acquisitionLevel) {
            if (string.IsNullOrWhiteSpace(elementName) || acquisitionLevel <= 0) return null;
            int? earliest = null;
            void Record(int level) {
                if (level > acquisitionLevel && (!earliest.HasValue || level < earliest.Value)) {
                    earliest = level;
                }
            }

            if (character.Subsystems.TryGetValue(subsystemId, out var subState)) {
                foreach (var swap in subState.Swaps) {
                    if (string.Equals(swap.NewElement, elementName, StringComparison.OrdinalIgnoreCase)) {
                        int swapLevel = GetFeatSlotLevel(ProgressionSlotKey.Class(swap.Source, swap.ClassLevel));
                        Record(swapLevel);
                    }
                }
                foreach (var grp in subState.Slots.Values) {
                    foreach (var s in grp) {
                        if (s != null && s.GrantSlot != null &&
                            string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase)) {
                            Record(GetFeatSlotLevel(s.GrantSlot));
                        }
                    }
                }
            }

            foreach (var fa in character.feats) {
                int featLevel = GetFeatSlotLevel(fa.Slot);
                if (featLevel <= acquisitionLevel || fa.Choices == null) continue;
                foreach (var val in fa.Choices.Values) {
                    if (string.Equals(val, elementName, StringComparison.OrdinalIgnoreCase)) {
                        Record(featLevel);
                        break;
                    }
                }
            }

            return earliest;
        }

        private IReadOnlyList<ValidationWarning> ValidateClassProgressionChoice(ProgressionChoiceContext context) {
            int acquisitionLevel = context.AcquisitionLevel;
            if (acquisitionLevel <= 0 && context.Slot != null) {
                acquisitionLevel = GetFeatSlotLevel(context.Slot);
            }
            if (acquisitionLevel <= 0) {
                acquisitionLevel = Math.Max(1, character.classLevels.Count);
            }

            int evalLevel = Math.Max(0, acquisitionLevel - 1);
            return EvaluateDualPass(
                evalLevel,
                s => s.EvaluateClassWarnings(context.ChoiceValue),
                validatingSlot: context.Slot);
        }

        private static readonly Dictionary<string, (string StatName, string Abbr)> AbilityScoreMap = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase) {
            ["STR"] = (STR_SCORE, "STR"),
            ["Strength"] = (STR_SCORE, "STR"),
            ["DEX"] = (DEX_SCORE, "DEX"),
            ["Dexterity"] = (DEX_SCORE, "DEX"),
            ["CON"] = (CON_SCORE, "CON"),
            ["Constitution"] = (CON_SCORE, "CON"),
            ["INT"] = (INT_SCORE, "INT"),
            ["Intelligence"] = (INT_SCORE, "INT"),
            ["WIS"] = (WIS_SCORE, "WIS"),
            ["Wisdom"] = (WIS_SCORE, "WIS"),
            ["CHA"] = (CHA_SCORE, "CHA"),
            ["Charisma"] = (CHA_SCORE, "CHA")
        };

        private IReadOnlyList<ValidationWarning> EvaluateClassWarnings(string className) {
            if (!catalog.TryGetClass(className, out var classDef)) {
                return new List<ValidationWarning> {
                    new ValidationWarning($"Class '{className}' is not recognized.", ValidationCategory.Invalid)
                }.AsReadOnly();
            }

            if (string.IsNullOrWhiteSpace(classDef.Prerequisites)) {
                return Array.Empty<ValidationWarning>();
            }

            var warnings = new List<ValidationWarning>();
            var clauses = classDef.Prerequisites.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var rawClause in clauses) {
                string clause = rawClause.Trim();
                if (string.IsNullOrEmpty(clause)) continue;

                // 1. Base attack bonus: "Base attack bonus +4", "BAB +6", etc.
                var babMatch = Regex.Match(clause, @"^(?:base attack bonus|bab)\s*\+?(\d+)$", RegexOptions.IgnoreCase);
                if (babMatch.Success) {
                    int requiredBab = int.Parse(babMatch.Groups[1].Value);
                    int actualBab = GetStatistic(Constants.BASE_ATTACK_BONUS)?.Value ?? 0;
                    if (actualBab < requiredBab) {
                        warnings.Add(new ValidationWarning($"Requires Base attack bonus +{requiredBab}.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                // 2. Ability score: "STR 14", "Strength 13", etc.
                var abilityMatch = Regex.Match(clause, @"^([A-Za-z]+)\s+(\d+)$", RegexOptions.IgnoreCase);
                if (abilityMatch.Success && AbilityScoreMap.TryGetValue(abilityMatch.Groups[1].Value, out var abilityInfo)) {
                    int requiredScore = int.Parse(abilityMatch.Groups[2].Value);
                    int actualScore = GetStatistic(abilityInfo.StatName)?.Value ?? 0;
                    if (actualScore < requiredScore) {
                        warnings.Add(new ValidationWarning($"Requires {abilityInfo.Abbr} {requiredScore}.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                // 3. Skill ranks: "Jump 4 ranks", "Hide 8 ranks", etc.
                var skillMatch = Regex.Match(clause, @"^(.+?)\s+(\d+)\s+ranks?$", RegexOptions.IgnoreCase);
                if (skillMatch.Success) {
                    string skillName = skillMatch.Groups[1].Value.Trim();
                    int requiredRanks = int.Parse(skillMatch.Groups[2].Value);
                    int actualRanks = TotalSkillRanks(skillName);
                    if (actualRanks < requiredRanks) {
                        warnings.Add(new ValidationWarning($"Requires {skillName} {requiredRanks} ranks.", ValidationCategory.Prerequisite));
                    }
                    continue;
                }

                // 4. Feat requirement: check if character has the feat
                bool hasFeat = character.feats.Any(f => string.Equals(f.Feat, clause, StringComparison.OrdinalIgnoreCase));
                if (!hasFeat) {
                    warnings.Add(new ValidationWarning($"Requires {clause} feat.", ValidationCategory.Prerequisite));
                }
            }

            return warnings.AsReadOnly();
        }

        private IReadOnlyList<ValidationWarning> EvaluateSubsystemWarnings(ChoiceDescriptor? descriptor, string choiceValue, string? targetSource, ProgressionSlotKey? slot = null, int? slotIndex = null) {
            IEnumerable<SubsystemEngine> candidateEngines = _subsystems.Values;

            if (descriptor != null &&
                !string.IsNullOrEmpty(descriptor.Domain) &&
                !string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                candidateEngines = candidateEngines.Where(e =>
                    string.Equals(e.Id, descriptor.Domain, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(e.Name, descriptor.Domain, StringComparison.OrdinalIgnoreCase));
            } else if (!string.IsNullOrEmpty(targetSource) &&
                       !string.Equals(targetSource, "Feats", StringComparison.OrdinalIgnoreCase) &&
                       catalog.TryGetClass(targetSource, out var cls) &&
                       cls.Subsystems != null && cls.Subsystems.Count > 0) {
                candidateEngines = candidateEngines.Where(e => cls.Subsystems.ContainsKey(e.Id));
            }

            var matchingEngines = candidateEngines
                .Where(e => e.GetElement(choiceValue) != null)
                .ToList();

            var targetEngines = matchingEngines.Count > 0 ? matchingEngines : candidateEngines.ToList();

            var allWarnings = new List<ValidationWarning>();
            foreach (var engine in targetEngines) {
                var warnings = engine.ValidateChoice(descriptor, choiceValue, targetSource, slot, slotIndex);
                if (warnings != null && warnings.Count > 0) {
                    allWarnings.AddRange(warnings);
                }
            }
            return allWarnings.AsReadOnly();
        }

        private Race GetRequiredRace() {
            return catalog.GetRace(character.race);
        }

        public int GetSizeCategory() {
            return GetRequiredRace().SizeCategory;
        }

        public int GetStartingIntelligence() {
            return character.assignedAbilityScores[INT] + GetRequiredRace().Int;
        }

        public int GetBonusLanguageCount() {
            return Math.Max(0, (GetStartingIntelligence() / 2) - 5);
        }

        public bool IsAbilityIncrementLevel(int level) {
            return level > 0 && level % 4 == 0;
        }

        public int ExperienceToNextLevel() {
            return character.ExperienceToNextLevel();
        }

        public int BaseHp() {
            var race = GetRequiredRace();
            int conScore = character.assignedAbilityScores[CON] +
                race.Con +
                character.abilityScoreIncrements.Values.Where(x => x == "CON").Count();
            int conMod = (conScore / 2) - 5;
            int hp = 0;
            foreach (int roll in character.rolledHitDice) {
                if (roll == 0) continue;
                hp += Math.Max(1, roll + conMod);
            }
            return hp;
        }

        public bool TooManyRanks(string skill, int levelIndex) {
            decimal maxClassRanks = levelIndex + 4;
            decimal maxRanks = Enumerable.Range(0, levelIndex + 1).Any(i => IsClassSkill(skill, i))
                ? maxClassRanks
                : maxClassRanks / 2;
            decimal ranksAtLevel = character.skillRanks.ContainsKey(skill)
                ? character.skillRanks[skill].Take(levelIndex + 1).Sum()
                : 0;
            return ranksAtLevel > maxRanks;
        }

        public bool IsClassSkill(string skill, int levelIndex) {
            if (levelIndex < character.classLevels.Count) {
                var @class = catalog.GetClass(character.classLevels[levelIndex]);
                if (@class.ClassSkills.Contains(skill)) {
                    return true;
                }
            }
            if (effects.HasGrantedClassSkill(skill, levelIndex)) {
                return true;
            }
            return false;
        }

        public int SkillPointsRemainingAtLevel(int levelIndex) {
            int spent = 0;
            foreach (var skillRanks in character.skillRanks) {
                int ranks = skillRanks.Value[levelIndex];
                spent += IsClassSkill(skillRanks.Key, levelIndex)
                    ? ranks
                    : 2 * ranks;
            }

            int intScore = GetStartingIntelligence();
            foreach (var asi in character.abilityScoreIncrements) {
                if ((asi.Key - 1 <= levelIndex) && (asi.Value == "INT")) {
                    intScore++;
                }
            }
            int allowed = Math.Max(1, catalog.GetClass(character.classLevels[levelIndex]).SkillPoints + ((intScore / 2) - 5));
            if (levelIndex == 0) {
                allowed *= 4;
            }

            return allowed - spent;
        }

        public int TotalSkillRanks(string skill) {
            return character.skillRanks.ContainsKey(skill)
                ? character.skillRanks[skill].Sum()
                : 0;
        }

        public void SetFlag(string flagName, bool value) {
            character.flagValues[flagName] = value;
            if (effects.controllableFlags.TryGetValue(flagName, out var flag)) {
                flag.On = value;
            }
            CommitMutation();
        }

        public void SetParameter(string parameterName, int value) {
            character.paramValues[parameterName] = value;
            if (effects.controllableParameters.TryGetValue(parameterName, out var param)) {
                param.Value = value;
            }
            CommitMutation();
        }

        public void ForceHiddenFlagsOff() {
            bool anyChanged = false;
            foreach (var flag in effects.controllableFlags) {
                if (flag.Value.On && !flag.Value.Show.On(effects, equippedItems)) {
                    flag.Value.On = false;
                    anyChanged = true;
                }
            }
            if (anyChanged) {
                CommitMutation();
            }
        }

        public bool HasFlag(string flag) {
            return effects.HasFlag(flag, equippedItems);
        }

        public TimelineRefreshRequirement PerformAction(SheetAction? action) {
            if (action == null) return TimelineRefreshRequirement.None;
            using (BeginBatch()) {
                var req = action.Perform(this);
                if (req != TimelineRefreshRequirement.None) {
                    CommitMutation();
                }
                return req;
            }
        }

        public StatView GetStatistic(string name) {
            return effects.GetStatistic(name, equippedItems);
        }

        public int GetStatValue(string name, int defaultValue = 0) {
            return effects.GetStatValue(name, equippedItems, defaultValue);
        }

        public bool IsStatRelevant(string name) {
            if (effects.stats.TryGetValue(name, out var stat)) {
                return stat.Relevant(effects, equippedItems);
            }
            return false;
        }

        public IEnumerable<StatView> GetRelevantStats(string tag) {
            return effects.RelevantStatsWithTag(tag, equippedItems).Select(s => {
                var (val, expl) = s.GetValue(effects, equippedItems);
                return new StatView(s.Name, val, expl.AsReadOnly());
            });
        }

        public IEnumerable<ToggleView> GetControllableFlags() {
            return effects.controllableFlags.Values.Select(f =>
                new ToggleView(
                    f.Name,
                    f.Category,
                    f.Description != null ? f.Description.FillStatValues(effects, equippedItems) : "",
                    f.On,
                    f.Show.On(effects, equippedItems),
                    f.Resource
                )
            );
        }

        public IEnumerable<ParamView> GetControllableParameters() {
            return effects.controllableParameters.Values.Select(p =>
                new ParamView(
                    p.Name,
                    p.Category,
                    p.Description,
                    p.Value
                )
            );
        }

        public IReadOnlyList<AttackRoutine> GetAllRoutines() {
            int sizeChange = effects.stats[SIZE_CATEGORY].GetValue(effects, equippedItems).value - normalSizeCategory;
            return AttackRoutineEvaluator.EvaluateRoutines(effects, equippedItems, sizeChange).AsReadOnly();
        }

        public IReadOnlyList<AttackRoutine> GetVisibleRoutines() {
            var all = GetAllRoutines();
            var prefs = character.RoutinePreferences;
            return all.Where(r => prefs.IsCategoryVisible(r.Category)).ToList().AsReadOnly();
        }

        public Dictionary<string, List<Text>> GetTextEffects() {
            return effects.GetTextEffects(equippedItems);
        }

        private TimelineAdvanceResult ExecuteTimelineCommand(Func<TimelineAdvanceResult> action) {
            using (BeginBatch()) {
                character.Timeline.Context = this;
                var result = action();
                CommitMutation();
                return result;
            }
        }

        public TimelineAdvanceResult AdvanceTimeline(LengthOfTime? duration) {
            if (duration == null) return new TimelineAdvanceResult();
            return AdvanceTimeline(duration.InRounds());
        }

        public TimelineAdvanceResult AdvanceTimeline(long rounds) {
            return ExecuteTimelineCommand(() => character.Timeline.Advance(rounds, this));
        }

        public TimelineAdvanceResult AdvanceTo(DateTime targetTime) {
            return ExecuteTimelineCommand(() => character.Timeline.AdvanceTo(targetTime, this));
        }

        public void SetCampaignTime(DateTime currentCampaignTime) {
            character.Timeline.Context = this;
            character.Timeline.SetCampaignTime(currentCampaignTime);
            CommitMutation();
        }

        public TimelineAdvanceResult StartCombat() {
            return ExecuteTimelineCommand(() => character.Timeline.StartCombat(this));
        }

        public TimelineAdvanceResult EndCombat() {
            return ExecuteTimelineCommand(() => character.Timeline.EndCombat(this));
        }

        public void SetProgressionSlot(string subsystemId, string slotGroup, ProgressionSlotKey grantKey, int ordinal, string elementName) {
            if (grantKey == null) throw new ArgumentNullException(nameof(grantKey));
            var engine = GetSubsystem(subsystemId);
            if (engine == null) throw new ArgumentException($"Subsystem '{subsystemId}' not found.", nameof(subsystemId));
            engine.SetProgressionSlot(slotGroup, grantKey.Source, grantKey, ordinal, elementName ?? "");
            CommitMutation();
        }

        public void ClearProgressionSlot(string subsystemId, string slotGroup, ProgressionSlotKey grantKey, int ordinal) {
            if (grantKey == null) return;
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return;
            engine.ClearProgressionSlot(slotGroup, grantKey.Source, grantKey, ordinal);
            CommitMutation();
        }

        public void SetProgressionSwap(string subsystemId, string slotGroup, string source, int classLevel, string oldElement, string newElement) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) throw new ArgumentException($"Subsystem '{subsystemId}' not found.", nameof(subsystemId));
            engine.SetProgressionSwap(slotGroup, source, classLevel, oldElement, newElement);
            CommitMutation();
        }

        public void ClearProgressionSwap(string subsystemId, string slotGroup, string source, int classLevel) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return;
            engine.ClearProgressionSwap(slotGroup, source, classLevel);
            CommitMutation();
        }

        public bool EjectLaterSubsystemChoices(string subsystemId, string elementName, int acquisitionLevel) {
            if (string.IsNullOrWhiteSpace(subsystemId) || string.IsNullOrWhiteSpace(elementName) || acquisitionLevel <= 0) {
                return false;
            }
            var engine = GetSubsystem(subsystemId);
            bool anyChanged = false;
            if (engine != null) {
                if (engine.ClearLaterProgressionSlots(elementName, acquisitionLevel, GetFeatSlotLevel)) {
                    anyChanged = true;
                }
            }
            foreach (var fa in character.feats) {
                if (GetFeatSlotLevel(fa.Slot) <= acquisitionLevel || fa.Choices == null || fa.Choices.Count == 0) {
                    continue;
                }
                var keysToRemove = fa.Choices
                    .Where(kvp => string.Equals(kvp.Value, elementName, StringComparison.OrdinalIgnoreCase))
                    .Select(kvp => kvp.Key)
                    .ToList();
                foreach (var key in keysToRemove) {
                    fa.Choices.Remove(key);
                    anyChanged = true;
                }
            }
            if (anyChanged) {
                CommitMutation();
            }
            return anyChanged;
        }

        public IReadOnlyList<SubsystemElement> GetSwapOutCandidates(int levelIndex, string subsystemId, string slotGroup, string source) {
            if (levelIndex <= 0 || levelIndex >= character.classLevels.Count || string.IsNullOrEmpty(source)) {
                return Array.Empty<SubsystemElement>();
            }
            var prevSession = GetSessionAtLevel(levelIndex, includeEquipped: false);
            var engine = prevSession.GetSubsystem(subsystemId);
            if (engine == null) return Array.Empty<SubsystemElement>();

            var candidates = new List<SubsystemElement>();
            foreach (var slot in engine.GetSlots(slotGroup, source)) {
                if (slot == null || string.IsNullOrEmpty(slot.Element) || slot.GrantSlot == null) continue;
                if (slot.GrantSlot.Kind != SlotKind.Class || !string.Equals(slot.GrantSlot.Source, source, StringComparison.OrdinalIgnoreCase)) continue;
                var elem = engine.GetElement(slot.Element);
                if (elem != null) {
                    candidates.Add(elem);
                }
            }
            return candidates.AsReadOnly();
        }

        public void AddLevel() {
            character.classLevels.Add(character.classLevels.DefaultIfEmpty(PlayMore35.CharacterChoices.Character.DEFAULT_CLASS).Last());
            CommitMutation();
        }

        public void RemoveLastLevel() {
            if (character.classLevels.Count == 0) {
                throw new InvalidOperationException("Character has no levels to remove.");
            }
            character.classLevels.RemoveAt(character.classLevels.Count - 1);
            CommitMutation();
        }

        public virtual ICharacterSession GetSessionAtLevel(int level, bool includeEquipped = false) {
            if (level < 0) {
                throw new ArgumentOutOfRangeException(nameof(level), "Level must be greater than or equal to 0.");
            }
            int maxLevel = character.classLevels.Count;
            if (level > maxLevel) {
                throw new ArgumentOutOfRangeException(nameof(level), $"Level {level} cannot exceed character level {maxLevel}.");
            }

            return _levelSessionCache.GetOrAdd((level, includeEquipped, true), key => CreateSessionAtLevel(key.level, key.includeEquipped));
        }

        private ICharacterSession GetClassOnlySessionAtLevel(int level) {
            return _levelSessionCache.GetOrAdd((level, false, false), key => CreateSessionAtLevel(key.level, includeEquipped: false, includeFeats: false));
        }

        public IReadOnlyList<SubsystemProgressionSlotDescriptor> GetProgressionSlots(int levelIndex) {
            if (levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                return Array.Empty<SubsystemProgressionSlotDescriptor>();
            }

            var detailed = character.DetailClassLevels();
            var (className, classLevel) = detailed[levelIndex];
            if (string.IsNullOrEmpty(className) || !catalog.TryGetClass(className, out var classDef) || classDef.Subsystems == null || classDef.Subsystems.Count == 0) {
                return Array.Empty<SubsystemProgressionSlotDescriptor>();
            }

            var result = new List<SubsystemProgressionSlotDescriptor>();
            int charLevel = levelIndex + 1;
            ICharacterSession? sessionAtL = null;
            ICharacterSession? sessionAtPrev = null;

            foreach (var kvp in classDef.Subsystems) {
                string subsystemId = kvp.Key;
                var feature = kvp.Value;
                if (feature.Progression == null || feature.Progression.Count == 0) continue;

                var engine = GetSubsystem(subsystemId);
                var subDef = engine?.Definition ?? catalog.GetSubsystem(subsystemId);
                if (subDef == null) continue;

                sessionAtL ??= GetClassOnlySessionAtLevel(charLevel);
                sessionAtPrev ??= GetClassOnlySessionAtLevel(charLevel - 1);

                var engineAtL = sessionAtL.GetSubsystem(subsystemId);
                var engineAtPrev = sessionAtPrev.GetSubsystem(subsystemId);
                var grantKey = ProgressionSlotKey.Class(className, classLevel);

                foreach (var rule in feature.Progression) {
                    if (!subDef.SlotGroups.TryGetValue(rule.SlotGroup, out var groupDef)) continue;

                    int capL = engineAtL?.GetSlotCapacity(rule.SlotGroup, className) ?? 0;
                    int capPrev = engineAtPrev?.GetSlotCapacity(rule.SlotGroup, className) ?? 0;
                    int delta = Math.Max(0, capL - capPrev);

                    string label = !string.IsNullOrWhiteSpace(rule.Label)
                        ? rule.Label
                        : (!string.IsNullOrWhiteSpace(groupDef.Name) ? groupDef.Name : rule.SlotGroup);
                    string elementType = !string.IsNullOrWhiteSpace(groupDef.Filter) ? groupDef.Filter! : subsystemId;
                    bool canSwap = rule.SwapLevels != null && rule.SwapLevels.Contains(classLevel);

                    var selected = new List<string>(delta);
                    var levelEngine = engineAtL ?? engine;
                    if (levelEngine != null && delta > 0) {
                        var matchingSlots = levelEngine.GetSlots(rule.SlotGroup, className)
                            .Where(s => s != null && s.GrantSlot != null && s.GrantSlot.Equals(grantKey))
                            .ToList();
                        for (int i = 0; i < delta; i++) {
                            selected.Add(i < matchingSlots.Count ? (matchingSlots[i].Element ?? "") : "");
                        }
                    } else {
                        for (int i = 0; i < delta; i++) {
                            selected.Add("");
                        }
                    }

                    var existingSwap = canSwap
                        ? engine?.Swaps.FirstOrDefault(s =>
                            string.Equals(s.SlotGroup, rule.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(s.Source, className, StringComparison.OrdinalIgnoreCase) &&
                            s.ClassLevel == classLevel)
                        : null;

                    result.Add(new SubsystemProgressionSlotDescriptor(
                        subsystemId: subsystemId,
                        slotGroup: rule.SlotGroup,
                        label: label,
                        source: className,
                        elementType: elementType,
                        filter: groupDef.Filter,
                        grantKey: grantKey,
                        slotCount: delta,
                        canSwap: canSwap,
                        selectedElements: selected.AsReadOnly(),
                        swappedOutElement: existingSwap?.OldElement ?? "",
                        swappedInElement: existingSwap?.NewElement ?? ""));
                }
            }

            return result.AsReadOnly();
        }

        public virtual ICharacterSession GetSessionAtLevel(int level, ProgressionSlotKey? validatingSlot) {
            if (validatingSlot == null) {
                return GetSessionAtLevel(level, includeEquipped: false);
            }
            return CreateSessionAtLevel(level, includeEquipped: false, validatingSlot);
        }

        ICharacterSession ICharacterSession.GetSessionAtLevel(int level, ProgressionSlotKey? validatingSlot) =>
            GetSessionAtLevel(level, validatingSlot);

        public ICharacterSession CreateSessionAtLevel(int level, ProgressionSlotKey? validatingSlot = null) =>
            CreateSessionAtLevel(level, includeEquipped: false, validatingSlot);

        internal CharacterSession CreateSessionAtLevel(
            int level,
            bool includeEquipped = false,
            ProgressionSlotKey? validatingSlot = null,
            IEnumerable<FeatAssignment>? overlayAssignments = null,
            IReadOnlyDictionary<string, string>? currentChoices = null,
            bool includeFeats = true,
            string? validatingSlotGroup = null,
            int? validatingSlotIndex = null) {
            var sliced = new Character {
                name = character.name,
                gender = character.gender,
                alignment = character.alignment,
                race = character.race,
                bonusLanguages = new List<string>(character.bonusLanguages),
                assignedAbilityScores = new Dictionary<string, int>(character.assignedAbilityScores),
                classLevels = character.classLevels.Take(level).ToList(),
                abilityScoreIncrements = character.abilityScoreIncrements
                    .Where(kvp => kvp.Key <= level)
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                rolledHitDice = character.rolledHitDice.Take(level).ToList(),
                skillRanks = character.skillRanks
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Take(level).ToList()),
                feats = new List<FeatAssignment>(),
                equipped = includeEquipped ? character.equipped.Clone() : new EquippedChoices(),
                inventory = new Dictionary<string, InventoryLocation>(),
                transactions = new List<GpTransaction>(),
                sessions = new List<XpSessionEntry>(),
                externalEffects = new List<string>(),
                flagValues = new Dictionary<string, bool>(),
                paramValues = new Dictionary<string, int>(),
                Timeline = new Timeline(),
                RoutinePreferences = new AttackRoutinePreferences()
            };

            if (includeFeats) {
                foreach (var fa in character.feats) {
                    int slotLevel = GetFeatSlotLevel(fa.Slot);
                    if (slotLevel > 0 && slotLevel <= level) {
                        if (validatingSlot != null && fa.Slot.Equals(validatingSlot)) {
                            sliced.feats.Add(new FeatAssignment(fa.Slot, fa.Feat));
                        } else {
                            sliced.feats.Add(new FeatAssignment(fa.Slot, fa.Feat, fa.Choices));
                        }
                    }
                }
            }

            var slicedClassLevelCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cls in sliced.classLevels) {
                if (!string.IsNullOrEmpty(cls)) {
                    slicedClassLevelCounts[cls] = slicedClassLevelCounts.TryGetValue(cls, out int c) ? c + 1 : 1;
                }
            }

            foreach (var kvp in character.Subsystems) {
                var subState = new SubsystemState();
                foreach (var pool in kvp.Value.Pools) {
                    subState.Pools[pool.Key] = pool.Value;
                }
                foreach (var slotGrp in kvp.Value.Slots) {
                    var slotsList = new List<SubsystemSlot>();
                    int grantMatchIndex = 0;
                    bool isTargetGroup = string.IsNullOrEmpty(validatingSlotGroup) || string.Equals(slotGrp.Key, validatingSlotGroup, StringComparison.OrdinalIgnoreCase);
                    foreach (var s in slotGrp.Value) {
                        if (validatingSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(validatingSlot)) {
                            if (validatingSlotIndex.HasValue) {
                                bool isExactSlot = isTargetGroup && grantMatchIndex == validatingSlotIndex.Value;
                                grantMatchIndex++;
                                if (isExactSlot) {
                                    continue;
                                }
                            } else if (validatingSlot.Kind != SlotKind.Class) {
                                continue;
                            }
                        }
                        if (s.IsGrantedByEquippedItem) {
                            if (includeEquipped) {
                                slotsList.Add(new SubsystemSlot(s.Element, s.State, s.Source, s.GrantSlot, s.Level, s.MinimumPrerequisiteCount));
                            }
                        } else if (s.GrantSlot != null) {
                            int slotLevel = GetFeatSlotLevel(s.GrantSlot);
                            if (slotLevel > 0 && slotLevel <= level) {
                                slotsList.Add(new SubsystemSlot(s.Element, s.State, s.Source, s.GrantSlot, s.Level, s.MinimumPrerequisiteCount));
                            }
                        } else {
                            if (level > 0 && (string.IsNullOrEmpty(s.Source) || sliced.classLevels.Contains(s.Source, StringComparer.OrdinalIgnoreCase))) {
                                slotsList.Add(new SubsystemSlot(s.Element, s.State, s.Source, s.GrantSlot, s.Level, s.MinimumPrerequisiteCount));
                            }
                        }
                    }
                    subState.Slots[slotGrp.Key] = slotsList;
                }

                if (kvp.Value.Swaps.Count > 0) {
                    var subDef = catalog.GetSubsystem(kvp.Key);
                    var toRevert = new List<SubsystemSwap>();
                    for (int i = 0; i < kvp.Value.Swaps.Count; i++) {
                        var swap = kvp.Value.Swaps[i];
                        int k = slicedClassLevelCounts.TryGetValue(swap.Source, out int count) ? count : 0;
                        if (swap.ClassLevel <= k) {
                            subState.Swaps.Add(new SubsystemSwap(swap.SlotGroup, swap.Source, swap.ClassLevel, swap.OldElement, swap.NewElement));
                        } else {
                            toRevert.Add(swap);
                        }
                    }

                    for (int i = toRevert.Count - 1; i >= 0; i--) {
                        var swap = toRevert[i];
                        if (subState.Slots.TryGetValue(swap.SlotGroup, out var groupSlots)) {
                            string defaultState = (subDef != null && subDef.SlotGroups.TryGetValue(swap.SlotGroup, out var gDef))
                                ? gDef.DefaultState
                                : "";
                            for (int j = 0; j < groupSlots.Count; j++) {
                                var s = groupSlots[j];
                                if (s.GrantSlot != null &&
                                    s.GrantSlot.Kind == SlotKind.Class &&
                                    string.Equals(s.GrantSlot.Source, swap.Source, StringComparison.OrdinalIgnoreCase) &&
                                    s.GrantSlot.Level < swap.ClassLevel &&
                                    string.Equals(s.Element, swap.NewElement, StringComparison.OrdinalIgnoreCase)) {
                                    groupSlots[j] = new SubsystemSlot(swap.OldElement, defaultState, s.Source, s.GrantSlot);
                                    break;
                                }
                            }
                        }
                    }
                }

                sliced.Subsystems[kvp.Key] = subState;
            }

            if (overlayAssignments != null && level > 0) {
                foreach (var overlay in overlayAssignments) {
                    int slotLevel = GetFeatSlotLevel(overlay.Slot);
                    if (slotLevel <= 0 || slotLevel <= level) {
                        var existing = sliced.feats.FirstOrDefault(fa => fa.Slot.Equals(overlay.Slot));
                        if (existing != null) {
                            existing.Feat = overlay.Feat;
                            existing.Choices.Clear();
                            if (validatingSlot == null || !overlay.Slot.Equals(validatingSlot)) {
                                foreach (var c in overlay.Choices) {
                                    existing.Choices[c.Key] = c.Value;
                                }
                            } else if (overlay.Choices.TryGetValue("class", out var chosenClass)) {
                                existing.Choices["class"] = chosenClass;
                            }
                        } else {
                            var choices = (validatingSlot != null && overlay.Slot.Equals(validatingSlot))
                                ? (overlay.Choices.TryGetValue("class", out var chosenClass) ? new Dictionary<string, string> { ["class"] = chosenClass } : new Dictionary<string, string>())
                                : overlay.Choices;
                            sliced.feats.Add(new FeatAssignment(overlay.Slot, overlay.Feat, choices));
                        }
                    }
                }
            }

            if (currentChoices != null && level > 0) {
                foreach (var kvp in currentChoices) {
                    if (string.IsNullOrWhiteSpace(kvp.Key) || string.IsNullOrWhiteSpace(kvp.Value)) {
                        continue;
                    }
                    if (catalog.Subsystems != null) {
                        foreach (var subDef in catalog.Subsystems.Values) {
                            if (subDef.Elements.TryGetValue(kvp.Value, out var elem) && elem != null) {
                                string? targetGroup = subDef.SlotGroups.Keys.FirstOrDefault(g => {
                                    subDef.SlotGroups.TryGetValue(g, out var gDef);
                                    return gDef != null && (string.IsNullOrEmpty(gDef.Filter) || elem.MatchesFilter(gDef.Filter, subDef));
                                });
                                if (!string.IsNullOrEmpty(targetGroup)) {
                                    if (!sliced.Subsystems.TryGetValue(subDef.Id, out var subState)) {
                                        subState = new SubsystemState();
                                        sliced.Subsystems[subDef.Id] = subState;
                                    }
                                    if (!subState.Slots.TryGetValue(targetGroup, out var slotList)) {
                                        slotList = new List<SubsystemSlot>();
                                        subState.Slots[targetGroup] = slotList;
                                    }
                                    string source = sliced.classLevels.FirstOrDefault(c => IsClassEligible(c, subDef.Id)) ?? "Feats";
                                    string defaultState = subDef.SlotGroups[targetGroup].DefaultState;
                                    slotList.Add(new SubsystemSlot(elem.Name, defaultState, source, null));
                                }
                            }
                        }
                    }
                }
            }

            var snapSession = new CharacterSession(sliced, catalog);

            foreach (var engine in snapSession._subsystems.Values) {
                engine.TrimSlotsToCapacity();
            }

            return snapSession;
        }
    }
}
