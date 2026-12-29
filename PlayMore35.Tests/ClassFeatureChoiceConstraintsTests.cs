using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class ClassFeatureChoiceConstraintsTests {
        private static readonly GameRulesCatalog SharedCatalog = new GameRulesCatalog();
        [TestMethod]
        public void ChoiceDescriptor_Constraints_RoundTripJsonExplicitly() {
            var json = JObject.Parse(@"{
                ""id"": ""prohibited_2"",
                ""key"": ""prohibited_school"",
                ""label"": ""Prohibited School 2"",
                ""domain"": ""CatalogChoices"",
                ""filter"": ""subsystems:schools"",
                ""exclude_values"": [""Divination"", ""Universal""],
                ""distinct_from"": [""specialty_school"", ""prohibited_1""],
                ""when"": {
                    ""all"": [
                        { ""choice"": { ""key"": ""specialty_school"", ""scope"": ""local"" } },
                        { ""not"": { ""choice"": { ""key"": ""specialty_school"", ""scope"": ""local"", ""equals"": ""Universal"" } } },
                        { ""not"": { ""choice"": { ""key"": ""specialty_school"", ""scope"": ""local"", ""equals"": ""Divination"" } } }
                    ]
                },
                ""unique_scope"": ""source""
            }");

            var desc = new ChoiceDescriptor(json);

            Assert.AreEqual("prohibited_2", desc.Id);
            Assert.AreEqual("prohibited_school", desc.Key);
            CollectionAssert.AreEqual(new[] { "Divination", "Universal" }, desc.ExcludeValues.ToList());
            CollectionAssert.AreEqual(new[] { "specialty_school", "prohibited_1" }, desc.DistinctFrom.ToList());
            Assert.IsNotNull(desc.When);
            Assert.AreEqual(ChoiceUniqueScope.Source, desc.UniqueScope);

            var serialized = (JObject)desc.ToJson();
            var roundTripped = new ChoiceDescriptor(serialized);

            Assert.AreEqual("prohibited_2", roundTripped.Id);
            Assert.AreEqual("prohibited_school", roundTripped.Key);
            CollectionAssert.AreEqual(new[] { "Divination", "Universal" }, roundTripped.ExcludeValues.ToList());
            CollectionAssert.AreEqual(new[] { "specialty_school", "prohibited_1" }, roundTripped.DistinctFrom.ToList());
            Assert.IsNotNull(roundTripped.When);
            Assert.AreEqual(ChoiceUniqueScope.Source, roundTripped.UniqueScope);
            Assert.AreEqual("source", (string?)serialized["unique_scope"]);
        }

        [TestMethod]
        public void ChoiceDescriptor_DefaultConstraints_OmittedFromJson() {
            var desc = new ChoiceDescriptor("plain_choice", "Plain Choice", "CatalogChoices", filter: "skills");
            Assert.AreEqual(0, desc.ExcludeValues.Count);
            Assert.AreEqual(0, desc.DistinctFrom.Count);
            Assert.IsNull(desc.When);
            Assert.AreEqual(ChoiceUniqueScope.None, desc.UniqueScope);

            var serialized = (JObject)desc.ToJson();
            Assert.IsNull(serialized["exclude_values"]);
            Assert.IsNull(serialized["distinct_from"]);
            Assert.IsNull(serialized["when"]);
            Assert.IsNull(serialized["unique_scope"]);
        }

        [TestMethod]
        public void ConditionalArity_TogglesBetweenZeroOneAndTwo_PrunesAndRestoresInSession() {
            var catalog = CreateCatalogWithTraditions();
            var focusFeature = new ClassFeature(JObject.Parse(@"{
                ""id"": ""focus"",
                ""name"": ""Tradition Focus"",
                ""description"": ""Choose a primary tradition and opposed traditions."",
                ""choices"": [
                    {
                        ""id"": ""primary"",
                        ""key"": ""primary_tradition"",
                        ""label"": ""Primary Tradition"",
                        ""domain"": ""traditions""
                    },
                    {
                        ""id"": ""opposed_1"",
                        ""key"": ""opposed_tradition"",
                        ""label"": ""Opposed Tradition 1"",
                        ""domain"": ""traditions"",
                        ""when"": {
                            ""all"": [
                                { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"" } },
                                { ""not"": { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"", ""equals"": ""Omni"" } } }
                            ]
                        }
                    },
                    {
                        ""id"": ""opposed_2"",
                        ""key"": ""opposed_tradition"",
                        ""label"": ""Opposed Tradition 2"",
                        ""domain"": ""traditions"",
                        ""when"": {
                            ""all"": [
                                { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"" } },
                                { ""not"": { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"", ""equals"": ""Omni"" } } },
                                { ""not"": { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"", ""equals"": ""Delta"" } } }
                            ]
                        }
                    }
                ]
            }"));
            var arcanist = new CharacterClass("Arcanist", classFeatures: new[] { new[] { focusFeature } });
            catalog.ClassesMap[arcanist.Name] = arcanist;

            var session = CreateSession(catalog, "Arcanist");
            var slot = ProgressionSlotKey.Class("Arcanist", 1);
            var feature = arcanist.ClassFeatures[0][0];

            // Initially no primary chosen -> only primary descriptor is visible
            CollectionAssert.AreEqual(
                new[] { "primary" },
                session.ChoiceBindings.GetEffectiveDescriptors(slot, feature).Select(d => d.Id).ToList());

            // Pick Alpha -> 2 opposed choices appear
            session.SetClassFeatureChoice(slot, "focus", "primary", "Alpha");
            CollectionAssert.AreEqual(
                new[] { "primary", "opposed_1", "opposed_2" },
                session.ChoiceBindings.GetEffectiveDescriptors(slot, feature).Select(d => d.Id).ToList());

            session.SetClassFeatureChoice(slot, "focus", "opposed_1", "Beta");
            session.SetClassFeatureChoice(slot, "focus", "opposed_2", "Gamma");
            CollectionAssert.AreEqual(
                new[] { "Beta", "Gamma" },
                session.ChoiceBindings.Resolve("opposed_tradition", ChoiceBindingScope.Character()).ToList());

            // Switch primary to Delta -> only opposed_1 stays active; opposed_2 pruned from Character and bindings
            session.SetClassFeatureChoice(slot, "focus", "primary", "Delta");
            CollectionAssert.AreEqual(
                new[] { "primary", "opposed_1" },
                session.ChoiceBindings.GetEffectiveDescriptors(slot, feature).Select(d => d.Id).ToList());
            Assert.AreEqual("Beta", session.GetClassFeatureChoice(slot, "focus", "opposed_1"));
            Assert.IsNull(session.GetClassFeatureChoice(slot, "focus", "opposed_2"));
            CollectionAssert.AreEqual(
                new[] { "Beta" },
                session.ChoiceBindings.Resolve("opposed_tradition", ChoiceBindingScope.Character()).ToList());

            // Switch primary to Omni -> 0 opposed choices active; opposed_1 also pruned
            session.SetClassFeatureChoice(slot, "focus", "primary", "Omni");
            CollectionAssert.AreEqual(
                new[] { "primary" },
                session.ChoiceBindings.GetEffectiveDescriptors(slot, feature).Select(d => d.Id).ToList());
            Assert.IsNull(session.GetClassFeatureChoice(slot, "focus", "opposed_1"));
            Assert.IsNull(session.GetClassFeatureChoice(slot, "focus", "opposed_2"));
            Assert.AreEqual(0, session.ChoiceBindings.Resolve("opposed_tradition", ChoiceBindingScope.Character()).Count);

            // Switch back to Alpha -> both opposed choices restored from RememberedClassFeatureChoices
            session.SetClassFeatureChoice(slot, "focus", "primary", "Alpha");
            CollectionAssert.AreEqual(
                new[] { "primary", "opposed_1", "opposed_2" },
                session.ChoiceBindings.GetEffectiveDescriptors(slot, feature).Select(d => d.Id).ToList());
            Assert.AreEqual("Beta", session.GetClassFeatureChoice(slot, "focus", "opposed_1"));
            Assert.AreEqual("Gamma", session.GetClassFeatureChoice(slot, "focus", "opposed_2"));
            CollectionAssert.AreEqual(
                new[] { "Beta", "Gamma" },
                session.ChoiceBindings.Resolve("opposed_tradition", ChoiceBindingScope.Character()).ToList());
        }

        [TestMethod]
        public void ExcludeValuesAndDistinctFrom_CatalogChoicesAndSubsystem_ProduceAdvisoryUnmetWarnings() {
            var catalog = CreateCatalogWithTraditions();
            var arcanistFeature = new ClassFeature(JObject.Parse(@"{
                ""id"": ""focus"",
                ""name"": ""Tradition Focus"",
                ""choices"": [
                    {
                        ""id"": ""primary"",
                        ""key"": ""primary_tradition"",
                        ""label"": ""Primary"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions""
                    },
                    {
                        ""id"": ""opposed_1"",
                        ""key"": ""opposed_tradition"",
                        ""label"": ""Opposed 1"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions"",
                        ""exclude_values"": [""Delta"", ""Omni""],
                        ""distinct_from"": [""primary""]
                    },
                    {
                        ""id"": ""opposed_2"",
                        ""key"": ""opposed_tradition"",
                        ""label"": ""Opposed 2"",
                        ""domain"": ""traditions"",
                        ""exclude_values"": [""Delta"", ""Omni""],
                        ""distinct_from"": [""primary"", ""opposed_1""]
                    }
                ]
            }"));
            var arcanist = new CharacterClass("Arcanist", classFeatures: new[] { new[] { arcanistFeature } });
            var openClassFeature = new ClassFeature(JObject.Parse(@"{
                ""id"": ""open_focus"",
                ""name"": ""Open Tradition"",
                ""choices"": [
                    {
                        ""id"": ""pick"",
                        ""label"": ""Tradition"",
                        ""domain"": ""traditions""
                    }
                ]
            }"));
            var openClass = new CharacterClass("Scholar", classFeatures: new[] { new[] { openClassFeature } });
            catalog.ClassesMap[arcanist.Name] = arcanist;
            catalog.ClassesMap[openClass.Name] = openClass;

            var session = CreateSession(catalog, "Arcanist");
            var slot = ProgressionSlotKey.Class("Arcanist", 1);
            session.SetClassFeatureChoice(slot, "focus", "primary", "Alpha");
            session.SetClassFeatureChoice(slot, "focus", "opposed_1", "Beta");

            var opposed1Desc = arcanistFeature.Choices[1];
            var opposed2Desc = arcanistFeature.Choices[2];

            // CatalogChoices descriptor: exclude_values + distinct_from
            var batch1 = session.ValidateProgressionChoices(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "", acquisitionLevel: 1, targetSource: "Arcanist", descriptor: opposed1Desc, slot: slot, featureId: "focus"),
                new[] { "Alpha", "Beta", "Gamma", "Delta", "Omni" });

            Assert.IsTrue(batch1["Delta"].Any(w => w.Kind == WarningKind.Unmet), "Excluded 'Delta' must produce Unmet warning.");
            Assert.IsTrue(batch1["Omni"].Any(w => w.Kind == WarningKind.Unmet), "Excluded 'Omni' must produce Unmet warning.");
            Assert.IsTrue(batch1["Alpha"].Any(w => w.Kind == WarningKind.Unmet), "Sibling duplicate 'Alpha' (distinct_from primary) must produce Unmet warning.");
            Assert.AreEqual(0, batch1["Beta"].Count, "Own current value 'Beta' must not self-conflict.");
            Assert.AreEqual(0, batch1["Gamma"].Count, "Valid 'Gamma' must have 0 warnings.");

            // Subsystem descriptor: exclude_values + distinct_from against BOTH primary and opposed_1 on same slot
            var batch2 = session.ValidateProgressionChoices(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "", acquisitionLevel: 1, targetSource: "Arcanist", descriptor: opposed2Desc, slot: slot, featureId: "focus"),
                new[] { "Alpha", "Beta", "Gamma", "Delta", "Omni" });

            Assert.IsTrue(batch2["Delta"].Any(w => w.Kind == WarningKind.Unmet));
            Assert.IsTrue(batch2["Omni"].Any(w => w.Kind == WarningKind.Unmet));
            Assert.IsTrue(batch2["Alpha"].Any(w => w.Kind == WarningKind.Unmet));
            Assert.IsTrue(batch2["Beta"].Any(w => w.Kind == WarningKind.Unmet));
            Assert.AreEqual(0, batch2["Gamma"].Count);

            // Single validation matches batch
            var singleAlpha = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 1, targetSource: "Arcanist", descriptor: opposed2Desc, slot: slot, featureId: "focus"));
            Assert.IsTrue(singleAlpha.Any(w => w.Kind == WarningKind.Unmet));

            // Non-blocking: user can still choose excluded/duplicate value (Enable, Don't Enforce)
            session.SetClassFeatureChoice(slot, "focus", "opposed_2", "Delta");
            Assert.AreEqual("Delta", session.GetClassFeatureChoice(slot, "focus", "opposed_2"));

            // Shared catalog remains class-agnostic: Scholar without exclude_values gets 0 warnings for Delta/Omni
            var scholarSession = CreateSession(catalog, "Scholar");
            var scholarSlot = ProgressionSlotKey.Class("Scholar", 1);
            var scholarDelta = scholarSession.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Delta", acquisitionLevel: 1, targetSource: "Scholar", descriptor: openClassFeature.Choices[0], slot: scholarSlot, featureId: "open_focus"));
            Assert.AreEqual(0, scholarDelta.Count);
        }

        [TestMethod]
        public void TemporalUniqueness_SlotScope_FlagsLaterSiblingOnly() {
            var catalog = CreateCatalogWithTraditions();
            var dualFeature = new ClassFeature(JObject.Parse(@"{
                ""id"": ""dual_focus"",
                ""name"": ""Dual Focus"",
                ""choices"": [
                    {
                        ""id"": ""pick_1"",
                        ""key"": ""focus_tradition"",
                        ""label"": ""Tradition 1"",
                        ""domain"": ""traditions"",
                        ""unique_scope"": ""slot""
                    },
                    {
                        ""id"": ""pick_2"",
                        ""key"": ""focus_tradition"",
                        ""label"": ""Tradition 2"",
                        ""domain"": ""traditions"",
                        ""unique_scope"": ""slot""
                    }
                ]
            }"));
            catalog.ClassesMap["Arcanist"] = new CharacterClass("Arcanist", classFeatures: new[] { new[] { dualFeature } });

            var session = CreateSession(catalog, "Arcanist");
            var slot = ProgressionSlotKey.Class("Arcanist", 1);
            session.SetClassFeatureChoice(slot, "dual_focus", "pick_1", "Alpha");
            session.SetClassFeatureChoice(slot, "dual_focus", "pick_2", "Alpha");

            var warnPick1 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 1, targetSource: "Arcanist", descriptor: dualFeature.Choices[0], slot: slot, featureId: "dual_focus"));
            var warnPick2 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 1, targetSource: "Arcanist", descriptor: dualFeature.Choices[1], slot: slot, featureId: "dual_focus"));

            Assert.AreEqual(0, warnPick1.Count, "Earlier sibling descriptor must stay clean.");
            Assert.IsTrue(warnPick2.Any(w => w.Kind == WarningKind.Unmet), "Later sibling descriptor must receive Warning Badge.");
        }

        [TestMethod]
        public void TemporalUniqueness_SourceScope_FlagsLaterLevelOnly_AndIsolatesMulticlassSources() {
            var catalog = CreateCatalogWithTraditions();
            var masteryL1 = new ClassFeature(JObject.Parse(@"{
                ""id"": ""mastery_1"",
                ""name"": ""Tradition Mastery"",
                ""choices"": [
                    {
                        ""id"": ""pick"",
                        ""key"": ""mastery_tradition"",
                        ""label"": ""Mastery"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions"",
                        ""unique_scope"": ""source""
                    }
                ]
            }"));
            var masteryL2 = new ClassFeature(JObject.Parse(@"{
                ""id"": ""mastery_2"",
                ""name"": ""Tradition Mastery II"",
                ""choices"": [
                    {
                        ""id"": ""pick"",
                        ""key"": ""mastery_tradition"",
                        ""label"": ""Mastery II"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions"",
                        ""unique_scope"": ""source""
                    }
                ]
            }"));
            var classBMastery = new ClassFeature(JObject.Parse(@"{
                ""id"": ""b_mastery"",
                ""name"": ""B Mastery"",
                ""choices"": [
                    {
                        ""id"": ""pick"",
                        ""key"": ""mastery_tradition"",
                        ""label"": ""B Mastery"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions"",
                        ""unique_scope"": ""source""
                    }
                ]
            }"));

            catalog.ClassesMap["ClassA"] = new CharacterClass("ClassA", classFeatures: new[] { new[] { masteryL1 }, new[] { masteryL2 } });
            catalog.ClassesMap["ClassB"] = new CharacterClass("ClassB", classFeatures: new[] { new[] { classBMastery } });

            // Level 1 = ClassA 1, Level 2 = ClassB 1, Level 3 = ClassA 2
            var session = CreateSession(catalog, "ClassA", "ClassB", "ClassA");
            var slotA1 = ProgressionSlotKey.Class("ClassA", 1);
            var slotB1 = ProgressionSlotKey.Class("ClassB", 1);
            var slotA2 = ProgressionSlotKey.Class("ClassA", 2);

            session.SetClassFeatureChoice(slotA1, "mastery_1", "pick", "Alpha");
            session.SetClassFeatureChoice(slotB1, "b_mastery", "pick", "Alpha");
            session.SetClassFeatureChoice(slotA2, "mastery_2", "pick", "Alpha");

            var warnA1 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 1, targetSource: "ClassA", descriptor: masteryL1.Choices[0], slot: slotA1, featureId: "mastery_1"));
            var warnB1 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 2, targetSource: "ClassB", descriptor: classBMastery.Choices[0], slot: slotB1, featureId: "b_mastery"));
            var warnA2 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 3, targetSource: "ClassA", descriptor: masteryL2.Choices[0], slot: slotA2, featureId: "mastery_2"));

            Assert.AreEqual(0, warnA1.Count, "Earlier Level 1 selection must stay clean.");
            Assert.AreEqual(0, warnB1.Count, "Different class source must be isolated under unique_scope='source'.");
            Assert.IsTrue(warnA2.Any(w => w.Kind == WarningKind.Unmet && w.Message.IndexOf("Level 1", StringComparison.OrdinalIgnoreCase) >= 0),
                "Later Level 3 duplicate for same source must receive Warning Badge referencing Level 1.");
        }

        [TestMethod]
        public void TemporalUniqueness_CharacterScope_FlagsLaterMulticlassSelectionOnly() {
            var catalog = CreateCatalogWithTraditions();
            var aspectA = new ClassFeature(JObject.Parse(@"{
                ""id"": ""aspect_a"",
                ""name"": ""Aspect A"",
                ""choices"": [
                    {
                        ""id"": ""pick"",
                        ""key"": ""shared_aspect"",
                        ""label"": ""Aspect"",
                        ""domain"": ""traditions"",
                        ""unique_scope"": ""character""
                    }
                ]
            }"));
            var aspectB = new ClassFeature(JObject.Parse(@"{
                ""id"": ""aspect_b"",
                ""name"": ""Aspect B"",
                ""choices"": [
                    {
                        ""id"": ""pick"",
                        ""key"": ""shared_aspect"",
                        ""label"": ""Aspect"",
                        ""domain"": ""traditions"",
                        ""unique_scope"": ""character""
                    }
                ]
            }"));

            catalog.ClassesMap["ClassA"] = new CharacterClass("ClassA", classFeatures: new[] { new[] { aspectA } });
            catalog.ClassesMap["ClassB"] = new CharacterClass("ClassB", classFeatures: new[] { new[] { aspectB } });

            var session = CreateSession(catalog, "ClassA", "ClassB");
            var slotA1 = ProgressionSlotKey.Class("ClassA", 1);
            var slotB1 = ProgressionSlotKey.Class("ClassB", 1);

            session.SetClassFeatureChoice(slotA1, "aspect_a", "pick", "Alpha");
            session.SetClassFeatureChoice(slotB1, "aspect_b", "pick", "Alpha");

            var warnA1 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 1, targetSource: "ClassA", descriptor: aspectA.Choices[0], slot: slotA1, featureId: "aspect_a"));
            var warnB1 = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.ClassFeature, "Alpha", acquisitionLevel: 2, targetSource: "ClassB", descriptor: aspectB.Choices[0], slot: slotB1, featureId: "aspect_b"));

            Assert.AreEqual(0, warnA1.Count, "Earlier Level 1 selection must stay clean.");
            Assert.IsTrue(warnB1.Any(w => w.Kind == WarningKind.Unmet && w.Message.IndexOf("Level 1", StringComparison.OrdinalIgnoreCase) >= 0),
                "Later Level 2 multiclass duplicate must receive Warning Badge under unique_scope='character'.");
        }

        [TestMethod]
        public void LevelDetailsAndPicker_ConditionalPillsAppearDisappear_AndHideInvalidFiltersCatalogChoices() {
            var catalog = CreateCatalogWithTraditions();
            var focusFeature = new ClassFeature(JObject.Parse(@"{
                ""id"": ""focus"",
                ""name"": ""Tradition Focus"",
                ""description"": ""Choose primary and opposed traditions."",
                ""choices"": [
                    {
                        ""id"": ""primary"",
                        ""key"": ""primary_tradition"",
                        ""label"": ""Primary"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions""
                    },
                    {
                        ""id"": ""opposed_1"",
                        ""key"": ""opposed_tradition"",
                        ""label"": ""Opposed 1"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions"",
                        ""exclude_values"": [""Delta"", ""Omni""],
                        ""distinct_from"": [""primary""],
                        ""when"": {
                            ""all"": [
                                { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"" } },
                                { ""not"": { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"", ""equals"": ""Omni"" } } }
                            ]
                        }
                    },
                    {
                        ""id"": ""opposed_2"",
                        ""key"": ""opposed_tradition"",
                        ""label"": ""Opposed 2"",
                        ""domain"": ""CatalogChoices"",
                        ""filter"": ""subsystems:traditions"",
                        ""exclude_values"": [""Delta"", ""Omni""],
                        ""distinct_from"": [""primary"", ""opposed_1""],
                        ""when"": {
                            ""all"": [
                                { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"" } },
                                { ""not"": { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"", ""equals"": ""Omni"" } } },
                                { ""not"": { ""choice"": { ""key"": ""primary_tradition"", ""scope"": ""local"", ""equals"": ""Delta"" } } }
                            ]
                        }
                    }
                ]
            }"));
            catalog.ClassesMap["Arcanist"] = new CharacterClass("Arcanist", classFeatures: new[] { new[] { focusFeature } });

            var session = CreateSession(catalog, "Arcanist");
            var slot = ProgressionSlotKey.Class("Arcanist", 1);

            var tabCoordinator = new BuildTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Panel { Size = new Size(900, 700) };
            using var drawer = new PickerDrawerControl();
            using var levelDetails = new LevelDetailsControl();
            host.Controls.Add(levelDetails);
            host.Controls.Add(drawer);
            drawer.BindCoordinator(tabCoordinator);
            var uiRegistry = new SubsystemUIRegistry();
            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, uiRegistry);
            levelDetails.BindCoordinators(tabCoordinator, pickerCoordinator);

            // Initially only primary pill is visible
            Assert.AreEqual(1, levelDetails.ClassFeatureSlotCards.Count);
            Assert.AreEqual(1, levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.Count);
            Assert.AreEqual("primary", levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes[0].State.Descriptor.Id);

            // Open picker for primary and choose Alpha -> auto-advances to opposed_1, and 3 pills appear on card
            pickerCoordinator.OpenClassFeatureChoicePicker(0, slot, "focus", focusFeature.Choices[0]);
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "Alpha";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);

            Assert.AreEqual(3, levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.Count, "Selecting Alpha must surface opposed_1 and opposed_2 pills.");

            // Auto-advanced to opposed_1 (CatalogChoices): HideInvalidChoices=true hides Alpha (distinct_from), Delta & Omni (exclude_values) -> 3 left (Beta, Gamma, Epsilon)
            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(drawer.HideInvalidChoices, "CatalogChoices picker must enable Hide invalid toggle.");
            drawer.SearchText = "";
            Assert.AreEqual(3, drawer.VisibleCardCount, "Hide invalid must hide Alpha, Delta, and Omni, leaving Beta, Gamma, Epsilon.");

            // Unchecking Hide invalid reveals all 6 options and allows advisory selection of excluded Delta (Enable, Don't Enforce)
            drawer.HideInvalidChoices = false;
            Assert.AreEqual(6, drawer.VisibleCardCount);
            drawer.SearchText = "Delta";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);

            Assert.AreEqual("Delta", session.GetClassFeatureChoice(slot, "focus", "opposed_1"));
            var opposed1Node = levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.First(n => n.State.Descriptor.Id == "opposed_1");
            Assert.IsTrue(opposed1Node.State.Warnings.Any(w => w.Kind == WarningKind.Unmet), "Selected excluded value must display Warning Badge on pill.");

            // Switch primary to Delta -> opposed_2 pill disappears
            session.SetClassFeatureChoice(slot, "focus", "primary", "Delta");
            tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);
            Assert.AreEqual(2, levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.Count);

            // Switch primary to Omni -> both opposed pills disappear
            session.SetClassFeatureChoice(slot, "focus", "primary", "Omni");
            tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);
            Assert.AreEqual(1, levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.Count);

            // Switch back to Alpha -> both opposed pills reappear and opposed_1 value is restored
            session.SetClassFeatureChoice(slot, "focus", "primary", "Alpha");
            tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);
            Assert.AreEqual(3, levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.Count);
            Assert.AreEqual("Delta", levelDetails.ClassFeatureSlotCards[0].SubChoiceNodes.First(n => n.State.Descriptor.Id == "opposed_1").State.Value);
        }

        private static FakeRulesCatalog CreateCatalogWithTraditions() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            var traditions = new SubsystemDefinition("traditions", "Traditions") {
                ElementType = "tradition"
            };
            foreach (var name in new[] { "Alpha", "Beta", "Gamma", "Delta", "Epsilon", "Omni" }) {
                traditions.Elements[name] = new SubsystemElement(new JObject {
                    ["name"] = name,
                    ["type"] = "tradition",
                    ["description"] = $"{name} tradition."
                });
            }
            catalog.RegisterSubsystem(traditions);
            return catalog;
        }

        private static CharacterSession CreateSession(IRulesCatalog catalog, params string[] classLevels) {
            var character = new Character {
                name = "Test Hero",
                race = "Human"
            };
            character.classLevels.Clear();
            character.rolledHitDice.Clear();
            foreach (var cls in classLevels) {
                character.classLevels.Add(cls);
                character.rolledHitDice.Add(4);
            }
            return new CharacterSession(character, catalog);
        }
    }
}
