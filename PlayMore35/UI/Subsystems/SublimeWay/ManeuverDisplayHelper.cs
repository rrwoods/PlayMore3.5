using System;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public static class ManeuverDisplayHelper {
        public static string GetDisplayTypeLabel(SubsystemElement element) {
            if (element == null) return "";
            var type = element.Type ?? "";
            var actionType = element.GetProperty<string>("actionType", "")?.Trim() ?? "";
            if (string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase)) {
                if (!string.IsNullOrEmpty(actionType)) {
                    return $"{actionType.ToLowerInvariant()} action";
                }
            }
            if (string.Equals(type, "Strike", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(actionType, "full-round", StringComparison.OrdinalIgnoreCase)) {
                return "full-rd Strike";
            }
            return type;
        }

        public static string GetCardDisciplineOrPrerequisiteText(SubsystemElement element, bool showPrerequisites) {
            if (element == null) return "";
            string discipline = GetDiscipline(element);
            if (showPrerequisites) {
                int prereqCount = element.GetProperty<int>("prerequisiteCount");
                if (prereqCount > 0 && !string.IsNullOrEmpty(discipline)) {
                    return $"Requires {prereqCount} {discipline}";
                }
            }
            return discipline;
        }

        public static int GetLevel(SubsystemElement element) =>
            element?.GetProperty<int>("level") ?? 0;

        public static string GetDiscipline(SubsystemElement element) =>
            element?.GetProperty<string>("discipline", "") ?? "";

        public static string GetPrerequisites(SubsystemElement element) =>
            element?.GetProperty<string>("prerequisites", "") ?? "";

        public static string GetDescription(SubsystemElement element) =>
            element?.GetProperty<string>("description", "") ?? "";

        public static string GetSourceText(SubsystemElement element) =>
            element != null ? ElementDetailsDisplayDefinition.Default.GetSourceText(element) : "";
    }
}
