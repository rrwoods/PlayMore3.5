using PlayMore35.Global;
using PlayMore35.UI;
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace PlayMore35 {
    public class TimelinePanel : Panel {
        private static readonly Color CombatRibbonBg = Color.FromArgb(246, 231, 228);
        private static readonly Color CombatHoverBg = Color.FromArgb(236, 214, 210);

        private ICharacterSession? session;
        private bool updatingActionCostsCheck;

        public TimelineCoordinator Coordinator { get; }

        private readonly TableLayoutPanel ribbonLayout;
        private readonly FlowLayoutPanel leftZone;
        private readonly FlowLayoutPanel centerZone;
        private readonly FlowLayoutPanel rightZone;

        private readonly Label lblModeTag;
        private readonly Button btnCombat;
        private readonly Button btnTurn;
        private readonly LinkLabel lblTimelineReadout;
        private readonly Button btnQuick10m;
        private readonly Button btnQuick1h;
        private readonly Button btnQuick8h;
        private readonly Button btnAdvanceTo;
        private readonly Label lblStdAction;
        private readonly Label lblMoveAction;
        private readonly Label lblSwiftAction;
        private readonly Label lblUntrackedHint;
        private readonly CheckBox chkTrackActionCosts;

        public TimelinePanel() : this(ShowPickTimeDialog) { }

        public TimelinePanel(Func<PickTimeMode, DateTime, DateTime, DateTime?> promptTime) {
            Coordinator = new TimelineCoordinator(promptTime ?? throw new ArgumentNullException(nameof(promptTime)));

            DoubleBuffered = true;
            Height = 46;
            BackColor = BuildTabPalette.BgDeep;
            Padding = new Padding(10, 5, 10, 4);

            ribbonLayout = new TableLayoutPanel {
                Name = "timelineRibbonLayout",
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            ribbonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ribbonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            ribbonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ribbonLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            leftZone = CreateZoneFlow();
            centerZone = CreateZoneFlow();
            centerZone.Anchor = AnchorStyles.None;
            rightZone = CreateZoneFlow();
            rightZone.Anchor = AnchorStyles.Right;

            lblModeTag = new Label {
                Name = "lblModeTag",
                Text = "EXPLORATION",
                AutoSize = true,
                Font = AppFonts.Scala(7.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Brass,
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None,
                Padding = new Padding(0, 4, 2, 4),
                Margin = new Padding(0, 6, 10, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };

            btnCombat = CreateRibbonButton(
                "btnCombat",
                "Enter combat",
                BuildTabPalette.Crimson,
                Color.White,
                BuildTabPalette.CrimsonDark,
                bold: false);
            btnCombat.Click += (s, e) => Coordinator.ToggleCombat();

            btnTurn = CreateRibbonButton(
                "btnTurn",
                "Begin Turn",
                BuildTabPalette.Forest,
                Color.White,
                BuildTabPalette.Forest,
                bold: true);
            btnTurn.Visible = false;
            btnTurn.Click += (s, e) => Coordinator.ToggleTurn();

            lblTimelineReadout = new LinkLabel {
                Name = "lblTimelineReadout",
                AutoSize = true,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                Padding = new Padding(6, 5, 6, 4),
                Margin = new Padding(0, 4, 10, 0),
                TextAlign = ContentAlignment.MiddleLeft
            }.Initialize();
            lblTimelineReadout.LinkClicked += (s, e) => Coordinator.RequestCampaignTimeAdjust();

            btnQuick10m = CreateQuickAdvanceButton("btnQuick10m", "+10m", 10);
            btnQuick1h = CreateQuickAdvanceButton("btnQuick1h", "+1h", 60);
            btnQuick8h = CreateQuickAdvanceButton("btnQuick8h", "+8h", 480);

            btnAdvanceTo = CreateRibbonButton(
                "btnAdvanceTo",
                "Advance to...",
                BuildTabPalette.BgCanvas,
                BuildTabPalette.Ink,
                BuildTabPalette.RuleStrong,
                bold: false,
                horizontalPadding: 3);
            btnAdvanceTo.Visible = false;
            btnAdvanceTo.Click += (s, e) => Coordinator.RequestAdvance();

            lblStdAction = CreateActionBadge("lblStdAction");
            lblMoveAction = CreateActionBadge("lblMoveAction");
            lblSwiftAction = CreateActionBadge("lblSwiftAction");

            lblUntrackedHint = new Label {
                Name = "lblUntrackedHint",
                Text = "· Action costs untracked",
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Italic),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = new Padding(4, 9, 0, 0),
                Visible = false
            };

            chkTrackActionCosts = new CheckBox {
                Name = "chkTrackActionCosts",
                Text = "Track action costs",
                AutoSize = true,
                Checked = true,
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = new Padding(6, 8, 0, 0),
                Cursor = Cursors.Hand
            };
            chkTrackActionCosts.CheckedChanged += (s, e) => {
                if (updatingActionCostsCheck) {
                    return;
                }
                Coordinator.SetTrackActionCosts(chkTrackActionCosts.Checked);
            };
            FormUtils.ToolTipTextLabel(chkTrackActionCosts, "Toggle Std / Move / Swift action-cost tracking in combat");

            leftZone.Controls.Add(lblModeTag);
            leftZone.Controls.Add(btnCombat);
            leftZone.Controls.Add(btnTurn);

            centerZone.Controls.Add(lblTimelineReadout);
            centerZone.Controls.Add(btnQuick10m);
            centerZone.Controls.Add(btnQuick1h);
            centerZone.Controls.Add(btnQuick8h);
            centerZone.Controls.Add(btnAdvanceTo);
            centerZone.Controls.Add(lblStdAction);
            centerZone.Controls.Add(lblMoveAction);
            centerZone.Controls.Add(lblSwiftAction);
            centerZone.Controls.Add(lblUntrackedHint);

            rightZone.Controls.Add(chkTrackActionCosts);

            ribbonLayout.Controls.Add(leftZone, 0, 0);
            ribbonLayout.Controls.Add(centerZone, 1, 0);
            ribbonLayout.Controls.Add(rightZone, 2, 0);

            Controls.Add(ribbonLayout);
        }

        private static FlowLayoutPanel CreateZoneFlow() {
            return new FlowLayoutPanel {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
        }

        private static Button CreateRibbonButton(
            string name,
            string text,
            Color backColor,
            Color foreColor,
            Color borderColor,
            bool bold,
            int horizontalPadding = 6) {
            var btn = new Button {
                Name = name,
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Height = 26,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = AppFonts.Scala(8.5f, bold ? FontStyle.Bold : FontStyle.Regular),
                Padding = new Padding(horizontalPadding, 0, horizontalPadding, 0),
                Margin = new Padding(0, 4, 6, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = borderColor;
            return btn;
        }

        private Button CreateQuickAdvanceButton(string name, string label, int minutes) {
            var btn = CreateRibbonButton(
                name,
                label,
                BuildTabPalette.BgCanvas,
                BuildTabPalette.Ink,
                BuildTabPalette.RuleStrong,
                bold: false,
                horizontalPadding: 2);
            btn.Font = AppFonts.Scala(8.25f, FontStyle.Regular);
            btn.Margin = new Padding(0, 4, 3, 0);
            btn.Visible = false;
            btn.Click += (s, e) => Coordinator.AdvanceMinutes(minutes);
            return btn;
        }

        private static Label CreateActionBadge(string name) {
            return new Label {
                Name = name,
                AutoSize = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.Transparent,
                Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                Padding = new Padding(2, 0, 2, 0),
                Margin = new Padding(12, 9, 0, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            bool inCombat = session?.Timeline.Combat == true;
            using var accentBrush = new SolidBrush(inCombat ? BuildTabPalette.Crimson : BuildTabPalette.Brass);
            e.Graphics.FillRectangle(accentBrush, 0, 0, Width, 3);

            using var bottomPen = new Pen(BuildTabPalette.RuleStrong, 1f);
            e.Graphics.DrawLine(bottomPen, 0, Height - 1, Width, Height - 1);
        }

        public void Initialize(ICharacterSession session, Action? onEffectsChanged = null, Action? onCampaignTimeChanged = null, Action? onTimelineChanged = null) {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            Coordinator.BindSession(
                this.session,
                onEffectsChanged,
                onCampaignTimeChanged,
                () => {
                    RefreshTimeline();
                    onTimelineChanged?.Invoke();
                });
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

        public void RefreshTimeline() {
            if (session == null) {
                return;
            }
            Timeline rounds = session.Timeline;
            bool inCombat = rounds.Combat;
            bool trackActionCosts = rounds.TrackActionCosts;

            BackColor = inCombat ? CombatRibbonBg : BuildTabPalette.BgDeep;

            lblModeTag.Text = inCombat ? "COMBAT" : "EXPLORATION";
            lblModeTag.BackColor = Color.Transparent;
            lblModeTag.ForeColor = inCombat ? BuildTabPalette.Crimson : BuildTabPalette.Brass;

            btnCombat.Text = inCombat ? "Leave combat" : "Enter combat";
            btnCombat.BackColor = inCombat ? BuildTabPalette.BgCanvas : BuildTabPalette.Crimson;
            btnCombat.ForeColor = inCombat ? BuildTabPalette.Ink : Color.White;
            btnCombat.FlatAppearance.BorderColor = inCombat ? BuildTabPalette.RuleStrong : BuildTabPalette.CrimsonDark;
            btnCombat.FlatAppearance.MouseOverBackColor = inCombat ? CombatHoverBg : BuildTabPalette.CrimsonDark;

            btnTurn.Visible = inCombat;
            btnTurn.Text = rounds.IsInTurn ? "End Turn" : "Begin Turn";
            btnTurn.BackColor = rounds.IsInTurn ? BuildTabPalette.Brass : BuildTabPalette.Forest;
            btnTurn.FlatAppearance.BorderColor = rounds.IsInTurn ? BuildTabPalette.Brass : BuildTabPalette.Forest;

            btnQuick10m.Visible = !inCombat;
            btnQuick1h.Visible = !inCombat;
            btnQuick8h.Visible = !inCombat;
            btnAdvanceTo.Visible = !inCombat;

            bool showActionBadges = inCombat && trackActionCosts;
            lblStdAction.Visible = showActionBadges;
            lblMoveAction.Visible = showActionBadges;
            lblSwiftAction.Visible = showActionBadges;
            lblUntrackedHint.Visible = inCombat && !trackActionCosts;

            updatingActionCostsCheck = true;
            try {
                if (chkTrackActionCosts.Checked != trackActionCosts) {
                    chkTrackActionCosts.Checked = trackActionCosts;
                }
            } finally {
                updatingActionCostsCheck = false;
            }

            if (inCombat) {
                if (trackActionCosts) {
                    UpdateActionBadge(lblStdAction, "Std", rounds.StandardActions, rounds.IsInTurn && rounds.StandardActions > 0);
                    UpdateActionBadge(lblMoveAction, "Move", rounds.MoveActions, rounds.IsInTurn && rounds.MoveActions > 0);
                    UpdateActionBadge(lblSwiftAction, "Swift", rounds.SwiftActions, rounds.SwiftActions > 0);
                }

                long combatRound = rounds.CurrentRound - rounds.EncounterStartRound;
                lblTimelineReadout.Text = combatRound == 0 && !rounds.IsInTurn
                    ? "Before Round 1 (off turn)"
                    : $"Round {combatRound} of combat";
                lblTimelineReadout.BackColor = Color.Transparent;
                lblTimelineReadout.BorderStyle = BorderStyle.None;
                lblTimelineReadout.ForeColor = BuildTabPalette.Crimson;
                lblTimelineReadout.LinkBehavior = LinkBehavior.NeverUnderline;
                lblTimelineReadout.LinkArea = new LinkArea(0, 0);
                lblTimelineReadout.TabStop = false;
                lblTimelineReadout.Cursor = Cursors.Default;
                FormUtils.ToolTipTextLabel(lblTimelineReadout, string.Empty);
            } else {
                string text = FormatTimestamp(rounds.CurrentTime);
                lblTimelineReadout.Text = text;
                lblTimelineReadout.BackColor = BuildTabPalette.BgCanvas;
                lblTimelineReadout.BorderStyle = BorderStyle.FixedSingle;
                lblTimelineReadout.ForeColor = BuildTabPalette.Steel;
                lblTimelineReadout.LinkBehavior = LinkBehavior.HoverUnderline;
                lblTimelineReadout.LinkArea = new LinkArea(0, text.Length);
                lblTimelineReadout.LinkColor = BuildTabPalette.Steel;
                lblTimelineReadout.VisitedLinkColor = BuildTabPalette.Steel;
                lblTimelineReadout.ActiveLinkColor = BuildTabPalette.Brass;
                lblTimelineReadout.TabStop = true;
                lblTimelineReadout.Cursor = Cursors.Hand;
                FormUtils.ToolTipTextLabel(lblTimelineReadout, "Click to adjust campaign setting date and time");
            }

            Invalidate();
        }

        private static void UpdateActionBadge(Label badge, string label, int count, bool active) {
            badge.Text = $"{label}: {count}";
            badge.ForeColor = active ? BuildTabPalette.Forest : BuildTabPalette.InkFaint;
            badge.BackColor = Color.Transparent;
        }

        private static string FormatTimestamp(DateTime cur) {
            return $"{cur.ToString("dddd, MMMM d", CultureInfo.InvariantCulture)}, {cur.Year}, {cur.ToString("h:mm:ss tt", CultureInfo.InvariantCulture)}";
        }
    }
}
