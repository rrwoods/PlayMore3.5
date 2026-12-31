using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Prerequisites {
    internal sealed class AllPrerequisiteNode : PrerequisiteNode {
        public override string Kind => "all";
        public IReadOnlyList<PrerequisiteNode> Clauses { get; }
        public override bool ContainsChoicePlaceholder => Clauses.Any(c => c.ContainsChoicePlaceholder);

        public AllPrerequisiteNode(IEnumerable<PrerequisiteNode> clauses, string? label = null)
            : base(label) {
            var list = clauses?.ToList() ?? throw new ArgumentNullException(nameof(clauses));
            if (list.Count == 0) {
                throw new ArgumentException("Prerequisite clause 'all' requires at least one child clause.");
            }
            Clauses = list.AsReadOnly();
        }

        public override void CollectChoiceCandidates(PrerequisiteEvaluationContext context, ISet<string> candidates) {
            foreach (var clause in Clauses) {
                clause.CollectChoiceCandidates(context, candidates);
            }
        }

        public static AllPrerequisiteNode Parse(JObject json, string? label) {
            var clausesToken = json["clauses"] as JArray;
            if (clausesToken == null || clausesToken.Count == 0) {
                throw new ArgumentException("Prerequisite clause 'all' requires a non-empty 'clauses' array.");
            }
            var children = new List<PrerequisiteNode>(clausesToken.Count);
            foreach (var item in clausesToken) {
                if (item is not JObject childObj) {
                    throw new ArgumentException("Each element in 'all.clauses' must be a JSON object.");
                }
                children.Add(FromJson(childObj));
            }
            return new AllPrerequisiteNode(children, label);
        }

        protected override string FormatDefaultDisplay() {
            return string.Join(", ", Clauses.Select(c => c.FormatDisplay()));
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            var childResults = new List<ClauseResult>(Clauses.Count);
            for (int i = 0; i < Clauses.Count; i++) {
                childResults.Add(Clauses[i].Evaluate(context, $"{clauseId}.{i}"));
            }

            return new ClauseResult(clauseId, Kind, ReduceStatus(childResults), FormatDisplay(), null, childResults);
        }

        internal static ClauseStatus ReduceStatus(IReadOnlyList<ClauseResult> children) {
            if (children.Any(c => c.Status == ClauseStatus.Unmet)) {
                return ClauseStatus.Unmet;
            }
            if (children.Any(c => c.Status == ClauseStatus.ItemDependent)) {
                return ClauseStatus.ItemDependent;
            }
            if (children.All(c => c.Status == ClauseStatus.Advisory)) {
                return ClauseStatus.Advisory;
            }
            return ClauseStatus.Met;
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["clauses"] = new JArray(Clauses.Select(c => c.ToJson()));
            return obj;
        }
    }

    internal sealed class AnyPrerequisiteNode : PrerequisiteNode {
        public override string Kind => "any";
        public IReadOnlyList<PrerequisiteNode> Clauses { get; }
        public override bool ContainsChoicePlaceholder => Clauses.Any(c => c.ContainsChoicePlaceholder);

        public AnyPrerequisiteNode(IEnumerable<PrerequisiteNode> clauses, string? label = null)
            : base(label) {
            var list = clauses?.ToList() ?? throw new ArgumentNullException(nameof(clauses));
            if (list.Count == 0) {
                throw new ArgumentException("Prerequisite clause 'any' requires at least one child clause.");
            }
            Clauses = list.AsReadOnly();
        }

        public override void CollectChoiceCandidates(PrerequisiteEvaluationContext context, ISet<string> candidates) {
            foreach (var clause in Clauses) {
                clause.CollectChoiceCandidates(context, candidates);
            }
        }

        public static AnyPrerequisiteNode Parse(JObject json, string? label) {
            var clausesToken = json["clauses"] as JArray;
            if (clausesToken == null || clausesToken.Count == 0) {
                throw new ArgumentException("Prerequisite clause 'any' requires a non-empty 'clauses' array.");
            }
            var children = new List<PrerequisiteNode>(clausesToken.Count);
            foreach (var item in clausesToken) {
                if (item is not JObject childObj) {
                    throw new ArgumentException("Each element in 'any.clauses' must be a JSON object.");
                }
                children.Add(FromJson(childObj));
            }
            return new AnyPrerequisiteNode(children, label);
        }

        protected override string FormatDefaultDisplay() {
            return string.Join(" or ", Clauses.Select(c =>
                c is AllPrerequisiteNode && c.Label == null
                    ? $"({c.FormatDisplay()})"
                    : c.FormatDisplay()));
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            var childResults = new List<ClauseResult>(Clauses.Count);
            for (int i = 0; i < Clauses.Count; i++) {
                childResults.Add(Clauses[i].Evaluate(context, $"{clauseId}.{i}"));
            }

            return new ClauseResult(clauseId, Kind, ReduceStatus(childResults), FormatDisplay(), null, childResults);
        }

        internal static ClauseStatus ReduceStatus(IReadOnlyList<ClauseResult> children) {
            if (children.Any(c => c.Status == ClauseStatus.Met)) {
                return ClauseStatus.Met;
            }
            if (children.Any(c => c.Status == ClauseStatus.ItemDependent)) {
                return ClauseStatus.ItemDependent;
            }
            if (children.Any(c => c.Status == ClauseStatus.Advisory)) {
                return ClauseStatus.Advisory;
            }
            return ClauseStatus.Unmet;
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["clauses"] = new JArray(Clauses.Select(c => c.ToJson()));
            return obj;
        }
    }

    internal sealed class NotPrerequisiteNode : PrerequisiteNode {
        public override string Kind => "not";
        public PrerequisiteNode Inner { get; }
        public override bool ContainsChoicePlaceholder => Inner.ContainsChoicePlaceholder;

        public NotPrerequisiteNode(PrerequisiteNode inner, string? label = null)
            : base(label) {
            Inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public override void CollectChoiceCandidates(PrerequisiteEvaluationContext context, ISet<string> candidates) {
            Inner.CollectChoiceCandidates(context, candidates);
        }

        public static NotPrerequisiteNode Parse(JObject json, string? label) {
            if (json["clause"] is not JObject innerObj) {
                throw new ArgumentException("Prerequisite clause 'not' requires a 'clause' object.");
            }
            return new NotPrerequisiteNode(FromJson(innerObj), label);
        }

        protected override string FormatDefaultDisplay() {
            string innerText = Inner.FormatDisplay();
            if ((Inner is AllPrerequisiteNode || Inner is AnyPrerequisiteNode) && Inner.Label == null) {
                return $"Not ({innerText})";
            }
            return $"Not {innerText}";
        }

        public override ClauseResult Evaluate(PrerequisiteEvaluationContext context, string clauseId) {
            var childResult = Inner.Evaluate(context, $"{clauseId}.0");
            ClauseStatus status = childResult.Status switch {
                ClauseStatus.Met => ClauseStatus.Unmet,
                ClauseStatus.Unmet => ClauseStatus.Met,
                ClauseStatus.Advisory => ClauseStatus.Advisory,
                _ => ClauseStatus.Unmet
            };

            return new ClauseResult(clauseId, Kind, status, FormatDisplay(), null, new[] { childResult });
        }

        public override JToken ToJson() {
            var obj = CreateJsonObject();
            obj["clause"] = Inner.ToJson();
            return obj;
        }
    }
}
