using System;
using System.Collections.Generic;
using System.Linq;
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
                    matchers.Add(new TagMatcher((string)prop.Value!));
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
            return Names.Contains(attack.WeaponName);
        }

        public IMatcher ApplyChoices(string[] choices) { 
            return new NameMatcher(Names.Select(x => Effect.ExpandChoices(x, choices)).ToList());
        }
    }

    class TagMatcher : IMatcher {
        private readonly string Tag;

        public JToken ToJson() {
            return new JProperty("tag", Tag);
        }

        public TagMatcher(string tag) {
            Tag = tag;
        }

        public bool Matches(Attack attack) {
            return attack.WeaponTags.Contains(Tag);
        }

        public IMatcher ApplyChoices(string[] choices) { 
            return new TagMatcher(Effect.ExpandChoices(Tag, choices));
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
    }
}
