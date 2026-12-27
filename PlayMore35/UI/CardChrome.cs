using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// 3-state visual mode for action-bearing cards (Usable, Unusable, NonAction).
    /// </summary>
    public enum CardActionState {
        NonAction,
        Usable,
        Unusable
    }

    /// <summary>
    /// Optional composition helper that provides shared border painting, hover/active/selected
    /// visual states, an optional clear ('×') button, and WarningBadge placement for UserControl cards
    /// without requiring inheritance from a shared base class.
    /// </summary>
    public sealed class CardChrome {
        private static readonly Color DefaultBorder = BuildTabPalette.RuleStrong;
        private static readonly Color HoverBorder = BuildTabPalette.InkMuted;
        private static readonly Color ActiveBorder = BuildTabPalette.Crimson;
        private static readonly Color SelectedBorder = BuildTabPalette.Forest;

        private readonly UserControl _host;
        private readonly Button? _clearButton;
        private readonly WarningBadge? _warningBadge;
        private bool _isHovered;
        private bool _isSelected;
        private bool _isActiveTarget;
        private bool _useLeftAccentStyle;
        private bool _useDashedEmptyStyle;
        private int _leftAccentWidth = 3;
        private Color? _accentColor;
        private Color? _borderColor;
        private Color? _leftRailColor;
        private Color _baseBackColor = BuildTabPalette.BgCanvas;

        public event EventHandler? ClearClicked;

        public Button? ClearButton => _clearButton;
        public WarningBadge? WarningBadge => _warningBadge;

        private void SetHovered(bool value) {
            if (_isHovered != value) {
                _isHovered = value;
                _host.Invalidate();
            }
        }

        public bool IsSelected {
            set {
                if (_isSelected != value) {
                    _isSelected = value;
                    _host.Invalidate();
                }
            }
        }

        public bool IsActiveTarget {
            get => _isActiveTarget;
            set {
                if (_isActiveTarget != value) {
                    _isActiveTarget = value;
                    if (_useLeftAccentStyle) {
                        _host.BackColor = value ? BuildTabPalette.ActiveBg : _baseBackColor;
                    }
                    _host.Invalidate();
                }
            }
        }

        public bool UseLeftAccentStyle {
            set {
                if (_useLeftAccentStyle != value) {
                    _useLeftAccentStyle = value;
                    _host.Invalidate();
                }
            }
        }

        public bool UseDashedEmptyStyle {
            set {
                if (_useDashedEmptyStyle != value) {
                    _useDashedEmptyStyle = value;
                    _host.Invalidate();
                }
            }
        }

        public int LeftAccentWidth {
            set {
                if (_leftAccentWidth != value) {
                    _leftAccentWidth = Math.Max(1, value);
                    _host.Invalidate();
                }
            }
        }

        public Color? AccentColor {
            set {
                if (_accentColor != value) {
                    _accentColor = value;
                    _host.Invalidate();
                }
            }
        }

        public Color? BorderColor {
            set {
                if (_borderColor != value) {
                    _borderColor = value;
                    _host.Invalidate();
                }
            }
        }

        public Color? LeftRailColor {
            set {
                if (_leftRailColor != value) {
                    _leftRailColor = value;
                    _host.Invalidate();
                }
            }
        }

        public void ApplyActionState(CardActionState state) {
            switch (state) {
                case CardActionState.Usable:
                    BaseBackColor = BuildTabPalette.ForestBg;
                    BorderColor = BuildTabPalette.ForestBorder;
                    LeftRailColor = BuildTabPalette.ForestBorder;
                    break;
                case CardActionState.Unusable:
                    BaseBackColor = BuildTabPalette.BgTint;
                    BorderColor = BuildTabPalette.Rule;
                    LeftRailColor = null;
                    break;
                default:
                    BaseBackColor = BuildTabPalette.BgTint;
                    BorderColor = null;
                    LeftRailColor = null;
                    break;
            }
        }

        public static string FormatActionPill(string? actionType) {
            if (string.IsNullOrWhiteSpace(actionType)) return "";
            return actionType!.Trim().ToLowerInvariant() switch {
                "std" or "standard" => "STD",
                "move" => "MOVE",
                "full-round" or "full" => "FULL",
                "swift" => "SWIFT",
                "imm" or "immediate" => "IMM",
                "free" => "FREE",
                "attack" => "ATK",
                "auto" or "not-an-action" => "AUTO",
                "variable" => "VAR",
                _ => actionType.Trim().ToUpperInvariant()
            };
        }

        public static Label CreateActionPill(string name = "lblActionPill", Padding? margin = null) {
            return new Label {
                Name = name,
                AutoSize = true,
                Font = AppFonts.Scala(6.75f, FontStyle.Bold),
                Padding = new Padding(4, 1, 4, 1),
                Margin = margin ?? new Padding(4, 1, 0, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
        }

        public static void ApplyActionPillStyle(Label pill, CardActionState state, string? pillText) {
            if (pill == null) throw new ArgumentNullException(nameof(pill));
            if (state == CardActionState.NonAction || string.IsNullOrEmpty(pillText)) {
                pill.Visible = false;
                return;
            }

            pill.Text = pillText;
            pill.Visible = true;
            if (state == CardActionState.Usable) {
                pill.BackColor = BuildTabPalette.Forest;
                pill.ForeColor = Color.White;
            } else {
                pill.BackColor = BuildTabPalette.BgDeep;
                pill.ForeColor = BuildTabPalette.InkFaint;
            }
        }

        public Color BaseBackColor {
            set {
                _baseBackColor = value;
                _host.BackColor = (_useLeftAccentStyle && _isActiveTarget) ? BuildTabPalette.ActiveBg : value;
                _host.Invalidate();
            }
        }

        public bool IsClearButtonVisible {
            get => _clearButton != null && _clearButton.Visible;
            set {
                if (_clearButton != null) {
                    _clearButton.Visible = value;
                    PositionChromeControls();
                }
            }
        }

        public CardChrome(UserControl host, bool showClearButton = false, bool showWarningBadge = true) {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _host.BackColor = _baseBackColor;
            _host.Paint += OnHostPaint;
            _host.Resize += (s, e) => PositionChromeControls();
            _host.MouseEnter += (s, e) => SetHovered(true);
            _host.MouseLeave += (s, e) => {
                if (!_host.ClientRectangle.Contains(_host.PointToClient(Cursor.Position))) {
                    SetHovered(false);
                }
            };

            if (showClearButton) {
                _clearButton = new Button {
                    Name = "btnCardClear",
                    Text = "×",
                    Size = new Size(20, 20),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand,
                    Visible = false,
                    TabStop = false
                };
                _clearButton.FlatAppearance.BorderSize = 0;
                _clearButton.Click += (s, e) => ClearClicked?.Invoke(this, EventArgs.Empty);
                _host.Controls.Add(_clearButton);
            }

            if (showWarningBadge) {
                _warningBadge = new WarningBadge {
                    Name = "lblCardWarning",
                    Visible = false
                };
                _host.Controls.Add(_warningBadge);
            }

            PositionChromeControls();
        }

        public void SetWarnings(IEnumerable<ValidationWarning>? warnings) {
            _warningBadge?.SetWarnings(warnings);
            PositionChromeControls();
        }

        public void PositionChromeControls() {
            int rightEdge = _host.Width - 6;
            if (_clearButton != null && _clearButton.Visible) {
                _clearButton.Location = new Point(Math.Max(4, rightEdge - _clearButton.Width), 6);
                _clearButton.BringToFront();
                rightEdge = _clearButton.Left - 4;
            }
            if (_warningBadge != null && _warningBadge.Visible) {
                _warningBadge.Location = new Point(Math.Max(4, rightEdge - _warningBadge.Width), 8);
                _warningBadge.BringToFront();
            }
        }

        public static void WireClickForwarding(Control host, Action onClick) {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (onClick == null) throw new ArgumentNullException(nameof(onClick));

            foreach (Control child in host.Controls) {
                if (child is Button || child is TextBox || child is ComboBox || child is CheckBox) {
                    continue;
                }
                child.Click += (s, e) => onClick();
                WireClickForwarding(child, onClick);
            }
        }

        private void OnHostPaint(object? sender, PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_useLeftAccentStyle) {
                Color leftColor = _accentColor ?? BuildTabPalette.Crimson;
                using var leftBrush = new SolidBrush(leftColor);
                g.FillRectangle(leftBrush, 0, 0, _leftAccentWidth, _host.Height);

                if (_isActiveTarget) {
                    using var activePen = new Pen(ActiveBorder, 1f);
                    g.DrawRectangle(activePen, 0, 0, Math.Max(1, _host.Width - 1), Math.Max(1, _host.Height - 1));
                }
                return;
            }

            if (_useDashedEmptyStyle) {
                Color dashColor = _isActiveTarget ? ActiveBorder : BuildTabPalette.ForestBorder;
                using var topDashPen = new Pen(dashColor, 3f) { DashStyle = DashStyle.Dash };
                g.DrawLine(topDashPen, 0, 1, _host.Width, 1);

                using var borderDashPen = new Pen(dashColor, _isActiveTarget ? 2f : 1f) { DashStyle = DashStyle.Dash };
                g.DrawRectangle(borderDashPen, 0, 0, Math.Max(1, _host.Width - 1), Math.Max(1, _host.Height - 1));
                return;
            }

            var rect = new Rectangle(0, 0, Math.Max(1, _host.Width - 1), Math.Max(1, _host.Height - 1));

            if (_accentColor.HasValue) {
                using var accentBrush = new SolidBrush(_accentColor.Value);
                g.FillRectangle(accentBrush, 0, 0, _host.Width, 3);
            }

            if (_leftRailColor.HasValue) {
                using var railBrush = new SolidBrush(_leftRailColor.Value);
                g.FillRectangle(railBrush, 0, 0, _leftAccentWidth, _host.Height);
            }

            Color borderColor = _borderColor ?? DefaultBorder;
            float borderWidth = 1f;
            if (_isActiveTarget) {
                borderColor = ActiveBorder;
                borderWidth = 2f;
            } else if (_isSelected) {
                borderColor = SelectedBorder;
                borderWidth = 2f;
            } else if (_isHovered && !_borderColor.HasValue) {
                borderColor = HoverBorder;
            }

            using var pen = new Pen(borderColor, borderWidth);
            if (borderWidth > 1f) {
                g.DrawRectangle(pen, 1, 1, Math.Max(1, _host.Width - 3), Math.Max(1, _host.Height - 3));
            } else {
                g.DrawRectangle(pen, rect);
            }
        }
    }
}
