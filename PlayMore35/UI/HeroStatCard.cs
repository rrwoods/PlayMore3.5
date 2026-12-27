using System;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// Reusable CardChrome-backed stat card with native child Labels for title, hero value, and subtitle.
    /// </summary>
    public class HeroStatCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _titleLabel;
        private readonly Label _valueLabel;
        private readonly Label _subtitleLabel;
        private readonly Label _actionPillLabel;
        private readonly TableLayoutPanel _valueRow;
        private readonly FlowLayoutPanel _titleFlow;
        private readonly TableLayoutPanel _titleRow;
        private readonly Control[] _heroTooltipTargets;
        private CardActionState _actionState = CardActionState.NonAction;
        private string? _actionPillText;

        public Label TitleLabel => _titleLabel;
        public Label ValueLabel => _valueLabel;
        public Label SubtitleLabel => _subtitleLabel;
        public Label ActionPillLabel => _actionPillLabel;

        public CardActionState ActionState {
            get => _actionState;
            set {
                _actionState = value;
                ApplyVisualState();
            }
        }

        public string? ActionPillText {
            get => _actionPillText;
            set {
                if (_actionPillText != value) {
                    _actionPillText = value;
                    UpdateTitleLayout();
                }
                ApplyVisualState();
            }
        }

        public string Title {
            get => _titleLabel.Text;
            set => _titleLabel.Text = (value ?? "").ToUpperInvariant();
        }

        public string HeroValue {
            get => _valueLabel.Text;
            set => _valueLabel.Text = value ?? "";
        }

        public string Subtitle {
            get => _subtitleLabel.Text;
            set {
                _subtitleLabel.Text = value ?? "";
                _subtitleLabel.Visible = !string.IsNullOrEmpty(_subtitleLabel.Text);
            }
        }

        public string HeroTooltip {
            get => FormUtils.TOOLTIP.GetToolTip(_valueLabel);
            set {
                string text = value ?? "";
                foreach (var target in _heroTooltipTargets) {
                    FormUtils.ToolTipTextLabel(target, text);
                }
            }
        }

        public Color? AccentColor {
            set => _chrome.AccentColor = value;
        }

        public bool IsActiveTarget {
            get => _chrome.IsActiveTarget;
            set => _chrome.IsActiveTarget = value;
        }

        public HeroStatCard() {
            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            Font = AppFonts.Default;
            Margin = new Padding(0, 0, 0, 6);
            Padding = new Padding(10, 7, 10, 7);

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: false) {
                BaseBackColor = BuildTabPalette.BgTint,
                UseLeftAccentStyle = false
            };

            _valueRow = new TableLayoutPanel {
                Name = "tblCardValueRow",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _valueRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _valueRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _valueRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _valueRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var valueFlow = new FlowLayoutPanel {
                Name = "pnlCardValueFlow",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.None,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _valueLabel = new Label {
                Name = "lblCardHeroValue",
                AutoSize = true,
                Anchor = AnchorStyles.None,
                Font = AppFonts.Scala(15f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }.Initialize();

            _subtitleLabel = new Label {
                Name = "lblCardSubtitle",
                AutoSize = true,
                Anchor = AnchorStyles.None,
                Font = AppFonts.Scala(8.75f),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = new Padding(3, 2, 0, 0),
                Visible = false
            }.Initialize();

            valueFlow.Controls.Add(_valueLabel);
            valueFlow.Controls.Add(_subtitleLabel);
            _valueRow.Controls.Add(valueFlow, 1, 0);

            var titleFont = AppFonts.Scala(7.5f, FontStyle.Bold);
            var titlePadding = new Padding(0, 1, 0, 0);
            _titleLabel = new Label {
                Name = "lblCardTitle",
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = TextRenderer.MeasureText("A", titleFont).Height + titlePadding.Vertical,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = titleFont,
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = titlePadding
            };

            _actionPillLabel = CardChrome.CreateActionPill(margin: new Padding(4, 0, 0, 0));

            _titleRow = new TableLayoutPanel {
                Name = "tblCardTitleRow",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Visible = false
            };
            _titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _titleRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _titleFlow = new FlowLayoutPanel {
                Name = "pnlCardTitleFlow",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.None,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _titleRow.Controls.Add(_titleFlow, 1, 0);

            // Add bottom-first so Dock = Top stacks ValueRow (value + optional inline secondary) above Title.
            Controls.Add(_titleLabel);
            Controls.Add(_valueRow);

            // Exclude _subtitleLabel so callers (e.g. HP's "/ max") can assign an independent subtitle tooltip.
            _heroTooltipTargets = new Control[] { this, _valueRow, valueFlow, _valueLabel, _titleLabel, _titleRow, _titleFlow };
            foreach (var target in _heroTooltipTargets) {
                if (target != _valueLabel) {
                    target.AttachTooltipResize();
                }
            }

            ResumeLayout(performLayout: true);
        }

        protected override void OnContextMenuStripChanged(EventArgs e) {
            base.OnContextMenuStripChanged(e);
            ApplyContextMenuRecursive(this, ContextMenuStrip);
        }

        private static void ApplyContextMenuRecursive(Control parent, ContextMenuStrip? menu) {
            foreach (Control child in parent.Controls) {
                child.ContextMenuStrip = menu;
                if (child.HasChildren) {
                    ApplyContextMenuRecursive(child, menu);
                }
            }
        }

        private void UpdateTitleLayout() {
            SuspendLayout();
            bool hasPill = !string.IsNullOrEmpty(_actionPillText);
            if (hasPill) {
                if (_titleLabel.Parent != _titleFlow) {
                    Controls.Remove(_titleLabel);
                    _titleLabel.Dock = DockStyle.None;
                    _titleLabel.AutoSize = true;
                    _titleLabel.Anchor = AnchorStyles.None;
                    _titleFlow.Controls.Clear();
                    _titleFlow.Controls.Add(_titleLabel);
                    _titleFlow.Controls.Add(_actionPillLabel);
                    _titleRow.Visible = true;
                    Controls.Add(_titleRow);
                    Controls.SetChildIndex(_titleRow, 0);
                }
            } else {
                if (_titleLabel.Parent != this) {
                    _titleFlow.Controls.Clear();
                    _titleRow.Visible = false;
                    Controls.Remove(_titleRow);
                    _titleLabel.AutoSize = false;
                    _titleLabel.Dock = DockStyle.Top;
                    var titleFont = _titleLabel.Font;
                    _titleLabel.Height = TextRenderer.MeasureText("A", titleFont).Height + _titleLabel.Padding.Vertical;
                    Controls.Add(_titleLabel);
                    Controls.SetChildIndex(_titleLabel, 0);
                }
            }
            ApplyContextMenuRecursive(this, ContextMenuStrip);
            ResumeLayout(performLayout: true);
        }

        private void ApplyVisualState() {
            _chrome.ApplyActionState(_actionState);
            CardChrome.ApplyActionPillStyle(_actionPillLabel, _actionState, _actionPillText);
            if (_actionState == CardActionState.Unusable) {
                _valueLabel.ForeColor = BuildTabPalette.InkFaint;
                _subtitleLabel.ForeColor = BuildTabPalette.InkFaint;
                _titleLabel.ForeColor = BuildTabPalette.InkFaint;
            } else {
                _valueLabel.ForeColor = BuildTabPalette.Ink;
                _subtitleLabel.ForeColor = BuildTabPalette.InkMuted;
                _titleLabel.ForeColor = BuildTabPalette.InkMuted;
            }
        }
    }
}
