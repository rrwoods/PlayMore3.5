using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// AC section content rendering AC and Touch HeroStatCards side-by-side above the AC EffectListView,
    /// plus a flat-footed toggle for the section header right slot.
    /// </summary>
    public class AcSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly Action? _refreshEffects;
        private readonly HeroStatCard _acCard;
        private readonly HeroStatCard _touchCard;
        private readonly EffectListView _effectListView;
        private readonly CheckBox _flatFootedToggle;
        private bool _isUpdating;

        public HeroStatCard AcCard => _acCard;
        public HeroStatCard TouchCard => _touchCard;
        public EffectListView EffectListView => _effectListView;
        public CheckBox FlatFootedToggle => _flatFootedToggle;

        public AcSectionControl(ICharacterSession session, Action? refreshEffects) {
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

            _flatFootedToggle = new CheckBox {
                Name = "chkFlatFooted",
                AutoSize = true,
                Text = "flat-footed",
                ForeColor = BuildTabPalette.InkMuted,
                Font = AppFonts.Scala(8.25f),
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _flatFootedToggle.CheckedChanged += OnFlatFootedChanged;

            var cardsRow = new TableLayoutPanel {
                Name = "tblAcCards",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 4),
                Padding = Padding.Empty
            };
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            cardsRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _acCard = new HeroStatCard {
                Name = "cardAc",
                Title = "AC",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 4, 0)
            };
            _touchCard = new HeroStatCard {
                Name = "cardTouchAc",
                Title = "Touch",
                Dock = DockStyle.Fill,
                Margin = Padding.Empty
            };

            cardsRow.Controls.Add(_acCard, 0, 0);
            cardsRow.Controls.Add(_touchCard, 1, 0);

            _effectListView = new EffectListView(
                AC,
                _session,
                _refreshEffects,
                EffectListView.DisplayMode.MultiLine,
                excludedToggles: new[] { FLAT_FOOTED }
            );

            // Add bottom-first so Dock = Top places cardsRow above EffectListView.
            Controls.Add(_effectListView);
            Controls.Add(cardsRow);

            ResumeLayout(performLayout: true);
        }

        public void Update(Dictionary<string, List<Text>> textEffects) {
            _isUpdating = true;
            try {
                _flatFootedToggle.Checked = _session.HasFlag(FLAT_FOOTED);
            } finally {
                _isUpdating = false;
            }

            var acStat = _session.GetStatistic(AC);
            _acCard.HeroValue = FormUtils.ValueText(acStat.Value, false);
            _acCard.HeroTooltip = string.Join("\n", acStat.Explanation);

            var touchStat = _session.GetStatistic(TOUCH_AC);
            _touchCard.HeroValue = FormUtils.ValueText(touchStat.Value, false);
            _touchCard.HeroTooltip = string.Join("\n", touchStat.Explanation);

            _effectListView.Update(textEffects);
        }

        private void OnFlatFootedChanged(object? sender, EventArgs e) {
            if (_isUpdating) {
                return;
            }
            _session.SetFlag(FLAT_FOOTED, _flatFootedToggle.Checked);
            _refreshEffects?.Invoke();
        }
    }
}
