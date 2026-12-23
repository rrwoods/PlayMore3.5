using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// HP section content rendering the HIT POINTS HeroStatCard (/ max), Lethal &amp; Nonlethal
    /// damage ParameterSteppers, DR line, and HP EffectListView.
    /// </summary>
    public class HpSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly HeroStatCard _hpCard;
        private readonly ParameterStepper _lethalStepper;
        private readonly ParameterStepper _nonlethalStepper;
        private readonly Label _drLabel;
        private readonly EffectListView _effectListView;

        public HeroStatCard HpCard => _hpCard;
        public ParameterStepper LethalStepper => _lethalStepper;
        public ParameterStepper NonlethalStepper => _nonlethalStepper;
        public Label DrLabel => _drLabel;
        public EffectListView EffectListView => _effectListView;

        public HpSectionControl(ICharacterSession session, Action? refreshEffects) {
            _session = session ?? throw new ArgumentNullException(nameof(session));

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 4, 0, 0);

            var topRow = new TableLayoutPanel {
                Name = "tblHpTop",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 4),
                Padding = Padding.Empty
            };
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _hpCard = new HeroStatCard {
                Name = "cardHitPoints",
                Title = "Hit Points",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 10, 0)
            };

            var steppersTable = new TableLayoutPanel {
                Name = "pnlHpDamageSteppers",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Left,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            steppersTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            steppersTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            steppersTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            steppersTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lethalLabel = new Label {
                Name = "lblLethalDamage",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Text = LETHAL_DAMAGE,
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Font = AppFonts.Default,
                Margin = new Padding(0, 0, 6, 3)
            }.Initialize();

            _lethalStepper = new ParameterStepper(LETHAL_DAMAGE, _session, refreshEffects, "") {
                Name = $"stepperParam_{LETHAL_DAMAGE}",
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 0, 3)
            };

            var nonlethalLabel = new Label {
                Name = "lblNonlethalDamage",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Text = NONLETHAL_DAMAGE,
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Font = AppFonts.Default,
                Margin = new Padding(0, 0, 6, 0)
            }.Initialize();

            _nonlethalStepper = new ParameterStepper(NONLETHAL_DAMAGE, _session, refreshEffects, "") {
                Name = $"stepperParam_{NONLETHAL_DAMAGE}",
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };

            steppersTable.Controls.Add(lethalLabel, 0, 0);
            steppersTable.Controls.Add(_lethalStepper, 1, 0);
            steppersTable.Controls.Add(nonlethalLabel, 0, 1);
            steppersTable.Controls.Add(_nonlethalStepper, 1, 1);

            topRow.Controls.Add(_hpCard, 0, 0);
            topRow.Controls.Add(steppersTable, 1, 0);

            _drLabel = new Label {
                Name = "lblDr",
                AutoSize = true,
                Dock = DockStyle.Top,
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Font = AppFonts.Default,
                Margin = Padding.Empty,
                Padding = new Padding(0, 2, 0, 2),
                Visible = false
            }.Initialize();

            _effectListView = new EffectListView(
                HP,
                _session,
                refreshEffects,
                EffectListView.DisplayMode.MultiLine,
                new[] { LETHAL_DAMAGE, NONLETHAL_DAMAGE }
            );

            // Add bottom-first so Dock = Top stacks topRow (HpCard | Steppers) -> DR -> EffectListView.
            Controls.Add(_effectListView);
            Controls.Add(_drLabel);
            Controls.Add(topRow);

            ResumeLayout(performLayout: true);
        }

        public string GetSectionTitle() {
            int hd = _session.Character.classLevels.Count;
            return $"HP ({hd} HD)";
        }

        public void Update(Dictionary<string, List<Text>> textEffects) {
            var currentHp = _session.GetStatistic(CURRENT_HP);
            var maxHp = _session.GetStatistic(MAX_HP);

            _hpCard.HeroValue = FormUtils.ValueText(currentHp.Value, false);
            _hpCard.Subtitle = $"/ {FormUtils.ValueText(maxHp.Value, false)}";
            _hpCard.HeroTooltip = string.Join("\n", currentHp.Explanation);
            FormUtils.ToolTipStatLabel(_hpCard.SubtitleLabel, maxHp.Explanation);

            _lethalStepper.Value = GetParameterValue(LETHAL_DAMAGE);
            _nonlethalStepper.Value = GetParameterValue(NONLETHAL_DAMAGE);

            if (textEffects != null && textEffects.TryGetValue(DR, out var drEffects) && drEffects.Any()) {
                _drLabel.Text = $"DR {string.Join(", ", drEffects.Select(x => x.Description))}";
                _drLabel.Visible = true;
            } else {
                _drLabel.Visible = false;
            }

            _effectListView.Update(textEffects ?? new Dictionary<string, List<Text>>());
        }

        private int GetParameterValue(string paramName) {
            var param = _session.GetControllableParameters().FirstOrDefault(p => p.Name == paramName);
            if (param != null) {
                return param.Value;
            }
            return _session.Character.paramValues.TryGetValue(paramName, out int val) ? val : 0;
        }
    }
}
