using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Skills section rendering relevant skill totals only, indented conditional sub-stats,
    /// and rank + modifier breakdowns in native tooltips.
    /// </summary>
    public class SkillsSectionControl : UserControl, ISectionContent {
        private readonly ICharacterSession _session;
        private readonly Dictionary<string, Label> _baseLabels = new();
        private readonly Dictionary<string, Label> _specialLabels = new();

        public event EventHandler? HasContentChanged;
        public bool HasContent { get; private set; }

        public SkillsSectionControl(ICharacterSession session) {
            _session = session ?? throw new ArgumentNullException(nameof(session));

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 2, 0, 0);
            ResumeLayout(performLayout: false);
        }

        public new void Update() {
            SuspendLayout();
            try {
                bool anyVisible = false;
                var inactiveBase = new HashSet<string>(_baseLabels.Keys);
                var inactiveSpecial = new HashSet<string>(_specialLabels.Keys);

                foreach (string skill in SKILLS_LIST) {
                    var baseStat = _session.GetStatistic(skill);
                    var specials = _session.GetRelevantStats(skill).ToList();
                    bool relevant = specials.Any() || _session.IsStatRelevant(skill);

                    if (relevant) {
                        inactiveBase.Remove(skill);
                        Label baseLabel = GetOrCreateBaseLabel(skill);
                        baseLabel.Text = $"{skill} {FormUtils.ValueText(baseStat.Value, true)}";
                        baseLabel.Visible = true;
                        baseLabel.BringToFront();

                        int ranks = _session.TotalSkillRanks(skill);
                        var tooltipLines = new List<string>();
                        if (ranks > 0) {
                            tooltipLines.Add($"{ranks} ranks");
                        }
                        if (baseStat.Explanation != null) {
                            tooltipLines.AddRange(baseStat.Explanation);
                        }
                        FormUtils.ToolTipStatLabel(baseLabel, tooltipLines);
                        anyVisible = true;
                    }

                    foreach (var special in specials) {
                        if (special.Name == skill || special.Value == baseStat.Value) {
                            continue;
                        }
                        inactiveSpecial.Remove(special.Name);
                        Label specialLabel = GetOrCreateSpecialLabel(special.Name);
                        FormUtils.LabelStat(specialLabel, special.Value, special.Explanation, FormUtils.INDENT + special.Name, special.Name);
                        specialLabel.Visible = true;
                        specialLabel.BringToFront();
                        anyVisible = true;
                    }
                }

                foreach (string hiddenBase in inactiveBase) {
                    _baseLabels[hiddenBase].Visible = false;
                }
                foreach (string hiddenSpecial in inactiveSpecial) {
                    _specialLabels[hiddenSpecial].Visible = false;
                }

                HasContent = anyVisible;
                Visible = anyVisible;
                HasContentChanged?.Invoke(this, EventArgs.Empty);
            } finally {
                ResumeLayout(performLayout: true);
            }
        }

        private Label GetOrCreateBaseLabel(string skill) {
            if (_baseLabels.TryGetValue(skill, out var existing)) {
                return existing;
            }
            var label = new Label {
                Name = $"lblSkillTotal_{skill}",
                AutoSize = true,
                Dock = DockStyle.Top,
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Font = AppFonts.Default,
                Margin = Padding.Empty,
                Padding = new Padding(0, 1, 0, 1)
            }.Initialize();
            _baseLabels[skill] = label;
            Controls.Add(label);
            return label;
        }

        private Label GetOrCreateSpecialLabel(string specialName) {
            if (_specialLabels.TryGetValue(specialName, out var existing)) {
                return existing;
            }
            var label = new Label {
                Name = $"lblSkillSpecial_{specialName}",
                AutoSize = true,
                Dock = DockStyle.Top,
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Font = AppFonts.Scala(8.75f),
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 0, 1)
            }.Initialize();
            _specialLabels[specialName] = label;
            Controls.Add(label);
            return label;
        }
    }
}
