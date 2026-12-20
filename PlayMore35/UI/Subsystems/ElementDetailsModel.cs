using System;
using System.Collections.Generic;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    public sealed class ElementDetailsModel {
        public bool HasElement { get; }
        public string EmptyMessage { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public IReadOnlyList<ElementMetadataLine> MetadataLines { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }
        public string Description { get; }
        public string SourceText { get; }

        private ElementDetailsModel(
            bool hasElement,
            string emptyMessage,
            string title,
            string subtitle,
            IReadOnlyList<ElementMetadataLine> metadataLines,
            IReadOnlyList<ValidationWarning> warnings,
            string description,
            string sourceText) {
            HasElement = hasElement;
            EmptyMessage = emptyMessage;
            Title = title;
            Subtitle = subtitle;
            MetadataLines = metadataLines;
            Warnings = warnings;
            Description = description;
            SourceText = sourceText;
        }

        public static ElementDetailsModel Empty(string message) =>
            new ElementDetailsModel(
                hasElement: false,
                emptyMessage: message,
                title: "",
                subtitle: "",
                metadataLines: Array.Empty<ElementMetadataLine>(),
                warnings: Array.Empty<ValidationWarning>(),
                description: "",
                sourceText: "");

        public static ElementDetailsModel ForElement(
            string title,
            string subtitle,
            IReadOnlyList<ElementMetadataLine> metadataLines,
            IReadOnlyList<ValidationWarning> warnings,
            string description,
            string sourceText) =>
            new ElementDetailsModel(
                hasElement: true,
                emptyMessage: "",
                title: title,
                subtitle: subtitle,
                metadataLines: metadataLines,
                warnings: warnings,
                description: description,
                sourceText: sourceText);

        public static ElementDetailsModel FromElement(
            SubsystemElement? element,
            ElementDetailsDisplayDefinition? display,
            IReadOnlyList<ValidationWarning>? warnings = null,
            string emptyMessage = "Select an element to view details.") {
            if (element == null) {
                return Empty(emptyMessage);
            }
            var def = display ?? ElementDetailsDisplayDefinition.Default;
            return ForElement(
                element.Name,
                def.FormatSubtitle(element),
                def.GetMetadataLines(element),
                warnings ?? Array.Empty<ValidationWarning>(),
                def.GetDescription(element),
                def.GetSourceText(element));
        }
    }
}
