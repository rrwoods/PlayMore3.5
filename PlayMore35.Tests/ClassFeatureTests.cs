using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class ClassFeatureTests {
        [TestMethod]
        public void ClassFeature_DefaultsIdToName_AndRoundTripsAllOwnedMembers() {
            var json = new JObject {
                ["name"] = "Whirling Frenzy",
                ["effects"] = new JArray {
                    new JObject { ["name"] = "Whirling Frenzy STR" }
                },
                ["flags"] = new JArray {
                    new JObject { ["name"] = "whirling frenzy", ["category"] = "Atk Options" }
                },
                ["choices"] = new JArray {
                    new JObject { ["id"] = "aspect", ["label"] = "Aspect", ["domain"] = "FreeText" }
                },
                ["bonus feat"] = true,
                ["subsystems"] = new JArray { "martial_maneuvers" },
                ["slots"] = new JArray {
                    new JObject {
                        ["subsystem"] = "martial_maneuvers",
                        ["slot_group"] = "maneuvers",
                        ["element"] = "Steel Wind",
                        ["source"] = "Warblade"
                    }
                }
            };

            var feature = new ClassFeature(json);
            Assert.AreEqual("Whirling Frenzy", feature.Name);
            Assert.AreEqual("Whirling Frenzy", feature.Id, "Id must default to Name when omitted.");
            Assert.AreEqual(1, feature.Effects.Count);
            Assert.AreEqual(1, feature.Flags.Count);
            Assert.AreEqual(1, feature.Choices.Count);
            Assert.IsTrue(feature.BonusFeat);
            Assert.AreEqual(1, feature.Subsystems.Count);
            Assert.AreEqual("martial_maneuvers", feature.Subsystems[0]);
            Assert.AreEqual(1, feature.Slots.Count);

            var roundTripped = new ClassFeature((JObject)feature.ToJson());
            Assert.AreEqual("Whirling Frenzy", roundTripped.Id);
            Assert.AreEqual("Whirling Frenzy", roundTripped.Name);
            Assert.AreEqual(1, roundTripped.Effects.Count);
            Assert.AreEqual(1, roundTripped.Flags.Count);
            Assert.AreEqual(1, roundTripped.Choices.Count);
            Assert.IsTrue(roundTripped.BonusFeat);
            Assert.AreEqual(1, roundTripped.Subsystems.Count);
            Assert.AreEqual(1, roundTripped.Slots.Count);

            var explicitIdJson = new JObject {
                ["id"] = "Fighter 1",
                ["name"] = "Bonus Feat",
                ["bonus feat"] = true
            };
            var explicitFeature = new ClassFeature(explicitIdJson);
            Assert.AreEqual("Fighter 1", explicitFeature.Id);
            Assert.AreEqual("Bonus Feat", explicitFeature.Name);
            var rtExplicit = new ClassFeature((JObject)explicitFeature.ToJson());
            Assert.AreEqual("Fighter 1", rtExplicit.Id);
            Assert.AreEqual("Bonus Feat", rtExplicit.Name);
        }

        [TestMethod]
        public void CharacterClass_StoresClassFeatures_AndGatesDelayedSubsystemUnlocks() {
            var level4Grant = new ClassFeature(
                name: "Spells",
                subsystems: new[] { "spellcasting" });

            var paladin = new CharacterClass(
                name: "TestPaladin",
                hitDie: 10,
                classFeatures: new[] {
                    new[] { new ClassFeature(name: "Aura of Good") },
                    new ClassFeature[0],
                    new ClassFeature[0],
                    new[] { level4Grant }
                },
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["spellcasting"] = new SubsystemFeature()
                });

            Assert.AreEqual(4, paladin.ClassFeatures.Count);
            Assert.AreEqual("Aura of Good", paladin.ClassFeatures[0][0].Name);
            Assert.IsFalse(paladin.IsSubsystemUnlocked("spellcasting", 1));
            Assert.IsFalse(paladin.IsSubsystemUnlocked("spellcasting", 3));
            Assert.IsTrue(paladin.IsSubsystemUnlocked("spellcasting", 4));

            var roundTripped = new CharacterClass((JObject)paladin.ToJson());
            Assert.AreEqual(4, roundTripped.ClassFeatures.Count);
            Assert.IsFalse(roundTripped.IsSubsystemUnlocked("spellcasting", 3));
            Assert.IsTrue(roundTripped.IsSubsystemUnlocked("spellcasting", 4));
        }

        [TestMethod]
        public void CharacterSession_EvaluatesClassFeature_ZeroEffectsBonusFeatFlagsSlots_AndDelayedSubsystemUnlock() {
            var baseCatalog = new GameRulesCatalog();
            var customCatalog = new FakeRulesCatalog(inner: baseCatalog);

            var subDef = new SubsystemDefinition("divine_casting", "Divine Casting");
            subDef.SlotGroups["domains"] = new SlotGroupDefinition(name: "domains", capacityStat: "domain_slots");
            subDef.Elements["Sun"] = new SubsystemElement { Name = "Sun", Type = "domain" };
            customCatalog.SubsystemsMap[subDef.Id] = subDef;

            var subFeature = new SubsystemFeature();
            subFeature.Stats.Add("caster_level:custom");
            subFeature.Effects.Add(new Effect(new JObject {
                ["name"] = "caster_level:custom",
                ["modifiers"] = new JArray {
                    new JObject {
                        ["affects"] = "caster_level:custom",
                        ["mod"] = new JObject {
                            ["type"] = "untyped",
                            ["amounts"] = new JArray { new JObject { ["stat value"] = "HolyKnight level" } }
                        }
                    }
                }
            }));

            var level1Flavor = new ClassFeature(name: "Code of Conduct");
            var level1BonusFeat = new ClassFeature(
                name: "Bonus Feat",
                id: "HolyKnight 1",
                bonusFeat: true,
                flags: new[] { new FlagDefinition(new JObject { ["name"] = "smite_evil", ["category"] = "Atk Options" }) },
                slots: new[] {
                    new SubsystemSlotGrant(new JObject {
                        ["subsystem"] = "divine_casting",
                        ["slot_group"] = "domains",
                        ["element"] = "Sun",
                        ["source"] = "HolyKnight"
                    })
                });
            var level4Spells = new ClassFeature(
                name: "Spells",
                subsystems: new[] { "divine_casting" },
                effects: new[] {
                    new Effect(new JObject {
                        ["name"] = "Divine Grace",
                        ["modifiers"] = new JArray {
                            new JObject {
                                ["affects"] = "Fort saves",
                                ["mod"] = new JObject {
                                    ["type"] = "untyped",
                                    ["amounts"] = new JArray { new JObject { ["fixed"] = 2 } }
                                }
                            }
                        }
                    })
                });

            var holyKnight = new CharacterClass(
                name: "HolyKnight",
                hitDie: 10,
                classFeatures: new[] {
                    new[] { level1Flavor, level1BonusFeat },
                    new ClassFeature[0],
                    new ClassFeature[0],
                    new[] { level4Spells }
                },
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["divine_casting"] = subFeature
                });
            customCatalog.ClassesMap["HolyKnight"] = holyKnight;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("HolyKnight");
            var session = new CharacterSession(character, customCatalog);

            // Level 1: bonus feat slot, flag, and slot grant active; delayed subsystem stats/effects NOT unlocked yet.
            var featSlots = session.GetFeatSlots();
            Assert.IsTrue(featSlots[1].Contains(ProgressionSlotKey.Class("HolyKnight", 1)));
            Assert.IsTrue(session.Dynamic.ControllableFlags.Any(f => f.Name == "smite_evil"));
            Assert.AreEqual(0, session.GetStatValue("caster_level:custom"), "Subsystem stats must not be active before unlock level 4.");
            Assert.AreEqual(1, character.Subsystems["divine_casting"].Slots["domains"].Count);

            // Level 2 & 3: still not unlocked
            session.AddLevel();
            session.SetClassLevel(1, "HolyKnight");
            session.AddLevel();
            session.SetClassLevel(2, "HolyKnight");
            Assert.AreEqual(0, session.GetStatValue("caster_level:custom"));

            // Level 4: Spells feature unlocks divine_casting and applies its effect
            session.AddLevel();
            session.SetClassLevel(3, "HolyKnight");
            Assert.AreEqual(4, session.GetStatValue("caster_level:custom"));
        }

        [TestMethod]
        public void ClassFeature_RoundTripsDescription_AndOmitsWhenBlank() {
            var withDesc = new ClassFeature(new JObject {
                ["name"] = "pounce",
                ["description"] = "Make a full attack on a charge."
            });
            Assert.AreEqual("Make a full attack on a charge.", withDesc.Description);

            var rtWithDescJson = (JObject)withDesc.ToJson();
            Assert.AreEqual("Make a full attack on a charge.", (string?)rtWithDescJson["description"]);
            var rtWithDesc = new ClassFeature(rtWithDescJson);
            Assert.AreEqual("Make a full attack on a charge.", rtWithDesc.Description);

            var withoutDesc = new ClassFeature(new JObject { ["name"] = "evasion" });
            Assert.AreEqual("", withoutDesc.Description);
            var rtWithoutDescJson = (JObject)withoutDesc.ToJson();
            Assert.IsNull(rtWithoutDescJson["description"]);
        }
    }
}
