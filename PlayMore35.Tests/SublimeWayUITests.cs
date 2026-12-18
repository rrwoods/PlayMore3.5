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
using PlayMore35.UI.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class SublimeWayUITests {
        private static CharacterSession CreateSession(params string[] classLevels) {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            foreach (var cls in classLevels) {
                character.classLevels.Add(cls);
            }
            var session = new CharacterSession(character, catalog);
            session.Recalculate();
            return session;
        }

        [TestMethod]
        public void SublimeWayUI_Registration_RegistersMartialManeuversAndAliases() {
            var registry = SubsystemUIRegistry.CreateDefault();
            var provider = registry.GetBySubsystemId("martial_maneuvers");
            Assert.IsNotNull(provider);
            Assert.IsInstanceOfType(provider, typeof(SublimeWayUI));

            Assert.AreSame(provider, registry.GetByElementType("maneuver"));
            Assert.AreSame(provider, registry.GetByElementType("stance"));
        }

        [TestMethod]
        public void SublimeWayUI_IsActive_TrueForClassOrFeatSublimeWayCapabilities() {
            var provider = new SublimeWayUI();

            // Fighter without Sublime Way feats -> inactive
            var fighterSession = CreateSession("Fighter");
            Assert.IsFalse(provider.IsActive(fighterSession));

            // Warblade -> active
            var warbladeSession = CreateSession("Warblade");
            Assert.IsTrue(provider.IsActive(warbladeSession));

            // Fighter with Martial Study -> active
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Steel Wind"
                }));
            var featSession = new CharacterSession(character, catalog);
            featSession.Recalculate();
            Assert.IsTrue(provider.IsActive(featSession));
        }

        [TestMethod]
        public void SublimeWayUI_CreateElementPicker_ReturnsManeuverPicker() {
            var session = CreateSession("Warblade");
            var provider = new SublimeWayUI();
            var context = new ElementPickerContext { ElementType = "maneuver" };

            using (var picker = provider.CreateElementPicker(session, context)) {
                Assert.IsNotNull(picker);
                Assert.IsInstanceOfType(picker, typeof(ManeuverPicker));
            }
        }

        [TestMethod]
        public void ManeuverCardControl_OtherType_ReplacesOtherWithActionCost_AndOmitsForStandardTypes() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));

            var ironHeartSurge = def.Elements["Iron Heart Surge"];
            var shadowStride = def.Elements["Shadow Stride"];
            var timeStandsStill = def.Elements["Time Stands Still"];
            var steelWind = def.Elements["Steel Wind"];
            var punishingStance = def.Elements["Punishing Stance"];

            using (var surgeCard = new ManeuverCardControl(ironHeartSurge))
            using (var moveCard = new ManeuverCardControl(shadowStride) { ShowPrerequisites = true })
            using (var fullRoundStrikeCard = new ManeuverCardControl(timeStandsStill) { ShowPrerequisites = true })
            using (var strikeCard = new ManeuverCardControl(steelWind) { ShowPrerequisites = true })
            using (var stanceCard = new ManeuverCardControl(punishingStance)) {
                Assert.AreEqual("Lvl 3 standard action", surgeCard.LevelTypeText);
                Assert.AreEqual("Iron Heart Surge", surgeCard.TitleText);
                Assert.AreEqual("Iron Heart", surgeCard.DisciplineText);

                Assert.AreEqual("Lvl 6 move action", moveCard.LevelTypeText);
                Assert.AreEqual("Requires 3 Shadow Hand", moveCard.DisciplineText);

                Assert.AreEqual("Lvl 9 full-rd Strike", fullRoundStrikeCard.LevelTypeText);
                Assert.AreEqual("Requires 4 Diamond Mind", fullRoundStrikeCard.DisciplineText);

                Assert.AreEqual("Lvl 1 Strike", strikeCard.LevelTypeText);
                Assert.AreEqual("Iron Heart", strikeCard.DisciplineText);
                Assert.AreEqual("Lvl 1 Stance", stanceCard.LevelTypeText);
            }
        }

        [TestMethod]
        public void ManeuverDetailsControl_RendersKickerTitleMetadataWarningsAndDescription() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));

            var ironHeartSurge = def.Elements["Iron Heart Surge"];
            var punishingStance = def.Elements["Punishing Stance"];

            using (var details = new ManeuverDetailsControl(def.DetailsDisplay)) {
                // Initially empty
                Assert.IsFalse(details.HasElement);

                // Maneuver with "Other" type -> omits "Other" and displays actionType
                var warnings = new[] { new ValidationWarning("Requires Max Lvl 3", WarningKind.Unmet) };
                details.SetManeuver(ironHeartSurge, warnings);
                Assert.IsTrue(details.HasElement);
                Assert.AreEqual("MANEUVER DETAILS", details.KickerText);
                Assert.AreEqual("Iron Heart Surge", details.TitleText);
                Assert.AreEqual("Iron Heart · Level 3 · Standard action", details.SubtitleText);
                Assert.AreEqual("Tome of Battle, p. 68", details.SourceText);
                Assert.IsFalse(details.MetadataText.Contains("Source:"));
                StringAssert.Contains(details.MetadataText, "Prerequisites: 1 Iron Heart maneuver");
                StringAssert.Contains(details.DescriptionText, "Select one spell, effect, or condition");
                StringAssert.Contains(details.WarningsText, "Requires Max Lvl 3");

                // Stance -> STANCE DETAILS kicker, no Prerequisites when none
                details.SetManeuver(punishingStance);
                Assert.AreEqual("STANCE DETAILS", details.KickerText);
                Assert.AreEqual("Iron Heart · Level 1 Stance · Swift action", details.SubtitleText);
                Assert.IsFalse(details.MetadataText.Contains("Prerequisites:"));
            }
        }

        private static Func<SubsystemElement, IReadOnlyList<ValidationWarning>> CreateWarbladeWarningProvider(
            ICharacterSession session,
            int level = 1,
            string slotGroup = "maneuvers",
            string filter = "maneuver") {
            var desc = new ChoiceDescriptor(slotGroup, slotGroup, "SubsystemElements", filter, slotGroup: slotGroup);
            var key = ProgressionSlotKey.Class("Warblade", level);
            return elem => session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, elem.Name, level, "Warblade", desc, slot: key));
        }

        [TestMethod]
        public void ManeuverPicker_HideInvalidChoices_HidesIneligibleCardsAndInvalidPills_AndUncheckedAllowsWarningSelection() {
            var session = CreateSession("Warblade");
            var warbladeWarningProvider = CreateWarbladeWarningProvider(session, 1);
            var warbladeDisciplines = new HashSet<string>(
                new[] { "Diamond Mind", "Iron Heart", "Stone Dragon", "Tiger Claw", "White Raven" },
                StringComparer.OrdinalIgnoreCase);

            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 1,
                WarningProvider = elem => {
                    var list = warbladeWarningProvider(elem).ToList();
                    var disc = ManeuverDisplayHelper.GetDiscipline(elem);
                    if (!warbladeDisciplines.Contains(disc)) {
                        list.Add(new ValidationWarning("Not a class discipline", WarningKind.Unmet));
                    }
                    return list;
                }
            };

            using (var picker = new ManeuverPicker(session, context)) {
                Assert.IsTrue(picker.HideInvalidChoices);

                // Only Level 1 Warblade-discipline maneuvers without unmet prerequisites should be visible
                var visibleNames = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                CollectionAssert.Contains(visibleNames, "Steel Wind");
                CollectionAssert.DoesNotContain(visibleNames, "Mountain Hammer"); // Level 2
                CollectionAssert.DoesNotContain(visibleNames, "Sudden Leap");     // Requires 1 Tiger Claw maneuver
                CollectionAssert.DoesNotContain(visibleNames, "Burning Blade");   // Desert Wind

                // Invalid Level and Discipline pills are hidden when HideInvalidChoices is checked
                CollectionAssert.AreEquivalent(new[] { "All", "1" }, picker.VisibleLevelPillTexts.ToList());
                CollectionAssert.DoesNotContain(picker.VisibleDisciplinePillTexts.ToList(), "Desert Wind");
                CollectionAssert.Contains(picker.VisibleDisciplinePillTexts.ToList(), "Iron Heart");

                // Uncheck Hide invalid choices -> reveals ineligible cards with warnings and hidden pills
                picker.HideInvalidChoices = false;
                Assert.IsTrue(picker.VisibleLevelPillTexts.Contains("2"));
                Assert.IsTrue(picker.VisibleDisciplinePillTexts.Contains("Desert Wind"));

                // Search box searches maneuver descriptive texts as well as names
                picker.SearchText = "dazzled";
                Assert.IsTrue(picker.VisibleCards.Any(c => c.Element.Name == "Blistering Flourish"),
                    "Search should match text inside maneuver descriptions.");
                picker.SearchText = "";

                var mountainHammerCard = picker.VisibleCards.FirstOrDefault(c => c.Element.Name == "Mountain Hammer");
                Assert.IsNotNull(mountainHammerCard);
                Assert.IsTrue(mountainHammerCard!.HasWarnings);

                // Enable, Don't Enforce: selecting an out-of-access maneuver still delivers it
                SubsystemElement? delivered = null;
                picker.ElementDelivered += e => delivered = e;
                mountainHammerCard.PerformActionClick();
                Assert.IsNotNull(delivered);
                Assert.AreEqual("Mountain Hammer", delivered!.Name);
            }
        }

        [TestMethod]
        public void ManeuverPicker_FilterPills_FilterBySearchLevelDisciplineAndType() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 1,
                WarningProvider = CreateWarbladeWarningProvider(session, 1)
            };

            using (var picker = new ManeuverPicker(session, context)) {
                picker.HideInvalidChoices = false;

                // Filter by Level 3 + Discipline Iron Heart + Type Other -> Iron Heart Surge
                picker.SelectLevelFilter(3);
                picker.SelectDisciplineFilter("Iron Heart");
                picker.SelectTypeFilter("Other");

                var filtered = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                CollectionAssert.AreEquivalent(new[] { "Iron Heart Surge" }, filtered);
                Assert.AreEqual("Lvl 3 standard action", picker.VisibleCards[0].LevelTypeText);

                // Clear filters and search by text
                picker.SelectLevelFilter(null);
                picker.SelectDisciplineFilter(null);
                picker.SelectTypeFilter(null);
                picker.SearchText = "Sudden Leap";

                Assert.AreEqual(1, picker.VisibleCards.Count);
                Assert.AreEqual("Sudden Leap", picker.VisibleCards[0].Element.Name);
            }
        }

        [TestMethod]
        public void ManeuverPicker_CandidateElements_ScopesPoolToCandidates() {
            var session = CreateSession("Warblade");
            Assert.IsTrue(session.Catalog.TryGetSubsystem("martial_maneuvers", out var def));
            var candidates = new[] { def.Elements["Steel Wind"], def.Elements["Sudden Leap"] };

            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 4,
                CandidateElements = candidates
            };

            using (var picker = new ManeuverPicker(session, context)) {
                var names = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                CollectionAssert.AreEquivalent(new[] { "Steel Wind", "Sudden Leap" }, names);
                Assert.AreEqual("Swap Out", picker.VisibleCards[0].ActionButtonText);
            }
        }

        [TestMethod]
        public void ManeuverPicker_StanceFilter_HidesTypePills() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "stance",
                Filter = "stance",
                AcquisitionLevel = 1,
                WarningProvider = CreateWarbladeWarningProvider(session, 1, "stances", "stance")
            };

            using (var picker = new ManeuverPicker(session, context)) {
                Assert.IsFalse(picker.IsTypeFilterRowVisible);
                Assert.IsTrue(picker.VisibleCards.All(c => string.Equals(c.Element.Type, "Stance", StringComparison.OrdinalIgnoreCase)));
            }
        }

        [TestMethod]
        public void ManeuverPicker_DeliverElements_FiresEventsAndKeepsPickerOpen() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 1,
                WarningProvider = CreateWarbladeWarningProvider(session, 1)
            };

            using (var picker = new ManeuverPicker(session, context)) {
                var deliveredBatches = new List<IReadOnlyList<SubsystemElement>>();
                picker.ElementsDelivered += list => deliveredBatches.Add(list);

                var steelWind = picker.VisibleCards.First(c => c.Element.Name == "Steel Wind");
                var wolfFang = picker.VisibleCards.First(c => c.Element.Name == "Wolf Fang Strike");

                // Clicking card focuses details inspector without delivering
                steelWind.PerformCardClick();
                Assert.AreEqual("Steel Wind", picker.DetailsControl.TitleText);
                Assert.AreEqual(0, deliveredBatches.Count);

                // Clicking + Add delivers [Steel Wind]
                steelWind.PerformActionClick();
                Assert.AreEqual(1, deliveredBatches.Count);
                CollectionAssert.AreEqual(new[] { "Steel Wind" }, deliveredBatches[0].Select(e => e.Name).ToArray());
                Assert.AreEqual("✓ Selected", steelWind.ActionButtonText);
                Assert.IsFalse(picker.IsDisposed);

                // Clicking + Add on Wolf Fang Strike delivers [Steel Wind, Wolf Fang Strike]
                wolfFang.PerformActionClick();
                Assert.AreEqual(2, deliveredBatches.Count);
                CollectionAssert.AreEqual(new[] { "Steel Wind", "Wolf Fang Strike" }, deliveredBatches[1].Select(e => e.Name).ToArray());

                // Toggling Steel Wind off delivers [Wolf Fang Strike]
                steelWind.PerformActionClick();
                Assert.AreEqual(3, deliveredBatches.Count);
                CollectionAssert.AreEqual(new[] { "Wolf Fang Strike" }, deliveredBatches[2].Select(e => e.Name).ToArray());
                Assert.AreEqual("+ Add", steelWind.ActionButtonText);
            }
        }

        // Source: Tome of Battle, pp. 23, 38, 43
        [TestMethod]
        public void SublimeWayTabPage_Stances_SupportsSingleStanceSwitching_StanceMastery_OverCapacityWarning_AndDetailsInspector() {
            // Single-stance Warblade 1 with 2 stances
            var session1 = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session1.SetProgressionSlot("martial_maneuvers", "stances", key1, 0, "Punishing Stance");
            session1.SetProgressionSlot("martial_maneuvers", "stances", key1, 1, "Blood in the Water");

            var host1 = new FakeSubsystemUIHost(session1);
            using (var tab = new SublimeWayTabPage(host1)) {
                host1.AttachedTab = tab;
                Assert.AreEqual("Active Stances (0/1)", tab.ActiveStancesHeaderText);
                Assert.IsFalse(tab.IsStancesOverCapacity);
                Assert.IsFalse(tab.DetailsControl.HasElement);

                tab.ClickStance("Punishing Stance");
                Assert.AreEqual("Active Stances (1/1)", tab.ActiveStancesHeaderText);
                CollectionAssert.AreEqual(new[] { "Punishing Stance" }, tab.ActiveStanceNames.ToArray());
                Assert.AreEqual("STANCE DETAILS", tab.DetailsControl.KickerText);
                Assert.AreEqual("Punishing Stance", tab.DetailsControl.TitleText);

                // Switching stance deactivates previous stance
                tab.ClickStance("Blood in the Water");
                Assert.AreEqual("Active Stances (1/1)", tab.ActiveStancesHeaderText);
                CollectionAssert.AreEqual(new[] { "Blood in the Water" }, tab.ActiveStanceNames.ToArray());
                Assert.AreEqual("Blood in the Water", tab.DetailsControl.TitleText);

                // Clicking active stance exits it
                tab.ClickStance("Blood in the Water");
                Assert.AreEqual("Active Stances (0/1)", tab.ActiveStancesHeaderText);
                Assert.AreEqual(0, tab.ActiveStanceNames.Count);
            }

            // Warblade 20 (Stance Mastery: 2 active stances)
            var warblade20 = Enumerable.Repeat("Warblade", 20).ToArray();
            var session20 = CreateSession(warblade20);
            session20.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Warblade", 1), 0, "Punishing Stance");
            session20.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Warblade", 4), 0, "Blood in the Water");
            session20.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Warblade", 10), 0, "Hearing the Air");

            var host20 = new FakeSubsystemUIHost(session20);
            using (var tab20 = new SublimeWayTabPage(host20)) {
                host20.AttachedTab = tab20;
                Assert.AreEqual("Active Stances (0/2)", tab20.ActiveStancesHeaderText);

                tab20.ClickStance("Punishing Stance");
                tab20.ClickStance("Blood in the Water");
                Assert.AreEqual("Active Stances (2/2)", tab20.ActiveStancesHeaderText);
                CollectionAssert.AreEquivalent(
                    new[] { "Punishing Stance", "Blood in the Water" },
                    tab20.ActiveStanceNames.ToArray());
                Assert.IsFalse(tab20.IsStancesOverCapacity);

                // Simulate over-capacity state (3 active stances when max is 2) -> non-blocking warning badge
                session20.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "active"), new SubsystemTarget(slotIndex: 2, element: "Hearing the Air", source: "Warblade"));
                tab20.RefreshTab();
                Assert.AreEqual("Active Stances (3/2)", tab20.ActiveStancesHeaderText);
                Assert.IsTrue(tab20.IsStancesOverCapacity);
                Assert.IsFalse(string.IsNullOrEmpty(tab20.StancesWarningText));
            }
        }

        // Source: Tome of Battle, pp. 10, 22, 31, 39
        [TestMethod]
        public void SublimeWayTabPage_InitiatorSourceTabs_PartitionsMulticlassAndFeatSources_WithMaxManeuverLevel() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Crusader");
            for (int i = 0; i < 3; i++) character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Shadow Blade Technique"
                }));

            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
                var labels = tab.SourceTabLabels;
                Assert.AreEqual(3, labels.Count);
                Assert.IsTrue(labels.Contains("Crusader · IL 6 (0/5)"), $"Unexpected labels: {string.Join(", ", labels)}");
                Assert.IsTrue(labels.Contains("Warblade · IL 5 (0/3)"), $"Unexpected labels: {string.Join(", ", labels)}");
                Assert.IsTrue(labels.Contains("Martial Study (Feat)"), $"Unexpected labels: {string.Join(", ", labels)}");

                tab.SelectSource("Warblade");
                Assert.AreEqual("Warblade", tab.SelectedSource);

                tab.SelectSource("Feats");
                Assert.AreEqual("Feats", tab.SelectedSource);
            }
        }

        // Source: Tome of Battle, pp. 22, 38
        [TestMethod]
        public void SublimeWayTabPage_OutOfCombat_ReadiesAndUnreadiesManeuvers_UpdatesDetails_AndShowsOverCapacityWarning() {
            var session = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 1, "Wolf Fang Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 2, "Moment of Perfect Mind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", ProgressionSlotKey.Class("Warblade", 1), 3, "Sudden Leap");

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
                host.AttachedTab = tab;
                Assert.AreEqual(0, tab.ReadiedCards.Count);
                Assert.AreEqual(4, tab.KnownCards.Count);
                Assert.AreEqual("Readied (0/3)", tab.ReadiedHeaderText);
                Assert.IsFalse(tab.IsReadiedOverCapacity);

                // Click card updates details inspector
                var steelWindCard = tab.KnownCards.First(c => c.Element.Name == "Steel Wind");
                steelWindCard.PerformCardClick();
                Assert.AreEqual("MANEUVER DETAILS", tab.DetailsControl.KickerText);
                Assert.AreEqual("Steel Wind", tab.DetailsControl.TitleText);

                // Ready 3 maneuvers -> at capacity (3/3)
                tab.KnownCards.First(c => c.Element.Name == "Steel Wind").PerformActionClick();
                tab.KnownCards.First(c => c.Element.Name == "Wolf Fang Strike").PerformActionClick();
                tab.KnownCards.First(c => c.Element.Name == "Moment of Perfect Mind").PerformActionClick();

                Assert.AreEqual(3, tab.ReadiedCards.Count);
                Assert.AreEqual(1, tab.KnownCards.Count);
                Assert.AreEqual("Readied (3/3)", tab.ReadiedHeaderText);
                Assert.IsFalse(tab.IsReadiedOverCapacity);
                Assert.AreEqual("Warblade · IL 1 (3/3)", tab.SourceTabLabels[0]);
                Assert.AreEqual("Unready", tab.ReadiedCards[0].ActionButtonText);

                // Ready 4th maneuver -> engine swaps out oldest readied (Steel Wind), keeping 3/3
                tab.KnownCards.First(c => c.Element.Name == "Sudden Leap").PerformActionClick();
                Assert.AreEqual(3, tab.ReadiedCards.Count);
                Assert.AreEqual(1, tab.KnownCards.Count);
                Assert.AreEqual("Steel Wind", tab.KnownCards[0].Element.Name);
                Assert.AreEqual("Readied (3/3)", tab.ReadiedHeaderText);
                Assert.IsFalse(tab.IsReadiedOverCapacity);

                // Simulate over-capacity state (e.g., capacity reduced after readying) -> non-blocking Over Capacity warning
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 0, element: "Steel Wind", source: "Warblade"));
                tab.RefreshTab();
                Assert.AreEqual(4, tab.ReadiedCards.Count);
                Assert.AreEqual(0, tab.KnownCards.Count);
                Assert.AreEqual("Readied (4/3)", tab.ReadiedHeaderText);
                Assert.IsTrue(tab.IsReadiedOverCapacity);
                Assert.AreEqual("Over Capacity", tab.ReadiedWarningText);

                // Unready Sudden Leap -> back to 3/3, warning cleared
                tab.ReadiedCards.First(c => c.Element.Name == "Sudden Leap").PerformActionClick();
                Assert.AreEqual(3, tab.ReadiedCards.Count);
                Assert.AreEqual(1, tab.KnownCards.Count);
                Assert.AreEqual("Readied (3/3)", tab.ReadiedHeaderText);
                Assert.IsFalse(tab.IsReadiedOverCapacity);
            }
        }

        // Source: Tome of Battle, pp. 9, 10, 21, 22
        [TestMethod]
        public void SublimeWayTabPage_CombatTransition_SwitchesLanesForCrusaderAndNonCrusader() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);

            // Crusader 1: 5 known, 5 readied, 2 granted
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 4, "Leading the Attack");

            // Warblade 1: 3 known, 3 readied
            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 1, "Wolf Fang Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 2, "Moment of Perfect Mind");

            // Ready all maneuvers out of combat
            for (int i = 0; i < 5; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            for (int i = 0; i < 3; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Warblade"));

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
                host.AttachedTab = tab;
                // Out of combat -> Readied / Known
                Assert.IsFalse(tab.IsInCombat);
                Assert.AreEqual(5, tab.ReadiedCards.Count);
                Assert.AreEqual(0, tab.AvailableCards.Count);
                Assert.IsFalse(tab.IsWithheldLaneVisible);

                // Enter combat -> Crusader deals 2 granted, 3 withheld
                session.StartCombat();
                tab.RefreshTab();

                Assert.IsTrue(tab.IsInCombat);
                Assert.AreEqual("Crusader", tab.SelectedSource);
                Assert.IsTrue(tab.IsWithheldLaneVisible);
                Assert.IsTrue(tab.IsGrantNextButtonVisible);
                Assert.IsFalse(tab.IsRecoverAllButtonVisible);
                Assert.AreEqual(2, tab.AvailableCards.Count);
                Assert.AreEqual(3, tab.WithheldCards.Count);
                Assert.AreEqual(0, tab.ExpendedCards.Count);
                Assert.AreEqual("Available (2)", tab.AvailableHeaderText);
                Assert.AreEqual("Withheld (3)", tab.WithheldHeaderText);
                Assert.AreEqual("Expended (0)", tab.ExpendedHeaderText);
                Assert.AreEqual("Initiate", tab.AvailableCards[0].ActionButtonText);

                // Switch to Warblade -> Available / Expended only, Recover All visible (disabled when 0 expended)
                tab.SelectSource("Warblade");
                Assert.IsFalse(tab.IsWithheldLaneVisible);
                Assert.IsFalse(tab.IsGrantNextButtonVisible);
                Assert.IsTrue(tab.IsRecoverAllButtonVisible);
                Assert.IsFalse(tab.IsRecoverAllButtonEnabled);
                Assert.AreEqual(3, tab.AvailableCards.Count);
                Assert.AreEqual(0, tab.ExpendedCards.Count);
                Assert.AreEqual("Available (3)", tab.AvailableHeaderText);
                Assert.AreEqual("Expended (0)", tab.ExpendedHeaderText);

                // End combat -> returns to Readied / Known
                session.EndCombat();
                tab.RefreshTab();
                Assert.IsFalse(tab.IsInCombat);
                Assert.AreEqual(3, tab.ReadiedCards.Count);
                Assert.AreEqual(0, tab.AvailableCards.Count);
                Assert.IsFalse(tab.IsWithheldLaneVisible);
            }
        }

        // Source: Tome of Battle, pp. 9, 10, 16, 21, 22, 31
        [TestMethod]
        public void SublimeWayTabPage_InCombat_InitiateAndManualRecovery_CrusaderWarbladeSwordsageAndFeats() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Swordsage");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Shadow Blade Technique"
                }));

            var session = new CharacterSession(character, catalog);

            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 4, "Leading the Attack");

            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 1, "Wolf Fang Strike");

            var swordsageKey = ProgressionSlotKey.Class("Swordsage", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", swordsageKey, 0, "Burning Blade");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", swordsageKey, 1, "Sapphire Nightmare Blade");

            for (int i = 0; i < 5; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            for (int i = 0; i < 2; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Warblade"));
            for (int i = 0; i < 2; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Swordsage"));
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Feats"));

            session.StartCombat();

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
                host.AttachedTab = tab;
                // 1. Crusader: Initiate 1 maneuver -> moves to Expended (disabled card button); Grant Next grants 1 from Withheld
                tab.SelectSource("Crusader");
                Assert.AreEqual(2, tab.AvailableCards.Count);
                Assert.AreEqual(3, tab.WithheldCards.Count);
                Assert.AreEqual(0, tab.ExpendedCards.Count);

                tab.AvailableCards[0].PerformActionClick();
                Assert.AreEqual(1, tab.AvailableCards.Count);
                Assert.AreEqual(1, tab.ExpendedCards.Count);
                Assert.AreEqual("Expended", tab.ExpendedCards[0].ActionButtonText);
                Assert.IsFalse(tab.ExpendedCards[0].ActionButtonEnabled);

                // Grant Next draws from Withheld -> Available
                tab.PerformGrantNextClick();
                Assert.AreEqual(2, tab.AvailableCards.Count);
                Assert.AreEqual(2, tab.WithheldCards.Count);

                // Exhaust remaining Withheld, then Grant Next triggers Reshuffle (deal 2 granted, 3 withheld, 0 expended)
                tab.PerformGrantNextClick();
                tab.PerformGrantNextClick();
                Assert.AreEqual(4, tab.AvailableCards.Count);
                Assert.AreEqual(0, tab.WithheldCards.Count);
                Assert.AreEqual(1, tab.ExpendedCards.Count);

                tab.PerformGrantNextClick();
                Assert.AreEqual(2, tab.AvailableCards.Count);
                Assert.AreEqual(3, tab.WithheldCards.Count);
                Assert.AreEqual(0, tab.ExpendedCards.Count);

                // 2. Warblade: Initiate 2 maneuvers -> Recover All (Swift + Attack) restores all to Available
                tab.SelectSource("Warblade");
                Assert.IsTrue(tab.IsRecoverAllButtonVisible);
                Assert.IsFalse(tab.IsRecoverAllButtonEnabled);

                tab.AvailableCards[0].PerformActionClick();
                tab.AvailableCards[0].PerformActionClick();
                Assert.AreEqual(0, tab.AvailableCards.Count);
                Assert.AreEqual(2, tab.ExpendedCards.Count);
                Assert.IsTrue(tab.IsRecoverAllButtonEnabled);
                Assert.IsFalse(tab.ExpendedCards[0].ActionButtonEnabled);

                tab.PerformRecoverAllClick();
                Assert.AreEqual(2, tab.AvailableCards.Count);
                Assert.AreEqual(0, tab.ExpendedCards.Count);
                Assert.IsFalse(tab.IsRecoverAllButtonEnabled);

                // 3. Swordsage: Initiate 2 maneuvers -> per-card Recover restores only the clicked card
                tab.SelectSource("Swordsage");
                Assert.IsFalse(tab.IsRecoverAllButtonVisible);
                tab.AvailableCards[0].PerformActionClick();
                tab.AvailableCards[0].PerformActionClick();
                Assert.AreEqual(0, tab.AvailableCards.Count);
                Assert.AreEqual(2, tab.ExpendedCards.Count);
                Assert.AreEqual("Recover", tab.ExpendedCards[0].ActionButtonText);
                Assert.IsTrue(tab.ExpendedCards[0].ActionButtonEnabled);

                string recoveredName = tab.ExpendedCards[0].Element.Name;
                tab.ExpendedCards[0].PerformActionClick();
                Assert.AreEqual(1, tab.AvailableCards.Count);
                Assert.AreEqual(1, tab.ExpendedCards.Count);
                Assert.AreEqual(recoveredName, tab.AvailableCards[0].Element.Name);

                // 4. Feats (Martial Study): Available / Expended only, no Recover All, no per-card Recover
                tab.SelectSource("Feats");
                Assert.IsFalse(tab.IsWithheldLaneVisible);
                Assert.IsFalse(tab.IsRecoverAllButtonVisible);
                Assert.AreEqual(1, tab.AvailableCards.Count);
                tab.AvailableCards[0].PerformActionClick();
                Assert.AreEqual(0, tab.AvailableCards.Count);
                Assert.AreEqual(1, tab.ExpendedCards.Count);
                Assert.IsFalse(tab.ExpendedCards[0].ActionButtonEnabled);
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_InCombat_LaneAndHeadingOrder() {
            var session = CreateSession("Crusader");
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 4, "Leading the Attack");
            for (int i = 0; i < 5; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));

            session.StartCombat();

            var host = new FakeSubsystemUIHost(session);
            using (var form = new Form { Size = new Size(1260, 700), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
                form.Controls.Add(tab);
                form.Show();
                tab.RefreshTab();
                form.PerformLayout();
                Application.DoEvents();

                Assert.IsTrue(tab.AvailableHeaderTop < tab.AvailableCardsTop,
                    $"Expected AvailableHeaderTop ({tab.AvailableHeaderTop}) < AvailableCardsTop ({tab.AvailableCardsTop})");
                Assert.IsTrue(tab.AvailableCardsTop < tab.WithheldHeaderTop,
                    $"Expected AvailableCardsTop ({tab.AvailableCardsTop}) < WithheldHeaderTop ({tab.WithheldHeaderTop})");
                Assert.IsTrue(tab.WithheldHeaderTop < tab.WithheldCardsTop,
                    $"Expected WithheldHeaderTop ({tab.WithheldHeaderTop}) < WithheldCardsTop ({tab.WithheldCardsTop})");
                Assert.IsTrue(tab.WithheldCardsTop < tab.ExpendedHeaderTop,
                    $"Expected WithheldCardsTop ({tab.WithheldCardsTop}) < ExpendedHeaderTop ({tab.ExpendedHeaderTop})");
                Assert.IsTrue(tab.ExpendedHeaderTop < tab.ExpendedCardsTop,
                    $"Expected ExpendedHeaderTop ({tab.ExpendedHeaderTop}) < ExpendedCardsTop ({tab.ExpendedCardsTop})");
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_BottomTimelineBar_SpansFullWidthAndControlsTimeline() {
            var session = CreateSession("Crusader");
            var host = new FakeSubsystemUIHost(session);

            using (var form = new Form { Size = new Size(1260, 700), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
                form.Controls.Add(tab);
                form.Show();
                tab.RefreshTab();
                form.PerformLayout();
                Application.DoEvents();

                Assert.IsNotNull(tab.TimelinePanel);
                Assert.IsTrue(tab.TimelinePanel.Visible);

                var bottomBar = tab.TimelinePanel.Parent;
                Assert.IsNotNull(bottomBar);
                Assert.AreEqual(DockStyle.Bottom, bottomBar!.Dock);
                Assert.AreEqual(tab.ClientSize.Width, bottomBar.Width);
                Assert.AreEqual(tab.ClientSize.Height, bottomBar.Bottom);

                var btnCombat = tab.TimelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                var btnAdvance = tab.TimelinePanel.Controls.OfType<Button>().First(b => b.Text == "Advance to...");
                Assert.IsTrue(btnCombat.Visible);
                Assert.IsTrue(btnAdvance.Visible);

                btnCombat.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(session.Timeline.Combat);
                Assert.IsTrue(host.EffectsRefreshCount > 0);
                Assert.IsTrue(host.TimelineRefreshCount > 0);
                Assert.AreEqual("Leave combat", btnCombat.Text);
                Assert.IsTrue(tab.TimelinePanel.Controls.OfType<Button>().Any(b => b.Text == "Next Round" && b.Visible));
                Assert.IsTrue(tab.TimelinePanel.Controls.OfType<LinkLabel>().Any(l => l.Text == "Round 0 of combat"));
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_StanceRow_DedicatedButtonTogglesActiveState() {
            var session = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "stances", key1, 0, "Punishing Stance");
            session.SetProgressionSlot("martial_maneuvers", "stances", key1, 1, "Blood in the Water");

            var host = new FakeSubsystemUIHost(session);
            using (var form = new Form { Size = new Size(1260, 800), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
                host.AttachedTab = tab;
                form.Controls.Add(tab);
                form.Show();
                tab.RefreshTab();
                Application.DoEvents();

                Panel FindStanceRow(string stanceName) {
                    var stack = new Stack<Control>();
                    stack.Push(tab);
                    while (stack.Count > 0) {
                        var ctrl = stack.Pop();
                        if (ctrl is Label lbl && lbl.Text == stanceName && lbl.Parent is Panel row) {
                            return row;
                        }
                        foreach (Control child in ctrl.Controls) stack.Push(child);
                    }
                    throw new AssertFailedException($"Stance row '{stanceName}' not found.");
                }

                Button FindStanceButton(Panel row) {
                    foreach (Control child in row.Controls) {
                        if (child is Button b) return b;
                        foreach (Control nested in child.Controls) {
                            if (nested is Button nb) return nb;
                        }
                    }
                    throw new AssertFailedException("Stance action button not found.");
                }

                var punishingRow = FindStanceRow("Punishing Stance");
                var bloodRow = FindStanceRow("Blood in the Water");
                var punishingBtn = FindStanceButton(punishingRow);
                var bloodBtn = FindStanceButton(bloodRow);

                Assert.AreEqual("Initiate", punishingBtn.Text);
                Assert.IsTrue(punishingBtn.Bottom <= punishingBtn.Parent!.ClientSize.Height,
                    "Stance action button must fit within its host without clipping.");
                Assert.AreEqual("Initiate", bloodBtn.Text);

                // Clicking the dedicated Initiate button activates Blood in the Water and selects it
                bloodBtn.PerformClick();
                Application.DoEvents();

                Assert.AreEqual("Blood in the Water", tab.DetailsControl.TitleText);
                Assert.AreEqual("Active Stances (1/1)", tab.ActiveStancesHeaderText);
                CollectionAssert.AreEqual(new[] { "Blood in the Water" }, tab.ActiveStanceNames.ToArray());

                var activeBloodBtn = FindStanceButton(FindStanceRow("Blood in the Water"));
                Assert.AreEqual("Active", activeBloodBtn.Text);
                Assert.AreEqual("Initiate", FindStanceButton(FindStanceRow("Punishing Stance")).Text);

                // Clicking Active button deactivates it
                activeBloodBtn.PerformClick();
                Application.DoEvents();

                Assert.AreEqual("Active Stances (0/1)", tab.ActiveStancesHeaderText);
                Assert.AreEqual(0, tab.ActiveStanceNames.Count);
                Assert.AreEqual("Initiate", FindStanceButton(FindStanceRow("Blood in the Water")).Text);
            }
        }

        [TestMethod]
        public void ManeuverPicker_OpenWithWarningProvider_CompletesQuickly() {
            var session = CreateSession("Warblade");
            var presenter = new PlayMore35.UI.CharacterSheetPresenter(session);
            var groups = presenter.GetProgressionSlots(0);
            var maneuverGroup = groups.First(g => g.ElementType == "maneuver");
            var coordinator = presenter.CreateMultiSlotCoordinator(0, maneuverGroup);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var context = new ElementPickerContext {
                ElementType = maneuverGroup.ElementType,
                Filter = maneuverGroup.Filter,
                AcquisitionLevel = maneuverGroup.LevelNumber,
                InitialSelections = coordinator.RemainingElements,
                WarningProvider = elem => presenter.ValidateProgressionSlotCandidate(0, coordinator.Group, 0, elem.Name),
                BatchWarningProvider = elems => {
                    var byName = presenter.ValidateProgressionSlotCandidates(
                        0, coordinator.Group, 0, elems.Select(el => el.Name));
                    return elems.ToDictionary(
                        el => el,
                        el => byName.TryGetValue(el.Name, out var w) ? w : Array.Empty<ValidationWarning>());
                }
            };
            using (var picker = new ManeuverPicker(session, context)) {
                sw.Stop();
                Assert.IsTrue(picker.VisibleCards.Count > 0);
                Assert.IsTrue(sw.ElapsedMilliseconds < 1000,
                    $"Expected ManeuverPicker construction to take <1000ms, took {sw.ElapsedMilliseconds}ms");

                // Verify batch validation matches single-candidate validation for every element in pool
                foreach (var elem in picker.ViewModel.Pool.Take(10)) {
                    var batchWarnings = picker.ViewModel.GetWarnings(elem);
                    var singleWarnings = presenter.ValidateProgressionSlotCandidate(0, coordinator.Group, 0, elem.Name);
                    CollectionAssert.AreEqual(
                        singleWarnings.Select(w => (w.Kind, w.Category, w.Message)).ToList(),
                        batchWarnings.Select(w => (w.Kind, w.Category, w.Message)).ToList(),
                        $"Mismatch for {elem.Name}");
                }
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_HostNotification_DelegatesRefreshToHostTimelineRefresh() {
            var session = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "stances", key1, 0, "Punishing Stance");

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
                // Without host.AttachedTab wired, RequestTimelineRefresh does not call tab.RefreshTab().
                // NotifyHostAndRefresh must delegate refresh to _host.RequestTimelineRefresh() without a redundant RefreshTab().
                tab.ClickStance("Punishing Stance");

                Assert.AreEqual(1, host.TimelineRefreshCount);
                Assert.AreEqual("Active Stances (0/1)", tab.ActiveStancesHeaderText);

                tab.RefreshTab();
                Assert.AreEqual("Active Stances (1/1)", tab.ActiveStancesHeaderText);
            }
        }

        private sealed class FakeSubsystemUIHost : ISubsystemUIHost {
            public ICharacterSession Session { get; }
            public ISubsystemTab? AttachedTab { get; set; }
            public int RecalculateCount { get; private set; }
            public int EffectsRefreshCount { get; private set; }
            public int TimelineRefreshCount { get; private set; }

            public FakeSubsystemUIHost(ICharacterSession session) => Session = session;
            public void RequestRecalculate() { Session.Recalculate(); RecalculateCount++; }
            public void RequestEffectsRefresh() => EffectsRefreshCount++;
            public void RequestTimelineRefresh() {
                TimelineRefreshCount++;
                AttachedTab?.RefreshTab();
            }
        }
    }
}
