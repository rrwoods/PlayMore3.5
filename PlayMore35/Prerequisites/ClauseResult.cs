using System;
using System.Collections.Generic;
using System.Linq;

namespace PlayMore35.Prerequisites {
    public sealed class ClauseResult {
        public string ClauseId { get; }
        public string Kind { get; }
        public ClauseStatus Status { get; }
        public string DisplayText { get; }
        public string? Detail { get; }
        public IReadOnlyList<ClauseResult> Children { get; }

        public ClauseResult(
            string clauseId,
            string kind,
            ClauseStatus status,
            string displayText,
            string? detail = null,
            IEnumerable<ClauseResult>? children = null) {
            ClauseId = clauseId ?? throw new ArgumentNullException(nameof(clauseId));
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            Status = status;
            DisplayText = displayText ?? string.Empty;
            Detail = string.IsNullOrWhiteSpace(detail) ? null : detail;
            Children = children != null
                ? children.ToList().AsReadOnly()
                : Array.Empty<ClauseResult>();
        }
    }
}
