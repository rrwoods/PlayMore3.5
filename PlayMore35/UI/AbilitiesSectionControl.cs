using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// 2-column top-to-bottom row-matched grid of AbilityCards with a Show/Hide Dmg/Drain header toggle.
    /// </summary>
    public class AbilitiesSectionControl : UserControl {
        private static readonly string[] AbilityNames = { STR, DEX, CON, INT, WIS, CHA };

        private readonly List<AbilityCard> _cards = new();
        private readonly Button _toggleDmgDrain;
        private bool _dmgDrainVisible;

        public Button ToggleDmgDrainControl => _toggleDmgDrain;
        public bool IsDmgDrainVisible => _dmgDrainVisible;
        public IReadOnlyList<AbilityCard> Cards => _cards;

        public AbilitiesSectionControl(ICharacterSession session, Action? refreshEffects) {
            if (session == null) throw new ArgumentNullException(nameof(session));

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 4, 0, 0);

            _toggleDmgDrain = new Button {
                Name = "btnToggleDmgDrain",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                UseVisualStyleBackColor = false,
                FlatStyle = FlatStyle.Flat,
                Text = "SHOW DMG / DRAIN",
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = BuildTabPalette.BgTint,
                Font = AppFonts.Scala(7.25f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false,
                Margin = Padding.Empty,
                Padding = new Padding(6, 2, 6, 2)
            };
            _toggleDmgDrain.FlatAppearance.BorderColor = BuildTabPalette.RuleStrong;
            _toggleDmgDrain.FlatAppearance.BorderSize = 1;
            _toggleDmgDrain.Click += OnToggleDmgDrainClicked;

            var grid = new TableLayoutPanel {
                Name = "tblAbilitiesGrid",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 3,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int r = 0; r < 3; r++) {
                grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            for (int i = 0; i < AbilityNames.Length; i++) {
                int col = i / 3;
                int row = i % 3;
                var card = new AbilityCard(AbilityNames[i], session, refreshEffects) {
                    Margin = new Padding(col == 0 ? 0 : 3, 0, col == 0 ? 3 : 0, 4)
                };
                _cards.Add(card);
                grid.Controls.Add(card, col, row);
            }

            Controls.Add(grid);
            ResumeLayout(performLayout: true);
        }

        public new void Update() {
            foreach (var card in _cards) {
                card.Update();
                card.SetDmgDrainVisible(_dmgDrainVisible);
            }
            UpdateToggleAppearance();
        }

        private void OnToggleDmgDrainClicked(object? sender, EventArgs e) {
            _dmgDrainVisible = !_dmgDrainVisible;
            foreach (var card in _cards) {
                card.SetDmgDrainVisible(_dmgDrainVisible);
            }
            UpdateToggleAppearance();
        }

        private void UpdateToggleAppearance() {
            bool anyNonZero = _cards.Any(c => c.HasNonZeroDamageOrDrain);
            string baseText = _dmgDrainVisible ? "HIDE DMG / DRAIN" : "SHOW DMG / DRAIN";
            _toggleDmgDrain.Text = anyNonZero ? $"{baseText} \u25cf" : baseText;
            _toggleDmgDrain.ForeColor = anyNonZero ? BuildTabPalette.Crimson : BuildTabPalette.InkMuted;
            _toggleDmgDrain.BackColor = _dmgDrainVisible ? BuildTabPalette.BgDeep : BuildTabPalette.BgTint;
        }
    }
}
