using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class FeatSlotCard : UserControl {
        private readonly ICharacterSession _session;
        private readonly CardChrome _chrome;
        private readonly Label _lblSlotKind;
        private readonly Label _lblValue;
        private readonly FlowLayoutPanel? _subChoicesFlow;
        private readonly IReadOnlyList<SubChoiceNodeControl> _subChoiceNodes;

        public CardChrome Chrome => _chrome;
        public string SlotLabel => _lblSlotKind.Text;
        public string ValueText => _lblValue.Text;
        public bool IsFilled { get; }
        public ProgressionSlotKey FeatSlotKey { get; }
        public IReadOnlyList<SubChoiceNodeControl> SubChoiceNodes => _subChoiceNodes;

        public event EventHandler<ChoiceDescriptor>? SubChoiceClicked;
        public event EventHandler? Cleared;

        public FeatSlotCard(
            ICharacterSession session,
            ProgressionSlotKey featSlotKey,
            string slotLabel,
            string? value,
            string placeholder,
            IReadOnlyList<ValidationWarning>? warnings,
            IReadOnlyList<ResolvedChoiceNode>? choiceNodes) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            FeatSlotKey = featSlotKey ?? throw new ArgumentNullException(nameof(featSlotKey));
            IsFilled = !string.IsNullOrWhiteSpace(value);

            SuspendLayout();
            Font = AppFonts.Default;
            Width = 240;
            MinimumSize = new Size(220, 56);
            Margin = new Padding(4);
            Cursor = Cursors.Hand;

            _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: true) {
                IsSelected = IsFilled,
                IsClearButtonVisible = IsFilled
            };
            _chrome.ClearClicked += (s, e) => {
                _session.ClearFeat(FeatSlotKey);
                Cleared?.Invoke(this, EventArgs.Empty);
            };

            _lblSlotKind = new Label {
                Text = slotLabel ?? "",
                Font = AppFonts.Scala(8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(10, 7),
                Size = new Size(180, 16),
                AutoEllipsis = true
            };

            _lblValue = new Label {
                Text = IsFilled ? value! : placeholder,
                Font = IsFilled ? AppFonts.Scala(9.5f, FontStyle.Bold) : AppFonts.Scala(9f, FontStyle.Italic),
                ForeColor = IsFilled ? Color.FromArgb(15, 23, 42) : Color.FromArgb(148, 163, 184),
                Location = new Point(10, 26),
                Size = new Size(216, 20),
                AutoEllipsis = true
            };

            Controls.Add(_lblSlotKind);
            Controls.Add(_lblValue);

            if (choiceNodes != null && choiceNodes.Count > 0) {
                var (flow, nodes) = SubChoiceFlow.Build(choiceNodes, desc => SubChoiceClicked?.Invoke(this, desc));
                _subChoicesFlow = flow;
                _subChoiceNodes = nodes;
                _subChoicesFlow.Location = new Point(10, 48);
                _subChoicesFlow.MaximumSize = new Size(Width - 20, 0);
                Controls.Add(_subChoicesFlow);

                var preferred = _subChoicesFlow.GetPreferredSize(new Size(Width - 20, 0));
                Height = Math.Max(56, 48 + preferred.Height + 8);
            } else {
                _subChoiceNodes = Array.Empty<SubChoiceNodeControl>();
                Height = 56;
            }

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(false);
        }

        public void TriggerClick() => OnClick(EventArgs.Empty);
    }
}
