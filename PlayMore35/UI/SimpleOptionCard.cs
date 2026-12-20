using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class SimpleOptionCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly Label _lblTitle;
        private readonly Label _lblSubtitle;

        public CardChrome Chrome => _chrome;
        public string TitleText => _lblTitle.Text;
        public string SubtitleText => _lblSubtitle.Text;

        public SimpleOptionCard(string title, string? subtitle = null, IEnumerable<ValidationWarning>? warnings = null) {
            SuspendLayout();
            Font = AppFonts.Default;
            Size = new Size(210, string.IsNullOrWhiteSpace(subtitle) ? 44 : 64);
            Padding = new Padding(10, 8, 10, 8);
            Cursor = Cursors.Hand;

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: true) {
                BaseBackColor = CharacterTabPalette.BgCanvas
            };

            _lblTitle = new Label {
                Text = title ?? "",
                Font = new Font(AppFonts.Default, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Ink,
                Location = new Point(10, 8),
                Size = new Size(165, 20),
                AutoEllipsis = true
            };

            _lblSubtitle = new Label {
                Text = subtitle ?? "",
                ForeColor = CharacterTabPalette.InkMuted,
                Location = new Point(10, 30),
                Size = new Size(185, 24),
                AutoEllipsis = true,
                Visible = !string.IsNullOrWhiteSpace(subtitle)
            };

            Controls.Add(_lblTitle);
            Controls.Add(_lblSubtitle);

            _chrome.SetWarnings(warnings);
            CardChrome.WireClickForwarding(this, () => OnClick(EventArgs.Empty));

            ResumeLayout(false);
        }
    }
}
