using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Prerequisites {
    public sealed class PrerequisiteSet : IJsonable {
        public static readonly PrerequisiteSet None = new PrerequisiteSet(Array.Empty<PrerequisiteNode>());

        private readonly IReadOnlyList<PrerequisiteNode> _clauses;

        public bool IsEmpty => _clauses.Count == 0;

        internal PrerequisiteSet(IEnumerable<PrerequisiteNode> clauses) {
            _clauses = clauses.ToList().AsReadOnly();
        }

        public static PrerequisiteSet FromJson(JToken? json) {
            if (json == null || json.Type == JTokenType.Null) {
                return None;
            }

            if (json is not JArray array) {
                throw new ArgumentException(
                    $"Prerequisites must be a JSON array of clause objects, not {json.Type} (legacy string prerequisites are not supported).");
            }

            if (array.Count == 0) {
                return None;
            }

            var nodes = new List<PrerequisiteNode>(array.Count);
            foreach (var item in array) {
                if (item is not JObject obj) {
                    throw new ArgumentException(
                        $"Each prerequisite clause must be a JSON object, not {item.Type}.");
                }
                nodes.Add(PrerequisiteNode.FromJson(obj));
            }

            return new PrerequisiteSet(nodes);
        }

        public JToken ToJson() {
            return new JArray(_clauses.Select(c => c.ToJson()));
        }

        public string FormatDisplay() {
            if (_clauses.Count == 0) {
                return string.Empty;
            }
            return string.Join(", ", _clauses.Select(c => c.FormatDisplay()));
        }

        public PrerequisiteResult Evaluate(PrerequisiteEvaluationContext context) {
            if (context == null) throw new ArgumentNullException(nameof(context));

            if (_clauses.Count == 0) {
                return PrerequisiteResult.Empty;
            }

            var results = new List<ClauseResult>(_clauses.Count);
            for (int i = 0; i < _clauses.Count; i++) {
                results.Add(_clauses[i].Evaluate(context, i.ToString()));
            }
            return new PrerequisiteResult(results);
        }
    }
}
