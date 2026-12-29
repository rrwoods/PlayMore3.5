using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class SubsystemPullFilterTests {
        [TestMethod]
        public void SubsystemPullFilter_JsonRoundTrip_PreservesPropertyChoiceAndExplicitScope() {
            var sourceJson = new JObject {
                ["property"] = "school",
                ["choice"] = "prohibited_school",
                ["scope"] = "source"
            };
            var sourceFilter = new SubsystemPullFilter(sourceJson);

            Assert.AreEqual("school", sourceFilter.Property);
            Assert.AreEqual("prohibited_school", sourceFilter.Choice);
            Assert.AreEqual(PullFilterScope.Source, sourceFilter.Scope);

            var roundTrippedSource = new SubsystemPullFilter((JObject)sourceFilter.ToJson());
            Assert.AreEqual("school", roundTrippedSource.Property);
            Assert.AreEqual("prohibited_school", roundTrippedSource.Choice);
            Assert.AreEqual(PullFilterScope.Source, roundTrippedSource.Scope);

            var charJson = new JObject {
                ["property"] = "name",
                ["choice"] = "domain.spells.{level}",
                ["scope"] = "character"
            };
            var charFilter = new SubsystemPullFilter(charJson);

            Assert.AreEqual("name", charFilter.Property);
            Assert.AreEqual("domain.spells.{level}", charFilter.Choice);
            Assert.AreEqual(PullFilterScope.Character, charFilter.Scope);

            var roundTrippedChar = new SubsystemPullFilter((JObject)charFilter.ToJson());
            Assert.AreEqual("name", roundTrippedChar.Property);
            Assert.AreEqual("domain.spells.{level}", roundTrippedChar.Choice);
            Assert.AreEqual(PullFilterScope.Character, roundTrippedChar.Scope);
        }

        [TestMethod]
        public void SubsystemPullFilter_MissingOrInvalidScope_ThrowsInvalidOperationException() {
            Assert.ThrowsException<InvalidOperationException>(() => new SubsystemPullFilter(new JObject {
                ["property"] = "school",
                ["choice"] = "prohibited_school"
            }));

            Assert.ThrowsException<InvalidOperationException>(() => new SubsystemPullFilter(new JObject {
                ["property"] = "school",
                ["choice"] = "prohibited_school",
                ["scope"] = "local"
            }));

            Assert.ThrowsException<InvalidOperationException>(() => new SubsystemPullFilter(new JObject {
                ["property"] = "",
                ["choice"] = "prohibited_school",
                ["scope"] = "source"
            }));

            Assert.ThrowsException<InvalidOperationException>(() => new SubsystemPullFilter(new JObject {
                ["property"] = "school",
                ["choice"] = "",
                ["scope"] = "source"
            }));
        }

        [TestMethod]
        public void CharacterClass_SubsystemFeature_PullFiltersAndAllowedProperties_RoundTripJson() {
            var clsJson = new JObject {
                ["name"] = "TestCaster",
                ["prerequisites"] = "",
                ["hit die"] = 4,
                ["skill points"] = 2,
                ["base attack bonus"] = "SLOW",
                ["base fort save"] = "SLOW",
                ["base ref save"] = "SLOW",
                ["base will save"] = "FAST",
                ["class skills"] = new JArray(),
                ["weapon proficiencies"] = new JArray(),
                ["armor proficiencies"] = new JArray(),
                ["shield proficiencies"] = new JArray(),
                ["exotic shield proficiencies"] = new JArray(),
                ["class features"] = new JArray(),
                ["subsystems"] = new JObject {
                    ["synthetic_spells"] = new JObject {
                        ["stats"] = new JArray(),
                        ["effects"] = new JArray(),
                        ["allowed_properties"] = new JObject {
                            ["list"] = new JArray("Arcane")
                        },
                        ["include"] = new JArray {
                            new JObject {
                                ["property"] = "school",
                                ["choice"] = "allowed_school",
                                ["scope"] = "source"
                            }
                        },
                        ["exclude"] = new JArray {
                            new JObject {
                                ["property"] = "school",
                                ["choice"] = "prohibited_school",
                                ["scope"] = "source"
                            }
                        }
                    }
                }
            };

            var parsed = new CharacterClass(clsJson);
            var serialized = (JObject)parsed.ToJson();
            var roundTripped = new CharacterClass(serialized);

            Assert.IsTrue(roundTripped.Subsystems.TryGetValue("synthetic_spells", out var feature));
            Assert.IsTrue(feature!.AllowedProperties.ContainsKey("list"));
            CollectionAssert.AreEqual(new[] { "Arcane" }, feature.AllowedProperties["list"]);
            Assert.AreEqual(1, feature.IncludeFilters.Count);
            Assert.AreEqual("school", feature.IncludeFilters[0].Property);
            Assert.AreEqual("allowed_school", feature.IncludeFilters[0].Choice);
            Assert.AreEqual(PullFilterScope.Source, feature.IncludeFilters[0].Scope);
            Assert.AreEqual(1, feature.ExcludeFilters.Count);
            Assert.AreEqual("school", feature.ExcludeFilters[0].Property);
            Assert.AreEqual("prohibited_school", feature.ExcludeFilters[0].Choice);
            Assert.AreEqual(PullFilterScope.Source, feature.ExcludeFilters[0].Scope);
        }

        [TestMethod]
        public void SlotGroupDefinition_PullFilters_RoundTripJson() {
            var groupJson = new JObject {
                ["name"] = "Domain Slots",
                ["allow_duplicates"] = true,
                ["include"] = new JArray {
                    new JObject {
                        ["property"] = "name",
                        ["choice"] = "domain.spells.{level}",
                        ["scope"] = "character"
                    }
                },
                ["exclude"] = new JArray {
                    new JObject {
                        ["property"] = "descriptor",
                        ["choice"] = "banned_descriptor",
                        ["scope"] = "source"
                    }
                }
            };

            var parsed = new SlotGroupDefinition(groupJson);
            var roundTripped = new SlotGroupDefinition((JObject)parsed.ToJson());

            Assert.AreEqual(1, roundTripped.IncludeFilters.Count);
            Assert.AreEqual("name", roundTripped.IncludeFilters[0].Property);
            Assert.AreEqual("domain.spells.{level}", roundTripped.IncludeFilters[0].Choice);
            Assert.AreEqual(PullFilterScope.Character, roundTripped.IncludeFilters[0].Scope);

            Assert.AreEqual(1, roundTripped.ExcludeFilters.Count);
            Assert.AreEqual("descriptor", roundTripped.ExcludeFilters[0].Property);
            Assert.AreEqual("banned_descriptor", roundTripped.ExcludeFilters[0].Choice);
            Assert.AreEqual(PullFilterScope.Source, roundTripped.ExcludeFilters[0].Scope);
        }

        private static SubsystemDefinition CreateSyntheticSpellsSubsystem() {
            var def = new SubsystemDefinition("synthetic_spells", "Synthetic Spells") {
                ElementType = "spell",
                LevelGating = new LevelGatingDefinition("level", "spell level")
            };

            def.SlotGroups["general_slots"] = new SlotGroupDefinition(
                name: "General Slots",
                allowDuplicates: true,
                levels: new[] { 1, 2 });

            def.SlotGroups["specialty_slots"] = new SlotGroupDefinition(
                name: "Specialty Slots",
                allowDuplicates: true,
                levels: new[] { 1, 2 },
                includeFilters: new[] {
                    new SubsystemPullFilter("school", "specialty_school", PullFilterScope.Source)
                });

            def.SlotGroups["domain_slots"] = new SlotGroupDefinition(
                name: "Domain Slots",
                fixedCapacity: 1,
                allowDuplicates: true,
                levels: new[] { 1, 2 },
                includeFilters: new[] {
                    new SubsystemPullFilter("name", "domain.spells.{level}", PullFilterScope.Character)
                });

            def.SlotGroups["all_domain_slots"] = new SlotGroupDefinition(
                name: "All-Level Domain Slots",
                allowDuplicates: true,
                includeFilters: new[] {
                    new SubsystemPullFilter("name", "domain.spells", PullFilterScope.Character)
                });

            void AddSpell(string name, string school, int level, string tradition) {
                def.Elements[name] = new SubsystemElement(new JObject {
                    ["name"] = name,
                    ["type"] = "spell",
                    ["school"] = school,
                    ["level"] = level,
                    ["tradition"] = tradition
                });
            }

            AddSpell("Flame Bolt", "Evocation", 1, "Arcane");
            AddSpell("Bone Chill", "Necromancy", 1, "Arcane");
            AddSpell("Mist Cloud", "Conjuration", 1, "Arcane");
            AddSpell("Spark", "Evocation", 1, "Divine");
            AddSpell("Ember Bolt", "Evocation", 2, "Divine");
            AddSpell("Heat Wave", "Evocation", 2, "Divine");
            AddSpell("Chill", "Necromancy", 1, "Divine");
            AddSpell("Ice Lance", "Evocation", 2, "Divine");
            AddSpell("Gust", "Evocation", 1, "Divine");
            AddSpell("Ward", "Abjuration", 1, "Divine");

            return def;
        }

        private static SubsystemDefinition CreateSyntheticSchoolsCatalog() {
            var def = new SubsystemDefinition("synthetic_schools", "Synthetic Schools") {
                ElementType = "school"
            };
            foreach (var school in new[] { "Evocation", "Necromancy", "Conjuration", "Abjuration" }) {
                def.Elements[school] = new SubsystemElement(new JObject {
                    ["name"] = school,
                    ["type"] = "school"
                });
            }
            return def;
        }

        private static FakeRulesCatalog BuildDirectFilterCatalog() {
            var fake = new FakeRulesCatalog(inner: new GameRulesCatalog());
            fake.RegisterSubsystem(CreateSyntheticSpellsSubsystem());
            fake.RegisterSubsystem(CreateSyntheticSchoolsCatalog());

            var specFeature = new ClassFeature(new JObject {
                ["name"] = "School Specialization",
                ["description"] = "Choose a specialty school and prohibited school.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "specialty_school",
                        ["key"] = "specialty_school",
                        ["label"] = "Specialty School",
                        ["domain"] = "synthetic_schools"
                    },
                    new JObject {
                        ["id"] = "prohibited_1",
                        ["key"] = "prohibited_school",
                        ["label"] = "Prohibited School",
                        ["domain"] = "synthetic_schools"
                    }
                }
            });

            var alphaSubFeature = new SubsystemFeature();
            alphaSubFeature.AllowedProperties["tradition"] = new List<string> { "Arcane" };
            alphaSubFeature.ExcludeFilters.Add(new SubsystemPullFilter("school", "prohibited_school", PullFilterScope.Source));

            fake.ClassesMap["AlphaCaster"] = new CharacterClass(
                name: "AlphaCaster",
                hitDie: 4,
                classFeatures: new[] { new[] { specFeature } },
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["synthetic_spells"] = alphaSubFeature
                });

            var betaSubFeature = new SubsystemFeature();
            betaSubFeature.ExcludeFilters.Add(new SubsystemPullFilter("school", "prohibited_school", PullFilterScope.Source));

            fake.ClassesMap["BetaCaster"] = new CharacterClass(
                name: "BetaCaster",
                hitDie: 8,
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["synthetic_spells"] = betaSubFeature
                });

            return fake;
        }

        [TestMethod]
        public void DirectPullFilters_SourceScopedExcludeAndInclude_IsolateMulticlassSourcesAndCoexistWithAllowedProperties() {
            var catalog = BuildDirectFilterCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaCaster");
            character.classLevels.Add("BetaCaster");

            var session = new CharacterSession(character, catalog);
            var alphaSlot = ProgressionSlotKey.Class("AlphaCaster", 1);
            session.SetClassFeatureChoice(alphaSlot, "School Specialization", "specialty_school", "Evocation");
            session.SetClassFeatureChoice(alphaSlot, "School Specialization", "prohibited_1", "Necromancy");

            var generalDesc = new ChoiceDescriptor(
                id: "general_slots",
                label: "General Spell",
                domain: "synthetic_spells",
                slotGroup: "general_slots");
            var specialtyDesc = new ChoiceDescriptor(
                id: "specialty_slots",
                label: "Specialty Spell",
                domain: "synthetic_spells",
                slotGroup: "specialty_slots");

            // AlphaCaster: Flame Bolt (Arcane, Evocation) is valid in both general and specialty slots.
            var alphaFlameGeneral = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Flame Bolt", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: generalDesc));
            Assert.AreEqual(0, alphaFlameGeneral.Count);

            var alphaFlameSpec = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Flame Bolt", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: specialtyDesc));
            Assert.AreEqual(0, alphaFlameSpec.Count, string.Join(" | ", alphaFlameSpec));

            // AlphaCaster: Bone Chill (Arcane, Necromancy) violates source-scoped exclude filter.
            var alphaBoneChill = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Bone Chill", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: generalDesc));
            Assert.IsTrue(alphaBoneChill.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid),
                "Expected advisory invalid warning for prohibited school.");

            // BetaCaster: Bone Chill (Necromancy) is NOT excluded because AlphaCaster's ban is source-scoped!
            var betaBoneChill = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Bone Chill", acquisitionLevel: 2, targetSource: "BetaCaster", descriptor: generalDesc));
            Assert.AreEqual(0, betaBoneChill.Count,
                "Source-scoped exclusion on AlphaCaster must not affect BetaCaster.");

            // AlphaCaster: Mist Cloud (Arcane, Conjuration) is valid in general slot, but fails specialty_slots include filter.
            var alphaMistGeneral = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Mist Cloud", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: generalDesc));
            Assert.AreEqual(0, alphaMistGeneral.Count);

            var alphaMistSpec = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Mist Cloud", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: specialtyDesc));
            Assert.IsTrue(alphaMistSpec.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid),
                "Expected advisory invalid warning for non-specialty school in specialty slot.");

            // AlphaCaster: Ward (Divine, Abjuration) still fails static AllowedProperties ("tradition": ["Arcane"]).
            var alphaWard = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ward", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: generalDesc));
            Assert.IsTrue(alphaWard.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid),
                "Static AllowedProperties must continue to be evaluated alongside pull filters.");
        }

        private static SubsystemDefinition CreateSyntheticDomainsCatalog() {
            var def = new SubsystemDefinition("synthetic_domains", "Synthetic Domains") {
                ElementType = "domain"
            };

            def.Elements["Flame"] = new SubsystemElement(new JObject {
                ["name"] = "Flame",
                ["type"] = "domain",
                ["spells"] = new JObject {
                    ["1"] = "Spark",
                    ["2"] = new JArray("Ember Bolt", "Heat Wave")
                }
            });

            def.Elements["Frost"] = new SubsystemElement(new JObject {
                ["name"] = "Frost",
                ["type"] = "domain",
                ["spells"] = new JObject {
                    ["1"] = "Chill",
                    ["2"] = "Ice Lance"
                }
            });

            def.Elements["Storm"] = new SubsystemElement(new JObject {
                ["name"] = "Storm",
                ["type"] = "domain",
                ["spells"] = new JObject {
                    ["1"] = "Gust"
                }
            });

            return def;
        }

        private static FakeRulesCatalog BuildIndirectDomainCatalog() {
            var fake = new FakeRulesCatalog(inner: new GameRulesCatalog());
            fake.RegisterSubsystem(CreateSyntheticSpellsSubsystem());
            fake.RegisterSubsystem(CreateSyntheticDomainsCatalog());

            var baseDomainFeature = new ClassFeature(new JObject {
                ["name"] = "Base Domains",
                ["description"] = "Choose a domain.",
                ["subsystems"] = new JArray("synthetic_spells"),
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "domain_1",
                        ["key"] = "domain",
                        ["label"] = "Base Domain",
                        ["domain"] = "synthetic_domains"
                    }
                }
            });
            fake.ClassesMap["BaseDivine"] = new CharacterClass(
                name: "BaseDivine",
                hitDie: 8,
                classFeatures: new[] { new[] { baseDomainFeature } },
                subsystems: new Dictionary<string, SubsystemFeature> {
                    ["synthetic_spells"] = new SubsystemFeature()
                });

            var prestigeDomainFeature = new ClassFeature(new JObject {
                ["name"] = "Bonus Domain",
                ["description"] = "Choose a bonus domain.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "prestige_domain",
                        ["key"] = "domain",
                        ["label"] = "Prestige Domain",
                        ["domain"] = "synthetic_domains"
                    }
                }
            });
            fake.ClassesMap["PrestigeDivine"] = new CharacterClass(
                name: "PrestigeDivine",
                hitDie: 6,
                classFeatures: new[] { new[] { prestigeDomainFeature } });

            fake.FeatsMap["Extra Domain Feat"] = new SubsystemElement(new JObject {
                ["name"] = "Extra Domain Feat",
                ["type"] = "General",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "feat_domain",
                        ["key"] = "domain",
                        ["label"] = "Feat Domain",
                        ["domain"] = "synthetic_domains"
                    }
                }
            });

            return fake;
        }

        [TestMethod]
        public void IndirectPullFilters_CharacterScoped_AggregatesBasePrestigeAndFeatDomainsBySlotLevel() {
            var catalog = BuildIndirectDomainCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("BaseDivine");
            character.classLevels.Add("PrestigeDivine");

            var session = new CharacterSession(character, catalog);

            var domainSlotDesc = new ChoiceDescriptor(
                id: "domain_slots",
                label: "Domain Spell",
                domain: "synthetic_spells",
                slotGroup: "domain_slots");
            var allDomainDesc = new ChoiceDescriptor(
                id: "all_domain_slots",
                label: "Any Domain Spell",
                domain: "synthetic_spells",
                slotGroup: "all_domain_slots");

            // Before any domains are chosen, include filter emits advisory invalid warning.
            var beforeChoice = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Spark", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 1));
            Assert.IsTrue(beforeChoice.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid),
                "Include filter must flag elements when no domain binding is selected yet.");

            // Choose Flame on BaseDivine, Frost on PrestigeDivine, and Storm on Extra Domain Feat (Advancement level 1).
            session.SetClassFeatureChoice(ProgressionSlotKey.Class("BaseDivine", 1), "Base Domains", "domain_1", "Flame");
            session.SetClassFeatureChoice(ProgressionSlotKey.Class("PrestigeDivine", 1), "Bonus Domain", "prestige_domain", "Frost");
            var featSlot = ProgressionSlotKey.Advancement(1);
            session.SetFeat(featSlot, "Extra Domain Feat");
            session.SetFeatChoice(featSlot, "feat_domain", "Storm");

            // Level 1 domain slot: allows Spark (base), Chill (prestige), Gust (feat).
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Spark", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 1)).Count);
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Chill", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 1)).Count);
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Gust", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 1)).Count);

            // Level 1 domain slot rejects level 2 Flame spell (Ember Bolt) and non-domain spell (Ward).
            var levelMismatch = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ember Bolt", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 1));
            Assert.IsTrue(levelMismatch.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid),
                "Level 1 domain slot must reject level 2 domain spell via domain.spells.{level}.");

            var nonDomain = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ward", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 1));
            Assert.IsTrue(nonDomain.Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid));

            // Level 2 domain slot: allows Ember Bolt, Heat Wave (Flame L2 list), Ice Lance (Frost L2), rejects Spark (L1).
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ember Bolt", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 2)).Count);
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Heat Wave", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 2)).Count);
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ice Lance", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 2)).Count);
            Assert.IsTrue(session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Spark", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: domainSlotDesc, slotLevel: 2))
                .Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid));

            // Non-leveled domain.spells filter accepts any level from any chosen domain, rejects Ward.
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Spark", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: allDomainDesc)).Count);
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ice Lance", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: allDomainDesc)).Count);
            Assert.AreEqual(0, session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Gust", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: allDomainDesc)).Count);
            Assert.IsTrue(session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Ward", acquisitionLevel: 2, targetSource: "BaseDivine", descriptor: allDomainDesc))
                .Any(w => w.Kind == WarningKind.Unmet && w.Category == ValidationCategory.Invalid));
        }

        [TestMethod]
        public void ExcludePullFilter_WhenNoBindingsExist_EmitsNoWarnings() {
            var catalog = BuildDirectFilterCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaCaster");

            var session = new CharacterSession(character, catalog);
            var generalDesc = new ChoiceDescriptor(
                id: "general_slots",
                label: "General Spell",
                domain: "synthetic_spells",
                slotGroup: "general_slots");

            // No prohibited_school chosen -> Bone Chill (Arcane, Necromancy) has zero warnings.
            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem, "Bone Chill", acquisitionLevel: 1, targetSource: "AlphaCaster", descriptor: generalDesc));
            Assert.AreEqual(0, warnings.Count);
        }

        [TestMethod]
        public void PickerDrawerControl_HideInvalidFiltersPullFilterViolations_AndAllowsAdvisorySelectionWhenUnchecked() {
            var catalog = BuildDirectFilterCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("AlphaCaster");

            var session = new CharacterSession(character, catalog);
            var alphaSlot = ProgressionSlotKey.Class("AlphaCaster", 1);
            session.SetClassFeatureChoice(alphaSlot, "School Specialization", "specialty_school", "Evocation");
            session.SetClassFeatureChoice(alphaSlot, "School Specialization", "prohibited_1", "Necromancy");

            var generalDesc = new ChoiceDescriptor(
                id: "general_slots",
                label: "General Spell",
                domain: "synthetic_spells",
                slotGroup: "general_slots");

            var candidates = new[] { "Bone Chill", "Flame Bolt", "Mist Cloud", "Ward" };
            var templateCtx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                choiceValue: "",
                acquisitionLevel: 1,
                targetSource: "AlphaCaster",
                descriptor: generalDesc);
            var batchWarnings = session.ValidateProgressionChoices(templateCtx, candidates);

            var options = candidates.Select(name => {
                var w = batchWarnings[name];
                return new PickerOption(
                    id: name,
                    displayName: name,
                    searchText: name,
                    cardFactory: () => new DetailedOptionCard(name, "Spell", "", w),
                    warnings: w);
            }).ToList();

            var spec = new PickerSpec("Select Spell", options, showHideInvalidToggle: true);

            using var host = new Panel { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);

            PickerOption? selected = null;
            drawer.OptionSelected += (_, opt) => selected = opt;

            drawer.Open(spec);

            // Default HideInvalidChoices = true hides Bone Chill (excluded school) and Ward (wrong tradition), keeping Flame Bolt and Mist Cloud.
            Assert.IsTrue(drawer.HideInvalidChoices);
            Assert.AreEqual(2, drawer.VisibleCardCount);

            // Unchecking HideInvalidChoices reveals all 4 options and allows selecting prohibited Bone Chill (Enable, Don't Enforce).
            drawer.HideInvalidChoices = false;
            Assert.AreEqual(4, drawer.VisibleCardCount);

            drawer.SelectVisibleCard(0);
            Assert.IsNotNull(selected);
            Assert.AreEqual("Bone Chill", selected!.Id);
            Assert.IsTrue(selected.HasUnmetWarnings);
        }
    }
}
