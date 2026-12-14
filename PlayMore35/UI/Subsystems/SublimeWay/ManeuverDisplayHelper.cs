using System;
using System.Drawing;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public readonly struct ManeuverTypeColorPalette {
        public Color Primary { get; }
        public Color PillBack { get; }
        public Color SelectedTint { get; }

        public ManeuverTypeColorPalette(Color primary, Color pillBack, Color selectedTint) {
            Primary = primary;
            PillBack = pillBack;
            SelectedTint = selectedTint;
        }
    }

    public static class ManeuverDisplayHelper {
        public static readonly ManeuverTypeColorPalette GreenPalette = new ManeuverTypeColorPalette(
            primary: Color.FromArgb(21, 128, 61),
            pillBack: Color.FromArgb(220, 252, 231),
            selectedTint: Color.FromArgb(240, 253, 244));

        public static readonly ManeuverTypeColorPalette BluePalette = new ManeuverTypeColorPalette(
            primary: Color.FromArgb(0, 90, 158),
            pillBack: Color.FromArgb(232, 243, 252),
            selectedTint: Color.FromArgb(242, 248, 254));

        public static readonly ManeuverTypeColorPalette RedPalette = new ManeuverTypeColorPalette(
            primary: Color.FromArgb(220, 38, 38),
            pillBack: Color.FromArgb(254, 226, 226),
            selectedTint: Color.FromArgb(254, 245, 245));

        public static readonly ManeuverTypeColorPalette PurplePalette = new ManeuverTypeColorPalette(
            primary: Color.FromArgb(126, 34, 206),
            pillBack: Color.FromArgb(243, 232, 255),
            selectedTint: Color.FromArgb(249, 245, 255));

        public static ManeuverTypeColorPalette GetTypeColors(SubsystemElement? element) {
            if (element == null) return BluePalette;

            string type = element.Type?.Trim() ?? "";
            if (string.Equals(type, "Strike", StringComparison.OrdinalIgnoreCase)) {
                return GreenPalette;
            }
            if (string.Equals(type, "Boost", StringComparison.OrdinalIgnoreCase)) {
                return BluePalette;
            }
            if (string.Equals(type, "Counter", StringComparison.OrdinalIgnoreCase)) {
                return RedPalette;
            }
            if (string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase)) {
                string actionType = element.GetProperty<string>("actionType", "")?.Trim() ?? "";
                if (string.Equals(actionType, "immediate", StringComparison.OrdinalIgnoreCase)) {
                    return RedPalette;
                }
                if (string.Equals(actionType, "swift", StringComparison.OrdinalIgnoreCase)) {
                    return BluePalette;
                }
                if (string.Equals(actionType, "standard", StringComparison.OrdinalIgnoreCase)) {
                    return GreenPalette;
                }
                return PurplePalette;
            }

            return BluePalette;
        }

        public static Color GetTypeFilterButtonColor(string? type) {
            if (string.IsNullOrEmpty(type) || string.Equals(type, "All", StringComparison.OrdinalIgnoreCase)) {
                return Color.Black;
            }
            if (string.Equals(type, "Strike", StringComparison.OrdinalIgnoreCase)) {
                return GreenPalette.Primary;
            }
            if (string.Equals(type, "Boost", StringComparison.OrdinalIgnoreCase)) {
                return BluePalette.Primary;
            }
            if (string.Equals(type, "Counter", StringComparison.OrdinalIgnoreCase)) {
                return RedPalette.Primary;
            }
            if (string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase)) {
                return PurplePalette.Primary;
            }
            return BluePalette.Primary;
        }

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
