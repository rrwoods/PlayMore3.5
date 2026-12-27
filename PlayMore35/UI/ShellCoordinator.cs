using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.UI {
    /// <summary>
    /// Coordinates shell lifecycle, session switching, save-before-discard prompts,
    /// <see cref="ISubsystemUIHost"/> delegation, and <see cref="SubsystemUIRegistry"/> tab sync
    /// without WinForms dependencies.
    /// </summary>
    public sealed class ShellCoordinator : ISubsystemUIHost {
        private readonly IShellView _view;
        private readonly SubsystemUIRegistry _uiRegistry;
        private readonly HashSet<string> _activeSubsystemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private ICharacterSession? _session;
        private string? _lastCharacterDirectory;

        public ShellCoordinator(IShellView view, SubsystemUIRegistry? uiRegistry = null) {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _uiRegistry = uiRegistry ?? SubsystemUIRegistry.CreateDefault();
        }

        public ICharacterSession Session => _session!;
        public bool IsLoaded { get; private set; }

        ICharacterSession ISubsystemUIHost.Session => Session;

        public void Initialize(ICharacterSession? initialSession = null, string? initialCharacterPath = null) {
            bool hasInitialFile = !string.IsNullOrEmpty(initialCharacterPath) && File.Exists(initialCharacterPath);
            bool isNewCharacterStartup = (initialSession == null) && !hasInitialFile;

            if (initialSession != null) {
                _session = initialSession;
                _view.BindSession(_session, RefreshEffects, RefreshLedgerGameTimes, RefreshTimelineDependents);
                UpdateSubsystemTabs();
                _session.DeferRecalculation = (_view.SelectedTab == ShellTab.Build);
                RefreshEffects();
                return;
            }

            ClearSubsystemTabs();
            _session = new CharacterSession(new Character(), new GameRulesCatalog());
            _view.BindSession(_session, RefreshEffects, RefreshLedgerGameTimes, RefreshTimelineDependents);
            UpdateSubsystemTabs();
            _session.DeferRecalculation = (_view.SelectedTab == ShellTab.Build);
            RefreshEffects();

            if (hasInitialFile) {
                LoadCharacter(initialCharacterPath!);
            } else if (isNewCharacterStartup) {
                _view.SelectTab(ShellTab.Build);
                _session.DeferRecalculation = true;
            }
        }

        public void RequestRecalculate() {
            _session?.Recalculate();
        }

        public void RequestEffectsRefresh() {
            RefreshEffects();
        }

        public void RequestTimelineRefresh() {
            _view.RefreshTimeline();
            RefreshLedgerGameTimes();
            RefreshActiveSubsystemTabs();
        }

        public void OnBuildTabEntered() {
            if (_session != null) {
                _session.DeferRecalculation = true;
            }
            if (!IsLoaded) {
                return;
            }
            _view.RefreshBuildTab();
        }

        public void OnBuildTabLeft() {
            if (_session == null) {
                return;
            }
            _session.DeferRecalculation = false;
            RefreshEffects();
        }

        public void OnTabSwitched() {
            _session?.Recalculate();
            RefreshEffects();
        }

        public void OnCharacterStateChanged() {
            if (_session != null && !_session.DeferRecalculation) {
                UpdateSubsystemTabs();
            }
        }

        public void RefreshEffects() {
            if (_session == null) {
                return;
            }
            _session.ForceHiddenFlagsOff();
            _view.RefreshTimeline();
            _view.RefreshCharacterTab();
            _view.RefreshInventoryTab();
            IsLoaded = true;
            UpdateSubsystemTabs();
        }

        public bool RequestNewCharacter() {
            if (!ConfirmSaveCurrentCharacter("New Character")) {
                return false;
            }
            ActivateCharacterSession(new Character(), ShellTab.Build);
            return true;
        }

        public bool RequestLoadCharacter() {
            if (!ConfirmSaveCurrentCharacter("Load Character")) {
                return false;
            }
            string? path = _view.PromptOpenCharacterFile(GetInitialDirectory());
            if (string.IsNullOrEmpty(path)) {
                return false;
            }
            return LoadCharacter(path!);
        }

        public bool LoadCharacter(string filePath) {
            _lastCharacterDirectory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            using (var reader = new StreamReader(filePath)) {
                var loadedCharacter = new Character(JObject.Parse(reader.ReadToEnd()));
                ActivateCharacterSession(loadedCharacter, ShellTab.Character);
            }
            return true;
        }

        public bool SaveCharacter() {
            if (_session == null) {
                return false;
            }
            string? path = _view.PromptSaveCharacterFile(GetInitialDirectory());
            if (string.IsNullOrEmpty(path)) {
                return false;
            }
            _lastCharacterDirectory = Path.GetDirectoryName(path);
            _session.FlushRecalculation();
            File.WriteAllText(path!, _session.Character.ToJson().ToString());
            return true;
        }

        public bool CanClose() => ConfirmSaveCurrentCharacter("Exiting");

        private void ActivateCharacterSession(Character character, ShellTab targetTab) {
            ClearSubsystemTabs();
            _session = new CharacterSession(character, _session?.Catalog ?? new GameRulesCatalog());
            _view.BindSession(_session, RefreshEffects, RefreshLedgerGameTimes, RefreshTimelineDependents);
            UpdateSubsystemTabs();
            RefreshEffects();
            _view.SelectTab(targetTab);
            _session.DeferRecalculation = (_view.SelectedTab == ShellTab.Build);
        }

        private bool ConfirmSaveCurrentCharacter(string caption) {
            if (!IsLoaded) {
                return true;
            }
            return _view.PromptSaveCharacter(caption) switch {
                SavePromptResult.Save => SaveCharacter(),
                SavePromptResult.Discard => true,
                _ => false
            };
        }

        private void ClearSubsystemTabs() {
            _view.ClearSubsystemTabs();
            _activeSubsystemIds.Clear();
        }

        private void UpdateSubsystemTabs() {
            if (_session == null) {
                return;
            }
            foreach (var ui in _uiRegistry.GetAll()) {
                bool active = ui.IsActive(_session);
                bool hasTab = _activeSubsystemIds.Contains(ui.SubsystemId);

                if (active && !hasTab) {
                    if (_view.AddSubsystemTab(ui, this)) {
                        _activeSubsystemIds.Add(ui.SubsystemId);
                    }
                } else if (!active && hasTab) {
                    _view.RemoveSubsystemTab(ui.SubsystemId);
                    _activeSubsystemIds.Remove(ui.SubsystemId);
                } else if (active && hasTab) {
                    _view.RefreshSubsystemTab(ui.SubsystemId);
                }
            }
        }

        private void RefreshActiveSubsystemTabs() {
            foreach (string id in _activeSubsystemIds) {
                _view.RefreshSubsystemTab(id);
            }
        }

        private void RefreshLedgerGameTimes() {
            _view.RefreshBuildTab();
            _view.RefreshInventoryMoney();
        }

        private void RefreshTimelineDependents() {
            _view.RefreshCharacterTab();
            RefreshActiveSubsystemTabs();
        }

        private string GetInitialDirectory() =>
            !string.IsNullOrEmpty(_lastCharacterDirectory) && Directory.Exists(_lastCharacterDirectory)
                ? _lastCharacterDirectory!
                : AppDomain.CurrentDomain.BaseDirectory;
    }
}
