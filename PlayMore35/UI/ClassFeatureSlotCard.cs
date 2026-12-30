using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;

namespace PlayMore35.UI {
    public class ClassFeatureSlotCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label? _lblReplaced;
        private readonly Label? _lblArrow;
        private readonly Label _lblTitle;
        private readonly Button? _btnSwap;
        private readonly Button? _btnRestore;
        private readonly Button? _btnClearChoice;
        private readonly Label? _lblSubheader;
        private readonly Label? _lblDescription;
        private readonly FlowLayoutPanel _subChoicesFlow;
        private readonly IReadOnlyList<SubChoiceNodeControl> _subChoiceNodes;

        public CardChrome Chrome => _chrome;
        public FeatureDisplayRow Row { get; }
        public GrantedClassFeature GrantedFeature => Row.GrantedFeature;
        public string TitleText => _lblTitle.Text;
        public string ReplacedHeaderText => _lblReplaced?.Text ?? "";
        public string SubheaderText => _lblSubheader?.Text ?? "";
        public string DescriptionText => _lblDescription?.Text ?? "";
        public Button? SwapButton => _btnSwap;
        public Button? RestoreButton => _btnRestore;
        public Button? ClearChoiceButton => _btnClearChoice;
        public IReadOnlyList<SubChoiceNodeControl> SubChoiceNodes => _subChoiceNodes;

        public event EventHandler<ChoiceDescriptor>? SubChoiceClicked;
        public event EventHandler? Cleared;
        public event EventHandler? SwapClicked;
        public event EventHandler? RestoreClicked;

        public ClassFeatureSlotCard(FeatureDisplayRow row) {
            Row = row ?? throw new ArgumentNullException(nameof(row));

            var choiceNodes = row.ChoiceNodes;
            bool hasAnyChoice = choiceNodes.Any(n => !n.IsForcedSingleOption && !string.IsNullOrWhiteSpace(n.Value));
            bool isSwapped = !string.IsNullOrWhiteSpace(row.SourceModificationId);

            Color accentColor = BuildTabPalette.RuleStrong;
            if (row.IsDeferred) {
                accentColor = BuildTabPalette.Steel;
            } else if (isSwapped) {
                accentColor = row.IsFeatureVariant ? BuildTabPalette.Steel : BuildTabPalette.Brass;
            }

            SuspendLayout();
            Font = AppFonts.Default;
            MinimumSize = new Size(220, 44);
            Margin = new Padding(0, 0, 0, 6);

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: true) {
                UseLeftAccentStyle = true,
                UseDashedLeftAccent = row.IsDeferred,
                LeftAccentWidth = 2,
                BaseBackColor = BuildTabPalette.BgCanvas,
                AccentColor = accentColor,
                IsSelected = hasAnyChoice
            };

            int cursorX = 10;
            const int titleY = 6;
            int titleRowBottom = titleY + 18;

            if (row.ReplacedFeatureNames.Count > 0) {
                _lblReplaced = new Label {
                    Name = "lblFeatureReplaced",
                    Text = string.Join(" + ", row.ReplacedFeatureNames),
                    Font = AppFonts.Scala(8.75f, FontStyle.Strikeout),
                    ForeColor = BuildTabPalette.InkFaint,
                    AutoSize = true,
                    Location = new Point(cursorX, titleY + 1)
                };
                Controls.Add(_lblReplaced);
                var repSize = _lblReplaced.PreferredSize;
                cursorX += repSize.Width + 2;
                titleRowBottom = Math.Max(titleRowBottom, titleY + 1 + repSize.Height);

                _lblArrow = new Label {
                    Name = "lblFeatureDiffArrow",
                    Text = "→",
                    Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                    ForeColor = (row.IsFeatureVariant || row.IsDeferred) ? BuildTabPalette.Steel : BuildTabPalette.Brass,
                    AutoSize = true,
                    Location = new Point(cursorX, titleY)
                };
                Controls.Add(_lblArrow);
                var arrowSize = _lblArrow.PreferredSize;
                cursorX += arrowSize.Width + 2;
                titleRowBottom = Math.Max(titleRowBottom, titleY + arrowSize.Height);
            }

            _lblTitle = new Label {
                Name = "lblFeatureTitle",
                Text = row.DisplayName,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                AutoSize = true,
                Location = new Point(cursorX, titleY)
            };
            Controls.Add(_lblTitle);
            var titleSize = _lblTitle.PreferredSize;
            cursorX += titleSize.Width + 6;
            titleRowBottom = Math.Max(titleRowBottom, titleY + titleSize.Height);

