using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;

namespace PlayMore35.Prerequisites {
    public sealed class PrerequisiteResult {
        public static readonly PrerequisiteResult Empty = new PrerequisiteResult(Array.Empty<ClauseResult>());

        public IReadOnlyList<ClauseResult> Clauses { get; }

        public bool IsSatisfied => Clauses.All(c => c.Status != ClauseStatus.Unmet);

        public bool IsIntrinsicallySatisfied => Clauses.All(c => c.Status == ClauseStatus.Met || c.Status == ClauseStatus.Advisory);

        public bool HasProseClauses => Clauses.Any(ContainsProse);

        public PrerequisiteResult(IEnumerable<ClauseResult> clauses) {
            if (clauses == null) throw new ArgumentNullException(nameof(clauses));
            Clauses = clauses.ToList().AsReadOnly();
        }

        public static PrerequisiteResult CombineDualPass(PrerequisiteResult intrinsic, PrerequisiteResult equipped) {
            if (intrinsic == null) throw new ArgumentNullException(nameof(intrinsic));
            if (equipped == null) throw new ArgumentNullException(nameof(equipped));

            if (intrinsic.Clauses.Count != equipped.Clauses.Count) {
                throw new ArgumentException(
                    $"Mismatched prerequisite AST shapes: intrinsic has {intrinsic.Clauses.Count} clauses, equipped has {equipped.Clauses.Count}.");
            }

            if (intrinsic.Clauses.Count == 0) {
                return Empty;
            }

            var combined = new List<ClauseResult>(intrinsic.Clauses.Count);
            for (int i = 0; i < intrinsic.Clauses.Count; i++) {
                combined.Add(CombineClause(intrinsic.Clauses[i], equipped.Clauses[i]));
            }
            return new PrerequisiteResult(combined);
        }

        public IReadOnlyList<ValidationWarning> ToWarnings() {
            if (Clauses.Count == 0) {
                return Array.Empty<ValidationWarning>();
            }

            var warnings = new List<ValidationWarning>();
            foreach (var clause in Clauses) {
                CollectWarnings(clause, warnings);
            }
            return warnings.AsReadOnly();
        }

        private static ClauseResult CombineClause(ClauseResult intrinsic, ClauseResult equipped) {
            if (!string.Equals(intrinsic.ClauseId, equipped.ClauseId, StringComparison.Ordinal) ||
                !string.Equals(intrinsic.Kind, equipped.Kind, StringComparison.Ordinal) ||
                intrinsic.Children.Count != equipped.Children.Count) {
                throw new ArgumentException(
                    $"Mismatched prerequisite AST node at '{intrinsic.ClauseId}' ({intrinsic.Kind}, {intrinsic.Children.Count} children) vs '{equipped.ClauseId}' ({equipped.Kind}, {equipped.Children.Count} children).");
            }

            if (intrinsic.Children.Count == 0) {
                ClauseStatus leafStatus = CombineDirectStatus(intrinsic.Status, equipped.Status);
                string? leafDetail = ResolveCombinedDetail(leafStatus, intrinsic.Detail, equipped.Detail);
                return new ClauseResult(intrinsic.ClauseId, intrinsic.Kind, leafStatus, intrinsic.DisplayText, leafDetail);
            }

            var combinedChildren = new List<ClauseResult>(intrinsic.Children.Count);
            for (int i = 0; i < intrinsic.Children.Count; i++) {
                combinedChildren.Add(CombineClause(intrinsic.Children[i], equipped.Children[i]));
            }

            ClauseStatus status;
            if (string.Equals(intrinsic.Kind, "all", StringComparison.Ordinal)) {
                status = CombineAllStatus(combinedChildren);
            } else if (string.Equals(intrinsic.Kind, "any", StringComparison.Ordinal)) {
                status = CombineAnyStatus(combinedChildren);
            } else if (string.Equals(intrinsic.Kind, "not", StringComparison.Ordinal)) {
                status = CombineDirectStatus(intrinsic.Status, equipped.Status);
            } else {
                status = CombineDirectStatus(intrinsic.Status, equipped.Status);
            }

            string? detail = ResolveCombinedDetail(status, intrinsic.Detail, equipped.Detail);
            return new ClauseResult(intrinsic.ClauseId, intrinsic.Kind, status, intrinsic.DisplayText, detail, combinedChildren);
        }

        private static ClauseStatus CombineDirectStatus(ClauseStatus intrinsicStatus, ClauseStatus equippedStatus) {
            if (intrinsicStatus == ClauseStatus.Advisory || equippedStatus == ClauseStatus.Advisory) {
                return ClauseStatus.Advisory;
            }
            if (intrinsicStatus == ClauseStatus.Met) {
                return ClauseStatus.Met;
            }
            if (intrinsicStatus == ClauseStatus.Unmet && equippedStatus == ClauseStatus.Met) {
                return ClauseStatus.ItemDependent;
            }
            return ClauseStatus.Unmet;
        }

        private static ClauseStatus CombineAllStatus(IReadOnlyList<ClauseResult> children) {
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

        private static ClauseStatus CombineAnyStatus(IReadOnlyList<ClauseResult> children) {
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

        private static string? ResolveCombinedDetail(ClauseStatus combinedStatus, string? intrinsicDetail, string? equippedDetail) {
            return combinedStatus switch {
                ClauseStatus.Met => null,
                ClauseStatus.Advisory => intrinsicDetail,
                ClauseStatus.ItemDependent => intrinsicDetail,
                _ => equippedDetail ?? intrinsicDetail
            };
        }

        private static void CollectWarnings(ClauseResult clause, List<ValidationWarning> warnings) {
            if (clause.Status == ClauseStatus.Met || clause.Status == ClauseStatus.Advisory) {
                return;
            }

            if (string.Equals(clause.Kind, "all", StringComparison.Ordinal) && clause.Children.Count > 0) {
                foreach (var child in clause.Children) {
                    CollectWarnings(child, warnings);
                }
                return;
            }

            WarningKind kind = clause.Status == ClauseStatus.ItemDependent
                ? WarningKind.ItemDependent
                : WarningKind.Unmet;

            string message = string.IsNullOrWhiteSpace(clause.Detail)
                ? $"Requires {clause.DisplayText}."
                : $"Requires {clause.DisplayText} ({clause.Detail}).";

            warnings.Add(new ValidationWarning(message, kind, ValidationCategory.Prerequisite));
        }

        private static bool ContainsProse(ClauseResult clause) {
            if (string.Equals(clause.Kind, "prose", StringComparison.Ordinal)) {
                return true;
            }
            return clause.Children.Any(ContainsProse);
        }
    }
}
