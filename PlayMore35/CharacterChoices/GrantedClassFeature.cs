using System;
using System.Collections.Generic;

namespace PlayMore35.CharacterChoices {
    public sealed class GrantedClassFeature {
        public ProgressionSlotKey Slot { get; }
        public string ClassName { get; }
        public int ClassLevel { get; }
        public ClassFeature ClassFeature { get; }
        public IReadOnlyDictionary<string, string> SelectedChoices { get; }

        public GrantedClassFeature(
            ProgressionSlotKey slot,
            string className,
            int classLevel,
            ClassFeature classFeature,
            IReadOnlyDictionary<string, string>? selectedChoices = null) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            ClassName = className ?? "";
            ClassLevel = classLevel;
            ClassFeature = classFeature ?? throw new ArgumentNullException(nameof(classFeature));
            SelectedChoices = selectedChoices ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
