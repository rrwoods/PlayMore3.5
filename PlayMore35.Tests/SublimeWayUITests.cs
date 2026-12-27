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
                Assert.IsTrue(timelinePanel.Controls.OfType<Button>().Any(b => b.Text == "Begin Turn" && b.Visible));
                Assert.IsTrue(timelinePanel.Controls.OfType<LinkLabel>().Any(l => l.Text == "Before Round 1 (off turn)"));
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

        // Source: Tome of Battle, pp. 38-39; Rules Compendium, p. 7
        [TestMethod]
        public void ManeuverCardControl_ThreeStateActionVisuals_AppliesForestUsableAndInkFaintUnusable() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));

            var steelWind = def.Elements["Steel Wind"];           // standard -> STD
            var shadowStride = def.Elements["Shadow Stride"];     // move -> MOVE
            var timeStandsStill = def.Elements["Time Stands Still"]; // full-round -> FULL
            var suddenLeap = def.Elements["Sudden Leap"];         // swift -> SWIFT
            var moment = def.Elements["Moment of Perfect Mind"];  // immediate -> IMM

            using (var card = new ManeuverCardControl(steelWind)) {
                // Default Neutral state
                Assert.AreEqual(ManeuverCardActionState.Neutral, card.ActionState);
                Assert.AreEqual(Color.White, card.BackColor);
                Assert.IsFalse(card.HasLeftAccentRail);
                Assert.IsFalse(card.ShowActionPill);

                // Usable state: ForestBg tint + ForestBorder left rail + action pill
                card.ActionState = ManeuverCardActionState.Usable;
                Assert.AreEqual(BuildTabPalette.ForestBg, card.BackColor);
                Assert.IsTrue(card.HasLeftAccentRail);
                Assert.AreEqual(BuildTabPalette.ForestBorder, card.LeftAccentRailColor);
                Assert.IsTrue(card.ShowActionPill);
                Assert.AreEqual("STD", card.ActionPillText);
                Assert.AreEqual(BuildTabPalette.Forest, card.EffectiveActionPillForeColor);

                // Unusable state: InkFaint dimmed styling + muted pill + no left rail
                card.ActionState = ManeuverCardActionState.Unusable;
                Assert.AreEqual(BuildTabPalette.BgTint, card.BackColor);
                Assert.IsFalse(card.HasLeftAccentRail);
                Assert.IsTrue(card.ShowActionPill);
                Assert.AreEqual("STD", card.ActionPillText);
                Assert.AreEqual(BuildTabPalette.InkFaint, card.EffectiveTitleForeColor);
                Assert.AreEqual(BuildTabPalette.InkFaint, card.EffectiveActionPillForeColor);
            }

            using (var moveCard = new ManeuverCardControl(shadowStride) { ActionState = ManeuverCardActionState.Usable })
            using (var fullCard = new ManeuverCardControl(timeStandsStill) { ActionState = ManeuverCardActionState.Usable })
            using (var swiftCard = new ManeuverCardControl(suddenLeap) { ActionState = ManeuverCardActionState.Usable })
            using (var immCard = new ManeuverCardControl(moment) { ActionState = ManeuverCardActionState.Usable }) {
                Assert.AreEqual("MOVE", moveCard.ActionPillText);
                Assert.AreEqual("FULL", fullCard.ActionPillText);
                Assert.AreEqual("SWIFT", swiftCard.ActionPillText);
                Assert.AreEqual("IMM", immCard.ActionPillText);
            }
        }

        // Source: Tome of Battle, pp. 38-39; Rules Compendium, pp. 7, 70
        [TestMethod]
        public void SublimeWayTabPage_InCombat_AppliesThreeStateVisuals_ConsumesActions_AndKeepsInitiateClickable() {
            var session = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 0, "Steel Wind");             // standard
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 1, "Sudden Leap");            // swift
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 2, "Moment of Perfect Mind"); // immediate
            for (int i = 0; i < 3; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Warblade"));
            }

            var host = new FakeSubsystemUIHost(session);
            using (var form = new Form { Size = new Size(1260, 800), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) })
            using (var tab = new SublimeWayTabPage(host) { Dock = DockStyle.Fill }) {
                host.AttachedTab = tab;
                form.Controls.Add(tab);
                form.Show();
                tab.RefreshTab();
                Application.DoEvents();

                ManeuverCardControl FindCard(string name) =>
                    FindDescendants<ManeuverCardControl>(tab).Single(c => c.TitleText == name);

                // Out of combat -> Neutral
                Assert.AreEqual(ManeuverCardActionState.Neutral, FindCard("Steel Wind").ActionState);

                // Enter combat -> off-turn + flat-footed -> all Available cards Unusable, but Initiate remains enabled
                var timelinePanel = FindDescendants<TimelinePanel>(tab).First();
                timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Enter combat").PerformClick();
                Application.DoEvents();

                Assert.AreEqual(ManeuverCardActionState.Unusable, FindCard("Steel Wind").ActionState);
                Assert.AreEqual(ManeuverCardActionState.Unusable, FindCard("Moment of Perfect Mind").ActionState);
                Assert.IsTrue(FindCard("Steel Wind").ActionButtonEnabled);
                Assert.AreEqual("Initiate", FindCard("Steel Wind").ActionButtonText);

                // Begin Turn -> clears flat-footed, enters turn -> all Available cards Usable
                timelinePanel.Controls.OfType<Button>().First(b => b.Text == "Begin Turn").PerformClick();
                Application.DoEvents();

                Assert.AreEqual(ManeuverCardActionState.Usable, FindCard("Steel Wind").ActionState);
                Assert.AreEqual(ManeuverCardActionState.Usable, FindCard("Sudden Leap").ActionState);
                Assert.AreEqual(ManeuverCardActionState.Usable, FindCard("Moment of Perfect Mind").ActionState);

                // Initiate Steel Wind (standard) -> expended (Unusable), Std badge becomes 0
                FindCard("Steel Wind").PerformActionClick();
                Application.DoEvents();

                Assert.AreEqual(0, session.Timeline.StandardActions);
                Assert.IsTrue(timelinePanel.Controls.OfType<Label>().Any(l => l.Text == "Std: 0" && l.ForeColor == BuildTabPalette.InkFaint));
                Assert.AreEqual(ManeuverCardActionState.Unusable, FindCard("Steel Wind").ActionState);
                Assert.AreEqual("Expended", FindCard("Steel Wind").ActionButtonText);
                Assert.AreEqual(ManeuverCardActionState.Usable, FindCard("Sudden Leap").ActionState);

                // End Turn (off-turn, not flat-footed) -> Moment of Perfect Mind (immediate) is Usable, Sudden Leap (swift) is Unusable
                timelinePanel.Controls.OfType<Button>().First(b => b.Text == "End Turn").PerformClick();
                Application.DoEvents();

                Assert.AreEqual(ManeuverCardActionState.Unusable, FindCard("Sudden Leap").ActionState);
                Assert.AreEqual(ManeuverCardActionState.Usable, FindCard("Moment of Perfect Mind").ActionState);

                // Non-locking: clicking Initiate on Unusable Sudden Leap still initiates & expends it
                Assert.IsTrue(FindCard("Sudden Leap").ActionButtonEnabled);
                FindCard("Sudden Leap").PerformActionClick();
                Application.DoEvents();

                Assert.AreEqual("Expended", FindCard("Sudden Leap").ActionButtonText);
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
