using PlayMore35.Global;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35 {
    public partial class MainForm : Form, IShellView {
        private readonly ShellCoordinator coordinator;
        private readonly Dictionary<string, TabPage> activeSubsystemTabs = new Dictionary<string, TabPage>(StringComparer.OrdinalIgnoreCase);
        private bool _isUpdatingSubsystemTabs;

        private CharacterTabControl? characterTabControl;
        private InventoryTabControl? inventoryTabControl;

        public MainForm(
            ICharacterSession? session = null,
            SubsystemUIRegistry? uiRegistry = null,
            string? initialCharacterPath = null) {
            InitializeComponent();
            Font = AppFonts.Default;
            menuStrip1.Font = AppFonts.Default;

            coordinator = new ShellCoordinator(this, uiRegistry);
            buildTabControl.CharacterStateChanged += (_, _) => coordinator.OnCharacterStateChanged();
            coordinator.Initialize(session, initialCharacterPath);
            SyncTimelineHost();
        }

        ShellTab IShellView.SelectedTab {
            get {
                if (tabMain.SelectedTab == pagBuild) return ShellTab.Build;
                if (tabMain.SelectedTab == pagCharacter) return ShellTab.Character;
                if (tabMain.SelectedTab == pagInventory) return ShellTab.Inventory;
                return ShellTab.Other;
            }
        }

        void IShellView.SelectTab(ShellTab tab) {
            tabMain.SelectedTab = tab switch {
                ShellTab.Build => pagBuild,
                ShellTab.Inventory => pagInventory,
                _ => pagCharacter
            };
            SyncTimelineHost();
        }

        void IShellView.BindSession(
            ICharacterSession session,
            Action onEffectsChanged,
            Action onLedgerGameTimesChanged,
            Action onTimelineDependentsChanged) {
            MountCharacterTabControl(session, onEffectsChanged);
            MountInventoryTabControl(session, onEffectsChanged);
            buildTabControl.BindSession(session);
            timelinePanel.Initialize(session, onEffectsChanged, onLedgerGameTimesChanged, onTimelineDependentsChanged);
            SyncTimelineHost();
        }

        void IShellView.RefreshBuildTab() => buildTabControl?.RefreshFromSession();
        void IShellView.RefreshCharacterTab() => characterTabControl?.RefreshFromSession();
        void IShellView.RefreshInventoryTab() => inventoryTabControl?.RefreshFromSession();
        void IShellView.RefreshInventoryMoney() => inventoryTabControl?.RefreshMoneyOnly();
        void IShellView.RefreshTimeline() {
            timelinePanel?.RefreshTimeline();
            if (coordinator?.Session != null && trackActionCostsToolStripMenuItem != null) {
                bool tracked = coordinator.Session.Timeline.TrackActionCosts;
                if (trackActionCostsToolStripMenuItem.Checked != tracked) {
                    trackActionCostsToolStripMenuItem.Checked = tracked;
                }
            }
        }

        bool IShellView.AddSubsystemTab(ISubsystemUI provider, ISubsystemUIHost host) {
            var tab = provider.CreateDedicatedTab(host);
            if (tab == null) {
                return false;
            }
            tab.Font = AppFonts.Default;
            const int SUBSYSTEMS_INDEX = 1;
            int insertIndex = Math.Min(SUBSYSTEMS_INDEX, tabMain.TabPages.Count);
            activeSubsystemTabs[provider.SubsystemId] = tab;
            _isUpdatingSubsystemTabs = true;
            try {
                var selected = tabMain.SelectedTab;
                if (tabMain.IsHandleCreated) {
                    tabMain.TabPages.Insert(insertIndex, tab);
                } else {
                    var pages = tabMain.TabPages.Cast<TabPage>().ToList();
                    pages.Insert(insertIndex, tab);
                    tabMain.TabPages.Clear();
                    tabMain.TabPages.AddRange(pages.ToArray());
                }
                if (selected != null && tabMain.SelectedTab != selected && tabMain.TabPages.Contains(selected)) {
                    tabMain.SelectedTab = selected;
                }
            } finally {
                _isUpdatingSubsystemTabs = false;
            }
            return true;
        }

        void IShellView.RemoveSubsystemTab(string subsystemId) {
            if (activeSubsystemTabs.TryGetValue(subsystemId, out var existingTab)) {
                activeSubsystemTabs.Remove(subsystemId);
                _isUpdatingSubsystemTabs = true;
                try {
                    var selected = tabMain.SelectedTab;
                    tabMain.TabPages.Remove(existingTab);
                    if (selected != null && selected != existingTab && tabMain.SelectedTab != selected && tabMain.TabPages.Contains(selected)) {
                        tabMain.SelectedTab = selected;
                    }
                } finally {
                    _isUpdatingSubsystemTabs = false;
                }
                existingTab.Dispose();
            }
        }

        void IShellView.RefreshSubsystemTab(string subsystemId) {
            if (activeSubsystemTabs.TryGetValue(subsystemId, out var tab) && tab is ISubsystemTab refreshableTab) {
                refreshableTab.RefreshTab();
            }
        }

        void IShellView.ClearSubsystemTabs() {
            _isUpdatingSubsystemTabs = true;
            try {
                foreach (var kvp in activeSubsystemTabs.ToList()) {
                    tabMain.TabPages.Remove(kvp.Value);
                    kvp.Value.Dispose();
                    activeSubsystemTabs.Remove(kvp.Key);
                }
            } finally {
                _isUpdatingSubsystemTabs = false;
            }
        }

        SavePromptResult IShellView.PromptSaveCharacter(string caption) {
            return MessageBox.Show("Save character first?", caption, MessageBoxButtons.YesNoCancel) switch {
                DialogResult.Yes => SavePromptResult.Save,
                DialogResult.No => SavePromptResult.Discard,
                _ => SavePromptResult.Cancel
            };
        }

        string? IShellView.PromptOpenCharacterFile(string initialDirectory) {
            using (OpenFileDialog dialog = new OpenFileDialog()) {
                dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                dialog.InitialDirectory = initialDirectory;
                return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
            }
        }

        string? IShellView.PromptSaveCharacterFile(string initialDirectory) {
            using (SaveFileDialog saveCharacter = new SaveFileDialog {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FilterIndex = 1,
                InitialDirectory = initialDirectory
            }) {
                return saveCharacter.ShowDialog() == DialogResult.OK ? saveCharacter.FileName : null;
            }
        }

        private void MountCharacterTabControl(ICharacterSession session, Action onEffectsChanged) {
            pagCharacter.SuspendLayout();
            try {
                if (characterTabControl != null) {
                    pagCharacter.Controls.Remove(characterTabControl);
                    characterTabControl.Dispose();
                }
                characterTabControl = new CharacterTabControl(session, onEffectsChanged) {
                    Name = "characterTabControl",
                    Dock = DockStyle.Fill
                };
                pagCharacter.Controls.Add(characterTabControl);
                characterTabControl.BringToFront();
            } finally {
                pagCharacter.ResumeLayout(performLayout: true);
            }
        }

        private void MountInventoryTabControl(ICharacterSession session, Action onEffectsChanged) {
            pagInventory.SuspendLayout();
            try {
                if (inventoryTabControl != null) {
                    pagInventory.Controls.Remove(inventoryTabControl);
                    inventoryTabControl.Dispose();
                }
                inventoryTabControl = new InventoryTabControl(session, onEffectsChanged) {
                    Name = "inventoryTabControl",
                    Dock = DockStyle.Fill
                };
                pagInventory.Controls.Add(inventoryTabControl);
                inventoryTabControl.BringToFront();
            } finally {
                pagInventory.ResumeLayout(performLayout: true);
            }
        }

        private void SyncTimelineHost() {
            if (timelinePanel == null || tabMain == null) {
                return;
            }
            TabPage? selected = tabMain.SelectedTab;
            if (selected == null || selected == pagBuild) {
                if (timelinePanel.Parent == null) {
                    timelinePanel.Dock = DockStyle.Top;
                    pagCharacter.Controls.Add(timelinePanel);
                    timelinePanel.SendToBack();
                }
                timelinePanel.Visible = false;
                return;
            }
            if (timelinePanel.Parent != selected) {
                selected.SuspendLayout();
                try {
                    timelinePanel.Parent?.Controls.Remove(timelinePanel);
                    timelinePanel.Dock = DockStyle.Top;
                    selected.Controls.Add(timelinePanel);
                    timelinePanel.SendToBack();
                } finally {
                    selected.ResumeLayout(performLayout: true);
                }
            }
            timelinePanel.Visible = true;
        }

        private void BuildTab_Enter(object sender, EventArgs e) {
            if (_isUpdatingSubsystemTabs) return;
            coordinator.OnBuildTabEntered();
        }
        private void BuildTab_Leave(object? sender, EventArgs e) {
            if (_isUpdatingSubsystemTabs) return;
            coordinator.OnBuildTabLeft();
        }
        private void TabSwitch(object sender, TabControlEventArgs e) {
            if (_isUpdatingSubsystemTabs) return;
            SyncTimelineHost();
            coordinator.OnTabSwitched();
        }
        private void NewCharacter_Click(object sender, EventArgs e) => coordinator.RequestNewCharacter();
        private void LoadCharacter_Click(object sender, EventArgs e) => coordinator.RequestLoadCharacter();
        private void SaveCharacter_Click(object sender, EventArgs e) => coordinator.SaveCharacter();

        private void TrackActionCosts_Click(object sender, EventArgs e) {
            timelinePanel.Coordinator.SetTrackActionCosts(trackActionCostsToolStripMenuItem.Checked);
        }

        private void ConfigureAttackRoutines_Click(object sender, EventArgs e) {
            using (var dialog = new ConfigureAttackRoutinesDialog(coordinator.Session.Character.RoutinePreferences)) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    coordinator.RefreshEffects();
                }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e) {
            if (!coordinator.CanClose()) {
                e.Cancel = true;
            }
        }
    }
}
