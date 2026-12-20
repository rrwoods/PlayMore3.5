using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public class LevelsAndSkillsControl : UserControl {
        public const string ColLevel = "__level";
        public const string ColTrailingAddSkill = "__addSkill";
        public const int FrozenLevelColumnWidth = 398;

        private static readonly Dictionary<string, string> SkillAbilityMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                { APPRAISE, "Int" },
                { AUTOHYPNOSIS, "Wis" },
                { BALANCE, "Dex" },
                { BLUFF, "Cha" },
                { CLIMB, "Str" },
                { CONCENTRATION, "Con" },
                { CRAFT, "Int" },
                { DECIPHER_SCRIPT, "Int" },
                { DIPLOMACY, "Cha" },
                { DISABLE_DEVICE, "Int" },
                { DISGUISE, "Cha" },
                { ESCAPE_ARTIST, "Dex" },
                { FORGERY, "Int" },
                { GATHER_INFORMATION, "Cha" },
                { HANDLE_ANIMAL, "Cha" },
                { HEAL, "Wis" },
                { HIDE, "Dex" },
                { IAIJUTSU_FOCUS, "Cha" },
                { INTIMIDATE, "Cha" },
                { JUMP, "Str" },
                { KNOWLEDGE_ARCANA, "Int" },
                { KNOWLEDGE_ARCHITECTURE_AND_ENGINEERING, "Int" },
                { KNOWLEDGE_DUNGEONEERING, "Int" },
                { KNOWLEDGE_GEOGRAPHY, "Int" },
                { KNOWLEDGE_HISTORY, "Int" },
                { KNOWLEDGE_LOCAL, "Int" },
                { KNOWLEDGE_NATURE, "Int" },
                { KNOWLEDGE_NOBILITY_AND_ROYALTY, "Int" },
                { KNOWLEDGE_PSIONICS, "Int" },
                { KNOWLEDGE_RELIGION, "Int" },
                { KNOWLEDGE_THE_PLANES, "Int" },
                { LISTEN, "Wis" },
                { MARTIAL_LORE, "Int" },
                { MOVE_SILENTLY, "Dex" },
                { OPEN_LOCK, "Dex" },
                { PERFORM_ACT, "Cha" },
                { PERFORM_COMEDY, "Cha" },
                { PERFORM_DANCE, "Cha" },
                { PERFORM_KEYBOARD_INSTRUMENTS, "Cha" },
                { PERFORM_ORATORY, "Cha" },
                { PERFORM_PERCUSSION_INSTRUMENTS, "Cha" },
                { PERFORM_STRING_INSTRUMENTS, "Cha" },
                { PERFORM_WIND_INSTRUMENTS, "Cha" },
                { PERFORM_SING, "Cha" },
                { PROFESSION, "Wis" },
                { PSICRAFT, "Int" },
                { RIDE, "Dex" },
                { SEARCH, "Int" },
                { SENSE_MOTIVE, "Wis" },
                { SLEIGHT_OF_HAND, "Dex" },
                { SPELLCRAFT, "Int" },
                { SPOT, "Wis" },
                { SURVIVAL, "Wis" },
                { SWIM, "Str" },
                { TRUESPEAK, "Int" },
                { TUMBLE, "Dex" },
                { USE_MAGIC_DEVICE, "Cha" },
                { USE_PSIONIC_DEVICE, "Cha" },
                { USE_ROPE, "Dex" }
            };

        private readonly DataGridView grid = new DataGridView();
        private readonly ContextMenuStrip addSkillMenu = new ContextMenuStrip();

        private CharacterTabCoordinator? _coordinator;
        private bool _isRebuilding;
        private int _renderedLevelCount = -1;
        private string[] _renderedSkills = Array.Empty<string>();

        public DataGridView Grid => grid;

        public LevelsAndSkillsControl() {
            SuspendLayout();

            Font = AppFonts.Default;
            BackColor = Color.FromArgb(250, 248, 244);

            ConfigureGrid(grid);
            grid.Name = "dgvLevelsAndSkills";
            grid.Dock = DockStyle.Fill;
            grid.CellPainting += Grid_CellPainting;
            grid.CellMouseClick += Grid_CellMouseClick;
            grid.CellValueChanged += Grid_CellValueChanged;
            grid.CurrentCellChanged += Grid_CurrentCellChanged;
            grid.CellBeginEdit += Grid_CellBeginEdit;

            Controls.Add(grid);

            ResumeLayout(false);
            PerformLayout();
        }

        public void BindCoordinator(CharacterTabCoordinator coordinator) {
            if (_coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _coordinator.RefreshRequested += OnRefreshRequested;
            RefreshFromCoordinator();
        }

        protected override void Dispose(bool disposing) {
            if (disposing && _coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            base.Dispose(disposing);
        }

        public static string FormatRemainingPointsText(int remaining) {
            if (remaining == 0) {
                return "";
            }
            return remaining < 0
                ? $"{-remaining} too many\nskill points"
                : $"{remaining} remaining\nskill points";
        }

        public string GetAddLevelRowLabel() {
            if (_coordinator == null) {
                return "+ Add Level 1";
            }
            int nextLevel = _coordinator.CurrentLevelCount + 1;
            int xpNeeded = _coordinator.ExperienceToNextLevel;
            return xpNeeded <= 0
                ? $"+ Add Level {nextLevel}"
                : $"{xpNeeded:#,###} to level {nextLevel}";
        }

        public void TriggerCellClickForTest(int columnIndex, int rowIndex) {
            HandleCellClick(columnIndex, rowIndex);
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.XpOnly) {
                if (_renderedLevelCount >= 0 && _renderedLevelCount < grid.Rows.Count) {
                    grid.InvalidateRow(_renderedLevelCount);
                }
                return;
            }
            RefreshFromCoordinator();
        }

        private void RefreshFromCoordinator() {
            if (_coordinator == null || _coordinator.Session == null) {
                return;
            }

            int levelCount = _coordinator.CurrentLevelCount;
            string[] activeSkills = _coordinator.ActiveSkills.ToArray();
            bool structureChanged = levelCount != _renderedLevelCount ||
                                    !activeSkills.SequenceEqual(_renderedSkills, StringComparer.Ordinal);

            if (structureChanged) {
                RebuildGrid(levelCount, activeSkills);
            } else {
                UpdateRowValues(levelCount, activeSkills);
            }

            ApplyModeVisibility();
            grid.Invalidate();
        }

        private void RebuildGrid(int levelCount, string[] activeSkills) {
            _isRebuilding = true;
            try {
                if (grid.IsCurrentCellInEditMode) {
                    grid.EndEdit();
                }
                grid.Columns.Clear();
                grid.Rows.Clear();

                var levelCol = new DataGridViewTextBoxColumn {
                    Name = ColLevel,
                    HeaderText = "Level",
                    Width = FrozenLevelColumnWidth,
                    Frozen = true,
                    ReadOnly = true,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                grid.Columns.Add(levelCol);

                foreach (string skill in activeSkills) {
                    var (shortName, ability) = GetSkillDisplay(skill);
                    var skillCol = new SkillRankColumn {
                        Name = skill,
                        HeaderText = $"{shortName}\n({ability})",
                        ToolTipText = skill,
                        Width = 64,
                        SortMode = DataGridViewColumnSortMode.NotSortable
                    };
                    grid.Columns.Add(skillCol);
                }

                var addSkillCol = new DataGridViewTextBoxColumn {
                    Name = ColTrailingAddSkill,
                    HeaderText = "+ Add Skill",
                    Width = 84,
                    ReadOnly = true,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                grid.Columns.Add(addSkillCol);

                for (int i = 0; i < levelCount; i++) {
                    int rowIdx = grid.Rows.Add();
                    grid.Rows[rowIdx].Height = 52;
                }

                int addRowIdx = grid.Rows.Add();
                var addRow = grid.Rows[addRowIdx];
                addRow.Height = 40;
                addRow.ReadOnly = true;

                _renderedLevelCount = levelCount;
                _renderedSkills = activeSkills;

                UpdateRowValues(levelCount, activeSkills);
            } finally {
                _isRebuilding = false;
            }
        }

        private void UpdateRowValues(int levelCount, string[] activeSkills) {
            if (_coordinator == null) {
                return;
            }

            _isRebuilding = true;
            try {
                for (int i = 0; i < levelCount; i++) {
                    var row = grid.Rows[i];
                    var summary = _coordinator.GetLevelRow(i);
                    row.Cells[ColLevel].Value = $"Lv {summary.LevelNumber}  {summary.ClassName} {summary.ClassLevel}".Trim();

                    foreach (string skill in activeSkills) {
                        var cell = (SkillRankCell)row.Cells[skill];
                        cell.Value = _coordinator.GetSkillRanks(skill, i);
                        cell.IsClassSkill = _coordinator.IsClassSkill(skill, i);
                        cell.TooManyRanks = _coordinator.TooManySkillRanks(skill, i);
                        cell.StepDeltaApplied -= OnCellStepDeltaApplied;
                        cell.StepDeltaApplied += OnCellStepDeltaApplied;
                    }
                }
            } finally {
                _isRebuilding = false;
            }
        }

        private void ApplyModeVisibility() {
            if (_coordinator == null) {
                return;
            }

            bool isSkills = _coordinator.RightPaneMode == RightPaneMode.Skills;
            foreach (DataGridViewColumn col in grid.Columns) {
                col.Visible = col.Name == ColLevel || isSkills;
            }
        }

        private void OnCellStepDeltaApplied(object? sender, SkillStepEventArgs e) {
            if (_coordinator == null || e.RowIndex < 0 || e.RowIndex >= _coordinator.CurrentLevelCount) {
                return;
            }
            string skillName = grid.Columns[e.ColumnIndex].Name;
            int current = _coordinator.GetSkillRanks(skillName, e.RowIndex);
            int updated = Math.Max(0, current + e.Delta);
            _coordinator.SetSkillRanks(skillName, e.RowIndex, updated);
        }

        private void Grid_CellValueChanged(object? sender, DataGridViewCellEventArgs e) {
            if (_isRebuilding || _coordinator == null || e.RowIndex < 0 || e.RowIndex >= _coordinator.CurrentLevelCount) {
                return;
            }
            var col = grid.Columns[e.ColumnIndex];
            if (!(col is SkillRankColumn)) {
                return;
            }

            object? raw = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            _coordinator.SetSkillRanks(col.Name, e.RowIndex, raw?.ToString() ?? "0");
        }

        private void Grid_CellMouseClick(object? sender, DataGridViewCellMouseEventArgs e) {
            HandleCellClick(e.ColumnIndex, e.RowIndex);
        }

        private void HandleCellClick(int columnIndex, int rowIndex) {
            if (_coordinator == null || columnIndex < 0 || columnIndex >= grid.Columns.Count) {
                return;
            }

            if (rowIndex == -1 && grid.Columns[columnIndex].Name == ColTrailingAddSkill) {
                var headerRect = grid.GetCellDisplayRectangle(columnIndex, -1, false);
                ShowAddSkillMenu(new Point(headerRect.Left, headerRect.Bottom));
                return;
            }

            if (rowIndex < 0) {
                return;
            }

            if (rowIndex == _coordinator.CurrentLevelCount && columnIndex == 0) {
                _coordinator.AddLevel();
                return;
            }

            if (rowIndex < _coordinator.CurrentLevelCount && columnIndex == 0) {
                _coordinator.SelectLevel(rowIndex);
            }
        }

        private void ShowAddSkillMenu(Point location) {
            if (_coordinator == null) {
                return;
            }

            addSkillMenu.Items.Clear();
            var remaining = _coordinator.AvailableSkillsToAdd;
            if (remaining.Count == 0) {
                addSkillMenu.Items.Add(new ToolStripMenuItem("(All skills added)") { Enabled = false });
            } else {
                foreach (string skill in remaining) {
                    string captured = skill;
                    var (_, ability) = GetSkillDisplay(captured);
                    addSkillMenu.Items.Add($"{captured} ({ability})", null, (_, __) => _coordinator.AddSkill(captured));
                }
            }
            addSkillMenu.Show(grid, location);
        }

        private void Grid_CellBeginEdit(object? sender, DataGridViewCellCancelEventArgs e) {
            if (_coordinator == null || e.RowIndex < 0 || e.RowIndex >= _coordinator.CurrentLevelCount ||
                !(grid.Columns[e.ColumnIndex] is SkillRankColumn)) {
                e.Cancel = true;
                return;
            }
            if (grid.Rows[e.RowIndex].Cells[e.ColumnIndex] is SkillRankCell skillCell &&
                skillCell.SuppressBeginEditFromStepper) {
                e.Cancel = true;
            }
        }

        private void Grid_CurrentCellChanged(object? sender, EventArgs e) {
            if (_isRebuilding || _coordinator == null || grid.CurrentCell == null) {
                return;
            }
            var cell = grid.CurrentCell;
            if (cell.RowIndex >= 0 && cell.RowIndex < _coordinator.CurrentLevelCount &&
                grid.Columns[cell.ColumnIndex] is SkillRankColumn) {
                _coordinator.SelectLevel(cell.RowIndex);
            }
        }

        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e) {
            if (e.RowIndex == -1 && e.ColumnIndex >= 0 && grid.Columns[e.ColumnIndex].Name == ColTrailingAddSkill) {
                e.PaintBackground(e.CellBounds, false);
                using (var bg = new SolidBrush(Color.FromArgb(153, 27, 27)))
                using (var font = new Font("Segoe UI", 8.5f, FontStyle.Bold)) {
                    var btnRect = Rectangle.Inflate(e.CellBounds, -6, -8);
                    e.Graphics.FillRectangle(bg, btnRect);
                    TextRenderer.DrawText(e.Graphics, "+ Add Skill", font, btnRect, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                e.Handled = true;
                return;
            }

            if (_coordinator == null || e.RowIndex < 0 || e.ColumnIndex < 0) {
                return;
            }

            int levelCount = _coordinator.CurrentLevelCount;
            if (e.RowIndex == levelCount) {
                using (var bg = new SolidBrush(Color.FromArgb(245, 240, 232))) {
                    e.Graphics.FillRectangle(bg, e.CellBounds);
                }
                using (var pen = new Pen(Color.FromArgb(214, 207, 196))) {
                    e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                }
                if (e.ColumnIndex == 0) {
                    bool hasEnoughXp = _coordinator.ExperienceToNextLevel <= 0;
                    string label = GetAddLevelRowLabel();
                    Color textColor = hasEnoughXp
                        ? Color.FromArgb(153, 27, 27)
                        : Color.FromArgb(120, 113, 108);
                    using (var font = new Font("Segoe UI", 9f, FontStyle.Bold)) {
                        var padded = new Rectangle(e.CellBounds.Left + 8, e.CellBounds.Top, e.CellBounds.Width - 18, e.CellBounds.Height);
                        TextRenderer.DrawText(e.Graphics, label, font, padded, textColor,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                    }
                }
                e.Handled = true;
                return;
            }

            if (e.RowIndex >= levelCount) {
                return;
            }

            var level = _coordinator.GetLevelRow(e.RowIndex);

            if (e.ColumnIndex == 0) {
                bool isSelected = e.RowIndex == _coordinator.SelectedLevelIndex;
                Color bgColor = isSelected ? CharacterTabPalette.SelectedRowBg : CharacterTabPalette.BgCanvas;
                using (var bg = new SolidBrush(bgColor)) {
                    e.Graphics.FillRectangle(bg, e.CellBounds);
                }
                if (isSelected) {
                    using (var accent = new SolidBrush(CharacterTabPalette.Crimson)) {
                        e.Graphics.FillRectangle(accent, e.CellBounds.Left, e.CellBounds.Top, 4, e.CellBounds.Height);
                    }
                }
                using (var bottomBorder = new Pen(CharacterTabPalette.Rule))
                using (var rightBorder = new Pen(CharacterTabPalette.RuleStrong)) {
                    e.Graphics.DrawLine(bottomBorder, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                    e.Graphics.DrawLine(rightBorder, e.CellBounds.Right - 1, e.CellBounds.Top, e.CellBounds.Right - 1, e.CellBounds.Bottom);
                }

                // Left: large serif level number
                using (var numFont = new Font("Georgia", 13f, FontStyle.Bold)) {
                    var numRect = new Rectangle(e.CellBounds.Left + 8, e.CellBounds.Top + 4, 30, e.CellBounds.Height - 8);
                    Color numColor = isSelected ? CharacterTabPalette.Crimson : CharacterTabPalette.InkMuted;
                    TextRenderer.DrawText(e.Graphics, level.LevelNumber.ToString(), numFont, numRect, numColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                // Right: ability increment (+STR / +1?) and remaining skill points
                int rightUsedWidth = 8;
                var spRect = new Rectangle(e.CellBounds.Right - 96, e.CellBounds.Top + 4, 88, e.CellBounds.Height - 8);
                DrawRemainingPointsLabel(e.Graphics, spRect, level.RemainingSkillPoints);
                if (level.RemainingSkillPoints != 0) {
                    rightUsedWidth += 92;
                }

                if (level.IsAbilityIncrementEligible) {
                    string incText = string.IsNullOrWhiteSpace(level.AbilityIncrement) ? "+1?" : $"+{level.AbilityIncrement}";
                    Color incColor = string.IsNullOrWhiteSpace(level.AbilityIncrement) ? CharacterTabPalette.Brass : CharacterTabPalette.Steel;
                    var incFont = AppFonts.Scala(9f, FontStyle.Bold);
                    var incRect = new Rectangle(e.CellBounds.Right - rightUsedWidth - 46, e.CellBounds.Top + 4, 44, e.CellBounds.Height - 8);
                    TextRenderer.DrawText(e.Graphics, incText, incFont, incRect, incColor,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                    rightUsedWidth += 48;
                }

                // Middle: Class Level · HP + granted features summary
                int textLeft = e.CellBounds.Left + 44;
                int textWidth = Math.Max(60, e.CellBounds.Right - rightUsedWidth - textLeft - 4);
                bool hasClass = !string.IsNullOrWhiteSpace(level.ClassName);
                string classPart = hasClass ? $"{level.ClassName} {level.ClassLevel}" : "Choose class…";
                int conMod = _coordinator.ConModifier;
                string conPart = conMod >= 0 ? $"+{conMod}" : conMod.ToString();
                bool hasRolledHp = level.RolledHp > 0;
                string featSummary = _coordinator.GetClassFeatureSummary(e.RowIndex);
                string line2 = !hasClass ? "—" : featSummary;
                bool hasLine2 = !string.IsNullOrWhiteSpace(line2);
                int line1Top = hasLine2 ? e.CellBounds.Top + 7 : e.CellBounds.Top + (e.CellBounds.Height - 18) / 2;

                var clsFont = AppFonts.Scala(9.25f, hasClass ? FontStyle.Bold : FontStyle.Italic);
                var hpFont = AppFonts.Scala(8.75f, FontStyle.Regular);
                var featFont = AppFonts.Scala(8f, FontStyle.Regular);
                var clsRect = new Rectangle(textLeft, line1Top, textWidth, 18);
                Color clsColor = hasClass ? CharacterTabPalette.Ink : CharacterTabPalette.Brass;
                Size clsSize = TextRenderer.MeasureText(e.Graphics, classPart, clsFont, clsRect.Size, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(e.Graphics, classPart, clsFont, clsRect, clsColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                int hpLeft = textLeft + Math.Min(clsSize.Width, textWidth);
                int hpWidth = Math.Max(0, textLeft + textWidth - hpLeft);
                if (hpWidth > 12) {
                    if (hasRolledHp) {
                        var hpRect = new Rectangle(hpLeft, line1Top, hpWidth, 18);
                        TextRenderer.DrawText(e.Graphics, $" · HP {level.RolledHp}{conPart}", hpFont, hpRect, CharacterTabPalette.InkMuted,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    } else {
                        const string sep = " · ";
                        Size sepSize = TextRenderer.MeasureText(e.Graphics, sep, hpFont, new Size(hpWidth, 18), TextFormatFlags.NoPadding);
                        var sepRect = new Rectangle(hpLeft, line1Top, hpWidth, 18);
                        TextRenderer.DrawText(e.Graphics, sep, hpFont, sepRect, CharacterTabPalette.InkMuted,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                        int unrolledLeft = hpLeft + sepSize.Width;
                        int unrolledWidth = Math.Max(0, textLeft + textWidth - unrolledLeft);
                        if (unrolledWidth > 8) {
                            var unrolledRect = new Rectangle(unrolledLeft, line1Top, unrolledWidth, 18);
                            TextRenderer.DrawText(e.Graphics, "HP unrolled", hpFont, unrolledRect, CharacterTabPalette.Brass,
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        }
                    }
                }

                if (hasLine2) {
                    var featRect = new Rectangle(textLeft, e.CellBounds.Top + 27, textWidth, 18);
                    TextRenderer.DrawText(e.Graphics, line2, featFont, featRect, CharacterTabPalette.InkMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }

                e.Handled = true;
                return;
            }

            if (grid.Columns[e.ColumnIndex].Name == ColTrailingAddSkill) {
                using (var bg = new SolidBrush(Color.FromArgb(245, 240, 232))) {
                    e.Graphics.FillRectangle(bg, e.CellBounds);
                }
                e.Handled = true;
            }
        }

        private static void DrawRemainingPointsLabel(Graphics g, Rectangle rect, int remaining) {
            string text = FormatRemainingPointsText(remaining);
            if (text.Length == 0) {
                return;
            }
            Color fg = remaining < 0
                ? Color.FromArgb(185, 28, 28)
                : Color.FromArgb(21, 128, 61);
            using (var font = new Font("Segoe UI", 8f, FontStyle.Bold)) {
                TextRenderer.DrawText(g, text, font, rect, fg,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        private static (string ShortName, string Ability) GetSkillDisplay(string skillName) {
            string shortName = FormUtils.ShortName(skillName);
            string ability = SkillAbilityMap.TryGetValue(skillName, out string? ab) ? ab : "";
            return (shortName, ability);
        }

        private static void ConfigureGrid(DataGridView g) {
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.AllowUserToOrderColumns = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.CellSelect;
            g.MultiSelect = false;
            g.EditMode = DataGridViewEditMode.EditOnEnter;
            g.StandardTab = false;
            g.BackgroundColor = Color.FromArgb(250, 248, 244);
            g.CellBorderStyle = DataGridViewCellBorderStyle.None;
            g.GridColor = Color.FromArgb(214, 207, 196);
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 46;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 230, 219);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(41, 37, 36);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            g.RowTemplate.Height = 52;
        }
    }

    public sealed class SkillStepEventArgs : EventArgs {
        public int RowIndex { get; }
        public int ColumnIndex { get; }
        public int Delta { get; }

        public SkillStepEventArgs(int rowIndex, int columnIndex, int delta) {
            RowIndex = rowIndex;
            ColumnIndex = columnIndex;
            Delta = delta;
        }
    }

    public sealed class SkillRankColumn : DataGridViewColumn {
        public SkillRankColumn() : base(new SkillRankCell()) { }
    }

    public sealed class SkillRankCell : DataGridViewTextBoxCell {
        private const int StepperWidth = 16;
        private const int BoxPadX = 4;
        private const int BoxPadY = 10;

        public bool IsClassSkill { get; set; }
        public bool TooManyRanks { get; set; }
        public bool SuppressBeginEditFromStepper { get; private set; }

        public event EventHandler<SkillStepEventArgs>? StepDeltaApplied;

        public override Type EditType => typeof(SkillRankEditingControl);
        public override Type ValueType => typeof(int);
        public override object DefaultNewRowValue => 0;

        public override object Clone() {
            var copy = (SkillRankCell)base.Clone();
            copy.IsClassSkill = IsClassSkill;
            copy.TooManyRanks = TooManyRanks;
            return copy;
        }

        public void TriggerMouseDownForTest(DataGridViewCellMouseEventArgs e) => OnMouseDown(e);
        public void TriggerMouseUpForTest(DataGridViewCellMouseEventArgs e) => OnMouseUp(e);

        private static Rectangle GetInputBoxRect(Rectangle cellBounds) {
            return new Rectangle(
                cellBounds.Left + BoxPadX,
                cellBounds.Top + BoxPadY,
                Math.Max(28, cellBounds.Width - BoxPadX * 2),
                Math.Max(22, cellBounds.Height - BoxPadY * 2));
        }

        protected override void Paint(
            Graphics graphics,
            Rectangle clipBounds,
            Rectangle cellBounds,
            int rowIndex,
            DataGridViewElementStates cellState,
            object? value,
            object? formattedValue,
            string? errorText,
            DataGridViewCellStyle cellStyle,
            DataGridViewAdvancedBorderStyle advancedBorderStyle,
            DataGridViewPaintParts paintParts) {
            int rank = value is int i ? i : 0;
            bool isCurrent = (cellState & DataGridViewElementStates.Selected) != 0 ||
                             (DataGridView?.CurrentCellAddress.X == ColumnIndex && DataGridView?.CurrentCellAddress.Y == RowIndex);

            using (var canvasBrush = new SolidBrush(Color.FromArgb(250, 248, 244))) {
                graphics.FillRectangle(canvasBrush, cellBounds);
            }

            Rectangle boxRect = GetInputBoxRect(cellBounds);
            Color boxFill = IsClassSkill
                ? Color.FromArgb(204, 242, 246)
                : Color.FromArgb(252, 206, 214);
            Color borderColor = TooManyRanks || isCurrent
                ? Color.FromArgb(153, 27, 27)
                : Color.FromArgb(175, 170, 165);

            using (var fillBrush = new SolidBrush(boxFill))
            using (var boxPen = new Pen(borderColor, (isCurrent || TooManyRanks) ? 2f : 1f))
            using (var stepBg = new SolidBrush(Color.FromArgb(245, 242, 238)))
            using (var stepSep = new Pen(Color.FromArgb(190, 185, 178))) {
                graphics.FillRectangle(fillBrush, boxRect);

                var stepperArea = new Rectangle(boxRect.Right - StepperWidth, boxRect.Top + 1, StepperWidth - 1, boxRect.Height - 2);
                var plusRect = new Rectangle(stepperArea.Left, stepperArea.Top, stepperArea.Width, stepperArea.Height / 2);
                var minusRect = new Rectangle(stepperArea.Left, plusRect.Bottom, stepperArea.Width, stepperArea.Height - plusRect.Height);

                graphics.FillRectangle(stepBg, stepperArea);
                graphics.DrawLine(stepSep, stepperArea.Left, stepperArea.Top, stepperArea.Left, stepperArea.Bottom);
                graphics.DrawLine(stepSep, stepperArea.Left, plusRect.Bottom, stepperArea.Right, plusRect.Bottom);

                using (var stepFont = new Font("Segoe UI", 7.5f, FontStyle.Bold)) {
                    TextRenderer.DrawText(graphics, "+", stepFont, plusRect, Color.FromArgb(68, 64, 60),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(graphics, "-", stepFont, minusRect, Color.FromArgb(68, 64, 60),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                if (rank > 0) {
                    var textRect = new Rectangle(boxRect.Left + 2, boxRect.Top + 1, boxRect.Width - StepperWidth - 4, boxRect.Height - 2);
                    using (var rankFont = new Font("Segoe UI", 9.5f, FontStyle.Regular)) {
                        TextRenderer.DrawText(graphics, rank.ToString(), rankFont, textRect, Color.FromArgb(28, 25, 23),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                }

                graphics.DrawRectangle(boxPen, boxRect.Left, boxRect.Top, boxRect.Width - 1, boxRect.Height - 1);
            }
        }

        protected override void OnMouseDown(DataGridViewCellMouseEventArgs e) {
            if (DataGridView == null || e.RowIndex < 0) {
                base.OnMouseDown(e);
                return;
            }

            Rectangle cellBounds = DataGridView.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
            int boxRight = cellBounds.Width - BoxPadX;
            int stepperLeft = boxRight - StepperWidth;
            if (e.X >= stepperLeft && e.X <= boxRight &&
                e.Y >= BoxPadY && e.Y <= cellBounds.Height - BoxPadY) {
                int delta = e.Y < cellBounds.Height / 2 ? 1 : -1;
                SuppressBeginEditFromStepper = true;
                if (DataGridView.IsCurrentCellInEditMode) {
                    DataGridView.EndEdit();
                }
                StepDeltaApplied?.Invoke(this, new SkillStepEventArgs(e.RowIndex, e.ColumnIndex, delta));
                return;
            }

            SuppressBeginEditFromStepper = false;
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(DataGridViewCellMouseEventArgs e) {
            base.OnMouseUp(e);
            SuppressBeginEditFromStepper = false;
        }

        public override void InitializeEditingControl(int rowIndex, object initialFormattedValue, DataGridViewCellStyle dataGridViewCellStyle) {
            base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);
            if (DataGridView?.EditingControl is SkillRankEditingControl ctl) {
                ctl.RankText = Value?.ToString() ?? "0";
                ctl.SelectAllText();
            }
        }
    }

    public sealed class SkillRankEditingControl : Panel, IDataGridViewEditingControl {
        private const int StepperWidth = 16;
        private const int BoxPadX = 4;
        private const int BoxPadY = 10;
        private readonly Panel innerBox = new Panel();
        private readonly TextBox textBox = new TextBox();
        private readonly Panel stepperPanel = new Panel();
        private readonly Button btnPlus = new Button();
        private readonly Button btnMinus = new Button();

        private DataGridView? dataGridView;
        private bool valueChanged;
        private int rowIndex;
        private bool suppressTextChanged;

        public Button PlusButton => btnPlus;
        public Button MinusButton => btnMinus;
        public TextBox InputTextBox => textBox;

        public SkillRankEditingControl() {
            BackColor = Color.FromArgb(250, 248, 244);

            innerBox.BackColor = Color.FromArgb(255, 251, 235);
            innerBox.BorderStyle = BorderStyle.FixedSingle;

            textBox.BorderStyle = BorderStyle.None;
            textBox.TextAlign = HorizontalAlignment.Center;
            textBox.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            textBox.BackColor = Color.FromArgb(255, 251, 235);
            textBox.ForeColor = Color.FromArgb(28, 25, 23);
            textBox.TextChanged += (_, __) => {
                if (suppressTextChanged) {
                    return;
                }
                valueChanged = true;
                dataGridView?.NotifyCurrentCellDirty(true);
            };

            stepperPanel.Dock = DockStyle.Right;
            stepperPanel.Width = StepperWidth;
            stepperPanel.BackColor = Color.FromArgb(245, 242, 238);

            btnPlus.Text = "+";
            btnPlus.FlatStyle = FlatStyle.Flat;
            btnPlus.FlatAppearance.BorderSize = 1;
            btnPlus.FlatAppearance.BorderColor = Color.FromArgb(190, 185, 178);
            btnPlus.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            btnPlus.ForeColor = Color.FromArgb(68, 64, 60);
            btnPlus.BackColor = Color.FromArgb(245, 242, 238);
            btnPlus.TabStop = false;
            btnPlus.Click += (_, __) => StepInEditor(1);

            btnMinus.Text = "-";
            btnMinus.FlatStyle = FlatStyle.Flat;
            btnMinus.FlatAppearance.BorderSize = 1;
            btnMinus.FlatAppearance.BorderColor = Color.FromArgb(190, 185, 178);
            btnMinus.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            btnMinus.ForeColor = Color.FromArgb(68, 64, 60);
            btnMinus.BackColor = Color.FromArgb(245, 242, 238);
            btnMinus.TabStop = false;
            btnMinus.Click += (_, __) => StepInEditor(-1);

            stepperPanel.Controls.Add(btnPlus);
            stepperPanel.Controls.Add(btnMinus);

            innerBox.Controls.Add(textBox);
            innerBox.Controls.Add(stepperPanel);
            Controls.Add(innerBox);

            Resize += (_, __) => LayoutChildren();
            GotFocus += (_, __) => textBox.Focus();
        }

        private void LayoutChildren() {
            int boxW = Math.Max(28, Width - BoxPadX * 2);
            int boxH = Math.Max(22, Height - BoxPadY * 2);
            innerBox.SetBounds(BoxPadX, BoxPadY, boxW, boxH);

            int innerH = innerBox.ClientSize.Height;
            int innerW = innerBox.ClientSize.Width;
            int halfH = innerH / 2;
            btnPlus.SetBounds(0, 0, StepperWidth, halfH);
            btnMinus.SetBounds(0, halfH, StepperWidth, innerH - halfH);

            int tbHeight = textBox.PreferredHeight;
            int tbTop = Math.Max(0, (innerH - tbHeight) / 2);
            textBox.SetBounds(2, tbTop, Math.Max(10, innerW - StepperWidth - 4), tbHeight);
        }

        private void StepInEditor(int delta) {
            int current = int.TryParse(textBox.Text, out int v) ? v : 0;
            int next = Math.Max(0, current + delta);
            textBox.Text = next.ToString();
            valueChanged = true;
            dataGridView?.NotifyCurrentCellDirty(true);
            dataGridView?.CommitEdit(DataGridViewDataErrorContexts.Commit);
            textBox.Focus();
            textBox.SelectAll();
        }

        public string RankText {
            get => textBox.Text;
            set {
                suppressTextChanged = true;
                textBox.Text = value;
                suppressTextChanged = false;
            }
        }

        public void SelectAllText() {
            textBox.Focus();
            textBox.SelectAll();
        }

        public object EditingControlFormattedValue {
            get => textBox.Text;
            set => RankText = value?.ToString() ?? "0";
        }

        public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context) => EditingControlFormattedValue;

        public void ApplyCellStyleToEditingControl(DataGridViewCellStyle dataGridViewCellStyle) {
            textBox.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            textBox.ForeColor = Color.FromArgb(28, 25, 23);
            textBox.BackColor = Color.FromArgb(255, 251, 235);
            innerBox.BackColor = Color.FromArgb(255, 251, 235);
            BackColor = Color.FromArgb(250, 248, 244);
        }

        public int EditingControlRowIndex {
            get => rowIndex;
            set => rowIndex = value;
        }

        public bool EditingControlWantsInputKey(Keys keyData, bool dataGridViewWantsInputKey) {
            switch (keyData & Keys.KeyCode) {
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                case Keys.Back:
                case Keys.Delete:
                    return true;
                default:
                    return !dataGridViewWantsInputKey;
            }
        }

        public void PrepareEditingControlForEdit(bool selectAll) {
            LayoutChildren();
            textBox.Focus();
            if (selectAll) {
                textBox.SelectAll();
            }
        }

        public bool RepositionEditingControlOnValueChange => false;

        public DataGridView? EditingControlDataGridView {
            get => dataGridView;
            set => dataGridView = value;
        }

        public bool EditingControlValueChanged {
            get => valueChanged;
            set => valueChanged = value;
        }

        public Cursor EditingPanelCursor => Cursors.IBeam;
    }
}
