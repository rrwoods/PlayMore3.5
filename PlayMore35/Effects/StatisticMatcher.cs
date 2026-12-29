using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class StatisticMatcher : ISubjectMatcher<Statistic> {
        private readonly IReadOnlyList<string> Tags;

        public StatisticMatcher(string tag) {
            Tags = new[] { tag ?? "" };
        }

        public StatisticMatcher(IEnumerable<string> tags) {
            Tags = tags != null ? tags.ToList().AsReadOnly() : (IReadOnlyList<string>)Array.Empty<string>();
        }

        public bool Matches(Statistic thing) {
            if (thing == null || Tags.Count == 0) {
                return false;
            }
            for (int i = 0; i < Tags.Count; i++) {
                if (thing.MatchesTag(Tags[i])) {
                    return true;
                }
            }
            return false;
        }

        public JToken ToJson() {
            if (Tags.Count == 1) {
                return Tags[0];
            }
            if (Tags.Count == 0) {
                return "";
            }
            return new JArray(Tags);
        }

        public ISubjectMatcher<Statistic> ApplyChoices(string[] choices) {
            return new StatisticMatcher(Tags.Select(t => Effect.ExpandChoices(t, choices)));
        }

        public ISubjectMatcher<Statistic> ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            if (bindings == null) {
                return this;
            }
            var expanded = Tags.SelectMany(t => bindings.ExpandMultiValue(t, originScope)).ToList();
            return new StatisticMatcher(expanded);
        }
    }
}
