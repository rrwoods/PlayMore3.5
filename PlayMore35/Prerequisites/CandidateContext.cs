using System;
using System.Collections.Generic;
using System.Linq;

namespace PlayMore35.Prerequisites {
    public sealed class CandidateContext {
        public static readonly CandidateContext Empty = new CandidateContext();

        public string? BoundChoice { get; }
        public IReadOnlyList<string> AvailableChoices { get; }

        public CandidateContext(string? boundChoice = null, IEnumerable<string>? availableChoices = null) {
            BoundChoice = string.IsNullOrWhiteSpace(boundChoice) ? null : boundChoice!.Trim();
            AvailableChoices = availableChoices != null
                ? availableChoices.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).ToList().AsReadOnly()
                : Array.Empty<string>();
        }
    }
}
