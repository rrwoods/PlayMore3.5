using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Displays character name, gender/race/classes, alignment/size/type, and languages
    /// at the top of the Non-Combat column.
    /// </summary>
    public class IdentityBlockControl : UserControl {
        private readonly Label _nameLabel;
        private readonly Label _raceClassLabel;
        private readonly Label _alignmentSizeTypeLabel;
        private readonly Label _languagesLabel;
        private string _rawRaceClassText = "";

        public Label NameLabel => _nameLabel;
        public Label RaceClassLabel => _raceClassLabel;
        public Label AlignmentSizeTypeLabel => _alignmentSizeTypeLabel;
        public Label LanguagesLabel => _languagesLabel;

        public IdentityBlockControl() {
            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 0, 0, 10);

            _nameLabel = new Label {
                Name = "lblIdentityName",
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = AppFonts.Scala(12f, FontStyle.Bold),
                ForeColor = BuildTabPalette.CrimsonDark,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 0, 2)
            };

            _raceClassLabel = new Label {
                Name = "lblIdentityRaceClass",
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = AppFonts.Scala(9.25f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = false,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 0, 1)
            };

            _alignmentSizeTypeLabel = new Label {
                Name = "lblIdentityAlignmentSizeType",
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = AppFonts.Scala(9f),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 0, 2)
            };

            _languagesLabel = new Label {
                Name = "lblIdentityLanguages",
                AutoSize = true,
                Dock = DockStyle.Top,
                Font = AppFonts.Scala(8.75f),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };

            // Add bottom-first so Dock = Top stacks Name -> RaceClass -> AlignmentSizeType -> Languages.
            Controls.Add(_languagesLabel);
            Controls.Add(_alignmentSizeTypeLabel);
            Controls.Add(_raceClassLabel);
            Controls.Add(_nameLabel);

            SizeChanged += (s, e) => UpdateLabelWrapWidths();
            ParentChanged += (s, e) => UpdateLabelWrapWidths();

            ResumeLayout(performLayout: true);
        }

        private void UpdateLabelWrapWidths() {
            if (Parent == null || ClientSize.Width <= 0) {
                return;
            }

            int maxWidth = Math.Max(80, ClientSize.Width - Padding.Horizontal);
            SetLabelMaxWidth(_nameLabel, maxWidth);
            SetLabelMaxWidth(_raceClassLabel, maxWidth);
            SetLabelMaxWidth(_alignmentSizeTypeLabel, maxWidth);
            SetLabelMaxWidth(_languagesLabel, maxWidth);

            int raceClassTextWidth = Math.Max(80, maxWidth - _raceClassLabel.Padding.Horizontal);
            string wrapped = WrapTextAtSpacesAndZwsp(_rawRaceClassText, _raceClassLabel.Font, raceClassTextWidth);
            if (_raceClassLabel.Text != wrapped) {
                _raceClassLabel.Text = wrapped;
            }
        }

        private static void SetLabelMaxWidth(Label label, int maxWidth) {
            if (label.MaximumSize.Width != maxWidth) {
                label.MaximumSize = new Size(maxWidth, 0);
            }
        }

        internal static string WrapTextAtSpacesAndZwsp(string text, Font font, int maxWidth) {
            if (string.IsNullOrEmpty(text) || maxWidth <= 0) {
                return text;
            }

            var tokens = new List<(string Text, bool FollowedBySpace)>();
            int start = 0;
            for (int i = 0; i < text.Length; i++) {
                if (text[i] == ' ') {
                    if (i > start) {
                        tokens.Add((text.Substring(start, i - start), true));
                    }
                    start = i + 1;
                } else if (text[i] == '\u200b') {
                    tokens.Add((text.Substring(start, i - start + 1), false));
                    start = i + 1;
                }
            }
            if (start < text.Length) {
                tokens.Add((text.Substring(start), false));
            }
            if (tokens.Count <= 1) {
                return text;
            }

            var lines = new List<string>();
            string currentLine = tokens[0].Text;
            bool prevFollowedBySpace = tokens[0].FollowedBySpace;

            for (int i = 1; i < tokens.Count; i++) {
                string separator = prevFollowedBySpace ? " " : "";
                string candidate = currentLine + separator + tokens[i].Text;
                if (TextRenderer.MeasureText(candidate, font).Width <= maxWidth) {
                    currentLine = candidate;
                } else {
                    lines.Add(currentLine);
                    currentLine = tokens[i].Text;
                }
                prevFollowedBySpace = tokens[i].FollowedBySpace;
            }
            lines.Add(currentLine);
            return string.Join("\n", lines);
        }

        public void Update(ICharacterSession session, Dictionary<string, List<Text>> textEffects) {
            if (session == null) throw new ArgumentNullException(nameof(session));

            _nameLabel.Text = (session.Character.name ?? "").ToUpper();

            Dictionary<string, int> classLevels = session.Character.SummarizeClassLevels();
            string classSummary = string.Join(
                "/\u200b",
                session.Character.classLevels.Distinct().Select(x => x.Replace(" ", "\u00a0").ToLower() + "\u00a0" + classLevels[x])
            );
            _rawRaceClassText = string.Join(
                " ",
                new[] { session.Character.gender, session.Character.race, classSummary }
                    .Where(part => !string.IsNullOrWhiteSpace(part))
                    .Select(part => part.Trim())
            );
            _raceClassLabel.Text = _rawRaceClassText;

            int sizeIndex = session.GetStatistic(SIZE_CATEGORY).Value + 4;
            string sizeCategory = (sizeIndex >= 0 && sizeIndex < SIZE_CATEGORIES.Length)
                ? SIZE_CATEGORIES[sizeIndex]
                : "";
            string subTypes = session.SubTypes.Any() ? $" ({string.Join(", ", session.SubTypes)})" : "";
            _alignmentSizeTypeLabel.Text = $"{session.Character.alignment} {sizeCategory} {session.CreatureType}{subTypes}".Trim();

            string languages = textEffects != null && textEffects.TryGetValue(LANGUAGES, out var langEffects)
                ? string.Join(", ", langEffects.Select(x => x.Description))
                : "";
            _languagesLabel.Text = $"Languages {languages}";

            UpdateLabelWrapWidths();
        }
    }
}
