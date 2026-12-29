using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Items;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Effects {
    public class AttackMatcher : ISubjectMatcher<Attack> {
        // If an effect grants an "extra attack", this is the matcher you want -- it does not grant
        // extra off-hand attacks unless it explicitly says it does.
        public static readonly AttackMatcher ALL_EXCEPT_OFF_HAND = new AttackMatcher().NonOffHandAttack();

        // If something modifies "attack rolls" or "damage rolls" in general with no qualifiers,
        // use this one.
        public static readonly AttackMatcher ALL = new AttackMatcher();

        private List<IMatcher> matchers = new List<IMatcher>();

        public JToken ToJson() {
            return new JObject(matchers.Select(x => x.ToJson()));
        }

        public AttackMatcher(JObject json) {
            foreach (JProperty prop in json.Properties()) {
                if (prop.Name.Equals("name")) {
                    matchers.Add(new NameMatcher(((JArray)prop.Value).Select(x => (string)x!).ToList()));
                } else if (prop.Name.Equals("tag")) {
                    if (prop.Value is JArray tagArr) {
                        matchers.Add(new TagMatcher(tagArr.Select(x => (string)x!).ToList()));
                    } else {
                        matchers.Add(new TagMatcher((string)prop.Value!));
                    }
                } else if (prop.Name.Equals("size")) {
                    matchers.Add(new SizeMatcher((int)prop.Value));
                } else if (prop.Name.Equals("proficiency")) {
                    ProficiencyMatcher matcher = new ProficiencyMatcher();
                    foreach (JValue value in (JArray)prop.Value) {
                        matcher.AddProficiency((Weapon.Proficiency)Enum.Parse(typeof(Weapon.Proficiency), (string)value!, false));
                    }
                    matchers.Add(matcher);
                } else if (prop.Name.Equals("effort")) {
                    EffortMatcher matcher = new EffortMatcher();
                    foreach (JValue value in (JArray)prop.Value) {
                        matcher.AddEffort((Weapon.Effort)Enum.Parse(typeof(Weapon.Effort), (string)value!, false));
                    }
                    matchers.Add(matcher);
                } else if (prop.Name.Equals("hand")) {
                    HandMatcher matcher = new HandMatcher();
                    foreach (JValue value in (JArray)prop.Value) {
                        matcher.AddHand((Weapon.Hand)Enum.Parse(typeof(Weapon.Hand), (string)value!, false));
                    }
                    matchers.Add(matcher);
                } else if (prop.Name.Equals("range")) {
                    RangeMatcher matcher = new RangeMatcher();
                    foreach (JValue value in (JArray)prop.Value) {
                        matcher.AddRange((Weapon.Range)Enum.Parse(typeof(Weapon.Range), (string)value!, false));
                    }
                    matchers.Add(matcher);
                }
            }
        }

        public ISubjectMatcher<Attack> ApplyChoices(string[] choices) {
            return new AttackMatcher {
                matchers = matchers.Select(x => x.ApplyChoices(choices)).ToList()
            };
        }

        public ISubjectMatcher<Attack> ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            if (bindings == null) {
                return this;
            }
            return new AttackMatcher {
                matchers = matchers.Select(x => x.ApplyBindings(bindings, originScope)).ToList()
            };
        }

        public AttackMatcher() {

        }

        public AttackMatcher NonOffHandAttack() {
            matchers.Add(new HandMatcher()
                .AddHand(Weapon.Hand.ONE_HANDED)
                .AddHand(Weapon.Hand.PRIMARY_HAND_TWF)
                .AddHand(Weapon.Hand.TWO_HANDED)
            );
            return this;
        }

        public bool Matches(Attack attack) {
            return matchers.All(x => x.Matches(attack));
        }
    }

    interface IMatcher : IJsonable {
        bool Matches(Attack attack);
        IMatcher ApplyChoices(string[] choices);
        IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope);
    }

    class NameMatcher : IMatcher {
        private readonly List<string> Names;

        public JToken ToJson() {
            return new JProperty("name", new JArray(Names));
        }

        public NameMatcher(List<string> names) {
            Names = names;
        }

        public bool Matches(Attack attack) {
            return Names.Any(n => string.Equals(n, attack.WeaponName, StringComparison.OrdinalIgnoreCase));
        }

        public IMatcher ApplyChoices(string[] choices) { 
            return new NameMatcher(Names.Select(x => Effect.ExpandChoices(x, choices)).ToList());
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            var expanded = Names.SelectMany(x => bindings.ExpandMultiValue(x, originScope)).ToList();
            return new NameMatcher(expanded);
        }
    }

    class TagMatcher : IMatcher {
        private readonly List<string> Tags;

        public JToken ToJson() {
            if (Tags.Count == 1) {
                return new JProperty("tag", Tags[0]);
            }
            return new JProperty("tag", new JArray(Tags));
        }

        public TagMatcher(string tag) {
            Tags = new List<string> { tag ?? "" };
        }

        public TagMatcher(List<string> tags) {
            Tags = tags ?? new List<string>();
        }

        public bool Matches(Attack attack) {
            if (Tags.Count == 0 || attack.WeaponTags == null || attack.WeaponTags.Count == 0) {
                return false;
            }
            for (int i = 0; i < Tags.Count; i++) {
                string tag = Tags[i];
                for (int j = 0; j < attack.WeaponTags.Count; j++) {
                    if (string.Equals(attack.WeaponTags[j], tag, StringComparison.OrdinalIgnoreCase)) {
                        return true;
                    }
                }
            }
            return false;
        }

        public IMatcher ApplyChoices(string[] choices) { 
            return new TagMatcher(Tags.Select(x => Effect.ExpandChoices(x, choices)).ToList());
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            var expanded = Tags.SelectMany(x => bindings.ExpandMultiValue(x, originScope)).ToList();
            return new TagMatcher(expanded);
        }
    }

    class SizeMatcher : IMatcher {
        private readonly int SizeCategory;

        public JToken ToJson() {
            return new JProperty("size", SizeCategory);
        }

        public SizeMatcher(int sizeCategory) {
            SizeCategory = sizeCategory;
        }

        public bool Matches(Attack attack) {
            return attack.WeaponSizeCategory == SizeCategory;
        }

        public IMatcher ApplyChoices(string[] choices) {
            return this;
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return this;
        }
    }

    class ProficiencyMatcher : IMatcher {
        private readonly List<Weapon.Proficiency> Proficiencies = new List<Weapon.Proficiency>();

        public JToken ToJson() {
            return new JProperty("proficiency", new JArray(Proficiencies.Select(x => x.ToString())));
        }

        public ProficiencyMatcher() {

        }

        public ProficiencyMatcher AddProficiency(Weapon.Proficiency proficiency) {
            Proficiencies.Add(proficiency);
            return this;
        }

        public bool Matches(Attack attack) {
            return Proficiencies.Contains(attack.Proficiency);
        }

        public IMatcher ApplyChoices(string[] choices) {
            return this;
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return this;
        }
    }

    class EffortMatcher : IMatcher {
        private readonly List<Weapon.Effort> Efforts = new List<Weapon.Effort>();

        public JToken ToJson() {
            return new JProperty("effort", new JArray(Efforts.Select(x => x.ToString())));
        }

        public EffortMatcher() {

        }

        public EffortMatcher AddEffort(Weapon.Effort effort) {
            Efforts.Add(effort);
            return this;
        }

        public bool Matches(Attack attack) {
            return Efforts.Contains(attack.Effort);
        }

        public IMatcher ApplyChoices(string[] choices) {
            return this;
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return this;
        }
    }
    
    class HandMatcher : IMatcher {
        private readonly List<Weapon.Hand> Hands = new List<Weapon.Hand>();

        public JToken ToJson() {
            return new JProperty("hand", new JArray(Hands.Select(x => x.ToString())));
        }

        public HandMatcher() {

        }

        public HandMatcher AddHand(Weapon.Hand hand) {
            Hands.Add(hand);
            return this;
        }

        public bool Matches(Attack attack) {
            return Hands.Contains(attack.Hand);
        }

        public IMatcher ApplyChoices(string[] choices) {
            return this;
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return this;
        }
    }

    class RangeMatcher : IMatcher {
        private readonly List<Weapon.Range> Ranges = new List<Weapon.Range>();

        public RangeMatcher() {

        }

        public JToken ToJson() {
            return new JProperty("range", new JArray(Ranges.Select(x => x.ToString())));
        }

        public RangeMatcher AddRange(Weapon.Range range) {
            Ranges.Add(range);
            return this;
        }

        public bool Matches(Attack attack) {
            return Ranges.Contains(attack.Range);
        }

        public IMatcher ApplyChoices(string[] choices) {
            return this;
        }

        public IMatcher ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return this;
        }
    }
}
