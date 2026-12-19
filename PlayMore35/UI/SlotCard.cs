using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI {
    public class SlotCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _lblSlotKind;
        private readonly Label _lblValue;

        public CardChrome Chrome => _chrome;
        public string SlotLabel => _lblSlotKind.Text;
        public string ValueText => _lblValue.Text;
        public bool IsFilled { get; }

        public ProgressionSlotKey? FeatSlotKey { get; }
        public SubsystemProgressionSlotDescriptor? SubsystemGroup { get; }
        public string ElementType { get; }
        public int SlotIndex { get; }
        public bool IsSwap { get; }

        public event EventHandler? ClearRequested;

        public SlotCard(
            string slotLabel,
            string? value,
            string placeholder,
            IReadOnlyList<ValidationWarning>? warnings = null,
            ProgressionSlotKey? featSlotKey = null,
            SubsystemProgressionSlotDescriptor? subsystemGroup = null,
            int slotIndex = 0,
            bool isSwap = false) {
            FeatSlotKey = featSlotKey;
            SubsystemGroup = subsystemGroup;
            ElementType = subsystemGroup?.ElementType ?? "feat";
            SlotIndex = slotIndex;
            IsSwap = isSwap;
            IsFilled = !string.IsNullOrWhiteSpace(value);

            SuspendLayout();
            Font = AppFonts.Default;
            Size = new Size(220, 56);
            Margin = new Padding(4);
            Cursor = Cursors.Hand;

            _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: true) {
                IsSelected = IsFilled,
                IsClearButtonVisible = IsFilled
            };
            _chrome.ClearClicked += (s, e) => ClearRequested?.Invoke(this, EventArgs.Empty);

            _lblSlotKind = new Label {
                Text = slotLabel ?? "",
                Font = AppFonts.Scala(8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(10, 7),
                Size = new Size(168, 16),
                AutoEllipsis = true
            };

            _lblValue = new Label {
                Text = IsFilled ? value! : placeholder,
                Font = IsFilled ? AppFonts.Scala(9.5f, FontStyle.Bold) : AppFonts.Scala(9f, FontStyle.Italic),
                ForeColor = IsFilled ? Color.FromArgb(15, 23, 42) : Color.FromArgb(148, 163, 184),
                Location = new Point(10, 26),
                Size = new Size(188, 22),
                AutoEllipsis = true
            };

            Controls.Add(_lblSlotKind);
            Controls.Add(_lblValue);

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(false);
        }

        public void TriggerClick() {
            OnClick(EventArgs.Empty);
        }
    }
}
