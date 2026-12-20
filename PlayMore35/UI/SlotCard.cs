using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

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
            bool isSwap = false,
            SubsystemElement? element = null) {
            FeatSlotKey = featSlotKey;
            SubsystemGroup = subsystemGroup;
            ElementType = subsystemGroup?.ElementType ?? "feat";
            SlotIndex = slotIndex;
            IsSwap = isSwap;
            IsFilled = !string.IsNullOrWhiteSpace(value);

            SuspendLayout();
            Font = AppFonts.Default;
            Margin = new Padding(4);
            Cursor = Cursors.Hand;

            if (IsFilled && element != null) {
                var typeColors = ManeuverDisplayHelper.GetTypeColors(element);
                Size = new Size(216, 152);

                _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: true) {
                    AccentColor = typeColors.Primary,
                    BaseBackColor = CharacterTabPalette.BgInput,
                    IsClearButtonVisible = true
                };
                _chrome.ClearClicked += (s, e) => ClearRequested?.Invoke(this, EventArgs.Empty);

                int level = ManeuverDisplayHelper.GetLevel(element);
                string typeLabel = isSwap ? $"SWAP · {ManeuverDisplayHelper.GetDisplayTypeLabel(element)}" : ManeuverDisplayHelper.GetDisplayTypeLabel(element);
                _lblSlotKind = new Label {
                    Text = level > 0 ? $"Lv {level} · {typeLabel}" : typeLabel,
                    Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                    ForeColor = typeColors.Primary,
                    BackColor = typeColors.PillBack,
                    AutoSize = true,
                    Padding = new Padding(4, 1, 4, 1),
                    Location = new Point(10, 10)
                };

                _lblValue = new Label {
                    Text = value!,
                    Font = new Font(AppFonts.Default, FontStyle.Bold),
                    ForeColor = CharacterTabPalette.Ink,
                    Location = new Point(10, 32),
                    Size = new Size(192, 20),
                    AutoEllipsis = true
                };

                var lblDiscipline = new Label {
                    Text = ManeuverDisplayHelper.GetDiscipline(element),
                    Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                    ForeColor = CharacterTabPalette.Steel,
                    Location = new Point(10, 52),
                    Size = new Size(192, 18),
                    AutoEllipsis = true
                };

                string desc = ManeuverDisplayHelper.GetDescription(element);
                var lblDescription = new Label {
                    Text = string.IsNullOrWhiteSpace(desc) ? "No description available." : desc,
                    Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                    ForeColor = CharacterTabPalette.InkMuted,
                    Location = new Point(10, 72),
                    Size = new Size(196, 70),
                    AutoEllipsis = true
                };

                Controls.Add(_lblSlotKind);
                Controls.Add(_lblValue);
                Controls.Add(lblDiscipline);
                Controls.Add(lblDescription);
            } else if (!IsFilled) {
                Size = new Size(216, 86);

                _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: true) {
                    UseDashedEmptyStyle = true,
                    BaseBackColor = CharacterTabPalette.AmberBg,
                    IsClearButtonVisible = false
                };
                _chrome.ClearClicked += (s, e) => ClearRequested?.Invoke(this, EventArgs.Empty);

                _lblSlotKind = new Label {
                    Text = (slotLabel ?? "").ToUpperInvariant(),
                    Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                    ForeColor = CharacterTabPalette.InkMuted,
                    Location = new Point(10, 16),
                    Size = new Size(188, 16),
                    AutoEllipsis = true
                };

                _lblValue = new Label {
                    Text = $"+ {placeholder}",
                    Font = AppFonts.Scala(9.5f, FontStyle.Bold | FontStyle.Italic),
                    ForeColor = CharacterTabPalette.Brass,
                    Location = new Point(10, 38),
                    Size = new Size(192, 22),
                    AutoEllipsis = true
                };

                Controls.Add(_lblSlotKind);
                Controls.Add(_lblValue);
            } else {
                Size = new Size(216, 62);

                _chrome = new CardChrome(this, showClearButton: true, showWarningBadge: true) {
                    AccentColor = CharacterTabPalette.Steel,
                    BaseBackColor = CharacterTabPalette.BgInput,
                    IsClearButtonVisible = true
                };
                _chrome.ClearClicked += (s, e) => ClearRequested?.Invoke(this, EventArgs.Empty);

                _lblSlotKind = new Label {
                    Text = (slotLabel ?? "").ToUpperInvariant(),
                    Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                    ForeColor = CharacterTabPalette.InkMuted,
                    Location = new Point(10, 10),
                    Size = new Size(168, 16),
                    AutoEllipsis = true
                };

                _lblValue = new Label {
                    Text = value!,
                    Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                    ForeColor = CharacterTabPalette.Ink,
                    Location = new Point(10, 28),
                    Size = new Size(188, 22),
                    AutoEllipsis = true
                };

                Controls.Add(_lblSlotKind);
                Controls.Add(_lblValue);
            }

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(false);
        }

        public void TriggerClick() {
            OnClick(EventArgs.Empty);
        }
    }
}
