using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Decoupled Character tab shell hosting four independently scrollable columns
    /// with bare Dock = Top sections inserted bottom-first.
    /// </summary>
    public class CharacterTabControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly Action? _refreshEffects;
        private readonly TableLayoutPanel _columnsTable;
        private readonly List<EffectListView> _effectListViews = new();
        private readonly IdentityBlockControl _identityBlock;
        private readonly SkillTextSectionControl _explorationSection;
        private readonly SkillTextSectionControl _socialSection;
        private readonly SensesSectionControl _sensesSection;
        private readonly AcSectionControl _acSection;
        private readonly HpSectionControl _hpSection;
        private readonly CharacterSectionControl _hpSectionWrapper;
        private readonly SavesSectionControl _savesSection;
        private readonly MovementSectionControl _movementSection;
        private readonly AttacksSectionControl _attacksSection;
        private readonly CharacterSectionControl _attacksSectionWrapper;
        private readonly AbilitiesSectionControl _abilitiesSection;
        private readonly SkillsSectionControl _skillsSection;
        private readonly CharacterSectionControl _skillsSectionWrapper;

        public Panel NonCombatColumn { get; }
        public Panel EnemyTurnColumn { get; }
        public Panel MyTurnColumn { get; }
        public Panel MiscColumn { get; }

        public CharacterTabControl(ICharacterSession session, Action refreshEffects) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _refreshEffects = refreshEffects;

            SuspendLayout();
            Dock = DockStyle.Fill;
            Font = AppFonts.Default;
            BackColor = BuildTabPalette.BgTint;

            _columnsTable = new TableLayoutPanel {
                Name = "tblCharacterColumns",
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = BuildTabPalette.BgTint,
                Margin = Padding.Empty,
                Padding = new Padding(8, 8, 8, 8)
            };
            for (int i = 0; i < 4; i++) {
                _columnsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            }
            _columnsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var nonCombatCard = CreateColumnCard("NON-COMBAT", BuildTabPalette.Brass, "colNonCombat", hasRightGap: true, out var nonCombatHost);
            var enemyTurnCard = CreateColumnCard("ENEMY TURN", BuildTabPalette.Crimson, "colEnemyTurn", hasRightGap: true, out var enemyTurnHost);
            var myTurnCard = CreateColumnCard("MY TURN", BuildTabPalette.Forest, "colMyTurn", hasRightGap: true, out var myTurnHost);
            var miscCard = CreateColumnCard("MISC", BuildTabPalette.Steel, "colMisc", hasRightGap: false, out var miscHost);

            NonCombatColumn = nonCombatHost;
            EnemyTurnColumn = enemyTurnHost;
            MyTurnColumn = myTurnHost;
            MiscColumn = miscHost;

            _columnsTable.Controls.Add(nonCombatCard, 0, 0);
            _columnsTable.Controls.Add(enemyTurnCard, 1, 0);
            _columnsTable.Controls.Add(myTurnCard, 2, 0);
            _columnsTable.Controls.Add(miscCard, 3, 0);

            _identityBlock = new IdentityBlockControl { Name = "identityBlock" };
            _explorationSection = new SkillTextSectionControl(
                EXPLORATION,
                _session,
                _refreshEffects,
                new SkillDeclaration(SURVIVAL),
                new SkillDeclaration(SEARCH)
            );
            _socialSection = new SkillTextSectionControl(
                SOCIAL,
                _session,
                _refreshEffects,
                new SkillDeclaration(DIPLOMACY),
                new SkillDeclaration(BLUFF)
            );
            _sensesSection = new SensesSectionControl(_session, _refreshEffects);

            AddSectionsToColumn(
                NonCombatColumn,
                ("Evade", EVADE, EffectListView.DisplayMode.MultiLine),
                ("Condition", CONDITION, EffectListView.DisplayMode.MultiLine)
            );
            AddHybridControlsToColumnTop(
                NonCombatColumn,
                _identityBlock,
                new CharacterSectionControl("Exploration", _explorationSection),
                new CharacterSectionControl("Social", _socialSection),
                new CharacterSectionControl("Senses", _sensesSection)
            );

            _acSection = new AcSectionControl(_session, _refreshEffects);
            var acSectionWrapper = new CharacterSectionControl("AC", _acSection);
            acSectionWrapper.SetHeaderRightControl(_acSection.FlatFootedToggle);

            _hpSection = new HpSectionControl(_session, _refreshEffects);
            _hpSectionWrapper = new CharacterSectionControl(_hpSection.GetSectionTitle(), _hpSection);

            _savesSection = new SavesSectionControl(_session, _refreshEffects);

            AddSectionsToColumn(
                EnemyTurnColumn,
                ("Resist", RESIST, EffectListView.DisplayMode.SingleLine),
                ("Immune", IMMUNE, EffectListView.DisplayMode.SingleLine),
                ("SR", SR, EffectListView.DisplayMode.SingleLine),
                ("React", REACT, EffectListView.DisplayMode.MultiLine)
            );
            AddHybridControlsToColumnTop(
                EnemyTurnColumn,
                _hpSectionWrapper,
                acSectionWrapper,
                new CharacterSectionControl("Saves", _savesSection)
            );

            _movementSection = new MovementSectionControl(_session, _refreshEffects);
            _attacksSection = new AttacksSectionControl(_session, _refreshEffects);
            _attacksSectionWrapper = new CharacterSectionControl("Attacks", _attacksSection);
            _attacksSectionWrapper.SetHeaderRightControl(_attacksSection.BabGrpHeaderControl);

            AddSectionsToColumn(
                MyTurnColumn,
                ("Atk Options", ATK_OPTIONS, EffectListView.DisplayMode.MultiLine),
                ("Def Options", DEF_OPTIONS, EffectListView.DisplayMode.MultiLine),
                ("Special Actions", SPECIAL_ACTIONS, EffectListView.DisplayMode.MultiLine),
                ("Actions", ACTIONS, EffectListView.DisplayMode.MultiLine)
            );
            AddHybridControlsToColumnTop(
                MyTurnColumn,
                new CharacterSectionControl("Movement", _movementSection),
                _attacksSectionWrapper
            );

            _abilitiesSection = new AbilitiesSectionControl(_session, _refreshEffects);
            var abilitiesSectionWrapper = new CharacterSectionControl("Abilities", _abilitiesSection);
            abilitiesSectionWrapper.SetHeaderRightControl(_abilitiesSection.ToggleDmgDrainControl);

            _skillsSection = new SkillsSectionControl(_session);

            _skillsSectionWrapper = new CharacterSectionControl("Skills", _skillsSection);

            AddSectionsToColumn(
                MiscColumn,
                ("Skill Effects", SKILLS, EffectListView.DisplayMode.MultiLine),
                ("Special Qualities", SQ, EffectListView.DisplayMode.MultiLine)
            );
            AddHybridControlsToColumnTop(
                MiscColumn,
                abilitiesSectionWrapper,
                _skillsSectionWrapper
            );

            Controls.Add(_columnsTable);
            ResumeLayout(performLayout: true);

            RefreshFromSession();
        }

        public void RefreshFromSession() {
            var textEffects = _session.GetTextEffects();
            SuspendLayout();
            try {
                _identityBlock.Update(_session, textEffects);
                _explorationSection.Update(textEffects);
                _socialSection.Update(textEffects);
                _sensesSection.Update(textEffects);
                _acSection.Update(textEffects);
                _hpSectionWrapper.HeaderLabel.Text = _hpSection.GetSectionTitle();
                _hpSection.Update(textEffects);
                _savesSection.Update(textEffects);
                _movementSection.Update(textEffects);
                _attacksSection.Update();
                _abilitiesSection.Update();
                _skillsSection.Update();
                foreach (var listView in _effectListViews) {
                    listView.Update(textEffects);
                }
                MyTurnColumn.Controls.SetChildIndex(_attacksSectionWrapper, MyTurnColumn.Controls.Count - 2);
                MiscColumn.Controls.SetChildIndex(_skillsSectionWrapper, MiscColumn.Controls.Count - 2);
            } finally {
                ResumeLayout(performLayout: true);
            }
        }

        private static Panel CreateColumnCard(
            string title,
            Color accentColor,
            string hostName,
            bool hasRightGap,
            out Panel sectionHost
        ) {
            var card = new Panel {
                Name = $"card_{hostName}",
                Dock = DockStyle.Fill,
                BackColor = BuildTabPalette.BgCanvas,
                Margin = hasRightGap ? new Padding(0, 0, 8, 0) : Padding.Empty,
                Padding = new Padding(1, 3, 1, 1)
            };
            card.Paint += (s, e) => {
                using var borderPen = new Pen(BuildTabPalette.RuleStrong, 1f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, Math.Max(1, card.Width - 1), Math.Max(1, card.Height - 1));
                using var accentBrush = new SolidBrush(accentColor);
                e.Graphics.FillRectangle(accentBrush, 0, 0, card.Width, 3);
            };

            var headerPanel = new Panel {
                Name = $"pnlHeader_{hostName}",
                Dock = DockStyle.Top,
                Height = 26,
                BackColor = BuildTabPalette.BgCanvas,
                Margin = Padding.Empty,
                Padding = new Padding(10, 5, 10, 4)
            };
            headerPanel.Paint += (s, e) => {
                using var rulePen = new Pen(BuildTabPalette.Rule, 1f);
                int y = headerPanel.Height - 1;
                e.Graphics.DrawLine(rulePen, 0, y, headerPanel.Width, y);
            };

            var headerLabel = new Label {
                Name = $"lblHeader_{hostName}",
                Dock = DockStyle.Fill,
                Text = title.ToUpperInvariant(),
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                ForeColor = accentColor,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };
            headerPanel.Controls.Add(headerLabel);

            sectionHost = new Panel {
                Name = hostName,
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BuildTabPalette.BgCanvas,
                Margin = Padding.Empty,
                Padding = new Padding(8, 8, 8, 8)
            };

            // Add sectionHost first (Dock = Fill), then headerPanel (Dock = Top) so header sits above AutoScroll host.
            card.Controls.Add(sectionHost);
            card.Controls.Add(headerPanel);
            return card;
        }

        private void AddHybridControlsToColumnTop(Panel column, params Control[] controls) {
            column.SuspendLayout();
            // Controls are passed in top-to-bottom order; adding in reverse places controls[0]
            // at the end of Controls (docked first at Y = 0) above any previously added sections.
            for (int i = controls.Length - 1; i >= 0; i--) {
                column.Controls.Add(controls[i]);
            }
            column.ResumeLayout(performLayout: true);
        }

        private void AddSectionsToColumn(
            Panel column,
            params (string Title, string Category, EffectListView.DisplayMode Mode)[] specs
        ) {
            column.SuspendLayout();
            // Insert bottom-first so Dock = Top stacks sections in top-to-bottom order without extra layout containers.
            for (int i = specs.Length - 1; i >= 0; i--) {
                var (title, category, mode) = specs[i];
                var listView = new EffectListView(category, _session, _refreshEffects, mode);
                _effectListViews.Add(listView);
                var section = new CharacterSectionControl(title, listView);
                column.Controls.Add(section);
            }
            column.ResumeLayout(performLayout: true);
        }
    }
}
