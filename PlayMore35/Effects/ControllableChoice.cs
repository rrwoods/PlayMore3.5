using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class ControllableChoice : RuntimeChoiceDefinition {
        private readonly Character character;

        public ControllableChoice(RuntimeChoiceDefinition def, Character character)
            : base(
                (def ?? throw new ArgumentNullException(nameof(def))).Name,
                def.Category,
                def.Description,
                def.Show,
                def.Count,
                def.AllowDuplicates,
                def.Options) {
            this.character = character ?? throw new ArgumentNullException(nameof(character));
        }

        public ControllableChoice(JObject json, Character character)
            : base(json) {
            this.character = character ?? throw new ArgumentNullException(nameof(character));
        }

        public IReadOnlyList<string> GetSelections(int slotCount) {
            int count = Math.Max(0, slotCount);
            var result = new List<string>(count);
            character.runtimeChoiceValues.TryGetValue(Name, out var saved);
            for (int i = 0; i < count; i++) {
                string val = saved != null && i < saved.Count ? (saved[i] ?? "") : "";
                result.Add(val);
            }
            return result.AsReadOnly();
        }

        public int CountSelection(string option, int slotCount) {
            if (string.IsNullOrEmpty(option) || slotCount <= 0) {
                return 0;
            }
            if (!character.runtimeChoiceValues.TryGetValue(Name, out var saved) || saved == null) {
                return 0;
            }
            int limit = Math.Min(slotCount, saved.Count);
            int matches = 0;
            for (int i = 0; i < limit; i++) {
                if (string.Equals(saved[i], option, StringComparison.OrdinalIgnoreCase)) {
                    matches++;
                }
            }
            return matches;
        }
    }
}
