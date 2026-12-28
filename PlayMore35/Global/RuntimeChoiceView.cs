using System;
using System.Collections.Generic;
using System.Linq;

namespace PlayMore35.Global {
    public class RuntimeChoiceView {
        public string Name { get; }
        public string Category { get; }
        public string Description { get; }
        public bool IsVisible { get; }
        public int Count { get; }
        public bool AllowDuplicates { get; }
        public IReadOnlyList<string> Options { get; }
        public IReadOnlyList<string> SelectedValues { get; }

        public RuntimeChoiceView(
            string name,
            string category,
            string description,
            bool isVisible,
            int count,
            bool allowDuplicates,
            IEnumerable<string>? options,
            IEnumerable<string>? selectedValues) {
            Name = name ?? "";
            Category = category ?? "";
            Description = description ?? "";
            IsVisible = isVisible;
            Count = Math.Max(0, count);
            AllowDuplicates = allowDuplicates;
            Options = options != null ? options.ToList().AsReadOnly() : Array.Empty<string>();
            SelectedValues = selectedValues != null ? selectedValues.ToList().AsReadOnly() : Array.Empty<string>();
        }
    }
}
