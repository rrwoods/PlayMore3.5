using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.CharacterChoices {
    public enum ChoiceScopeKind {
        Local,
        Source,
        Character
    }

    public readonly struct ChoiceBindingScope {
        public ChoiceScopeKind Kind { get; }
        public string? Source { get; }
        public ProgressionSlotKey? Slot { get; }
        public string? FeatureId { get; }
        public int? AsOfLevel { get; }
        public ProgressionSlotKey? ExcludeSlot { get; }
        public string? ExcludeChoiceId { get; }

        private ChoiceBindingScope(
            ChoiceScopeKind kind,
            string? source,
            ProgressionSlotKey? slot,
            string? featureId,
            int? asOfLevel,
            ProgressionSlotKey? excludeSlot,
            string? excludeChoiceId) {
            Kind = kind;
            Source = source;
            Slot = slot;
            FeatureId = featureId;
            AsOfLevel = asOfLevel;
            ExcludeSlot = excludeSlot;
            ExcludeChoiceId = excludeChoiceId;
        }

        public static ChoiceBindingScope Character(
            int? asOfLevel = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeChoiceId = null) =>
            new ChoiceBindingScope(ChoiceScopeKind.Character, null, null, null, asOfLevel, excludeSlot, excludeChoiceId);

        public static ChoiceBindingScope ForSource(
            string source,
            int? asOfLevel = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeChoiceId = null) =>
            new ChoiceBindingScope(ChoiceScopeKind.Source, source, null, null, asOfLevel, excludeSlot, excludeChoiceId);

        public static ChoiceBindingScope Local(
            ProgressionSlotKey slot,
            string featureId,
            string? source = null) =>
            new ChoiceBindingScope(ChoiceScopeKind.Local, source ?? slot?.Source, slot, featureId, null, null, null);

        public static ChoiceBindingScope EmptyLocal =>
            new ChoiceBindingScope(ChoiceScopeKind.Local, null, null, null, null, null, null);

        public ChoiceBindingScope ToScopeKind(ChoiceScopeKind kind, string? explicitSource = null) {
            switch (kind) {
                case ChoiceScopeKind.Local:
                    return Slot != null
                        ? new ChoiceBindingScope(ChoiceScopeKind.Local, Source ?? Slot.Source, Slot, FeatureId, AsOfLevel, ExcludeSlot, ExcludeChoiceId)
                        : EmptyLocal;
                case ChoiceScopeKind.Source:
                    string? src = !string.IsNullOrEmpty(explicitSource) ? explicitSource : Source;
                    return new ChoiceBindingScope(ChoiceScopeKind.Source, src, null, null, AsOfLevel, ExcludeSlot, ExcludeChoiceId);
                case ChoiceScopeKind.Character:
                default:
                    return new ChoiceBindingScope(ChoiceScopeKind.Character, null, null, null, AsOfLevel, ExcludeSlot, ExcludeChoiceId);
            }
        }
    }

    public sealed class ChoiceBinding {
        public string Key { get; }
        public string ChoiceId { get; }
        public string Source { get; }
        public int AcquisitionLevel { get; }
        public ProgressionSlotKey Slot { get; }
        public string FeatureId { get; }
        public string Value { get; }
        public SubsystemElement? Element { get; }
        public int DescriptorIndex { get; }

        public ChoiceBinding(
            string key,
            string choiceId,
            string source,
            int acquisitionLevel,
            ProgressionSlotKey slot,
            string featureId,
            string value,
            SubsystemElement? element,
            int descriptorIndex) {
            Key = key ?? "";
            ChoiceId = choiceId ?? "";
            Source = source ?? "";
            AcquisitionLevel = acquisitionLevel;
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            FeatureId = featureId ?? "";
            Value = value ?? "";
            Element = element;
            DescriptorIndex = descriptorIndex;
        }
    }

    /// <summary>
    /// Immutable index of pure-value Choice Bindings collected from PhysicalState against IRulesCatalog.
    /// </summary>
    public sealed class ChoiceBindingIndex {
        public static readonly ChoiceBindingIndex Empty = new ChoiceBindingIndex(Array.Empty<ChoiceBinding>());

        private static readonly System.Text.RegularExpressions.Regex ChoiceExpressionRegex =
            new System.Text.RegularExpressions.Regex(@"\$\{choice:([^}]+)\}", System.Text.RegularExpressions.RegexOptions.Compiled);

        private readonly IReadOnlyList<ChoiceBinding> _bindings;

        public IReadOnlyList<ChoiceBinding> AllBindings => _bindings;

        private ChoiceBindingIndex(IReadOnlyList<ChoiceBinding> bindings) {
            _bindings = bindings;
        }

        public static ChoiceBindingIndex Collect(Character? character, IRulesCatalog? catalog) {
            if (character == null || catalog == null) {
                return Empty;
            }

            var collected = new List<ChoiceBinding>();
            var detailed = character.DetailClassLevels();

            for (int levelIndex = 0; levelIndex < detailed.Count; levelIndex++) {
                int acquisitionLevel = levelIndex + 1;
                (string className, int classLevel) = detailed[levelIndex];
                if (string.IsNullOrWhiteSpace(className) || !catalog.TryGetClass(className, out var cls)) {
                    continue;
                }

                int featureLevelIdx = classLevel - 1;
                if (featureLevelIdx < 0 || featureLevelIdx >= cls.ClassFeatures.Count) {
                    continue;
                }

                var classSlot = ProgressionSlotKey.Class(className, classLevel);
                foreach (var feature in cls.ClassFeatures[featureLevelIdx]) {
                    if (feature == null || feature.Choices.Count == 0) {
                        continue;
                    }

                    var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                        cf.Slot.Equals(classSlot) &&
                        string.Equals(cf.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase));

                    for (int descIdx = 0; descIdx < feature.Choices.Count; descIdx++) {
                        var descriptor = feature.Choices[descIdx];
                        if (descriptor == null) continue;

                        object? resolved = DynamicState.ResolveChoiceValue(
                            character,
                            catalog,
                            classSlot,
                            descriptor,
                            assignment?.Choices);

                        if (resolved == null) continue;

                        SubsystemElement? element = resolved as SubsystemElement;
                        string valueStr = element != null ? element.Name : (resolved.ToString() ?? "");
                        if (string.IsNullOrWhiteSpace(valueStr)) continue;

                        if (element == null) {
                            element = TryResolveCatalogElement(catalog, descriptor, valueStr);
                        }

                        collected.Add(new ChoiceBinding(
                            key: descriptor.Key,
                            choiceId: descriptor.Id,
                            source: cls.Name,
                            acquisitionLevel: acquisitionLevel,
                            slot: classSlot,
                            featureId: feature.Id,
                            value: valueStr,
                            element: element,
                            descriptorIndex: descIdx));
                    }
                }
            }

            foreach (var fa in character.feats) {
                if (fa == null || string.IsNullOrWhiteSpace(fa.Feat)) {
                    continue;
                }

                var featDef = catalog.GetFeat(fa.Feat);
                if (featDef == null || featDef.Choices.Count == 0) {
                    continue;
                }

                int acquisitionLevel = Math.Max(1, DynamicState.GetSlotLevel(character, catalog, fa.Slot));
                string source = !string.IsNullOrWhiteSpace(fa.Slot.Source) ? fa.Slot.Source : "Feats";

                for (int descIdx = 0; descIdx < featDef.Choices.Count; descIdx++) {
                    var descriptor = featDef.Choices[descIdx];
                    if (descriptor == null) continue;

                    object? resolved = DynamicState.ResolveChoiceValue(
                        character,
                        catalog,
                        fa.Slot,
                        descriptor,
                        fa.Choices);

                    if (resolved == null) continue;

                    SubsystemElement? element = resolved as SubsystemElement;
                    string valueStr = element != null ? element.Name : (resolved.ToString() ?? "");
                    if (string.IsNullOrWhiteSpace(valueStr)) continue;

                    if (element == null) {
                        element = TryResolveCatalogElement(catalog, descriptor, valueStr);
                    }

                    collected.Add(new ChoiceBinding(
                        key: descriptor.Key,
                        choiceId: descriptor.Id,
                        source: source,
                        acquisitionLevel: acquisitionLevel,
                        slot: fa.Slot,
                        featureId: featDef.Name,
                        value: valueStr,
                        element: element,
                        descriptorIndex: descIdx));
                }
            }

            if (collected.Count == 0) {
                return Empty;
            }

            collected.Sort(CompareBindings);
            return new ChoiceBindingIndex(collected.AsReadOnly());
        }

        public IReadOnlyList<ChoiceBinding> GetBindings(string keyOrId, ChoiceBindingScope scope) {
            if (string.IsNullOrWhiteSpace(keyOrId) || _bindings.Count == 0) {
                return Array.Empty<ChoiceBinding>();
            }

            var results = new List<ChoiceBinding>();
            for (int i = 0; i < _bindings.Count; i++) {
                var b = _bindings[i];
                if (!MatchesScope(b, scope)) {
                    continue;
                }
                if (string.Equals(b.Key, keyOrId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.ChoiceId, keyOrId, StringComparison.OrdinalIgnoreCase)) {
                    results.Add(b);
                }
            }

            return results.Count == 0 ? (IReadOnlyList<ChoiceBinding>)Array.Empty<ChoiceBinding>() : results.AsReadOnly();
        }

        public IReadOnlyList<string> Resolve(string expression, ChoiceBindingScope scope) {
            if (string.IsNullOrWhiteSpace(expression) || _bindings.Count == 0) {
                return Array.Empty<string>();
            }

            string trimmed = expression.Trim();
            string[] parts = trimmed.Split('.');
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0])) {
                return Array.Empty<string>();
            }

            var matching = GetBindings(parts[0], scope);
            if (matching.Count == 0) {
                return Array.Empty<string>();
            }

            var results = new List<string>();
            if (parts.Length == 1) {
                for (int i = 0; i < matching.Count; i++) {
                    if (!string.IsNullOrWhiteSpace(matching[i].Value)) {
                        results.Add(matching[i].Value);
                    }
                }
                return results.AsReadOnly();
            }

            for (int i = 0; i < matching.Count; i++) {
                var elem = matching[i].Element;
                if (elem == null) {
                    continue;
                }

                object? current = elem;
                bool found = true;
                for (int p = 1; p < parts.Length; p++) {
                    if (!TryTraverse(current, parts[p], out current)) {
                        found = false;
                        break;
                    }
                }

                if (found && current != null) {
                    FlattenValue(current, results);
                }
            }

            return results.Count == 0 ? (IReadOnlyList<string>)Array.Empty<string>() : results.AsReadOnly();
        }

        public static ChoiceScopeKind ParseScopeKind(string? scope) {
            if (string.IsNullOrWhiteSpace(scope)) {
                return ChoiceScopeKind.Character;
            }
            if (string.Equals(scope!.Trim(), "local", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceScopeKind.Local;
            }
            if (string.Equals(scope.Trim(), "source", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceScopeKind.Source;
            }
            return ChoiceScopeKind.Character;
        }

        public static ChoiceBindingScope ResolveEffectiveScope(
            ChoiceScopeKind kind,
            ChoiceBindingScope? originScope,
            string? explicitSource = null) {
            switch (kind) {
                case ChoiceScopeKind.Local:
                    return originScope.HasValue ? originScope.Value.ToScopeKind(ChoiceScopeKind.Local) : ChoiceBindingScope.EmptyLocal;
                case ChoiceScopeKind.Source:
                    if (!string.IsNullOrEmpty(explicitSource)) {
                        return ChoiceBindingScope.ForSource(explicitSource!);
                    }
                    return originScope.HasValue
                        ? originScope.Value.ToScopeKind(ChoiceScopeKind.Source)
                        : ChoiceBindingScope.ForSource("");
                case ChoiceScopeKind.Character:
                default:
                    return ChoiceBindingScope.Character();
            }
        }

        public IReadOnlyList<string> ResolveExpression(string expression, ChoiceBindingScope? originScope = null) {
            if (string.IsNullOrWhiteSpace(expression)) {
                return Array.Empty<string>();
            }

            string trimmed = expression.Trim();
            ChoiceScopeKind kind = ChoiceScopeKind.Character;
            string innerExpr = trimmed;

            int colonIdx = trimmed.IndexOf(':');
            if (colonIdx > 0) {
                string prefix = trimmed.Substring(0, colonIdx).Trim();
                if (string.Equals(prefix, "local", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Local;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                } else if (string.Equals(prefix, "source", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Source;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                } else if (string.Equals(prefix, "character", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Character;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(innerExpr)) {
                return Array.Empty<string>();
            }

            ChoiceBindingScope scope = ResolveEffectiveScope(kind, originScope);
            return Resolve(innerExpr, scope);
        }

        public string ExpandTemplate(string? template, ChoiceBindingScope? originScope = null) {
            if (string.IsNullOrEmpty(template)) {
                return "";
            }
            if (template!.IndexOf("${choice:", StringComparison.Ordinal) < 0) {
                return template;
            }
            return ChoiceExpressionRegex.Replace(template, match => {
                string expr = match.Groups[1].Value;
                var values = ResolveExpression(expr, originScope);
                if (values.Count == 0) {
                    return "";
                }
                return string.Join(", ", values);
            });
        }

        public IReadOnlyList<string> ExpandMultiValue(string? template, ChoiceBindingScope? originScope = null) {
            if (template == null) {
                return Array.Empty<string>();
            }
            if (template.IndexOf("${choice:", StringComparison.Ordinal) < 0) {
                return new[] { template };
            }

            var matches = ChoiceExpressionRegex.Matches(template);
            if (matches.Count == 0) {
                return new[] { template };
            }

            var accumulator = new List<string> { "" };
            int cursor = 0;

            foreach (System.Text.RegularExpressions.Match match in matches) {
                string literal = template.Substring(cursor, match.Index - cursor);
                string expr = match.Groups[1].Value;
                var values = ResolveExpression(expr, originScope);
                if (values.Count == 0) {
                    return Array.Empty<string>();
                }

                var next = new List<string>(accumulator.Count * values.Count);
                for (int i = 0; i < accumulator.Count; i++) {
                    string prefix = accumulator[i] + literal;
                    for (int j = 0; j < values.Count; j++) {
                        next.Add(prefix + values[j]);
                    }
                }
                accumulator = next;
                cursor = match.Index + match.Length;
            }

            string tail = template.Substring(cursor);
            if (tail.Length > 0) {
                for (int i = 0; i < accumulator.Count; i++) {
                    accumulator[i] += tail;
                }
            }

            return accumulator.AsReadOnly();
        }

        private static bool MatchesScope(ChoiceBinding binding, ChoiceBindingScope scope) {
            if (scope.AsOfLevel.HasValue && binding.AcquisitionLevel > scope.AsOfLevel.Value) {
                return false;
            }

            if (scope.ExcludeSlot != null && binding.Slot.Equals(scope.ExcludeSlot)) {
                if (string.IsNullOrEmpty(scope.ExcludeChoiceId) ||
                    string.Equals(binding.ChoiceId, scope.ExcludeChoiceId, StringComparison.OrdinalIgnoreCase)) {
                    return false;
                }
            }

            switch (scope.Kind) {
                case ChoiceScopeKind.Local:
                    return scope.Slot != null &&
                           binding.Slot.Equals(scope.Slot) &&
                           string.Equals(binding.FeatureId, scope.FeatureId ?? "", StringComparison.OrdinalIgnoreCase);

                case ChoiceScopeKind.Source:
                    return !string.IsNullOrEmpty(scope.Source) &&
                           string.Equals(binding.Source, scope.Source, StringComparison.OrdinalIgnoreCase);

                case ChoiceScopeKind.Character:
                default:
                    return true;
            }
        }

        private static SubsystemElement? TryResolveCatalogElement(
            IRulesCatalog catalog,
            ChoiceDescriptor descriptor,
            string value) {
            if (catalog.Subsystems == null || string.IsNullOrWhiteSpace(value)) {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(descriptor.Domain) &&
                catalog.TryGetSubsystem(descriptor.Domain, out var directSub) &&
                directSub.Elements.TryGetValue(value, out var directElem)) {
                return directElem;
            }

            if (string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                foreach (var subDef in catalog.Subsystems.Values) {
                    if (subDef.Elements.TryGetValue(value, out var elem)) {
                        if (string.IsNullOrWhiteSpace(descriptor.Filter) || elem.MatchesFilter(descriptor.Filter, subDef)) {
                            return elem;
                        }
                    }
                }
            }

            if (string.Equals(descriptor.Domain, "CatalogChoices", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(descriptor.Filter)) {
                string filter = descriptor.Filter.Trim();
                const string prefix = "subsystems:";
                if (filter.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) {
                    string remainder = filter.Substring(prefix.Length);
                    int colonIdx = remainder.IndexOf(':');
                    string subId = colonIdx >= 0 ? remainder.Substring(0, colonIdx) : remainder;
                    if (catalog.TryGetSubsystem(subId, out var queriedSub) &&
                        queriedSub.Elements.TryGetValue(value, out var queriedElem)) {
                        return queriedElem;
                    }
                } else if (catalog.TryGetSubsystem(filter, out var namedSub) &&
                           namedSub.Elements.TryGetValue(value, out var namedElem)) {
                    return namedElem;
                }
            }

            return null;
        }

        private static bool TryTraverse(object? current, string segment, out object? next) {
            next = null;
            if (current == null || string.IsNullOrWhiteSpace(segment)) {
                return false;
            }

            if (current is IPropertyProvider provider && provider.Properties != null) {
                if (provider.Properties.TryGetValue(segment, out var propVal)) {
                    next = propVal;
                    return true;
                }
                foreach (var kvp in provider.Properties) {
                    if (string.Equals(kvp.Key, segment, StringComparison.OrdinalIgnoreCase)) {
                        next = kvp.Value;
                        return true;
                    }
                }
                return false;
            }

            if (current is JObject jObj) {
                var token = jObj.GetValue(segment, StringComparison.OrdinalIgnoreCase);
                if (token != null) {
                    next = token;
                    return true;
                }
                return false;
            }

            if (current is IDictionary<string, object> dict) {
                if (dict.TryGetValue(segment, out var val)) {
                    next = val;
                    return true;
                }
                foreach (var kvp in dict) {
                    if (string.Equals(kvp.Key, segment, StringComparison.OrdinalIgnoreCase)) {
                        next = kvp.Value;
                        return true;
                    }
                }
                return false;
            }

            if (current is IDictionary nonGenericDict) {
                foreach (DictionaryEntry entry in nonGenericDict) {
                    if (entry.Key != null && string.Equals(entry.Key.ToString(), segment, StringComparison.OrdinalIgnoreCase)) {
                        next = entry.Value;
                        return true;
                    }
                }
                return false;
            }

            return false;
        }

        private static void FlattenValue(object? value, List<string> target) {
            if (value == null) return;

            if (value is string s) {
                if (!string.IsNullOrWhiteSpace(s)) {
                    target.Add(s);
                }
                return;
            }

            if (value is JValue jv) {
                string? str = jv.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(str)) {
                    target.Add(str!);
                }
                return;
            }

            if (value is JArray ja) {
                foreach (var item in ja) {
                    FlattenValue(item, target);
                }
                return;
            }

            if (value is JObject jo) {
                var props = jo.Properties().ToList();
                bool allNumeric = props.Count > 0 && props.All(p => int.TryParse(p.Name, out _));
                IEnumerable<JProperty> ordered = allNumeric
                    ? props.OrderBy(p => int.Parse(p.Name))
                    : props.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase);
                foreach (var prop in ordered) {
                    FlattenValue(prop.Value, target);
                }
                return;
            }

            if (value is IPropertyProvider provider) {
                string? str = provider.ToString();
                if (!string.IsNullOrWhiteSpace(str)) {
                    target.Add(str!);
                }
                return;
            }

            if (value is IDictionary dict) {
                var entries = new List<(string Key, object? Value)>();
                foreach (DictionaryEntry entry in dict) {
                    entries.Add((entry.Key?.ToString() ?? "", entry.Value));
                }
                bool allNumeric = entries.Count > 0 && entries.All(e => int.TryParse(e.Key, out _));
                IEnumerable<(string Key, object? Value)> ordered = allNumeric
                    ? entries.OrderBy(e => int.Parse(e.Key))
                    : entries.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase);
                foreach (var entry in ordered) {
                    FlattenValue(entry.Value, target);
                }
                return;
            }

            if (value is IEnumerable enumerable) {
                foreach (var item in enumerable) {
                    FlattenValue(item, target);
                }
                return;
            }

            string? fallback = value.ToString();
            if (!string.IsNullOrWhiteSpace(fallback)) {
                target.Add(fallback!);
            }
        }

        private static int CompareBindings(ChoiceBinding a, ChoiceBinding b) {
            int cmp = a.AcquisitionLevel.CompareTo(b.AcquisitionLevel);
            if (cmp != 0) return cmp;
            cmp = a.Slot.Kind.CompareTo(b.Slot.Kind);
            if (cmp != 0) return cmp;
            cmp = string.Compare(a.Slot.Source, b.Slot.Source, StringComparison.OrdinalIgnoreCase);
            if (cmp != 0) return cmp;
            cmp = a.Slot.Level.CompareTo(b.Slot.Level);
            if (cmp != 0) return cmp;
            cmp = string.Compare(a.FeatureId, b.FeatureId, StringComparison.OrdinalIgnoreCase);
            if (cmp != 0) return cmp;
            return a.DescriptorIndex.CompareTo(b.DescriptorIndex);
        }
    }
}
