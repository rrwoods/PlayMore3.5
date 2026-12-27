using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public enum ManeuverCardActionState {
        Neutral,
        Usable,
        Unusable
    }

    public class ManeuverCardControl : UserControl {
        private static readonly Color PickedGreen = Color.FromArgb(22, 163, 74);
        private static readonly Color WarnAmber = Color.FromArgb(217, 119, 6);
        private static readonly Color WarnText = Color.FromArgb(180, 83, 9);
        private static readonly Color WarnBackground = Color.FromArgb(254, 243, 199);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color TextSub = Color.FromArgb(51, 65, 85);
        private static readonly Color SoftDivider = Color.FromArgb(226, 232, 240);
        private static readonly Color DefaultButtonText = Color.FromArgb(15, 23, 42);
        private static readonly Color DefaultButtonBorder = Color.FromArgb(203, 213, 225);

        private readonly ManeuverTypeColorPalette _typeColors;
        private readonly string _levelTypeText;
        private readonly string _titleText;
        private readonly string _descriptionText;
        private readonly string _actionPillText;

        private string _disciplineText;
        private string _warningTagText = "";
        private string _actionButtonText = "+ Add";
        private bool _actionButtonEnabled = true;
        private Color _actionButtonBackColor = Color.White;
        private Color _actionButtonForeColor = DefaultButtonText;
        private Color _actionButtonBorderColor = DefaultButtonBorder;

        private bool _isSelected;
        private bool _isPicked;
        private bool _isSwapMode;
        private bool _showPrerequisites;
        private ManeuverCardActionState _actionState = ManeuverCardActionState.Neutral;
        private string? _customButtonText;
        private Color? _customTopAccent;
        private Color? _customButtonBack;
        private Color? _customButtonFore;
        private bool _customButtonEnabled = true;
        private IReadOnlyList<ValidationWarning> _warnings = Array.Empty<ValidationWarning>();

        public SubsystemElement Element { get; }

        public event EventHandler? CardClicked;
        public event EventHandler? CardDoubleClicked;
        public event EventHandler? ActionClicked;

        public string LevelTypeText => _levelTypeText;
        public string TitleText => _titleText;
        public string DisciplineText => _disciplineText;
        public string DescriptionText => _descriptionText;
        public string ActionButtonText => _actionButtonText;
        public bool ActionButtonEnabled => _actionButtonEnabled;
        public bool HasWarnings => _warnings.Count > 0;
        public string WarningTagText => _warnings.Count > 0 ? _warningTagText : "";
        public Color TypeAccentColor => _typeColors.Primary;
        public Color LevelTypeBackColor => _typeColors.PillBack;
        public Color LevelTypeForeColor => _typeColors.Primary;
        public Color TitleForeColor => _typeColors.Primary;
        public string ActionPillText => _actionPillText;
        public bool ShowActionPill => _actionState != ManeuverCardActionState.Neutral && !string.IsNullOrEmpty(_actionPillText);
        public bool HasLeftAccentRail => _actionState == ManeuverCardActionState.Usable;
        public Color LeftAccentRailColor => _actionState == ManeuverCardActionState.Usable ? BuildTabPalette.ForestBorder : Color.Transparent;
        public Color EffectiveTitleForeColor => _actionState == ManeuverCardActionState.Unusable ? BuildTabPalette.InkFaint : _typeColors.Primary;
        public Color EffectiveActionPillBackColor => _actionState == ManeuverCardActionState.Usable ? BuildTabPalette.ForestBg : BuildTabPalette.BgDeep;
        public Color EffectiveActionPillForeColor => _actionState == ManeuverCardActionState.Usable ? BuildTabPalette.Forest : BuildTabPalette.InkFaint;

        public ManeuverCardActionState ActionState {
            get => _actionState;
            set {
                if (_actionState != value) {
                    _actionState = value;
                    UpdateVisuals();
                }
            }
        }

        public bool IsSelected {
            get => _isSelected;
            set {
                if (_isSelected != value) {
                    _isSelected = value;
                    UpdateVisuals();
                }
            }
        }

        public bool IsPicked {
            get => _isPicked;
            set {
                if (_isPicked != value) {
                    _isPicked = value;
                    UpdateVisuals();
                }
            }
        }

        public bool IsSwapMode {
            get => _isSwapMode;
            set {
                if (_isSwapMode != value) {
                    _isSwapMode = value;
                    UpdateVisuals();
                }
            }
        }

        public bool ShowPrerequisites {
            get => _showPrerequisites;
            set {
                if (_showPrerequisites != value) {
                    _showPrerequisites = value;
                    _disciplineText = ManeuverDisplayHelper.GetCardDisciplineOrPrerequisiteText(Element, _showPrerequisites);
                    Invalidate();
                }
            }
        }

        public IReadOnlyList<ValidationWarning> Warnings {
            get => _warnings;
            set {
                var next = value ?? Array.Empty<ValidationWarning>();
                if (WarningsEqual(_warnings, next)) return;
                _warnings = next;
                UpdateVisuals();
            }
        }

        public ManeuverCardControl(SubsystemElement element) {
            Element = element ?? throw new ArgumentNullException(nameof(element));
            _typeColors = ManeuverDisplayHelper.GetTypeColors(element);

            Font = AppFonts.Default;
            Size = new Size(178, 216);
            Margin = new Padding(0, 0, 10, 10);
            Padding = new Padding(10, 12, 10, 8);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            int level = ManeuverDisplayHelper.GetLevel(element);
            string displayType = ManeuverDisplayHelper.GetDisplayTypeLabel(element);
            _levelTypeText = $"Lvl {level} {displayType}".Trim();
            _titleText = element.Name;
            _disciplineText = ManeuverDisplayHelper.GetDiscipline(element);
            _descriptionText = ManeuverDisplayHelper.GetDescription(element);
            _actionPillText = ManeuverDisplayHelper.GetActionPillText(element);

            UpdateVisuals();
        }

        private Rectangle ActionButtonRect => new Rectangle(
            Padding.Left,
            Height - Padding.Bottom - 25,
            Math.Max(0, Width - Padding.Horizontal),
            25);

        protected override void OnMouseClick(MouseEventArgs e) {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (ActionButtonRect.Contains(e.Location)) {
                if (_actionButtonEnabled) {
                    ActionClicked?.Invoke(this, EventArgs.Empty);
                }
            } else {
                CardClicked?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e) {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (!ActionButtonRect.Contains(e.Location)) {
                CardDoubleClicked?.Invoke(this, EventArgs.Empty);
            }
        }

        public void PerformCardClick() => CardClicked?.Invoke(this, EventArgs.Empty);

        public void PerformActionClick() {
            if (_actionButtonEnabled) {
                ActionClicked?.Invoke(this, EventArgs.Empty);
            }
        }

        public void SetCustomAction(
            string? buttonText,
            Color? topAccentColor = null,
            Color? buttonBackColor = null,
            Color? buttonForeColor = null,
            bool buttonEnabled = true) {
            _customButtonText = buttonText;
            _customTopAccent = topAccentColor;
            _customButtonBack = buttonBackColor;
            _customButtonFore = buttonForeColor;
            _customButtonEnabled = buttonEnabled;
            UpdateVisuals();
        }

        private static bool WarningsEqual(IReadOnlyList<ValidationWarning> a, IReadOnlyList<ValidationWarning> b) {
            if (ReferenceEquals(a, b)) return true;
            if (a.Count != b.Count) return false;
            if (a.Count == 0) return true;
            for (int i = 0; i < a.Count; i++) {
                if (!Equals(a[i], b[i])) return false;
            }
            return true;
        }

        private void UpdateVisuals() {
            if (_isSelected) {
                BackColor = _typeColors.SelectedTint;
            } else if (_actionState == ManeuverCardActionState.Usable) {
                BackColor = BuildTabPalette.ForestBg;
            } else if (_actionState == ManeuverCardActionState.Unusable) {
                BackColor = BuildTabPalette.BgTint;
            } else {
                BackColor = Color.White;
            }

            if (_warnings.Count > 0) {
                string? tagText = _warnings.Select(w => w.TagText).FirstOrDefault(t => !string.IsNullOrEmpty(t));
                _warningTagText = !string.IsNullOrEmpty(tagText) ? tagText! : "!";
            } else {
                _warningTagText = "";
            }

            if (!string.IsNullOrEmpty(_customButtonText)) {
                _actionButtonText = _customButtonText!;
                _actionButtonEnabled = _customButtonEnabled;
                _actionButtonBackColor = _customButtonBack ?? Color.White;
                _actionButtonForeColor = _customButtonFore ?? DefaultButtonText;
                _actionButtonBorderColor = DefaultButtonBorder;
            } else if (_isPicked) {
                _actionButtonText = "✓ Selected";
                _actionButtonEnabled = true;
                _actionButtonBackColor = PickedGreen;
                _actionButtonForeColor = Color.White;
                _actionButtonBorderColor = PickedGreen;
            } else {
                _actionButtonText = _isSwapMode ? "Swap Out" : "+ Add";
                _actionButtonEnabled = true;
                _actionButtonBackColor = Color.White;
                _actionButtonForeColor = DefaultButtonText;
                _actionButtonBorderColor = DefaultButtonBorder;
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            int x0 = Padding.Left;
            int innerWidth = Math.Max(0, Width - Padding.Horizontal);
            int y = Padding.Top;

            var smallFont = AppFonts.Scala(7.5f);
            var smallBoldFont = AppFonts.Scala(7.5f, FontStyle.Bold);
            var titleFont = AppFonts.Scala(9f, FontStyle.Bold);
            var actionFont = AppFonts.Scala(8f, FontStyle.Bold);

            // Top row: level/type pill + optional action-cost pill or warning badge
            Color levelPillBack = _actionState == ManeuverCardActionState.Unusable ? BuildTabPalette.BgDeep : _typeColors.PillBack;
            Color levelPillFore = _actionState == ManeuverCardActionState.Unusable ? BuildTabPalette.InkFaint : _typeColors.Primary;
            Size pillTextSize = TextRenderer.MeasureText(
                g, _levelTypeText, smallBoldFont, new Size(innerWidth, 20), TextFormatFlags.NoPadding);
            var pillRect = new Rectangle(x0, y + 1, pillTextSize.Width + 10, pillTextSize.Height + 2);
            using (var pillBrush = new SolidBrush(levelPillBack)) {
                g.FillRectangle(pillBrush, pillRect);
            }
            TextRenderer.DrawText(
                g, _levelTypeText, smallBoldFont, pillRect, levelPillFore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (_warnings.Count > 0) {
                Rectangle warnRect;
                if (_warningTagText != "!") {
                    Size warnTextSize = TextRenderer.MeasureText(
                        g, _warningTagText, smallBoldFont, new Size(innerWidth, 20), TextFormatFlags.NoPadding);
                    int w = warnTextSize.Width + 8;
                    warnRect = new Rectangle(x0 + innerWidth - w, y + 1, w, warnTextSize.Height + 2);
                } else {
                    warnRect = new Rectangle(x0 + innerWidth - 18, y + 1, 18, 18);
                }
                using (var warnBrush = new SolidBrush(WarnBackground)) {
                    g.FillRectangle(warnBrush, warnRect);
                }
                TextRenderer.DrawText(
                    g, _warningTagText, smallBoldFont, warnRect, WarnText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            } else if (ShowActionPill) {
                Size actionPillSize = TextRenderer.MeasureText(
                    g, _actionPillText, smallBoldFont, new Size(innerWidth, 20), TextFormatFlags.NoPadding);
                int w = actionPillSize.Width + 8;
                var actionPillRect = new Rectangle(x0 + innerWidth - w, y + 1, w, actionPillSize.Height + 2);
                using (var actionPillBrush = new SolidBrush(EffectiveActionPillBackColor)) {
                    g.FillRectangle(actionPillBrush, actionPillRect);
                }
                Color actionPillBorder = _actionState == ManeuverCardActionState.Usable
                    ? BuildTabPalette.ForestBorder
                    : BuildTabPalette.Rule;
                using (var actionPillPen = new Pen(actionPillBorder)) {
                    g.DrawRectangle(actionPillPen, actionPillRect.X, actionPillRect.Y, actionPillRect.Width - 1, actionPillRect.Height - 1);
                }
                TextRenderer.DrawText(
                    g, _actionPillText, smallBoldFont, actionPillRect, EffectiveActionPillForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            y += 22;

            // Title (max height 38, padding 0,3,0,2)
            y += 3;
            const TextFormatFlags titleFlags = TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            Size titleSize = TextRenderer.MeasureText(g, _titleText, titleFont, new Size(innerWidth, 34), titleFlags);
            int titleHeight = Math.Min(34, titleSize.Height);
            var titleRect = new Rectangle(x0, y, innerWidth, titleHeight);
            TextRenderer.DrawText(g, _titleText, titleFont, titleRect, EffectiveTitleForeColor, titleFlags);
            y += titleHeight + 2;

            // Discipline / Prerequisite (padding 0,0,0,5)
            const TextFormatFlags discFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
            Size discSize = TextRenderer.MeasureText(g, _disciplineText, smallFont, new Size(innerWidth, 32), discFlags);
            var discRect = new Rectangle(x0, y, innerWidth, discSize.Height);
            Color discColor = _actionState == ManeuverCardActionState.Unusable ? BuildTabPalette.InkFaint : TextMuted;
            TextRenderer.DrawText(g, _disciplineText, smallFont, discRect, discColor, discFlags);
            y += discSize.Height + 5;

            // Divider (1px) + spacer (5px)
            using (var divPen = new Pen(SoftDivider)) {
                g.DrawLine(divPen, x0, y, x0 + innerWidth, y);
            }
            y += 6;

            // Action button at bottom
            Rectangle btnRect = ActionButtonRect;
            using (var btnBrush = new SolidBrush(_actionButtonBackColor)) {
                g.FillRectangle(btnBrush, btnRect);
            }
            using (var btnPen = new Pen(_actionButtonBorderColor)) {
                g.DrawRectangle(btnPen, btnRect.X, btnRect.Y, btnRect.Width - 1, btnRect.Height - 1);
            }
            Color btnTextColor = _actionButtonEnabled ? _actionButtonForeColor : SystemColors.GrayText;
            TextRenderer.DrawText(
                g, _actionButtonText, actionFont, btnRect, btnTextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // Description filling remaining space
            int descHeight = Math.Max(0, btnRect.Top - 4 - y);
            if (descHeight > 0) {
                var descRect = new Rectangle(x0, y, innerWidth, descHeight);
                Color descColor = _actionState == ManeuverCardActionState.Unusable ? BuildTabPalette.InkFaint : TextSub;
                TextRenderer.DrawText(
                    g, _descriptionText, smallFont, descRect, descColor,
                    TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }

            // Outer border + top accent bar + optional left accent rail
            Color topAccent = _actionState == ManeuverCardActionState.Unusable
                ? BuildTabPalette.Rule
                : (_customTopAccent ?? (_warnings.Count > 0 ? WarnAmber : _typeColors.Primary));

            Color borderColor = _isSelected
                ? _typeColors.Primary
                : (_actionState == ManeuverCardActionState.Usable ? BuildTabPalette.ForestBorder : Color.FromArgb(210, 216, 224));

            using (var borderPen = new Pen(borderColor, _isSelected ? 2f : 1f)) {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            using (var accentBrush = new SolidBrush(topAccent)) {
                g.FillRectangle(accentBrush, 0, 0, Width, 4);
            }

            if (HasLeftAccentRail) {
                using (var railBrush = new SolidBrush(LeftAccentRailColor)) {
                    g.FillRectangle(railBrush, 0, 0, 4, Height);
                }
            }
        }
    }
}
