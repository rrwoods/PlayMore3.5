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

        private static Form CreateOffscreenHost(Control child) {
            var host = new Form {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2000, -2000),
                ShowInTaskbar = false,
                Size = new Size(600, 120)
            };
            host.Controls.Add(child);
            host.Show();
            Application.DoEvents();
            return host;
        }

        [TestMethod]
        public void TimelinePanel_OutOfCombatInPre1000Year_FormatsUnpaddedYearWithWeekdayAndClickableLink() {
            // 0612-05-14 is Thursday in proleptic Gregorian
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            var panel = new TimelinePanel((_, _, _) => null);
            panel.Initialize(session);

            using (var host = CreateOffscreenHost(panel)) {
                var link = panel.Controls.OfType<LinkLabel>().Single();
                var btnAdvance = panel.Controls.OfType<Button>().Single(b => b.Text == "Advance to...");
                var btnTurn = panel.Controls.OfType<Button>().Single(b => b.Text == "Begin Turn");
                var btnCombat = panel.Controls.OfType<Button>().Single(b => b.Text == "Enter combat");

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
                var link = panel.Controls.OfType<LinkLabel>().Single();
                var btnAdvance = panel.Controls.OfType<Button>().Single(b => b.Text == "Advance to...");
                var btnTurn = panel.Controls.OfType<Button>().Single(b => b.Text == "Begin Turn");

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
                var btnAdvance = panel.Controls.OfType<Button>().Single(b => b.Text == "Advance to...");
                btnAdvance.PerformClick();

                Assert.AreEqual(PickTimeMode.AdvanceTimeline, capturedMode);
                Assert.AreEqual(initialTime, capturedInitial);
                Assert.AreEqual(initialTime, capturedMin);
                Assert.AreEqual(targetTime, session.Timeline.CurrentTime);
                Assert.IsTrue(session.Timeline.CurrentRound > 0, "AdvanceTo must advance CurrentRound.");
                Assert.AreEqual(1, effectsRefreshCount);
                Assert.AreEqual(0, campaignChangedCount);

                var link = panel.Controls.OfType<LinkLabel>().Single();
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
                var link = panel.Controls.OfType<LinkLabel>().Single();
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

            using (var form = new MainForm(session)) {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-2000, -2000);
                form.ShowInTaskbar = false;

                var statsParent = form.timelinePanel.Parent;
                var panelLocation = form.timelinePanel.Location;
                var panelAnchor = form.timelinePanel.Anchor;
                var panelSize = form.timelinePanel.Size;
                statsParent.Controls.Remove(form.timelinePanel);
                form.timelinePanel.Dispose();
                form.timelinePanel = new TimelinePanel((mode, cur, min) => targetCampaignTime) {
                    Location = panelLocation,
                    Anchor = panelAnchor,
                    Size = panelSize,
                    Name = "timelinePanel"
                };
                statsParent.Controls.Add(form.timelinePanel);

                form.Show();
                Application.DoEvents();

                var tabMain = (TabControl)form.Controls.Find("tabMain", true).Single();
                var pagBuild = tabMain.TabPages.Cast<TabPage>().Single(t => t.Name == "pagBuild");
                var pagInventory = tabMain.TabPages.Cast<TabPage>().Single(t => t.Name == "pagInventory");
                var pagCharacter = tabMain.TabPages.Cast<TabPage>().Single(t => t.Name == "pagCharacter");

                var xpOverlay = (PlayMore35.UI.XpOverlayControl)form.Controls.Find("xpOverlayControl", true).Single();
                var ledgerGold = (PlayMore35.UI.TabularLedgerPanel)form.Controls.Find("inventoryLedgerGold", true).Single();

                // 1. Log an XP session at CurrentRound = 100 on the Build tab
                tabMain.SelectedTab = pagBuild;
                Application.DoEvents();
                xpOverlay.ShowOverlay();
                var txtSessionDesc = (TextBox)xpOverlay.Controls.Find("txtDescription", true).Single();
                var txtSessionXp = (TextBox)xpOverlay.Controls.Find("txtXp", true).Single();
                var btnAddSession = (Button)xpOverlay.Controls.Find("btnAddXp", true).Single();
                txtSessionDesc.Text = "Prologue ambush";
                txtSessionXp.Text = "500";
                btnAddSession.PerformClick();

                // 2. Advance 10 rounds (+1 minute -> 12:11:00) and log a GP transaction on the Equipment tab
                session.AdvanceTimeline(10);
                tabMain.SelectedTab = pagInventory;
                Application.DoEvents();
                var txtTransactionDesc = (TextBox)form.Controls.Find("txtMoneyDesc", true).Single();
                var txtTransactionGp = (TextBox)form.Controls.Find("txtMoneyAmt", true).Single();
                var btnAddTransaction = (Button)form.Controls.Find("btnMoneyAdd", true).Single();
                txtTransactionDesc.Text = "Starting coin";
                txtTransactionGp.Text = "150";
                btnAddTransaction.PerformClick();

                Assert.AreEqual(100L, session.Character.sessions[0].GameRound);
                Assert.AreEqual(110L, session.Character.transactions[0].GameRound);
                Assert.IsTrue(GetDescendantLabels(xpOverlay).Any(l => l.Text == "2026-10-06 12:10"));
                Assert.AreEqual("2026-10-06 12:11", ledgerGold.ViewModel.Rows[0].GameTimeText);

                // 3. Switch to Character tab and click the timeline readout link to adjust campaign setting to May 14, 612, 8:15:00 PM
                // CurrentRound = 110 (11 minutes) -> RoundZero becomes 0612-05-14 20:04:00
                // Round 100 (XP) projects to 0612-05-14 20:14, Round 110 (GP) projects to 0612-05-14 20:15
                tabMain.SelectedTab = pagCharacter;
                Application.DoEvents();

                var link = form.timelinePanel.Controls.OfType<LinkLabel>().Single();
                ((IButtonControl)link).PerformClick();
                Application.DoEvents();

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
                var link = panel.Controls.OfType<LinkLabel>().Single();
                var btnCombat = panel.Controls.OfType<Button>().Single(b => b.Text == "Enter combat");
                var btnTurn = panel.Controls.OfType<Button>().Single(b => b.Text == "Begin Turn");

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
        public void TimelinePanel_ActionBadges_ShowInCombat_AndDimZeroAndOffTurnStates() {
            var session = CreateSessionAtTime(new DateTime(612, 5, 14, 20, 15, 0));
            var panel = new TimelinePanel((_, _, _) => null);
            panel.Initialize(session);

            using (var host = CreateOffscreenHost(panel)) {
                var btnCombat = panel.Controls.OfType<Button>().Single(b => b.Text == "Enter combat");
                var btnTurn = panel.Controls.OfType<Button>().Single(b => b.Text == "Begin Turn");
                var lblStd = panel.Controls.OfType<Label>().Single(l => l.Name == "lblStdAction");
                var lblMove = panel.Controls.OfType<Label>().Single(l => l.Name == "lblMoveAction");
                var lblSwift = panel.Controls.OfType<Label>().Single(l => l.Name == "lblSwiftAction");

                // Out of combat: hidden
                Assert.IsFalse(lblStd.Visible);
                Assert.IsFalse(lblMove.Visible);
                Assert.IsFalse(lblSwift.Visible);

                // Enter combat (off-turn): visible, Std & Move dimmed, Swift active
                btnCombat.PerformClick();
                Assert.IsTrue(lblStd.Visible);
                Assert.IsTrue(lblMove.Visible);
                Assert.IsTrue(lblSwift.Visible);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual("Swift: 1", lblSwift.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblStd.ForeColor);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblMove.ForeColor);
                Assert.AreNotEqual(BuildTabPalette.InkFaint, lblSwift.ForeColor);

                // Begin Turn (in-turn): all active
                btnTurn.PerformClick();
                Assert.AreNotEqual(BuildTabPalette.InkFaint, lblStd.ForeColor);
                Assert.AreNotEqual(BuildTabPalette.InkFaint, lblMove.ForeColor);
                Assert.AreNotEqual(BuildTabPalette.InkFaint, lblSwift.ForeColor);

                // Consume std -> Std: 0 dimmed
                session.ConsumeAction("std");
                panel.RefreshTimeline();
                Assert.AreEqual("Std: 0", lblStd.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblStd.ForeColor);
                Assert.AreNotEqual(BuildTabPalette.InkFaint, lblMove.ForeColor);

                // End Turn -> refreshed to 1/1/1, Std & Move dimmed
                btnTurn.PerformClick();
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual("Swift: 1", lblSwift.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblStd.ForeColor);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblMove.ForeColor);
                Assert.AreNotEqual(BuildTabPalette.InkFaint, lblSwift.ForeColor);

                // Consume immediate off-turn -> Swift: 0 dimmed
                session.ConsumeAction("immediate");
                panel.RefreshTimeline();
                Assert.AreEqual("Swift: 0", lblSwift.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblSwift.ForeColor);

                // Leave combat -> hidden
                btnCombat.PerformClick();
                Assert.IsFalse(lblStd.Visible);
                Assert.IsFalse(lblMove.Visible);
                Assert.IsFalse(lblSwift.Visible);
            }
        }

        [TestMethod]
        public void MainForm_SpeedMove_UpdatesTimelinePanelBadgesAndCharacterTabHighlights() {
            var session = CreateSessionAtTime(new DateTime(2026, 10, 6, 12, 0, 0), currentRound: 0);
            session.StartCombat();
            session.BeginTurn();

            using (var form = new MainForm(session)) {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-2000, -2000);
                form.ShowInTaskbar = false;
                form.Show();
                Application.DoEvents();

                var lblMove = form.timelinePanel.Controls.Find("lblMoveAction", true).OfType<Label>().Single();
                var lblStd = form.timelinePanel.Controls.Find("lblStdAction", true).OfType<Label>().Single();
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);

                var speedCard = form.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();
                var moveItem = speedCard.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>()
                    .Single(i => i.Text == "Move");
                moveItem.PerformClick();

                Assert.AreEqual("Move: 0", lblMove.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblMove.ForeColor);
                Assert.AreEqual(CardActionState.Usable, speedCard.ActionState);

                // Second Move uses standard fallback -> both Move and Std at 0, Speed card dimmed
                moveItem.PerformClick();
                Assert.AreEqual("Move: 0", lblMove.Text);
                Assert.AreEqual("Std: 0", lblStd.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblStd.ForeColor);
                Assert.AreEqual(CardActionState.Unusable, speedCard.ActionState);
            }
        }

        [TestMethod]
        public void MainForm_TurnClick_Round2BeginTurnAndEndTurn_UpdatesTimelineBadgesAndCharacterTabHighlights() {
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

            using (var form = new MainForm(session)) {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-2000, -2000);
                form.ShowInTaskbar = false;
                form.Show();
                Application.DoEvents();

                var btnTurn = form.timelinePanel.Controls.OfType<Button>().Single(b => b.Text == "End Turn");
                var lblStd = form.timelinePanel.Controls.OfType<Label>().Single(l => l.Name == "lblStdAction");
                var lblMove = form.timelinePanel.Controls.OfType<Label>().Single(l => l.Name == "lblMoveAction");

                HeroStatCard SpeedCard() => form.Controls.Find("cardSpeed", true).OfType<HeroStatCard>().Single();
                AttackCard StdAttackCard() => form.Controls.Find("cardAttack", true).OfType<AttackCard>().OrderBy(c => c.Top).First();
                CheckBox TotalDefenseBox() => form.Controls.Find("chkFlag_Total defense", true).OfType<CheckBox>().Single();
                FlowLayoutPanel TotalDefenseRow() => form.Controls.Find("rowFlag_Total defense", true).OfType<FlowLayoutPanel>().Single();

                // Round 1, in-turn: usable
                Assert.AreEqual(CardActionState.Usable, SpeedCard().ActionState);
                Assert.AreEqual(CardActionState.Usable, StdAttackCard().ActionState);
                Assert.AreEqual(BuildTabPalette.Forest, TotalDefenseBox().ForeColor);
                Assert.AreEqual(BuildTabPalette.ForestBg, TotalDefenseRow().BackColor);

                // Consume standard action
                var stdUse = StdAttackCard().ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Attack");
                stdUse.PerformClick();
                Assert.AreEqual(CardActionState.Unusable, StdAttackCard().ActionState);
                Assert.AreEqual(BuildTabPalette.InkFaint, TotalDefenseBox().ForeColor);
                Assert.AreEqual(Color.Transparent, TotalDefenseRow().BackColor);

                // End Turn -> off-turn (RefreshRequirement.None): Speed, AttackCard, EffectListView must all dim
                btnTurn.PerformClick();
                Assert.AreEqual("Begin Turn", btnTurn.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblStd.ForeColor);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual(BuildTabPalette.InkFaint, lblMove.ForeColor);
                Assert.AreEqual(CardActionState.Unusable, SpeedCard().ActionState);
                Assert.AreEqual(CardActionState.Unusable, StdAttackCard().ActionState);
                Assert.AreEqual(BuildTabPalette.InkFaint, TotalDefenseBox().ForeColor);
                Assert.AreEqual(Color.Transparent, TotalDefenseRow().BackColor);

                // Begin Turn (Round 2, no expiring effects -> RefreshRequirement.None): highlights must restore
                btnTurn.PerformClick();
                Assert.AreEqual("End Turn", btnTurn.Text);
                Assert.AreEqual("Std: 1", lblStd.Text);
                Assert.AreEqual(BuildTabPalette.Forest, lblStd.ForeColor);
                Assert.AreEqual("Move: 1", lblMove.Text);
                Assert.AreEqual(BuildTabPalette.Forest, lblMove.ForeColor);
                Assert.AreEqual(CardActionState.Usable, SpeedCard().ActionState);
                Assert.AreEqual(CardActionState.Usable, StdAttackCard().ActionState);
                Assert.AreEqual(BuildTabPalette.Forest, TotalDefenseBox().ForeColor);
                Assert.AreEqual(BuildTabPalette.ForestBg, TotalDefenseRow().BackColor);
            }
        }

        private static System.Collections.Generic.IEnumerable<Label> GetDescendantLabels(Control root) {
            foreach (Control child in root.Controls) {
                if (child is Label lbl) yield return lbl;
                foreach (var nested in GetDescendantLabels(child)) yield return nested;
            }
        }
    }
}
