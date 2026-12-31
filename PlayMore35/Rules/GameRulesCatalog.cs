using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Rules {
    public class GameRulesCatalog : IRulesCatalog {
        private readonly string? saveDir;

        public IReadOnlyDictionary<string, Race> Races { get; private set; } = new Dictionary<string, Race>();
        public IReadOnlyDictionary<string, CharacterClass> Classes { get; private set; } = new Dictionary<string, CharacterClass>();
        public IReadOnlyDictionary<string, ClassVariant> ClassVariants { get; private set; } = new Dictionary<string, ClassVariant>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyDictionary<string, SubstitutionLevelSet> SubstitutionLevels { get; private set; } = new Dictionary<string, SubstitutionLevelSet>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyDictionary<string, FeatureModification> FeatureModifications { get; private set; } = new Dictionary<string, FeatureModification>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyDictionary<string, SubsystemElement> Feats { get; private set; } = new Dictionary<string, SubsystemElement>();
        public IReadOnlyDictionary<string, Weapon> Weapons { get; private set; } = new Dictionary<string, Weapon>();
        public IReadOnlyDictionary<string, Armor> Armors { get; private set; } = new Dictionary<string, Armor>();
        public IReadOnlyDictionary<string, Shield> Shields { get; private set; } = new Dictionary<string, Shield>();
        public IReadOnlyDictionary<string, WeaponProperty> WeaponProperties { get; private set; } = new Dictionary<string, WeaponProperty>();
        public IReadOnlyDictionary<string, ArmorProperty> ArmorProperties { get; private set; } = new Dictionary<string, ArmorProperty>();
        public IReadOnlyDictionary<string, Item> Items { get; private set; } = new Dictionary<string, Item>();
        public IReadOnlyDictionary<string, ExternalEffect> ExternalEffects { get; private set; } = new Dictionary<string, ExternalEffect>();
        public IReadOnlyDictionary<string, SubsystemDefinition> Subsystems { get; private set; } = new Dictionary<string, SubsystemDefinition>();

        public IReadOnlyDictionary<string, int> CoreFeatSlots { get; private set; } = new Dictionary<string, int>();
        public IReadOnlyList<Statistic> CoreStats { get; private set; } = new List<Statistic>();
        public IReadOnlyList<Effect> CoreEffects { get; private set; } = new List<Effect>();
        public IReadOnlyDictionary<string, FlagDefinition> CoreFlags { get; private set; } = new Dictionary<string, FlagDefinition>();
        public IReadOnlyDictionary<string, ParameterDefinition> CoreParameters { get; private set; } = new Dictionary<string, ParameterDefinition>();
        public JToken CoreRulesJson { get; private set; } = new JObject();

        private static readonly Lazy<GameRulesCatalog> DefaultCatalog = new Lazy<GameRulesCatalog>(() => new GameRulesCatalog(null, true));

        public GameRulesCatalog(string? customSaveDir = null) {
            saveDir = customSaveDir;

            if (customSaveDir == null) {
                var def = DefaultCatalog.Value;
                CoreRulesJson = def.CoreRulesJson;
                CoreFeatSlots = def.CoreFeatSlots;
                CoreStats = def.CoreStats;
                CoreEffects = def.CoreEffects;
                CoreFlags = def.CoreFlags;
                CoreParameters = def.CoreParameters;
                Races = def.Races;
                Classes = def.Classes;
                ClassVariants = def.ClassVariants;
                SubstitutionLevels = def.SubstitutionLevels;
                FeatureModifications = def.FeatureModifications;
                Feats = def.Feats;
                Weapons = def.Weapons;
                Armors = def.Armors;
                Shields = def.Shields;
                WeaponProperties = def.WeaponProperties;
                ArmorProperties = def.ArmorProperties;
                Items = def.Items;
                ExternalEffects = def.ExternalEffects;
                Subsystems = def.Subsystems;
                return;
            }

            if (!Directory.Exists(saveDir)) {
                Directory.CreateDirectory(saveDir);
            }
            LoadFromResourcesOrSaveDir();
        }

        private GameRulesCatalog(string? customSaveDir, bool forceLoad) {
            saveDir = customSaveDir;
            LoadFromResourcesOrSaveDir();
        }

        private void LoadFromResourcesOrSaveDir() {
            // 1. Core Rules
            var rulesJson = (JObject)GetResource(Properties.Resources.rules, "rules.json");
            CoreRulesJson = rulesJson;

            var featSlots = new Dictionary<string, int>();
            foreach (JProperty featSlot in rulesJson.GetRequiredObject("feats").Properties()) {
                featSlots[featSlot.Name] = (int)featSlot.Value;
            }
            CoreFeatSlots = new ReadOnlyDictionary<string, int>(featSlots);

            CoreStats = rulesJson.GetRequiredArray("stats").Select(x => new Statistic((JObject)x)).ToList().AsReadOnly();
            CoreEffects = rulesJson.GetRequiredArray("effects").Select(x => new Effect((JObject)x)).ToList().AsReadOnly();

            var flags = rulesJson.GetRequiredArray("flags").Select(x => new FlagDefinition((JObject)x)).ToDictionary(x => x.Name);
            CoreFlags = new ReadOnlyDictionary<string, FlagDefinition>(flags);

            var parameters = rulesJson.GetRequiredArray("parameters").Select(x => new ParameterDefinition((JObject)x)).ToDictionary(x => x.Name);
            CoreParameters = new ReadOnlyDictionary<string, ParameterDefinition>(parameters);

            // 2. Races
            var races = GetResource(Properties.Resources.races, "races.json")
                .Select(x => new Race((JObject)x))
                .ToDictionary(x => x.Name);
            races[""] = new Race();
            Races = new ReadOnlyDictionary<string, Race>(races);

            // 3. Classes
            var classes = GetResource(Properties.Resources.classes, "classes.json")
                .Select(x => new CharacterClass((JObject)x))
                .ToDictionary(x => x.Name);
            classes[Character.DEFAULT_CLASS] = CreatePlaceholderClass();
            Classes = new ReadOnlyDictionary<string, CharacterClass>(classes);

            // 3b. Class Variants
            var variants = new Dictionary<string, ClassVariant>(StringComparer.OrdinalIgnoreCase);
            var variantsToken = GetResource(Properties.Resources.class_variants, "class_variants.json");
            if (variantsToken is JArray variantsArr) {
                foreach (var vObj in variantsArr.OfType<JObject>()) {
                    var variant = new ClassVariant(vObj);
                    if (!string.IsNullOrWhiteSpace(variant.Id)) {
                        variants[variant.Id] = variant;
                    }
                }
            }
            ClassVariants = new ReadOnlyDictionary<string, ClassVariant>(variants);

            // 3c. Substitution Levels
            var subLevels = new Dictionary<string, SubstitutionLevelSet>(StringComparer.OrdinalIgnoreCase);
            var subLevelsToken = GetResource(Properties.Resources.substitution_levels, "substitution_levels.json");
            if (subLevelsToken is JArray subLevelsArr) {
                foreach (var sObj in subLevelsArr.OfType<JObject>()) {
                    var subSet = new SubstitutionLevelSet(sObj);
                    if (!string.IsNullOrWhiteSpace(subSet.Id)) {
                        subLevels[subSet.Id] = subSet;
                    }
                }
            }
            SubstitutionLevels = new ReadOnlyDictionary<string, SubstitutionLevelSet>(subLevels);

            // 3d. Feature Modifications (ACFs & CFVs)
            var featMods = new Dictionary<string, FeatureModification>(StringComparer.OrdinalIgnoreCase);
            var featModsToken = GetResource(Properties.Resources.feature_modifications, "feature_modifications.json");
            if (featModsToken is JArray featModsArr) {
                foreach (var fmObj in featModsArr.OfType<JObject>()) {
                    var featMod = new FeatureModification(fmObj);
                    if (!string.IsNullOrWhiteSpace(featMod.Id)) {
                        featMods[featMod.Id] = featMod;
                    }
                }
            }
            FeatureModifications = new ReadOnlyDictionary<string, FeatureModification>(featMods);

            // 4. Feats
            var feats = GetResource(Properties.Resources.feats, "feats.json")
                .Select(x => new SubsystemElement((JObject)x))
                .ToDictionary(x => x.Name);
            Feats = new ReadOnlyDictionary<string, SubsystemElement>(feats);

            // 5. Weapons
            var weapons = GetResource(Properties.Resources.weapons, "weapons.json")
                .Select(x => new Weapon((JObject)x))
                .ToDictionary(x => x.Name);
            Weapons = new ReadOnlyDictionary<string, Weapon>(weapons);

            // 6. Armor & Shields
            var armor = GetResource(Properties.Resources.armor, "armor.json")
                .Select(x => new Armor((JObject)x))
                .ToDictionary(x => x.Name);
            Armors = new ReadOnlyDictionary<string, Armor>(armor);

            var shields = GetResource(Properties.Resources.shields, "shields.json")
                .Select(x => new Shield((JObject)x))
                .ToDictionary(x => x.Name);
            Shields = new ReadOnlyDictionary<string, Shield>(shields);

            // 7. Weapon & Armor Properties
            var weaponProps = GetResource(Properties.Resources.weaponProperties, "weaponProperties.json")
                .Select(x => new WeaponProperty((JObject)x))
                .ToDictionary(x => x.Name);
            WeaponProperties = new ReadOnlyDictionary<string, WeaponProperty>(weaponProps);

            var armorProps = GetResource(Properties.Resources.armorProperties, "armorProperties.json")
                .Select(x => new ArmorProperty((JObject)x))
                .ToDictionary(x => x.Name);
            ArmorProperties = new ReadOnlyDictionary<string, ArmorProperty>(armorProps);

            // 8. Items
            var items = GetResource(Properties.Resources.items, "items.json")
                .Select(x => new Item((JObject)x))
                .ToDictionary(x => x.ItemEffect.Name);
            Items = new ReadOnlyDictionary<string, Item>(items);

            // 9. External Effects
            var external = GetResource(Properties.Resources.external, "external.json")
                .Select(x => new ExternalEffect((JObject)x))
                .ToDictionary(x => x.Effect.Name);
            ExternalEffects = new ReadOnlyDictionary<string, ExternalEffect>(external);

            // 10. Subsystems
            var subsystemsMap = new Dictionary<string, SubsystemDefinition>(StringComparer.OrdinalIgnoreCase);
            var maneuversToken = GetResource(Properties.Resources.maneuvers, "maneuvers.json");

            if (maneuversToken is JObject maneuversObj) {
                var martialDef = new SubsystemDefinition(maneuversObj);
                subsystemsMap[martialDef.Id] = martialDef;
            }

            var vestigesToken = GetResource(Properties.Resources.vestiges, "vestiges.json");

            if (vestigesToken is JObject vestigesObj) {
                var pactDef = new SubsystemDefinition(vestigesObj);
                subsystemsMap[pactDef.Id] = pactDef;
            }

            var subsystemsToken = GetResource(Properties.Resources.subsystems, "subsystems.json");
            if (subsystemsToken is JArray subsystemsArr) {
                foreach (var subObj in subsystemsArr.OfType<JObject>()) {
                    var subDef = new SubsystemDefinition(subObj);
                    if (!string.IsNullOrEmpty(subDef.Id)) {
                        subsystemsMap[subDef.Id] = subDef;
                    }
                }
            }

            Subsystems = new ReadOnlyDictionary<string, SubsystemDefinition>(subsystemsMap);
        }

        private JToken GetResource(byte[] resource, string altFilename) {
            string json;
            if (saveDir != null) {
                string savePath = Path.Combine(saveDir, altFilename);
                if (File.Exists(savePath)) {
                    json = File.ReadAllText(savePath);
                } else {
                    json = Encoding.UTF8.GetString(resource).TrimStart('\uFEFF');
                    File.WriteAllText(savePath, json);
                }
            } else {
                json = Encoding.UTF8.GetString(resource).TrimStart('\uFEFF');
            }
            return JToken.Parse(json);
        }

        private static bool TryFindEntity<T>(IReadOnlyDictionary<string, T> dictionary, string name, Func<T, string> nameSelector, [NotNullWhen(true)] out T? entity) where T : class {
            if (string.IsNullOrEmpty(name)) {
                entity = null;
                return false;
            }
            if (dictionary.TryGetValue(name, out var exact)) {
                entity = exact;
                return true;
            }
            var matched = dictionary.Values.FirstOrDefault(x => string.Equals(nameSelector(x), name, StringComparison.OrdinalIgnoreCase));
            if (matched != null) {
                entity = matched;
                return true;
            }
            entity = null;
            return false;
        }

        public bool TryGetRace(string name, [NotNullWhen(true)] out Race? result) {
            if (string.IsNullOrEmpty(name)) {
                result = Races[""];
                return true;
            }
            return TryFindEntity(Races, name, x => x.Name, out result);
        }

        public Race GetRace(string name) {
            if (TryGetRace(name, out var race)) {
                return race;
            }
            throw new KeyNotFoundException($"Race '{name}' was not found in the rules catalog.");
        }

        public bool TryGetClass(string name, [NotNullWhen(true)] out CharacterClass? result) =>
            TryFindEntity(Classes, name, x => x.Name, out result);

        public CharacterClass GetClass(string name) {
            if (TryGetClass(name, out var cls)) {
                return cls;
            }
            throw new KeyNotFoundException($"Class '{name}' was not found in the rules catalog.");
        }

        public bool TryGetClassVariant(string id, [NotNullWhen(true)] out ClassVariant? result) {
            if (!string.IsNullOrWhiteSpace(id) && ClassVariants.TryGetValue(id, out var exact)) {
                result = exact;
                return true;
            }
            result = null;
            return false;
        }

        public ClassVariant GetClassVariant(string id) {
            if (TryGetClassVariant(id, out var variant)) {
                return variant;
            }
            throw new KeyNotFoundException($"ClassVariant '{id}' was not found in the rules catalog.");
        }

        public IReadOnlyList<ClassVariant> GetClassVariantsForClass(string baseClassName) {
            if (string.IsNullOrWhiteSpace(baseClassName)) {
                return Array.Empty<ClassVariant>();
            }
            return ClassVariants.Values
                .Where(v => string.Equals(v.BaseClass, baseClassName, StringComparison.OrdinalIgnoreCase))
                .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        public bool TryGetSubstitutionLevel(string id, [NotNullWhen(true)] out SubstitutionLevelSet? result) {
            if (!string.IsNullOrWhiteSpace(id) && SubstitutionLevels.TryGetValue(id, out var exact)) {
                result = exact;
                return true;
            }
            result = null;
            return false;
        }

        public SubstitutionLevelSet GetSubstitutionLevel(string id) {
            if (TryGetSubstitutionLevel(id, out var subSet)) {
                return subSet;
            }
            throw new KeyNotFoundException($"SubstitutionLevelSet '{id}' was not found in the rules catalog.");
        }

        public IReadOnlyList<SubstitutionLevelSet> GetSubstitutionLevelsForClassAtLevel(string baseClassName, int classLevel) {
            if (string.IsNullOrWhiteSpace(baseClassName) || classLevel < 1) {
                return Array.Empty<SubstitutionLevelSet>();
            }
            return SubstitutionLevels.Values
                .Where(s => string.Equals(s.BaseClass, baseClassName, StringComparison.OrdinalIgnoreCase) &&
                            s.Levels.ContainsKey(classLevel))
                .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        public bool TryGetFeatureModification(string id, [NotNullWhen(true)] out FeatureModification? result) {
            if (!string.IsNullOrWhiteSpace(id) && FeatureModifications.TryGetValue(id, out var exact)) {
                result = exact;
                return true;
            }
            result = null;
            return false;
        }

        public FeatureModification GetFeatureModification(string id) {
            if (TryGetFeatureModification(id, out var mod)) {
                return mod;
            }
            throw new KeyNotFoundException($"FeatureModification '{id}' was not found in the rules catalog.");
        }

        public IReadOnlyList<FeatureModification> GetFeatureModificationsForClassAtLevel(string baseClassName, int classLevel) {
            if (string.IsNullOrWhiteSpace(baseClassName) || classLevel < 1) {
                return Array.Empty<FeatureModification>();
            }
            return FeatureModifications.Values
                .Where(m => m.MatchesClassAndLevel(baseClassName, classLevel))
                .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        public bool TryGetFeat(string name, [NotNullWhen(true)] out SubsystemElement? result) =>
            TryFindEntity(Feats, name, x => x.Name, out result);

        public SubsystemElement GetFeat(string name) {
            if (TryGetFeat(name, out var feat)) {
                return feat;
            }
            throw new KeyNotFoundException($"Feat '{name}' was not found in the rules catalog.");
        }

        public SubsystemElement? FindFeatByChoiceDescriptor(ChoiceDescriptor descriptor) {
            if (descriptor == null) return null;
            return Feats.Values.FirstOrDefault(f => f.Choices.Any(c => c == descriptor || (c.Id == descriptor.Id && string.Equals(c.Domain, descriptor.Domain, StringComparison.OrdinalIgnoreCase))));
        }

        public bool TryGetWeapon(string name, [NotNullWhen(true)] out Weapon? result) =>
            TryFindEntity(Weapons, name, x => x.Name, out result);

        public Weapon GetWeapon(string name) {
            if (TryGetWeapon(name, out var weapon)) {
                return weapon;
            }
            throw new KeyNotFoundException($"Weapon '{name}' was not found in the rules catalog.");
        }

        public bool TryGetArmor(string name, [NotNullWhen(true)] out Armor? result) =>
            TryFindEntity(Armors, name, x => x.Name, out result);

        public Armor GetArmor(string name) {
            if (TryGetArmor(name, out var armor)) {
                return armor;
            }
            throw new KeyNotFoundException($"Armor '{name}' was not found in the rules catalog.");
        }

        public bool TryGetShield(string name, [NotNullWhen(true)] out Shield? result) =>
            TryFindEntity(Shields, name, x => x.Name, out result);

        public Shield GetShield(string name) {
            if (TryGetShield(name, out var shield)) {
                return shield;
            }
            throw new KeyNotFoundException($"Shield '{name}' was not found in the rules catalog.");
        }

        public bool TryGetWeaponProperty(string name, [NotNullWhen(true)] out WeaponProperty? result) =>
            TryFindEntity(WeaponProperties, name, x => x.Name, out result);

        public WeaponProperty GetWeaponProperty(string name) {
            if (TryGetWeaponProperty(name, out var prop)) {
                return prop;
            }
            throw new KeyNotFoundException($"WeaponProperty '{name}' was not found in the rules catalog.");
        }

        public bool TryGetArmorProperty(string name, [NotNullWhen(true)] out ArmorProperty? result) =>
            TryFindEntity(ArmorProperties, name, x => x.Name, out result);

        public ArmorProperty GetArmorProperty(string name) {
            if (TryGetArmorProperty(name, out var prop)) {
                return prop;
            }
            throw new KeyNotFoundException($"ArmorProperty '{name}' was not found in the rules catalog.");
        }

        public bool TryGetItem(string name, [NotNullWhen(true)] out Item? result) =>
            TryFindEntity(Items, name, x => x.ItemEffect?.Name ?? "", out result);

        public Item GetItem(string name) {
            if (TryGetItem(name, out var item)) {
                return item;
            }
            throw new KeyNotFoundException($"Item '{name}' was not found in the rules catalog.");
        }

        public bool TryGetExternalEffect(string name, [NotNullWhen(true)] out ExternalEffect? result) =>
            TryFindEntity(ExternalEffects, name, x => x.Effect?.Name ?? "", out result);

        public ExternalEffect GetExternalEffect(string name) {
            if (TryGetExternalEffect(name, out var ext)) {
                return ext;
            }
            throw new KeyNotFoundException($"ExternalEffect '{name}' was not found in the rules catalog.");
        }

        public bool TryGetSubsystem(string name, [NotNullWhen(true)] out SubsystemDefinition? result) {
            if (!string.IsNullOrEmpty(name) && Subsystems.TryGetValue(name, out var s)) {
                result = s;
                return true;
            }
            result = null;
            return false;
        }

        public SubsystemDefinition GetSubsystem(string name) {
            if (TryGetSubsystem(name, out var s)) {
                return s;
            }
            throw new KeyNotFoundException($"Subsystem '{name}' was not found in the rules catalog.");
        }

        public string ResolveTemplate(string template, IReadOnlyDictionary<string, object> choices) =>
            ResolveTemplateInternal(template, choices);

        internal static string ResolveTemplateInternal(string template, IReadOnlyDictionary<string, object> choices) {
            if (string.IsNullOrEmpty(template)) return "";
            if (!template.Contains("${")) return template;

            object? GetChoice(string key) {
                if (choices == null) return null;
                if (choices.TryGetValue(key, out var val)) return val;
                var kvp = choices.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
                if (kvp.Value != null) return kvp.Value;
                var prefixedKvp = choices.FirstOrDefault(x => x.Key.EndsWith(":" + key, StringComparison.OrdinalIgnoreCase));
                if (prefixedKvp.Value != null) return prefixedKvp.Value;
                return null;
            }

            return System.Text.RegularExpressions.Regex.Replace(template, @"\$\{([^}]+)\}", match => {
                string path = match.Groups[1].Value.Trim();
                if (string.IsNullOrEmpty(path)) return "";

                string[] parts = path.Split('.');
                object? current = GetChoice(parts[0]);
                if (current == null) return "";

                for (int i = 1; i < parts.Length; i++) {
                    if (current is IPropertyProvider provider) {
                        if (provider.Properties != null && provider.Properties.TryGetValue(parts[i], out var nextVal)) {
                            current = nextVal;
                        } else {
                            return "";
                        }
                    } else {
                        return "";
                    }
                }

                return current?.ToString() ?? "";
            });
        }

        public IEnumerable<string> ChoicesForKey(string choiceDescription) =>
            EvaluateChoicesForKey(this, choiceDescription);

        internal static IEnumerable<string> EvaluateChoicesForKey(IRulesCatalog catalog, string choiceDescription) {
            if (catalog == null || string.IsNullOrWhiteSpace(choiceDescription)) {
                return Enumerable.Empty<string>();
            }

            string query = NormalizeChoiceQuery(choiceDescription.Trim());
            if (string.Equals(query, "school of magic", StringComparison.OrdinalIgnoreCase)) {
                return SCHOOLS_OF_MAGIC;
            }

            int colonIdx = query.IndexOf(':');
            string root = colonIdx >= 0 ? query.Substring(0, colonIdx).Trim() : query;
            string remainder = colonIdx >= 0 ? query.Substring(colonIdx + 1).Trim() : "";

            if (string.Equals(root, "weapons", StringComparison.OrdinalIgnoreCase)) {
                return QueryWeapons(catalog, remainder);
            }

            if (string.Equals(root, "skills", StringComparison.OrdinalIgnoreCase)) {
                return SKILLS_LIST;
            }

            if (string.Equals(root, "classes", StringComparison.OrdinalIgnoreCase)) {
                return QueryClasses(catalog, remainder);
            }

            if (string.Equals(root, "subsystems", StringComparison.OrdinalIgnoreCase)) {
                return QuerySubsystems(catalog, remainder);
            }

            if (catalog.TryGetSubsystem(query, out var directSubsystem)) {
                return directSubsystem.Elements.Keys
                    .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return Enumerable.Empty<string>();
        }

        private static string NormalizeChoiceQuery(string choiceDescription) {
            if (string.Equals(choiceDescription, "weapon", StringComparison.OrdinalIgnoreCase)) {
                return "weapons";
            }
            if (string.Equals(choiceDescription, "simple weapon", StringComparison.OrdinalIgnoreCase)) {
                return "weapons:proficiency=simple";
            }
            if (string.Equals(choiceDescription, "martial weapon", StringComparison.OrdinalIgnoreCase)) {
                return "weapons:proficiency=martial";
            }
            if (string.Equals(choiceDescription, "exotic weapon", StringComparison.OrdinalIgnoreCase)) {
                return "weapons:proficiency=exotic";
            }
            if (string.Equals(choiceDescription, "hand or light crossbow", StringComparison.OrdinalIgnoreCase)) {
                return "weapons:name=hand crossbow|light crossbow";
            }
            if (string.Equals(choiceDescription, "skill", StringComparison.OrdinalIgnoreCase)) {
                return "skills";
            }
            return choiceDescription;
        }

        private static bool TryParsePropertyFilter(
            string filter,
            out string propertyName,
            out HashSet<string> allowedValues) {
            propertyName = "";
            allowedValues = null!;
            int eqIdx = filter.IndexOf('=');
            if (eqIdx <= 0) {
                return false;
            }

            propertyName = filter.Substring(0, eqIdx).Trim();
            string rawVal = filter.Substring(eqIdx + 1).Trim();
            allowedValues = new HashSet<string>(
                rawVal.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Select(v => v.Trim()),
                StringComparer.OrdinalIgnoreCase);
            return true;
        }

        private static IEnumerable<string> QueryWeapons(IRulesCatalog catalog, string filter) {
            if (catalog.Weapons == null || catalog.Weapons.Count == 0) {
                return Enumerable.Empty<string>();
            }

            IEnumerable<KeyValuePair<string, Weapon>> query = catalog.Weapons;
            if (!string.IsNullOrWhiteSpace(filter)) {
                if (TryParsePropertyFilter(filter, out string prop, out var allowed)) {
                    if (string.Equals(prop, "proficiency", StringComparison.OrdinalIgnoreCase)) {
                        query = query.Where(kvp => allowed.Contains(kvp.Value.GetProficiency().ToString()));
                    } else if (string.Equals(prop, "name", StringComparison.OrdinalIgnoreCase)) {
                        query = query.Where(kvp => allowed.Contains(kvp.Key) || allowed.Contains(kvp.Value.Name));
                    } else {
                        return Enumerable.Empty<string>();
                    }
                } else {
                    return Enumerable.Empty<string>();
                }
            }

            return query
                .Select(kvp => kvp.Key)
                .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static IEnumerable<string> QueryClasses(IRulesCatalog catalog, string filter) {
            if (catalog.Classes == null || catalog.Classes.Count == 0) {
                return Enumerable.Empty<string>();
            }

            IEnumerable<CharacterClass> query = catalog.Classes.Values
                .Where(c => !string.IsNullOrWhiteSpace(c.Name) &&
                            !string.Equals(c.Name, Character.DEFAULT_CLASS, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(filter)) {
                if (TryParsePropertyFilter(filter, out string prop, out var allowed)) {
                    if (string.Equals(prop, "tag", StringComparison.OrdinalIgnoreCase)) {
                        query = query.Where(c => c.Tags != null && c.Tags.Any(t => allowed.Contains(t)));
                    } else if (string.Equals(prop, "subsystem", StringComparison.OrdinalIgnoreCase)) {
                        query = query.Where(c => c.Subsystems != null && allowed.Any(a => c.Subsystems.ContainsKey(a)));
                    } else {
                        return Enumerable.Empty<string>();
                    }
                } else {
                    query = query.Where(c =>
                        (c.Tags != null && c.Tags.Any(t => string.Equals(t, filter, StringComparison.OrdinalIgnoreCase))) ||
                        (c.Subsystems != null && c.Subsystems.ContainsKey(filter)));
                }
            }

            return query
                .Select(c => c.Name)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static IEnumerable<string> QuerySubsystems(IRulesCatalog catalog, string remainder) {
            if (string.IsNullOrWhiteSpace(remainder)) {
                return Enumerable.Empty<string>();
            }

            int colonIdx = remainder.IndexOf(':');
            string subsystemId = colonIdx >= 0 ? remainder.Substring(0, colonIdx).Trim() : remainder;
            string filter = colonIdx >= 0 ? remainder.Substring(colonIdx + 1).Trim() : "";

            if (!catalog.TryGetSubsystem(subsystemId, out var subDef) || subDef.Elements == null) {
                return Enumerable.Empty<string>();
            }

            IEnumerable<SubsystemElement> query = subDef.Elements.Values;
            if (!string.IsNullOrWhiteSpace(filter)) {
                if (TryParsePropertyFilter(filter, out string prop, out var allowed)) {
                    query = query.Where(e =>
                        e.Properties.TryGetValue(prop, out var val) &&
                        val != null &&
                        allowed.Contains(val.ToString() ?? ""));
                } else {
                    query = query.Where(e => e.MatchesFilter(filter, subDef));
                }
            }

            return query
                .Select(e => e.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static CharacterClass CreatePlaceholderClass() {
            var promptFeature = new ClassFeature(
                name: "Choose your class!",
                description: "Select a class from the dropdown above."
            );
            return new CharacterClass(
                name: Character.DEFAULT_CLASS,
                hitDie: 0,
                skillPoints: 0,
                baseAttackBonus: CharacterClass.BonusProgression.NONE,
                baseFortSave: CharacterClass.BonusProgression.NONE,
                baseRefSave: CharacterClass.BonusProgression.NONE,
                baseWillSave: CharacterClass.BonusProgression.NONE,
                classFeatures: Enumerable.Repeat(new[] { promptFeature }, 20)
            );
        }
    }
}
