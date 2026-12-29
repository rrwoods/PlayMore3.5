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
            MinimumSize = new Size(220, 48);
            Margin = new Padding(0, 0, 0, 6);
            Cursor = Cursors.Hand;

            _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: true) {
                UseLeftAccentStyle = true,
                LeftAccentWidth = 3,
                BaseBackColor = IsFilled ? BuildTabPalette.BgTint : BuildTabPalette.ForestBg,
                AccentColor = IsFilled ? BuildTabPalette.Crimson : BuildTabPalette.ForestBorder,
                IsSelected = IsFilled,
                IsClearButtonVisible = IsFilled
            };
            _chrome.ClearClicked += (s, e) => {
                _session.ClearFeat(FeatSlotKey);
                Cleared?.Invoke(this, EventArgs.Empty);
            };

            _lblSlotKind = new Label {
                Text = (slotLabel ?? "").ToUpperInvariant(),
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                Location = new Point(10, 6),
                Size = new Size(162, 14),
                AutoEllipsis = true
            };

            _lblValue = new Label {
                Text = IsFilled ? value! : placeholder,
                Font = IsFilled ? AppFonts.Scala(9.5f, FontStyle.Bold) : AppFonts.Scala(9f, FontStyle.Italic),
                ForeColor = IsFilled ? BuildTabPalette.Ink : BuildTabPalette.Forest,
                Location = new Point(10, 21),
                Size = new Size(162, 20),
                AutoEllipsis = true
            };

            Controls.Add(_lblSlotKind);
            Controls.Add(_lblValue);

            if (choiceNodes != null && choiceNodes.Count > 0) {
                var (flow, nodes) = SubChoiceFlow.Build(choiceNodes, desc => SubChoiceClicked?.Invoke(this, desc));
                _subChoicesFlow = flow;
                _subChoiceNodes = nodes;
                _subChoicesFlow.Location = new Point(176, 10);
                _subChoicesFlow.MaximumSize = new Size(220, 0);
                Controls.Add(_subChoicesFlow);

                var preferred = _subChoicesFlow.GetPreferredSize(new Size(220, 0));
                Width = Math.Max(260, 176 + preferred.Width + 30);
                Height = Math.Max(48, preferred.Height + 18);
            } else {
                _subChoiceNodes = Array.Empty<SubChoiceNodeControl>();
                Width = 240;
                Height = 48;
            }

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(true);
            PerformLayout();
        }

        public void TriggerClick() => OnClick(EventArgs.Empty);
    }

    public class ReservedFeatSlotCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _lblSlotKind;
        private readonly Label _lblReservedBy;

        public CardChrome Chrome => _chrome;
        public ReservedFeatSlotRow Row { get; }
        public string SlotLabel => _lblSlotKind.Text;
        public string ReservedByText => _lblReservedBy.Text;

        public ReservedFeatSlotCard(ReservedFeatSlotRow row) {
            Row = row ?? throw new ArgumentNullException(nameof(row));

            SuspendLayout();
            Font = AppFonts.Default;
            MinimumSize = new Size(220, 48);
            Size = new Size(240, 48);
            Margin = new Padding(0, 0, 0, 6);
            Cursor = Cursors.Default;

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: false) {
                UseLeftAccentStyle = true,
                UseDashedLeftAccent = true,
                LeftAccentWidth = 3,
                BaseBackColor = BuildTabPalette.BgTint,
                AccentColor = BuildTabPalette.Steel
            };

            _lblSlotKind = new Label {
                Name = "lblReservedFeatSlotKind",
                Text = (row.SlotLabel ?? "").ToUpperInvariant(),
                Font = AppFonts.Scala(7.5f, FontStyle.Bold | FontStyle.Strikeout),
                ForeColor = BuildTabPalette.InkMuted,
                Location = new Point(10, 6),
                Size = new Size(220, 14),
                AutoEllipsis = true
            };

            _lblReservedBy = new Label {
                Name = "lblReservedFeatBy",
                Text = row.ReservedByText,
                Font = AppFonts.Scala(8.75f, FontStyle.Italic),
                ForeColor = BuildTabPalette.InkMuted,
                Location = new Point(10, 21),
                Size = new Size(220, 20),
                AutoEllipsis = true
            };

            Controls.Add(_lblSlotKind);
            Controls.Add(_lblReservedBy);

            ResumeLayout(true);
            PerformLayout();
        }
    }
}
