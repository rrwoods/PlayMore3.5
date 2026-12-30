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

            bool hasFloor = context.State.TryGetSubsystemFloorSpec(
                context.Candidate,
                out string floorSubsystem,
                out string? floorProp,
                out string? floorVal,
                out string? floorUnit);

            if (_clauses.Count == 0 && !hasFloor) {
                return PrerequisiteResult.Empty;
            }

            if (context.Candidate.BoundChoice == null && _clauses.Any(c => c.ContainsChoicePlaceholder)) {
                return EvaluateUnboundChoice(context, hasFloor, floorSubsystem, floorProp, floorVal, floorUnit);
            }

            return EvaluateDirect(context, hasFloor, floorSubsystem, floorProp, floorVal, floorUnit);
        }

        private PrerequisiteResult EvaluateDirect(
            PrerequisiteEvaluationContext context,
            bool hasFloor,
            string floorSubsystem,
            string? floorProp,
            string? floorVal,
            string? floorUnit) {
            var results = new List<ClauseResult>(_clauses.Count + (hasFloor ? 1 : 0));
            bool floorAppliedToExisting = false;

            for (int i = 0; i < _clauses.Count; i++) {
                if (hasFloor &&
                    _clauses[i] is SubsystemCountPrerequisiteNode countNode &&
                    MatchesFloor(countNode, floorSubsystem, floorProp, floorVal)) {
                    floorAppliedToExisting = true;
                    results.Add(countNode.EvaluateWithMinimum(context, i.ToString(), context.Candidate.MinimumPrerequisiteCount));
                } else {
                    results.Add(_clauses[i].Evaluate(context, i.ToString()));
                }
            }

            if (hasFloor && !floorAppliedToExisting) {
                var synthesized = new SubsystemCountPrerequisiteNode(
                    floorSubsystem,
                    context.Candidate.MinimumPrerequisiteCount,
                    floorProp,
                    floorVal,
                    floorUnit);
                results.Add(synthesized.Evaluate(context, "floor"));
            }

            return new PrerequisiteResult(results);
        }

        private PrerequisiteResult EvaluateUnboundChoice(
            PrerequisiteEvaluationContext context,
            bool hasFloor,
            string floorSubsystem,
            string? floorProp,
            string? floorVal,
            string? floorUnit) {
            var candidates = CollectCandidates(context);
            if (candidates.Count == 0) {
                return EvaluateDirect(context, hasFloor, floorSubsystem, floorProp, floorVal, floorUnit);
            }

            PrerequisiteResult? bestResult = null;
            int bestUnmetChoiceClauses = int.MaxValue;

            foreach (var candidate in candidates) {
                var boundContext = context.WithBoundChoice(candidate);
                var result = EvaluateDirect(boundContext, hasFloor, floorSubsystem, floorProp, floorVal, floorUnit);

                int unmetChoiceClauses = 0;
                for (int i = 0; i < _clauses.Count; i++) {
                    if (_clauses[i].ContainsChoicePlaceholder && result.Clauses[i].Status == ClauseStatus.Unmet) {
                        unmetChoiceClauses++;
                    }
                }

                if (unmetChoiceClauses == 0) {
                    return result;
                }

                if (unmetChoiceClauses < bestUnmetChoiceClauses) {
                    bestUnmetChoiceClauses = unmetChoiceClauses;
                    bestResult = result;
                }
            }

            return bestResult ?? EvaluateDirect(context, hasFloor, floorSubsystem, floorProp, floorVal, floorUnit);
        }

        private static bool MatchesFloor(
            SubsystemCountPrerequisiteNode node,
            string floorSubsystem,
            string? floorProp,
            string? floorVal) {
            return string.Equals(node.Subsystem, floorSubsystem, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(node.Property ?? string.Empty, floorProp ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(node.Value ?? string.Empty, floorVal ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        internal int GetSubsystemCountMinimum(string subsystemId, string? propertyName, string? propertyValue) {
            int max = 0;
            foreach (var clause in _clauses) {
                max = Math.Max(max, ExtractSubsystemCountMinimum(clause, subsystemId, propertyName, propertyValue));
            }
            return max;
        }

        private static int ExtractSubsystemCountMinimum(
            PrerequisiteNode node,
            string subsystemId,
            string? propertyName,
            string? propertyValue) {
            if (node is SubsystemCountPrerequisiteNode countNode) {
                if (string.Equals(countNode.Subsystem, subsystemId, StringComparison.OrdinalIgnoreCase)) {
                    if (string.IsNullOrEmpty(countNode.Property) ||
                        (string.Equals(countNode.Property, propertyName, StringComparison.OrdinalIgnoreCase) &&
                         string.Equals(countNode.Value, propertyValue, StringComparison.OrdinalIgnoreCase))) {
                        return countNode.Min;
                    }
                }
                return 0;
            }
            if (node is AllPrerequisiteNode allNode) {
                int max = 0;
                foreach (var child in allNode.Clauses) {
                    max = Math.Max(max, ExtractSubsystemCountMinimum(child, subsystemId, propertyName, propertyValue));
                }
                return max;
            }
            return 0;
        }

        private List<string> CollectCandidates(PrerequisiteEvaluationContext context) {
            var ordered = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (context.Candidate.AvailableChoices.Count > 0) {
                foreach (var choice in context.Candidate.AvailableChoices) {
                    if (seen.Add(choice)) {
                        ordered.Add(choice);
                    }
                }
                return ordered;
            }

            var gathered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var clause in _clauses) {
                clause.CollectChoiceCandidates(context, gathered);
            }

            ordered.AddRange(gathered.OrderBy(c => c, StringComparer.OrdinalIgnoreCase));
            return ordered;
        }
    }
}
