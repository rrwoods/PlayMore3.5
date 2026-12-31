using System;
using System.Collections.Generic;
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
        private static IEnumerable<T> FindDescendants<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T match) yield return match;
                foreach (var nested in FindDescendants<T>(child)) yield return nested;
            }
        }

        private static bool HasVisibleLaneHeader(SublimeWayTabPage page, string expectedText) =>
            FindDescendants<Label>(page).Any(l => l.Text == expectedText);

        // Source: Tome of Battle, pp. 9, 10, 22
        [TestMethod]
        public void SublimeWayTabPage_TimelineCombatLifecycle_SynchronizesLanes() {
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

            var host = new FakeSubsystemUIHost(session);
            using var panel = new Panel();
            var page = new SublimeWayTabPage(host);
            host.OnTimelineRefresh = () => page.RefreshTab();
            host.OnEffectsRefresh = () => page.RefreshTab();
            panel.Controls.Add(page);

            var pageTimeline = new TimelinePanel((_, _, _) => null);
            pageTimeline.Initialize(session, host.RequestEffectsRefresh, null, host.RequestTimelineRefresh);
            panel.Controls.Add(pageTimeline);

            Assert.IsFalse(session.Timeline.Combat);
            Assert.IsTrue(HasVisibleLaneHeader(page, "Readied (5/5)"));
            Assert.IsTrue(FindDescendants<ManeuverCardControl>(page).Count() >= 5);

            pageTimeline.Coordinator.ToggleCombat();

            Assert.IsTrue(session.Timeline.Combat);
            Assert.IsTrue(HasVisibleLaneHeader(page, "Available (0)"));
            Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (5)"));

            pageTimeline.Coordinator.ToggleTurn();

            Assert.IsTrue(HasVisibleLaneHeader(page, "Available (2)"));
            Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (3)"));

            pageTimeline.Coordinator.ToggleTurn();

            Assert.IsTrue(HasVisibleLaneHeader(page, "Available (3)"));
            Assert.IsTrue(HasVisibleLaneHeader(page, "Withheld (2)"));

            pageTimeline.Coordinator.ToggleCombat();

            Assert.IsFalse(session.Timeline.Combat);
            Assert.IsTrue(HasVisibleLaneHeader(page, "Readied (5/5)"));
            Assert.IsFalse(HasVisibleLaneHeader(page, "Available (2)"));
        }

        [TestMethod]
        public void MainForm_FileMenu_RelocatedToMenuStrip_AndLegacyButtonsRemoved() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { race = "human" }, catalog);

            using (var form = new MainForm(session)) {
                Assert.IsNotNull(form.MainMenuStrip);
                var fileMenu = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()
                    .FirstOrDefault(m => m.Text == "File");
                Assert.IsNotNull(fileMenu, "MainForm MenuStrip must contain a File menu.");

                var dropDownTexts = fileMenu!.DropDownItems.OfType<ToolStripMenuItem>()
                    .Select(i => i.Text)
                    .ToList();
                CollectionAssert.Contains(dropDownTexts, "Load Character...");
                CollectionAssert.Contains(dropDownTexts, "Save Character...");

                var optionsMenu = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()
                    .FirstOrDefault(m => m.Text == "Options");
                Assert.IsNotNull(optionsMenu, "MainForm MenuStrip must contain an Options menu.");
                var configItem = optionsMenu!.DropDownItems.OfType<ToolStripMenuItem>()
                    .FirstOrDefault(i => i.Text == "Configure Attack Routines");
                Assert.IsNotNull(configItem, "'Options' menu must contain 'Configure Attack Routines' item.");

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

                Assert.IsNotNull(tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault(),
                    "Changing class via BuildTabControl must update subsystem tabs on MainForm.");
                Assert.AreEqual("Character", tabMain.TabPages[0].Text);
                Assert.IsInstanceOfType(tabMain.TabPages[1], typeof(PactMagicTabPage));
                Assert.AreEqual("Inventory", tabMain.TabPages[2].Text);
                Assert.AreEqual("Build", tabMain.TabPages[3].Text);
            }
        }

        [TestMethod]
        public void MainForm_BuildTabActive_ShowsManeuversAndVestigesTabsImmediatelyWithoutTabSwitch() {
            using (var form = new MainForm()) {
                var tabMain = GetTabControl(form);
                var _ = tabMain.Handle;
                var pagBuild = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Build");
                var buildTabControl = pagBuild.Controls.OfType<BuildTabControl>().First();

                Assert.IsTrue(tabMain.IsHandleCreated);
                Assert.AreSame(pagBuild, tabMain.SelectedTab, "New character startup must select the Build tab.");
                Assert.IsTrue(buildTabControl.Coordinator.Session!.DeferRecalculation,
                    "Recalculation must be deferred while on the Build tab.");

                buildTabControl.Coordinator.SetClassLevel(0, "Warblade");
                Assert.IsTrue(tabMain.TabPages.Cast<TabPage>().Any(t => t.Text == "Maneuvers"),
                    "Selecting an initiator class on the Build tab must immediately show the Maneuvers tab.");
                Assert.AreSame(pagBuild, tabMain.SelectedTab, "Adding Maneuvers tab must keep Build tab selected.");

                buildTabControl.Coordinator.SetClassLevel(0, "Binder");
                Assert.IsTrue(tabMain.TabPages.Cast<TabPage>().Any(t => t.Text == "Vestiges"),
                    "Selecting Binder on the Build tab must immediately show the Vestiges tab.");
                Assert.IsFalse(tabMain.TabPages.Cast<TabPage>().Any(t => t.Text == "Maneuvers"),
                    "Replacing Warblade with Binder on the Build tab must immediately hide the Maneuvers tab.");
                Assert.AreSame(pagBuild, tabMain.SelectedTab, "Swapping subsystem tabs must keep Build tab selected.");
            }
        }

        [TestMethod]
        public void ISubsystemUI_CreateDedicatedTab_ReturnsTabPage() {
            var method = typeof(ISubsystemUI).GetMethod(nameof(ISubsystemUI.CreateDedicatedTab));
            Assert.IsNotNull(method);
            Assert.AreEqual(typeof(TabPage), method!.ReturnType);
        }

        private sealed class FakeSubsystemUIHost : ISubsystemUIHost {
            public FakeSubsystemUIHost(ICharacterSession session) => Session = session;
            public ICharacterSession Session { get; }
            public Action? OnEffectsRefresh { get; set; }
            public Action? OnTimelineRefresh { get; set; }
            public void RequestRecalculate() => Session.Recalculate();
            public void RequestEffectsRefresh() => OnEffectsRefresh?.Invoke();
            public void RequestTimelineRefresh() => OnTimelineRefresh?.Invoke();
        }

        private static TabControl GetTabControl(MainForm form) {
            var field = typeof(MainForm).GetField("tabMain", BindingFlags.NonPublic | BindingFlags.Instance);
            return (TabControl)field!.GetValue(form)!;
        }
    }
}
