using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public sealed class ResolvedChoiceNode {
        public ChoiceDescriptor Descriptor { get; }
        public string Value { get; }
        public bool IsForcedSingleOption { get; }
        public bool IsPillVisible => !IsForcedSingleOption;
        public string? ForcedInlineValue { get; }
        public string TargetSource { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }

        public bool IsUnfilled => !IsForcedSingleOption && string.IsNullOrWhiteSpace(Value);

        public ResolvedChoiceNode(
            ChoiceDescriptor descriptor,
            string value,
            bool isForcedSingleOption,
            string? forcedInlineValue,
            string targetSource,
            IReadOnlyList<ValidationWarning> warnings) {
            Descriptor = descriptor;
            Value = value ?? "";
            IsForcedSingleOption = isForcedSingleOption;
            ForcedInlineValue = forcedInlineValue;
            TargetSource = targetSource ?? "";
            Warnings = warnings ?? Array.Empty<ValidationWarning>();
        }
    }

    internal static class ChoiceDescriptorResolver {
        public static IReadOnlyList<ChoiceDescriptor> GetEffectiveFeatChoices(ICharacterSession session, string? featName) {
            if (session == null || string.IsNullOrWhiteSpace(featName)) {
                return Array.Empty<ChoiceDescriptor>();
            }
            if (!session.Catalog.TryGetFeat(featName!, out var featDef)) {
                return Array.Empty<ChoiceDescriptor>();
            }
            if (featDef.Choices.Any()) {
                return featDef.Choices;
            }
            string legacyChoice = featDef.GetProperty<string>("choice", "");
            if (string.IsNullOrWhiteSpace(legacyChoice)) {
                return Array.Empty<ChoiceDescriptor>();
            }

            // Unify legacy "choice" string onto ChoiceDescriptor (ADR-0031).
            bool hasCatalogOptions = session.Catalog.ChoicesForKey(legacyChoice).Any();
            string domain = hasCatalogOptions ? "CatalogChoices" : "FreeText";
            return new[] {
                new ChoiceDescriptor(
                    id: "",
                    label: $"Choose {legacyChoice}",
                    domain: domain,
                    filter: legacyChoice)
            };
        }

        public static IReadOnlyList<ResolvedChoiceNode> ResolveFeatChoiceNodes(
            ICharacterSession session,
            ProgressionSlotKey slot,
            int levelNumber,
            string? featName) {
            var descriptors = GetEffectiveFeatChoices(session, featName);
            if (descriptors.Count == 0) {
                return Array.Empty<ResolvedChoiceNode>();
            }

            return ResolveNodes(
                session,
                ProgressionChoiceDomain.Feat,
                slot,
                levelNumber,
                descriptors,
                choiceId => session.GetFeatChoice(slot, choiceId) ?? "",
                () => session.ResolveFeatTargetSource(slot));
        }

        public static IReadOnlyList<ResolvedChoiceNode> ResolveClassFeatureChoiceNodes(
            ICharacterSession session,
            GrantedClassFeature grantedFeature,
            int levelNumber) {
            if (session == null || grantedFeature == null) {
                return Array.Empty<ResolvedChoiceNode>();
            }

            var descriptors = session.ChoiceBindings.GetEffectiveDescriptors(grantedFeature.Slot, grantedFeature.ClassFeature);
            if (descriptors.Count == 0) {
                return Array.Empty<ResolvedChoiceNode>();
            }

            return ResolveNodes(
                session,
                ProgressionChoiceDomain.ClassFeature,
                grantedFeature.Slot,
                levelNumber,
                descriptors,
                choiceId => session.GetClassFeatureChoice(grantedFeature.Slot, grantedFeature.ClassFeature.Id, choiceId) ?? "",
                () => grantedFeature.ClassName,
                featureId: grantedFeature.ClassFeature.Id);
        }

        public static bool IsSubsystemDescriptor(ICharacterSession session, ChoiceDescriptor desc) {
            if (desc == null) return false;
            if (string.Equals(desc.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            return !string.IsNullOrEmpty(desc.Domain) && session.GetSubsystem(desc.Domain) != null;
        }

        public static string? ResolveSubsystemId(ICharacterSession session, ChoiceDescriptor desc, string elementName) {
            if (!string.IsNullOrEmpty(desc.Domain) && session.GetSubsystem(desc.Domain) != null) {
                return desc.Domain;
            }
            foreach (var sub in session.Subsystems) {
                if (sub.GetElement(elementName) != null) {
                    return sub.Id;
                }
            }
            if (session.Catalog?.Subsystems != null) {
                foreach (var def in session.Catalog.Subsystems.Values) {
                    if (def.Elements.ContainsKey(elementName)) {
                        return def.Id;
                    }
                }
            }
            return null;
        }

        private static IReadOnlyList<ResolvedChoiceNode> ResolveNodes(
            ICharacterSession session,
            ProgressionChoiceDomain domain,
            ProgressionSlotKey slot,
            int levelNumber,
            IReadOnlyList<ChoiceDescriptor> descriptors,
            Func<string, string> getSavedValue,
            Func<string> getDefaultTargetSource,
            string? featureId = null) {
            var resolvedById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var nodes = new List<ResolvedChoiceNode>(descriptors.Count);
            string? lastClassValue = null;

            foreach (var desc in descriptors) {
                bool isDependsOnTarget = !string.IsNullOrEmpty(desc.Id) &&
                    descriptors.Any(other => string.Equals(other.DependsOn, desc.Id, StringComparison.OrdinalIgnoreCase));

                if (string.Equals(desc.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase)) {
                    var eligible = session.GetEligibleClassesAtLevel(levelNumber, desc.Filter).OrderBy(x => x).ToList();
                    bool isForced = eligible.Count <= 1;
                    string value;
                    if (eligible.Count == 1) {
                        value = eligible[0];
                    } else if (eligible.Count == 0) {
                        value = desc.Fallback ?? "";
                    } else {
                        string saved = getSavedValue(desc.Id);
                        value = !string.IsNullOrWhiteSpace(saved) && eligible.Contains(saved, StringComparer.OrdinalIgnoreCase)
                            ? saved
                            : "";
                    }

                    string? forcedInline = isForced &&
                        !string.IsNullOrWhiteSpace(value) &&
                        !string.Equals(value, desc.Fallback, StringComparison.OrdinalIgnoreCase)
                        ? value
                        : null;

                    if (!string.IsNullOrEmpty(desc.Id) && !string.IsNullOrWhiteSpace(value)) {
                        resolvedById[desc.Id] = value;
                    }
                    if (!string.IsNullOrWhiteSpace(value)) {
                        lastClassValue = value;
                    }

                    nodes.Add(new ResolvedChoiceNode(desc, value, isForced, forcedInline, "", Array.Empty<ValidationWarning>()));
                    continue;
                }

                string target = "";
                if (!string.IsNullOrEmpty(desc.DependsOn) && resolvedById.TryGetValue(desc.DependsOn, out var depVal)) {
                    target = depVal;
                }
                if (string.IsNullOrWhiteSpace(target)) {
                    target = lastClassValue ?? "";
                }
                if (string.IsNullOrWhiteSpace(target)) {
                    target = getDefaultTargetSource();
                }

                string currentValue = getSavedValue(desc.Id);
                bool isForcedSingle = false;
                string? forcedInlineOther = null;

                if (isDependsOnTarget && string.Equals(desc.Domain, "CatalogChoices", StringComparison.OrdinalIgnoreCase)) {
                    var opts = session.Catalog.ChoicesForKey(desc.Filter).ToList();
                    if (opts.Count <= 1) {
                        isForcedSingle = true;
                        currentValue = opts.Count == 1 ? opts[0] : (desc.Fallback ?? "");
                        if (!string.IsNullOrWhiteSpace(currentValue) &&
                            !string.Equals(currentValue, desc.Fallback, StringComparison.OrdinalIgnoreCase)) {
                            forcedInlineOther = currentValue;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(desc.Id) && !string.IsNullOrWhiteSpace(currentValue)) {
                    resolvedById[desc.Id] = currentValue;
                }

                IReadOnlyList<ValidationWarning> warnings = Array.Empty<ValidationWarning>();
                if (!string.IsNullOrWhiteSpace(currentValue)) {
                    var ctx = new ProgressionChoiceContext(
                        domain,
                        currentValue,
                        acquisitionLevel: levelNumber,
                        targetSource: target,
                        descriptor: desc,
                        slot: slot,
                        featureId: featureId);
                    warnings = session.ValidateProgressionChoice(ctx);
                }

                nodes.Add(new ResolvedChoiceNode(desc, currentValue, isForcedSingle, forcedInlineOther, target, warnings));
            }

            return nodes.AsReadOnly();
        }
    }
}
