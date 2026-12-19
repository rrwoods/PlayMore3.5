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

        private static IEnumerable<T> FindDescendants<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T match) yield return match;
                foreach (var nested in FindDescendants<T>(child)) yield return nested;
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

                var timelinePanel = FindDescendants<TimelinePanel>(tab).FirstOrDefault();
                Assert.IsNotNull(timelinePanel);
                Assert.IsTrue(timelinePanel!.Visible);

                var bottomBar = timelinePanel.Parent;
                Assert.IsNotNull(bottomBar);
                Assert.AreEqual(DockStyle.Bottom, bottomBar!.Dock);
                Assert.AreEqual(tab.ClientSize.Width, bottomBar.Width);
                Assert.AreEqual(tab.ClientSize.Height, bottomBar.Bottom);

                var btnCombat = timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                var btnAdvance = timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Advance to...");
                Assert.IsTrue(btnCombat.Visible);
                Assert.IsTrue(btnAdvance.Visible);

                btnCombat.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(session.Timeline.Combat);
                Assert.IsTrue(host.EffectsRefreshCount > 0);
                Assert.IsTrue(host.TimelineRefreshCount > 0);
                Assert.AreEqual("Leave combat", btnCombat.Text);
                Assert.IsTrue(timelinePanel.Controls.OfType<Button>().Any(b => b.Text == "Next Round" && b.Visible));
                Assert.IsTrue(timelinePanel.Controls.OfType<LinkLabel>().Any(l => l.Text == "Round 0 of combat"));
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
                    var lbl = FindDescendants<Label>(tab).FirstOrDefault(l =>
                        l.Text == stanceName &&
                        l.Parent is Panel p &&
                        FindDescendants<Button>(p).Any());
                    if (lbl?.Parent is Panel row) return row;
                    throw new AssertFailedException($"Stance row '{stanceName}' not found.");
                }

                Button FindStanceButton(Panel row) {
                    var btn = FindDescendants<Button>(row).FirstOrDefault();
                    if (btn != null) return btn;
                    throw new AssertFailedException("Stance action button not found.");
                }

                var details = FindDescendants<ManeuverDetailsControl>(tab).First();
                var stancesHeader = FindDescendants<Label>(tab).First(l => l.Text.StartsWith("Active Stances ("));
                Assert.IsFalse(details.HasElement);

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

                Assert.AreEqual("STANCE DETAILS", details.KickerText);
                Assert.AreEqual("Blood in the Water", details.TitleText);
                Assert.AreEqual("Active Stances (1/1)", stancesHeader.Text);

                var activeBloodBtn = FindStanceButton(FindStanceRow("Blood in the Water"));
                Assert.AreEqual("Active", activeBloodBtn.Text);
                Assert.AreEqual("Initiate", FindStanceButton(FindStanceRow("Punishing Stance")).Text);

                // Clicking Active button deactivates it
                activeBloodBtn.PerformClick();
                Application.DoEvents();

                Assert.AreEqual("Active Stances (0/1)", stancesHeader.Text);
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
                var stanceLabel = FindDescendants<Label>(tab).First(l => l.Text == "Punishing Stance" && l.Parent is Panel);
                var stanceBtn = FindDescendants<Button>(stanceLabel.Parent!).First();
                var stancesHeader = FindDescendants<Label>(tab).First(l => l.Text.StartsWith("Active Stances ("));

                stanceBtn.PerformClick();

                Assert.AreEqual(1, host.TimelineRefreshCount);
                Assert.AreEqual("Active Stances (0/1)", stancesHeader.Text);

                tab.RefreshTab();
                Assert.AreEqual("Active Stances (1/1)", stancesHeader.Text);
            }
        }

        [TestMethod]
        public void ManeuverCardControl_HasZeroChildControls() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));
            var steelWind = def.Elements["Steel Wind"];

            using (var card = new ManeuverCardControl(steelWind)) {
                Assert.AreEqual(0, card.Controls.Count);
                card.IsSelected = true;
                card.IsPicked = true;
                card.ShowPrerequisites = true;
                Assert.AreEqual("✓ Selected", card.ActionButtonText);
            }
        }

        [TestMethod]
        public void ManeuverPicker_UnchangedFilterOptions_ReusePillButtons() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext { ElementType = "maneuver" };

            using (var picker = new ManeuverPicker(session, context)) {
                var initialButtons = FindDescendants<Button>(picker).ToList();
                Assert.IsTrue(initialButtons.Count > 0);

                picker.SelectLevelFilter(1);
                picker.SelectDisciplineFilter("Iron Heart");
                picker.SearchText = "wind";
                picker.SelectManeuver("Steel Wind");

                var currentButtons = FindDescendants<Button>(picker).ToList();
                Assert.AreEqual(initialButtons.Count, currentButtons.Count);
                for (int i = 0; i < initialButtons.Count; i++) {
                    Assert.AreSame(initialButtons[i], currentButtons[i]);
                }
            }
        }

        [TestMethod]
        public void ManeuverPickerViewModel_DeliverWithSync_FiresStateChangedOnce() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext { ElementType = "maneuver" };
            var vm = new ManeuverPickerViewModel(session, context);

            int stateChangedCount = 0;
            vm.StateChanged += (_, __) => stateChangedCount++;
            vm.ElementDelivered += elem => {
                if (elem != null) {
                    vm.SyncPickedElements(new[] { elem });
                }
            };

            vm.SelectElementByName("Steel Wind");
            Assert.AreEqual(1, stateChangedCount);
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
