using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Prerequisites {
    internal sealed class StatPrerequisiteNode : PrerequisiteNode {
        private static readonly Dictionary<string, string> AbilityDisplayMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                [STR_SCORE] = "STR",
                [DEX_SCORE] = "DEX",
                [CON_SCORE] = "CON",
                [INT_SCORE] = "INT",
                [WIS_SCORE] = "WIS",
                [CHA_SCORE] = "CHA"
            };

        public override string Kind => "stat";
        public string Stat { get; }
        public int Min { get; }

        public StatPrerequisiteNode(string stat, int min, string? label = null)
            : base(label) {
            Stat = stat;
            Min = min;
        }

        public static StatPrerequisiteNode Parse(JObject json, string? label) {
            string stat = RequireString(json, "stat", "stat");
            int min = RequireInt(json, "min", "stat");
            return new StatPrerequisiteNode(stat, min, label);
        }

        protected override string FormatDefaultDisplay() {
            if (AbilityDisplayMap.TryGetValue(Stat, out var abbr)) {
                return $"{abbr} {Min}";
            }
            if (string.Equals(Stat, BASE_ATTACK_BONUS, StringComparison.OrdinalIgnoreCase)) {
                return $"Base attack bonus +{Min}";
            }
            if (Stat.EndsWith(RANKS, StringComparison.OrdinalIgnoreCase)) {
                string skill = Stat.Substring(0, Stat.Length - RANKS.Length).Trim();
                string rankWord = Min == 1 ? "rank" : "ranks";
                return $"{skill} {Min} {rankWord}";
            }
            if (Stat.EndsWith(" level", StringComparison.OrdinalIgnoreCase)) {
                string prefix = Stat.Substring(0, Stat.Length - " level".Length).Trim();
                if (prefix.Length > 0) {
                    prefix = char.ToUpperInvariant(prefix[0]) + prefix.Substring(1);
                }
                return $"{prefix} level {FormatOrdinal(Min)}";
            }
            return $"{Stat} {Min}";
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            int actual = context.State.GetStatValue(Stat);
            if (actual >= Min) {
                return new ClauseResult(clauseId, Kind, ClauseStatus.Met, FormatDisplay());
            }
            return new ClauseResult(clauseId, Kind, ClauseStatus.Unmet, FormatDisplay(), $"have {actual}, need {Min}");
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["stat"] = Stat;
            obj["min"] = Min;
            return obj;
        }

        private static string FormatOrdinal(int value) {
            int abs = Math.Abs(value);
            int mod100 = abs % 100;
            if (mod100 >= 11 && mod100 <= 13) {
                return $"{value}th";
            }
            return (abs % 10) switch {
                1 => $"{value}st",
                2 => $"{value}nd",
                3 => $"{value}rd",
                _ => $"{value}th"
            };
        }
    }

    internal sealed class FeatPrerequisiteNode : PrerequisiteNode {
        public const string ChoicePlaceholder = "$choice";

        public override string Kind => "feat";
        public string Name { get; }
        public string? Choice { get; }
        public override bool ContainsChoicePlaceholder =>
            string.Equals(Choice, ChoicePlaceholder, StringComparison.OrdinalIgnoreCase);

        public FeatPrerequisiteNode(string name, string? choice = null, string? label = null)
            : base(label) {
            Name = name;
            Choice = choice;
        }

        public override void CollectChoiceCandidates(PrerequisiteEvaluationContext context, ISet<string> candidates) {
            if (!ContainsChoicePlaceholder) {
                return;
            }
            foreach (var choice in context.State.GetFeatChoices(Name)) {
                candidates.Add(choice);
            }
        }

        public static FeatPrerequisiteNode Parse(JObject json, string? label) {
            string name = RequireString(json, "name", "feat");
            string? choice = OptionalString(json, "choice", "feat");
            return new FeatPrerequisiteNode(name, choice, label);
        }

        protected override string FormatDefaultDisplay() {
            if (Choice == null) {
                return Name;
            }
            if (string.Equals(Choice, ChoicePlaceholder, StringComparison.OrdinalIgnoreCase)) {
                return $"{Name} (selected)";
            }
            return $"{Name} ({Choice})";
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            string? effectiveChoice = Choice;
            if (string.Equals(Choice, ChoicePlaceholder, StringComparison.OrdinalIgnoreCase)) {
                effectiveChoice = context.Candidate.BoundChoice;
                if (string.IsNullOrWhiteSpace(effectiveChoice)) {
                    return new ClauseResult(clauseId, Kind, ClauseStatus.Unmet, FormatDisplay());
                }
            }

            bool met = context.State.HasFeat(Name, effectiveChoice);
            return new ClauseResult(clauseId, Kind, met ? ClauseStatus.Met : ClauseStatus.Unmet, FormatDisplay());
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["name"] = Name;
            if (Choice != null) {
                obj["choice"] = Choice;
            }
            return obj;
        }
    }

    internal sealed class FeaturePrerequisiteNode : PrerequisiteNode {
        public override string Kind => "feature";
        public string Name { get; }

        public FeaturePrerequisiteNode(string name, string? label = null)
            : base(label) {
            Name = name;
        }

        public static FeaturePrerequisiteNode Parse(JObject json, string? label) {
            string name = RequireString(json, "name", "feature");
            return new FeaturePrerequisiteNode(name, label);
        }

        protected override string FormatDefaultDisplay() => Name;

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            bool met = context.State.HasFeature(Name);
            return new ClauseResult(clauseId, Kind, met ? ClauseStatus.Met : ClauseStatus.Unmet, FormatDisplay());
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["name"] = Name;
            return obj;
        }
    }

    internal sealed class ProficiencyPrerequisiteNode : PrerequisiteNode {
        public override string Kind => "proficiency";
        public string Category { get; }
        public string Target { get; }
        public override bool ContainsChoicePlaceholder =>
            string.Equals(Target, FeatPrerequisiteNode.ChoicePlaceholder, StringComparison.OrdinalIgnoreCase);

        public ProficiencyPrerequisiteNode(string category, string target, string? label = null)
            : base(label) {
            Category = category;
            Target = target;
        }

        public override void CollectChoiceCandidates(PrerequisiteEvaluationContext context, ISet<string> candidates) {
            if (!ContainsChoicePlaceholder) {
                return;
            }
            foreach (var candidate in context.State.GetProficiencyCandidates(Category)) {
                candidates.Add(candidate);
            }
        }

        public static ProficiencyPrerequisiteNode Parse(JObject json, string? label) {
            string category = RequireString(json, "category", "proficiency").ToLowerInvariant();
            if (category != "weapon" && category != "armor" && category != "shield") {
                throw new ArgumentException($"Prerequisite clause 'proficiency' has invalid category '{category}'. Expected 'weapon', 'armor', or 'shield'.");
            }
            string target = RequireString(json, "target", "proficiency");
            return new ProficiencyPrerequisiteNode(category, target, label);
        }

        protected override string FormatDefaultDisplay() {
            if (string.Equals(Target, FeatPrerequisiteNode.ChoicePlaceholder, StringComparison.OrdinalIgnoreCase)) {
                return $"Proficiency with selected {Category}";
            }

            if (Category == "armor") {
                return Target.ToLowerInvariant() switch {
                    "light" => "Light armor proficiency",
                    "medium" => "Medium armor proficiency",
                    "heavy" => "Heavy armor proficiency",
                    _ => $"Proficiency with {Target}"
                };
            }

            if (Category == "shield") {
                return Target.ToLowerInvariant() switch {
                    "normal" => "Shield proficiency",
                    "shield" => "Shield proficiency",
                    "tower" => "Tower shield proficiency",
                    _ => $"Proficiency with {Target}"
                };
            }

            return Target.ToLowerInvariant() switch {
                "simple" => "Simple weapon proficiency",
                "martial" => "Martial weapon proficiency",
                "exotic" => "Exotic weapon proficiency",
                _ => $"Proficiency with {Target}"
            };
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            string? effectiveTarget = Target;
            if (string.Equals(Target, FeatPrerequisiteNode.ChoicePlaceholder, StringComparison.OrdinalIgnoreCase)) {
                effectiveTarget = context.Candidate.BoundChoice;
                if (string.IsNullOrWhiteSpace(effectiveTarget)) {
                    return new ClauseResult(clauseId, Kind, ClauseStatus.Unmet, FormatDisplay());
                }
            }

            bool met = Category switch {
                "weapon" => context.State.HasWeaponProficiency(effectiveTarget!),
                "armor" => context.State.HasArmorProficiency(effectiveTarget!),
                "shield" => context.State.HasShieldProficiency(effectiveTarget!),
                _ => false
            };

            return new ClauseResult(clauseId, Kind, met ? ClauseStatus.Met : ClauseStatus.Unmet, FormatDisplay());
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["category"] = Category;
            obj["target"] = Target;
            return obj;
        }
    }

    internal sealed class RacePrerequisiteNode : PrerequisiteNode {
        public override string Kind => "race";
        public string Name { get; }

        public RacePrerequisiteNode(string name, string? label = null)
            : base(label) {
            Name = name;
        }

        public static RacePrerequisiteNode Parse(JObject json, string? label) {
            string name = RequireString(json, "name", "race");
            return new RacePrerequisiteNode(name, label);
        }

        protected override string FormatDefaultDisplay() => $"Race: {Name}";

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            bool met = string.Equals(context.State.Race, Name, StringComparison.OrdinalIgnoreCase);
            string? detail = met ? null : (string.IsNullOrEmpty(context.State.Race) ? null : $"current: {context.State.Race}");
            return new ClauseResult(clauseId, Kind, met ? ClauseStatus.Met : ClauseStatus.Unmet, FormatDisplay(), detail);
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["name"] = Name;
            return obj;
        }
    }

    internal sealed class SubtypePrerequisiteNode : PrerequisiteNode {
        public override string Kind => "subtype";
        public string Name { get; }

        public SubtypePrerequisiteNode(string name, string? label = null)
            : base(label) {
            Name = name;
        }

        public static SubtypePrerequisiteNode Parse(JObject json, string? label) {
            string name = RequireString(json, "name", "subtype");
            return new SubtypePrerequisiteNode(name, label);
        }

        protected override string FormatDefaultDisplay() => $"Subtype: {Name}";

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            bool met = context.State.Subtypes.Any(s => string.Equals(s, Name, StringComparison.OrdinalIgnoreCase));
            return new ClauseResult(clauseId, Kind, met ? ClauseStatus.Met : ClauseStatus.Unmet, FormatDisplay());
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["name"] = Name;
            return obj;
        }
    }

    internal sealed class AlignmentPrerequisiteNode : PrerequisiteNode {
        private enum LawChaosAxis { Lawful, Neutral, Chaotic }
        private enum GoodEvilAxis { Good, Neutral, Evil }

        public override string Kind => "alignment";
        public string Rule { get; }

        public AlignmentPrerequisiteNode(string rule, string? label = null)
            : base(label) {
            if (!IsValidAlignmentRule(rule)) {
                throw new ArgumentException($"Invalid alignment prerequisite rule '{rule}'.");
            }
            Rule = rule;
        }

        public static AlignmentPrerequisiteNode Parse(JObject json, string? label) {
            string rule = RequireString(json, "rule", "alignment");
            return new AlignmentPrerequisiteNode(rule, label);
        }

        protected override string FormatDefaultDisplay() => $"Alignment: {Rule}";

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            bool met = SatisfiesAlignment(context.State.Alignment, Rule);
            string? detail = met ? null : (string.IsNullOrEmpty(context.State.Alignment) ? null : $"current: {context.State.Alignment}");
            return new ClauseResult(clauseId, Kind, met ? ClauseStatus.Met : ClauseStatus.Unmet, FormatDisplay(), detail);
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["rule"] = Rule;
            return obj;
        }

        private static bool IsValidAlignmentRule(string rule) {
            if (string.IsNullOrWhiteSpace(rule)) {
                return false;
            }
            string spec = NormalizeRule(rule);
            if (string.Equals(spec, "any", StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            if (spec.StartsWith("any ", StringComparison.OrdinalIgnoreCase)) {
                spec = spec.Substring(4).Trim();
            }
            if (TryParseExactAlignment(spec, out _, out _)) {
                return true;
            }
            if (Regex.IsMatch(spec, @"^non[-\s]?(lawful|chaotic|good|evil|neutral)$", RegexOptions.IgnoreCase)) {
                return true;
            }
            return spec.ToLowerInvariant() is "lawful" or "chaotic" or "good" or "evil" or "neutral";
        }

        private static bool SatisfiesAlignment(string? actualAlignment, string requiredRule) {
            string spec = NormalizeRule(requiredRule);
            if (string.Equals(spec, "any", StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            if (!TryParseCharacterAlignment(actualAlignment, out var lawChaos, out var goodEvil)) {
                return false;
            }
            if (spec.StartsWith("any ", StringComparison.OrdinalIgnoreCase)) {
                spec = spec.Substring(4).Trim();
            }
            if (TryParseExactAlignment(spec, out var reqLaw, out var reqGood)) {
                return lawChaos == reqLaw && goodEvil == reqGood;
            }

            var negMatch = Regex.Match(spec, @"^non[-\s]?(lawful|chaotic|good|evil|neutral)$", RegexOptions.IgnoreCase);
            if (negMatch.Success) {
                return negMatch.Groups[1].Value.ToLowerInvariant() switch {
                    "lawful" => lawChaos != LawChaosAxis.Lawful,
                    "chaotic" => lawChaos != LawChaosAxis.Chaotic,
                    "good" => goodEvil != GoodEvilAxis.Good,
                    "evil" => goodEvil != GoodEvilAxis.Evil,
                    "neutral" => lawChaos != LawChaosAxis.Neutral && goodEvil != GoodEvilAxis.Neutral,
                    _ => false
                };
            }

            return spec.ToLowerInvariant() switch {
                "lawful" => lawChaos == LawChaosAxis.Lawful,
                "chaotic" => lawChaos == LawChaosAxis.Chaotic,
                "good" => goodEvil == GoodEvilAxis.Good,
                "evil" => goodEvil == GoodEvilAxis.Evil,
                "neutral" => lawChaos == LawChaosAxis.Neutral || goodEvil == GoodEvilAxis.Neutral,
                _ => false
            };
        }

        private static string NormalizeRule(string rule) => Regex.Replace(rule.Trim(), @"\s+", " ");

        private static bool TryParseCharacterAlignment(string? text, out LawChaosAxis lawChaos, out GoodEvilAxis goodEvil) {
            lawChaos = LawChaosAxis.Neutral;
            goodEvil = GoodEvilAxis.Neutral;
            if (string.IsNullOrWhiteSpace(text)) {
                return false;
            }
            string normalized = NormalizeRule(text!).ToLowerInvariant();
            if (normalized == "n" || normalized == "neutral") {
                return true;
            }
            return TryParseExactAlignment(normalized, out lawChaos, out goodEvil);
        }

        private static bool TryParseExactAlignment(string spec, out LawChaosAxis lawChaos, out GoodEvilAxis goodEvil) {
            lawChaos = LawChaosAxis.Neutral;
            goodEvil = GoodEvilAxis.Neutral;
            switch (spec.ToLowerInvariant()) {
                case "lg":
                case "lawful good":
                    lawChaos = LawChaosAxis.Lawful;
                    goodEvil = GoodEvilAxis.Good;
                    return true;
                case "ng":
                case "neutral good":
                    lawChaos = LawChaosAxis.Neutral;
                    goodEvil = GoodEvilAxis.Good;
                    return true;
                case "cg":
                case "chaotic good":
                    lawChaos = LawChaosAxis.Chaotic;
                    goodEvil = GoodEvilAxis.Good;
                    return true;
                case "ln":
                case "lawful neutral":
                    lawChaos = LawChaosAxis.Lawful;
                    goodEvil = GoodEvilAxis.Neutral;
                    return true;
                case "tn":
                case "nn":
                case "true neutral":
                case "neutral neutral":
                    lawChaos = LawChaosAxis.Neutral;
                    goodEvil = GoodEvilAxis.Neutral;
                    return true;
                case "cn":
                case "chaotic neutral":
                    lawChaos = LawChaosAxis.Chaotic;
                    goodEvil = GoodEvilAxis.Neutral;
                    return true;
                case "le":
                case "lawful evil":
                    lawChaos = LawChaosAxis.Lawful;
                    goodEvil = GoodEvilAxis.Evil;
                    return true;
                case "ne":
                case "neutral evil":
                    lawChaos = LawChaosAxis.Neutral;
                    goodEvil = GoodEvilAxis.Evil;
                    return true;
                case "ce":
                case "chaotic evil":
                    lawChaos = LawChaosAxis.Chaotic;
                    goodEvil = GoodEvilAxis.Evil;
                    return true;
                default:
                    return false;
            }
        }
    }

    internal sealed class ProsePrerequisiteNode : PrerequisiteNode {
        public override string Kind => "prose";
        public string Text { get; }

        public ProsePrerequisiteNode(string text, string? label = null)
            : base(label) {
            Text = text;
        }

        public static ProsePrerequisiteNode Parse(JObject json, string? label) {
            string text = RequireString(json, "text", "prose");
            return new ProsePrerequisiteNode(text, label);
        }

        protected override string FormatDefaultDisplay() => Text;

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            return new ClauseResult(clauseId, Kind, ClauseStatus.Advisory, FormatDisplay());
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["text"] = Text;
            return obj;
        }
    }

    internal sealed class SubsystemCountPrerequisiteNode : PrerequisiteNode {
        public override string Kind => "subsystem_count";
        public string Subsystem { get; }
        public int Min { get; }
        public string? Property { get; }
        public string? Value { get; }
        public string? Unit { get; }

        public SubsystemCountPrerequisiteNode(
            string subsystem,
            int min,
            string? property = null,
            string? value = null,
            string? unit = null,
            string? label = null)
            : base(label) {
            if (min < 1) {
                throw new ArgumentException("Prerequisite clause 'subsystem_count' requires 'min' >= 1.");
            }
            if ((property == null) != (value == null)) {
                throw new ArgumentException("Prerequisite clause 'subsystem_count' requires both 'property' and 'value' when filtering by a property.");
            }
            Subsystem = subsystem;
            Min = min;
            Property = property;
            Value = value;
            Unit = unit;
        }

        public static SubsystemCountPrerequisiteNode Parse(JObject json, string? label) {
            string subsystem = RequireString(json, "subsystem", "subsystem_count");
            int min = RequireInt(json, "min", "subsystem_count");
            string? property = OptionalString(json, "property", "subsystem_count");
            string? value = OptionalString(json, "value", "subsystem_count");
            string? unit = OptionalString(json, "unit", "subsystem_count");
            return new SubsystemCountPrerequisiteNode(subsystem, min, property, value, unit, label);
        }

        protected override string FormatDefaultDisplay() => FormatForMin(Min);

        internal string FormatForMin(int count) {
            string baseUnit = !string.IsNullOrWhiteSpace(Unit) ? Unit! : "element";
            string pluralUnit = count == 1 ? baseUnit : $"{baseUnit}s";
            if (!string.IsNullOrWhiteSpace(Value)) {
                return $"{count} {Value} {pluralUnit}";
            }
            if (!string.IsNullOrWhiteSpace(Unit)) {
                return $"{count} {pluralUnit}";
            }
            return $"{count} {Subsystem} {pluralUnit}";
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            return EvaluateWithMinimum(context, clauseId, Min);
        }

        internal ClauseResult EvaluateWithMinimum(PrerequisiteEvaluationContext context, string clauseId, int effectiveMin) {
            int required = Math.Max(Min, effectiveMin);
            int actual = context.State.CountSubsystemElements(Subsystem, Property, Value, context.Candidate);
            string display = required == Min ? FormatDisplay() : FormatForMin(required);
            if (actual >= required) {
                return new ClauseResult(clauseId, Kind, ClauseStatus.Met, display);
            }
            return new ClauseResult(clauseId, Kind, ClauseStatus.Unmet, display, $"have {actual}, need {required}");
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["subsystem"] = Subsystem;
            if (Property != null) {
                obj["property"] = Property;
                obj["value"] = Value!;
            }
            obj["min"] = Min;
            if (Unit != null) {
                obj["unit"] = Unit;
            }
            return obj;
        }
    }
}
