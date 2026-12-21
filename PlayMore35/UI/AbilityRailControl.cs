using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Vertical left-hand rail displaying the six character ability scores, modifiers, and base inputs.
    /// </summary>
    public class AbilityRailControl : UserControl {
        private static readonly Dictionary<string, string> FullAbilityNames = new Dictionary<string, string>(StringComparer.Ordinal) {
            { STR, "STRENGTH" },
            { DEX, "DEXTERITY" },
            { CON, "CONSTITUTION" },
            { INT, "INTELLIGENCE" },
            { WIS, "WISDOM" },
            { CHA, "CHARISMA" }
        };

        public const int RailWidth = 176;

        private readonly Dictionary<string, TextBox> _assignedBoxes = new Dictionary<string, TextBox>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _totalLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _modLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _breakdownLabels = new Dictionary<string, Label>(StringComparer.Ordinal);

        private BuildTabCoordinator? _coordinator;
        private bool _isRefreshing;

        public AbilityRailControl() {
            SuspendLayout();

            Font = AppFonts.Default;
            Width = RailWidth;
            AutoScroll = true;
            Padding = new Padding(8, 6, 9, 6);
            BackColor = BuildTabPalette.BgTint;

            var railLayout = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = ABILITIES.Length,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            railLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int i = 0; i < ABILITIES.Length; i++) {
                railLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                railLayout.Controls.Add(CreateAbilityCell(ABILITIES[i], drawBottomDivider: i < ABILITIES.Length - 1), 0, i);
            }

            Controls.Add(railLayout);
            ResumeLayout(false);
            PerformLayout();
        }

        public void BindCoordinator(BuildTabCoordinator coordinator) {
            if (_coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _coordinator.RefreshRequested += OnRefreshRequested;

            if (_coordinator.Session != null) {
                RefreshAll();
            }
        }

        public string GetAssignedAbilityText(string ability) =>
            _assignedBoxes.TryGetValue(ability, out var box) ? box.Text : "";

        public string GetRacialAbilityText(string ability) =>
            _coordinator?.GetRacialAbilityModifierText(ability) ?? "";

        public string GetTotalAbilityText(string ability) =>
            _totalLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        public string GetAbilityModifierText(string ability) =>
            _modLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        public string GetAbilityBreakdownText(string ability) =>
            _breakdownLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        protected override void Dispose(bool disposing) {
            if (disposing && _coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using var pen = new Pen(BuildTabPalette.RuleStrong, 1f);
            e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (_coordinator?.Session == null || scope == RefreshScope.XpOnly) {
                return;
            }
            RefreshAll();
        }

        private void RefreshAll() {
            if (_coordinator?.Session == null) {
                return;
            }

            _isRefreshing = true;
            try {
                foreach (string ability in ABILITIES) {
                    int assigned = _coordinator.GetAssignedAbilityScore(ability);
                    _assignedBoxes[ability].Text = assigned > 0 ? assigned.ToString() : "";
                    _totalLabels[ability].Text = _coordinator.GetTotalAbilityScore(ability).ToString();
                    _modLabels[ability].Text = _coordinator.GetAbilityModifierText(ability);

                    int racial = _coordinator.GetRacialAbilityModifier(ability);
                    int lvInc = _coordinator.GetAbilityLevelIncrementCount(ability);
                    var parts = new List<string>(2);
                    if (racial != 0) {
                        parts.Add(racial > 0 ? $"+{racial} Race" : $"{racial} Race");
                    }
                    if (lvInc > 0) {
                        parts.Add($"+{lvInc} Lvl");
                    }
                    string breakdown = string.Join(" · ", parts);
                    _breakdownLabels[ability].Text = breakdown;
                }
            } finally {
                _isRefreshing = false;
            }
        }

        private void CommitIfInteractive(Action action) {
            if (_isRefreshing || _coordinator?.Session == null) {
                return;
            }
            action();
        }

        private KeyEventHandler CreateEnterCommitHandler(Action commitAction) {
            return (sender, e) => {
                if (e.KeyCode == Keys.Enter) {
                    e.SuppressKeyPress = true;
                    CommitIfInteractive(commitAction);
                }
            };
        }

        private Control CreateAbilityCell(string ability, bool drawBottomDivider) {
            var cell = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(148, 0),
                ColumnCount = 2,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(2, 14, 2, 14),
                BackColor = Color.Transparent
            };
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cell.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));

            if (drawBottomDivider) {
                cell.Paint += (s, e) => {
                    using var pen = new Pen(BuildTabPalette.Rule, 1f);
                    e.Graphics.DrawLine(pen, 2, cell.Height - 1, cell.Width - 2, cell.Height - 1);
                };
            }

            var lblName = new Label {
                Text = FullAbilityNames.TryGetValue(ability, out var fullName) ? fullName : ability,
                Dock = DockStyle.Fill,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Crimson,
                Margin = new Padding(0, 0, 0, 3)
            };

            var baseRow = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };

            var lblBaseCaption = new Label {
                Text = "Base",
                AutoSize = true,
                Font = AppFonts.Scala(7.5f, FontStyle.Regular),
                ForeColor = BuildTabPalette.InkMuted,
                Margin = new Padding(0, 4, 4, 0)
            };

            var txtAssigned = new TextBox {
                Name = $"txtAssigned{ability}",
                Tag = ability,
                Width = 34,
                TextAlign = HorizontalAlignment.Center,
                BackColor = BuildTabPalette.BgInput,
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 1, 0, 1)
            };
            txtAssigned.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetAssignedAbilityScore(ability, txtAssigned.Text));
            txtAssigned.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetAssignedAbilityScore(ability, txtAssigned.Text));

            baseRow.Controls.Add(lblBaseCaption);
            baseRow.Controls.Add(txtAssigned);

            var lblBreakdown = new Label {
                Name = $"lblBreakdown{ability}",
                Text = "",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFonts.Scala(7.5f, FontStyle.Regular),
                ForeColor = BuildTabPalette.InkMuted,
                Margin = new Padding(0, 2, 0, 0)
            };

            var rightCluster = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(8, 0, 0, 0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };

            var lblTotal = new Label {
                Name = $"lblTotal{ability}",
                Text = "10",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(12.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                Margin = new Padding(0, 0, 5, 0)
            };

            var lblMod = new Label {
                Name = $"lblMod{ability}",
                Text = "+0",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Steel,
                BackColor = BuildTabPalette.ActiveBg,
                Padding = new Padding(6, 2, 6, 2),
                Margin = new Padding(0, 1, 0, 0)
            };

            rightCluster.Controls.Add(lblTotal);
            rightCluster.Controls.Add(lblMod);

            _assignedBoxes[ability] = txtAssigned;
            _totalLabels[ability] = lblTotal;
            _modLabels[ability] = lblMod;
            _breakdownLabels[ability] = lblBreakdown;

            cell.Controls.Add(lblName, 0, 0);
            cell.SetColumnSpan(lblName, 2);
            cell.Controls.Add(baseRow, 0, 1);
            cell.Controls.Add(rightCluster, 1, 1);
            cell.Controls.Add(lblBreakdown, 0, 2);
            cell.SetColumnSpan(lblBreakdown, 2);
            return cell;
        }
    }
}
