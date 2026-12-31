using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;
using PlayMore35.Global;

namespace PlayMore35.Subsystems {
    public sealed class ElementMetadataLine {
        public string Label { get; }
        public string Value { get; }

        public ElementMetadataLine(string label, string value) {
            Label = label;
            Value = value;
        }
    }

    public sealed class ElementMetadataFieldDefinition {
        public string Property { get; }
        public string? Label { get; }

        public ElementMetadataFieldDefinition(string property, string? label = null) {
            Property = property ?? "";
            Label = string.IsNullOrWhiteSpace(label) ? null : label;
        }
    }

    /// <summary>
    /// Declarative display specification for rendering a <see cref="SubsystemElement"/> in generic UI pickers.
    /// </summary>
    public sealed class ElementDetailsDisplayDefinition : IJsonable {
        private static readonly HashSet<string> AlwaysReservedProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "name", "verbs", "effects"
        };

        public static ElementDetailsDisplayDefinition Default { get; } = new ElementDetailsDisplayDefinition();

        public string SubtitleTemplate { get; }
        public IReadOnlyDictionary<string, IReadOnlyCollection<string>> OmitValues { get; }
        public IReadOnlyList<ElementMetadataFieldDefinition> MetadataFields { get; }
        public IReadOnlyCollection<string> ExcludedProperties { get; }
        public bool IncludeRemainingProperties { get; }
        public string DescriptionProperty { get; }
        public string SourceProperty { get; }
        public bool IsExplicit { get; }

        private readonly HashSet<string> _subtitleProperties;

        public ElementDetailsDisplayDefinition()
            : this("", null, null, null, includeRemainingProperties: true, "description", "source", isExplicit: false) {
        }

        public ElementDetailsDisplayDefinition(JObject json) {
            if (json == null) {
                SubtitleTemplate = "";
                OmitValues = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);
                MetadataFields = Array.Empty<ElementMetadataFieldDefinition>();
                ExcludedProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                IncludeRemainingProperties = true;
                DescriptionProperty = "description";
                SourceProperty = "source";
                IsExplicit = false;
                _subtitleProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                return;
            }

            SubtitleTemplate = (string?)json["subtitle_template"] ?? "";

