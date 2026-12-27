using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static PlayMore35.Global.FormUtils;
using static PlayMore35.Effects.Constants;
using PlayMore35.Effects;
using PlayMore35.Rules;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35 {
    public partial class MainForm : Form, ISubsystemUIHost {
        private bool loaded = false;

        private readonly SubsystemUIRegistry uiRegistry;
        private readonly Dictionary<string, TabPage> activeSubsystemTabs = new Dictionary<string, TabPage>(StringComparer.OrdinalIgnoreCase);

        private CharacterTabControl? characterTabControl;
        private InventoryTabControl? inventoryTabControl;

        private ICharacterSession session;
        internal ICharacterSession Session => session;
        ICharacterSession ISubsystemUIHost.Session => session;

        public void RequestRecalculate() {
            session?.Recalculate();
        }

        public void RequestEffectsRefresh() {
            RefreshEffects();
        }

        public void RequestTimelineRefresh() {
            timelinePanel?.RefreshTimeline();
            RefreshLedgerGameTimes();
            RefreshActiveSubsystemTabs();
        }

        private void RefreshTimelineDependents() {
            characterTabControl?.RefreshFromSession();
            RefreshActiveSubsystemTabs();
        }

        private void RefreshLedgerGameTimes() {
            buildTabControl?.RefreshFromSession();
            inventoryTabControl?.RefreshMoneyOnly();
        }

        private readonly string? initialCharacterPath;
        private string? lastCharacterDirectory;
        private readonly Func<string, DialogResult> promptSaveCharacter;

        public MainForm(
            ICharacterSession? session = null,
            SubsystemUIRegistry? uiRegistry = null,
            string? initialCharacterPath = null,
            Func<string, DialogResult>? promptSaveCharacter = null) {
            this.session = session;
            this.uiRegistry = uiRegistry ?? SubsystemUIRegistry.CreateDefault();
            this.initialCharacterPath = initialCharacterPath;
            this.promptSaveCharacter = promptSaveCharacter ?? (caption => MessageBox.Show("Save character first?", caption, MessageBoxButtons.YesNoCancel));
            InitializeComponent();
            Font = AppFonts.Default;
            menuStrip1.Font = AppFonts.Default;

            buildTabControl.CharacterStateChanged += BuildTabControl_CharacterStateChanged;

            if (this.session != null) {
                buildTabControl.BindSession(this.session);
                MountCharacterTabControl();
                MountInventoryTabControl();
                UpdateSubsystemTabs();
                this.session.DeferRecalculation = (tabMain.SelectedTab == pagBuild);
            }
        }

        private void MountCharacterTabControl() {
            if (session == null) {
                return;
            }
            pagCharacter.SuspendLayout();
            try {
                if (characterTabControl != null) {
                    pagCharacter.Controls.Remove(characterTabControl);
                    characterTabControl.Dispose();
                }
                characterTabControl = new CharacterTabControl(session, RefreshEffects) {
                    Name = "characterTabControl",
                    Dock = DockStyle.Fill
                };
                pagCharacter.Controls.Add(characterTabControl);
                characterTabControl.BringToFront();
            } finally {
                pagCharacter.ResumeLayout(performLayout: true);
            }
        }

        private void MountInventoryTabControl() {
            if (session == null) {
                return;
            }
            pagInventory.SuspendLayout();
            try {
                if (inventoryTabControl != null) {
                    pagInventory.Controls.Remove(inventoryTabControl);
                    inventoryTabControl.Dispose();
                }
                inventoryTabControl = new InventoryTabControl(session, RefreshEffects) {
                    Name = "inventoryTabControl",
                    Dock = DockStyle.Fill
                };
                pagInventory.Controls.Add(inventoryTabControl);
                inventoryTabControl.BringToFront();
            } finally {
                pagInventory.ResumeLayout(performLayout: true);
            }
        }

        private void BuildTabControl_CharacterStateChanged(object? sender, EventArgs e) {
            if (session != null && !session.DeferRecalculation) {
                UpdateSubsystemTabs();
            }
        }

        private void BuildTab_Enter(object sender, EventArgs e) {
            if (session != null) {
                session.DeferRecalculation = true;
            }
            if (!loaded) {
                return;
            }

            buildTabControl.RefreshFromSession();
        }

        private void BuildTab_Leave(object? sender, EventArgs e) {
            if (session == null) {
                return;
            }
            session.DeferRecalculation = false;
            RefreshEffects();
        }

        private void RefreshActiveSubsystemTabs() {
            foreach (var tab in activeSubsystemTabs.Values) {
                if (tab is ISubsystemTab refreshableTab) {
                    refreshableTab.RefreshTab();
                }
            }
        }

        public void RefreshEffects() {
            session.ForceHiddenFlagsOff();

            timelinePanel?.RefreshTimeline();
            characterTabControl?.RefreshFromSession();
            inventoryTabControl?.RefreshFromSession();

            loaded = true;
            UpdateSubsystemTabs();
        }

        private void TabSwitch(object sender, TabControlEventArgs e) {
            session.Recalculate();
            RefreshEffects();
        }

        private void MainForm_Load(object sender, EventArgs e) {
            bool hasInitialFile = !string.IsNullOrEmpty(initialCharacterPath) && File.Exists(initialCharacterPath);
            bool isNewCharacterStartup = (session == null) && !hasInitialFile;

            if (session == null) {
                DisposeAndClearSubsystemTabs();
                session = new CharacterSession(new Character(), new GameRulesCatalog());
                buildTabControl.BindSession(session);
                UpdateSubsystemTabs();
                session.DeferRecalculation = (tabMain.SelectedTab == pagBuild);
            }

            if (characterTabControl == null) {
                MountCharacterTabControl();
            }
            if (inventoryTabControl == null) {
                MountInventoryTabControl();
            }
            timelinePanel.Initialize(session, RefreshEffects, RefreshLedgerGameTimes, RefreshTimelineDependents);

            RefreshEffects();

            if (hasInitialFile) {
                string pathToLoad = initialCharacterPath!;
                if (IsHandleCreated) {
                    BeginInvoke(new Action(() => LoadCharacter(pathToLoad)));
                } else {
                    LoadCharacter(pathToLoad);
                }
            } else if (isNewCharacterStartup) {
                tabMain.SelectedTab = pagBuild;
                session.DeferRecalculation = true;
            }
        }

        private void DisposeAndClearSubsystemTabs() {
            foreach (var kvp in activeSubsystemTabs.ToList()) {
                tabMain.TabPages.Remove(kvp.Value);
                kvp.Value.Dispose();
                activeSubsystemTabs.Remove(kvp.Key);
            }
        }

        private void UpdateSubsystemTabs() {
            if (session == null) return;

            const int SUBSYSTEMS_INDEX = 1;
            var providers = uiRegistry.GetAll();

            foreach (var ui in providers) {
                bool active = ui.IsActive(session);
                bool hasTab = activeSubsystemTabs.TryGetValue(ui.SubsystemId, out var existingTab);

                if (active && !hasTab) {
                    var tab = ui.CreateDedicatedTab(this);
                    if (tab != null) {
                        tab.Font = AppFonts.Default;
                        if (!tabMain.IsHandleCreated) {
                            _ = tabMain.Handle;
                        }
                        int insertIndex = Math.Min(SUBSYSTEMS_INDEX, tabMain.TabPages.Count);
                        tabMain.TabPages.Insert(insertIndex, tab);
                        activeSubsystemTabs[ui.SubsystemId] = tab;
                    }
                } else if (!active && hasTab && existingTab != null) {
                    tabMain.TabPages.Remove(existingTab);
                    existingTab.Dispose();
                    activeSubsystemTabs.Remove(ui.SubsystemId);
                } else if (active && hasTab && existingTab is ISubsystemTab refreshableTab) {
                    refreshableTab.RefreshTab();
                }
            }
        }

        private void ActivateCharacterSession(Character character, TabPage targetTab) {
            DisposeAndClearSubsystemTabs();
            session = new CharacterSession(character, session?.Catalog ?? new GameRulesCatalog());
            MountCharacterTabControl();
            MountInventoryTabControl();
            buildTabControl.BindSession(session);
            UpdateSubsystemTabs();
            timelinePanel.Initialize(session, RefreshEffects, RefreshLedgerGameTimes, RefreshTimelineDependents);
            RefreshEffects();
            tabMain.SelectedTab = targetTab;
            session.DeferRecalculation = (tabMain.SelectedTab == pagBuild);
        }

        private bool ConfirmSaveCurrentCharacter(string caption) {
            if (!loaded) {
                return true;
            }
            DialogResult r = promptSaveCharacter(caption);
            switch (r) {
                case DialogResult.Yes:
                    return SaveCharacter();
                case DialogResult.No:
                    return true;
                default:
                    return false;
            }
        }

        internal void InitializeForTest() {
            MainForm_Load(this, EventArgs.Empty);
        }

        internal void TriggerNewCharacterForTest() {
            NewCharacter_Click(this, EventArgs.Empty);
        }

        internal void TriggerLoadCharacterForTest() {
            LoadCharacter_Click(this, EventArgs.Empty);
        }

        private void NewCharacter() {
            ActivateCharacterSession(new Character(), pagBuild);
        }

        private void NewCharacter_Click(object sender, EventArgs e) {
            if (!ConfirmSaveCurrentCharacter("New Character")) {
                return;
            }
            NewCharacter();
        }

        public bool LoadCharacter(string filePath) {
            lastCharacterDirectory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            using (StreamReader reader = new StreamReader(filePath)) {
                Character loadedCharacter = new Character(JObject.Parse(reader.ReadToEnd()));
                ActivateCharacterSession(loadedCharacter, pagCharacter);
            }
            return true;
        }

        private bool LoadCharacter() {
            using (OpenFileDialog dialog = new OpenFileDialog()) {
                dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                dialog.InitialDirectory = !string.IsNullOrEmpty(lastCharacterDirectory) && Directory.Exists(lastCharacterDirectory)
                    ? lastCharacterDirectory
                    : AppDomain.CurrentDomain.BaseDirectory;
                if (dialog.ShowDialog() != DialogResult.OK) {
                    return false;
                }
                return LoadCharacter(dialog.FileName);
            }
        }

        private void LoadCharacter_Click(object sender, EventArgs e) {
            if (!ConfirmSaveCurrentCharacter("Load Character")) {
                return;
            }
            LoadCharacter();
        }

        private bool SaveCharacter() {
            SaveFileDialog saveCharacter = new SaveFileDialog {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FilterIndex = 1,
                InitialDirectory = !string.IsNullOrEmpty(lastCharacterDirectory) && Directory.Exists(lastCharacterDirectory)
                    ? lastCharacterDirectory
                    : AppDomain.CurrentDomain.BaseDirectory
            };
            if (saveCharacter.ShowDialog() == DialogResult.OK) {
                lastCharacterDirectory = Path.GetDirectoryName(saveCharacter.FileName);
                session?.FlushRecalculation();
                File.WriteAllText(saveCharacter.FileName, session.Character.ToJson().ToString());
                return true;
            }
            return false;
        }

        private void SaveCharacter_Click(object sender, EventArgs e) {
            SaveCharacter();
        }

        private void ConfigureAttackRoutines_Click(object sender, EventArgs e) {
            using (var dialog = new ConfigureAttackRoutinesDialog(session.Character.RoutinePreferences)) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    RefreshEffects();
                }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e) {
            if (!ConfirmSaveCurrentCharacter("Exiting")) {
                e.Cancel = true;
            }
        }
    }
}
