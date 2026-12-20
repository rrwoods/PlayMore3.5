using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class ClassFeatureChoiceTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void ClassFeatureAssignment_JsonRoundTripAndEquality_PreservesSlotFeatureAndChoices() {
            var slot = ProgressionSlotKey.Class("Ranger", 1);
            var original = new ClassFeatureAssignment(slot, "Favored Enemy", new Dictionary<string, string> {
                { "enemy", "Undead" }
            });

            var json = (JObject)original.ToJson();
            var deserialized = new ClassFeatureAssignment(json);

            Assert.AreEqual(original, deserialized);
            Assert.AreEqual(slot, deserialized.Slot);
            Assert.AreEqual("Favored Enemy", deserialized.FeatureId);
            Assert.AreEqual("Undead", deserialized.Choices["enemy"]);
        }

        [TestMethod]
        public void Character_JsonRoundTrip_PersistsClassFeatureChoices() {
            var character = new Character();
            character.classLevels.Add("Ranger");
            character.classFeatureChoices.Add(new ClassFeatureAssignment(
                ProgressionSlotKey.Class("Ranger", 1),
                "Favored Enemy",
                new Dictionary<string, string> { { "enemy", "Aberration" } }));

            var json = (JObject)character.ToJson();
            var restored = new Character(json);

            Assert.AreEqual(1, restored.classFeatureChoices.Count);
            Assert.AreEqual(ProgressionSlotKey.Class("Ranger", 1), restored.classFeatureChoices[0].Slot);
            Assert.AreEqual("Favored Enemy", restored.classFeatureChoices[0].FeatureId);
            Assert.AreEqual("Aberration", restored.classFeatureChoices[0].Choices["enemy"]);
        }

        [TestMethod]
        public void CharacterSession_ClassFeatureChoices_ProjectsAppliesInDynamicStateAndClears() {
            var featureJson = new JObject {
                ["name"] = "Favored Enemy",
                ["parameter"] = "$",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "enemy",
                        ["label"] = "Favored Enemy",
                        ["domain"] = "FreeText"
                    }
                },
                ["text"] = new JArray {
                    new JObject {
                        ["category"] = "Special Attacks",
                        ["text"] = "Bonus against $."
                    }
                }
            };
            var rangerClass = new CharacterClass(
                name: "CustomRanger",
                hitDie: 8,
                classFeatures: new[] {
                    new[] { new Effect(featureJson) }
                });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["CustomRanger"] = rangerClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("CustomRanger");
            var session = new CharacterSession(character, customCatalog);

            var slots = session.GetClassFeatureSlots(0);
            Assert.AreEqual(1, slots.Count);
            Assert.AreEqual("Favored Enemy", slots[0].FeatureId);
            Assert.AreEqual(ProgressionSlotKey.Class("CustomRanger", 1), slots[0].Slot);
            Assert.AreEqual(1, slots[0].Choices.Count);
            Assert.AreEqual("enemy", slots[0].Choices[0].Id);

            session.SetClassFeatureChoice(slots[0].Slot, "Favored Enemy", "enemy", "Undead");
            Assert.AreEqual("Undead", session.GetClassFeatureChoice(slots[0].Slot, "Favored Enemy", "enemy"));

            var textEffects = session.GetTextEffects();
            Assert.IsTrue(textEffects.Values.SelectMany(x => x).Any(t => t.Description.Contains("Undead")));

            session.ClearClassFeatureChoice(slots[0].Slot, "Favored Enemy");
            Assert.IsNull(session.GetClassFeatureChoice(slots[0].Slot, "Favored Enemy", "enemy"));
            Assert.AreEqual(0, session.Character.classFeatureChoices.Count);
        }

        [TestMethod]
        public void CharacterSession_ClassFeatureChoice_EvaluateDualPass_DetectsUnmetAndItemDependentWarnings() {
            // Build a synthetic class with a class feature that grants a martial stance choice requiring 1 Shadow Hand maneuver
            var stanceFeatureJson = new JObject {
                ["name"] = "Martial Training",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "stance",
                        ["label"] = "Choose stance",
                        ["domain"] = "SubsystemElements",
                        ["filter"] = "stance",
                        ["slotGroup"] = "stances",
                        ["minimumPrerequisiteCount"] = 1
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "ShadowKnight",
                hitDie: 10,
                classFeatures: new[] {
                    new[] { new Effect(stanceFeatureJson) }
                });

            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["ShadowKnight"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("ShadowKnight");
            var session = new CharacterSession(character, customCatalog);

            var slot = ProgressionSlotKey.Class("ShadowKnight", 1);
            var desc = session.GetClassFeatureSlots(0).Single().Choices.Single();

            // Island of Blades requires 1 Shadow Hand maneuver (unmet without maneuver or item)
            var ctx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassFeature,
                choiceValue: "Island of Blades",
                acquisitionLevel: 1,
                targetSource: "Feats",
                descriptor: desc,
                slot: slot);

            var unmetWarnings = session.ValidateProgressionChoice(ctx);
            Assert.IsTrue(unmetWarnings.Any(w => w.Kind == WarningKind.Unmet));

            // Equip an item granting Shadow Hand maneuver (Clinging Shadow Strike) -> ItemDependent warning via EvaluateDualPass
            var grantEffectJson = new JObject {
                ["name"] = "Shadow Crown",
                ["slots"] = new JArray {
                    new JObject {
                        ["subsystem"] = "martial_maneuvers",
                        ["slot_group"] = "maneuvers",
                        ["element"] = "Clinging Shadow Strike",
                        ["source"] = "Items"
                    }
                }
            };
            customCatalog.ItemsMap["Shadow Crown"] = new Item(Equipped.Slot.HEAD, new Effect(grantEffectJson));
            character.equipped.SlottedItems[Equipped.Slot.HEAD] = "Shadow Crown";
            session.Recalculate();

            var itemDependentWarnings = session.ValidateProgressionChoice(ctx);
            Assert.IsTrue(itemDependentWarnings.Any(w => w.Kind == WarningKind.ItemDependent));
        }

        [TestMethod]
        public void CharacterSession_MultiChoiceClassFeature_ProjectsAllChoicesIntoEffects() {
            var featureJson = new JObject {
                ["name"] = "Dual Mastery",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "primary",
                        ["label"] = "Primary",
                        ["domain"] = "FreeText"
                    },
                    new JObject {
                        ["id"] = "secondary",
                        ["label"] = "Secondary",
                        ["domain"] = "FreeText"
                    }
                },
                ["text"] = new JArray {
                    new JObject {
                        ["category"] = "Special Attacks",
                        ["text"] = "Primary: $1, Secondary: $2, All: $."
                    }
                },
                ["flags"] = new JArray { "primary:$1", "secondary:$2" }
            };
            var customClass = new CharacterClass(
                name: "DualMaster",
                hitDie: 10,
                classFeatures: new[] {
                    new[] { new Effect(featureJson) }
                });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["DualMaster"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("DualMaster");
            var session = new CharacterSession(character, customCatalog);

            var slot = ProgressionSlotKey.Class("DualMaster", 1);
            session.SetClassFeatureChoice(slot, "Dual Mastery", "primary", "Longsword");
            session.SetClassFeatureChoice(slot, "Dual Mastery", "secondary", "Shortsword");

            var textEffects = session.GetTextEffects();
            Assert.IsTrue(
                textEffects.Values.SelectMany(x => x)
                    .Any(t => t.Description == "Primary: Longsword, Secondary: Shortsword, All: Longsword, Shortsword."),
                "Expected $1, $2, and $ to expand all selected choices.");
            Assert.IsTrue(session.HasFlag("primary:Longsword"));
            Assert.IsTrue(session.HasFlag("secondary:Shortsword"));
        }
    }
}
