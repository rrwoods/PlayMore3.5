using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class SkillDeclaration {
        public string Skill { get; }
        public string? DisableCondition { get; }
        public string? DisableReason { get; }

        public SkillDeclaration(string skill, string? disableCondition = null, string? disableReason = null) {
            Skill = skill ?? throw new ArgumentNullException(nameof(skill));
            DisableCondition = disableCondition;
            DisableReason = disableReason ?? (disableCondition != null ? char.ToUpper(disableCondition[0]) + disableCondition.Substring(1) : null);
        }
    }

    /// <summary>
    /// Hybrid section content combining inline comma-separated skill labels (with tooltips
    /// and disabled-condition em-dash state) above an EffectListView for the same category.
    /// </summary>
    public class SkillTextSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly IReadOnlyList<SkillDeclaration> _declarations;
        private readonly FlowLayoutPanel _skillsFlow;
        private readonly List<Label> _skillLabels = new();
        private readonly EffectListView _effectListView;

        public IReadOnlyList<Label> SkillLabels => _skillLabels;
        public EffectListView EffectListView => _effectListView;

        public SkillTextSectionControl(
            string category,
            ICharacterSession session,
            Action? refreshEffects,
            params SkillDeclaration[] declarations
        ) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _declarations = declarations ?? Array.Empty<SkillDeclaration>();

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = Padding.Empty;

            _skillsFlow = new FlowLayoutPanel {
                Name = $"pnlSkills_{category}",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 2, 0, 2)
            };

            foreach (var decl in _declarations) {
                var label = new Label {
                    Name = $"lblSkill_{decl.Skill}",
                    AutoSize = true,
                    ForeColor = BuildTabPalette.Ink,
                    BackColor = Color.Transparent,
                    Font = AppFonts.Default,
                    Margin = new Padding(0, 0, 4, 0)
                }.Initialize();
                _skillLabels.Add(label);
                _skillsFlow.Controls.Add(label);
            }
            _skillsFlow.Visible = _declarations.Count > 0;

            _effectListView = new EffectListView(category, _session, refreshEffects, EffectListView.DisplayMode.MultiLine);

            // Add bottom-first so Dock = Top stacks inline skills above EffectListView.
            Controls.Add(_effectListView);
            Controls.Add(_skillsFlow);

            ResumeLayout(performLayout: true);
        }

        public void Update(Dictionary<string, List<Text>> textEffects) {
            for (int i = 0; i < _declarations.Count; i++) {
                var decl = _declarations[i];
                var label = _skillLabels[i];
                bool isLast = i == _declarations.Count - 1;
                string separator = isLast ? "" : ",";

                if (decl.DisableCondition is string disableCond && disableCond.Length > 0 && _session.HasFlag(disableCond)) {
                    label.Text = $"{decl.Skill} \u2014{separator}";
                    label.ForeColor = BuildTabPalette.InkMuted;
                    FormUtils.ToolTipTextLabel(label, decl.DisableReason ?? "Disabled");
                    label.ContextMenuStrip = null;
                } else {
                    label.ForeColor = BuildTabPalette.Ink;
                    FormUtils.LabelStat(label, _session, decl.Skill, decl.Skill, separator);
                }
            }

            _effectListView.Update(textEffects);
            Visible = _declarations.Count > 0 || _effectListView.HasContent;
        }
    }
}
