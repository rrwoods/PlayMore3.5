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

            ResumeLayout(performLayout: true);
        }

        public void Update(ICharacterSession session, Dictionary<string, List<Text>> textEffects) {
            if (session == null) throw new ArgumentNullException(nameof(session));

            _nameLabel.Text = (session.Character.name ?? "").ToUpper();

            Dictionary<string, int> classLevels = session.Character.SummarizeClassLevels();
            string classSummary = string.Join(
                ", ",
                session.Character.classLevels.Distinct().Select(x => x.Replace(" ", "\u00a0").ToLower() + "\u00a0" + classLevels[x])
            );
            _raceClassLabel.Text = $"{session.Character.gender} {session.Character.race} {classSummary}".Trim();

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
        }
    }
}
