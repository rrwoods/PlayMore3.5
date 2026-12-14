using System;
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
        public void MainForm_Implements_ISubsystemUIHost() {
            Assert.IsTrue(typeof(ISubsystemUIHost).IsAssignableFrom(typeof(MainForm)),
                "MainForm must explicitly implement ISubsystemUIHost.");
        }

        [TestMethod]
        public void MainForm_HasZeroLegacyPactMagicControlsOrFields() {
            var fields = typeof(MainForm).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            string[] forbiddenFieldNames = {
                "pagVestiges", "pnlVestige1", "pnlVestige2", "optVestige1", "optVestige2",
                "lblPactState", "lstPactState", "vestigePanels", "stateLabels", "pactStates",
                "vestigeChoices", "vestigePanelBuffer", "vestigeChoiceBuffer"
            };

            foreach (var name in forbiddenFieldNames) {
                Assert.IsFalse(fields.Any(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)),
                    $"MainForm must not contain field '{name}'.");
            }

            var methods = typeof(MainForm).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            string[] forbiddenMethodNames = {
                "VestigesTab_Enter", "ChooseVestige", "BindVestige", "ChangePactState"
            };

            foreach (var name in forbiddenMethodNames) {
                Assert.IsFalse(methods.Any(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)),
                    $"MainForm must not contain method '{name}'.");
            }
        }

        [TestMethod]
        public void MainForm_ZeroStaticPactMagicLiteracyLeaks() {
            string mainFormPath = Path.Combine(TestEnvironment.FindRepoRoot(), "PlayMore35", "UI", "MainForm.cs");
            string designerPath = Path.Combine(TestEnvironment.FindRepoRoot(), "PlayMore35", "UI", "MainForm.Designer.cs");

            string[] forbiddenTokens = {
                "pagVestiges", "pnlVestige1", "pnlVestige2", "optVestige1", "optVestige2",
                "lblPactState", "lstPactState", "vestigePanels", "stateLabels", "pactStates",
                "vestigeChoices", "VestigesTab_Enter", "ChooseVestige", "BindVestige", "ChangePactState"
            };

            string mainFormCode = File.ReadAllText(mainFormPath);
            string designerCode = File.ReadAllText(designerPath);

            foreach (var token in forbiddenTokens) {
                Assert.IsFalse(mainFormCode.Contains(token), $"MainForm.cs must not contain token '{token}'.");
                Assert.IsFalse(designerCode.Contains(token), $"MainForm.Designer.cs must not contain token '{token}'.");
            }
        }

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
                session.Mutate(c => c.classLevels[0] = "Binder");
                session.Recalculate();
                form.RefreshEffects();
                Application.DoEvents();

                var pactTab = tabMain.TabPages.OfType<PactMagicTabPage>().FirstOrDefault();
                Assert.IsNotNull(pactTab, "Tab should be injected after gaining Binder level.");
                Assert.AreEqual(1, tabMain.TabPages.IndexOf(pactTab));

                // Change class away from Binder
                session.Mutate(c => c.classLevels[0] = "Fighter");
                session.Recalculate();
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

        // Source: Tome of Battle, pp. 9, 10, 22
        [TestMethod]
        public void MainForm_TimelineCombatLifecycle_SynchronizesSublimeWayTabPage() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key1 = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 4, "Leading the Attack");
            session.Recalculate();

            for (int i = 0; i < 5; i++) {
                engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");
            }

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var maneuversTab = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Maneuvers");
                var page = maneuversTab.Controls.OfType<SublimeWayTabPage>().First();

                Assert.IsFalse(page.IsInCombat);
                Assert.AreEqual(5, page.ReadiedCards.Count);

                // Select timeline host tab and click "Enter combat" -> StartCombat()
                if (form.timelinePanel.Parent is TabPage hostTab) {
                    tabMain.SelectedTab = hostTab;
                    Application.DoEvents();
                }

                var btnCombat = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                btnCombat.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(page.IsInCombat);
                Assert.AreEqual(2, page.AvailableCards.Count);
                Assert.AreEqual(3, page.WithheldCards.Count);

                // Click "Next Round" -> Advance(1) grants 1 more Crusader maneuver
                var btnNextRound = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Next Round");
                btnNextRound.PerformClick();
                Application.DoEvents();

                Assert.AreEqual(3, page.AvailableCards.Count);
                Assert.AreEqual(2, page.WithheldCards.Count);

                // Click "End combat" -> EndCombat() resets to Readied / Known out of combat
                btnCombat.PerformClick();
                Application.DoEvents();

                Assert.IsFalse(page.IsInCombat);
                Assert.AreEqual(5, page.ReadiedCards.Count);
                Assert.AreEqual(0, page.AvailableCards.Count);
            }
        }

        [TestMethod]
        public void MainForm_ManeuversTabTimelineControls_StayInSyncWithStatsTab() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key1 = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 2, "Charging Minotaur");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 3, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", key1, 4, "Leading the Attack");
            session.Recalculate();

            for (int i = 0; i < 5; i++) {
                engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");
            }

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var tabMain = GetTabControl(form);
                var maneuversTab = tabMain.TabPages.Cast<TabPage>().First(t => t.Text == "Maneuvers");
                var page = maneuversTab.Controls.OfType<SublimeWayTabPage>().First();

                tabMain.SelectedTab = maneuversTab;
                Application.DoEvents();

                var maneuversCombatBtn = page.TimelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");
                var statsCombatBtn = form.timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat");

                maneuversCombatBtn.PerformClick();
                Application.DoEvents();

                Assert.IsTrue(page.IsInCombat);
                Assert.AreEqual(2, page.AvailableCards.Count);
                Assert.AreEqual(3, page.WithheldCards.Count);
                Assert.AreEqual("Leave combat", statsCombatBtn.Text);
                Assert.AreEqual("Round 0 of combat", form.timelinePanel.Controls.OfType<LinkLabel>().First().Text);

                var maneuversNextRoundBtn = page.TimelinePanel.Controls.OfType<Button>().First(b => b.Text == "Next Round");
                maneuversNextRoundBtn.PerformClick();
                Application.DoEvents();

                Assert.AreEqual(3, page.AvailableCards.Count);
                Assert.AreEqual(2, page.WithheldCards.Count);
                Assert.AreEqual("Round 1 of combat", form.timelinePanel.Controls.OfType<LinkLabel>().First().Text);

                maneuversCombatBtn.PerformClick();
                Application.DoEvents();

                Assert.IsFalse(page.IsInCombat);
                Assert.AreEqual(5, page.ReadiedCards.Count);
                Assert.AreEqual("Enter combat", statsCombatBtn.Text);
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
            public Control? CreateDedicatedTab(ISubsystemUIHost host) => _tab;
            public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) => null!;
        }

        private static TabControl GetTabControl(MainForm form) {
            var field = typeof(MainForm).GetField("tabMain", BindingFlags.NonPublic | BindingFlags.Instance);
            return (TabControl)field.GetValue(form);
        }
    }
}
