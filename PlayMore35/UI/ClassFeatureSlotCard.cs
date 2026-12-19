using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class ClassFeatureSlotCard : UserControl {
        private readonly ICharacterSession _session;
        private readonly CardChrome _chrome;
        private readonly Label _lblHeader;
        private readonly Label _lblTitle;
        private readonly FlowLayoutPanel _subChoicesFlow;
        private readonly IReadOnlyList<SubChoiceNodeControl> _subChoiceNodes;

        public CardChrome Chrome => _chrome;
        public ClassFeatureSlotDescriptor FeatureSlot { get; }
        public IReadOnlyList<SubChoiceNodeControl> SubChoiceNodes => _subChoiceNodes;

        public event EventHandler<ChoiceDescriptor>? SubChoiceClicked;
        public event EventHandler? Cleared;

        public ClassFeatureSlotCard(
            ICharacterSession session,
            ClassFeatureSlotDescriptor featureSlot,
            IReadOnlyList<ResolvedChoiceNode> choiceNodes) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            FeatureSlot = featureSlot ?? throw new ArgumentNullException(nameof(featureSlot));

            bool hasAnyChoice = choiceNodes != null && choiceNodes.Any(n => !n.IsForcedSingleOption && !string.IsNullOrWhiteSpace(n.Value));

            SuspendLayout();
            Font = AppFonts.Default;
            Width = 240;
            MinimumSize = new Size(220, 56);
            Margin = new Padding(4);

            _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: false) {
                IsSelected = hasAnyChoice,
                IsClearButtonVisible = hasAnyChoice
            };
            _chrome.ClearClicked += (s, e) => {
                _session.ClearClassFeatureChoice(FeatureSlot.Slot, FeatureSlot.FeatureId);
                Cleared?.Invoke(this, EventArgs.Empty);
            };

            _lblHeader = new Label {
                Text = $"{FeatureSlot.ClassName} {FeatureSlot.ClassLevel}",
                Font = AppFonts.Scala(8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(10, 7),
                Size = new Size(180, 16),
                AutoEllipsis = true
            };

            _lblTitle = new Label {
                Text = FeatureSlot.FeatureId,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(10, 25),
                Size = new Size(216, 20),
                AutoEllipsis = true
            };

            var (flow, nodes) = SubChoiceFlow.Build(
                choiceNodes ?? Array.Empty<ResolvedChoiceNode>(),
                desc => SubChoiceClicked?.Invoke(this, desc));
            _subChoicesFlow = flow;
            _subChoiceNodes = nodes;
            _subChoicesFlow.Location = new Point(10, 47);
            _subChoicesFlow.MaximumSize = new Size(Width - 20, 0);

            Controls.Add(_lblHeader);
            Controls.Add(_lblTitle);
            Controls.Add(_subChoicesFlow);

            var preferred = _subChoicesFlow.GetPreferredSize(new Size(Width - 20, 0));
            Height = Math.Max(56, 47 + preferred.Height + 8);

            ResumeLayout(false);
        }
    }
}