            if (row.CanSwap) {
                _btnSwap = new Button {
                    Name = "btnFeatureSwap",
                    Text = "⇄ Swap",
                    Font = AppFonts.Scala(8f, FontStyle.Regular),
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Padding = new Padding(3, 0, 3, 0),
                    Margin = new Padding(0),
                    Location = new Point(cursorX, titleY - 1),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                _btnSwap.FlatAppearance.BorderSize = 0;
                _btnSwap.FlatAppearance.MouseOverBackColor = BuildTabPalette.SelectedOptBg;
                _btnSwap.Click += (s, e) => SwapClicked?.Invoke(this, EventArgs.Empty);
                Controls.Add(_btnSwap);
                var swapSize = _btnSwap.PreferredSize;
                cursorX += swapSize.Width + 4;
                titleRowBottom = Math.Max(titleRowBottom, titleY - 1 + swapSize.Height);
            }

            if (row.CanRestore) {
                _btnRestore = new Button {
                    Name = "btnFeatureRestore",
                    Text = "↩",
                    Font = AppFonts.Scala(9.5f, FontStyle.Regular),
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Padding = new Padding(2, 0, 2, 0),
                    Margin = new Padding(0),
                    Location = new Point(cursorX, titleY - 2),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                _btnRestore.FlatAppearance.BorderSize = 0;
                _btnRestore.FlatAppearance.MouseOverBackColor = BuildTabPalette.SelectedOptBg;
                _btnRestore.Click += (s, e) => RestoreClicked?.Invoke(this, EventArgs.Empty);
                Controls.Add(_btnRestore);
                var restoreSize = _btnRestore.PreferredSize;
                cursorX += restoreSize.Width + 4;
                titleRowBottom = Math.Max(titleRowBottom, titleY - 2 + restoreSize.Height);
            }

            var (flow, nodes) = SubChoiceFlow.Build(
                choiceNodes,
                desc => SubChoiceClicked?.Invoke(this, desc));
            _subChoicesFlow = flow;
            _subChoiceNodes = nodes;

            if (hasAnyChoice) {
                _btnClearChoice = new Button {
                    Name = "btnClearChoice",
                    Text = "×",
                    Size = new Size(20, 20),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 4, 0, 2),
                    TabStop = false
                };
                _btnClearChoice.FlatAppearance.BorderSize = 0;
                _btnClearChoice.FlatAppearance.MouseOverBackColor = BuildTabPalette.SelectedOptBg;
                _btnClearChoice.Click += (s, e) => Cleared?.Invoke(this, EventArgs.Empty);
                _subChoicesFlow.Controls.Add(_btnClearChoice);
            }

            bool hasInlineNodes = nodes.Any(n => n.IsPillVisible || !string.IsNullOrWhiteSpace(n.State.ForcedInlineValue));
            int chromeReserve = (row.Warnings.Count > 0 ? 28 : 0) + 12;
            Width = Math.Max(hasInlineNodes ? 280 : 260, cursorX + chromeReserve);
            int contentWidth = Width - 20;

            int currentBottom = titleRowBottom;

            if (!string.IsNullOrWhiteSpace(row.SubheaderText)) {
                int subTop = currentBottom + 2;
                _lblSubheader = new Label {
                    Name = "lblFeatureSubheader",
                    Text = row.SubheaderText,
                    Font = AppFonts.Scala(8.25f, FontStyle.Italic),
                    ForeColor = BuildTabPalette.Steel,
                    Location = new Point(10, subTop),
                    AutoSize = true,
                    MaximumSize = new Size(contentWidth, 0)
                };
                Controls.Add(_lblSubheader);
                var subSize = _lblSubheader.GetPreferredSize(new Size(contentWidth, 0));
                currentBottom = subTop + subSize.Height;
            }

            if (!string.IsNullOrWhiteSpace(row.Description)) {
                int descTop = currentBottom + 4;
                _lblDescription = new Label {
                    Name = "lblFeatureDescription",
                    Text = row.Description,
                    Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                    ForeColor = BuildTabPalette.InkMuted,
                    Location = new Point(10, descTop),
                    AutoSize = true,
                    MaximumSize = new Size(contentWidth, 0)
                };
                Controls.Add(_lblDescription);
                var descSize = _lblDescription.GetPreferredSize(new Size(contentWidth, 0));
                currentBottom = descTop + descSize.Height;
            }

            _subChoicesFlow.MaximumSize = new Size(contentWidth, 0);
            var preferred = _subChoicesFlow.GetPreferredSize(new Size(contentWidth, 0));
            if (hasInlineNodes) {
                if (preferred.Width + 20 > Width) {
                    Width = preferred.Width + 20;
                    contentWidth = Width - 20;
                    if (_lblSubheader != null) {
                        _lblSubheader.MaximumSize = new Size(contentWidth, 0);
                    }
                    if (_lblDescription != null) {
                        _lblDescription.MaximumSize = new Size(contentWidth, 0);
                        var resizedDesc = _lblDescription.GetPreferredSize(new Size(contentWidth, 0));
                        currentBottom = _lblDescription.Top + resizedDesc.Height;
                    }
                    _subChoicesFlow.MaximumSize = new Size(contentWidth, 0);
                    preferred = _subChoicesFlow.GetPreferredSize(new Size(contentWidth, 0));
                }

                int flowTop = currentBottom + 6;
                _subChoicesFlow.Location = new Point(10, flowTop);
                Controls.Add(_subChoicesFlow);
                currentBottom = flowTop + preferred.Height;
            } else {
                _subChoicesFlow.Location = new Point(10, currentBottom + 4);
                _subChoicesFlow.Visible = false;
                Controls.Add(_subChoicesFlow);
            }

            Height = (hasInlineNodes || _lblDescription != null || _lblSubheader != null)
                ? Math.Max(44, currentBottom + 8)
                : 44;

            _chrome.SetWarnings(row.Warnings);

            ResumeLayout(true);
            PerformLayout();
        }
    }
}
