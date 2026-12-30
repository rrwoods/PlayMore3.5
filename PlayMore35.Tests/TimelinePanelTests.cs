using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class TimelinePanelTests {
        private static readonly GameRulesCatalog SharedCatalog = new GameRulesCatalog();

        private static CharacterSession CreateSessionAtTime(DateTime roundZero, long currentRound = 0, bool combat = false, long encounterStartRound = 0) {
            var timeline = new Timeline();
            timeline.SetCampaignTime(roundZero);
            if (combat) {
                if (encounterStartRound > 0) {
                    timeline.Advance(encounterStartRound);
                }
                timeline.StartCombat();
                if (currentRound > encounterStartRound) {
                    timeline.Advance(currentRound - encounterStartRound);
                }
            } else if (currentRound > 0) {
                timeline.Advance(currentRound);
            }
            var character = new Character { Timeline = timeline };
            return new CharacterSession(character, SharedCatalog);
        }

        private static Panel CreateOffscreenHost(Control child) {
            var host = new Panel {
                Size = new Size(600, 120)
            };
            host.Controls.Add(child);
            return host;
        }

        // Source: Rules Compendium, p. 70
        [TestMethod]
        public void TimelineCoordinator_ToggleCombat_TransitionsCombatAndNotifiesCallbacks() {
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            int effectsChangedCount = 0;
            int timelineChangedCount = 0;
            var coordinator = new TimelineCoordinator((_, _, _) => null);
            coordinator.BindSession(
                session,
                onEffectsChanged: () => effectsChangedCount++,
                onTimelineChanged: () => timelineChangedCount++);

            coordinator.ToggleCombat();

            Assert.IsTrue(session.Timeline.Combat);
            Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.AreEqual(1, effectsChangedCount);
            Assert.AreEqual(1, timelineChangedCount);

            coordinator.ToggleCombat();

            Assert.IsFalse(session.Timeline.Combat);
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.AreEqual(2, effectsChangedCount);
            Assert.AreEqual(2, timelineChangedCount);
        }

        // Source: Rules Compendium, p. 70
        [TestMethod]
        public void TimelineCoordinator_ToggleTurn_TransitionsTurnAndNotifiesCallbacks() {
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            int effectsChangedCount = 0;
            int timelineChangedCount = 0;
            var coordinator = new TimelineCoordinator((_, _, _) => null);
            coordinator.BindSession(
                session,
                onEffectsChanged: () => effectsChangedCount++,
                onTimelineChanged: () => timelineChangedCount++);

            coordinator.ToggleCombat();
            coordinator.ToggleTurn();

            Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.IsTrue(session.Timeline.IsInTurn);
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.AreEqual(2, effectsChangedCount);
            Assert.AreEqual(2, timelineChangedCount);

            coordinator.ToggleTurn();

            Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.AreEqual(3, timelineChangedCount);
        }

        [TestMethod]
        public void TimelineCoordinator_RequestAdvance_PromptsInAdvanceModeAndAdvancesTime() {
            var initialTime = new DateTime(612, 5, 14, 20, 15, 0);
            var targetTime = new DateTime(612, 5, 15, 8, 0, 0);
            var timeline = new Timeline();
            timeline.SetCampaignTime(initialTime);
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            var dayAbility = new Effect("Daily Test");
            dayAbility.Text.Add(new Text {
                Category = Constants.ACTIONS,
                Description = "Daily.",
                Resource = new ActionResource(new Newtonsoft.Json.Linq.JObject { ["recharge"] = "1 day", ["uses"] = 3 })
            });
            catalog.ExternalEffectsMap["Daily Test"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject { ["effect"] = dayAbility.ToJson() });
            var character = new Character { Timeline = timeline };
            character.externalEffects.Add("Daily Test");
            var session = new CharacterSession(character, catalog);
            session.SetParameter("Daily Test used", 1);

            PickTimeMode? capturedMode = null;
            DateTime capturedInitial = default;
            DateTime capturedMin = default;
            int effectsRefreshCount = 0;
            int campaignChangedCount = 0;
            int timelineChangedCount = 0;

            var coordinator = new TimelineCoordinator((mode, cur, min) => {
                capturedMode = mode;
                capturedInitial = cur;
                capturedMin = min;
                return targetTime;
            });
            coordinator.BindSession(
                session,
                onEffectsChanged: () => effectsRefreshCount++,
                onCampaignTimeChanged: () => campaignChangedCount++,
                onTimelineChanged: () => timelineChangedCount++);

            coordinator.RequestAdvance();

            Assert.AreEqual(PickTimeMode.AdvanceTimeline, capturedMode);
            Assert.AreEqual(initialTime, capturedInitial);
            Assert.AreEqual(initialTime, capturedMin);
            Assert.AreEqual(targetTime, session.Timeline.CurrentTime);
            Assert.IsTrue(session.Timeline.CurrentRound > 0);
            Assert.AreEqual(1, effectsRefreshCount);
            Assert.AreEqual(0, campaignChangedCount);
            Assert.AreEqual(1, timelineChangedCount);
        }

        [TestMethod]
        public void TimelineCoordinator_RequestCampaignTimeAdjust_OutOfCombatRebasesRoundZeroAndSkipsInCombat() {
            var initialRoundZero = new DateTime(2026, 10, 6, 20, 11, 0);
            var session = CreateSessionAtTime(initialRoundZero, currentRound: 10);
            var chosenCampaignTime = new DateTime(612, 5, 14, 20, 15, 0);

            PickTimeMode? capturedMode = null;
            DateTime capturedInitial = default;
            DateTime capturedMin = default;
            int promptCalls = 0;
            int effectsRefreshCount = 0;
            int campaignChangedCount = 0;
            int timelineChangedCount = 0;

            var coordinator = new TimelineCoordinator((mode, cur, min) => {
                promptCalls++;
                capturedMode = mode;
                capturedInitial = cur;
                capturedMin = min;
                return chosenCampaignTime;
            });
            coordinator.BindSession(
                session,
                onEffectsChanged: () => effectsRefreshCount++,
                onCampaignTimeChanged: () => campaignChangedCount++,
                onTimelineChanged: () => timelineChangedCount++);

            coordinator.RequestCampaignTimeAdjust();

            Assert.AreEqual(1, promptCalls);
            Assert.AreEqual(PickTimeMode.AdjustCampaignSetting, capturedMode);
            Assert.AreEqual(new DateTime(2026, 10, 6, 20, 12, 0), capturedInitial);
            Assert.AreEqual(new DateTime(10 * Timeline.TicksPerRound), capturedMin);
            Assert.AreEqual(10L, session.Timeline.CurrentRound);
            Assert.AreEqual(chosenCampaignTime, session.Timeline.CurrentTime);
            Assert.AreEqual(new DateTime(612, 5, 14, 20, 14, 0), session.Timeline.RoundZero);
            Assert.AreEqual(0, effectsRefreshCount);
            Assert.AreEqual(1, campaignChangedCount);
            Assert.AreEqual(1, timelineChangedCount);

            // In combat: must not prompt or adjust campaign time
            coordinator.ToggleCombat();
            coordinator.RequestCampaignTimeAdjust();
            Assert.AreEqual(1, promptCalls);
        }

        [TestMethod]
        public void TimelinePanel_OutOfCombatInPre1000Year_FormatsUnpaddedYearWithWeekdayAndClickableLink() {
            // 0612-05-14 is Thursday in proleptic Gregorian
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            var panel = new TimelinePanel((_, _, _) => null);
            panel.Initialize(session);

            using (var host = CreateOffscreenHost(panel)) {
                var link = GetDescendants<LinkLabel>(panel).Single();
                var btnAdvance = GetDescendants<Button>(panel).Single(b => b.Text == "Advance to...");
                var btnTurn = GetDescendants<Button>(panel).Single(b => b.Text == "Begin Turn");
                var btnCombat = GetDescendants<Button>(panel).Single(b => b.Text == "Enter combat");

                Assert.AreEqual("Thursday, May 14, 612, 8:15:00 PM", link.Text);
                Assert.AreEqual(LinkBehavior.HoverUnderline, link.LinkBehavior);
                Assert.AreEqual(link.Text.Length, link.LinkArea.Length);
                Assert.IsTrue(btnAdvance.Visible);
                Assert.IsFalse(btnTurn.Visible);
                Assert.IsNotNull(btnCombat);
            }
        }

        [TestMethod]
        public void TimelinePanel_InCombat_DisplaysRoundCountAsPlainUnclickableText() {
            bool promptCalled = false;
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0), currentRound: 12, combat: true, encounterStartRound: 5);
            var panel = new TimelinePanel((_, _, _) => {
                promptCalled = true;
                return new DateTime(612, 5, 15, 0, 0, 0);
            });
            panel.Initialize(session);

            using (var host = CreateOffscreenHost(panel)) {
                var link = GetDescendants<LinkLabel>(panel).Single();
                var btnAdvance = GetDescendants<Button>(panel).Single(b => b.Text == "Advance to...");
                var btnTurn = GetDescendants<Button>(panel).Single(b => b.Text == "Begin Turn");

                Assert.AreEqual("Round 7 of combat", link.Text);
                Assert.AreEqual(0, link.LinkArea.Length, "Combat round readout must have no clickable link region.");
                Assert.AreEqual(LinkBehavior.NeverUnderline, link.LinkBehavior);
                Assert.IsFalse(btnAdvance.Visible);
                Assert.IsTrue(btnTurn.Visible);

                ((IButtonControl)link).PerformClick();
                Assert.IsFalse(promptCalled, "Clicking combat readout must not open PickTime.");
            }
        }

        [TestMethod]
        public void TimelinePanel_AdvanceButton_InvokesAdvanceModeAndAdvancesElapsedRounds() {
            var initialTime = new DateTime(612, 5, 14, 20, 15, 0);
            var targetTime = new DateTime(612, 5, 15, 8, 0, 0); // Next morning -> triggers daily reset
            var timeline = new Timeline();
            timeline.SetCampaignTime(initialTime);
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            var dayAbility = new Effect("Daily Test");
            dayAbility.Text.Add(new Text {
                Category = Constants.ACTIONS,
                Description = "Daily.",
                Resource = new Newtonsoft.Json.Linq.JObject { ["recharge"] = "1 day", ["uses"] = 3 } is var rj
                    ? new ActionResource(rj)
                    : null
            });
            catalog.ExternalEffectsMap["Daily Test"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject { ["effect"] = dayAbility.ToJson() });
            var character = new Character { Timeline = timeline };
            character.externalEffects.Add("Daily Test");
            var session = new CharacterSession(character, catalog);
            session.SetParameter("Daily Test used", 1);

            PickTimeMode? capturedMode = null;
            DateTime capturedInitial = default;
            DateTime capturedMin = default;
            int effectsRefreshCount = 0;
            int campaignChangedCount = 0;

            var panel = new TimelinePanel((mode, cur, min) => {
                capturedMode = mode;
                capturedInitial = cur;
                capturedMin = min;
                return targetTime;
            });
            panel.Initialize(session, () => effectsRefreshCount++, () => campaignChangedCount++);

            using (var host = CreateOffscreenHost(panel)) {
                var btnAdvance = GetDescendants<Button>(panel).Single(b => b.Text == "Advance to...");
                btnAdvance.PerformClick();

                Assert.AreEqual(PickTimeMode.AdvanceTimeline, capturedMode);
                Assert.AreEqual(initialTime, capturedInitial);
                Assert.AreEqual(initialTime, capturedMin);
                Assert.AreEqual(targetTime, session.Timeline.CurrentTime);
                Assert.IsTrue(session.Timeline.CurrentRound > 0, "AdvanceTo must advance CurrentRound.");
                Assert.AreEqual(1, effectsRefreshCount);
                Assert.AreEqual(0, campaignChangedCount);

                var link = GetDescendants<LinkLabel>(panel).Single();
                Assert.AreEqual("Friday, May 15, 612, 8:00:00 AM", link.Text);
            }
        }

        [TestMethod]
        public void TimelinePanel_LinkClickOutOfCombat_InvokesCampaignAdjustmentModeAndRebasesRoundZero() {
            // Character is already 10 rounds (60 seconds) into the campaign
            var initialRoundZero = new DateTime(2026, 10, 6, 20, 11, 0);
            var session = CreateSessionAtTime(initialRoundZero, currentRound: 10);
            var chosenCampaignTime = new DateTime(612, 5, 14, 20, 15, 0);

            PickTimeMode? capturedMode = null;
            DateTime capturedInitial = default;
            DateTime capturedMin = default;
            int effectsRefreshCount = 0;
            int campaignChangedCount = 0;

            var panel = new TimelinePanel((mode, cur, min) => {
                capturedMode = mode;
                capturedInitial = cur;
                capturedMin = min;
                return chosenCampaignTime;
            });
            panel.Initialize(session, () => effectsRefreshCount++, () => campaignChangedCount++);

            using (var host = CreateOffscreenHost(panel)) {
                var link = GetDescendants<LinkLabel>(panel).Single();
                ((IButtonControl)link).PerformClick();

                Assert.AreEqual(PickTimeMode.AdjustCampaignSetting, capturedMode);
                Assert.AreEqual(new DateTime(2026, 10, 6, 20, 12, 0), capturedInitial);
                Assert.AreEqual(new DateTime(10 * Timeline.TicksPerRound), capturedMin);

                Assert.AreEqual(10L, session.Timeline.CurrentRound, "Campaign adjustment must not change CurrentRound.");
                Assert.AreEqual(chosenCampaignTime, session.Timeline.CurrentTime);
                Assert.AreEqual(new DateTime(612, 5, 14, 20, 14, 0), session.Timeline.RoundZero);
                Assert.AreEqual("Thursday, May 14, 612, 8:15:00 PM", link.Text);
                Assert.AreEqual(0, effectsRefreshCount);
                Assert.AreEqual(1, campaignChangedCount);
            }
        }

        [TestMethod]
        public void MainForm_CampaignSettingAdjustmentViaTimelineLink_RefreshesBothXpAndGpLedgerTimestamps() {
            var initialRoundZero = new DateTime(2026, 10, 6, 12, 0, 0);
            var session = CreateSessionAtTime(initialRoundZero, currentRound: 100); // +10 minutes -> 12:10:00
            var targetCampaignTime = new DateTime(612, 5, 14, 20, 15, 0);

            var buildTab = new BuildTabControl();
            buildTab.BindSession(session);
            var invTab = new InventoryTabControl(session, () => { });
            var timelinePanel = new TimelinePanel((mode, cur, min) => targetCampaignTime);
            timelinePanel.Initialize(
                session,
                () => { },
                () => {
                    buildTab.RefreshFromSession();
                    invTab.RefreshMoneyOnly();
                },
                () => { });

            using (var host = new Panel { Size = new Size(1280, 720) }) {
                host.Controls.Add(buildTab);
                host.Controls.Add(invTab);
                host.Controls.Add(timelinePanel);

                var xpOverlay = (PlayMore35.UI.XpOverlayControl)buildTab.Controls.Find("xpOverlayControl", true).Single();
                var ledgerGold = (PlayMore35.UI.TabularLedgerPanel)invTab.Controls.Find("inventoryLedgerGold", true).Single();

                // 1. Log an XP session at CurrentRound = 100 and a GP transaction at CurrentRound = 110
                session.AddXpSession(new XpSessionEntry(500, "Prologue ambush", session.Timeline.CurrentRound, DateTime.Today));
                session.AdvanceTimeline(10);
                session.AddGpTransaction(new GpTransaction(150m, "Starting coin", session.Timeline.CurrentRound, DateTime.Today));
                buildTab.RefreshFromSession();
                invTab.RefreshFromSession();
                xpOverlay.ShowOverlay();

                Assert.AreEqual(100L, session.Character.sessions[0].GameRound);
                Assert.AreEqual(110L, session.Character.transactions[0].GameRound);
                Assert.IsTrue(GetDescendantLabels(xpOverlay).Any(l => l.Text == "2026-10-06 12:10"));
                Assert.AreEqual("2026-10-06 12:11", ledgerGold.ViewModel.Rows[0].GameTimeText);

                // 2. Click the timeline readout link to adjust campaign setting to May 14, 612, 8:15:00 PM
                // CurrentRound = 110 (11 minutes) -> RoundZero becomes 0612-05-14 20:04:00
                // Round 100 (XP) projects to 0612-05-14 20:14, Round 110 (GP) projects to 0612-05-14 20:15
                var link = GetDescendants<LinkLabel>(timelinePanel).Single();
                ((IButtonControl)link).PerformClick();

                Assert.AreEqual("Thursday, May 14, 612, 8:15:00 PM", link.Text);
                Assert.AreEqual(100L, session.Character.sessions[0].GameRound, "Ledger GameRound must remain unadjusted.");
                Assert.AreEqual(110L, session.Character.transactions[0].GameRound, "Ledger GameRound must remain unadjusted.");
                Assert.IsTrue(GetDescendantLabels(xpOverlay).Any(l => l.Text == "0612-05-14 20:14"),
                    "XP overlay must refresh game-time timestamp on campaign setting adjustment.");
                Assert.AreEqual("0612-05-14 20:15", ledgerGold.ViewModel.Rows[0].GameTimeText);
            }
        }

        // Source: Rules Compendium, p. 70
        [TestMethod]
        public void TimelinePanel_CombatTurnLifecycle_TransitionsButtonsReadoutAndFlatFooted() {
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            var panel = new TimelinePanel((_, _, _) => null);
            int effectsRefreshCount = 0;
            int timelineChangedCount = 0;
            panel.Initialize(session, () => effectsRefreshCount++, null, () => timelineChangedCount++);

            using (var host = CreateOffscreenHost(panel)) {
                var link = GetDescendants<LinkLabel>(panel).Single();
                var btnCombat = GetDescendants<Button>(panel).Single(b => b.Text == "Enter combat");
                var btnTurn = GetDescendants<Button>(panel).Single(b => b.Text == "Begin Turn");

                // 1. Enter combat -> Round 0, off-turn, flat-footed, Begin Turn, Before Round 1 (off turn)
                btnCombat.PerformClick();
                Assert.IsTrue(session.Timeline.Combat);
                Assert.IsFalse(session.Timeline.IsInTurn);
                Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));
                Assert.AreEqual("Leave combat", btnCombat.Text);
                Assert.IsTrue(btnTurn.Visible);
                Assert.AreEqual("Begin Turn", btnTurn.Text);
                Assert.AreEqual("Before Round 1 (off turn)", link.Text);
                Assert.AreEqual(1, effectsRefreshCount);
                Assert.AreEqual(1, timelineChangedCount);

                // 2. Begin Turn -> Round 1, in-turn, flat-footed cleared, End Turn, Round 1 of combat
                btnTurn.PerformClick();
                Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
                Assert.IsTrue(session.Timeline.IsInTurn);
                Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
                Assert.AreEqual("End Turn", btnTurn.Text);
                Assert.AreEqual("Round 1 of combat", link.Text);
                Assert.AreEqual(2, effectsRefreshCount);
                Assert.AreEqual(2, timelineChangedCount);

                // 3. End Turn -> still Round 1, off-turn, Begin Turn, Round 1 of combat
                btnTurn.PerformClick();
                Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
                Assert.IsFalse(session.Timeline.IsInTurn);
                Assert.AreEqual("Begin Turn", btnTurn.Text);
                Assert.AreEqual("Round 1 of combat", link.Text);
                Assert.AreEqual(3, timelineChangedCount);

                // 4. Leave combat -> out of combat, off-turn, flat-footed cleared
                session.SetFlag(Constants.FLAT_FOOTED, true);
                btnCombat.PerformClick();
                Assert.IsFalse(session.Timeline.Combat);
                Assert.IsFalse(session.Timeline.IsInTurn);
                Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
                Assert.IsFalse(btnTurn.Visible);
                Assert.AreEqual("Enter combat", btnCombat.Text);
            }
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void TimelinePanel_ActionBadges_ShowInCombat_AndTrackActionCounts() {
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            var panel = new TimelinePanel((_, _, _) => null);
            panel.Initialize(session);

            using (var host = CreateOffscreenHost(panel)) {
                var btnCombat = GetDescendants<Button>(panel).Single(b => b.Text == "Enter combat");
                var btnTurn = GetDescendants<Button>(panel).Single(b => b.Text == "Begin Turn");
                var lblStd = GetDescendants<Label>(panel).Single(l => l.Name == "lblStdAction");
                var lblMove = GetDescendants<Label>(panel).Single(l => l.Name == "lblMoveAction");
                var lblSwift = GetDescendants<Label>(panel).Single(l => l.Name == "lblSwiftAction");

                // Out of combat: hidden
                Assert.IsFalse(lblStd.Visible);
                Assert.IsFalse(lblMove.Visible);
                Assert.IsFalse(lblSwift.Visible);

                // Enter combat (off-turn): visible with full counts
                btnCombat.PerformClick();
                Assert.IsTrue(lblStd.Visible);
                Assert.IsTrue(lblMove.Visible);
                Assert.IsTrue(lblSwift.Visible);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual("Swift: 1", lblSwift.Text);

                // Begin Turn (in-turn)
                btnTurn.PerformClick();

                // Consume std -> Std: 0
                session.ConsumeAction("std");
                panel.RefreshTimeline();
                Assert.AreEqual("Std: 0", lblStd.Text);

                // End Turn -> refreshed to 1/1/1
                btnTurn.PerformClick();
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual("Swift: 1", lblSwift.Text);

                // Consume immediate off-turn -> Swift: 0
                session.ConsumeAction("immediate");
                panel.RefreshTimeline();
                Assert.AreEqual("Swift: 0", lblSwift.Text);

                // Leave combat -> hidden
                btnCombat.PerformClick();
                Assert.IsFalse(lblStd.Visible);
                Assert.IsFalse(lblMove.Visible);
                Assert.IsFalse(lblSwift.Visible);
            }
        }

        [TestMethod]
        public void TimelinePanel_SpeedMove_UpdatesTimelinePanelBadgesAndCharacterTabHighlights() {
            var session = CreateSessionAtTime(new DateTime(2026, 10, 6, 12, 0, 0), currentRound: 0);
            session.StartCombat();
            session.BeginTurn();

            using (var host = new Panel { Size = new System.Drawing.Size(1280, 720) }) {
                var timelinePanel = new TimelinePanel();
                CharacterTabControl? charTab = null;
                void RefreshEffects() {
                    session.ForceHiddenFlagsOff();
                    timelinePanel.RefreshTimeline();
                    charTab?.RefreshFromSession();
                }
                charTab = new CharacterTabControl(session, RefreshEffects);
                timelinePanel.Initialize(session, RefreshEffects, () => { }, () => charTab?.RefreshFromSession());
                host.Controls.Add(timelinePanel);
                host.Controls.Add(charTab);
                RefreshEffects();

                var lblMove = timelinePanel.Controls.Find("lblMoveAction", true).OfType<Label>().Single();
                var lblStd = timelinePanel.Controls.Find("lblStdAction", true).OfType<Label>().Single();
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);

                var speedCard = charTab.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();
                var moveItem = speedCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>()
                    .Single(i => i.Text == "Move");
                moveItem.PerformClick();

                Assert.AreEqual("Move: 0", lblMove.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual(CardActionState.Usable, speedCard.ActionState);

                // Second Move uses standard fallback -> both Move and Std at 0, Speed card unusable
                moveItem.PerformClick();
                Assert.AreEqual("Move: 0", lblMove.Text);
                Assert.AreEqual("Std: 0", lblStd.Text);
                Assert.AreEqual(CardActionState.Unusable, speedCard.ActionState);
            }
        }

        [TestMethod]
        public void TimelinePanel_TurnClick_Round2BeginTurnAndEndTurn_UpdatesTimelineBadgesAndCharacterTabHighlights() {
            var character = new Character { name = "Warrior", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, SharedCatalog);
            session.AddLocation("Carried");
            session.AddItem("Carried", "Longsword", 1);
            var longsword = session.Character.inventory["Carried"].weapons.First();
            session.Equip("Carried", PlayMore35.Items.EquipmentSlot.PrimaryHand, longsword);

            session.StartCombat();
            session.BeginTurn();

            using (var host = new Panel { Size = new System.Drawing.Size(1280, 720) }) {
                var timelinePanel = new TimelinePanel();
                CharacterTabControl? charTab = null;
                void RefreshEffects() {
                    session.ForceHiddenFlagsOff();
                    timelinePanel.RefreshTimeline();
                    charTab?.RefreshFromSession();
                }
                charTab = new CharacterTabControl(session, RefreshEffects);
                timelinePanel.Initialize(session, RefreshEffects, () => { }, () => charTab?.RefreshFromSession());
                host.Controls.Add(timelinePanel);
                host.Controls.Add(charTab);
                RefreshEffects();

                var btnTurn = GetDescendants<Button>(timelinePanel).Single(b => b.Text == "End Turn");
                var lblStd = GetDescendants<Label>(timelinePanel).Single(l => l.Name == "lblStdAction");
                var lblMove = GetDescendants<Label>(timelinePanel).Single(l => l.Name == "lblMoveAction");

                HeroStatCard SpeedCard() => charTab.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();
                AttackCard StdAttackCard() => charTab.Controls.Find("cardAttack", true).OfType<AttackCard>().OrderBy(c => c.Top).First();

                // Round 1, in-turn: usable
                Assert.AreEqual(CardActionState.Usable, SpeedCard().ActionState);
                Assert.AreEqual(CardActionState.Usable, StdAttackCard().ActionState);

                // Consume standard action
                var stdUse = StdAttackCard().ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Attack");
                stdUse.PerformClick();
                Assert.AreEqual(CardActionState.Unusable, StdAttackCard().ActionState);

                // End Turn -> off-turn (RefreshRequirement.None): Speed and AttackCard become Unusable
                timelinePanel.Coordinator.ToggleTurn();
                Assert.AreEqual("Begin Turn", btnTurn.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual(CardActionState.Unusable, SpeedCard().ActionState);
                Assert.AreEqual(CardActionState.Unusable, StdAttackCard().ActionState);

                // Begin Turn (Round 2, no expiring effects -> RefreshRequirement.None): Speed and AttackCard restore to Usable
                timelinePanel.Coordinator.ToggleTurn();
                Assert.AreEqual("End Turn", btnTurn.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual(CardActionState.Usable, SpeedCard().ActionState);
                Assert.AreEqual(CardActionState.Usable, StdAttackCard().ActionState);
            }
        }

        [TestMethod]
        public void TimelinePanel_QuickAdvanceButtons_AdvanceCampaignTimeOutOfCombat() {
            var initialTime = new DateTime(2026, 5, 14, 12, 0, 0);
            var session = CreateSessionAtTime(initialTime);
            var panel = new TimelinePanel((_, _, _) => null);
            panel.Initialize(session);

            using (var host = CreateOffscreenHost(panel)) {
                var btn10m = GetDescendants<Button>(panel).Single(b => b.Name == "btnQuick10m");
                var btn1h = GetDescendants<Button>(panel).Single(b => b.Name == "btnQuick1h");
                var btn8h = GetDescendants<Button>(panel).Single(b => b.Name == "btnQuick8h");

                btn10m.PerformClick();
                Assert.AreEqual(initialTime.AddMinutes(10), session.Timeline.CurrentTime);

                btn1h.PerformClick();
                Assert.AreEqual(initialTime.AddMinutes(70), session.Timeline.CurrentTime);

                btn8h.PerformClick();
                Assert.AreEqual(initialTime.AddMinutes(550), session.Timeline.CurrentTime);
            }
        }

        [TestMethod]
        public void TimelinePanel_TrackActionCostsToggle_HidesBadgesAndDisablesActionEconomyEnforcement() {
            var session = CreateSessionAtTime(new DateTime(2026, 10, 6, 12, 0, 0));
            session.StartCombat();
            session.BeginTurn();

            using (var host = new Panel { Size = new Size(1280, 720) }) {
                var timelinePanel = new TimelinePanel((_, _, _) => null);
                CharacterTabControl? charTab = null;
                void RefreshEffects() {
                    timelinePanel.RefreshTimeline();
                    charTab?.RefreshFromSession();
                }
                charTab = new CharacterTabControl(session, RefreshEffects);
                timelinePanel.Initialize(session, RefreshEffects, () => { }, () => charTab?.RefreshFromSession());
                host.Controls.Add(timelinePanel);
                host.Controls.Add(charTab);
                RefreshEffects();

                var chkToggle = GetDescendants<CheckBox>(timelinePanel).Single(c => c.Name == "chkTrackActionCosts");
                var lblStd = GetDescendants<Label>(timelinePanel).Single(l => l.Name == "lblStdAction");
                var lblUntracked = GetDescendants<Label>(timelinePanel).Single(l => l.Name == "lblUntrackedHint");
                var speedCard = charTab.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();

                Assert.IsTrue(session.Timeline.TrackActionCosts);
                Assert.IsTrue(chkToggle.Checked);
                Assert.IsTrue(lblStd.Visible);
                Assert.IsFalse(lblUntracked.Visible);
                Assert.AreEqual(CardActionState.Usable, speedCard.ActionState);

                // Toggle OFF: badges hide, cards become NonAction, action consumption is bypassed
                chkToggle.Checked = false;
                Assert.IsFalse(session.Timeline.TrackActionCosts);
                Assert.IsFalse(lblStd.Visible);
                Assert.IsTrue(lblUntracked.Visible);
                Assert.AreEqual(CardActionState.NonAction, speedCard.ActionState);
                Assert.IsTrue(session.CanPayActionCost("std"));
                Assert.IsFalse(session.ConsumeAction("std"));
                Assert.AreEqual(1, session.Timeline.StandardActions);

                // Toggle back ON: badges reappear and action tracking resumes
                chkToggle.Checked = true;
                Assert.IsTrue(session.Timeline.TrackActionCosts);
                Assert.IsTrue(lblStd.Visible);
                Assert.IsFalse(lblUntracked.Visible);
                Assert.AreEqual(CardActionState.Usable, speedCard.ActionState);
            }
        }

        private static System.Collections.Generic.IEnumerable<T> GetDescendants<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T match) yield return match;
                foreach (var nested in GetDescendants<T>(child)) yield return nested;
            }
        }

        private static System.Collections.Generic.IEnumerable<Label> GetDescendantLabels(Control root) => GetDescendants<Label>(root);
    }
}
