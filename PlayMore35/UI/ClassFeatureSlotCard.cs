using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;

namespace PlayMore35.UI {
    public class ClassFeatureSlotCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _lblHeader;
        private readonly Label _lblTitle;
        private readonly Label? _lblDescription;
        private readonly FlowLayoutPanel _subChoicesFlow;
        private readonly IReadOnlyList<SubChoiceNodeControl> _subChoiceNodes;

        public CardChrome Chrome => _chrome;
        public GrantedClassFeature GrantedFeature { get; }
        public string DescriptionText => _lblDescription?.Text ?? "";
        public IReadOnlyList<SubChoiceNodeControl> SubChoiceNodes => _subChoiceNodes;

        public event EventHandler<ChoiceDescriptor>? SubChoiceClicked;
        public event EventHandler? Cleared;

        public ClassFeatureSlotCard(
            GrantedClassFeature grantedFeature,
            IReadOnlyList<ResolvedChoiceNode> choiceNodes) {
            GrantedFeature = grantedFeature ?? throw new ArgumentNullException(nameof(grantedFeature));

            bool hasAnyChoice = choiceNodes != null && choiceNodes.Any(n => !n.IsForcedSingleOption && !string.IsNullOrWhiteSpace(n.Value));

            SuspendLayout();
            Font = AppFonts.Default;
            MinimumSize = new Size(220, 44);
            Margin = new Padding(0, 0, 0, 6);

            _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: false) {
                UseLeftAccentStyle = true,
                LeftAccentWidth = 2,
                BaseBackColor = BuildTabPalette.BgCanvas,
                AccentColor = BuildTabPalette.RuleStrong,
                IsSelected = hasAnyChoice,
                IsClearButtonVisible = hasAnyChoice
            };
            _chrome.ClearClicked += (s, e) => Cleared?.Invoke(this, EventArgs.Empty);

            _lblHeader = new Label {
                Text = $"{GrantedFeature.ClassName} {GrantedFeature.ClassLevel}".ToUpperInvariant(),
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                Location = new Point(10, 4),
                Size = new Size(190, 14),
                AutoEllipsis = true
            };

            string title = !string.IsNullOrWhiteSpace(GrantedFeature.ClassFeature.Name)
                ? GrantedFeature.ClassFeature.Name
                : GrantedFeature.ClassFeature.Id;
            _lblTitle = new Label {
                Text = title,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                Location = new Point(10, 19),
                Size = new Size(190, 20),
                AutoEllipsis = true
            };

            var (flow, nodes) = SubChoiceFlow.Build(
                choiceNodes ?? Array.Empty<ResolvedChoiceNode>(),
                desc => SubChoiceClicked?.Invoke(this, desc));
            _subChoicesFlow = flow;
            _subChoiceNodes = nodes;

            bool hasInlineNodes = nodes.Any(n => n.IsPillVisible || !string.IsNullOrWhiteSpace(n.State.ForcedInlineValue));
            Width = hasInlineNodes ? 280 : 240;
            int contentWidth = Width - 20;
            int headerWidth = Width - 36;
            _lblHeader.Width = headerWidth;
            _lblTitle.Width = headerWidth;

            Controls.Add(_lblHeader);
            Controls.Add(_lblTitle);

            int currentBottom = _lblTitle.Bottom;

            string description = GrantedFeature.ClassFeature.Description;
            if (!string.IsNullOrWhiteSpace(description)) {
                int descTop = currentBottom + 4;
                _lblDescription = new Label {
                    Text = description,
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
                    _lblHeader.Width = Width - 36;
                    _lblTitle.Width = Width - 36;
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

            Height = (hasInlineNodes || _lblDescription != null)
                ? Math.Max(44, currentBottom + 8)
                : 44;

            ResumeLayout(true);
            PerformLayout();
        }
    }
}
