using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Movement section content rendering SPEED HeroStatCard, Space &amp; Reach labels,
    /// and the Movement EffectListView.
    /// </summary>
    public class MovementSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly Action? _refreshEffects;
        private readonly HeroStatCard _speedCard;
        private readonly Label _spaceLabel;
        private readonly Label _reachLabel;
        private readonly EffectListView _effectListView;

        public HeroStatCard SpeedCard => _speedCard;
        public Label SpaceLabel => _spaceLabel;
        public Label ReachLabel => _reachLabel;
        public EffectListView EffectListView => _effectListView;

        public MovementSectionControl(ICharacterSession session, Action? refreshEffects) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _refreshEffects = refreshEffects;

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 4, 0, 0);

            var topRow = new TableLayoutPanel {
                Name = "tblMovementTop",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 4),
                Padding = Padding.Empty
            };
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100f));
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _speedCard = new HeroStatCard {
                Name = "cardSpeed",
                Title = "Speed",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 10, 0)
            };
            var speedMenu = new ContextMenuStrip();
            speedMenu.Items.Add("Move", null, (s, e) => {
                _session.ConsumeAction("move");
                _refreshEffects?.Invoke();
            });
            _speedCard.ContextMenuStrip = speedMenu;

            var spaceReachColumn = new FlowLayoutPanel {
                Name = "pnlSpaceReach",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 4, 0, 0)
            };

            _spaceLabel = new Label {
                Name = "lblSpace",
                AutoSize = true,
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Font = AppFonts.Scala(8.75f),
                Margin = new Padding(0, 0, 0, 2)
            }.Initialize();

            _reachLabel = new Label {
                Name = "lblReach",
                AutoSize = true,
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Font = AppFonts.Scala(8.75f),
                Margin = Padding.Empty
            }.Initialize();

            spaceReachColumn.Controls.Add(_spaceLabel);
            spaceReachColumn.Controls.Add(_reachLabel);

            topRow.Controls.Add(_speedCard, 0, 0);
            topRow.Controls.Add(spaceReachColumn, 1, 0);

            _effectListView = new EffectListView(MOVEMENT, _session, refreshEffects, EffectListView.DisplayMode.MultiLine);

            // Add bottom-first so Dock = Top stacks topRow (SpeedCard | Space/Reach) -> EffectListView.
            Controls.Add(_effectListView);
            Controls.Add(topRow);

            ResumeLayout(performLayout: true);
        }

        public void Update(Dictionary<string, List<Text>> textEffects) {
            var speedStat = _session.GetStatistic(LAND_SPEED);
            _speedCard.HeroValue = $"{FormUtils.ValueText(speedStat.Value, false)} ft.";
            _speedCard.HeroTooltip = string.Join("\n", speedStat.Explanation);
            _speedCard.ActionState = ActionStateStyler.GetActionState(
                _session.Timeline.Combat,
                _session.CanPayActionCost("move"),
                trackActionCosts: _session.Timeline.TrackActionCosts);

            FormUtils.LabelStat(_spaceLabel, _session, SPACE, SPACE, " ft.;", false);
            FormUtils.LabelStat(_reachLabel, _session, REACH, REACH, " ft.", false);

            _effectListView.Update(textEffects ?? new Dictionary<string, List<Text>>());
        }
    }
}
