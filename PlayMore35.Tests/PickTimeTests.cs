using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class PickTimeTests {
        [TestMethod]
        public void TimePickerModel_InitializesPre1753AndYear1Dates_With12HourClockAndQuantizedSeconds() {
            var pre1000 = new DateTime(612, 5, 14, 20, 15, 6); // May 14, 612, 8:15:06 PM
            var model = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, pre1000, DateTime.MinValue);

            Assert.AreEqual(pre1000, model.SelectedTime);
            Assert.IsTrue(model.IsSelectionValid);
            Assert.AreEqual(5, model.Month);
            Assert.AreEqual(14, model.Day);
            Assert.AreEqual(612, model.Year);
            Assert.AreEqual(8, model.Hour12);
            Assert.AreEqual(15, model.Minute);
            Assert.AreEqual(6, model.Second);
            Assert.IsTrue(model.IsPm);

            var yearOne = new DateTime(1, 1, 1, 0, 0, 0);
            var yearOneModel = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, yearOne, DateTime.MinValue);

            Assert.AreEqual(yearOne, yearOneModel.SelectedTime);
            Assert.AreEqual(1, yearOneModel.Month);
            Assert.AreEqual(1, yearOneModel.Day);
            Assert.AreEqual(1, yearOneModel.Year);
            Assert.AreEqual(12, yearOneModel.Hour12);
            Assert.AreEqual(0, yearOneModel.Minute);
            Assert.AreEqual(0, yearOneModel.Second);
            Assert.IsFalse(yearOneModel.IsPm);
        }

        [TestMethod]
        public void TimePickerModel_ClampsDayDynamically_AcrossMonthsAndPre1900LeapYears() {
            var jan31Leap = new DateTime(612, 1, 31, 12, 0, 0); // 612 is a proleptic Gregorian leap year
            var model = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, jan31Leap, DateTime.MinValue);

            Assert.AreEqual(31, model.MaxDay);
            Assert.AreEqual(31, model.Day);

            // Switch January -> February in leap year 612: clamps to 29
            model.SetMonth(2);
            Assert.AreEqual(29, model.MaxDay);
            Assert.AreEqual(29, model.Day);
            Assert.AreEqual(new DateTime(612, 2, 29, 12, 0, 0), model.SelectedTime);

            // Switch year 612 -> common year 613: clamps to 28
            model.SetYear(613);
            Assert.AreEqual(28, model.MaxDay);
            Assert.AreEqual(28, model.Day);
            Assert.AreEqual(new DateTime(613, 2, 28, 12, 0, 0), model.SelectedTime);

            // Switch February -> April: MaxDay expands to 30 while preserving Day = 28
            model.SetMonth(4);
            Assert.AreEqual(30, model.MaxDay);
            Assert.AreEqual(28, model.Day);
            Assert.AreEqual(new DateTime(613, 4, 28, 12, 0, 0), model.SelectedTime);
        }

        [TestMethod]
        public void TimePickerModel_Handles12HourClockTransitions_AndQuantizesSecondsTo6SecondRounds() {
            var unquantizedNoon = new DateTime(1492, 8, 3, 12, 5, 11); // quantizes to 12:05:06 PM
            var model = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, unquantizedNoon, DateTime.MinValue);

            Assert.AreEqual(12, model.Hour12);
            Assert.IsTrue(model.IsPm);
            Assert.AreEqual(6, model.Second);
            Assert.AreEqual(new DateTime(1492, 8, 3, 12, 5, 6), model.SelectedTime);

            // Manual non-multiple-of-6 second snaps to 6-second round floor
            model.SetSecond(17);
            Assert.AreEqual(12, model.Second);
            Assert.AreEqual(new DateTime(1492, 8, 3, 12, 5, 12), model.SelectedTime);

            // Toggle 12 PM -> 12 AM (hour 0)
            model.SetIsPm(false);
            Assert.AreEqual(new DateTime(1492, 8, 3, 0, 5, 12), model.SelectedTime);

            // 1 AM -> 1 PM (hour 13)
            model.SetHour12(1);
            Assert.AreEqual(new DateTime(1492, 8, 3, 1, 5, 12), model.SelectedTime);
            model.SetIsPm(true);
            model.SetMinute(0);
            model.SetSecond(0);
            Assert.AreEqual(new DateTime(1492, 8, 3, 13, 0, 0), model.SelectedTime);
        }

        [TestMethod]
        public void TimePickerModel_DistinguishesCampaignSettingAdjustmentFromTimelineAdvance() {
            var now = new DateTime(612, 5, 14, 20, 15, 0);
            var campaignModel = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, now, DateTime.MinValue);
            var advanceModel = new TimePickerModel(PickTimeMode.AdvanceTimeline, now, now);

            StringAssert.Contains(campaignModel.Description.ToLowerInvariant(), "campaign");
            StringAssert.Contains(campaignModel.Description.ToLowerInvariant(), "setting");
            Assert.AreNotEqual(campaignModel.Title, advanceModel.Title);
            Assert.AreNotEqual(campaignModel.ConfirmButtonText, advanceModel.ConfirmButtonText);
            StringAssert.Contains(advanceModel.Description.ToLowerInvariant(), "advance");
        }

        [TestMethod]
        public void TimePickerModel_UsesNonFightingValidation_WithoutSnappingValuesMidEdit() {
            var currentTime = new DateTime(612, 5, 14, 20, 15, 0);
            var model = new TimePickerModel(PickTimeMode.AdvanceTimeline, currentTime, currentTime);

            Assert.IsTrue(model.IsSelectionValid);
            Assert.AreEqual(string.Empty, model.ValidationMessage);

            // Lower month to April (May 14, 612 -> April 14, 612 < minAllowedTime)
            model.SetMonth(4);
            Assert.AreEqual(4, model.Month, "Month must not snap back mid-edit.");
            Assert.AreEqual(new DateTime(612, 4, 14, 20, 15, 0), model.SelectedTime);
            Assert.IsFalse(model.IsSelectionValid);
            Assert.IsFalse(string.IsNullOrWhiteSpace(model.ValidationMessage));

            // Advance year to 613 (April 14, 613 >= May 14, 612) -> becomes valid
            model.SetYear(613);
            Assert.AreEqual(new DateTime(613, 4, 14, 20, 15, 0), model.SelectedTime);
            Assert.IsTrue(model.IsSelectionValid);
            Assert.AreEqual(string.Empty, model.ValidationMessage);

            // AdjustCampaignSetting mode also blocks RoundZero underflow below Year 1 without snapping
            var minCampaignTime = new DateTime(1, 1, 1, 0, 1, 0);
            var campaignModel = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, minCampaignTime, minCampaignTime);

            Assert.IsTrue(campaignModel.IsSelectionValid);
            Assert.AreEqual(string.Empty, campaignModel.ValidationMessage);

            campaignModel.SetMinute(0); // 0001-01-01 00:00:00 < 0001-01-01 00:01:00
            Assert.AreEqual(0, campaignModel.Minute, "Minute must not snap back mid-edit.");
            Assert.IsFalse(campaignModel.IsSelectionValid);
            Assert.IsFalse(string.IsNullOrWhiteSpace(campaignModel.ValidationMessage));

            // Non-6s-aligned minAllowedTime must not floor-quantize and allow earlier selections
            var unalignedMin = new DateTime(612, 5, 14, 20, 15, 3);
            var unalignedModel = new TimePickerModel(PickTimeMode.AdvanceTimeline, unalignedMin, unalignedMin);
            Assert.AreEqual(new DateTime(612, 5, 14, 20, 15, 0), unalignedModel.SelectedTime);
            Assert.IsFalse(unalignedModel.IsSelectionValid, "20:15:00 must be rejected when minAllowedTime is 20:15:03.");
        }

        [TestMethod]
        public void TimePickerModel_TypedTextEdits_UpdateSelectionValidateLiveAndHonorConfirmation() {
            var initial = new DateTime(2026, 10, 6, 20, 15, 0);
            var minCampaign = new DateTime(600, 1, 1, 0, 0, 0);
            var model = new TimePickerModel(PickTimeMode.AdjustCampaignSetting, initial, minCampaign);

            // Multi-digit typing in second ("1" -> "12") quantizes SelectedTime without snapping committed Second mid-edit
            model.SetSecondText("1");
            Assert.AreEqual(new DateTime(2026, 10, 6, 20, 15, 0), model.SelectedTime);
            model.SetSecondText("12");
            Assert.AreEqual(12, model.SelectedTime.Second);

            // Multi-digit typing in minute ("1" -> "15")
            model.SetMinuteText("1");
            Assert.AreEqual(1, model.SelectedTime.Minute);
            model.SetMinuteText("15");
            Assert.AreEqual(15, model.SelectedTime.Minute);

            // Leading '0' in year ("0" -> "06")
            model.SetYearText("0");
            Assert.IsFalse(model.IsSelectionValid);
            Assert.IsFalse(model.TryConfirm());

            model.SetYearText("06");
            Assert.IsFalse(model.IsSelectionValid); // Year 6 < 600

            // Type invalid year "500" (< 600)
            model.SetYearText("500");
            Assert.AreEqual(new DateTime(500, 10, 6, 20, 15, 12), model.SelectedTime);
            Assert.IsFalse(model.IsSelectionValid);
            Assert.IsFalse(model.TryConfirm(), "Confirming an invalid typed year must fail.");

            // Clear year text mid-typing ("")
            model.SetYearText(string.Empty);
            Assert.IsFalse(model.IsSelectionValid);
            Assert.IsFalse(model.TryConfirm());

            // Invalid day for February ("30" in Feb 612)
            model.SetYearText("0612");
            model.SetMonth(2);
            model.SetDayText("30");
            Assert.IsFalse(model.IsSelectionValid);
            Assert.IsFalse(model.TryConfirm());

            // Restore valid month/day and confirm via TryConfirm()
            model.SetMonth(10);
            model.SetDayText("6");
            Assert.IsTrue(model.IsSelectionValid);
            Assert.AreEqual(new DateTime(612, 10, 6, 20, 15, 12), model.SelectedTime);

            Assert.IsTrue(model.TryConfirm());
            Assert.AreEqual(612, model.Year);
            Assert.AreEqual(6, model.Day);
            Assert.AreEqual(12, model.Second);
            Assert.AreEqual(new DateTime(612, 10, 6, 20, 15, 12), model.SelectedTime);
        }
    }
}
