using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class ManeuverCardControl : UserControl {
        private static readonly Color PickedGreen = Color.FromArgb(22, 163, 74);
        private static readonly Color WarnAmber = Color.FromArgb(217, 119, 6);
        private static readonly Color WarnText = Color.FromArgb(180, 83, 9);
        private static readonly Color WarnBackground = Color.FromArgb(254, 243, 199);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color TextSub = Color.FromArgb(51, 65, 85);
        private static readonly Color SoftDivider = Color.FromArgb(226, 232, 240);

        private readonly ManeuverTypeColorPalette _typeColors;
        private readonly Label _lblLevelType;
        private readonly Label _lblWarning;
        private readonly Label _lblTitle;
        private readonly Label _lblDiscipline;
        private readonly Label _lblDescription;
        private readonly Button _btnAction;

        private bool _isSelected;
        private bool _isPicked;
        private bool _isSwapMode;
        private bool _showPrerequisites;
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

        public string LevelTypeText => _lblLevelType.Text;
        public string TitleText => _lblTitle.Text;
        public string DisciplineText => _lblDiscipline.Text;
        public string DescriptionText => _lblDescription.Text;
        public string ActionButtonText => _btnAction.Text;
        public bool ActionButtonEnabled => _btnAction.Enabled;
        public bool HasWarnings => _warnings.Count > 0;
        public string WarningTagText => _warnings.Count > 0 ? _lblWarning.Text : "";
        public Color TypeAccentColor => _typeColors.Primary;
        public Color LevelTypeBackColor => _lblLevelType.BackColor;
        public Color LevelTypeForeColor => _lblLevelType.ForeColor;
        public Color TitleForeColor => _lblTitle.ForeColor;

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
                    _lblDiscipline.Text = ManeuverDisplayHelper.GetCardDisciplineOrPrerequisiteText(Element, _showPrerequisites);
                }
            }
        }

        public IReadOnlyList<ValidationWarning> Warnings {
            get => _warnings;
            set {
                _warnings = value ?? Array.Empty<ValidationWarning>();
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
            SetStyle(ControlStyles.ResizeRedraw, true);

            const int innerWidth = 158;

            var topPanel = new Panel {
                Dock = DockStyle.Top,
                Height = 22,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            int level = ManeuverDisplayHelper.GetLevel(element);
            string displayType = ManeuverDisplayHelper.GetDisplayTypeLabel(element);
            _lblLevelType = new Label {
                Location = new Point(0, 1),
                AutoSize = true,
                Padding = new Padding(5, 1, 5, 1),
                BackColor = _typeColors.PillBack,
                ForeColor = _typeColors.Primary,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                Text = $"Lvl {level} {displayType}".Trim(),
                Cursor = Cursors.Hand
            };

            _lblWarning = new Label {
                Size = new Size(18, 18),
                Location = new Point(innerWidth - 18, 1),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = WarnBackground,
                ForeColor = WarnText,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                Text = "!",
                Visible = false,
                Cursor = Cursors.Hand
            };

            topPanel.Controls.Add(_lblLevelType);
            topPanel.Controls.Add(_lblWarning);

            _lblTitle = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(innerWidth, 38),
                Padding = new Padding(0, 3, 0, 2),
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = _typeColors.Primary,
                Text = element.Name,
                Cursor = Cursors.Hand
            };

            _lblDiscipline = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(innerWidth, 0),
                Padding = new Padding(0, 0, 0, 5),
                Font = AppFonts.Scala(7.5f),
                ForeColor = TextMuted,
                Text = ManeuverDisplayHelper.GetDiscipline(element),
                Cursor = Cursors.Hand
            };

            var divider = new Panel {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = SoftDivider,
                Margin = new Padding(0, 0, 0, 5)
            };

            var spacer = new Panel {
                Dock = DockStyle.Top,
                Height = 5,
                BackColor = Color.Transparent
            };

            _btnAction = new Button {
                Dock = DockStyle.Bottom,
                Height = 25,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                Text = "+ Add",
                BackColor = Color.White,
                ForeColor = Color.FromArgb(15, 23, 42),
                Cursor = Cursors.Hand
            };
            _btnAction.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _btnAction.Click += (s, e) => ActionClicked?.Invoke(this, EventArgs.Empty);

            _lblDescription = new Label {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 0, 4),
                Font = AppFonts.Scala(7.5f),
                ForeColor = TextSub,
                Text = ManeuverDisplayHelper.GetDescription(element),
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            };

            // Add in reverse visual Dock order for DockStyle.Top / Fill / Bottom
            Controls.Add(_lblDescription);
            Controls.Add(_btnAction);
            Controls.Add(spacer);
            Controls.Add(divider);
            Controls.Add(_lblDiscipline);
            Controls.Add(_lblTitle);
            Controls.Add(topPanel);

            WireClickForwarding(topPanel);
            WireClickForwarding(_lblLevelType);
            WireClickForwarding(_lblWarning);
            WireClickForwarding(_lblTitle);
            WireClickForwarding(_lblDiscipline);
            WireClickForwarding(_lblDescription);

            UpdateVisuals();
        }

        private void WireClickForwarding(Control control) {
            control.Click += (s, e) => CardClicked?.Invoke(this, EventArgs.Empty);
            control.DoubleClick += (s, e) => CardDoubleClicked?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnClick(EventArgs e) {
            base.OnClick(e);
            CardClicked?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnDoubleClick(EventArgs e) {
            base.OnDoubleClick(e);
            CardDoubleClicked?.Invoke(this, EventArgs.Empty);
        }

        public void PerformCardClick() => CardClicked?.Invoke(this, EventArgs.Empty);
        public void PerformActionClick() {
            if (_btnAction.Enabled) {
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

        private void UpdateVisuals() {
            BackColor = _isSelected ? _typeColors.SelectedTint : Color.White;

            _lblWarning.Visible = _warnings.Count > 0;
            if (_warnings.Count > 0) {
                const int innerWidth = 158;
                string? tagText = _warnings.Select(w => w.TagText).FirstOrDefault(t => !string.IsNullOrEmpty(t));
                if (!string.IsNullOrEmpty(tagText)) {
                    _lblWarning.AutoSize = true;
                    _lblWarning.Padding = new Padding(4, 1, 4, 1);
                    _lblWarning.Text = tagText;
                    _lblWarning.Location = new Point(innerWidth - _lblWarning.PreferredWidth, 1);
                } else {
                    _lblWarning.AutoSize = false;
                    _lblWarning.Padding = Padding.Empty;
                    _lblWarning.Size = new Size(18, 18);
                    _lblWarning.Location = new Point(innerWidth - 18, 1);
                    _lblWarning.Text = "!";
                }
            }

            if (!string.IsNullOrEmpty(_customButtonText)) {
                _btnAction.Text = _customButtonText;
                _btnAction.Enabled = _customButtonEnabled;
                _btnAction.BackColor = _customButtonBack ?? Color.White;
                _btnAction.ForeColor = _customButtonFore ?? Color.FromArgb(15, 23, 42);
                _btnAction.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            } else if (_isPicked) {
                _btnAction.Text = "✓ Selected";
                _btnAction.Enabled = true;
                _btnAction.BackColor = PickedGreen;
                _btnAction.ForeColor = Color.White;
                _btnAction.FlatAppearance.BorderColor = PickedGreen;
            } else {
                _btnAction.Text = _isSwapMode ? "Swap Out" : "+ Add";
                _btnAction.Enabled = true;
                _btnAction.BackColor = Color.White;
                _btnAction.ForeColor = Color.FromArgb(15, 23, 42);
                _btnAction.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);

            Color topAccent = _customTopAccent
                ?? (_warnings.Count > 0 ? WarnAmber : _typeColors.Primary);

            using (var borderPen = new Pen(_isSelected ? _typeColors.Primary : Color.FromArgb(210, 216, 224), _isSelected ? 2f : 1f)) {
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            using (var accentBrush = new SolidBrush(topAccent)) {
                e.Graphics.FillRectangle(accentBrush, 0, 0, Width, 4);
            }
        }
    }
}
