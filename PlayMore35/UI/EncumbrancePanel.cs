using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// Displays Carrying Capacity limits, Total Load, Load Category badge, armor encumbrance note,
    /// and a segmented load meter with surpassed-threshold markers.
    /// </summary>
    public class EncumbrancePanel : UserControl {
        private readonly struct CategoryStyle {
            public string BadgeText { get; }
            public Color BadgeBackColor { get; }
            public Color BadgeForeColor { get; }
            public Color FillColor { get; }
            public string Tooltip { get; }

            public CategoryStyle(string badgeText, Color badgeBackColor, Color badgeForeColor, Color fillColor, string tooltip) {
                BadgeText = badgeText;
                BadgeBackColor = badgeBackColor;
                BadgeForeColor = badgeForeColor;
                FillColor = fillColor;
                Tooltip = tooltip;
            }
        }

        private static readonly System.Collections.Generic.IReadOnlyDictionary<LoadCategory, CategoryStyle> CategoryStyles =
            new System.Collections.Generic.Dictionary<LoadCategory, CategoryStyle> {
                [LoadCategory.Light] = new CategoryStyle(
                    "Light",
                    Color.FromArgb(230, 244, 234),
                    Color.FromArgb(19, 115, 51),
                    Color.FromArgb(52, 168, 83),
                    "Light load: no encumbrance penalties from weight."),
                [LoadCategory.Medium] = new CategoryStyle(
                    "Medium",
                    Color.FromArgb(254, 247, 224),
                    Color.FromArgb(176, 96, 0),
                    Color.FromArgb(251, 188, 4),
                    "Medium load: +3 max Dex, -3 armor check penalty, reduced speed."),
                [LoadCategory.Heavy] = new CategoryStyle(
                    "Heavy",
                    Color.FromArgb(252, 232, 230),
                    Color.FromArgb(197, 34, 31),
                    Color.FromArgb(234, 67, 53),
                    "Heavy load: +1 max Dex, -6 armor check penalty, reduced speed."),
                [LoadCategory.Overloaded] = new CategoryStyle(
                    "! Overloaded",
                    Color.FromArgb(127, 29, 29),
                    Color.White,
                    Color.FromArgb(153, 27, 27),
                    "Total load exceeds Heavy load carrying capacity.")
            };

        public readonly struct MeterLayout {
            public int LightX { get; }
            public int MediumX { get; }
            public int FillWidth { get; }
            public bool ShowLightMarker { get; }
            public bool ShowMediumMarker { get; }

            public MeterLayout(int lightX, int mediumX, int fillWidth, bool showLightMarker, bool showMediumMarker) {
                LightX = lightX;
                MediumX = mediumX;
                FillWidth = fillWidth;
                ShowLightMarker = showLightMarker;
                ShowMediumMarker = showMediumMarker;
            }
        }

        private sealed class LoadMeterCanvas : Control {
            private CarryingCapacityStatus? status;

            public LoadMeterCanvas() {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            public void SetStatus(CarryingCapacityStatus nextStatus) {
                status = nextStatus;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e) {
                base.OnPaint(e);
                var g = e.Graphics;
                int w = Width - 1;
                int h = Height - 1;
                if (w <= 0 || h <= 0) {
                    return;
                }

                if (status == null || status.HeavyLoad <= 0) {
                    using (var emptyBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
                    using (var borderPen = new Pen(Color.FromArgb(148, 163, 184))) {
                        g.FillRectangle(emptyBrush, 0, 0, w, h);
                        g.DrawRectangle(borderPen, 0, 0, w, h);
                    }
                    return;
                }

                MeterLayout layout = ComputeMeterLayout(w, status);

                // Background tinted zones
                using (var lightZone = new SolidBrush(Color.FromArgb(230, 244, 234)))
                using (var medZone = new SolidBrush(Color.FromArgb(247, 236, 200)))
                using (var heavyZone = new SolidBrush(Color.FromArgb(242, 212, 210))) {
                    g.FillRectangle(lightZone, 0, 0, layout.LightX, h);
                    g.FillRectangle(medZone, layout.LightX, 0, Math.Max(0, layout.MediumX - layout.LightX), h);
                    g.FillRectangle(heavyZone, layout.MediumX, 0, Math.Max(0, w - layout.MediumX), h);
                }

                // Active load fill
                if (layout.FillWidth > 0) {
                    using (var fillBrush = new SolidBrush(CategoryStyles[status.Category].FillColor)) {
                        g.FillRectangle(fillBrush, 0, 0, layout.FillWidth, h);
                    }
                }

                // Subtle dividers for uncovered zones
                using (var dividerPen = new Pen(Color.FromArgb(140, 120, 120, 120)) { DashStyle = DashStyle.Dot }) {
                    if (!layout.ShowLightMarker && layout.LightX > 0 && layout.LightX < w) {
                        g.DrawLine(dividerPen, layout.LightX, 1, layout.LightX, h - 1);
                    }
                    if (!layout.ShowMediumMarker && layout.MediumX > 0 && layout.MediumX < w) {
                        g.DrawLine(dividerPen, layout.MediumX, 1, layout.MediumX, h - 1);
                    }
                }

                // Crisp markers where thresholds have been surpassed
                using (var markerPen = new Pen(Color.FromArgb(30, 30, 30), 2f)) {
                    if (layout.ShowLightMarker && layout.LightX > 0 && layout.LightX < w) {
                        g.DrawLine(markerPen, layout.LightX, 0, layout.LightX, h);
                    }
                    if (layout.ShowMediumMarker && layout.MediumX > 0 && layout.MediumX < w) {
                        g.DrawLine(markerPen, layout.MediumX, 0, layout.MediumX, h);
                    }
                }

                using (var borderPen = new Pen(Color.FromArgb(148, 163, 184))) {
                    g.DrawRectangle(borderPen, 0, 0, w, h);
                }
            }
        }

        private readonly Label lblSummary;
        private readonly Label lblCategory;
        private readonly LoadMeterCanvas meterCanvas;
        private readonly Label lblZeroTick;
        private readonly Label lblLightTick;
        private readonly Label lblMediumTick;
        private readonly Label lblHeavyTick;
        private readonly Label lblArmorNote;
        private readonly ToolTip toolTip;

        public string SummaryText => lblSummary.Text;
        public string CategoryBadgeText => lblCategory.Text;
        public string LightTickText => lblLightTick.Text;
        public string MediumTickText => lblMediumTick.Text;
        public string HeavyTickText => lblHeavyTick.Text;
        public string ArmorNoteText => lblArmorNote.Text;
        public bool IsArmorNoteVisible => lblArmorNote.Visible;

        public EncumbrancePanel() {
            Size = new Size(451, 74);
            BackColor = Color.FromArgb(248, 248, 248);
            BorderStyle = BorderStyle.FixedSingle;

            Font = AppFonts.Default;
            toolTip = new ToolTip();

            lblSummary = new Label {
                AutoSize = true,
                Location = new Point(6, 5),
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                Text = "Total load: 0 / 0 lbs. (Equipped: 0 lbs.)"
            };

            lblCategory = new Label {
                AutoSize = true,
                Location = new Point(385, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Padding = new Padding(5, 1, 5, 1),
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Light"
            };

            meterCanvas = new LoadMeterCanvas {
                Location = new Point(8, 25),
                Size = new Size(433, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var tickFont = AppFonts.Scala(7.5f, FontStyle.Regular);
            var tickColor = Color.FromArgb(95, 99, 104);

            lblZeroTick = new Label {
                AutoSize = true,
                Location = new Point(6, 39),
                Font = tickFont,
                ForeColor = tickColor,
                Text = "0"
            };

            lblLightTick = new Label {
                AutoSize = true,
                Location = new Point(78, 39),
                Font = tickFont,
                ForeColor = tickColor,
                Text = "Light \u2264 0"
            };

            lblMediumTick = new Label {
                AutoSize = true,
                Location = new Point(168, 39),
                Font = tickFont,
                ForeColor = tickColor,
                Text = "Med \u2264 0"
            };

            lblHeavyTick = new Label {
                AutoSize = true,
                Location = new Point(256, 39),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = tickFont,
                ForeColor = tickColor,
                Text = "Heavy \u2264 0 lbs."
            };

            lblArmorNote = new Label {
                AutoSize = true,
                Location = new Point(6, 54),
                Font = AppFonts.Scala(8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(176, 96, 0),
                Visible = false
            };

            Controls.Add(lblSummary);
            Controls.Add(lblCategory);
            Controls.Add(meterCanvas);
            Controls.Add(lblZeroTick);
            Controls.Add(lblLightTick);
            Controls.Add(lblMediumTick);
            Controls.Add(lblHeavyTick);
            Controls.Add(lblArmorNote);
        }

        public void UpdateLoad(CarryingCapacityStatus status) {
            if (status == null) {
                throw new ArgumentNullException(nameof(status));
            }

            lblSummary.Text = $"Total load: {status.TotalLoad:0.##} / {status.HeavyLoad} lbs. (Equipped: {status.EquippedWeight:0.##} lbs.)";

            ApplyCategoryBadge(status.Category);

            lblLightTick.Text = $"Light \u2264 {status.LightLoad}";
            lblMediumTick.Text = $"Med \u2264 {status.MediumLoad}";
            lblHeavyTick.Text = $"Heavy \u2264 {status.HeavyLoad} lbs.";

            if (status.IsEncumberedByArmor) {
                lblArmorNote.Text = status.Category == LoadCategory.Light
                    ? "(encumbered by armor)"
                    : "(also encumbered by armor)";
                lblArmorNote.Visible = true;
            } else {
                lblArmorNote.Text = string.Empty;
                lblArmorNote.Visible = false;
            }

            meterCanvas.SetStatus(status);
            PositionBadgeAndTicks(status);
        }

        public static MeterLayout ComputeMeterLayout(int width, CarryingCapacityStatus status) {
            if (width <= 0 || status.HeavyLoad <= 0) {
                return new MeterLayout(0, 0, 0, false, false);
            }

            decimal heavy = status.HeavyLoad;
            int lightX = ClampInt((int)Math.Round(width * (status.LightLoad / heavy)), 0, width);
            int mediumX = ClampInt((int)Math.Round(width * (status.MediumLoad / heavy)), 0, width);
            int fillWidth = ClampInt((int)Math.Round(width * (status.TotalLoad / heavy)), 0, width);

            bool showLightMarker = status.TotalLoad > status.LightLoad && status.LightLoad > 0;
            bool showMediumMarker = status.TotalLoad > status.MediumLoad && status.MediumLoad > 0;

            return new MeterLayout(lightX, mediumX, fillWidth, showLightMarker, showMediumMarker);
        }

        private void ApplyCategoryBadge(LoadCategory category) {
            CategoryStyle style = CategoryStyles[category];
            lblCategory.Text = style.BadgeText;
            lblCategory.BackColor = style.BadgeBackColor;
            lblCategory.ForeColor = style.BadgeForeColor;
            toolTip.SetToolTip(lblCategory, style.Tooltip);
        }

        private void PositionBadgeAndTicks(CarryingCapacityStatus status) {
            lblCategory.Left = ClientSize.Width - lblCategory.Width - 6;

            MeterLayout layout = ComputeMeterLayout(meterCanvas.Width, status);
            if (status.HeavyLoad > 0) {
                int lightCenter = meterCanvas.Left + layout.LightX - (lblLightTick.Width / 2);
                int medCenter = meterCanvas.Left + layout.MediumX - (lblMediumTick.Width / 2);
                lblLightTick.Left = Math.Max(lblZeroTick.Right + 6, lightCenter);
                lblMediumTick.Left = Math.Max(lblLightTick.Right + 6, medCenter);
            }
            lblHeavyTick.Left = ClientSize.Width - lblHeavyTick.Width - 6;
        }

        private static int ClampInt(int value, int min, int max) {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
