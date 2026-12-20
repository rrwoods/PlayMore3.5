using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class ManeuverCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _lblLevelType;
        private readonly Label _lblTitle;
        private readonly Label _lblDiscipline;
        private readonly Label _lblDescription;

        public SubsystemElement Element { get; }
        public CardChrome Chrome => _chrome;
        public string TitleText => _lblTitle.Text;
        public string DisciplineText => _lblDiscipline.Text;
        public string LevelTypeText => _lblLevelType.Text;

        public event EventHandler? ClearRequested;

        public ManeuverCard(
            SubsystemElement element,
            IReadOnlyList<ValidationWarning>? warnings = null,
            bool showClearButton = false) {
            Element = element ?? throw new ArgumentNullException(nameof(element));
            var typeColors = ManeuverDisplayHelper.GetTypeColors(element);

            SuspendLayout();
            Font = AppFonts.Default;
            Size = new Size(216, 152);
            Cursor = Cursors.Hand;

            _chrome = new CardChrome(this, showClearButton: showClearButton, showWarningBadge: true) {
                AccentColor = typeColors.Primary,
                BaseBackColor = CharacterTabPalette.BgInput,
                IsClearButtonVisible = showClearButton
            };
            _chrome.ClearClicked += (s, e) => ClearRequested?.Invoke(this, EventArgs.Empty);

            int level = ManeuverDisplayHelper.GetLevel(element);
            string typeLabel = ManeuverDisplayHelper.GetDisplayTypeLabel(element);
            _lblLevelType = new Label {
                Text = level > 0 ? $"Lv {level} · {typeLabel}" : typeLabel,
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = typeColors.Primary,
                BackColor = typeColors.PillBack,
                AutoSize = true,
                Padding = new Padding(4, 1, 4, 1),
                Location = new Point(10, 10)
            };

            _lblTitle = new Label {
                Text = element.Name,
                Font = new Font(AppFonts.Default, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Ink,
                Location = new Point(10, 32),
                Size = new Size(192, 20),
                AutoEllipsis = true
            };

            _lblDiscipline = new Label {
                Text = ManeuverDisplayHelper.GetDiscipline(element),
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.Steel,
                Location = new Point(10, 52),
                Size = new Size(192, 18),
                AutoEllipsis = true
            };

            string desc = ManeuverDisplayHelper.GetDescription(element);
            _lblDescription = new Label {
                Text = string.IsNullOrWhiteSpace(desc) ? "No description available." : desc,
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.InkMuted,
                Location = new Point(10, 72),
                Size = new Size(196, 70),
                AutoEllipsis = true
            };

            Controls.Add(_lblLevelType);
            Controls.Add(_lblTitle);
            Controls.Add(_lblDiscipline);
            Controls.Add(_lblDescription);

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(false);
        }
    }
}
