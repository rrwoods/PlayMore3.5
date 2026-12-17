using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;

namespace PlayMore35.Subsystems {
    public class SubsystemVerbPipeline {
        private readonly SubsystemEngine engine;

        public SubsystemEngine Engine => engine;

        public SubsystemVerbPipeline(SubsystemEngine engine) {
            this.engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        public TimelineRefreshRequirement ExecuteVerb(SubsystemState state, string verbName, SubsystemTarget? target, SubsystemEnvironment env = default) {
            return ExecuteVerb(state, verbName, target?.SlotGroup, target?.SlotIndex, target?.Element, target?.Source, target?.SelectedIndices, target?.Level, env);
        }

        public TimelineRefreshRequirement ExecuteVerb(
            SubsystemState state,
            string verbName,
            string? slotGroup = null,
            int? slotIndex = null,
            string? elementName = null,
            string? source = null,
            List<int>? selectedIndices = null,
            int? level = null,
            SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(verbName)) {
                return TimelineRefreshRequirement.None;
            }

            if (string.IsNullOrEmpty(source) && !slotIndex.HasValue && string.IsNullOrEmpty(elementName)) {
                var slotSources = state.Slots.Values
                    .Where(list => list != null)
                    .SelectMany(list => list)
                    .Where(s => s != null && !string.IsNullOrEmpty(s.Source))
                    .Select(s => s.Source!)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                bool anySourceOverride = slotSources.Any(src =>
                    env.Catalog != null &&
                    env.Catalog.TryGetClass(src, out var cls) &&
                    cls.Subsystems != null &&
                    cls.Subsystems.TryGetValue(engine.Id, out var sf) &&
                    sf.Verbs.ContainsKey(verbName));
                if (anySourceOverride && slotSources.Count > 0) {
                    TimelineRefreshRequirement totalReq = TimelineRefreshRequirement.None;
                    foreach (var src in slotSources) {
                        var r = ExecuteVerb(state, verbName, slotGroup, null, null, src, selectedIndices, level, env);
                        if (r > totalReq) totalReq = r;
                    }
                    return totalReq;
                }
            }

            SubsystemSlot? invokedSlot = null;
            if (!string.IsNullOrEmpty(slotGroup)) {
                var slots = engine.GetPaddedSlots(state, slotGroup!, env);
                if (slots.Count > 0) {
                    if (slotIndex.HasValue && slotIndex.Value >= 0) {
                        int flatIdx = engine.ResolveFlatSlotIndex(state, slotGroup!, slotIndex.Value, source, false, env: env);
                        if (flatIdx >= 0 && flatIdx < slots.Count) {
                            invokedSlot = slots[flatIdx];
                        }
                    } else if (!string.IsNullOrEmpty(elementName)) {
                        invokedSlot = slots.FirstOrDefault(s =>
                            string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase) &&
                            (string.IsNullOrEmpty(source) || string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase)));
                    }
                }
            } else {
                foreach (var groupKey in engine.Definition.SlotGroups.Keys) {
                    var slots = engine.GetPaddedSlots(state, groupKey, env);
                    if (slotIndex.HasValue && slotIndex.Value >= 0) {
                        int flatIdx = engine.ResolveFlatSlotIndex(state, groupKey, slotIndex.Value, source, false, env: env);
                        if (flatIdx >= 0 && flatIdx < slots.Count && !string.IsNullOrEmpty(slots[flatIdx].Element)) {
                            slotGroup = groupKey;
                            invokedSlot = slots[flatIdx];
                            break;
                        }
                    } else if (!string.IsNullOrEmpty(elementName)) {
                        var found = slots.FirstOrDefault(s =>
                            string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase) &&
                            (string.IsNullOrEmpty(source) || string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase)));
                        if (found != null) {
                            slotGroup = groupKey;
                            invokedSlot = found;
                            break;
                        }
                    }
                }
            }

            string? effectiveSource = !string.IsNullOrEmpty(source) ? source : invokedSlot?.Source;
            var steps = ResolveVerbSteps(verbName, effectiveSource, env);
            if (steps == null || steps.Count == 0) {
                return TimelineRefreshRequirement.None;
            }

            var target = new SubsystemTarget(slotGroup, slotIndex, elementName, effectiveSource, selectedIndices, level);
            TimelineRefreshRequirement requirement = TimelineRefreshRequirement.None;
            foreach (var step in steps) {
                var req = ExecuteStep(state, step, target, env);
                if (step.IsTransition && req == TimelineRefreshRequirement.None) {
                    break;
                }
                if (req > requirement) requirement = req;
            }

            return requirement;
        }

        public TimelineRefreshRequirement InvokeElementVerb(SubsystemState state, string verbName, SubsystemSlot slot, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(verbName) || slot == null || string.IsNullOrEmpty(slot.Element)) {
                return TimelineRefreshRequirement.None;
            }

            var elem = engine.GetElement(slot.Element, env.Catalog);
            List<SubsystemStep>? steps = null;

            if (elem != null && elem.Verbs.TryGetValue(verbName, out var elemSteps)) {
                steps = elemSteps;
            } else if (engine.Definition.DefaultElementVerbs.TryGetValue(verbName, out var defaultSteps)) {
                steps = defaultSteps;
            }

            if (steps == null || steps.Count == 0) {
                return TimelineRefreshRequirement.None;
            }

            var target = new SubsystemTarget(element: slot.Element, source: slot.Source);
            TimelineRefreshRequirement requirement = TimelineRefreshRequirement.None;
            foreach (var step in steps) {
                var req = ExecuteStep(state, step, target, env);
                if (req > requirement) requirement = req;
            }
            return requirement;
        }

        private TimelineRefreshRequirement ExecuteTransitionStep(SubsystemState state, SubsystemStep step, SubsystemTarget? target, SubsystemEnvironment env) {
            string groupName = !string.IsNullOrEmpty(step.SlotGroup) ? step.SlotGroup : target?.SlotGroup ?? "";
            if (string.IsNullOrEmpty(groupName)) return TimelineRefreshRequirement.None;
            var raw = engine.EnsureRawSlotList(state, groupName);
            if (raw == null) return TimelineRefreshRequirement.None;

            string selector = step.Selector?.ToLowerInvariant() ?? "invoked";
            string from = step.FromState ?? "";
            string to = step.ToState ?? "";
            engine.Definition.SlotGroups.TryGetValue(groupName, out var groupDef);
            bool anyTransitioned = false;

            bool MatchesFrom(SubsystemSlot slot) {
                if (string.IsNullOrEmpty(slot.Element)) return false;
                return MatchesState(slot.State, from);
            }

            int rawIndex = target?.SlotIndex ?? -1;
            string? targetElement = target?.Element;
            string? targetSource = target?.Source;
            var selectedIndices = target?.SelectedIndices;

            void TransitionSlot(SubsystemSlot slot) {
                string priorState = slot.State;
                string elemName = slot.Element;

                var targetCap = groupDef?.StateCapacities.FirstOrDefault(c => c.States.Any(s => string.Equals(s, to, StringComparison.OrdinalIgnoreCase)));
                if (targetCap != null) {
                    if (string.Equals(priorState, to, StringComparison.OrdinalIgnoreCase)) {
                        anyTransitioned = true;
                        return;
                    }
                    bool priorInTarget = targetCap.States.Any(s => string.Equals(s, priorState, StringComparison.OrdinalIgnoreCase));
                    if (!priorInTarget) {
                        string statName = targetCap.Stat.Contains("{source}") && !string.IsNullOrEmpty(slot.Source)
                            ? targetCap.Stat.Replace("{source}", slot.Source.Trim().ToLowerInvariant())
                            : targetCap.Stat;
                        int maxActive = Math.Max(1, engine.ResolveStatOrParam(statName, 1, env));
                        var currentlyActive = raw
                            .Where(s => s != null && !string.IsNullOrEmpty(s.Element) && s != slot &&
                                        (string.IsNullOrEmpty(slot.Source) || !targetCap.Stat.Contains("{source}") || string.Equals(s.Source, slot.Source, StringComparison.OrdinalIgnoreCase)) &&
                                        targetCap.States.Any(st => string.Equals(st, s.State, StringComparison.OrdinalIgnoreCase)))
                            .ToList();

                        string inactiveState = !string.IsNullOrEmpty(groupDef!.DefaultState) ? groupDef.DefaultState : "inactive";
                        while (currentlyActive.Count >= maxActive) {
                            SubsystemSlot? toDeactivate = null;
                            if (rawIndex >= 0 && selectedIndices != null && selectedIndices.Count > 0) {
                                int repFlatIdx = engine.ResolveFlatSlotIndex(state, groupName, selectedIndices[0], targetSource, false, env: env);
                                if (repFlatIdx >= 0 && repFlatIdx < raw.Count) {
                                    var candidate = raw[repFlatIdx];
                                    if (currentlyActive.Contains(candidate)) {
                                        toDeactivate = candidate;
                                    }
                                }
                            }
                            if (toDeactivate == null) {
                                toDeactivate = state.ActiveSlotOrder.FirstOrDefault(s => currentlyActive.Contains(s)) ?? currentlyActive[0];
                            }
                            toDeactivate.State = inactiveState;
                            currentlyActive.Remove(toDeactivate);
                            state.ActiveSlotOrder.Remove(toDeactivate);
                        }
                    }
                    state.ActiveSlotOrder.Remove(slot);
                    state.ActiveSlotOrder.Add(slot);
                } else {
                    state.ActiveSlotOrder.Remove(slot);
                }

                slot.State = to;
                anyTransitioned = true;
                if (string.Equals(to, "empty", StringComparison.OrdinalIgnoreCase)) {
                    engine.ResetElementParameters(elemName, env);
                    slot.Element = "";
                } else if (!string.Equals(priorState, to, StringComparison.OrdinalIgnoreCase)) {
                    engine.ResetDeactivatedParameters(elemName, groupName, priorState, to, env);
                }
            }

            switch (selector) {
                case "invoked":
                    if (rawIndex < 0 && string.IsNullOrEmpty(targetElement) && selectedIndices != null && selectedIndices.Count > 0) {
                        foreach (var idx in selectedIndices) {
                            int flatIdx = engine.ResolveFlatSlotIndex(state, groupName, idx, targetSource, false, env: env);
                            if (flatIdx >= 0 && flatIdx < raw.Count) {
                                var slot = raw[flatIdx];
                                if (MatchesFrom(slot)) {
                                    TransitionSlot(slot);
                                }
                            }
                        }
                        break;
                    }
                    SubsystemSlot? targetSlot = null;
                    if (rawIndex >= 0) {
                        int flatIdx = engine.ResolveFlatSlotIndex(state, groupName, rawIndex, targetSource, false, env: env);
                        if (flatIdx >= 0 && flatIdx < raw.Count) {
                            targetSlot = raw[flatIdx];
                        }
                    }
                    if (targetSlot == null && !string.IsNullOrEmpty(targetElement)) {
                        for (int i = 0; i < raw.Count; i++) {
                            var s = raw[i];
                            if (string.Equals(s.Element, targetElement, StringComparison.OrdinalIgnoreCase)) {
                                if (string.IsNullOrEmpty(targetSource) || string.Equals(s.Source, targetSource, StringComparison.OrdinalIgnoreCase)) {
                                    targetSlot = s;
                                    break;
                                }
                            }
                        }
                    }
                    if (targetSlot != null && MatchesFrom(targetSlot)) {
                        TransitionSlot(targetSlot);
                    }
                    break;

                case "all":
                    foreach (var slot in GetMatchingSlots(raw, from, targetSource)) {
                        TransitionSlot(slot);
                    }
                    break;

                case "select":
                    if (selectedIndices != null && selectedIndices.Count > 0) {
                        foreach (var idx in selectedIndices) {
                            int flatIdx = engine.ResolveFlatSlotIndex(state, groupName, idx, targetSource, false, env: env);
                            if (flatIdx >= 0 && flatIdx < raw.Count) {
                                var slot = raw[flatIdx];
                                if (MatchesFrom(slot)) {
                                    TransitionSlot(slot);
                                }
                            }
                        }
                    } else {
                        int selIndex = rawIndex;
                        if (selIndex >= 0) {
                            int flatIdx = engine.ResolveFlatSlotIndex(state, groupName, selIndex, targetSource, false, env: env);
                            if (flatIdx >= 0 && flatIdx < raw.Count) {
                                var slot = raw[flatIdx];
                                if (MatchesFrom(slot)) {
                                    TransitionSlot(slot);
                                }
                            }
                        } else if (!string.IsNullOrEmpty(targetElement)) {
                            var slot = GetMatchingSlots(raw, from, targetSource)
                                .FirstOrDefault(s => string.Equals(s.Element, targetElement, StringComparison.OrdinalIgnoreCase));
                            if (slot != null) {
                                TransitionSlot(slot);
                            }
                        }
                    }
                    break;

                case "random":
                    var candidates = GetMatchingSlots(raw, from, targetSource);
                    if (candidates.Count == 0 && !string.IsNullOrEmpty(step.OnEmptyVerb)) {
                        return ExecuteVerb(state, step.OnEmptyVerb!, groupName, rawIndex >= 0 ? (int?)rawIndex : null, targetElement, targetSource, selectedIndices, env: env);
                    }
                    int count = ResolveCount(step.CountExpression, targetSource, env);
                    if (candidates.Count <= count) {
                        foreach (var c in candidates) {
                            TransitionSlot(c);
                        }
                    } else {
                        var poolList = new List<SubsystemSlot>(candidates);
                        for (int i = 0; i < count && poolList.Count > 0; i++) {
                            int pick = engine.Rng.Next(poolList.Count);
                            TransitionSlot(poolList[pick]);
                            poolList.RemoveAt(pick);
                        }
                    }
                    break;
            }

            if (!anyTransitioned) {
                return TimelineRefreshRequirement.None;
            }

            return TimelineRefreshRequirement.FullReload;
        }

        private List<SubsystemStep>? ResolveVerbSteps(string verbName, string? source, SubsystemEnvironment env) {
            if (!string.IsNullOrEmpty(source) && env.Catalog != null) {
                if (env.Catalog.TryGetClass(source!, out var cls) && cls.Subsystems != null && cls.Subsystems.TryGetValue(engine.Id, out var subFeature)) {
                    if (subFeature.Verbs != null && subFeature.Verbs.TryGetValue(verbName, out var classSteps)) {
                        return classSteps;
                    }
                }
            }
            if (engine.Definition.Verbs.TryGetValue(verbName, out var defSteps)) {
                return defSteps;
            }
            return null;
        }

        public TimelineRefreshRequirement ExecuteStep(SubsystemState state, SubsystemStep step, SubsystemTarget? target = null, SubsystemEnvironment env = default) {
            if (state == null || step == null) return TimelineRefreshRequirement.None;
            string type = step.Type?.ToLowerInvariant() ?? "";

            switch (type) {
                case "assign":
                    string? groupName = !string.IsNullOrEmpty(step.SlotGroup) ? step.SlotGroup : target?.SlotGroup;
                    string targetState = !string.IsNullOrEmpty(step.ToState) ? step.ToState : "assigned";
                    int selIndex = target?.SlotIndex ?? -1;
                    string? targetSource = target?.Source;
                    string? targetElement = target?.Element;

                    if (selIndex == -1 && !string.IsNullOrEmpty(groupName)) {
                        var slots = engine.GetSlots(state, groupName!, targetSource, env: env);
                        for (int i = 0; i < slots.Count; i++) {
                            if (string.IsNullOrEmpty(slots[i].Element)) {
                                selIndex = i;
                                break;
                            }
                        }
                        if (selIndex == -1) selIndex = slots.Count;
                    }
                    if (selIndex >= 0 && !string.IsNullOrEmpty(groupName) && !string.IsNullOrEmpty(targetElement)) {
                        engine.AssignSlot(state, groupName!, selIndex, targetElement!, targetState, targetSource, null, env: env);
                    }
                    return TimelineRefreshRequirement.FullReload;

                case "transition":
                    return ExecuteTransitionStep(state, step, target, env);

                case "invoke_element_verb":
                    string elemGroup = !string.IsNullOrEmpty(step.SlotGroup) ? step.SlotGroup : target?.SlotGroup ?? "";
                    int? elemIndex = target?.SlotIndex;
                    string? elemName = target?.Element;
                    string? elemSource = target?.Source;

                    SubsystemSlot? slot = null;
                    if (!string.IsNullOrEmpty(elemGroup) && elemIndex.HasValue && elemIndex.Value >= 0) {
                        slot = engine.GetSlot(state, elemGroup, elemIndex.Value, elemSource, env: env);
                    }
                    if (slot == null && !string.IsNullOrEmpty(elemName)) {
                        slot = new SubsystemSlot(elemName!, "invoked", elemSource);
                    }
                    return slot != null && !string.IsNullOrEmpty(step.Verb) ? InvokeElementVerb(state, step.Verb!, slot, env) : TimelineRefreshRequirement.None;

                case "action":
                    if (step.Action != null && env.Session != null) {
                        return step.Action.Perform(env.Session);
                    }
                    return TimelineRefreshRequirement.None;

                case "pool":
                    if (string.IsNullOrEmpty(step.PoolId)) return TimelineRefreshRequirement.None;
                    string? poolSource = !string.IsNullOrEmpty(step.Source) ? step.Source : target?.Source;
                    int? poolLevel = step.Level ?? target?.Level;
                    string op = step.Op?.ToLowerInvariant() ?? "consume";
                    switch (op) {
                        case "consume":
                            engine.ConsumePool(state, step.PoolId!, step.Amount, poolSource, poolLevel, env);
                            break;
                        case "recharge":
                            engine.RechargePool(state, step.PoolId!, step.Amount, poolSource, poolLevel, env);
                            break;
                        case "set":
                            engine.SetPoolValue(state, step.PoolId!, step.Amount, poolSource, poolLevel, env);
                            break;
                    }
                    return TimelineRefreshRequirement.RecomputeDerived;

                default:
                    return TimelineRefreshRequirement.None;
            }
        }

        private int ResolveCount(string? countExpr, string? source, SubsystemEnvironment env) {
            if (string.IsNullOrEmpty(countExpr)) return 1;
            if (int.TryParse(countExpr, out int direct)) return Math.Max(0, direct);

            string statName = countExpr!;
            if (!string.IsNullOrEmpty(source) && statName.Contains("{source}")) {
                statName = statName.Replace("{source}", source!.Trim().ToLowerInvariant());
            }

            if (env.Effects != null) {
                return Math.Max(0, env.GetStatValue(statName, 1));
            }
            return 1;
        }

        private static bool MatchesState(string slotState, string fromState) {
            if (string.IsNullOrEmpty(fromState) || fromState == "*") return true;
            if (fromState.StartsWith("!")) {
                string excluded = fromState.Substring(1);
                return !string.Equals(slotState, excluded, StringComparison.OrdinalIgnoreCase);
            }
            return string.Equals(slotState, fromState, StringComparison.OrdinalIgnoreCase);
        }

        private static List<SubsystemSlot> GetMatchingSlots(List<SubsystemSlot> raw, string fromState, string? targetSource) {
            var result = new List<SubsystemSlot>();
            for (int i = 0; i < raw.Count; i++) {
                var slot = raw[i];
                if (slot == null || string.IsNullOrEmpty(slot.Element)) continue;
                if (!string.IsNullOrEmpty(targetSource) && !string.Equals(slot.Source, targetSource, StringComparison.OrdinalIgnoreCase)) continue;
                if (MatchesState(slot.State, fromState)) {
                    result.Add(slot);
                }
            }
            return result;
        }
    }
}
