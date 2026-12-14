using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    public interface ISubsystemElementPicker : IDisposable {
        Control Control { get; }
        Size PreferredPickerSize { get; }
        bool SupportsMultiSelect { get; }
        event Action<SubsystemElement?>? ElementDelivered;
        event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered;
    }

    public interface ISyncableMultiSelectPicker : ISubsystemElementPicker {
        event Action<SubsystemElement>? ElementDeselected;
        void SyncSelectedElements(IReadOnlyList<SubsystemElement> elements);
    }
}
