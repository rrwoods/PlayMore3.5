using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// CardChrome-backed ability card displaying Crimson ability name, score, Steel-on-ActiveBg
    /// modifier badge, conditional check sub-lines, and toggleable Dmg / Drain steppers.
    /// </summary>
    public class AbilityCard : UserControl {
        private readonly string _ability;
        private readonly ICharacterSession _session;
        private readonly CardChrome _chrome;
        private readonly Label _abilityNameLabel;
        private readonly Label _scoreLabel;
        private readonly Label _modBadgeLabel;
        private readonly FlowLayoutPanel _checksPanel;
        private readonly List<Label> _checkLabels = new();
        private readonly FlowLayoutPanel _dmgDrainPanel;
        private readonly ParameterStepper _damageStepper;
        private readonly ParameterStepper _drainStepper;

        public Label AbilityNameLabel => _abilityNameLabel;
        public Label ScoreLabel => _scoreLabel;
        public Label ModBadgeLabel => _modBadgeLabel;
        public ParameterStepper DamageStepper => _damageStepper;
        public ParameterStepper DrainStepper => _drainStepper;

        public AbilityCard(string ability, ICharacterSession session, Action? refreshEffects) {
            _ability = ability ?? throw new ArgumentNullException(nameof(ability));
            _session = session ?? throw new ArgumentNullException(nameof(session));

            Name = $"cardAbility_{_ability}";
            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Fill;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(8, 6, 8, 6);

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: false) {
                BaseBackColor = BuildTabPalette.BgTint,
                UseLeftAccentStyle = false
            };

            var topRow = new Panel {
                Name = $"pnlAbilityTop_{_ability}",
                Dock = DockStyle.Top,
                Height = 22,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _abilityNameLabel = new Label {
                Name = $"lblAbilityName_{_ability}",
                Dock = DockStyle.Left,
                AutoSize = true,
                Text = GetFullAbilityName(_ability),
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Crimson,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 0)
            };

            _modBadgeLabel = new Label {
                Name = $"lblAbilityMod_{_ability}",
                Dock = DockStyle.Right,
                AutoSize = true,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Steel,
                BackColor = BuildTabPalette.ActiveBg,
                Padding = new Padding(4, 1, 4, 1),
                Margin = new Padding(4, 0, 0, 0)
            }.Initialize();

            _scoreLabel = new Label {
                Name = $"lblAbilityScore_{_ability}",
                Dock = DockStyle.Right,
                AutoSize = true,
                Font = AppFonts.Scala(10.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 1, 4, 0)
            }.Initialize();

            topRow.Controls.Add(_scoreLabel);
            topRow.Controls.Add(_modBadgeLabel);
            topRow.Controls.Add(_abilityNameLabel);

            _checksPanel = new FlowLayoutPanel {
                Name = $"pnlAbilityChecks_{_ability}",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 2, 0, 0),
                Visible = false
            };

            _dmgDrainPanel = new FlowLayoutPanel {
                Name = $"pnlAbilityDmgDrain_{_ability}",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 4, 0, 0),
                Visible = false
            };

            _damageStepper = new ParameterStepper($"{_ability} damage", _session, refreshEffects, "Dmg") {
                Name = $"stepperParam_{_ability}_damage"
            };
            _drainStepper = new ParameterStepper($"{_ability} drain", _session, refreshEffects, "Drain") {
                Name = $"stepperParam_{_ability}_drain"
            };

            var dmgParam = _session.GetControllableParameters().FirstOrDefault(p => p.Name == $"{_ability} damage");
            _damageStepper.SetTooltip(dmgParam?.Description);
            var drainParam = _session.GetControllableParameters().FirstOrDefault(p => p.Name == $"{_ability} drain");
            _drainStepper.SetTooltip(drainParam?.Description);

            _dmgDrainPanel.Controls.Add(_damageStepper);
            _dmgDrainPanel.Controls.Add(_drainStepper);

            // Add bottom-first so Dock = Top stacks topRow -> checksPanel -> dmgDrainPanel.
            Controls.Add(_dmgDrainPanel);
            Controls.Add(_checksPanel);
            Controls.Add(topRow);

            ResumeLayout(performLayout: true);
        }

        public bool HasNonZeroDamageOrDrain => _damageStepper.Value != 0 || _drainStepper.Value != 0;

        public void SetDmgDrainVisible(bool visible) {
            _dmgDrainPanel.Visible = visible;
        }

        public new void Update() {
            var scoreStat = _session.GetStatistic($"{_ability} score");
            _scoreLabel.Text = FormUtils.ValueText(scoreStat.Value, false);
            FormUtils.ToolTipStatLabel(_scoreLabel, scoreStat.Explanation);

            var modStat = _session.GetStatistic($"{_ability} modifier");
            _modBadgeLabel.Text = FormUtils.ValueText(modStat.Value, true);
            FormUtils.ToolTipStatLabel(_modBadgeLabel, modStat.Explanation);

            _damageStepper.Value = GetParamValue($"{_ability} damage");
            _drainStepper.Value = GetParamValue($"{_ability} drain");

            UpdateConditionalChecks(modStat.Value);
        }

        private void UpdateConditionalChecks(int modValue) {
            string checksStatName = $"{_ability} checks";
            var baseCheck = _session.GetStatistic(checksStatName);
            var items = new List<(string Text, IReadOnlyList<string> Explanation)>();

            if (_session.IsStatRelevant(checksStatName) && baseCheck.Value != modValue) {
                items.Add(($"checks {FormUtils.ValueText(baseCheck.Value, true)}", baseCheck.Explanation));
            }

            foreach (var special in _session.GetRelevantStats(checksStatName)) {
                if (special.Name == INITIATIVE || special.Name == checksStatName || special.Value == baseCheck.Value) {
                    continue;
                }
                items.Add(($"{special.Name} {FormUtils.ValueText(special.Value, true)}", special.Explanation));
            }

            while (_checkLabels.Count < items.Count) {
                var lbl = new Label {
                    AutoSize = true,
                    Font = AppFonts.Scala(8f),
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 1, 0, 0)
                }.Initialize();
                _checkLabels.Add(lbl);
                _checksPanel.Controls.Add(lbl);
            }

            for (int i = 0; i < _checkLabels.Count; i++) {
                if (i < items.Count) {
                    _checkLabels[i].Text = items[i].Text;
                    FormUtils.ToolTipStatLabel(_checkLabels[i], items[i].Explanation);
                    _checkLabels[i].Visible = true;
                } else {
                    _checkLabels[i].Visible = false;
                }
            }

            _checksPanel.Visible = items.Count > 0;
        }

        private static string GetFullAbilityName(string ability) => ability switch {
            var a when a == STR => "STRENGTH",
            var a when a == DEX => "DEXTERITY",
            var a when a == CON => "CONSTITUTION",
            var a when a == INT => "INTELLIGENCE",
            var a when a == WIS => "WISDOM",
            var a when a == CHA => "CHARISMA",
            _ => ability.ToUpperInvariant()
        };

        private int GetParamValue(string name) {
            return _session.Character.paramValues.TryGetValue(name, out int val) ? val : 0;
        }
    }
}
