using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class PickerDrawerAndCoordinatorTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void SubsystemUIRegistry_GetByElementType_ReturnsNullWhenUnregistered() {
            var registry = SubsystemUIRegistry.CreateDefault();
            Assert.IsNull(registry.GetByElementType("unregistered_element_type"));
            Assert.IsNotNull(registry.GetByElementType("maneuver"));
            Assert.IsNotNull(registry.GetByElementType("vestige"));
        }

        [TestMethod]
        public void SublimeWayUI_CreatePickerSpec_ReturnsManeuverCardsAndFacets() {
            var character = new Character();
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);
            var ui = new SublimeWayUI();

            var spec = ui.CreatePickerSpec(session, new PickerContext {
                ElementType = "maneuver",
                AcquisitionLevel = 1
            });

            Assert.IsTrue(spec.Options.Count > 0);
            Assert.IsTrue(spec.Facets.Any(f => f.Key == "level"));
            Assert.IsTrue(spec.Facets.Any(f => f.Key == "discipline"));
            Assert.IsTrue(spec.Facets.Any(f => f.Key == "type"));

            var firstOption = spec.Options[0];
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstOption.SearchText));
            using var card = firstOption.CardFactory();
            Assert.IsInstanceOfType(card, typeof(ManeuverCard));
            Assert.IsInstanceOfType(card, typeof(UserControl));
        }

        [TestMethod]
        public void CardChrome_ComposesClearButtonAndWarningBadgeWithoutBaseClass() {
            using var host = new Form();
            using var card = new UserControl { Size = new Size(200, 60) };
            var chrome = new CardChrome(card, showClearButton: true, showWarningBadge: true);
            host.Controls.Add(card);
            host.Show();

            bool cleared = false;
            chrome.ClearClicked += (s, e) => cleared = true;

            chrome.IsClearButtonVisible = true;
            chrome.SetWarnings(new[] { new ValidationWarning("Missing prereq", WarningKind.Unmet) });
            chrome.IsActiveTarget = true;

            Assert.IsTrue(chrome.ClearButton != null && chrome.ClearButton.Visible);
            Assert.IsTrue(chrome.WarningBadge != null && chrome.WarningBadge.Visible);
            Assert.IsTrue(chrome.IsActiveTarget);

            chrome.ClearButton!.PerformClick();
            Assert.IsTrue(cleared);
        }

        [TestMethod]
        public void PickerDrawerControl_FiltersBySearchFacetAndHideInvalid_AndRaisesOptionSelectedAndClosed() {
            var opt1 = new PickerOption(
                id: "Steel Wind",
                displayName: "Steel Wind",
                searchText: "Steel Wind Iron Heart Strike",
                cardFactory: () => new SimpleOptionCard("Steel Wind", "Iron Heart"),
                facets: new Dictionary<string, string> { { "level", "1" }, { "discipline", "Iron Heart" } });
            var opt2 = new PickerOption(
                id: "Burning Blade",
                displayName: "Burning Blade",
                searchText: "Burning Blade Desert Wind Boost",
                cardFactory: () => new SimpleOptionCard("Burning Blade", "Desert Wind"),
                facets: new Dictionary<string, string> { { "level", "1" }, { "discipline", "Desert Wind" } });
            var opt3 = new PickerOption(
                id: "Iron Heart Surge",
                displayName: "Iron Heart Surge",
                searchText: "Iron Heart Surge Iron Heart Other",
                cardFactory: () => new SimpleOptionCard("Iron Heart Surge", "Iron Heart"),
                facets: new Dictionary<string, string> { { "level", "3" }, { "discipline", "Iron Heart" } },
                warnings: new[] { new ValidationWarning("Initiator level too low", WarningKind.Unmet) });

            var spec = new PickerSpec(
                title: "Select Maneuver",
                options: new[] { opt1, opt2, opt3 },
                facets: new[] {
                    new PickerFacetFilter("level", "Level", new[] { "1", "3" }),
                    new PickerFacetFilter("discipline", "Discipline", new[] { "Desert Wind", "Iron Heart" })
                });

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            PickerOption? selected = null;
            bool closedFired = false;
            drawer.OptionSelected += (_, opt) => selected = opt;
            drawer.Closed += (_, __) => closedFired = true;

            drawer.Open(spec);

            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual("Select Maneuver", drawer.TitleText);
            // Default HideInvalidChoices = true hides opt3
            Assert.AreEqual(2, drawer.VisibleCardCount);

            drawer.HideInvalidChoices = false;
            Assert.AreEqual(3, drawer.VisibleCardCount);

            drawer.SearchText = "Blade";
            Assert.AreEqual(1, drawer.VisibleCardCount);

            drawer.SearchText = "";
            drawer.SetFacetFilter("discipline", "Iron Heart");
            Assert.AreEqual(2, drawer.VisibleCardCount);

            drawer.SetFacetFilter("level", "3");
            Assert.AreEqual(1, drawer.VisibleCardCount);

            drawer.SetFacetFilter("level", null);
            drawer.SetFacetFilter("discipline", null);
            drawer.HideInvalidChoices = true;
            Assert.AreEqual(2, drawer.VisibleCardCount);

            drawer.SelectVisibleCard(0);
            Assert.IsNotNull(selected);
            Assert.AreEqual("Steel Wind", selected!.Id);

            drawer.Close();
            Assert.IsFalse(drawer.Visible);
            Assert.IsTrue(closedFired);
        }

        [TestMethod]
        public void PickerDrawerControl_ClosesAutomaticallyOnSelectedLevelIndexOrRightPaneModeChange() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddLevel();
            session.SetClassLevel(0, "Warblade");
            session.AddLevel();
            session.SetClassLevel(1, "Warblade");
            var coordinator = new CharacterTabCoordinator(session);
            coordinator.SelectLevel(0);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            drawer.BindCoordinator(coordinator);
            host.Controls.Add(drawer);
            host.Show();

            var spec = new PickerSpec("Select Feat", new[] {
                new PickerOption("Power Attack", "Power Attack", "Power Attack", () => new SimpleOptionCard("Power Attack"))
            });

            drawer.Open(spec);
            Assert.IsTrue(drawer.Visible);

            coordinator.SelectLevel(1);
            Assert.IsFalse(drawer.Visible);

            drawer.Open(spec);
            Assert.IsTrue(drawer.Visible);

            coordinator.SetRightPaneMode(RightPaneMode.Skills);
            Assert.IsFalse(drawer.Visible);
        }

        [TestMethod]
        public void PickerCoordinator_ThrowsInvalidOperationException_OnUnregisteredElementType() {
            var character = new Character();
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);
            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            var emptyRegistry = new SubsystemUIRegistry();
            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, emptyRegistry);

            var desc = new SubsystemProgressionSlotDescriptor(
                subsystemId: "unknown_sub",
                slotGroup: "powers",
                label: "Powers",
                source: "Psion",
                elementType: "psionic_power",
                filter: null,
                grantKey: ProgressionSlotKey.Class("Psion", 1),
                slotCount: 1,
                canSwap: false,
                selectedElements: Array.Empty<string>());

            Assert.ThrowsException<InvalidOperationException>(() =>
                pickerCoordinator.OpenSubsystemSlotPicker(0, desc, 0));
        }

        [TestMethod]
        public void PickerCoordinator_SubsystemCommit_RunsEjectLaterCascade_AndAutoAdvancesThenCloses() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddLevel();
            session.SetClassLevel(0, "Warblade");
            session.AddLevel();
            session.SetClassLevel(1, "Warblade");

            // Warblade L1 has 3 maneuver slots and 1 stance slot.
            // Pre-fill slot 0 at L1 and slot 0 at L2 with "Steel Wind", and pre-fill slot 2 at L1 so only slot 1 is unfilled after slot 0 is picked.
            var l1Groups = session.GetProgressionSlots(0);
            var l1ManeuverGroup = l1Groups.First(g => g.ElementType == "maneuver");
            var l2ManeuverGroup = session.GetProgressionSlots(1).First(g => g.ElementType == "maneuver");

            session.SetProgressionSlot(l1ManeuverGroup.SubsystemId, l1ManeuverGroup.SlotGroup, l1ManeuverGroup.GrantKey, 2, "Wolf Fang Strike");
            session.SetProgressionSlot(l2ManeuverGroup.SubsystemId, l2ManeuverGroup.SlotGroup, l2ManeuverGroup.GrantKey, 0, "Moment of Perfect Mind");

            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());

            // Open slot 0 at L1
            pickerCoordinator.OpenSubsystemSlotPicker(0, l1ManeuverGroup, 0);
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual(0, pickerCoordinator.ActiveTarget?.SlotIndex);

            // Pick "Moment of Perfect Mind" at L1 slot 0 -> should eject it from L2 slot 0, set L1 slot 0, and auto-advance to L1 slot 1 (since slot 2 is already filled)
            drawer.SearchText = "Moment of Perfect Mind";
            drawer.SelectVisibleCard(0);

            var updatedL1 = session.GetProgressionSlots(0).First(g => g.ElementType == "maneuver");
            var updatedL2 = session.GetProgressionSlots(1).First(g => g.ElementType == "maneuver");
            Assert.AreEqual("Moment of Perfect Mind", updatedL1.SelectedElements[0]);
            Assert.AreEqual("", updatedL2.SelectedElements[0]); // EjectLaterSubsystemChoices cascade
            Assert.IsTrue(drawer.Visible); // Auto-advanced to slot 1
            Assert.AreEqual(1, pickerCoordinator.ActiveTarget?.SlotIndex);

            // Pick "Steel Wind" at L1 slot 1 -> all 3 slots now filled -> drawer closes
            drawer.SearchText = "Steel Wind";
            drawer.SelectVisibleCard(0);

            updatedL1 = session.GetProgressionSlots(0).First(g => g.ElementType == "maneuver");
            Assert.AreEqual("Steel Wind", updatedL1.SelectedElements[1]);
            Assert.IsFalse(drawer.Visible);
            Assert.IsNull(pickerCoordinator.ActiveTarget);
        }

        [TestMethod]
        public void PickerCoordinator_FeatCommit_SetsFeatAndClosesDrawer() {
            var character = new Character();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);
            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            var featSlot = session.GetFeatSlots()[1][0];

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());

            int stateChangedCount = 0;
            tabCoordinator.CharacterStateChanged += (_, __) => stateChangedCount++;

            pickerCoordinator.OpenFeatSlotPicker(0, featSlot);
            Assert.IsTrue(drawer.Visible);

            drawer.SearchText = "Power Attack";
            drawer.SelectVisibleCard(0);

            Assert.AreEqual("Power Attack", session.GetFeat(featSlot));
            Assert.IsFalse(drawer.Visible);
            Assert.IsTrue(stateChangedCount >= 1);
        }

        [TestMethod]
        public void CharacterTabControl_LevelDetailsSlots_ClickOpensPickerCommitsAndClears() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddLevel();
            session.SetClassLevel(0, "Warblade");

            using var host = new Form { Size = new Size(1100, 760) };
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            Assert.AreSame(tabControl.DetailsHost, details.Parent);
            Assert.AreSame(tabControl.DetailsHost, drawer.Parent);
            Assert.IsFalse(drawer.Visible);
            Assert.IsTrue(details.FeatSlotCards.Count >= 1);
            Assert.IsTrue(details.SubsystemSlotCards.Count >= 4); // 3 maneuvers + 1 stance

            // Click first maneuver slot card -> opens PickerDrawerControl with ManeuverCards
            var firstManeuverCard = details.SubsystemSlotCards.First(c => c.ElementType == "maneuver");
            firstManeuverCard.TriggerClick();

            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(firstManeuverCard.Chrome.IsActiveTarget);

            // Pick "Steel Wind"
            drawer.SearchText = "Steel Wind";
            drawer.SelectVisibleCard(0);

            var updatedManeuvers = session.GetProgressionSlots(0).First(g => g.ElementType == "maneuver");
            Assert.AreEqual("Steel Wind", updatedManeuvers.SelectedElements[0]);

            // Close drawer, then clear via '×' button on the filled slot card
            drawer.Close();
            var filledCard = details.SubsystemSlotCards.First(c => c.ElementType == "maneuver" && c.SlotIndex == 0);
            Assert.AreEqual("Steel Wind", filledCard.ValueText);
            Assert.IsTrue(filledCard.Chrome.IsClearButtonVisible);

            filledCard.Chrome.ClearButton!.PerformClick();

            updatedManeuvers = session.GetProgressionSlots(0).First(g => g.ElementType == "maneuver");
            Assert.AreEqual("", updatedManeuvers.SelectedElements[0]);
        }

        [TestMethod]
        public void ManeuverPicker_PlacesLevelAfterDisciplineAndType_ShrinksLevelButtons_AndHidesInvalidLevels() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);

            using var host = new Form { Size = new Size(1100, 800) };
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var firstManeuverCard = tabControl.LevelDetailsControl.SubsystemSlotCards.First(c => c.ElementType == "maneuver");
            firstManeuverCard.TriggerClick();

            var drawer = tabControl.PickerDrawerControl;
            var facetsPanel = (FlowLayoutPanel)drawer.Controls.Find("flpPickerFacets", true).Single();
            var facetLabels = facetsPanel.Controls.OfType<Label>().Select(l => l.Text).ToList();
            CollectionAssert.AreEqual(new[] { "Discipline:", "Type:", "Level:" }, facetLabels);

            var lvl1Btn = facetsPanel.Controls.OfType<Button>().First(b => b.Text == "1");
            Assert.IsTrue(lvl1Btn.Width < 50, $"Expected compact level button width, got {lvl1Btn.Width}");
            Assert.IsTrue(lvl1Btn.Visible);

            // Level 2+ maneuvers are invalid for Warblade 1 -> hidden when HideInvalidChoices is true
            var lvl2Btn = facetsPanel.Controls.OfType<Button>().First(b => b.Text == "2");
            Assert.IsFalse(lvl2Btn.Visible);

            drawer.HideInvalidChoices = false;
            Assert.IsTrue(lvl2Btn.Visible);
        }
    }
}
