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
                Assert.AreEqual(Color.FromArgb(0, 90, 158), details.TitleColor);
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
            var engine1 = session1.GetSubsystem("martial_maneuvers")!;
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            engine1.SetProgressionSlot("stances", "Warblade", key1, 0, "Punishing Stance");
            engine1.SetProgressionSlot("stances", "Warblade", key1, 1, "Blood in the Water");
            session1.Recalculate();

            var host1 = new FakeSubsystemUIHost(session1);
            using (var tab = new SublimeWayTabPage(host1)) {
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
            var engine20 = session20.GetSubsystem("martial_maneuvers")!;
            engine20.SetProgressionSlot("stances", "Warblade", ProgressionSlotKey.Class("Warblade", 1), 0, "Punishing Stance");
            engine20.SetProgressionSlot("stances", "Warblade", ProgressionSlotKey.Class("Warblade", 4), 0, "Blood in the Water");
            engine20.SetProgressionSlot("stances", "Warblade", ProgressionSlotKey.Class("Warblade", 10), 0, "Hearing the Air");
            session20.Recalculate();

            var host20 = new FakeSubsystemUIHost(session20);
            using (var tab20 = new SublimeWayTabPage(host20)) {
                Assert.AreEqual("Active Stances (0/2)", tab20.ActiveStancesHeaderText);

                tab20.ClickStance("Punishing Stance");
                tab20.ClickStance("Blood in the Water");
                Assert.AreEqual("Active Stances (2/2)", tab20.ActiveStancesHeaderText);
                CollectionAssert.AreEquivalent(
                    new[] { "Punishing Stance", "Blood in the Water" },
                    tab20.ActiveStanceNames.ToArray());
                Assert.IsFalse(tab20.IsStancesOverCapacity);

                // Simulate over-capacity state (3 active stances when max is 2) -> non-blocking warning badge
                engine20.SetSlotState("stances", 2, "active", "Warblade");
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
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot("maneuvers", "Warblade", key1, 0, "Steel Wind");
            engine.SetProgressionSlot("maneuvers", "Warblade", key1, 1, "Wolf Fang Strike");
            engine.SetProgressionSlot("maneuvers", "Warblade", key1, 2, "Moment of Perfect Mind");
            engine.SetProgressionSlot("maneuvers", "Warblade", ProgressionSlotKey.Class("Warblade", 1), 3, "Sudden Leap");
            session.Recalculate();

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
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
                engine.SetSlotState("maneuvers", 0, "available", "Warblade");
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
            var engine = session.GetSubsystem("martial_maneuvers")!;

            // Crusader 1: 5 known, 5 readied, 2 granted
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 4, "Leading the Attack");

            // Warblade 1: 3 known, 3 readied
            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot("maneuvers", "Warblade", warbladeKey, 0, "Steel Wind");
            engine.SetProgressionSlot("maneuvers", "Warblade", warbladeKey, 1, "Wolf Fang Strike");
            engine.SetProgressionSlot("maneuvers", "Warblade", warbladeKey, 2, "Moment of Perfect Mind");
            session.Recalculate();

            // Ready all maneuvers out of combat
            for (int i = 0; i < 5; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");
            for (int i = 0; i < 3; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Warblade");

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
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
            var engine = session.GetSubsystem("martial_maneuvers")!;

            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 4, "Leading the Attack");

            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot("maneuvers", "Warblade", warbladeKey, 0, "Steel Wind");
            engine.SetProgressionSlot("maneuvers", "Warblade", warbladeKey, 1, "Wolf Fang Strike");

            var swordsageKey = ProgressionSlotKey.Class("Swordsage", 1);
            engine.SetProgressionSlot("maneuvers", "Swordsage", swordsageKey, 0, "Burning Blade");
            engine.SetProgressionSlot("maneuvers", "Swordsage", swordsageKey, 1, "Sapphire Nightmare Blade");

            session.Recalculate();

            for (int i = 0; i < 5; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");
            for (int i = 0; i < 2; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Warblade");
            for (int i = 0; i < 2; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Swordsage");
            engine.ExecuteVerb("ready", "maneuvers", 0, source: "Feats");

            session.StartCombat();

            var host = new FakeSubsystemUIHost(session);
            using (var tab = new SublimeWayTabPage(host)) {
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
        public void ManeuverCardControl_TypeAndActionTypeColors_AndSelectedTint() {
            SubsystemElement MakeElement(string name, string type, string? actionType = null) {
                var obj = new JObject { ["name"] = name, ["type"] = type };
                if (actionType != null) obj["actionType"] = actionType;
                return new SubsystemElement(obj);
            }

            var strike = MakeElement("Test Strike", "Strike");
            var boost = MakeElement("Test Boost", "Boost");
            var counter = MakeElement("Test Counter", "Counter");
            var otherImm = MakeElement("Other Imm", "Other", "immediate");
            var otherSwift = MakeElement("Other Swift", "Other", "swift");
            var otherStd = MakeElement("Other Std", "Other", "standard");
            var otherMove = MakeElement("Other Move", "Other", "move");
            var stance = MakeElement("Test Stance", "Stance", "swift");

            using (var cStrike = new ManeuverCardControl(strike))
            using (var cBoost = new ManeuverCardControl(boost))
            using (var cCounter = new ManeuverCardControl(counter))
            using (var cOtherImm = new ManeuverCardControl(otherImm))
            using (var cOtherSwift = new ManeuverCardControl(otherSwift))
            using (var cOtherStd = new ManeuverCardControl(otherStd))
            using (var cOtherMove = new ManeuverCardControl(otherMove))
            using (var cStance = new ManeuverCardControl(stance)) {
                Assert.AreEqual(ManeuverDisplayHelper.GreenPalette.Primary, cStrike.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.GreenPalette.Primary, cStrike.TitleForeColor);
                Assert.AreEqual(ManeuverDisplayHelper.GreenPalette.Primary, cStrike.LevelTypeForeColor);
                Assert.AreEqual(ManeuverDisplayHelper.GreenPalette.PillBack, cStrike.LevelTypeBackColor);

                Assert.AreEqual(ManeuverDisplayHelper.BluePalette.Primary, cBoost.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.RedPalette.Primary, cCounter.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.PurplePalette.Primary, cOtherImm.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.PurplePalette.Primary, cOtherSwift.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.PurplePalette.Primary, cOtherStd.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.PurplePalette.Primary, cOtherMove.TypeAccentColor);
                Assert.AreEqual(ManeuverDisplayHelper.BluePalette.Primary, cStance.TypeAccentColor);

                // Unselected & picked keeps white background
                cStrike.IsPicked = true;
                Assert.AreEqual(Color.White, cStrike.BackColor);

                // Selected shades the card with very light type tint
                cStrike.IsSelected = true;
                Assert.AreEqual(ManeuverDisplayHelper.GreenPalette.SelectedTint, cStrike.BackColor);

                cStrike.IsSelected = false;
                Assert.AreEqual(Color.White, cStrike.BackColor);

                cOtherMove.IsSelected = true;
                Assert.AreEqual(ManeuverDisplayHelper.PurplePalette.SelectedTint, cOtherMove.BackColor);
            }
        }

        [TestMethod]
        public void ManeuverPicker_TypeFilterButtons_UseTypeColorsWhenSelected() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver"
            };

            using (var picker = new ManeuverPicker(session, context)) {
                Button GetTypeBtn(string text) =>
                    picker.VisibleTypePillButtons.First(b => string.Equals(b.Text, text, StringComparison.OrdinalIgnoreCase));

                // Default: "All" is selected -> Black
                Assert.AreEqual(Color.Black, GetTypeBtn("All").BackColor);
                Assert.AreEqual(Color.White, GetTypeBtn("Strike").BackColor);

                picker.SelectTypeFilter("Strike");
                Assert.AreEqual(ManeuverDisplayHelper.GreenPalette.Primary, GetTypeBtn("Strike").BackColor);
                Assert.AreEqual(Color.White, GetTypeBtn("All").BackColor);

                picker.SelectTypeFilter("Boost");
                Assert.AreEqual(ManeuverDisplayHelper.BluePalette.Primary, GetTypeBtn("Boost").BackColor);

                picker.SelectTypeFilter("Counter");
                Assert.AreEqual(ManeuverDisplayHelper.RedPalette.Primary, GetTypeBtn("Counter").BackColor);

                picker.SelectTypeFilter("Other");
                Assert.AreEqual(ManeuverDisplayHelper.PurplePalette.Primary, GetTypeBtn("Other").BackColor);
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_InCombat_LaneAndHeadingOrder() {
            var session = CreateSession("Crusader");
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 4, "Leading the Attack");
            session.Recalculate();
            for (int i = 0; i < 5; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");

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
        public void SublimeWayTabPage_LaneSpacing_IsFourPxHeaderToCardAndTenPxInterLane() {
            var session = CreateSession("Crusader");
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 4, "Leading the Attack");
            session.Recalculate();
            for (int i = 0; i < 5; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");

            session.StartCombat();

            var host = new FakeSubsystemUIHost(session);
            using (var form = new Form { Size = new Size(1260, 900), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
                form.Controls.Add(tab);
                form.Show();
                tab.RefreshTab();
                form.PerformLayout();
                Application.DoEvents();

                var availableCard = tab.AvailableCards[0];
                Assert.AreEqual(4, availableCard.Top, "Header-to-card gap inside cards panel should be 4px.");
                Assert.AreEqual(tab.AvailableCardsTop, tab.AvailableHeaderTop + tab.AvailableCards[0].Parent!.Parent!.Controls[tab.AvailableCards[0].Parent!.Parent!.Controls.IndexOf(tab.AvailableCards[0].Parent!) - 1].Height,
                    "No extra margin should separate header row and cards panel.");

                int cardBottomInHost = tab.AvailableCardsTop + availableCard.Top + availableCard.Height;
                int interLaneGap = tab.WithheldHeaderTop - cardBottomInHost;
                Assert.AreEqual(10, interLaneGap, "Inter-lane gap below card row should be 10px.");
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_EmptyLanes_MaintainFullSingleRowHeight() {
            var session = CreateSession("Crusader");
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 4, "Leading the Attack");
            session.Recalculate();
            for (int i = 0; i < 5; i++) engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");

            var host = new FakeSubsystemUIHost(session);
            using (var form = new Form { Size = new Size(1260, 900), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
                form.Controls.Add(tab);
                form.Show();
                tab.RefreshTab();
                form.PerformLayout();
                Application.DoEvents();

                // Out of combat: Readied has 5 cards, Known has 0 cards
                Assert.AreEqual(5, tab.ReadiedCards.Count);
                Assert.AreEqual(0, tab.KnownCards.Count);
                var readiedPanel = tab.ReadiedCards[0].Parent!;
                var lanesHost = readiedPanel.Parent!;
                int knownPanelIndex = lanesHost.Controls.IndexOf(readiedPanel) + 2;
                var knownPanel = lanesHost.Controls[knownPanelIndex];
                Assert.AreEqual(230, knownPanel.Height,
                    "Empty Known lane out of combat should maintain full single-row height (230px).");

                // In combat: advance 2 rounds so Available has 4 cards (1 row), Expended has 0 cards
                session.StartCombat();
                session.AdvanceTimeline(1);
                session.AdvanceTimeline(1);
                tab.RefreshTab();
                form.PerformLayout();
                Application.DoEvents();

                Assert.AreEqual(4, tab.AvailableCards.Count);
                Assert.AreEqual(1, tab.WithheldCards.Count);
                Assert.AreEqual(0, tab.ExpendedCards.Count);

                int availableHeight = tab.WithheldHeaderTop - tab.AvailableCardsTop;
                int withheldHeight = tab.ExpendedHeaderTop - tab.WithheldCardsTop;
                var expendedPanel = lanesHost.Controls[lanesHost.Controls.IndexOf(tab.AvailableCards[0].Parent!) + 4];
                Assert.AreEqual(availableHeight, withheldHeight,
                    "Single-row Withheld lane should match single-row Available lane height.");
                Assert.AreEqual(availableHeight, expendedPanel.Height,
                    "Empty Expended lane should match single-row Available lane height.");

                // Advance 1 more round so Withheld becomes empty (0 cards)
                session.AdvanceTimeline(1);
                tab.RefreshTab();
                form.PerformLayout();
                Application.DoEvents();

                Assert.AreEqual(0, tab.WithheldCards.Count);
                Assert.AreEqual(availableHeight, tab.ExpendedHeaderTop - tab.WithheldCardsTop,
                    "Empty Withheld lane should maintain full single-row height.");
            }
        }

        [TestMethod]
        public void SublimeWayTabPage_StanceRow_ClickSelectsOnlyAndDedicatedButtonTogglesActiveState() {
            var session = CreateSession("Warblade");
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot("stances", "Warblade", key1, 0, "Punishing Stance");
            engine.SetProgressionSlot("stances", "Warblade", key1, 1, "Blood in the Water");
            session.Recalculate();

            var host = new FakeSubsystemUIHost(session);
            using (var form = new Form { Size = new Size(1260, 800), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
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
                Assert.AreEqual(Color.FromArgb(0, 90, 158), punishingBtn.ForeColor);
                Assert.AreEqual(Color.White, punishingBtn.BackColor);
                Assert.IsTrue(punishingBtn.Bottom <= punishingBtn.Parent!.ClientSize.Height,
                    "Stance action button must fit within its host without clipping.");
                Assert.AreEqual("Initiate", bloodBtn.Text);

                // Clicking the stance row selects it for reading WITHOUT activating it
                var punishingTitle = punishingRow.Controls.OfType<Label>().First(l => l.Text == "Punishing Stance");
                typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(punishingTitle, new object[] { EventArgs.Empty });
                Application.DoEvents();

                Assert.AreEqual("Punishing Stance", tab.DetailsControl.TitleText);
                Assert.AreEqual("Active Stances (0/1)", tab.ActiveStancesHeaderText);
                Assert.AreEqual(0, tab.ActiveStanceNames.Count);
                Assert.AreEqual(Color.FromArgb(232, 243, 252), FindStanceRow("Punishing Stance").BackColor,
                    "Selected-for-reading stance row should be highlighted.");

                // Clicking the dedicated Initiate button activates Blood in the Water and selects it
                bloodBtn.PerformClick();
                Application.DoEvents();

                Assert.AreEqual("Blood in the Water", tab.DetailsControl.TitleText);
                Assert.AreEqual("Active Stances (1/1)", tab.ActiveStancesHeaderText);
                CollectionAssert.AreEqual(new[] { "Blood in the Water" }, tab.ActiveStanceNames.ToArray());

                var activeBloodBtn = FindStanceButton(FindStanceRow("Blood in the Water"));
                Assert.AreEqual("Active", activeBloodBtn.Text);
                Assert.AreEqual(Color.White, activeBloodBtn.ForeColor);
                Assert.AreEqual(Color.FromArgb(0, 90, 158), activeBloodBtn.BackColor);
                Assert.AreEqual("Initiate", FindStanceButton(FindStanceRow("Punishing Stance")).Text);

                // Clicking Active button deactivates it
                activeBloodBtn.PerformClick();
                Application.DoEvents();

                Assert.AreEqual("Active Stances (0/1)", tab.ActiveStancesHeaderText);
                Assert.AreEqual(0, tab.ActiveStanceNames.Count);
                Assert.AreEqual("Initiate", FindStanceButton(FindStanceRow("Blood in the Water")).Text);
            }
        }

        private sealed class FakeSubsystemUIHost : ISubsystemUIHost {
            public ICharacterSession Session { get; }
            public int RecalculateCount { get; private set; }
            public int EffectsRefreshCount { get; private set; }
            public int TimelineRefreshCount { get; private set; }

            public FakeSubsystemUIHost(ICharacterSession session) => Session = session;
            public void RequestRecalculate() { Session.Recalculate(); RecalculateCount++; }
            public void RequestEffectsRefresh() => EffectsRefreshCount++;
            public void RequestTimelineRefresh() => TimelineRefreshCount++;
        }
    }
}
