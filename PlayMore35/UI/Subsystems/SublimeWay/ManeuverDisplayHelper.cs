using System;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public static class ManeuverDisplayHelper {
        public static string GetDisplayTypeLabel(SubsystemElement element) {
            if (element == null) return "";
            var type = element.Type ?? "";
            if (string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase)) {
                var actionType = element.GetProperty<string>("actionType", "")?.Trim() ?? "";
                if (!string.IsNullOrEmpty(actionType)) {
                    return char.ToUpperInvariant(actionType[0]) + actionType.Substring(1);
                }
            }
            return type;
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
