using System;
using System.Drawing;
using System.Windows.Forms;

namespace PlayMore35.UI {
    /// <summary>
    /// Contract for section body controls that report content presence independently of WinForms ancestor visibility.
    /// </summary>
    public interface ISectionContent {
        bool HasContent { get; }
        event EventHandler? HasContentChanged;
    }

    /// <summary>
    /// Open borderless Character tab subsection with a Rule underline, uppercase InkMuted header,
    /// optional right-side header slot, and automatic collapse when empty.
    /// </summary>
    public class CharacterSectionControl : UserControl {
        private readonly TableLayoutPanel _headerPanel;
        private readonly Label _headerLabel;
        private readonly FlowLayoutPanel _headerRightSlot;
        private readonly Control _content;

        public Label HeaderLabel => _headerLabel;
        public Panel HeaderRightSlot => _headerRightSlot;
        public Control Content => _content;

        public CharacterSectionControl(string title, Control content) {
            _content = content ?? throw new ArgumentNullException(nameof(content));

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 0, 0, 10);

            _headerPanel = new TableLayoutPanel {
                Name = "pnlSectionHeader",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 0, 4)
            };
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _headerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _headerPanel.Paint += OnHeaderPaint;

            _headerLabel = new Label {
                Name = "lblSectionHeader",
                Anchor = AnchorStyles.Left,
                AutoSize = true,
                Text = (title ?? "").ToUpperInvariant(),
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 2, 0, 2)
            };

            _headerRightSlot = new FlowLayoutPanel {
                Name = "pnlSectionHeaderRight",
                Anchor = AnchorStyles.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Visible = false
            };

            _headerPanel.Controls.Add(_headerLabel, 0, 0);
            _headerPanel.Controls.Add(_headerRightSlot, 1, 0);

            _content.Dock = DockStyle.Top;

            // Add content first, then header so Dock = Top places header at Y = 0 above content.
            Controls.Add(_content);
            Controls.Add(_headerPanel);

            if (_content is ISectionContent sectionContent) {
                sectionContent.HasContentChanged += (s, e) => Visible = sectionContent.HasContent;
                Visible = sectionContent.HasContent;
            }

            ResumeLayout(performLayout: true);
        }

        public void SetHeaderRightControl(Control control) {
            if (control == null) throw new ArgumentNullException(nameof(control));
            _headerRightSlot.Controls.Clear();
            _headerRightSlot.Controls.Add(control);
            _headerRightSlot.Visible = true;
        }

        private void OnHeaderPaint(object? sender, PaintEventArgs e) {
            using var pen = new Pen(BuildTabPalette.Rule, 1f);
            int y = _headerPanel.Height - 1;
            e.Graphics.DrawLine(pen, 0, y, _headerPanel.Width, y);
        }
    }
}
