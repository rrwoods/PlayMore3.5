using System;
using System.Collections.Generic;

namespace PlayMore35.CharacterChoices {
    public sealed class ClassFeatureSlotDescriptor {
        public ProgressionSlotKey Slot { get; }
        public string ClassName { get; }
        public int ClassLevel { get; }
        public string FeatureId { get; }
        public IReadOnlyList<ChoiceDescriptor> Choices { get; }
        public IReadOnlyDictionary<string, string> SelectedChoices { get; }

        public ClassFeatureSlotDescriptor(
            ProgressionSlotKey slot,
            string className,
            int classLevel,
            string featureId,
            IReadOnlyList<ChoiceDescriptor> choices,
            IReadOnlyDictionary<string, string> selectedChoices) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            ClassName = className ?? "";
            ClassLevel = classLevel;
            FeatureId = featureId ?? "";
            Choices = choices ?? Array.Empty<ChoiceDescriptor>();
            SelectedChoices = selectedChoices ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
