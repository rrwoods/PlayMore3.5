using PlayMore35.Global;
using PlayMore35.UI;
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace PlayMore35 {
    public class TimelinePanel : FlowLayoutPanel {
        private readonly Func<PickTimeMode, DateTime, DateTime, DateTime?> promptTime;
        private ICharacterSession? session;
        private Action? onEffectsChanged;
        private Action? onCampaignTimeChanged;
        private Action? onTimelineChanged;

        private readonly Button btnCombat = new Button {
            Text = "",
            AutoSize = true
        };
        private readonly Button btnTurn = new Button {
            Text = "Begin Turn",
            AutoSize = true,
            Visible = false
        };
        private readonly Button btnAdvanceTo = new Button {
            Text = "Advance to...",
            AutoSize = true,
            Visible = false
        };
        private readonly LinkLabel lblTimelineReadout = new LinkLabel {
            Margin = new Padding(3, 5, 3, 0)
        }.Initialize();
        private readonly Label lblStdAction = CreateActionBadge("lblStdAction");
        private readonly Label lblMoveAction = CreateActionBadge("lblMoveAction");
        private readonly Label lblSwiftAction = CreateActionBadge("lblSwiftAction");

        private static Label CreateActionBadge(string name) {
            return new Label {
                Name = name,
                AutoSize = true,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(4, 2, 4, 2),
                Margin = new Padding(4, 3, 0, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
        }

        public TimelinePanel() : this(ShowPickTimeDialog) { }

        public TimelinePanel(Func<PickTimeMode, DateTime, DateTime, DateTime?> promptTime) {
            this.promptTime = promptTime ?? throw new ArgumentNullException(nameof(promptTime));
            FlowDirection = FlowDirection.LeftToRight;
            AutoSize = true;

            btnCombat.Click += Combat_Click;
            btnTurn.Click += Turn_Click;
            btnAdvanceTo.Click += AdvanceTo_Click;
            lblTimelineReadout.LinkClicked += TimelineReadout_LinkClicked;

            Controls.Add(btnCombat);
            Controls.Add(btnTurn);
            Controls.Add(btnAdvanceTo);
            Controls.Add(lblTimelineReadout);
            Controls.Add(lblStdAction);
            Controls.Add(lblMoveAction);
            Controls.Add(lblSwiftAction);
        }

        public void Initialize(ICharacterSession session, Action? onEffectsChanged = null, Action? onCampaignTimeChanged = null, Action? onTimelineChanged = null) {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.onEffectsChanged = onEffectsChanged;
            this.onCampaignTimeChanged = onCampaignTimeChanged;
            this.onTimelineChanged = onTimelineChanged;
            RefreshTimeline();
        }

        private static DateTime? ShowPickTimeDialog(PickTimeMode mode, DateTime initialTime, DateTime minAllowedTime) {
            using (var dialog = new PickTime(mode, initialTime, minAllowedTime)) {
                if (dialog.ShowDialog() == DialogResult.OK && dialog.IsSelectionValid) {
                    return dialog.SelectedTime;
                }
                return null;
            }
        }

        internal void TriggerCombatToggleForTest() => Combat_Click(this, EventArgs.Empty);

        internal void TriggerTurnToggleForTest() => Turn_Click(this, EventArgs.Empty);

        private void Combat_Click(object? sender, EventArgs e) {
            if (session == null) {
                return;
            }
            var result = session.Timeline.Combat ? session.EndCombat() : session.StartCombat();
            if (result.RefreshRequirement != TimelineRefreshRequirement.None) {
                onEffectsChanged?.Invoke();
            }
            CompleteTimelineUpdate();
        }

        private void Turn_Click(object? sender, EventArgs e) {
            if (session == null) {
                return;
            }
            var result = session.Timeline.IsInTurn ? session.EndTurn() : session.BeginTurn();
            if (result.RefreshRequirement != TimelineRefreshRequirement.None) {
                onEffectsChanged?.Invoke();
            }
            CompleteTimelineUpdate();
        }

        private void AdvanceTo_Click(object? sender, EventArgs e) {
            if (session == null) {
                return;
            }
            DateTime cur = session.Timeline.CurrentTime;
            DateTime? chosen = promptTime(PickTimeMode.AdvanceTimeline, cur, cur);
            if (!chosen.HasValue) {
                return;
            }
            var result = session.AdvanceTo(chosen.Value);
            if (result.RefreshRequirement != TimelineRefreshRequirement.None) {
                onEffectsChanged?.Invoke();
            }
            CompleteTimelineUpdate();
        }

        private void TimelineReadout_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e) {
            if (session == null || session.Timeline.Combat) {
                return;
            }
            DateTime cur = session.Timeline.CurrentTime;
            DateTime? chosen = promptTime(PickTimeMode.AdjustCampaignSetting, cur, session.Timeline.MinCampaignTime);
            if (!chosen.HasValue) {
                return;
            }
            session.SetCampaignTime(chosen.Value);
            onCampaignTimeChanged?.Invoke();
            CompleteTimelineUpdate();
        }

        private void CompleteTimelineUpdate() {
            RefreshTimeline();
            onTimelineChanged?.Invoke();
        }

        public void RefreshTimeline() {
            if (session == null) {
                return;
            }
            Timeline rounds = session.Timeline;

            btnTurn.Visible = rounds.Combat;
            btnTurn.Text = rounds.IsInTurn ? "End Turn" : "Begin Turn";
            btnAdvanceTo.Visible = !rounds.Combat;
            btnCombat.Text = rounds.Combat ? "Leave combat" : "Enter combat";
            lblStdAction.Visible = rounds.Combat;
            lblMoveAction.Visible = rounds.Combat;
            lblSwiftAction.Visible = rounds.Combat;

            if (rounds.Combat) {
                UpdateActionBadge(lblStdAction, "Std", rounds.StandardActions, rounds.IsInTurn && rounds.StandardActions > 0);
                UpdateActionBadge(lblMoveAction, "Move", rounds.MoveActions, rounds.IsInTurn && rounds.MoveActions > 0);
                UpdateActionBadge(lblSwiftAction, "Swift", rounds.SwiftActions, rounds.SwiftActions > 0);

                long combatRound = rounds.CurrentRound - rounds.EncounterStartRound;
                lblTimelineReadout.Text = combatRound == 0 && !rounds.IsInTurn
                    ? "Before Round 1 (off turn)"
                    : $"Round {combatRound} of combat";
                lblTimelineReadout.LinkBehavior = LinkBehavior.NeverUnderline;
                lblTimelineReadout.LinkArea = new LinkArea(0, 0);
                lblTimelineReadout.TabStop = false;
                lblTimelineReadout.Cursor = Cursors.Default;
                FormUtils.ToolTipTextLabel(lblTimelineReadout, string.Empty);
            } else {
                string text = FormatTimestamp(rounds.CurrentTime);
                lblTimelineReadout.Text = text;
                lblTimelineReadout.LinkBehavior = LinkBehavior.HoverUnderline;
                lblTimelineReadout.LinkArea = new LinkArea(0, text.Length);
                lblTimelineReadout.LinkColor = SystemColors.HotTrack;
                lblTimelineReadout.VisitedLinkColor = SystemColors.HotTrack;
                lblTimelineReadout.ActiveLinkColor = SystemColors.Highlight;
                lblTimelineReadout.TabStop = true;
                lblTimelineReadout.Cursor = Cursors.Hand;
                FormUtils.ToolTipTextLabel(lblTimelineReadout, "Click to adjust campaign setting date and time");
            }
        }

        private static void UpdateActionBadge(Label badge, string label, int count, bool active) {
            badge.Text = $"{label}: {count}";
            badge.ForeColor = active ? BuildTabPalette.Forest : BuildTabPalette.InkFaint;
            badge.BackColor = active ? BuildTabPalette.ForestBg : BuildTabPalette.BgTint;
        }

        private static string FormatTimestamp(DateTime cur) {
            return $"{cur.ToString("dddd, MMMM d", CultureInfo.InvariantCulture)}, {cur.Year}, {cur.ToString("h:mm:ss tt", CultureInfo.InvariantCulture)}";
        }
    }
}
