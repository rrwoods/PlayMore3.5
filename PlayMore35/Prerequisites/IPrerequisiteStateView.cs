using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Prerequisites {
    internal interface IPrerequisiteStateView {
        int GetStatValue(string statName);
        bool HasFeat(string featName, string? choice = null);
        bool HasFeature(string featureName);
        bool HasWeaponProficiency(string target);
        bool HasArmorProficiency(string target);
        bool HasShieldProficiency(string target);
        string Race { get; }
        IReadOnlyList<string> Subtypes { get; }
        string Alignment { get; }
    }

    internal sealed class SessionStateView : IPrerequisiteStateView {
        private readonly PhysicalState _physical;
        private readonly DynamicState _dynamic;
        private readonly IRulesCatalog _catalog;

        public SessionStateView(PhysicalState physical, DynamicState dynamic, IRulesCatalog catalog) {
            _physical = physical ?? throw new ArgumentNullException(nameof(physical));
            _dynamic = dynamic ?? throw new ArgumentNullException(nameof(dynamic));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public int GetStatValue(string statName) {
            if (string.IsNullOrWhiteSpace(statName)) {
                return 0;
            }

            if (_dynamic.Effects.stats.TryGetValue(statName, out var exactStat)) {
                return exactStat.GetValue(_dynamic.Effects, _dynamic.EquippedItems).value;
            }

            foreach (var kvp in _dynamic.Effects.stats) {
                if (string.Equals(kvp.Key, statName, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value.GetValue(_dynamic.Effects, _dynamic.EquippedItems).value;
                }
            }

            return 0;
        }

        public bool HasFeat(string featName, string? choice = null) {
            if (string.IsNullOrWhiteSpace(featName)) {
                return false;
            }

            bool requiresChoice = choice != null;
            if (requiresChoice && string.IsNullOrWhiteSpace(choice)) {
                return false;
            }

            foreach (var assignment in _physical.Character.feats) {
                if (!string.Equals(assignment.Feat, featName, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                if (!requiresChoice) {
                    return true;
                }

                if (assignment.Choices != null && assignment.Choices.Values.Any(v =>
                    !string.IsNullOrWhiteSpace(v) &&
                    string.Equals(v.Trim(), choice!.Trim(), StringComparison.OrdinalIgnoreCase))) {
                    return true;
                }
            }

            return false;
        }

        public bool HasFeature(string featureName) {
            if (string.IsNullOrWhiteSpace(featureName)) {
                return false;
            }
            return _dynamic.ClassProgression.HasFeature(featureName);
        }

        public bool HasWeaponProficiency(string target) {
            if (string.IsNullOrWhiteSpace(target)) {
                return false;
            }

            string trimmed = target.Trim();
            if (string.Equals(trimmed, "simple", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.Proficient(_dynamic.EquippedItems, new Attack(string.Empty, 0, proficiency: Weapon.Proficiency.SIMPLE));
            }
            if (string.Equals(trimmed, "martial", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.Proficient(_dynamic.EquippedItems, new Attack(string.Empty, 0, proficiency: Weapon.Proficiency.MARTIAL));
            }
            if (string.Equals(trimmed, "exotic", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.Proficient(_dynamic.EquippedItems, new Attack(string.Empty, 0, proficiency: Weapon.Proficiency.EXOTIC));
            }

            Weapon? weapon = FindWeapon(trimmed);
            if (weapon != null) {
                bool familiar = _dynamic.Effects.Familiar(_dynamic.EquippedItems, weapon.Name);
                var proficiency = familiar ? Weapon.Proficiency.MARTIAL : weapon.GetProficiency();
                var probe = new Attack(
                    weapon.Name,
                    0,
                    weaponTags: weapon.Tags,
                    proficiency: proficiency,
                    effort: weapon.EffortCategory);
                return _dynamic.Effects.Proficient(_dynamic.EquippedItems, probe);
            }

            var fallbackProbe = new Attack(trimmed, 0, proficiency: Weapon.Proficiency.EXOTIC);
            return _dynamic.Effects.Proficient(_dynamic.EquippedItems, fallbackProbe);
        }

        public bool HasArmorProficiency(string target) {
            if (string.IsNullOrWhiteSpace(target)) {
                return false;
            }

            string trimmed = target.Trim();
            if (string.Equals(trimmed, "light", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.HasArmorProficiency(_dynamic.EquippedItems, Armor.WeightCategory.LIGHT);
            }
            if (string.Equals(trimmed, "medium", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.HasArmorProficiency(_dynamic.EquippedItems, Armor.WeightCategory.MEDIUM);
            }
            if (string.Equals(trimmed, "heavy", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.HasArmorProficiency(_dynamic.EquippedItems, Armor.WeightCategory.HEAVY);
            }

            Armor? armor = FindArmor(trimmed);
            if (armor != null) {
                return armor.Exotic
                    ? _dynamic.Effects.HasExoticArmorProficiency(_dynamic.EquippedItems, armor.Name)
                    : _dynamic.Effects.HasArmorProficiency(_dynamic.EquippedItems, armor.Type);
            }

            return _dynamic.Effects.HasExoticArmorProficiency(_dynamic.EquippedItems, trimmed);
        }

        public bool HasShieldProficiency(string target) {
            if (string.IsNullOrWhiteSpace(target)) {
                return false;
            }

            string trimmed = target.Trim();
            if (string.Equals(trimmed, "normal", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "shield", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.HasShieldProficiency(_dynamic.EquippedItems, tower: false);
            }
            if (string.Equals(trimmed, "tower", StringComparison.OrdinalIgnoreCase)) {
                return _dynamic.Effects.HasShieldProficiency(_dynamic.EquippedItems, tower: true);
            }

            Shield? shield = FindShield(trimmed);
            if (shield != null) {
                if (shield.Exotic) {
                    return _dynamic.Effects.HasExoticShieldProficiency(_dynamic.EquippedItems, shield.Name);
                }
                return _dynamic.Effects.HasShieldProficiency(_dynamic.EquippedItems, tower: shield.Tower);
            }

            return _dynamic.Effects.HasExoticShieldProficiency(_dynamic.EquippedItems, trimmed);
        }

        public string Race => (_physical.Character.race ?? string.Empty).Trim();

        public IReadOnlyList<string> Subtypes => _dynamic.Effects.SubTypes;

        public string Alignment => (_physical.Character.alignment ?? string.Empty).Trim();

        private Weapon? FindWeapon(string name) {
            if (_catalog.Weapons.TryGetValue(name, out var exact)) {
                return exact;
            }
            foreach (var kvp in _catalog.Weapons) {
                if (string.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }

        private Armor? FindArmor(string name) {
            if (_catalog.Armors.TryGetValue(name, out var exact)) {
                return exact;
            }
            foreach (var kvp in _catalog.Armors) {
                if (string.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }

        private Shield? FindShield(string name) {
            if (_catalog.Shields.TryGetValue(name, out var exact)) {
                return exact;
            }
            foreach (var kvp in _catalog.Shields) {
                if (string.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }
    }
}
