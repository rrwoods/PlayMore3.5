using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Prerequisites;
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
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "enemy",
                        ["label"] = "Favored Enemy",
                        ["domain"] = "FreeText"
                    }
                },
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Favored Enemy",
                        ["parameter"] = "$",
                        ["text"] = new JArray {
                            new JObject {
                                ["category"] = "Special Attacks",
                                ["text"] = "Bonus against $."
                            }
                        }
                    }
                }
            };
            var rangerClass = new CharacterClass(
                name: "CustomRanger",
                hitDie: 8,
                classFeatures: new[] {
                    new[] { new ClassFeature(featureJson) }
                });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["CustomRanger"] = rangerClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("CustomRanger");
            var session = new CharacterSession(character, customCatalog);

            var granted = session.GetGrantedClassFeatures(0);
            Assert.AreEqual(1, granted.Count);
            Assert.AreEqual("Favored Enemy", granted[0].ClassFeature.Id);
            Assert.AreEqual(ProgressionSlotKey.Class("CustomRanger", 1), granted[0].Slot);
            Assert.AreEqual("CustomRanger", granted[0].ClassName);
            Assert.AreEqual(1, granted[0].ClassLevel);
            Assert.AreEqual(1, granted[0].ClassFeature.Choices.Count);
            Assert.AreEqual("enemy", granted[0].ClassFeature.Choices[0].Id);

            session.SetClassFeatureChoice(granted[0].Slot, "Favored Enemy", "enemy", "Undead");
            Assert.AreEqual("Undead", session.GetClassFeatureChoice(granted[0].Slot, "Favored Enemy", "enemy"));
            Assert.AreEqual("Undead", session.GetGrantedClassFeatures(0).Single().SelectedChoices["enemy"]);

            var textEffects = session.GetTextEffects();
            Assert.IsTrue(textEffects.Values.SelectMany(x => x).Any(t => t.Description.Contains("Undead")));

            session.ClearClassFeatureChoice(granted[0].Slot, "Favored Enemy");
            Assert.IsNull(session.GetClassFeatureChoice(granted[0].Slot, "Favored Enemy", "enemy"));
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
                    new[] { new ClassFeature(stanceFeatureJson) }
                });

            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["ShadowKnight"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("ShadowKnight");
            var session = new CharacterSession(character, customCatalog);

            var slot = ProgressionSlotKey.Class("ShadowKnight", 1);
            var desc = session.GetGrantedClassFeatures(0).Single().ClassFeature.Choices.Single();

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
            customCatalog.ItemsMap["Shadow Crown"] = new Item(ItemSlotKind.HEAD, new Effect(grantEffectJson), "Grants feat");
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
                ["effects"] = new JArray {
                    new JObject {
                        ["name"] = "Dual Mastery",
                        ["text"] = new JArray {
                            new JObject {
                                ["category"] = "Special Attacks",
                                ["text"] = "Primary: $1, Secondary: $2, All: $."
                            }
                        },
                        ["flags"] = new JArray { "primary:$1", "secondary:$2" }
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "DualMaster",
                hitDie: 10,
                classFeatures: new[] {
                    new[] { new ClassFeature(featureJson) }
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

        [TestMethod]
        public void SlotLevelResolution_ClassFeatureSlot_ResolvesWithoutGetFeatSlotLevel() {
            var featureJson = new JObject {
                ["name"] = "Favored Enemy",
                ["parameter"] = "$",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "enemy",
                        ["label"] = "Favored Enemy",
                        ["domain"] = "FreeText"
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "CustomRanger",
                hitDie: 8,
                classFeatures: new[] {
                    new[] { new ClassFeature(featureJson) }
                });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["CustomRanger"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("CustomRanger");
            var session = new CharacterSession(character, customCatalog);

            var cfSlot = ProgressionSlotKey.Class("CustomRanger", 1);
            session.SetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy", "Undead");

            // CustomRanger 1 is not a feat slot, so GetFeatSlotLevel returns 0.
            Assert.AreEqual(0, session.GetFeatSlotLevel(cfSlot));

            // Snapshot slicing and session slot-level resolution still resolve CustomRanger 1 at character level 2.
            Assert.IsNull(session.GetSessionAtLevel(1).GetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy"));
            Assert.AreEqual("Undead", session.GetSessionAtLevel(2).GetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy"));
        }

        [TestMethod]
        public void CharacterSession_ClassLevelChangedOrRemoved_PrunesOrphanedClassFeatureChoicesAndRestoresInSession() {
            var featureJson = new JObject {
                ["name"] = "Favored Enemy",
                ["parameter"] = "$",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "enemy",
                        ["label"] = "Favored Enemy",
                        ["domain"] = "FreeText"
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "CustomRanger",
                hitDie: 8,
                classFeatures: new[] {
                    new[] { new ClassFeature(featureJson) }
                });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["CustomRanger"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("CustomRanger");
            var session = new CharacterSession(character, customCatalog);

            var cfSlot = ProgressionSlotKey.Class("CustomRanger", 1);
            session.SetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy", "Undead");
            Assert.AreEqual(1, session.Character.classFeatureChoices.Count);

            // Replace class level with Fighter -> orphaned choice pruned from Character
            session.SetClassLevel(0, "Fighter");
            Assert.AreEqual(0, session.Character.classFeatureChoices.Count);
            Assert.IsNull(session.GetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy"));

            // Restore CustomRanger at level 1 -> restored from in-session cache
            session.SetClassLevel(0, "CustomRanger");
            Assert.AreEqual(1, session.Character.classFeatureChoices.Count);
            Assert.AreEqual("Undead", session.GetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy"));

            // Explicit clear removes from in-session cache so re-toggling does not resurrect
            session.ClearClassFeatureChoice(cfSlot, "Favored Enemy");
            session.SetClassLevel(0, "Fighter");
            session.SetClassLevel(0, "CustomRanger");
            Assert.AreEqual(0, session.Character.classFeatureChoices.Count);
            Assert.IsNull(session.GetClassFeatureChoice(cfSlot, "Favored Enemy", "enemy"));
        }

        [TestMethod]
        public void CharacterSession_ClassFeatureChoice_ValidateSingleAndBatch_HandlesSubsystemAndNonSubsystemDescriptors() {
            var stanceDesc = new ChoiceDescriptor(
                id: "stance",
                label: "Choose stance",
                domain: "SubsystemElements",
                filter: "stance",
                minimumPrerequisiteCount: 0,
                slotGroup: "stances");
            var classChoiceDesc = new ChoiceDescriptor(
                id: "affinity",
                label: "Class Affinity",
                domain: "CharacterClasses");
            var freeTextDesc = new ChoiceDescriptor(
                id: "enemy",
                label: "Favored Enemy",
                domain: "FreeText");

            var customClass = new CharacterClass(
                name: "ShadowKnight",
                hitDie: 10,
                classFeatures: new[] {
                    new[] {
                        new ClassFeature(new JObject {
                            ["name"] = "Martial Training",
                            ["choices"] = new JArray {
                                stanceDesc.ToJson(),
                                classChoiceDesc.ToJson(),
                                freeTextDesc.ToJson()
                            }
                        })
                    }
                });
            var prestigeClass = new CharacterClass(
                name: "MysticBlade",
                hitDie: 8,
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Base attack bonus"",""min"":6}]")));

            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["ShadowKnight"] = customClass;
            customCatalog.ClassesMap["MysticBlade"] = prestigeClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("ShadowKnight");
            var session = new CharacterSession(character, customCatalog);
            var slot = ProgressionSlotKey.Class("ShadowKnight", 1);

            // 1. Subsystem ChoiceDescriptor: batch matches single
            var subTemplate = new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassFeature,
                choiceValue: "",
                acquisitionLevel: 2,
                targetSource: "Warblade",
                descriptor: stanceDesc,
                slot: slot);
            var subBatch = session.ValidateProgressionChoices(subTemplate, new[] { "Thicket of Blades", "Stonefoot Stance" });
            Assert.IsTrue(subBatch["Thicket of Blades"].Any(w => w.Kind == WarningKind.Unmet));
            Assert.AreEqual(0, subBatch["Stonefoot Stance"].Count);

            // 2. Non-subsystem ChoiceDescriptor (CharacterClasses): single and batch surface unmet prerequisite warnings
            var classTemplate = new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassFeature,
                choiceValue: "",
                acquisitionLevel: 1,
                descriptor: classChoiceDesc,
                slot: slot);
            var singlePrestige = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassFeature,
                choiceValue: "MysticBlade",
                acquisitionLevel: 1,
                descriptor: classChoiceDesc,
                slot: slot));
            Assert.IsTrue(singlePrestige.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Prerequisite));

            var classBatch = session.ValidateProgressionChoices(classTemplate, new[] { "MysticBlade", "Fighter" });
            Assert.IsTrue(classBatch["MysticBlade"].Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Prerequisite));
            Assert.AreEqual(0, classBatch["Fighter"].Count);

            // 3. Non-subsystem ChoiceDescriptor (FreeText): single and batch return empty warnings
            var freeTemplate = new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassFeature,
                choiceValue: "",
                acquisitionLevel: 1,
                descriptor: freeTextDesc,
                slot: slot);
            var freeBatch = session.ValidateProgressionChoices(freeTemplate, new[] { "Undead" });
            Assert.AreEqual(0, freeBatch["Undead"].Count);
        }

        [TestMethod]
        public void CharacterSession_GetGrantedClassFeatures_ReturnsPassiveAndChoiceFeaturesCaseInsensitively() {
            var passiveFeature = new ClassFeature(
                name: "Battle Clarity",
                effects: new[] {
                    new Effect(new JObject {
                        ["name"] = "Battle Clarity",
                        ["text"] = new JArray {
                            new JObject {
                                ["category"] = "Saving Throws",
                                ["text"] = "Add Int bonus to Reflex saves."
                            }
                        }
                    })
                });
            var choiceFeature = new ClassFeature(new JObject {
                ["name"] = "Weapon Aptitude",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "weapon",
                        ["label"] = "Weapon",
                        ["domain"] = "FreeText"
                    }
                }
            });
            var customClass = new CharacterClass(
                name: "BladeMaster",
                hitDie: 10,
                classFeatures: new[] {
                    new[] { passiveFeature, choiceFeature },
                    new[] { new ClassFeature("Uncanny Dodge") }
                });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["BladeMaster"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("blademaster");
            character.classLevels.Add("BLADEMASTER");
            var session = new CharacterSession(character, customCatalog);

            var level0 = session.GetGrantedClassFeatures(0);
            Assert.AreEqual(2, level0.Count);
            Assert.AreEqual("Battle Clarity", level0[0].ClassFeature.Name);
            Assert.AreEqual(0, level0[0].SelectedChoices.Count);
            Assert.AreEqual(1, level0[0].ClassLevel);

            Assert.AreEqual("Weapon Aptitude", level0[1].ClassFeature.Name);
            Assert.AreEqual(1, level0[1].ClassFeature.Choices.Count);

            var level1 = session.GetGrantedClassFeatures(1);
            Assert.AreEqual(1, level1.Count);
            Assert.AreEqual("Uncanny Dodge", level1[0].ClassFeature.Name);
            Assert.AreEqual(2, level1[0].ClassLevel);
        }

        [TestMethod]
        public void ChoiceDescriptor_Key_DefaultsToIdAndRoundTripsWhenDistinct() {
            var defaultKeyJson = new JObject {
                ["id"] = "domain",
                ["label"] = "Domain",
                ["domain"] = "domains"
            };
            var defaultDesc = new ChoiceDescriptor(defaultKeyJson);
            Assert.AreEqual("domain", defaultDesc.Id);
            Assert.AreEqual("domain", defaultDesc.Key);
            var defaultRoundTrip = (JObject)defaultDesc.ToJson();
            Assert.IsNull(defaultRoundTrip["key"], "ToJson should omit 'key' when it equals 'id'.");

            var distinctKeyJson = new JObject {
                ["id"] = "domain_1",
                ["key"] = "domain",
                ["label"] = "First Domain",
                ["domain"] = "domains"
            };
            var distinctDesc = new ChoiceDescriptor(distinctKeyJson);
            Assert.AreEqual("domain_1", distinctDesc.Id);
            Assert.AreEqual("domain", distinctDesc.Key);
            var distinctRoundTrip = (JObject)distinctDesc.ToJson();
            Assert.AreEqual("domain", (string?)distinctRoundTrip["key"]);

            var deserialized = new ChoiceDescriptor(distinctRoundTrip);
            Assert.AreEqual("domain_1", deserialized.Id);
            Assert.AreEqual("domain", deserialized.Key);
        }
    }
}
