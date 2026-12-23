using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// CardChrome-backed save card displaying a single saving throw total, explanation tooltip,
    /// and any non-graduated per-save conditional modifiers.
    /// </summary>
    public class SaveCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _titleLabel;
        private readonly Label _valueLabel;
        private readonly TableLayoutPanel _conditionalsPanel;
        private readonly List<Label> _conditionalLabels = new();

        public Label TitleLabel => _titleLabel;
        public Label ValueLabel => _valueLabel;
        public string ConditionalsText => string.Join("; ", _conditionalLabels.Where(l => l.Visible).Select(l => l.Text));

        public SaveCard(string title) {
            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            Font = AppFonts.Default;
            Margin = new Padding(0, 0, 0, 4);
            Padding = new Padding(6, 6, 6, 6);

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: false) {
                BaseBackColor = BuildTabPalette.BgTint,
                UseLeftAccentStyle = false
            };

            var valueFont = AppFonts.Scala(14f, FontStyle.Bold);
            _valueLabel = new Label {
                Name = "lblSaveValue",
                Font = valueFont,
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent
            }.Initialize();
            _valueLabel.Dock = DockStyle.Top;
            _valueLabel.AutoSize = false;
            _valueLabel.Height = TextRenderer.MeasureText("+0", valueFont).Height + 2;
            _valueLabel.TextAlign = ContentAlignment.MiddleCenter;

            var titleFont = AppFonts.Scala(7.5f, FontStyle.Bold);
            var titlePadding = new Padding(0, 1, 0, 0);
            _titleLabel = new Label {
                Name = "lblSaveTitle",
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = TextRenderer.MeasureText("A", titleFont).Height + titlePadding.Vertical,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = (title ?? "").ToUpperInvariant(),
                Font = titleFont,
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Padding = titlePadding
            };

            _conditionalsPanel = new TableLayoutPanel {
                Name = "pnlSaveConditionals",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 0,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 3, 0, 0),
                Visible = false
            };
            _conditionalsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // Add bottom-first so Dock = Top stacks Value -> Title -> Conditionals.
            Controls.Add(_conditionalsPanel);
            Controls.Add(_titleLabel);
            Controls.Add(_valueLabel);

            ResumeLayout(performLayout: true);
        }

        public void SetSave(
            int baseValue,
            IReadOnlyList<string> explanation,
            IReadOnlyList<(string Text, IReadOnlyList<string> Explanation)> conditionals
        ) {
            _valueLabel.Text = FormUtils.ValueText(baseValue, true);
            FormUtils.ToolTipStatLabel(_valueLabel, explanation);
            FormUtils.ToolTipStatLabel(_titleLabel, explanation);

            int count = conditionals?.Count ?? 0;
            while (_conditionalLabels.Count < count) {
                var lbl = new Label {
                    AutoSize = true,
                    Anchor = AnchorStyles.None,
                    TextAlign = ContentAlignment.TopCenter,
                    Font = AppFonts.Scala(8.25f),
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 1, 0, 0)
                }.Initialize();
                int row = _conditionalLabels.Count;
                _conditionalsPanel.RowCount = row + 1;
                _conditionalsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _conditionalLabels.Add(lbl);
                _conditionalsPanel.Controls.Add(lbl, 0, row);
            }

            for (int i = 0; i < _conditionalLabels.Count; i++) {
                if (i < count) {
                    var cond = conditionals![i];
                    _conditionalLabels[i].Text = cond.Text;
                    FormUtils.ToolTipStatLabel(_conditionalLabels[i], cond.Explanation);
                    _conditionalLabels[i].Visible = true;
                } else {
                    _conditionalLabels[i].Visible = false;
                }
            }

            _conditionalsPanel.Visible = count > 0;
        }
    }
}
