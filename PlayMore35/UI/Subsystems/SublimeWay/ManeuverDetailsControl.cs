using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class ManeuverDetailsControl : UserControl {
        private static readonly Color BrandBlue = Color.FromArgb(0, 90, 158);
        private static readonly Color TextMain = Color.FromArgb(15, 23, 42);
        private static readonly Color TextSub = Color.FromArgb(51, 65, 85);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color BorderSoft = Color.FromArgb(226, 232, 240);
        private static readonly Color WarnText = Color.FromArgb(180, 83, 9);
        private static readonly Color WarnBackground = Color.FromArgb(254, 243, 199);

        private readonly Label _lblEmpty;
        private readonly Panel _contentPanel;
        private readonly Label _lblKicker;
        private readonly Label _lblTitle;
        private readonly Label _lblSubtitle;
        private readonly Label _lblMetadata;
        private readonly Panel _metaDivider;
        private readonly Label _lblWarnings;
        private readonly Label _lblDescription;
        private readonly Label _lblSource;

        public bool HasElement { get; private set; }
        public string KickerText => _lblKicker.Text;
        public string TitleText => _lblTitle.Text;
        public Color TitleColor => _lblTitle.ForeColor;
        public string SubtitleText => _lblSubtitle.Text;
        public string MetadataText => _lblMetadata.Text;
        public string SourceText => _lblSource.Text;
        public string WarningsText => _lblWarnings.Text;
        public string DescriptionText => _lblDescription.Text;

        public ManeuverDetailsControl() {
            Font = AppFonts.Default;
            BackColor = Color.White;
            Padding = new Padding(14);
            AutoScroll = true;

            const int contentWidth = 260;

            _lblEmpty = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                ForeColor = TextMuted,
                Font = AppFonts.Scala(8.5f),
                Text = "Select a maneuver or stance card to view full rules text."
            };

            _contentPanel = new Panel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Visible = false
            };

            _lblKicker = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 4),
                ForeColor = TextMuted,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold)
            };

            _lblTitle = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                Padding = new Padding(0, 0, 0, 2),
                ForeColor = BrandBlue,
                Font = AppFonts.Scala(11.5f, FontStyle.Bold)
            };

            _lblSubtitle = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                Padding = new Padding(0, 0, 0, 6),
                ForeColor = TextMuted,
                Font = AppFonts.Scala(8.5f)
            };

            _lblMetadata = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                Padding = new Padding(0, 0, 0, 8),
                ForeColor = TextSub,
                Font = AppFonts.Scala(8f)
            };

            _metaDivider = new Panel {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = BorderSoft
            };

            _lblWarnings = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                Padding = new Padding(6, 4, 6, 4),
                Margin = new Padding(0, 8, 0, 4),
                BackColor = WarnBackground,
                ForeColor = WarnText,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                Visible = false
            };

            _lblDescription = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                Padding = new Padding(0, 8, 0, 0),
                ForeColor = TextMain,
                Font = AppFonts.Scala(8.5f)
            };

            _lblSource = new Label {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                MaximumSize = new Size(contentWidth, 0),
                Padding = new Padding(0, 6, 0, 0),
                ForeColor = TextMuted,
                Font = AppFonts.Scala(7.5f),
                Visible = false
            };

            var scrollBody = new Panel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White
            };

            _contentPanel.Controls.Add(_lblDescription);
            _contentPanel.Controls.Add(_lblWarnings);
            _contentPanel.Controls.Add(_metaDivider);
            _contentPanel.Controls.Add(_lblMetadata);
            _contentPanel.Controls.Add(_lblSubtitle);
            _contentPanel.Controls.Add(_lblTitle);
            _contentPanel.Controls.Add(_lblKicker);

            scrollBody.Controls.Add(_contentPanel);
            scrollBody.Controls.Add(_lblEmpty);

            AutoScroll = false;
            Controls.Add(scrollBody);
            Controls.Add(_lblSource);
        }

        public void SetManeuver(SubsystemElement? element, IReadOnlyList<ValidationWarning>? warnings = null) {
            if (element == null) {
                HasElement = false;
                _lblEmpty.Visible = true;
                _contentPanel.Visible = false;
                _lblKicker.Text = "";
                _lblTitle.Text = "";
                _lblSubtitle.Text = "";
                _lblMetadata.Text = "";
                _lblSource.Text = "";
                _lblSource.Visible = false;
                _lblWarnings.Text = "";
                _lblWarnings.Visible = false;
                _lblDescription.Text = "";
                return;
            }

            HasElement = true;
            _lblEmpty.Visible = false;
            _contentPanel.Visible = true;

            bool isStance = string.Equals(element.Type, "Stance", StringComparison.OrdinalIgnoreCase);
            _lblKicker.Text = isStance ? "STANCE DETAILS" : "MANEUVER DETAILS";
            _lblTitle.Text = element.Name;

            string discipline = ManeuverDisplayHelper.GetDiscipline(element);
            int level = ManeuverDisplayHelper.GetLevel(element);
            string displayType = ManeuverDisplayHelper.GetDisplayTypeLabel(element);
            _lblSubtitle.Text = $"{discipline} · Level {level} {displayType}".Trim();

            string prereq = ManeuverDisplayHelper.GetPrerequisites(element);
            _lblMetadata.Text = !string.IsNullOrEmpty(prereq) ? $"Prereq: {prereq}" : "";
            _lblMetadata.Visible = !string.IsNullOrEmpty(prereq);

            string sourceText = ManeuverDisplayHelper.GetSourceText(element);
            _lblSource.Text = sourceText;
            _lblSource.Visible = !string.IsNullOrEmpty(sourceText);

            var warnList = warnings ?? Array.Empty<ValidationWarning>();
            if (warnList.Count > 0) {
                _lblWarnings.Text = string.Join("\n", warnList.Select(w => $"⚠ {w.Message}"));
                _lblWarnings.Visible = true;
            } else {
                _lblWarnings.Text = "";
                _lblWarnings.Visible = false;
            }

            _lblDescription.Text = ManeuverDisplayHelper.GetDescription(element);
        }
    }
}
