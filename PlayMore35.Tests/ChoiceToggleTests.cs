using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;

namespace PlayMore35.Tests {
    [TestClass]
    public class ChoiceToggleTests {
        private static readonly EffectPool EmptyPool = new EffectPool(new Character());
        private static readonly Equipped EmptyEquipped = new Equipped();

        [TestMethod]
        public void ChoiceToggle_InitialState_IsInactive() {
            var toggle = new ChoiceToggle("Feats");
            Assert.IsFalse(toggle.On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void ChoiceToggle_ApplyMatchingChoice_IsActive() {
            var toggle = new ChoiceToggle("Feats");
            var applied = toggle.ApplyChoices(new[] { "Feats" });
            Assert.IsTrue(applied.On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void ChoiceToggle_MatchingIsCaseInsensitive() {
            var toggle = new ChoiceToggle("Feats");
            var applied = toggle.ApplyChoices(new[] { "feats" });
            Assert.IsTrue(applied.On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void ChoiceToggle_ApplyDifferentChoice_IsInactive() {
            var toggle = new ChoiceToggle("Feats");
            var applied = toggle.ApplyChoices(new[] { "Warblade" });
            Assert.IsFalse(applied.On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void ChoiceToggle_ComposedWithUnToggle_InvertsChoice() {
            var toggle = new ChoiceToggle("Feats");
            var unToggle = new UnToggle(toggle);

            var featApplied = unToggle.ApplyChoices(new[] { "Feats" });
            Assert.IsFalse(featApplied.On(EmptyPool, EmptyEquipped));

            var warbladeApplied = unToggle.ApplyChoices(new[] { "Warblade" });
            Assert.IsTrue(warbladeApplied.On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void ChoiceToggle_JsonRoundTrip_SerializesAndDeserializes() {
            var toggle = new ChoiceToggle("Feats");
            var json = toggle.ToJson();
            Assert.AreEqual("Feats", (string?)json["choice"]);

            var restored = Toggle.FromJson(json);
            Assert.IsInstanceOfType(restored, typeof(ChoiceToggle));
            Assert.IsTrue(restored.ApplyChoices(new[] { "Feats" }).On(EmptyPool, EmptyEquipped));
            Assert.IsFalse(restored.ApplyChoices(new[] { "Warblade" }).On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void Effect_WithGatedModifier_ActivatesOnlyWhenChoiceMatches() {
            var effectJson = JObject.Parse(@"{
                ""name"": ""Test Gated Benefit"",
                ""modifiers"": [
                    {
                        ""affects"": ""initiator level:feats"",
                        ""active"": { ""choice"": ""Feats"" },
                        ""mod"": {
                            ""type"": ""untyped"",
                            ""amounts"": [ { ""fixed"": 1 } ]
                        }
                    },
                    {
                        ""affects"": ""maneuvers known:${class}"",
                        ""mod"": {
                            ""type"": ""untyped"",
                            ""amounts"": [ { ""fixed"": 1 } ]
                        }
                    }
                ]
            }");

            var effect = new Effect(effectJson);
            var statFeatsIL = new Statistic("initiator level:feats");
            var statKnownWarblade = new Statistic("maneuvers known:warblade");
            var statKnownFeats = new Statistic("maneuvers known:feats");

            // Apply choice "Feats"
            var featsApplied = effect.ApplyChoices(new[] { "Feats" });
            var pool = new EffectPool(new PlayMore35.CharacterChoices.Character());

            var featsILMods = featsApplied.GetModifiers(pool, EmptyEquipped, statFeatsIL).ToList();
            Assert.AreEqual(1, featsILMods.Count, "Expected initiator level:feats to be active when choice is Feats");

            var featsKnownMods = featsApplied.GetModifiers(pool, EmptyEquipped, statKnownFeats).ToList();
            Assert.AreEqual(1, featsKnownMods.Count, "Expected maneuvers known:feats to be active when choice is Feats");

            // Apply choice "Warblade"
            var warbladeApplied = effect.ApplyChoices(new[] { "Warblade" });

            var warbladeILMods = warbladeApplied.GetModifiers(pool, EmptyEquipped, statFeatsIL).ToList();
            Assert.AreEqual(0, warbladeILMods.Count, "Expected initiator level:feats to be INACTIVE when choice is Warblade");

            var warbladeKnownMods = warbladeApplied.GetModifiers(pool, EmptyEquipped, statKnownWarblade).ToList();
            Assert.AreEqual(1, warbladeKnownMods.Count, "Expected maneuvers known:warblade to be active when choice is Warblade");
        }

        [TestMethod]
        public void ChoiceToggle_ApplyChoices_MatchesAnyProvidedChoice() {
            var toggle = new ChoiceToggle("Shortsword");
            var applied = toggle.ApplyChoices(new[] { "Longsword", "Shortsword" });
            Assert.IsTrue(applied.On(EmptyPool, EmptyEquipped));

            var notMatched = toggle.ApplyChoices(new[] { "Longsword", "Dagger" });
            Assert.IsFalse(notMatched.On(EmptyPool, EmptyEquipped));
        }

        [TestMethod]
        public void Effect_ApplyChoices_ExpandsPositionalAndJoinedPlaceholdersInSinglePass() {
            var effectJson = JObject.Parse(@"{
                ""name"": ""Multi Choice Template"",
                ""parameter"": ""$1 + $2 ($)"",
                ""weapon familiarity"": [ ""$1"" ],
                ""exotic armor proficiencies"": [ ""$2"" ],
                ""exotic shield proficiencies"": [ ""$"" ],
                ""flags"": [ ""first:$1"", ""second:$2"", ""all:$"", ""missing:$4"" ],
                ""text"": [
                    {
                        ""category"": ""Special Attacks"",
                        ""text"": ""1=$1 2=$2 10=$10 all=$""
                    }
                ],
                ""slots"": [
                    {
                        ""subsystem"": ""martial_maneuvers"",
                        ""slot_group"": ""maneuvers"",
                        ""element"": ""${maneuver}"",
                        ""source"": ""$1""
                    }
                ]
            }");

            var effect = new Effect(effectJson);
            // Include "$2" in first choice to verify single-pass replacement (no re-expansion)
            var applied = effect.ApplyChoices(new[] { "$2", "Heavy", "" });

            Assert.AreEqual("$2 + Heavy ($2, Heavy)", applied.Parameter);
            var appliedJson = (JObject)applied.ToJson();
            CollectionAssert.AreEqual(new[] { "$2" }, appliedJson["weapon familiarity"]!.Select(x => (string)x!).ToArray());
            CollectionAssert.AreEqual(new[] { "Heavy" }, appliedJson["exotic armor proficiencies"]!.Select(x => (string)x!).ToArray());
            CollectionAssert.AreEqual(new[] { "$2, Heavy" }, appliedJson["exotic shield proficiencies"]!.Select(x => (string)x!).ToArray());
            CollectionAssert.AreEqual(
                new[] { "first:$2", "second:Heavy", "all:$2, Heavy", "missing:" },
                appliedJson["flags"]!.Select(x => (string)x!).ToArray());
            Assert.AreEqual("1=$2 2=Heavy 10= all=$2, Heavy", applied.Text[0].Description);
            Assert.AreEqual("${maneuver}", applied.Slots[0].Element);
            Assert.AreEqual("$2", applied.Slots[0].Source);
        }
    }
}
