using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class DetailedOptionCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _lblTitle;
        private readonly Label _lblMetadata;
        private readonly Label _lblDescription;

        public CardChrome Chrome => _chrome;
        public string TitleText => _lblTitle.Text;
        public string MetadataText => _lblMetadata.Text;
        public string DescriptionText => _lblDescription.Text;

        public DetailedOptionCard(
            string title,
            string? metadata = null,
            string? description = null,
            IEnumerable<ValidationWarning>? warnings = null,
            Color? accentColor = null) {
            SuspendLayout();
            Font = AppFonts.Default;
            Size = new Size(220, 136);
            Padding = new Padding(10, 10, 10, 8);
            Cursor = Cursors.Hand;

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: true) {
                AccentColor = accentColor ?? CharacterTabPalette.Crimson,
                BaseBackColor = CharacterTabPalette.BgCanvas
            };

            _lblTitle = new Label {
                Text = title ?? "",
                Font = new Font(AppFonts.Default, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Ink,
                Location = new Point(10, 10),
                Size = new Size(176, 20),
                AutoEllipsis = true
            };

            _lblMetadata = new Label {
                Text = metadata ?? "",
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.Steel,
                Location = new Point(10, 32),
                Size = new Size(196, 18),
                AutoEllipsis = true,
                Visible = !string.IsNullOrWhiteSpace(metadata)
            };

            int descTop = _lblMetadata.Visible ? 52 : 34;
            _lblDescription = new Label {
                Text = string.IsNullOrWhiteSpace(description) ? "No description available." : description!,
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.InkMuted,
                Location = new Point(10, descTop),
                Size = new Size(198, Height - descTop - 8),
                AutoEllipsis = true
            };

            Controls.Add(_lblTitle);
            Controls.Add(_lblMetadata);
            Controls.Add(_lblDescription);

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(false);
        }
    }
}
