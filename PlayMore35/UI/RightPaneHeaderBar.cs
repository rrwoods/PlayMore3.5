using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public sealed class HeaderModificationGroupHeader {
        public string Label { get; }

        public HeaderModificationGroupHeader(string label) {
            Label = label ?? "";
        }

        public override string ToString() => Label;
    }

    public class RightPaneHeaderBar : UserControl {
        private const int EM_SETCUEBANNER = 0x1501;
        private static readonly string[] AbilityChoices = { "", STR, DEX, CON, INT, WIS, CHA };

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly Label lblClass;
        private readonly ComboBox cboClass;
        private readonly Label lblModArrow;
        private readonly Panel pnlModSelectorFrame;
        private readonly ComboBox cboHeaderModification;
        private readonly Label lblLockedVariant;
        private readonly Label lblHeaderModWarning;
        private readonly ToolTip _toolTip;
        private readonly Label lblHp;
        private readonly TextBox txtHp;
        private readonly Label lblHitDie;
        private readonly Label lblAbilityIncrement;
        private readonly ComboBox cboAbilityIncrement;
        private readonly Button btnDetailsMode;
        private readonly Button btnSkillsMode;

        private BuildTabCoordinator? _coordinator;
        private string _hpCueText = "";
        private bool _isRefreshing;
        private bool _headerModActive;
        private int _lastValidModIndex;

        public ComboBox ClassSelector => cboClass;
        public ComboBox HeaderModificationSelector => cboHeaderModification;
        public Label LockedVariantLabel => lblLockedVariant;
        public Label HeaderModificationWarningBadge => lblHeaderModWarning;
        public TextBox HpTextBox => txtHp;
        public ComboBox AbilityIncrementSelector => cboAbilityIncrement;
        public Button DetailsModeButton => btnDetailsMode;
        public Button SkillsModeButton => btnSkillsMode;

        public RightPaneHeaderBar() {
            SuspendLayout();

            Font = AppFonts.Default;
            Height = 40;
            Dock = DockStyle.Top;
            BackColor = BuildTabPalette.BgTint;
            Padding = new Padding(12, 5, 12, 5);

            var leftFlow = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = false,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            lblClass = new Label {
                Text = "Class",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 4, 0),
                ForeColor = BuildTabPalette.InkMuted
            };

            cboClass = new ComboBox {
                Name = "cboLevelClass",
                Width = 136,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FormattingEnabled = true,
                Margin = new Padding(0, 2, 6, 2)
            };
            cboClass.SelectedIndexChanged += (s, e) => CommitIfInteractive(() =>
                _coordinator!.SetClassLevel(_coordinator.SelectedLevelIndex, cboClass.SelectedItem?.ToString() ?? ""));

            lblModArrow = new Label {
                Name = "lblHeaderModArrow",
                Text = "↳",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 2, 0),
                ForeColor = BuildTabPalette.InkFaint,
                Visible = false
            };

            cboHeaderModification = new ComboBox {
                Name = "cboHeaderModification",
                Width = 152,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                FlatStyle = FlatStyle.Flat,
                FormattingEnabled = true,
                BackColor = BuildTabPalette.BgCanvas,
                ForeColor = BuildTabPalette.Ink,
                Dock = DockStyle.Fill,
                Visible = false
            };
            cboHeaderModification.DrawItem += OnHeaderModificationDrawItem;
            cboHeaderModification.SelectedIndexChanged += (s, e) => {
                if (_isRefreshing) {
                    return;
                }
                if (cboHeaderModification.SelectedItem is HeaderModificationGroupHeader) {
                    _isRefreshing = true;
                    try {
                        if (_lastValidModIndex >= 0 && _lastValidModIndex < cboHeaderModification.Items.Count) {
                            cboHeaderModification.SelectedIndex = _lastValidModIndex;
                        }
                    } finally {
                        _isRefreshing = false;
                    }
                    return;
                }
                if (cboHeaderModification.SelectedItem is HeaderModificationOption opt) {
                    _lastValidModIndex = cboHeaderModification.SelectedIndex;
                    CommitIfInteractive(() => _coordinator!.ApplyHeaderModification(
                        _coordinator.SelectedLevelIndex,
                        opt.Kind,
                        opt.Kind == HeaderModificationKind.Standard ? null : opt.Id));
                }
            };

            pnlModSelectorFrame = new Panel {
                Name = "pnlHeaderModSelectorFrame",
                Width = 154,
                Height = 24,
                Padding = new Padding(1),
                Margin = new Padding(0, 2, 10, 2),
                BackColor = BuildTabPalette.BgTint,
                Visible = false
            };
            pnlModSelectorFrame.Paint += OnModSelectorFramePaint;
            pnlModSelectorFrame.Controls.Add(cboHeaderModification);

            lblLockedVariant = new Label {
                Name = "lblLockedVariant",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 10, 0),
                ForeColor = BuildTabPalette.Brass,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                Visible = false
            };

            lblHeaderModWarning = new Label {
                Name = "lblHeaderModWarning",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5, 2, 5, 2),
                Margin = new Padding(0, 4, 8, 2),
                BackColor = BuildTabPalette.AmberBg,
                ForeColor = BuildTabPalette.Brass,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                Visible = false
            };
            lblHeaderModWarning.Paint += OnHeaderModWarningPaint;
            _toolTip = new ToolTip();

            lblHp = new Label {
                Text = "HP:",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 4, 0),
                ForeColor = BuildTabPalette.InkMuted
            };

            txtHp = new TextBox {
                Name = "txtLevelHp",
                Width = 42,
                TextAlign = HorizontalAlignment.Center,
                BackColor = BuildTabPalette.BgInput,
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                Margin = new Padding(0, 2, 4, 2)
            };
            txtHp.HandleCreated += (s, e) => ApplyHpCueBanner();
            txtHp.Leave += (s, e) => CommitIfInteractive(() =>
                _coordinator!.SetRolledHp(_coordinator.SelectedLevelIndex, txtHp.Text));
            txtHp.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter) {
                    e.SuppressKeyPress = true;
                    CommitIfInteractive(() =>
                        _coordinator!.SetRolledHp(_coordinator.SelectedLevelIndex, txtHp.Text));
                }
            };

            lblHitDie = new Label {
                Name = "lblLevelHitDie",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 12, 0),
                ForeColor = BuildTabPalette.InkMuted
            };

            lblAbilityIncrement = new Label {
                Text = "+1 Ability",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 4, 0),
                ForeColor = BuildTabPalette.InkMuted
            };

            cboAbilityIncrement = new ComboBox {
                Name = "cboAbilityIncrement",
                Width = 72,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(0, 2, 8, 2)
            };
            cboAbilityIncrement.Items.AddRange(AbilityChoices);
            cboAbilityIncrement.SelectedIndexChanged += (s, e) => CommitIfInteractive(() =>
                _coordinator!.SetAbilityIncrement(_coordinator.SelectedLevelIndex, cboAbilityIncrement.SelectedItem?.ToString() ?? ""));

            leftFlow.Controls.AddRange(new Control[] {
                lblClass, cboClass, lblModArrow, pnlModSelectorFrame, lblLockedVariant, lblHeaderModWarning, lblHp, txtHp, lblHitDie, lblAbilityIncrement, cboAbilityIncrement
            });

            var rightTogglePanel = new FlowLayoutPanel {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            btnDetailsMode = CreateModeButton("btnDetailsMode", "Details");
            btnDetailsMode.Click += (s, e) => _coordinator?.SetRightPaneMode(RightPaneMode.Details);

            btnSkillsMode = CreateModeButton("btnSkillsMode", "Skills");
            btnSkillsMode.Click += (s, e) => _coordinator?.SetRightPaneMode(RightPaneMode.Skills);

            rightTogglePanel.Controls.Add(btnDetailsMode);
            rightTogglePanel.Controls.Add(btnSkillsMode);

            // Add Fill first, Right second so pinned toggle stays visible on the right
            Controls.Add(leftFlow);
            Controls.Add(rightTogglePanel);

            ResumeLayout(false);
            PerformLayout();
        }

        public void BindCoordinator(BuildTabCoordinator coordinator) {
            if (_coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _coordinator.RefreshRequested += OnRefreshRequested;
            RefreshFromCoordinator();
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                if (_coordinator != null) {
                    _coordinator.RefreshRequested -= OnRefreshRequested;
                }
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.CharacterState) {
                RefreshFromCoordinator();
            }
        }

        private void RefreshFromCoordinator() {
            if (_coordinator == null) {
                return;
            }

            _isRefreshing = true;
            try {
                bool isSkills = _coordinator.RightPaneMode == RightPaneMode.Skills;
                int idx = _coordinator.SelectedLevelIndex;
                bool hasUnspentSkillPoints = !isSkills &&
                    _coordinator.Session != null &&
                    idx >= 0 &&
                    idx < _coordinator.CurrentLevelCount &&
                    _coordinator.GetLevelRow(idx).RemainingSkillPoints > 0;
                ApplyModeButtonStyle(btnDetailsMode, !isSkills);
                ApplyModeButtonStyle(btnSkillsMode, isSkills, ctaHighlight: hasUnspentSkillPoints);

                bool hasLevel = !isSkills && _coordinator.Session != null && idx >= 0 && idx < _coordinator.CurrentLevelCount;

                lblClass.Visible = hasLevel;
                cboClass.Visible = hasLevel;
                lblHp.Visible = hasLevel;
                txtHp.Visible = hasLevel;
                lblHitDie.Visible = hasLevel;

                if (hasLevel) {
                    SyncClassItems();
                    var row = _coordinator.GetLevelRow(idx);
                    cboClass.SelectedItem = cboClass.Items.Contains(row.ClassName) ? row.ClassName : null;

                    var modProjection = _coordinator.GetLevelModificationProjection(idx);
                    ApplyHeaderModificationProjection(modProjection.Header);

                    txtHp.Text = row.RolledHp > 0 ? row.RolledHp.ToString() : "";
                    _hpCueText = row.HitDieLabel ?? "";
                    ApplyHpCueBanner();
                    int conMod = _coordinator.ConModifier;
                    string conStr = conMod >= 0 ? $"+ {conMod}" : $"- {-conMod}";
                    string totalPart = row.RolledHp > 0 ? $"{row.RolledHp + conMod} total" : "—";
                    lblHitDie.Text = $"{conStr} CON ({totalPart})";

                    bool showAbility = row.IsAbilityIncrementEligible;
                    lblAbilityIncrement.Visible = showAbility;
                    cboAbilityIncrement.Visible = showAbility;
                    if (showAbility) {
                        cboAbilityIncrement.SelectedItem = cboAbilityIncrement.Items.Contains(row.AbilityIncrement)
                            ? row.AbilityIncrement
                            : "";
                    }
                } else {
                    lblModArrow.Visible = false;
                    pnlModSelectorFrame.Visible = false;
                    cboHeaderModification.Visible = false;
                    lblLockedVariant.Visible = false;
                    lblHeaderModWarning.Visible = false;
                    lblAbilityIncrement.Visible = false;
                    cboAbilityIncrement.Visible = false;
                }
            } finally {
                _isRefreshing = false;
            }
        }

        private void ApplyHeaderModificationProjection(HeaderModificationProjection header) {
            if (header.Mode == HeaderModificationMode.Selector) {
                SyncHeaderModificationItems(header.Options);
                int matchIndex = 0;
                for (int i = 0; i < cboHeaderModification.Items.Count; i++) {
                    if (cboHeaderModification.Items[i] is HeaderModificationOption opt &&
                        opt.Kind == header.ActiveKind &&
                        string.Equals(opt.Id, header.ActiveModificationId ?? "", StringComparison.OrdinalIgnoreCase)) {
                        matchIndex = i;
                        break;
                    }
                }
                if (cboHeaderModification.Items.Count > 0) {
                    cboHeaderModification.SelectedIndex = matchIndex;
                    _lastValidModIndex = matchIndex;
                }

                _headerModActive = header.ActiveKind != HeaderModificationKind.Standard;
                cboHeaderModification.BackColor = _headerModActive ? BuildTabPalette.AmberBg : BuildTabPalette.BgCanvas;
                cboHeaderModification.ForeColor = _headerModActive ? BuildTabPalette.Brass : BuildTabPalette.Ink;
                cboHeaderModification.Font = _headerModActive ? AppFonts.Scala(9f, FontStyle.Bold) : AppFonts.Default;
                UpdateHeaderModificationSelectorWidth(header.Options);
                pnlModSelectorFrame.Invalidate();

                lblModArrow.Visible = true;
                pnlModSelectorFrame.Visible = true;
                cboHeaderModification.Visible = true;
                lblLockedVariant.Visible = false;
                ApplyHeaderModificationWarnings(header);
            } else if (header.Mode == HeaderModificationMode.LockedVariant) {
                lblModArrow.Visible = false;
                pnlModSelectorFrame.Visible = false;
                cboHeaderModification.Visible = false;
                lblLockedVariant.Text = $"↳ {header.ActiveDisplayName}";
                lblLockedVariant.Visible = true;
                lblHeaderModWarning.Visible = false;
            } else {
                lblModArrow.Visible = false;
                pnlModSelectorFrame.Visible = false;
                cboHeaderModification.Visible = false;
                lblLockedVariant.Visible = false;
                lblHeaderModWarning.Visible = false;
            }
        }

        private void ApplyHeaderModificationWarnings(HeaderModificationProjection header) {
            if (header.ActiveWarnings.Count == 0) {
                lblHeaderModWarning.Visible = false;
                lblHeaderModWarning.Text = "";
                _toolTip.SetToolTip(lblHeaderModWarning, "");
                return;
            }
            lblHeaderModWarning.Text = $"⚠ {header.ActiveWarnings[0].Message}";
            _toolTip.SetToolTip(
                lblHeaderModWarning,
                string.Join(Environment.NewLine, header.ActiveWarnings.Select(w => w.Message)));
            lblHeaderModWarning.Visible = true;
        }

        private void SyncHeaderModificationItems(IReadOnlyList<HeaderModificationOption> options) {
            var displayItems = new List<object>();
            string currentGroup = "";
            foreach (var opt in options) {
                if (!string.IsNullOrWhiteSpace(opt.GroupLabel) &&
                    !string.Equals(opt.GroupLabel, currentGroup, StringComparison.Ordinal)) {
                    currentGroup = opt.GroupLabel;
                    displayItems.Add(new HeaderModificationGroupHeader(currentGroup));
                }
                displayItems.Add(opt);
            }

            bool same = cboHeaderModification.Items.Count == displayItems.Count;
            if (same) {
                for (int i = 0; i < displayItems.Count; i++) {
                    object existing = cboHeaderModification.Items[i];
                    object target = displayItems[i];
                    if (existing is HeaderModificationGroupHeader eg && target is HeaderModificationGroupHeader tg) {
                        if (!string.Equals(eg.Label, tg.Label, StringComparison.Ordinal)) {
                            same = false;
                            break;
                        }
                    } else if (existing is HeaderModificationOption eo && target is HeaderModificationOption to) {
                        if (eo.Kind != to.Kind ||
                            !string.Equals(eo.Id, to.Id, StringComparison.OrdinalIgnoreCase) ||
                            !string.Equals(eo.DisplayName, to.DisplayName, StringComparison.Ordinal)) {
                            same = false;
                            break;
                        }
                    } else {
                        same = false;
                        break;
                    }
                }
            }
            if (same) {
                return;
            }
            cboHeaderModification.BeginUpdate();
            try {
                cboHeaderModification.Items.Clear();
                foreach (var item in displayItems) {
                    cboHeaderModification.Items.Add(item);
                }
            } finally {
                cboHeaderModification.EndUpdate();
            }
        }

        private void UpdateHeaderModificationSelectorWidth(IReadOnlyList<HeaderModificationOption> options) {
            const int minFrameWidth = 154;
            var boldFont = AppFonts.Scala(9f, FontStyle.Bold);
            var groupFont = AppFonts.Scala(8f, FontStyle.Bold);
            int maxBoldTextWidth = 0;
            int maxDropDownTextWidth = 0;

            foreach (var opt in options) {
                int boldW = TextRenderer.MeasureText(opt.DisplayName, boldFont).Width;
                if (boldW > maxBoldTextWidth) {
                    maxBoldTextWidth = boldW;
                }
                int indent = string.IsNullOrWhiteSpace(opt.GroupLabel) ? 4 : 10;
                string dropDownText = string.IsNullOrWhiteSpace(opt.PrerequisiteText)
                    ? opt.DisplayName
                    : $"{opt.DisplayName} ({opt.PrerequisiteText})";
                int itemW = TextRenderer.MeasureText(dropDownText, AppFonts.Default).Width + indent;
                if (itemW > maxDropDownTextWidth) {
                    maxDropDownTextWidth = itemW;
                }
                if (!string.IsNullOrWhiteSpace(opt.GroupLabel)) {
                    int groupW = TextRenderer.MeasureText(opt.GroupLabel, groupFont).Width + 4;
                    if (groupW > maxDropDownTextWidth) {
                        maxDropDownTextWidth = groupW;
                    }
                }
            }

            // Account for ComboBoxEdit left indent (4), internal edit chrome (~16), dropdown arrow, and frame border (2).
            int chromeWidth = SystemInformation.VerticalScrollBarWidth + 24;
            int targetFrameWidth = Math.Max(minFrameWidth, maxBoldTextWidth + chromeWidth);
            if (pnlModSelectorFrame.Width != targetFrameWidth) {
                pnlModSelectorFrame.Width = targetFrameWidth;
            }
            cboHeaderModification.DropDownWidth = Math.Max(targetFrameWidth - 2, maxDropDownTextWidth + chromeWidth);
        }

        private void OnHeaderModificationDrawItem(object? sender, DrawItemEventArgs e) {
            if (e.Index < 0 || e.Index >= cboHeaderModification.Items.Count) {
                return;
            }
            object item = cboHeaderModification.Items[e.Index];
            bool isComboBoxEdit = (e.State & DrawItemState.ComboBoxEdit) != 0;

            if (item is HeaderModificationGroupHeader groupHeader) {
                using var bgBrush = new SolidBrush(BuildTabPalette.BgTint);
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
                var headerFont = AppFonts.Scala(8f, FontStyle.Bold);
                TextRenderer.DrawText(
                    e.Graphics,
                    groupHeader.Label,
                    headerFont,
                    new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height),
                    BuildTabPalette.InkMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                return;
            }

            bool isSelected = !isComboBoxEdit && (e.State & DrawItemState.Selected) != 0;
            Color backColor = isSelected
                ? BuildTabPalette.HoverOptBg
                : (isComboBoxEdit && _headerModActive ? BuildTabPalette.AmberBg : BuildTabPalette.BgCanvas);
            Color foreColor = isComboBoxEdit && _headerModActive
                ? BuildTabPalette.Brass
                : BuildTabPalette.Ink;

            using var brush = new SolidBrush(backColor);
            e.Graphics.FillRectangle(brush, e.Bounds);

            int indent = (!isComboBoxEdit && item is HeaderModificationOption opt && !string.IsNullOrWhiteSpace(opt.GroupLabel))
                ? 10
                : 4;
            string drawText = (!isComboBoxEdit && item is HeaderModificationOption drawOpt && !string.IsNullOrWhiteSpace(drawOpt.PrerequisiteText))
                ? $"{drawOpt.DisplayName} ({drawOpt.PrerequisiteText})"
                : (item.ToString() ?? "");
            TextRenderer.DrawText(
                e.Graphics,
                drawText,
                isComboBoxEdit && _headerModActive ? AppFonts.Scala(9f, FontStyle.Bold) : AppFonts.Default,
                new Rectangle(e.Bounds.X + indent, e.Bounds.Y, e.Bounds.Width - indent, e.Bounds.Height),
                foreColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        private void OnHeaderModWarningPaint(object? sender, PaintEventArgs e) {
            var rect = new Rectangle(0, 0, lblHeaderModWarning.Width - 1, lblHeaderModWarning.Height - 1);
            using var pen = new Pen(BuildTabPalette.AmberBorder, 1f);
            e.Graphics.DrawRectangle(pen, rect);
        }

        private void OnModSelectorFramePaint(object? sender, PaintEventArgs e) {
            var rect = new Rectangle(0, 0, pnlModSelectorFrame.Width - 1, pnlModSelectorFrame.Height - 1);
            using var pen = new Pen(
                _headerModActive ? BuildTabPalette.AmberBorder : BuildTabPalette.RuleStrong,
                1f);
            if (!_headerModActive) {
                pen.DashStyle = DashStyle.Dash;
            }
            e.Graphics.DrawRectangle(pen, rect);
        }

        private void ApplyHpCueBanner() {
            if (txtHp.IsHandleCreated) {
                SendMessage(txtHp.Handle, EM_SETCUEBANNER, new IntPtr(1), _hpCueText);
            }
        }

        private void SyncClassItems() {
            if (_coordinator == null) {
                return;
            }
            var classes = _coordinator.AvailableClasses;
            if (cboClass.Items.Count == classes.Count &&
                classes.SequenceEqual(cboClass.Items.Cast<string>())) {
                return;
            }
            cboClass.BeginUpdate();
            try {
                cboClass.Items.Clear();
                foreach (string cls in classes) {
                    cboClass.Items.Add(cls);
                }
            } finally {
                cboClass.EndUpdate();
            }
        }

        private void CommitIfInteractive(Action action) {
            if (_isRefreshing || _coordinator?.Session == null || _coordinator.SelectedLevelIndex < 0) {
                return;
            }
            action();
        }

        private static Button CreateModeButton(string name, string text) {
            return new Button {
                Name = name,
                Text = text,
                Width = 76,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                Margin = new Padding(2, 1, 2, 1)
            };
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using var pen = new Pen(BuildTabPalette.RuleStrong, 1f);
            e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }

        private static void ApplyModeButtonStyle(Button btn, bool active, bool ctaHighlight = false) {
            btn.BackColor = active ? BuildTabPalette.Crimson : BuildTabPalette.BgDeep;
            btn.ForeColor = active ? Color.White : (ctaHighlight ? BuildTabPalette.Forest : BuildTabPalette.Ink);
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = active ? BuildTabPalette.CrimsonDark : BuildTabPalette.RuleStrong;
        }
    }
}
