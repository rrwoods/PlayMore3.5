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
                BaseBackColor = CharacterTabPalette.BgCanvas,
                AccentColor = CharacterTabPalette.RuleStrong,
                IsSelected = hasAnyChoice,
                IsClearButtonVisible = hasAnyChoice
            };
            _chrome.ClearClicked += (s, e) => Cleared?.Invoke(this, EventArgs.Empty);

            _lblHeader = new Label {
                Text = $"{GrantedFeature.ClassName} {GrantedFeature.ClassLevel}".ToUpperInvariant(),
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.InkMuted,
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
                ForeColor = CharacterTabPalette.Ink,
                Location = new Point(10, 19),
                Size = new Size(190, 20),
                AutoEllipsis = true
            };

            var (flow, nodes) = SubChoiceFlow.Build(
                choiceNodes ?? Array.Empty<ResolvedChoiceNode>(),
                desc => SubChoiceClicked?.Invoke(this, desc));
            _subChoicesFlow = flow;
            _subChoiceNodes = nodes;
            _subChoicesFlow.Location = new Point(206, 8);
            _subChoicesFlow.MaximumSize = new Size(210, 0);

            Controls.Add(_lblHeader);
            Controls.Add(_lblTitle);
            Controls.Add(_subChoicesFlow);

            var preferred = _subChoicesFlow.GetPreferredSize(new Size(210, 0));
            bool hasInlineNodes = nodes.Any(n => n.IsPillVisible || !string.IsNullOrWhiteSpace(n.State.ForcedInlineValue));
            Width = hasInlineNodes ? Math.Max(260, 206 + preferred.Width + 28) : 240;
            int baseHeight = Math.Max(44, preferred.Height + 16);

            string description = GrantedFeature.ClassFeature.Description;
            if (!string.IsNullOrWhiteSpace(description)) {
                int descTop = (hasInlineNodes ? Math.Max(_lblTitle.Bottom, 8 + preferred.Height) : _lblTitle.Bottom) + 4;
                int descWidth = Width - 20;
                _lblDescription = new Label {
                    Text = description,
                    Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                    ForeColor = CharacterTabPalette.InkMuted,
                    Location = new Point(10, descTop),
                    AutoSize = true,
                    MaximumSize = new Size(descWidth, 0)
                };
                Controls.Add(_lblDescription);
                var descSize = _lblDescription.GetPreferredSize(new Size(descWidth, 0));
                Height = Math.Max(baseHeight, descTop + descSize.Height + 8);
            } else {
                Height = baseHeight;
            }

            ResumeLayout(true);
            PerformLayout();
        }
    }
}
