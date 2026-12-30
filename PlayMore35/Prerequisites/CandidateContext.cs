using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Prerequisites {
    public sealed class CandidateContext {
        public static readonly CandidateContext Empty = new CandidateContext();

        public string? BoundChoice { get; }
        public IReadOnlyList<string> AvailableChoices { get; }
        public string? CandidateElement { get; }
        public ProgressionSlotKey? ExcludeSlot { get; }
        public string? ExcludeSlotGroup { get; }
        public int? ExcludeSlotIndex { get; }
        public int MinimumPrerequisiteCount { get; }

        public CandidateContext(
            string? boundChoice = null,
            IEnumerable<string>? availableChoices = null,
            string? candidateElement = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeSlotGroup = null,
            int? excludeSlotIndex = null,
            int minimumPrerequisiteCount = 0) {
            BoundChoice = string.IsNullOrWhiteSpace(boundChoice) ? null : boundChoice!.Trim();
            AvailableChoices = availableChoices != null
                ? availableChoices.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).ToList().AsReadOnly()
                : Array.Empty<string>();
            CandidateElement = string.IsNullOrWhiteSpace(candidateElement) ? null : candidateElement!.Trim();
            ExcludeSlot = excludeSlot;
            ExcludeSlotGroup = string.IsNullOrWhiteSpace(excludeSlotGroup) ? null : excludeSlotGroup!.Trim();
            ExcludeSlotIndex = excludeSlotIndex;
            MinimumPrerequisiteCount = Math.Max(0, minimumPrerequisiteCount);
        }

        internal CandidateContext WithBoundChoice(string boundChoice) {
            return new CandidateContext(
                boundChoice,
                AvailableChoices,
                CandidateElement,
                ExcludeSlot,
                ExcludeSlotGroup,
                ExcludeSlotIndex,
                MinimumPrerequisiteCount);
        }
    }
}
