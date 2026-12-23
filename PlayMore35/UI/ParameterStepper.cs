using System;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// Compact NumericUpDown-backed parameter editor with BuildTabPalette styling and a re-entrancy guard.
    /// </summary>
    public class ParameterStepper : UserControl {
        private readonly NumericUpDown _stepper;
        private readonly Label _label;
        private readonly ICharacterSession? _session;
        private readonly Action? _refreshEffects;
        private readonly string _parameterName;
        private bool _isUpdating;

        public event EventHandler? ValueCommitted;

        public string ParameterName => _parameterName;
        public NumericUpDown Stepper => _stepper;
        public Label NameLabel => _label;

        public int Value {
            get => (int)_stepper.Value;
            set {
                decimal clamped = Math.Max(_stepper.Minimum, Math.Min(_stepper.Maximum, value));
                _isUpdating = true;
                try {
                    if (_stepper.Value != clamped) {
                        _stepper.Value = clamped;
                    }
                } finally {
                    _isUpdating = false;
                }
            }
        }

        public ParameterStepper(
            string parameterName,
            ICharacterSession? session,
            Action? refreshEffects,
            string? displayName = null
        ) {
            _parameterName = parameterName ?? "";
            _session = session;
            _refreshEffects = refreshEffects;

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = new Padding(0, 1, 6, 1);
            Padding = Padding.Empty;

            _stepper = new NumericUpDown {
                Name = "nudValue",
                Minimum = -9999,
                Maximum = 9999,
                Width = 48,
                Height = 20,
                TextAlign = HorizontalAlignment.Center,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = BuildTabPalette.BgInput,
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Scala(8.5f),
                Location = new Point(0, 0),
                Margin = Padding.Empty
            };
            _stepper.ValueChanged += OnStepperValueChanged;

            string labelText = displayName ?? _parameterName;
            _label = new Label {
                Name = "lblParameter",
                AutoSize = true,
                Text = labelText,
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Font = AppFonts.Default,
                Location = new Point(_stepper.Right + 4, 2),
                Margin = Padding.Empty
            }.Initialize();
            _label.Visible = !string.IsNullOrEmpty(labelText);

            Controls.Add(_stepper);
            Controls.Add(_label);
            ResumeLayout(performLayout: true);
        }

        public void SetTooltip(string? description) {
            string text = description ?? "";
            FormUtils.ToolTipTextLabel(_stepper, text);
            FormUtils.ToolTipTextLabel(_label, text);
        }

        public void SetDimmed(bool dimmed) {
            Color color = dimmed ? BuildTabPalette.InkFaint : BuildTabPalette.Ink;
            _label.ForeColor = color;
            _stepper.ForeColor = color;
        }

        private void OnStepperValueChanged(object? sender, EventArgs e) {
            if (_isUpdating) {
                return;
            }
            _session?.SetParameter(_parameterName, (int)_stepper.Value);
            _refreshEffects?.Invoke();
            ValueCommitted?.Invoke(this, EventArgs.Empty);
        }
    }
}
