using System;
using System.Globalization;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.UI;

namespace PlayMore35 {
    public partial class PickTime : Form {
        private static readonly string[] MonthNames = {
            "January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"
        };

        private TimePickerModel model = null!;
        private bool isUpdating;

        public PickTime() {
            InitializeComponent();
            Font = AppFonts.Default;
            cmbMonth.Items.AddRange(MonthNames);
            cmbAmPm.Items.AddRange(new object[] { "AM", "PM" });

            cmbMonth.SelectedIndexChanged += OnMonthChanged;
            nudYear.ValueChanged += OnYearValueChanged;
            nudDay.ValueChanged += OnDayValueChanged;
            nudHour.ValueChanged += OnHourValueChanged;
            nudMinute.ValueChanged += OnMinuteValueChanged;
            nudSecond.ValueChanged += OnSecondValueChanged;
            cmbAmPm.SelectedIndexChanged += OnAmPmChanged;

            nudYear.TextChanged += OnSpinnerTextChanged;
            nudDay.TextChanged += OnSpinnerTextChanged;
            nudHour.TextChanged += OnSpinnerTextChanged;
            nudMinute.TextChanged += OnSpinnerTextChanged;
            nudSecond.TextChanged += OnSpinnerTextChanged;

            btnOK.Click += BtnOK_Click;

            DateTime nowQuantized = Timeline.QuantizeToRound(DateTime.Now);
            Configure(PickTimeMode.AdvanceTimeline, nowQuantized, nowQuantized);
        }

        public PickTime(PickTimeMode mode, DateTime initialTime, DateTime minAllowedTime) : this() {
            Configure(mode, initialTime, minAllowedTime);
        }

        public DateTime SelectedTime => model.SelectedTime;

        public bool IsSelectionValid => model.IsSelectionValid;

        private void Configure(PickTimeMode mode, DateTime initialTime, DateTime minAllowedTime) {
            model = new TimePickerModel(mode, initialTime, minAllowedTime);

            isUpdating = true;
            try {
                Text = model.Title;
                lblModeDescription.Text = model.Description;
                btnOK.Text = model.ConfirmButtonText;

                nudYear.CommitValue(model.Year);
                cmbMonth.SelectedIndex = model.Month - 1;
                SyncDayBoundsFromModel();
                nudDay.CommitValue(model.Day);

                cmbAmPm.SelectedIndex = model.IsPm ? 1 : 0;
                nudHour.CommitValue(model.Hour12);
                nudMinute.CommitValue(model.Minute);
                nudSecond.CommitValue(model.Second);
            } finally {
                isUpdating = false;
            }

            SyncValidationState();
        }

        private void OnMonthChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetMonth(Math.Max(1, cmbMonth.SelectedIndex + 1));
            SyncDayBoundsFromModel();
            SyncValidationState();
        }

        private void OnYearValueChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetYear((int)nudYear.Value);
            SyncDayBoundsFromModel();
            SyncValidationState();
        }

        private void OnDayValueChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetDay((int)nudDay.Value);
            SyncValidationState();
        }

        private void OnHourValueChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetHour12((int)nudHour.Value);
            SyncValidationState();
        }

        private void OnMinuteValueChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetMinute((int)nudMinute.Value);
            SyncValidationState();
        }

        private void OnSecondValueChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetSecond((int)nudSecond.Value);
            if ((int)nudSecond.Value != model.Second) {
                isUpdating = true;
                try {
                    nudSecond.CommitValue(model.Second);
                } finally {
                    isUpdating = false;
                }
            }

            SyncValidationState();
        }

        private void OnAmPmChanged(object? sender, EventArgs e) {
            if (isUpdating) {
                return;
            }

            model.SetIsPm(cmbAmPm.SelectedIndex == 1);
            SyncValidationState();
        }

        private void OnSpinnerTextChanged(object? sender, EventArgs e) {
            if (isUpdating || !(sender is SpinnerNumericUpDown nud) || !nud.IsEditingText) {
                return;
            }

            if (nud == nudYear) {
                model.SetYearText(nud.Text);
                SyncDayBoundsFromModel();
            } else if (nud == nudDay) {
                model.SetDayText(nud.Text);
            } else if (nud == nudHour) {
                model.SetHourText(nud.Text);
            } else if (nud == nudMinute) {
                model.SetMinuteText(nud.Text);
            } else if (nud == nudSecond) {
                model.SetSecondText(nud.Text);
            }

            SyncValidationState();
        }

        private void BtnOK_Click(object? sender, EventArgs e) {
            if (model.TryConfirm()) {
                isUpdating = true;
                try {
                    nudYear.CommitValue(model.Year);
                    SyncDayBoundsFromModel();
                    nudDay.CommitValue(model.Day);
                    nudHour.CommitValue(model.Hour12);
                    nudMinute.CommitValue(model.Minute);
                    nudSecond.CommitValue(model.Second);
                } finally {
                    isUpdating = false;
                }
                SyncValidationState();
                DialogResult = DialogResult.OK;
            } else {
                SyncValidationState();
            }
        }

        private void SyncDayBoundsFromModel() {
            isUpdating = true;
            try {
                if (model.MaxDay > nudDay.Maximum) {
                    nudDay.Maximum = model.MaxDay;
                } else if (!model.IsEditingDay) {
                    if (nudDay.Value != model.Day) {
                        nudDay.Value = model.Day;
                    }
                    nudDay.Maximum = model.MaxDay;
                }
            } finally {
                isUpdating = false;
            }
        }

        private void SyncValidationState() {
            btnOK.Enabled = model.IsSelectionValid;
            lblValidation.Text = model.ValidationMessage;
            lblValidation.Visible = !model.IsSelectionValid;
        }

        private sealed class SpinnerNumericUpDown : NumericUpDown {
            private readonly string? format;

            public SpinnerNumericUpDown(string? format = null) {
                this.format = format;
                if (format != null) {
                    UpdateEditText();
                }
            }

            public bool IsEditingText => UserEdit;

            public void CommitValue(int committedValue) {
                UserEdit = false;
                if ((int)Value != committedValue) {
                    Value = committedValue;
                } else {
                    UpdateEditText();
                }
            }

            protected override void OnValueChanged(EventArgs e) {
                UserEdit = false;
                base.OnValueChanged(e);
            }

            protected override void UpdateEditText() {
                if (UserEdit) {
                    ParseEditText();
                }
                if (format != null) {
                    ChangingText = true;
                    Text = ((int)Value).ToString(format, CultureInfo.InvariantCulture);
                } else {
                    base.UpdateEditText();
                }
            }
        }
    }

    public enum PickTimeMode {
        AdvanceTimeline,
        AdjustCampaignSetting
    }
}
