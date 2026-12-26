using System;
using System.Collections.Generic;
using System.IO;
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
using PlayMore35.UI.Subsystems.PactMagic;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class MainFormSubsystemIntegrationTests {
        [TestMethod]
        public void MainForm_NonBinderCharacter_DoesNotInjectPactMagicTab() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);

            using (var form = new MainForm(session)) {
                var tabMain = GetTabControl(form);
                Assert.IsNotNull(tabMain);

                // Subsystem tabs should not contain any PactMagicTabPage
                var pactTab = tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault();
                Assert.IsNull(pactTab, "Non-binder character must not have PactMagicTabPage injected.");

                // Tab names should not contain "Vestiges"
                var vestigeTab = tabMain.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == "Vestiges");
                Assert.IsNull(vestigeTab, "Non-binder character must not have a Vestiges tab.");
            }
        }

        [TestMethod]
        public void MainForm_BinderCharacter_DynamicallyInjectsPactMagicTabPage() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                Assert.IsNotNull(tabMain);

                var pactTab = tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault();
                Assert.IsNotNull(pactTab, "Binder character must have PactMagicTabPage injected.");
                Assert.AreEqual("Vestiges", pactTab.Text);

                // Verify insertion at index 1
                Assert.AreEqual(1, tabMain.TabPages.IndexOf(pactTab), "PactMagicTabPage should be at SUBSYSTEMS_INDEX (1).");
            }
        }

        [TestMethod]
        public void MainForm_NonSublimeWayCharacter_DoesNotInjectManeuversTab() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            using (var form = new MainForm(session)) {
                var tabMain = GetTabControl(form);
                Assert.IsNotNull(tabMain);

                var maneuversTab = tabMain.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == "Maneuvers");
                Assert.IsNull(maneuversTab, "Non-Sublime Way character must not have a Maneuvers tab.");
            }
        }

        // Source: Tome of Battle, pp. 21, 31
        [TestMethod]
        public void MainForm_WarbladeOrMartialStudyCharacter_InjectsSublimeWayTabPage() {
            var catalog = new GameRulesCatalog();
            var warblade = new Character { race = "human" };
            warblade.classLevels.Add("Warblade");
            var warbladeSession = new CharacterSession(warblade, catalog);
            warbladeSession.Recalculate();

            using (var form = new MainForm(warbladeSession)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var maneuversTab = tabMain.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == "Maneuvers");
                Assert.IsNotNull(maneuversTab, "Warblade character must have Maneuvers tab injected.");
                Assert.AreEqual(1, tabMain.TabPages.IndexOf(maneuversTab), "Maneuvers tab should be at SUBSYSTEMS_INDEX (1).");
                var page = maneuversTab.Controls.OfType<SublimeWayTabPage>().FirstOrDefault();
                Assert.IsNotNull(page, "Maneuvers tab must host SublimeWayTabPage.");
                Assert.IsInstanceOfType(page, typeof(UserControl));
                Assert.IsInstanceOfType(page, typeof(ISubsystemTab));
            }

            var featCharacter = new Character { race = "human" };
            featCharacter.classLevels.Add("Fighter");
            featCharacter.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Steel Wind"
                }));
            var featSession = new CharacterSession(featCharacter, catalog);
            featSession.Recalculate();

            using (var form = new MainForm(featSession)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var maneuversTab = tabMain.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == "Maneuvers");
                Assert.IsNotNull(maneuversTab, "Fighter with Martial Study must have Maneuvers tab injected.");
                Assert.IsNotNull(maneuversTab.Controls.OfType<SublimeWayTabPage>().FirstOrDefault());
            }
        }

        [TestMethod]
        public void MainForm_SubsystemTabLifecycle_AddsWhenGained_RemovesWhenLost() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                Assert.IsNull(tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault());

                // Level up to Binder
                session.SetClassLevel(0, "Binder");
                form.RefreshEffects();
                Application.DoEvents();

                var pactTab = tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault();
                Assert.IsNotNull(pactTab, "Tab should be injected after gaining Binder level.");
                Assert.AreEqual(1, tabMain.TabPages.IndexOf(pactTab));

                // Change class away from Binder
                session.SetClassLevel(0, "Fighter");
                form.RefreshEffects();
                Application.DoEvents();

                Assert.IsNull(tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault(),
                    "Tab should be removed after losing Binder level.");
            }
        }

        [TestMethod]
        public void MainForm_HostSeam_DelegatesMethodsCorrectly() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, catalog);

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var host = (ISubsystemUIHost)form;
                Assert.AreSame(session, host.Session);

                // Ensure methods can be invoked without exception
                host.RequestRecalculate();
                host.RequestEffectsRefresh();
                host.RequestTimelineRefresh();
            }
        }

        [TestMethod]
        public void MainForm_LoadsInitialCharacterPath_WhenSupplied() {
            string odricPath = TestEnvironment.FindOdricJsonPath();
            using (var form = new MainForm(initialCharacterPath: odricPath)) {
                form.Show();
                Application.DoEvents();

                Assert.IsNotNull(form.Session);
                Assert.AreEqual("Odric Greatshield", form.Session.Character.name);
            }
        }

        [TestMethod]
        public void MainForm_TimelineCombatTransition_RefreshesActiveSubsystemTabs() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);

            var fakeTab = new SpySubsystemTabPage();
            var registry = new SubsystemUIRegistry();
            registry.Register(new SpySubsystemUI(fakeTab));

            using (var form = new MainForm(session, registry)) {
                form.Show();
                Application.DoEvents();

                int initialRefreshCount = fakeTab.RefreshCount;

                // Ensure the tab hosting timelinePanel is selected so PerformClick() executes
                var tabMain = GetTabControl(form);
                if (form.timelinePanel.Parent is TabPage hostTab) {
                    tabMain.SelectedTab = hostTab;
                    Application.DoEvents();
                }

                // Simulate clicking "Enter combat" on TimelinePanel -> StartCombat() returns RecomputeDerived -> onEffectsChanged -> RefreshEffects -> UpdateSubsystemTabs
                var btnCombat = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                btnCombat.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(fakeTab.RefreshCount > initialRefreshCount,
                    "Active subsystem tab must be refreshed when Timeline combat transition requires refresh.");
            }
        }

        private static IEnumerable<T> FindDescendants<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T match) yield return match;
                foreach (var nested in FindDescendants<T>(child)) yield return nested;
            }
        }

        private static bool HasVisibleLaneHeader(SublimeWayTabPage page, string expectedText) =>
            FindDescendants<Label>(page).Any(l => l.Parent != null && l.Parent.Visible && l.Text == expectedText);

        // Source: Tome of Battle, pp. 9, 10, 22
        [TestMethod]
        public void MainForm_TimelineCombatLifecycle_SynchronizesSublimeWayTabPage() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            var session = new CharacterSession(character, catalog);
            var key1 = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 4, "Leading the Attack");

            for (int i = 0; i < 5; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            }

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var maneuversTab = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Maneuvers");
                var page = maneuversTab.Controls.OfType<SublimeWayTabPage>().First();

                tabMain.SelectedTab = maneuversTab;
                Application.DoEvents();
                Assert.IsFalse(session.Timeline.Combat);
                Assert.IsTrue(HasVisibleLaneHeader(page, "Readied (5/5)"));
                Assert.AreEqual(5, FindDescendants<ManeuverCardControl>(page).Count(c => c.Parent != null && c.Parent.Visible));

                // Select timeline host tab and click "Enter combat" -> StartCombat()
                if (form.timelinePanel.Parent is TabPage hostTab) {
                    tabMain.SelectedTab = hostTab;
                    Application.DoEvents();
                }

                var btnCombat = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                btnCombat.PerformClick();
                Application.DoEvents();

                tabMain.SelectedTab = maneuversTab;
                Application.DoEvents();
                Assert.IsTrue(session.Timeline.Combat);
                Assert.IsTrue(HasVisibleLaneHeader(page, "Available (2)"));
                Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (3)"));

                // Click "Begin Turn" -> BeginTurn() advances 1 round and grants 1 more Crusader maneuver
                if (form.timelinePanel.Parent is TabPage hostTab2) {
                    tabMain.SelectedTab = hostTab2;
                    Application.DoEvents();
                }
                var btnTurn = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Begin Turn");
                btnTurn.PerformClick();
                Application.DoEvents();

                tabMain.SelectedTab = maneuversTab;
                Application.DoEvents();
                Assert.IsTrue(HasVisibleLaneHeader(page, "Available (3)"));
                Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (2)"));

                // Click "End combat" -> EndCombat() resets to Readied / Known out of combat
                if (form.timelinePanel.Parent is TabPage hostTab3) {
                    tabMain.SelectedTab = hostTab3;
                    Application.DoEvents();
                }
                btnCombat.PerformClick();
                Application.DoEvents();

                tabMain.SelectedTab = maneuversTab;
                Application.DoEvents();
                Assert.IsFalse(session.Timeline.Combat);
                Assert.IsTrue(HasVisibleLaneHeader(page, "Readied (5/5)"));
                Assert.IsFalse(HasVisibleLaneHeader(page, "Available (0)"));
            }
        }

        [TestMethod]
        public void MainForm_ManeuversTabTimelineControls_StayInSyncWithStatsTab() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            var session = new CharacterSession(character, catalog);
            var key1 = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 4, "Leading the Attack");

            for (int i = 0; i < 5; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            }

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var maneuversTab = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Maneuvers");
                var page = maneuversTab.Controls.OfType<SublimeWayTabPage>().First();

                tabMain.SelectedTab = maneuversTab;
                Application.DoEvents();

                var pageTimeline = FindDescendants<TimelinePanel>(page).First();
                var maneuversCombatBtn = pageTimeline.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                var statsCombatBtn = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");

                maneuversCombatBtn.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(session.Timeline.Combat);
                Assert.IsTrue(HasVisibleLaneHeader(page, "Available (2)"));
                Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (3)"));
                Assert.AreEqual("Leave combat", statsCombatBtn.Text);
                Assert.AreEqual("Before Round 1 (off turn)", form.timelinePanel.Controls.OfType<LinkLabel>().First().Text);

                var maneuversTurnBtn = pageTimeline.Controls.OfType<Button>().First(b => b.Text == "Begin Turn");
                maneuversTurnBtn.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(HasVisibleLaneHeader(page, "Available (3)"));
                Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (2)"));
                Assert.AreEqual("Round 1 of combat", form.timelinePanel.Controls.OfType<LinkLabel>().First().Text);

                maneuversCombatBtn.PerformClick();
                Application.DoEvents();

                Assert.IsFalse(session.Timeline.Combat);
                Assert.IsTrue(HasVisibleLaneHeader(page, "Readied (5/5)"));
                Assert.AreEqual("Enter combat", statsCombatBtn.Text);
            }
        }

        [TestMethod]
        public void MainForm_FileMenu_RelocatedToMenuStrip_AndLegacyButtonsRemoved() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { race = "human" }, catalog);

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                Assert.IsNotNull(form.MainMenuStrip);
                var fileMenu = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()
                    .FirstOrDefault(m => m.Text == "File");
                Assert.IsNotNull(fileMenu, "MainForm MenuStrip must contain a File menu.");

                var dropDownTexts = fileMenu!.DropDownItems.OfType<ToolStripMenuItem>()
                    .Select(i => i.Text)
                    .ToList();
                CollectionAssert.Contains(dropDownTexts, "Load Character...");
                CollectionAssert.Contains(dropDownTexts, "Save Character...");

                var tabMain = GetTabControl(form);
                var pagBuild = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Build");
                Assert.IsFalse(FindDescendants<Button>(pagBuild).Any(b => b.Name == "btnLoadCharacter" || b.Name == "btnSaveCharacter"),
                    "Legacy Load/Save buttons must be removed from pagBuild.");
            }
        }

        [TestMethod]
        public void MainForm_HostsBuildTabControl_AndUpdatesSubsystemTabsOnCharacterStateChanged() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { race = "human" }, catalog);

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                Assert.AreEqual("Character", tabMain.TabPages[0].Text, "Character tab must be first.");
                Assert.AreEqual("Build", tabMain.TabPages[tabMain.TabPages.Count - 1].Text, "Build tab must be last.");

                var pagBuild = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Build");
                var buildTabControl = pagBuild.Controls.OfType<BuildTabControl>().FirstOrDefault();
                Assert.IsNotNull(buildTabControl, "pagBuild must host BuildTabControl.");
                Assert.AreEqual(DockStyle.Fill, buildTabControl!.Dock);
                Assert.AreSame(session, buildTabControl.Coordinator.Session);

                Assert.IsNull(tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault());

                buildTabControl.Coordinator.AddLevel();
                buildTabControl.Coordinator.SetClassLevel(0, "Binder");
                Application.DoEvents();

                Assert.IsNotNull(tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault(),
                    "Changing class via BuildTabControl must update subsystem tabs on MainForm.");
                Assert.AreEqual("Character", tabMain.TabPages[0].Text);
                Assert.IsInstanceOfType(tabMain.TabPages[1], typeof(PactMagicTabPage));
                Assert.AreEqual("Inventory", tabMain.TabPages[2].Text);
                Assert.AreEqual("Build", tabMain.TabPages[3].Text);
            }
        }

        [TestMethod]
        public void ISubsystemUI_CreateDedicatedTab_ReturnsTabPage() {
            var method = typeof(ISubsystemUI).GetMethod(nameof(ISubsystemUI.CreateDedicatedTab));
            Assert.IsNotNull(method);
            Assert.AreEqual(typeof(TabPage), method!.ReturnType);
        }

        [TestMethod]
        public void MainForm_LoadCharacter_DisposesAndClearsActiveSubsystemTabsOnSessionSwitch() {
            var catalog = new GameRulesCatalog();
            var binder = new Character { race = "human" };
            binder.classLevels.Add("Binder");
            var binderSession = new CharacterSession(binder, catalog);
            binderSession.Recalculate();

            string odricPath = TestEnvironment.FindOdricJsonPath();

            using (var form = new MainForm(binderSession)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var pactTab = tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault();
                Assert.IsNotNull(pactTab, "Initial Binder session must inject PactMagicTabPage.");
                Assert.IsFalse(pactTab!.IsDisposed);

                Assert.IsTrue(form.LoadCharacter(odricPath));
                Application.DoEvents();

                Assert.IsTrue(pactTab.IsDisposed, "Previous subsystem tab must be disposed on session switch.");
                var nextPactTab = tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault();
                Assert.AreNotSame(pactTab, nextPactTab,
                    "Previous subsystem tab must be removed from TabControl on session switch.");
                Assert.AreEqual("Odric Greatshield", form.Session.Character.name);
            }
        }

        private class SpySubsystemTabPage : TabPage, ISubsystemTab {
            public int RefreshCount { get; private set; }
            public void RefreshTab() => RefreshCount++;
        }

        private class SpySubsystemUI : ISubsystemUI {
            private readonly TabPage _tab;
            public SpySubsystemUI(TabPage tab) => _tab = tab;
            public string SubsystemId => "spy_subsystem";
            public bool IsActive(ICharacterSession session) => true;
            public TabPage? CreateDedicatedTab(ISubsystemUIHost host) => _tab;
            public PickerSpec CreatePickerSpec(ICharacterSession session, PickerContext context) => new PickerSpec("Spy", Array.Empty<PickerOption>());
        }

        private static TabControl GetTabControl(MainForm form) {
            var field = typeof(MainForm).GetField("tabMain", BindingFlags.NonPublic | BindingFlags.Instance);
            return (TabControl)field.GetValue(form);
        }
    }
}