            var omitMap = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);
            if (json["omit_values"] is JObject omitObj) {
                foreach (var prop in omitObj.Properties()) {
                    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (prop.Value is JArray arr) {
                        foreach (var item in arr) {
                            var s = item?.ToString();
                            if (s != null && s.Length > 0) set.Add(s);
                        }
                    }
                    omitMap[prop.Name] = set;
                }
            }
            OmitValues = omitMap;

            var metadataFields = new List<ElementMetadataFieldDefinition>();
            if (json["metadata"] is JArray metaArr) {
                foreach (var obj in metaArr.OfType<JObject>()) {
                    var propName = (string?)obj["property"] ?? "";
                    var label = (string?)obj["label"];
                    if (!string.IsNullOrEmpty(propName)) {
                        metadataFields.Add(new ElementMetadataFieldDefinition(propName, label));
                    }
                }
            }
            MetadataFields = metadataFields.AsReadOnly();

            var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (json["exclude"] is JArray exclArr) {
                foreach (var token in exclArr) {
                    var s = token?.ToString();
                    if (s != null && s.Length > 0) excluded.Add(s);
                }
            }
            ExcludedProperties = excluded;

            IncludeRemainingProperties = json["include_remaining_properties"]?.Value<bool>() ?? true;
            DescriptionProperty = (string?)json["description_property"] ?? "description";
            if (string.IsNullOrWhiteSpace(DescriptionProperty)) DescriptionProperty = "description";
            SourceProperty = (string?)json["source_property"] ?? "source";
            if (string.IsNullOrWhiteSpace(SourceProperty)) SourceProperty = "source";
            IsExplicit = true;

            _subtitleProperties = ExtractTemplateProperties(SubtitleTemplate);
        }

        public ElementDetailsDisplayDefinition(
            string subtitleTemplate,
            Dictionary<string, HashSet<string>>? omitValues,
            List<ElementMetadataFieldDefinition>? metadataFields,
            HashSet<string>? excludedProperties,
            bool includeRemainingProperties = true,
            string descriptionProperty = "description",
            string sourceProperty = "source",
            bool isExplicit = true) {
            SubtitleTemplate = subtitleTemplate ?? "";

            var omitMap = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);
            if (omitValues != null) {
                foreach (var kvp in omitValues) {
                    omitMap[kvp.Key] = new HashSet<string>(kvp.Value, StringComparer.OrdinalIgnoreCase);
                }
            }
            OmitValues = omitMap;

            MetadataFields = (metadataFields ?? new List<ElementMetadataFieldDefinition>()).AsReadOnly();
            ExcludedProperties = new HashSet<string>(excludedProperties ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            IncludeRemainingProperties = includeRemainingProperties;
            DescriptionProperty = string.IsNullOrWhiteSpace(descriptionProperty) ? "description" : descriptionProperty;
            SourceProperty = string.IsNullOrWhiteSpace(sourceProperty) ? "source" : sourceProperty;
            IsExplicit = isExplicit;

            _subtitleProperties = ExtractTemplateProperties(SubtitleTemplate);
        }

        public static ElementDetailsDisplayDefinition SynthesizeDefault(SubsystemDefinition definition) {
            if (definition == null) return Default;

            var parts = new List<string>();
            bool pairedTypeWithLevel = false;

            if (definition.LevelGating.IsEnabled && !string.IsNullOrEmpty(definition.LevelGating.ElementStatistic)) {
                var stat = definition.LevelGating.ElementStatistic;
                if (definition.Taxonomies.ContainsKey("type")) {
                    parts.Add($"Level {{{stat}}}[ {{{nameof(SubsystemElement.Type).ToLowerInvariant()}}}]");
                    pairedTypeWithLevel = true;
                } else {
                    parts.Add($"Level {{{stat}}}");
                }
            }

            foreach (var taxKey in definition.Taxonomies.Keys) {
                if (pairedTypeWithLevel && string.Equals(taxKey, "type", StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                parts.Add($"{{{taxKey}}}");
            }

            string template = "";
            if (parts.Count > 0) {
                var sb = new StringBuilder();
                sb.Append('[').Append(parts[0]).Append(']');
                for (int i = 1; i < parts.Count; i++) {
                    sb.Append("[ · ").Append(parts[i]).Append(']');
                }
                template = sb.ToString();
            }

            return new ElementDetailsDisplayDefinition(
                template,
                omitValues: null,
                metadataFields: null,
                excludedProperties: null,
                includeRemainingProperties: true,
                descriptionProperty: "description",
                sourceProperty: "source",
                isExplicit: false);
        }

        public JToken ToJson() {
            var obj = new JObject();
            if (!string.IsNullOrEmpty(SubtitleTemplate)) {
                obj["subtitle_template"] = SubtitleTemplate;
            }
            if (OmitValues.Count > 0) {
                var omitObj = new JObject();
                foreach (var kvp in OmitValues) {
                    omitObj[kvp.Key] = new JArray(kvp.Value);
                }
                obj["omit_values"] = omitObj;
            }
            if (MetadataFields.Count > 0) {
                var metaArr = new JArray();
                foreach (var field in MetadataFields) {
                    var fieldObj = new JObject(new JProperty("property", field.Property));
                    if (field.Label != null) {
                        fieldObj["label"] = field.Label;
                    }
                    metaArr.Add(fieldObj);
                }
                obj["metadata"] = metaArr;
            }
            if (ExcludedProperties.Count > 0) {
                obj["exclude"] = new JArray(ExcludedProperties);
            }
            if (!IncludeRemainingProperties) {
                obj["include_remaining_properties"] = false;
            }
            if (!string.Equals(DescriptionProperty, "description", StringComparison.OrdinalIgnoreCase)) {
                obj["description_property"] = DescriptionProperty;
            }
            if (!string.Equals(SourceProperty, "source", StringComparison.OrdinalIgnoreCase)) {
                obj["source_property"] = SourceProperty;
            }
            return obj;
        }

        public string FormatSubtitle(SubsystemElement element) {
            if (element == null || string.IsNullOrEmpty(SubtitleTemplate)) return "";
            var raw = EvaluateTemplateGroup(SubtitleTemplate, 0, SubtitleTemplate.Length, element, out _);
            return TrimBulletSeparators(raw);
        }

        public IReadOnlyList<ElementMetadataLine> GetMetadataLines(SubsystemElement element) {
            if (element == null) return Array.Empty<ElementMetadataLine>();

            var consumed = new HashSet<string>(AlwaysReservedProperties, StringComparer.OrdinalIgnoreCase) {
                DescriptionProperty,
                SourceProperty
            };
            foreach (var prop in ExcludedProperties) consumed.Add(prop);
            foreach (var prop in _subtitleProperties) consumed.Add(prop);

            var lines = new List<ElementMetadataLine>();

            foreach (var field in MetadataFields) {
                consumed.Add(field.Property);
                var val = GetDisplayValue(element, field.Property);
                if (!string.IsNullOrEmpty(val)) {
                    lines.Add(new ElementMetadataLine(field.Label ?? HumanizePropertyKey(field.Property), val));
                }
            }

            if (IncludeRemainingProperties) {
                foreach (var kvp in element.Properties) {
                    if (consumed.Contains(kvp.Key)) continue;
                    var text = GetDisplayValue(element, kvp.Key);
                    if (!string.IsNullOrEmpty(text)) {
                        lines.Add(new ElementMetadataLine(HumanizePropertyKey(kvp.Key), text));
                    }
                }
            }

            return lines.AsReadOnly();
        }

        public string GetDescription(SubsystemElement element) {
            return element?.GetProperty<string>(DescriptionProperty, "") ?? "";
        }

        public string GetSourceText(SubsystemElement element) {
            if (element == null || !element.Properties.TryGetValue(SourceProperty, out var rawSource) || rawSource == null) {
                return "";
            }
            if (rawSource is IDictionary<string, object> srcDict) {
                var book = srcDict.TryGetValue("book", out var b) ? b?.ToString()?.Trim() ?? "" : "";
                var page = srcDict.TryGetValue("page", out var p) ? p?.ToString()?.Trim() ?? "" : "";
                if (!string.IsNullOrEmpty(book) && !string.IsNullOrEmpty(page)) {
                    return $"{book}, p. {page}";
                }
                return book;
            }
            return rawSource.ToString()?.Trim() ?? "";
        }

        private string GetDisplayValue(SubsystemElement element, string property) {
            if (string.Equals(property, "prerequisites", StringComparison.OrdinalIgnoreCase)) {
                string prereqText = element.Prerequisites.FormatDisplay();
                return IsOmitted(property, prereqText) ? "" : prereqText;
            }
            if (property.StartsWith("effects.", StringComparison.OrdinalIgnoreCase)) {
                return GetEffectsDisplayValue(element, property.Substring("effects.".Length));
            }
            if (!element.Properties.TryGetValue(property, out var raw) || raw == null) {
                return "";
            }
            if (raw is IDictionary) {
                return "";
            }
            if (raw is IEnumerable enumerable && !(raw is string)) {
                var items = new List<string>();
                foreach (var item in enumerable) {
                    if (item == null || item is IDictionary || (item is IEnumerable && !(item is string))) continue;
                    var s = item.ToString()?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(s) && !IsOmitted(property, s)) {
                        items.Add(s);
                    }
                }
                return string.Join(", ", items);
            }
            var text = raw.ToString()?.Trim() ?? "";
            return IsOmitted(property, text) ? "" : text;
        }

        private static string GetEffectsDisplayValue(SubsystemElement element, string category) {
            var effects = element.GetEffects(category);
            if (effects.Count == 0) {
                return "";
            }

            var entries = new List<string>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var eff in effects) {
                if (!string.IsNullOrEmpty(eff.Name)) {
                    if (!seenNames.Add(eff.Name)) {
                        continue;
                    }
                    string desc = eff.Text.Count > 0 ? eff.Text[0].Description : "";
                    string type = eff.Text.Count > 0 && !string.IsNullOrEmpty(eff.Text[0].Category)
                        ? eff.Text[0].Category
                        : "Passive";
                    entries.Add(string.IsNullOrEmpty(desc)
                        ? $"• {eff.Name} ({type})"
                        : $"• {eff.Name} ({type}): {desc}");
                } else {
                    foreach (var t in eff.Text) {
                        if (!string.IsNullOrWhiteSpace(t.Description)) {
                            entries.Add(t.Description);
                        }
                    }
                }
            }

            return string.Join("\n\n", entries);
        }

        private bool IsOmitted(string property, string value) {
            return OmitValues.TryGetValue(property, out var omitted) && omitted.Contains(value);
        }

        private string EvaluateTemplateGroup(string template, int start, int end, SubsystemElement element, out bool anyMissing) {
            anyMissing = false;
            var sb = new StringBuilder();
            int i = start;

            while (i < end) {
                char c = template[i];
                if (c == '[') {
                    int close = FindMatchingBracket(template, i, end, '[', ']');
                    if (close >= 0) {
                        var inner = EvaluateTemplateGroup(template, i + 1, close, element, out bool innerMissing);
                        if (!innerMissing) {
                            sb.Append(inner);
                        }
                        i = close + 1;
                        continue;
                    }
                } else if (c == '{' && TryParsePlaceholder(template, i, end, out int close, out string propName, out string modifier)) {
                    var val = GetDisplayValue(element, propName);
                    if (string.IsNullOrEmpty(val)) {
                        anyMissing = true;
                    } else {
                        if (string.Equals(modifier, "cap", StringComparison.OrdinalIgnoreCase)) {
                            val = CapitalizeFirst(val);
                        }
                        sb.Append(val);
                    }
                    i = close + 1;
                    continue;
                }
                sb.Append(c);
                i++;
            }

            return sb.ToString();
        }

        private static bool TryParsePlaceholder(
            string template,
            int openIdx,
            int end,
            out int closeIdx,
            out string propName,
            out string modifier) {
            closeIdx = template.IndexOf('}', openIdx + 1);
            if (closeIdx < 0 || closeIdx >= end) {
                propName = "";
                modifier = "";
                return false;
            }
            var token = template.Substring(openIdx + 1, closeIdx - openIdx - 1);
            var colonIdx = token.IndexOf(':');
            propName = (colonIdx >= 0 ? token.Substring(0, colonIdx) : token).Trim();
            modifier = colonIdx >= 0 ? token.Substring(colonIdx + 1).Trim() : "";
            return true;
        }

        private static int FindMatchingBracket(string s, int openIdx, int end, char openChar, char closeChar) {
            int depth = 0;
            for (int i = openIdx; i < end; i++) {
                if (s[i] == openChar) depth++;
                else if (s[i] == closeChar) {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            return -1;
        }

        private static string TrimBulletSeparators(string value) {
            var trimmed = value.Trim();
            while (trimmed.StartsWith("·", StringComparison.Ordinal)) {
                trimmed = trimmed.Substring(1).TrimStart();
            }
            while (trimmed.EndsWith("·", StringComparison.Ordinal)) {
                trimmed = trimmed.Substring(0, trimmed.Length - 1).TrimEnd();
            }
            return trimmed;
        }

        private static HashSet<string> ExtractTemplateProperties(string template) {
            var props = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(template)) return props;
            int idx = 0;
            while ((idx = template.IndexOf('{', idx)) >= 0) {
                if (!TryParsePlaceholder(template, idx, template.Length, out int close, out string propName, out _)) {
                    break;
                }
                if (!string.IsNullOrEmpty(propName)) props.Add(propName);
                idx = close + 1;
            }
            return props;
        }

        private static string CapitalizeFirst(string value) {
            if (string.IsNullOrEmpty(value)) return value;
            return char.ToUpper(value[0], CultureInfo.CurrentCulture) + value.Substring(1);
        }

        private static string HumanizePropertyKey(string key) {
            if (string.IsNullOrEmpty(key)) return key;
            var sb = new StringBuilder();
            for (int i = 0; i < key.Length; i++) {
                char c = key[i];
                if (c == '_' || c == '-') {
                    sb.Append(' ');
                    continue;
                }
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(key[i - 1]) && key[i - 1] != ' ') {
                    sb.Append(' ');
                }
                sb.Append(i == 0 ? char.ToUpper(c, CultureInfo.CurrentCulture) : c);
            }
            return sb.ToString();
        }
    }
}
