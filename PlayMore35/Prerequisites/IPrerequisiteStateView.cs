using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Prerequisites {
    internal interface IPrerequisiteStateView {
        int GetStatValue(string statName);
        bool HasFeat(string featName, string? choice = null);
        IReadOnlyList<string> GetFeatChoices(string featName);
        bool HasFeature(string featureName);
        bool HasWeaponProficiency(string target);
        bool HasArmorProficiency(string target);
        bool HasShieldProficiency(string target);
        IReadOnlyList<string> GetProficiencyCandidates(string category);
        string Race { get; }
        IReadOnlyList<string> Subtypes { get; }
        string Alignment { get; }
        int CountSubsystemElements(string subsystemId, string? propertyName, string? propertyValue, CandidateContext candidate);
        bool TryGetSubsystemFloorSpec(
            CandidateContext candidate,
            out string subsystemId,
            out string? propertyName,
            out string? propertyValue,
            out string? unit);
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

        public int GetStatValue(string statName) =>
            PrerequisiteStateViewHelpers.GetStatValue(_dynamic.Effects, _dynamic.EquippedItems, statName);

        public bool HasFeat(string featName, string? choice = null) =>
            PrerequisiteStateViewHelpers.HasFeat(_physical.Character, featName, choice);

        public IReadOnlyList<string> GetFeatChoices(string featName) =>
            PrerequisiteStateViewHelpers.GetFeatChoices(_physical.Character, featName);

        public bool HasFeature(string featureName) {
            if (string.IsNullOrWhiteSpace(featureName)) {
                return false;
            }
            return _dynamic.ClassProgression.HasFeature(featureName);
        }

        public bool HasWeaponProficiency(string target) =>
            PrerequisiteStateViewHelpers.HasWeaponProficiency(_dynamic.Effects, _dynamic.EquippedItems, _catalog, target);

        public bool HasArmorProficiency(string target) =>
            PrerequisiteStateViewHelpers.HasArmorProficiency(_dynamic.Effects, _dynamic.EquippedItems, _catalog, target);

        public bool HasShieldProficiency(string target) =>
            PrerequisiteStateViewHelpers.HasShieldProficiency(_dynamic.Effects, _dynamic.EquippedItems, _catalog, target);

        public IReadOnlyList<string> GetProficiencyCandidates(string category) =>
            PrerequisiteStateViewHelpers.GetProficiencyCandidates(_catalog, category);

        public string Race => (_physical.Character.race ?? string.Empty).Trim();

        public IReadOnlyList<string> Subtypes => _dynamic.Effects.SubTypes;

        public string Alignment => (_physical.Character.alignment ?? string.Empty).Trim();

        public int CountSubsystemElements(string subsystemId, string? propertyName, string? propertyValue, CandidateContext candidate) {
            if (string.IsNullOrWhiteSpace(subsystemId)) {
                return 0;
            }
            if (!_catalog.Subsystems.TryGetValue(subsystemId, out var definition) ||
                !_physical.Character.Subsystems.TryGetValue(subsystemId, out var state)) {
                return 0;
            }

            var env = new SubsystemEnvironment(
                effects: _dynamic.Effects,
                equippedItems: _dynamic.EquippedItems,
                character: _physical.Character,
                catalog: _catalog,
                choiceBindings: _dynamic.ChoiceBindings);
            return PrerequisiteStateViewHelpers.CountBuildableSubsystemElements(
                definition,
                state,
                env,
                propertyName,
                propertyValue,
                candidate);
        }

        public bool TryGetSubsystemFloorSpec(
            CandidateContext candidate,
            out string subsystemId,
            out string? propertyName,
            out string? propertyValue,
            out string? unit) {
            subsystemId = string.Empty;
            propertyName = null;
            propertyValue = null;
            unit = null;
            return false;
        }
    }

    internal static class PrerequisiteStateViewHelpers {
        public static int GetStatValue(EffectPool? effects, Equipped? equipped, string statName) {
            if (effects == null || string.IsNullOrWhiteSpace(statName)) {
                return 0;
            }

            var effectiveEquipped = equipped ?? new Equipped();
            if (effects.stats.TryGetValue(statName, out var exactStat)) {
                return exactStat.GetValue(effects, effectiveEquipped).value;
            }

            foreach (var kvp in effects.stats) {
                if (string.Equals(kvp.Key, statName, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value.GetValue(effects, effectiveEquipped).value;
                }
            }

            return 0;
        }

        public static bool HasFeat(Character? character, string featName, string? choice = null) {
            if (character == null || string.IsNullOrWhiteSpace(featName)) {
                return false;
            }

            bool requiresChoice = choice != null;
            if (requiresChoice && string.IsNullOrWhiteSpace(choice)) {
                return false;
            }

            foreach (var assignment in character.feats) {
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

        public static IReadOnlyList<string> GetFeatChoices(Character? character, string featName) {
            if (character == null || string.IsNullOrWhiteSpace(featName)) {
                return Array.Empty<string>();
            }

            var choices = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var assignment in character.feats) {
                if (!string.Equals(assignment.Feat, featName, StringComparison.OrdinalIgnoreCase) ||
                    assignment.Choices == null) {
                    continue;
                }

                foreach (var val in assignment.Choices.Values) {
                    if (!string.IsNullOrWhiteSpace(val)) {
                        string trimmed = val.Trim();
                        if (seen.Add(trimmed)) {
                            choices.Add(trimmed);
                        }
                    }
                }
            }

            return choices;
        }

        public static bool HasWeaponProficiency(EffectPool? effects, Equipped? equipped, IRulesCatalog? catalog, string target) {
            if (effects == null || string.IsNullOrWhiteSpace(target)) {
                return false;
            }

            var effectiveEquipped = equipped ?? new Equipped();
            string trimmed = target.Trim();
            if (string.Equals(trimmed, "simple", StringComparison.OrdinalIgnoreCase)) {
                return effects.Proficient(effectiveEquipped, new Attack(string.Empty, 0, proficiency: Weapon.Proficiency.SIMPLE));
            }
            if (string.Equals(trimmed, "martial", StringComparison.OrdinalIgnoreCase)) {
                return effects.Proficient(effectiveEquipped, new Attack(string.Empty, 0, proficiency: Weapon.Proficiency.MARTIAL));
            }
            if (string.Equals(trimmed, "exotic", StringComparison.OrdinalIgnoreCase)) {
                return effects.Proficient(effectiveEquipped, new Attack(string.Empty, 0, proficiency: Weapon.Proficiency.EXOTIC));
            }

            Weapon? weapon = FindWeapon(catalog, trimmed);
            if (weapon != null) {
                bool familiar = effects.Familiar(effectiveEquipped, weapon.Name);
                var proficiency = familiar ? Weapon.Proficiency.MARTIAL : weapon.GetProficiency();
                var probe = new Attack(
                    weapon.Name,
                    0,
                    weaponTags: weapon.Tags,
                    proficiency: proficiency,
                    effort: weapon.EffortCategory);
                return effects.Proficient(effectiveEquipped, probe);
            }

            var fallbackProbe = new Attack(trimmed, 0, proficiency: Weapon.Proficiency.EXOTIC);
            return effects.Proficient(effectiveEquipped, fallbackProbe);
        }

        public static bool HasArmorProficiency(EffectPool? effects, Equipped? equipped, IRulesCatalog? catalog, string target) {
            if (effects == null || string.IsNullOrWhiteSpace(target)) {
                return false;
            }

            var effectiveEquipped = equipped ?? new Equipped();
            string trimmed = target.Trim();
            if (string.Equals(trimmed, "light", StringComparison.OrdinalIgnoreCase)) {
                return effects.HasArmorProficiency(effectiveEquipped, Armor.WeightCategory.LIGHT);
            }
            if (string.Equals(trimmed, "medium", StringComparison.OrdinalIgnoreCase)) {
                return effects.HasArmorProficiency(effectiveEquipped, Armor.WeightCategory.MEDIUM);
            }
            if (string.Equals(trimmed, "heavy", StringComparison.OrdinalIgnoreCase)) {
                return effects.HasArmorProficiency(effectiveEquipped, Armor.WeightCategory.HEAVY);
            }

            Armor? armor = FindArmor(catalog, trimmed);
            if (armor != null) {
                return armor.Exotic
                    ? effects.HasExoticArmorProficiency(effectiveEquipped, armor.Name)
                    : effects.HasArmorProficiency(effectiveEquipped, armor.Type);
            }

            return effects.HasExoticArmorProficiency(effectiveEquipped, trimmed);
        }

        public static bool HasShieldProficiency(EffectPool? effects, Equipped? equipped, IRulesCatalog? catalog, string target) {
            if (effects == null || string.IsNullOrWhiteSpace(target)) {
                return false;
            }

            var effectiveEquipped = equipped ?? new Equipped();
            string trimmed = target.Trim();
            if (string.Equals(trimmed, "normal", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "shield", StringComparison.OrdinalIgnoreCase)) {
                return effects.HasShieldProficiency(effectiveEquipped, tower: false);
            }
            if (string.Equals(trimmed, "tower", StringComparison.OrdinalIgnoreCase)) {
                return effects.HasShieldProficiency(effectiveEquipped, tower: true);
            }

            Shield? shield = FindShield(catalog, trimmed);
            if (shield != null) {
                if (shield.Exotic) {
                    return effects.HasExoticShieldProficiency(effectiveEquipped, shield.Name);
                }
                return effects.HasShieldProficiency(effectiveEquipped, tower: shield.Tower);
            }

            return effects.HasExoticShieldProficiency(effectiveEquipped, trimmed);
        }

        public static IReadOnlyList<string> GetProficiencyCandidates(IRulesCatalog? catalog, string category) {
            if (string.IsNullOrWhiteSpace(category)) {
                return Array.Empty<string>();
            }

            var candidates = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddCandidate(string? value) {
                if (!string.IsNullOrWhiteSpace(value)) {
                    string trimmed = value!.Trim();
                    if (seen.Add(trimmed)) {
                        candidates.Add(trimmed);
                    }
                }
            }

            switch (category.Trim().ToLowerInvariant()) {
                case "weapon":
                    if (catalog != null) {
                        foreach (var weapon in catalog.Weapons.Values) {
                            AddCandidate(weapon?.Name);
                        }
                    }
                    break;
                case "armor":
                    AddCandidate("light");
                    AddCandidate("medium");
                    AddCandidate("heavy");
                    if (catalog != null) {
                        foreach (var armor in catalog.Armors.Values) {
                            AddCandidate(armor?.Name);
                        }
                    }
                    break;
                case "shield":
                    AddCandidate("normal");
                    AddCandidate("tower");
                    if (catalog != null) {
                        foreach (var shield in catalog.Shields.Values) {
                            AddCandidate(shield?.Name);
                        }
                    }
                    break;
            }

            return candidates;
        }

        public static int CountBuildableSubsystemElements(
            SubsystemDefinition definition,
            SubsystemState? state,
            SubsystemEnvironment env,
            string? propertyName,
            string? propertyValue,
            CandidateContext candidate) {
            if (definition == null || state == null) {
                return 0;
            }

            var candidates = new List<(SubsystemElement Elem, int PrereqCount, string? OwnPropVal)>();
            string? defPrereqProp = string.IsNullOrWhiteSpace(definition.PrerequisiteProperty)
                ? null
                : definition.PrerequisiteProperty;

            foreach (var groupKey in definition.SlotGroups.Keys) {
                if (!state.Slots.TryGetValue(groupKey, out var slotList) || slotList == null) {
                    continue;
                }

                int grantMatchIndex = 0;
                foreach (var s in slotList) {
                    if (s == null) continue;
                    if (IsExcludedSlot(s, groupKey, ref grantMatchIndex, candidate.ExcludeSlot, candidate.ExcludeSlotGroup, candidate.ExcludeSlotIndex)) {
                        continue;
                    }
                    if (string.IsNullOrEmpty(s.Element)) continue;
                    if (!string.IsNullOrEmpty(candidate.CandidateElement) &&
                        string.Equals(s.Element, candidate.CandidateElement, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }

                    var elem = FindElement(definition, s.Element);
                    if (elem == null) continue;

                    if (!string.IsNullOrEmpty(propertyName)) {
                        string? val = elem.GetProperty<string>(propertyName!);
                        if (!string.Equals(val, propertyValue, StringComparison.OrdinalIgnoreCase)) {
                            continue;
                        }
                    }

                    int grantPrereq = s.MinimumPrerequisiteCount > 0
                        ? s.MinimumPrerequisiteCount
                        : (s.GrantSlot != null && s.GrantSlot.Kind != SlotKind.Class
                            ? env.GetGrantMinimumPrerequisite(s.GrantSlot)
                            : 0);
                    string? ownPropVal = defPrereqProp != null ? elem.GetProperty<string>(defPrereqProp) : null;
                    int elemPrereq = Math.Max(
                        grantPrereq,
                        elem.Prerequisites.GetSubsystemCountMinimum(definition.Id, defPrereqProp, ownPropVal));
                    candidates.Add((elem, elemPrereq, ownPropVal));
                }
            }

            var resolvedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var resolvedByProp = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            bool added;
            do {
                added = false;
                foreach (var (elem, prereqCount, ownPropVal) in candidates) {
                    if (resolvedNames.Contains(elem.Name)) continue;

                    int availableCount;
                    if (!string.IsNullOrEmpty(propertyName) || string.IsNullOrEmpty(ownPropVal)) {
                        availableCount = resolvedNames.Count;
                    } else {
                        resolvedByProp.TryGetValue(ownPropVal!, out availableCount);
                    }

                    if (availableCount >= prereqCount) {
                        resolvedNames.Add(elem.Name);
                        if (!string.IsNullOrEmpty(ownPropVal)) {
                            resolvedByProp.TryGetValue(ownPropVal!, out int current);
                            resolvedByProp[ownPropVal!] = current + 1;
                        }
                        added = true;
                    }
                }
            } while (added);

            return resolvedNames.Count;
        }

        public static SubsystemElement? FindElement(SubsystemDefinition definition, string? elementName) {
            if (definition == null || string.IsNullOrWhiteSpace(elementName)) {
                return null;
            }
            if (definition.Elements.TryGetValue(elementName!, out var exact)) {
                return exact;
            }
            foreach (var kvp in definition.Elements) {
                if (string.Equals(kvp.Key, elementName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, elementName, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }

        private static bool IsExcludedSlot(
            SubsystemSlot slot,
            string groupKey,
            ref int grantMatchIndex,
            ProgressionSlotKey? excludeSlot,
            string? excludeSlotGroup,
            int? excludeSlotIndex) {
            if (excludeSlot == null || slot.GrantSlot == null || !slot.GrantSlot.Equals(excludeSlot)) {
                return false;
            }
            if (excludeSlotIndex.HasValue) {
                bool isTargetGroup = string.IsNullOrEmpty(excludeSlotGroup) ||
                    string.Equals(groupKey, excludeSlotGroup, StringComparison.OrdinalIgnoreCase);
                bool isExactSlot = isTargetGroup && grantMatchIndex == excludeSlotIndex.Value;
                grantMatchIndex++;
                return isExactSlot;
            }
            return excludeSlot.Kind != SlotKind.Class;
        }

        private static Weapon? FindWeapon(IRulesCatalog? catalog, string name) {
            if (catalog == null) return null;
            if (catalog.Weapons.TryGetValue(name, out var exact)) {
                return exact;
            }
            foreach (var kvp in catalog.Weapons) {
                if (string.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }

        private static Armor? FindArmor(IRulesCatalog? catalog, string name) {
            if (catalog == null) return null;
            if (catalog.Armors.TryGetValue(name, out var exact)) {
                return exact;
            }
            foreach (var kvp in catalog.Armors) {
                if (string.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }

        private static Shield? FindShield(IRulesCatalog? catalog, string name) {
            if (catalog == null) return null;
            if (catalog.Shields.TryGetValue(name, out var exact)) {
                return exact;
            }
            foreach (var kvp in catalog.Shields) {
                if (string.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Value.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return kvp.Value;
                }
            }
            return null;
        }
    }
}
