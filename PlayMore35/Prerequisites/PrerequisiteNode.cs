using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Prerequisites {
    internal abstract class PrerequisiteNode : IJsonable {
        public abstract string Kind { get; }
        public string? Label { get; }
        public virtual bool ContainsChoicePlaceholder => false;

        protected PrerequisiteNode(string? label) {
            Label = string.IsNullOrWhiteSpace(label) ? null : label!.Trim();
        }

        public virtual void CollectChoiceCandidates(PrerequisiteEvaluationContext context, ISet<string> candidates) { }

        public string FormatDisplay() {
            return Label ?? FormatDefaultDisplay();
        }

        protected abstract string FormatDefaultDisplay();

        public abstract ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId);

        public abstract JToken ToJson();

        protected JObject CreateJsonObject() {
            var obj = new JObject {
                ["type"] = Kind
            };
            if (Label != null) {
                obj["label"] = Label;
            }
            return obj;
        }

        protected static string RequireString(JObject json, string propertyName, string kind) {
            var token = json[propertyName];
            if (token == null || token.Type != JTokenType.String) {
                throw new ArgumentException($"Prerequisite clause '{kind}' requires a non-empty string property '{propertyName}'.");
            }
            string value = ((string)token!).Trim();
            if (string.IsNullOrEmpty(value)) {
                throw new ArgumentException($"Prerequisite clause '{kind}' requires a non-empty string property '{propertyName}'.");
            }
            return value;
        }

        protected static string? OptionalString(JObject json, string propertyName, string kind) {
            var token = json[propertyName];
            if (token == null || token.Type == JTokenType.Null) {
                return null;
            }
            if (token.Type != JTokenType.String) {
                throw new ArgumentException($"Prerequisite clause '{kind}' property '{propertyName}' must be a string.");
            }
            string value = ((string)token!).Trim();
            if (string.IsNullOrEmpty(value)) {
                throw new ArgumentException($"Prerequisite clause '{kind}' property '{propertyName}' cannot be empty.");
            }
            return value;
        }

        protected static int RequireInt(JObject json, string propertyName, string kind) {
            var token = json[propertyName];
            if (token == null || token.Type != JTokenType.Integer) {
                throw new ArgumentException($"Prerequisite clause '{kind}' requires an integer property '{propertyName}'.");
            }
            return (int)token;
        }

        public static PrerequisiteNode FromJson(JObject json) {
            if (json == null) throw new ArgumentNullException(nameof(json));

            var typeToken = json["type"];
            if (typeToken == null || typeToken.Type != JTokenType.String) {
                throw new ArgumentException("Prerequisite clause object must declare a string 'type' property.");
            }

            string kind = ((string)typeToken!).Trim().ToLowerInvariant();
            string? label = OptionalString(json, "label", kind);

            return kind switch {
                "all" => AllPrerequisiteNode.Parse(json, label),
                "any" => AnyPrerequisiteNode.Parse(json, label),
                "not" => NotPrerequisiteNode.Parse(json, label),
                "stat" => StatPrerequisiteNode.Parse(json, label),
                "feat" => FeatPrerequisiteNode.Parse(json, label),
                "feature" => FeaturePrerequisiteNode.Parse(json, label),
                "proficiency" => ProficiencyPrerequisiteNode.Parse(json, label),
                "race" => RacePrerequisiteNode.Parse(json, label),
                "subtype" => SubtypePrerequisiteNode.Parse(json, label),
                "alignment" => AlignmentPrerequisiteNode.Parse(json, label),
                "subsystem_count" => SubsystemCountPrerequisiteNode.Parse(json, label),
                "prose" => ProsePrerequisiteNode.Parse(json, label),
                _ => throw new ArgumentException($"Unknown prerequisite clause type '{kind}'.")
            };
        }
    }
}
