using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// Optional composition helper that provides shared border painting, hover/active/selected
    /// visual states, an optional clear ('×') button, and WarningBadge placement for UserControl cards
    /// without requiring inheritance from a shared base class.
    /// </summary>
    public sealed class CardChrome {
        private static readonly Color DefaultBorder = Color.FromArgb(203, 213, 225);
        private static readonly Color HoverBorder = Color.FromArgb(148, 163, 184);
        private static readonly Color ActiveBorder = Color.FromArgb(0, 90, 158);
        private static readonly Color SelectedBorder = Color.FromArgb(22, 163, 74);

        private readonly UserControl _host;
        private readonly Button? _clearButton;
        private readonly WarningBadge? _warningBadge;
        private bool _isHovered;
        private bool _isSelected;
        private bool _isActiveTarget;
        private Color? _accentColor;
        private Color _baseBackColor = Color.White;

        public event EventHandler? ClearClicked;

        public Button? ClearButton => _clearButton;
        public WarningBadge? WarningBadge => _warningBadge;

        public bool IsHovered {
            get => _isHovered;
            private set {
                if (_isHovered != value) {
                    _isHovered = value;
                    _host.Invalidate();
                }
            }
        }

        public bool IsSelected {
            get => _isSelected;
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
                    _host.Invalidate();
                }
            }
        }

        public Color? AccentColor {
            get => _accentColor;
            set {
                if (_accentColor != value) {
                    _accentColor = value;
                    _host.Invalidate();
                }
            }
        }

        public Color BaseBackColor {
            get => _baseBackColor;
            set {
                _baseBackColor = value;
                _host.BackColor = value;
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
            _host.MouseEnter += (s, e) => IsHovered = true;
            _host.MouseLeave += (s, e) => {
                if (!_host.ClientRectangle.Contains(_host.PointToClient(Cursor.Position))) {
                    IsHovered = false;
                }
            };

            if (showClearButton) {
                _clearButton = new Button {
                    Name = "btnCardClear",
                    Text = "×",
                    Size = new Size(22, 22),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(100, 116, 139),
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

        public void ClearWarnings() {
            _warningBadge?.ClearWarning();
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

            var rect = new Rectangle(0, 0, Math.Max(1, _host.Width - 1), Math.Max(1, _host.Height - 1));

            if (_accentColor.HasValue) {
                using var accentBrush = new SolidBrush(_accentColor.Value);
                g.FillRectangle(accentBrush, 0, 0, _host.Width, 3);
            }

            Color borderColor = DefaultBorder;
            float borderWidth = 1f;
            if (_isActiveTarget) {
                borderColor = ActiveBorder;
                borderWidth = 2f;
            } else if (_isSelected) {
                borderColor = SelectedBorder;
                borderWidth = 2f;
            } else if (_isHovered) {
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
