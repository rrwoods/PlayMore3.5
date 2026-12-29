using System;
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
    public class ChoiceBindingIndexTests {
        private IRulesCatalog baseCatalog = null!;

        [TestInitialize]
        public void Setup() {
            baseCatalog = new GameRulesCatalog();
        }

        private static SubsystemDefinition CreateSyntheticAspectsCatalog() {
            var def = new SubsystemDefinition("synthetic_aspects", "Synthetic Aspects") {
                ElementType = "aspect"
            };

            var flameJson = new JObject {
                ["name"] = "Flame",
                ["type"] = "aspect",
                ["favored_weapon"] = "scimitar",
                ["associated_weapons"] = new JArray("scimitar", "dagger"),
                ["spells"] = new JObject {
                    ["1"] = "Spark",
                    ["2"] = new JArray("Ember Bolt", "Heat Wave")
                },
                ["class skills"] = new JArray("Intimidate"),
                ["flags"] = new JArray(new JObject {
                    ["name"] = "flame_auto_flag",
                    ["category"] = "Test",
                    ["description"] = "Should NOT be auto-projected."
                }),
                ["effects"] = new JObject {
                    ["passive"] = new JArray(
                        new Effect("Flame Auto Effect")
                            .AddModifier("STR score", new Modifier(6, ModifierTypes.UNTYPED))
                            .ToJson())
                }
            };
            def.Elements["Flame"] = new SubsystemElement(flameJson);

            var frostJson = new JObject {
                ["name"] = "Frost",
                ["type"] = "aspect",
                ["favored_weapon"] = "halberd",
                ["associated_weapons"] = new JArray("halberd", "spear"),
                ["spells"] = new JObject {
                    ["1"] = "Chill",
                    ["2"] = "Ice Lance"
                }
            };
            def.Elements["Frost"] = new SubsystemElement(frostJson);

            var stormJson = new JObject {
                ["name"] = "Storm",
                ["type"] = "aspect",
                ["favored_weapon"] = "longbow",
                ["associated_weapons"] = new JArray("longbow"),
                ["spells"] = new JObject {
                    ["1"] = "Gust"
                }
            };
            def.Elements["Storm"] = new SubsystemElement(stormJson);

            return def;
        }

        private FakeRulesCatalog BuildSyntheticCatalog() {
            var fake = new FakeRulesCatalog(inner: baseCatalog);
            fake.RegisterSubsystem(CreateSyntheticAspectsCatalog());

            var alphaFeature = new ClassFeature(new JObject {
                ["name"] = "Elemental Attunement",
                ["description"] = "Choose two elemental aspects.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "aspect_1",
                        ["key"] = "aspect",
                        ["label"] = "First Aspect",
                        ["domain"] = "synthetic_aspects"
                    },
                    new JObject {
                        ["id"] = "aspect_2",
                        ["key"] = "aspect",
                        ["label"] = "Second Aspect",
                        ["domain"] = "synthetic_aspects"
                    }
                }
            });
            fake.ClassesMap["AlphaClass"] = new CharacterClass(
                name: "AlphaClass",
                hitDie: 8,
                classFeatures: new[] { new[] { alphaFeature } });

            var betaFeature = new ClassFeature(new JObject {
                ["name"] = "Secondary Attunement",
                ["description"] = "Choose one elemental aspect.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "beta_aspect",
                        ["key"] = "aspect",
                        ["label"] = "Beta Aspect",
                        ["domain"] = "synthetic_aspects"
                    }
                }
            });
            fake.ClassesMap["BetaClass"] = new CharacterClass(
                name: "BetaClass",
                hitDie: 6,
                classFeatures: new[] { new[] { betaFeature } });

            return fake;
        }

        [TestMethod]
        public void ChoiceBindingIndex_Collect_PublishesPureValueBindingsWithoutAutoProjectingMechanics() {
            var catalog = BuildSyntheticCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("BetaClass");

            var session = new CharacterSession(character, catalog);
            var alphaSlot = ProgressionSlotKey.Class("AlphaClass", 1);
            var betaSlot = ProgressionSlotKey.Class("BetaClass", 1);

            int baseStr = session.GetStatistic("STR score").Value;

            session.SetClassFeatureChoice(alphaSlot, "Elemental Attunement", "aspect_1", "Flame");
            session.SetClassFeatureChoice(alphaSlot, "Elemental Attunement", "aspect_2", "Frost");
            session.SetClassFeatureChoice(betaSlot, "Secondary Attunement", "beta_aspect", "Storm");

            // Pure-value invariant: selecting Flame NEVER auto-projects Effects, ClassSkills, Flags, or Slots.
            Assert.AreEqual(baseStr, session.GetStatistic("STR score").Value, "Collect must not auto-project element Effects.");
            Assert.IsFalse(session.IsClassSkill("Intimidate", 0), "Collect must not auto-project element ClassSkills.");
            Assert.IsFalse(session.GetControllableFlags().Any(f => f.Name == "flame_auto_flag"), "Collect must not auto-project element Flags.");

            // Deterministic ordering: (AcquisitionLevel, Slot, FeatureId, DescriptorIndex)
            var bindings = session.ChoiceBindings.GetBindings("aspect", ChoiceBindingScope.Character());
            Assert.AreEqual(3, bindings.Count);
            Assert.AreEqual("aspect_1", bindings[0].ChoiceId);
            Assert.AreEqual("aspect", bindings[0].Key);
            Assert.AreEqual("Flame", bindings[0].Value);
            Assert.AreEqual(1, bindings[0].AcquisitionLevel);
            Assert.AreEqual("AlphaClass", bindings[0].Source);
            Assert.IsNotNull(bindings[0].Element);
            Assert.AreEqual("Flame", bindings[0].Element!.Name);

            Assert.AreEqual("aspect_2", bindings[1].ChoiceId);
            Assert.AreEqual("Frost", bindings[1].Value);
            Assert.AreEqual(1, bindings[1].AcquisitionLevel);

            Assert.AreEqual("beta_aspect", bindings[2].ChoiceId);
            Assert.AreEqual("Storm", bindings[2].Value);
            Assert.AreEqual(2, bindings[2].AcquisitionLevel);
            Assert.AreEqual("BetaClass", bindings[2].Source);
        }

        [TestMethod]
        public void ChoiceBindingIndex_Resolve_SupportsScopesDottedPropertiesAndFlattening() {
            var catalog = BuildSyntheticCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");
            character.classLevels.Add("BetaClass");

            var session = new CharacterSession(character, catalog);
            var alphaSlot = ProgressionSlotKey.Class("AlphaClass", 1);
            var betaSlot = ProgressionSlotKey.Class("BetaClass", 1);

            session.SetClassFeatureChoice(alphaSlot, "Elemental Attunement", "aspect_1", "Flame");
            session.SetClassFeatureChoice(alphaSlot, "Elemental Attunement", "aspect_2", "Frost");
            session.SetClassFeatureChoice(betaSlot, "Secondary Attunement", "beta_aspect", "Storm");

            var index = session.ChoiceBindings;

            // Character scope
            CollectionAssert.AreEqual(
                new[] { "Flame", "Frost", "Storm" },
                index.Resolve("aspect", ChoiceBindingScope.Character()).ToList());

            // Source scope
            CollectionAssert.AreEqual(
                new[] { "Flame", "Frost" },
                index.Resolve("aspect", ChoiceBindingScope.ForSource("AlphaClass")).ToList());
            CollectionAssert.AreEqual(
                new[] { "Storm" },
                index.Resolve("aspect", ChoiceBindingScope.ForSource("BetaClass")).ToList());

            // Local scope
            CollectionAssert.AreEqual(
                new[] { "Flame", "Frost" },
                index.Resolve("aspect", ChoiceBindingScope.Local(alphaSlot, "Elemental Attunement")).ToList());
            CollectionAssert.AreEqual(
                new[] { "Flame" },
                index.Resolve("aspect_1", ChoiceBindingScope.Local(alphaSlot, "Elemental Attunement")).ToList());

            // Dotted scalar property traversal
            CollectionAssert.AreEqual(
                new[] { "scimitar", "halberd" },
                index.Resolve("aspect.favored_weapon", ChoiceBindingScope.ForSource("AlphaClass")).ToList());
            CollectionAssert.AreEqual(
                new[] { "scimitar" },
                index.Resolve("aspect_1.favored_weapon", ChoiceBindingScope.Local(alphaSlot, "Elemental Attunement")).ToList());

            // Dotted list property flattening
            CollectionAssert.AreEqual(
                new[] { "scimitar", "dagger", "halberd", "spear" },
                index.Resolve("aspect.associated_weapons", ChoiceBindingScope.ForSource("AlphaClass")).ToList());

            // Dotted level-map traversal (specific key and full map flattening)
            CollectionAssert.AreEqual(
                new[] { "Spark", "Chill" },
                index.Resolve("aspect.spells.1", ChoiceBindingScope.ForSource("AlphaClass")).ToList());
            CollectionAssert.AreEqual(
                new[] { "Ember Bolt", "Heat Wave", "Ice Lance" },
                index.Resolve("aspect.spells.2", ChoiceBindingScope.ForSource("AlphaClass")).ToList());
            CollectionAssert.AreEqual(
                new[] { "Spark", "Ember Bolt", "Heat Wave", "Chill", "Ice Lance" },
                index.Resolve("aspect.spells", ChoiceBindingScope.ForSource("AlphaClass")).ToList());

            // Temporal filtering (AsOfLevel and ExcludeSlot/ExcludeChoiceId)
            CollectionAssert.AreEqual(
                new[] { "Flame", "Frost" },
                index.Resolve("aspect", ChoiceBindingScope.Character(asOfLevel: 1)).ToList());
            CollectionAssert.AreEqual(
                new[] { "Frost", "Storm" },
                index.Resolve("aspect", ChoiceBindingScope.Character(excludeSlot: alphaSlot, excludeChoiceId: "aspect_1")).ToList());
            CollectionAssert.AreEqual(
                new[] { "Storm" },
                index.Resolve("aspect", ChoiceBindingScope.Character(excludeSlot: alphaSlot)).ToList());
        }

        [TestMethod]
        public void ChoiceBindingIndex_ThreadedReadOnlyIntoEffectPoolAndSubsystemEnvironment() {
            var catalog = BuildSyntheticCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaClass");

            var session = new CharacterSession(character, catalog);
            var alphaSlot = ProgressionSlotKey.Class("AlphaClass", 1);
            session.SetClassFeatureChoice(alphaSlot, "Elemental Attunement", "aspect_1", "Flame");

            Assert.AreSame(session.ChoiceBindings, session.Dynamic.ChoiceBindings);
            Assert.AreSame(session.ChoiceBindings, session.Dynamic.Effects.ChoiceBindings);
            Assert.AreSame(session.ChoiceBindings, session.CurrentEnvironment.ChoiceBindings);

            // Snapshot slicer preserves ChoiceBindings at level 1
            var snapshotAt1 = session.GetSessionAtLevel(1);
            CollectionAssert.AreEqual(
                new[] { "Flame" },
                snapshotAt1.ChoiceBindings.Resolve("aspect", ChoiceBindingScope.Character()).ToList());
        }
    }
}
