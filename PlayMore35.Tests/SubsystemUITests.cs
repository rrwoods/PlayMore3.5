using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class SubsystemUITests {
        [TestMethod]
        public void SubsystemUIRegistry_RegisterAndRetrieveByIdAndElementType() {
            var registry = new SubsystemUIRegistry();
            var mockUI = new MockSubsystemUI("pact_magic");

            registry.Register(mockUI, "vestige");

            Assert.AreSame(mockUI, registry.GetBySubsystemId("pact_magic"));
            Assert.AreSame(mockUI, registry.GetByElementType("vestige"));
            Assert.AreEqual(1, new List<ISubsystemUI>(registry.GetAll()).Count);
        }

        [TestMethod]
        public void SubsystemUIRegistry_GetByElementType_UnregisteredReturnsNull() {
            var registry = new SubsystemUIRegistry();
            Assert.IsNull(registry.GetByElementType("unknown_element"));
        }

        [TestMethod]
        public void SubsystemDefinition_DetailsDisplay_ParsesExplicitJsonAndFormatsSubtitle() {
            var json = Newtonsoft.Json.Linq.JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""invocations"",
                    ""name"": ""Invocations"",
                    ""details_display"": {
                        ""subtitle_template"": ""{grade:cap} invocation[ · Equivalent {equivalentLevel}][ · {shape}]"",
                        ""omit_values"": { ""shape"": [""None""] },
                        ""metadata"": [
                            { ""property"": ""prerequisites"", ""label"": ""Prerequisites"" }
                        ],
                        ""exclude"": [""internalRank""],
                        ""include_remaining_properties"": true
                    }
                },
                ""elements"": [
                    {
                        ""name"": ""Eldritch Spear"",
                        ""grade"": ""least"",
                        ""equivalentLevel"": ""2nd"",
                        ""shape"": ""None"",
                        ""prerequisites"": [ { ""type"": ""feature"", ""name"": ""Eldritch blast"" } ],
                        ""internalRank"": 1,
                        ""range"": ""250 ft."",
                        ""description"": ""Increases blast range.""
                    }
                ]
            }");

            var def = new SubsystemDefinition(json);
            Assert.IsNotNull(def.DetailsDisplay);
            var elem = def.Elements["Eldritch Spear"];

            var subtitle = def.DetailsDisplay.FormatSubtitle(elem);
            Assert.AreEqual("Least invocation · Equivalent 2nd", subtitle);

            var metadata = def.DetailsDisplay.GetMetadataLines(elem);
            Assert.AreEqual(2, metadata.Count);
            Assert.AreEqual("Prerequisites", metadata[0].Label);
            Assert.AreEqual("Eldritch blast", metadata[0].Value);
            Assert.AreEqual("Range", metadata[1].Label);
            Assert.AreEqual("250 ft.", metadata[1].Value);
        }

        [TestMethod]
        public void SubsystemDefinition_DetailsDisplay_SynthesizesFallback_WithAndWithoutLevelGating() {
            var levelLessJson = Newtonsoft.Json.Linq.JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""incarnum"",
                    ""name"": ""Incarnum"",
                    ""taxonomies"": {
                        ""chakra"": {
                            ""Crown"": {},
                            ""Feet"": {}
                        }
                    }
                },
                ""elements"": [
                    {
                        ""name"": ""Crystal Helm"",
                        ""chakra"": ""Crown"",
                        ""alignment"": ""Any"",
                        ""description"": ""Grants deflection bonus.""
                    }
                ]
            }");

            var levelLessDef = new SubsystemDefinition(levelLessJson);
            var helm = levelLessDef.Elements["Crystal Helm"];
            Assert.AreEqual("Crown", levelLessDef.DetailsDisplay.FormatSubtitle(helm));
            var helmMeta = levelLessDef.DetailsDisplay.GetMetadataLines(helm);
            Assert.AreEqual(1, helmMeta.Count);
            Assert.AreEqual("Alignment", helmMeta[0].Label);
            Assert.AreEqual("Any", helmMeta[0].Value);

            var leveledJson = Newtonsoft.Json.Linq.JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""vestiges"",
                    ""name"": ""Pact Magic"",
                    ""level_gating"": { ""element_statistic"": ""level"" },
                    ""element_statistics"": { ""level"": [] }
                },
                ""elements"": [
                    {
                        ""name"": ""Aym"",
                        ""level"": 1,
                        ""bindingDC"": 15,
                        ""description"": ""Queen of Avarice.""
                    }
                ]
            }");

            var leveledDef = new SubsystemDefinition(leveledJson);
            var aym = leveledDef.Elements["Aym"];
            Assert.AreEqual("Level 1", leveledDef.DetailsDisplay.FormatSubtitle(aym));
            var aymMeta = leveledDef.DetailsDisplay.GetMetadataLines(aym);
            Assert.AreEqual(1, aymMeta.Count);
            Assert.AreEqual("Binding DC", aymMeta[0].Label);
            Assert.AreEqual("15", aymMeta[0].Value);
        }

        [TestMethod]
        public void ManeuversCatalog_DetailsDisplay_BuildsElementDetailsModelWithExplicitMetadata() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));
            Assert.IsTrue(def.DetailsDisplay.IsExplicit);
            Assert.IsFalse(def.DetailsDisplay.IncludeRemainingProperties);

            var surge = def.Elements["Iron Heart Surge"];
            var warnings = new[] { new ValidationWarning("Requires Max Lvl 3", WarningKind.Unmet) };
            var model = ElementDetailsModel.FromElement(surge, def.DetailsDisplay, warnings);

            Assert.IsTrue(model.HasElement);
            Assert.AreEqual("Iron Heart Surge", model.Title);
            Assert.AreEqual("Iron Heart · Level 3 · Standard action", model.Subtitle);
            Assert.AreEqual(1, model.MetadataLines.Count);
            Assert.AreEqual("Prerequisites", model.MetadataLines[0].Label);
            Assert.AreEqual("1 Iron Heart maneuver", model.MetadataLines[0].Value);
            StringAssert.Contains(model.Description, "Select one spell, effect, or condition");
            Assert.AreEqual("Tome of Battle, p. 68", model.SourceText);
            Assert.AreEqual(1, model.Warnings.Count);
        }

        [TestMethod]
        public void VestigesCatalog_DetailsDisplay_BuildsElementDetailsModelWithEffectsMetadata() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("pact_magic", out var def));
            Assert.IsTrue(def.DetailsDisplay.IsExplicit);
            Assert.IsFalse(def.DetailsDisplay.IncludeRemainingProperties);

            var amon = def.Elements["Amon"];
            var model = ElementDetailsModel.FromElement(amon, def.DetailsDisplay);

            Assert.IsTrue(model.HasElement);
            Assert.AreEqual("Amon", model.Title);
            Assert.AreEqual("Level 1, Binding DC 20", model.Subtitle);
            Assert.AreEqual(3, model.MetadataLines.Count);
            Assert.AreEqual("Sign", model.MetadataLines[0].Label);
            StringAssert.Contains(model.MetadataLines[0].Value, "curling ram's horns");
            Assert.AreEqual("Influence", model.MetadataLines[1].Label);
            StringAssert.Contains(model.MetadataLines[1].Value, "fire");
            Assert.AreEqual("Granted Abilities", model.MetadataLines[2].Label);
            StringAssert.Contains(model.MetadataLines[2].Value, "Fire Breath");
            Assert.AreEqual("Tome of Magic, p. 21", model.SourceText);
        }

        private static ICharacterSession CreateTestSession() {
            var catalog = new GameRulesCatalog();
            var character = new Character {
                race = "Human"
            };
            return new CharacterSession(character, catalog);
        }

        private class MockSubsystemUI : ISubsystemUI {
            public string SubsystemId { get; }
            public MockSubsystemUI(string id) => SubsystemId = id;
            public bool IsActive(ICharacterSession session) => true;
            public TabPage? CreateDedicatedTab(ISubsystemUIHost host) => new TabPage("Mock");
            public PickerSpec CreatePickerSpec(ICharacterSession session, PickerContext context) {
                return new PickerSpec("Mock", Array.Empty<PickerOption>());
            }
        }

        private class MockSubsystemUIHost : ISubsystemUIHost {
            public ICharacterSession Session { get; }
            public MockSubsystemUIHost(ICharacterSession session) => Session = session;
            public void RequestRecalculate() { }
            public void RequestEffectsRefresh() { }
            public void RequestTimelineRefresh() { }
        }
    }
}
