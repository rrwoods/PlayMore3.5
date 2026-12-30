using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Global {
    /// <summary>
    /// Validation overlay applied exclusively inside LevelSnapshotSlicer.Slice.
    /// </summary>
    internal sealed class SnapshotOverlay {
        public ProgressionSlotKey? ValidatingSlot { get; }
        public IEnumerable<FeatAssignment>? OverlayAssignments { get; }
        public IReadOnlyDictionary<string, string>? CurrentChoices { get; }
        public string? ValidatingSlotGroup { get; }
        public int? ValidatingSlotIndex { get; }
        public string? ValidatingFeatureId { get; }
        public string? ValidatingChoiceId { get; }
        public bool ExcludeValidatingFeatSlot { get; }

        public SnapshotOverlay(
            ProgressionSlotKey? validatingSlot = null,
            IEnumerable<FeatAssignment>? overlayAssignments = null,
            IReadOnlyDictionary<string, string>? currentChoices = null,
            string? validatingSlotGroup = null,
            int? validatingSlotIndex = null,
            string? validatingFeatureId = null,
            string? validatingChoiceId = null,
            bool excludeValidatingFeatSlot = false) {
            ValidatingSlot = validatingSlot;
            OverlayAssignments = overlayAssignments;
            CurrentChoices = currentChoices;
            ValidatingSlotGroup = validatingSlotGroup;
            ValidatingSlotIndex = validatingSlotIndex;
            ValidatingFeatureId = validatingFeatureId;
            ValidatingChoiceId = validatingChoiceId;
            ExcludeValidatingFeatSlot = excludeValidatingFeatSlot;
        }
    }

    /// <summary>
    /// Slices PhysicalState to a historical character level (with optional validation overlays)
    /// and derives the corresponding DynamicState without instantiating a CharacterSession.
    /// </summary>
    internal static class LevelSnapshotSlicer {
        public static PhysicalState Slice(
            PhysicalState physical,
            IRulesCatalog catalog,
            int level,
            bool includeEquipped = false,
            bool includeFeats = true,
            SnapshotOverlay? overlay = null) {
            if (physical == null) throw new ArgumentNullException(nameof(physical));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            Character character = physical.Character;
            if (level < 0) {
                throw new ArgumentOutOfRangeException(nameof(level), "Level must be greater than or equal to 0.");
            }
            int maxLevel = character.classLevels.Count;
            if (level > maxLevel) {
                throw new ArgumentOutOfRangeException(nameof(level), $"Level {level} cannot exceed character level {maxLevel}.");
            }

            ProgressionSlotKey? validatingSlot = overlay?.ValidatingSlot;
            IEnumerable<FeatAssignment>? overlayAssignments = overlay?.OverlayAssignments;
            IReadOnlyDictionary<string, string>? currentChoices = overlay?.CurrentChoices;
            string? validatingSlotGroup = overlay?.ValidatingSlotGroup;
            int? validatingSlotIndex = overlay?.ValidatingSlotIndex;
            string? validatingFeatureId = overlay?.ValidatingFeatureId;
            string? validatingChoiceId = overlay?.ValidatingChoiceId;
            bool excludeValidatingFeatSlot = overlay?.ExcludeValidatingFeatSlot ?? false;

            var sliced = new Character {
                name = character.name,
                gender = character.gender,
                alignment = character.alignment,
                race = character.race,
                bonusLanguages = new List<string>(character.bonusLanguages),
                assignedAbilityScores = new Dictionary<string, int>(character.assignedAbilityScores),
                classLevels = character.classLevels.Take(level).ToList(),
                classVariants = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                substitutionLevels = new Dictionary<ProgressionSlotKey, string>(),
                featureModifications = new List<FeatureModificationAssignment>(),
                abilityScoreIncrements = character.abilityScoreIncrements
                    .Where(kvp => kvp.Key <= level)
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                rolledHitDice = character.rolledHitDice.Take(level).ToList(),
                skillRanks = character.skillRanks
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Take(level).ToList()),
                feats = new List<FeatAssignment>(),
                classFeatureChoices = new List<ClassFeatureAssignment>(),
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
                    int slotLevel = DynamicState.GetSlotLevel(character, catalog, fa.Slot);
                    if (slotLevel > 0 && slotLevel <= level) {
                        if (validatingSlot != null && fa.Slot.Equals(validatingSlot)) {
                            if (!excludeValidatingFeatSlot) {
                                sliced.feats.Add(new FeatAssignment(fa.Slot, fa.Feat));
                            }
                        } else {
                            sliced.feats.Add(new FeatAssignment(fa.Slot, fa.Feat, fa.Choices));
                        }
                    }
                }
            }

            foreach (var cf in character.classFeatureChoices) {
                int slotLevel = DynamicState.GetSlotLevel(character, catalog, cf.Slot);
                if (slotLevel > 0 && slotLevel <= level) {
                    if (validatingSlot != null && cf.Slot.Equals(validatingSlot)) {
                        if (!string.IsNullOrEmpty(validatingChoiceId)) {
                            bool sameFeature = string.IsNullOrEmpty(validatingFeatureId) ||
                                string.Equals(cf.FeatureId, validatingFeatureId, StringComparison.OrdinalIgnoreCase);
                            if (sameFeature) {
                                var filtered = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                                foreach (var kvp in cf.Choices) {
                                    if (!string.Equals(kvp.Key, validatingChoiceId, StringComparison.OrdinalIgnoreCase)) {
                                        filtered[kvp.Key] = kvp.Value;
                                    }
                                }
                                sliced.classFeatureChoices.Add(new ClassFeatureAssignment(cf.Slot, cf.FeatureId, filtered));
                            } else {
                                sliced.classFeatureChoices.Add(new ClassFeatureAssignment(cf.Slot, cf.FeatureId, cf.Choices));
                            }
                        } else {
                            sliced.classFeatureChoices.Add(new ClassFeatureAssignment(cf.Slot, cf.FeatureId));
                        }
                    } else {
                        sliced.classFeatureChoices.Add(new ClassFeatureAssignment(cf.Slot, cf.FeatureId, cf.Choices));
                    }
                }
            }

            var slicedClassLevelCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cls in sliced.classLevels) {
                if (!string.IsNullOrEmpty(cls)) {
                    slicedClassLevelCounts[cls] = slicedClassLevelCounts.TryGetValue(cls, out int c) ? c + 1 : 1;
                }
            }

            foreach (var kvp in character.classVariants) {
                if (slicedClassLevelCounts.ContainsKey(kvp.Key)) {
                    sliced.classVariants[kvp.Key] = kvp.Value;
                }
            }

            foreach (var kvp in character.substitutionLevels) {
                int slotLevel = DynamicState.GetSlotLevel(character, catalog, kvp.Key);
                if (slotLevel > 0 && slotLevel <= level) {
                    sliced.substitutionLevels[kvp.Key] = kvp.Value;
                }
            }

            foreach (var fm in character.featureModifications) {
                int slotLevel = DynamicState.GetSlotLevel(character, catalog, fm.Slot);
                if (slotLevel > 0 && slotLevel <= level) {
                    sliced.featureModifications.Add(new FeatureModificationAssignment(fm.Slot, fm.ModificationId));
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
                            int slotLevel = DynamicState.GetSlotLevel(character, catalog, s.GrantSlot);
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
                foreach (var overlayAssignment in overlayAssignments) {
                    int slotLevel = DynamicState.GetSlotLevel(character, catalog, overlayAssignment.Slot);
                    if (slotLevel <= 0 || slotLevel <= level) {
                        var existing = sliced.feats.FirstOrDefault(fa => fa.Slot.Equals(overlayAssignment.Slot));
                        if (existing != null) {
                            existing.Feat = overlayAssignment.Feat;
                            existing.Choices.Clear();
                            if (validatingSlot == null || !overlayAssignment.Slot.Equals(validatingSlot)) {
                                foreach (var c in overlayAssignment.Choices) {
                                    existing.Choices[c.Key] = c.Value;
                                }
                            } else if (overlayAssignment.Choices.TryGetValue("class", out var chosenClass)) {
                                existing.Choices["class"] = chosenClass;
                            }
                        } else {
                            var choices = (validatingSlot != null && overlayAssignment.Slot.Equals(validatingSlot))
                                ? (overlayAssignment.Choices.TryGetValue("class", out var chosenClass) ? new Dictionary<string, string> { ["class"] = chosenClass } : new Dictionary<string, string>())
                                : overlayAssignment.Choices;
                            sliced.feats.Add(new FeatAssignment(overlayAssignment.Slot, overlayAssignment.Feat, choices));
                        }
                    }
                }
            }

            if (currentChoices != null && level > 0 && catalog.Subsystems != null) {
                foreach (var kvp in currentChoices) {
                    if (string.IsNullOrWhiteSpace(kvp.Key) || string.IsNullOrWhiteSpace(kvp.Value)) {
                        continue;
                    }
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
                                string source = sliced.classLevels.FirstOrDefault(c => DynamicState.IsClassEligible(catalog, c, subDef.Id)) ?? "Feats";
                                string defaultState = subDef.SlotGroups[targetGroup].DefaultState;
                                slotList.Add(new SubsystemSlot(elem.Name, defaultState, source, null));
                            }
                        }
                    }
                }
            }

            return new PhysicalState(sliced);
        }

        public static (PhysicalState Physical, DynamicState Dynamic) DeriveSnapshot(
            PhysicalState physical,
            IRulesCatalog catalog,
            int level,
            bool includeEquipped = false,
            bool includeFeats = true,
            SnapshotOverlay? overlay = null) {
            var slicedPhysical = Slice(physical, catalog, level, includeEquipped, includeFeats, overlay);
            var derived = DynamicState.Derive(slicedPhysical, catalog);

            if (catalog.Subsystems != null) {
                var env = new SubsystemEnvironment(
                    derived.Effects,
                    derived.EquippedItems,
                    slicedPhysical.Character,
                    catalog,
                    grantSlot => DynamicState.GetGrantMinimumPrerequisite(slicedPhysical.Character, catalog, grantSlot),
                    choiceBindings: derived.ChoiceBindings);
                DynamicState.ReconcileSubsystems(slicedPhysical.Character, env, trimToCapacity: true);
                derived = DynamicState.Derive(slicedPhysical, catalog);
            }

            return (slicedPhysical, derived);
        }
    }
}
