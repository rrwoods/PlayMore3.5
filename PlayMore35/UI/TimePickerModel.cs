using System;
using System.Globalization;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// Pure C# presentation model for date/time selection, clamping, live edit validation, and confirmation.
    /// </summary>
    public sealed class TimePickerModel {
        private readonly DateTime minAllowedTime;
        private readonly DateTimeKind selectedKind;
        private readonly NumericField yearField = new NumericField(1, 9999);
        private readonly NumericField dayField = new NumericField(1, 31);
        private readonly NumericField hourField = new NumericField(1, 12);
        private readonly NumericField minuteField = new NumericField(0, 59);
        private readonly NumericField secondField = new NumericField(0, 59);

        public TimePickerModel(PickTimeMode mode, DateTime initialTime, DateTime minAllowedTime) {
            Mode = mode;
            this.minAllowedTime = minAllowedTime;
            selectedKind = initialTime.Kind;

            DateTime quantizedInitial = ClampMaxQuantized(Timeline.QuantizeToRound(initialTime));
            yearField.Commit(quantizedInitial.Year);
            Month = quantizedInitial.Month;
            UpdateDayBounds(Year, Month);
            dayField.Commit(quantizedInitial.Day, MaxDay);

            int hour24 = quantizedInitial.Hour;
            IsPm = hour24 >= 12;
            int hour12 = hour24 % 12;
            hourField.Commit(hour12 == 0 ? 12 : hour12);
            minuteField.Commit(quantizedInitial.Minute);
            secondField.Commit(quantizedInitial.Second);

            RecomputeSelectionAndValidation();
        }

        public PickTimeMode Mode { get; }

        public string Title => Mode == PickTimeMode.AdjustCampaignSetting
            ? "Set Campaign Date & Time"
            : "Advance In-Game Time";

        public string Description => Mode == PickTimeMode.AdjustCampaignSetting
            ? "Campaign setting adjustment: sets the calendar date and time of the campaign setting " +
              "rather than advancing play time. Active durations and resets do not advance."
            : "Advance elapsed play time forward. Active durations and periodic resets will trigger " +
              "across the elapsed rounds.";

        public string ConfirmButtonText => Mode == PickTimeMode.AdjustCampaignSetting
            ? "Set Campaign Time"
            : "Advance Time";

        public int Year => yearField.CommittedValue;

        public int Month { get; private set; }

        public int Day => dayField.CommittedValue;

        public int MaxDay { get; private set; }

        public int Hour12 => hourField.CommittedValue;

        public int Minute => minuteField.CommittedValue;

        public int Second => secondField.CommittedValue;

        public bool IsPm { get; private set; }

        public bool IsEditingDay => dayField.IsEditing;

        public DateTime SelectedTime { get; private set; }

        public bool IsSelectionValid { get; private set; }

        public string ValidationMessage { get; private set; } = string.Empty;

        public void SetMonth(int month) {
            Month = Clamp(month, 1, 12);
            if (yearField.TryGetEffectiveValue(out int effectiveYear)) {
                UpdateDayBounds(effectiveYear, Month);
            }
            RecomputeSelectionAndValidation();
        }

        public void SetYear(int year) {
            yearField.Commit(year);
            UpdateDayBounds(Year, Month);
            RecomputeSelectionAndValidation();
        }

        public void SetDay(int day) {
            dayField.Commit(day, MaxDay);
            RecomputeSelectionAndValidation();
        }

        public void SetHour12(int hour12) {
            hourField.Commit(hour12);
            RecomputeSelectionAndValidation();
        }

        public void SetMinute(int minute) {
            minuteField.Commit(minute);
            RecomputeSelectionAndValidation();
        }

        public void SetSecond(int second) {
            secondField.Commit(QuantizeSecond(Clamp(second, 0, 59)));
            RecomputeSelectionAndValidation();
        }

        public void SetIsPm(bool isPm) {
            IsPm = isPm;
            RecomputeSelectionAndValidation();
        }

        public void SetYearText(string text) {
            yearField.SetText(text);
            if (yearField.TryGetEffectiveValue(out int effectiveYear)) {
                UpdateDayBounds(effectiveYear, Month);
            }
            RecomputeSelectionAndValidation();
        }

        public void SetDayText(string text) {
            dayField.SetText(text);
            RecomputeSelectionAndValidation();
        }

        public void SetHourText(string text) {
            hourField.SetText(text);
            RecomputeSelectionAndValidation();
        }

        public void SetMinuteText(string text) {
            minuteField.SetText(text);
            RecomputeSelectionAndValidation();
        }

        public void SetSecondText(string text) {
            secondField.SetText(text);
            RecomputeSelectionAndValidation();
        }

        /// <summary>
        /// Commits pending text edits if all fields are valid and confirms whether the selection satisfies range bounds.
        /// </summary>
        public bool TryConfirm() {
            if (!TryReadEffectiveParts(out int year, out int day, out int hour12, out int minute, out int second)) {
                RecomputeSelectionAndValidation();
                return false;
            }

            yearField.Commit(year);
            UpdateDayBounds(year, Month);
            dayField.Commit(day, MaxDay);
            hourField.Commit(hour12);
            minuteField.Commit(minute);
            secondField.Commit(second);

            RecomputeSelectionAndValidation();
            return IsSelectionValid;
        }

        private bool TryReadEffectiveParts(out int year, out int day, out int hour12, out int minute, out int second) {
            year = day = hour12 = minute = second = 0;
            if (!yearField.TryGetEffectiveValue(out year) ||
                !hourField.TryGetEffectiveValue(out hour12) ||
                !minuteField.TryGetEffectiveValue(out minute) ||
                !secondField.TryGetEffectiveValue(out int rawSecond)) {
                return false;
            }

            int daysInMonth = DateTime.DaysInMonth(year, Month);
            if (!dayField.TryGetEffectiveValue(daysInMonth, out int rawDay)) {
                return false;
            }

            day = Math.Min(rawDay, daysInMonth);
            second = QuantizeSecond(rawSecond);
            return true;
        }

        private void UpdateDayBounds(int year, int month) {
            MaxDay = DateTime.DaysInMonth(year, month);
            if (!dayField.IsEditing && dayField.CommittedValue > MaxDay) {
                dayField.Commit(MaxDay, MaxDay);
            }
        }

        private void RecomputeSelectionAndValidation() {
            if (!TryReadEffectiveParts(out int year, out int day, out int hour12, out int minute, out int second)) {
                IsSelectionValid = false;
                ValidationMessage = "Enter a valid date and time within range.";
                return;
            }

            int hour24 = IsPm
                ? (hour12 == 12 ? 12 : hour12 + 12)
                : (hour12 == 12 ? 0 : hour12);

            SelectedTime = new DateTime(year, Month, day, hour24, minute, second, selectedKind);

            if (SelectedTime < minAllowedTime) {
                IsSelectionValid = false;
                ValidationMessage = Mode == PickTimeMode.AdjustCampaignSetting
                    ? "Campaign time would place Round Zero before January 1, Year 1."
                    : "Target time cannot be earlier than the current in-game time.";
            } else {
                IsSelectionValid = true;
                ValidationMessage = string.Empty;
            }
        }

        private static int QuantizeSecond(int second) {
            return (second / Timeline.SecondsPerRound) * Timeline.SecondsPerRound;
        }

        private static int Clamp(int value, int min, int max) {
            return value < min ? min : (value > max ? max : value);
        }

        private static DateTime ClampMaxQuantized(DateTime time) {
            return time > Timeline.MaxQuantizedDateTime
                ? new DateTime(Timeline.MaxQuantizedDateTime.Ticks, time.Kind)
                : time;
        }

        private sealed class NumericField {
            private readonly int min;
            private readonly int defaultMax;
            private string? pendingText;

            public NumericField(int min, int defaultMax) {
                this.min = min;
                this.defaultMax = defaultMax;
                CommittedValue = min;
            }

            public int CommittedValue { get; private set; }

            public bool IsEditing => pendingText != null;

            public void Commit(int value) {
                Commit(value, defaultMax);
            }

            public void Commit(int value, int max) {
                CommittedValue = Clamp(value, min, max);
                pendingText = null;
            }

            public void SetText(string text) {
                pendingText = text ?? string.Empty;
            }

            public bool TryGetEffectiveValue(out int value) {
                return TryGetEffectiveValue(defaultMax, out value);
            }

            public bool TryGetEffectiveValue(int max, out int value) {
                if (pendingText == null) {
                    value = CommittedValue;
                    return true;
                }

                if (int.TryParse(pendingText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) &&
                    parsed >= min &&
                    parsed <= max) {
                    value = parsed;
                    return true;
                }

                value = 0;
                return false;
            }
        }
    }
}
