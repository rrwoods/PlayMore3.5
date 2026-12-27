using System;
using PlayMore35.Global;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.UI {
    /// <summary>
    /// Top-level shell tabs managed by <see cref="ShellCoordinator"/>.
    /// </summary>
    public enum ShellTab {
        Character,
        Build,
        Inventory,
        Other
    }

    /// <summary>
    /// Outcome of a save-before-discard confirmation prompt.
    /// </summary>
    public enum SavePromptResult {
        Save,
        Discard,
        Cancel
    }

    /// <summary>
    /// WinForms-agnostic adapter contract for the main application shell.
    /// </summary>
    public interface IShellView {
        ShellTab SelectedTab { get; }
        void SelectTab(ShellTab tab);
        void BindSession(
            ICharacterSession session,
            Action onEffectsChanged,
            Action onLedgerGameTimesChanged,
            Action onTimelineDependentsChanged);
        void RefreshBuildTab();
        void RefreshCharacterTab();
        void RefreshInventoryTab();
        void RefreshInventoryMoney();
        void RefreshTimeline();
        bool AddSubsystemTab(ISubsystemUI provider, ISubsystemUIHost host);
        void RemoveSubsystemTab(string subsystemId);
        void RefreshSubsystemTab(string subsystemId);
        void ClearSubsystemTabs();
        SavePromptResult PromptSaveCharacter(string caption);
        string? PromptOpenCharacterFile(string initialDirectory);
        string? PromptSaveCharacterFile(string initialDirectory);
    }
}
