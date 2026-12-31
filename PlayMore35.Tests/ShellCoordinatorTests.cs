using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class ShellCoordinatorTests {
        [TestMethod]
        public void Initialize_WithNoSessionOrPath_CreatesDefaultSessionAndSelectsBuildTab() {
            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, new SubsystemUIRegistry());

            coordinator.Initialize();

            Assert.IsNotNull(coordinator.Session);
            Assert.AreEqual(ShellTab.Build, view.SelectedTab);
            Assert.IsTrue(coordinator.Session.DeferRecalculation);
            Assert.AreSame(coordinator.Session, view.BoundSession);
            Assert.IsTrue(view.RefreshEffectsCount > 0);
        }

        [TestMethod]
        public void Initialize_WithInitialCharacterPath_LoadsCharacterAndSelectsCharacterTab() {
            string odricPath = TestEnvironment.FindOdricJsonPath();
            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, new SubsystemUIRegistry());

            coordinator.Initialize(initialCharacterPath: odricPath);

            Assert.IsNotNull(coordinator.Session);
            Assert.AreEqual("Odric Greatshield", coordinator.Session.Character.name);
            Assert.AreEqual(ShellTab.Character, view.SelectedTab);
            Assert.IsFalse(coordinator.Session.DeferRecalculation);
        }

        [TestMethod]
        public void SubsystemTabs_InjectsAndRemovesPactMagicAndSublimeWayBasedOnSession() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);
            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, SubsystemUIRegistry.CreateDefault());

            coordinator.Initialize(session);
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "pact_magic");
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "martial_maneuvers");

            session.SetClassLevel(0, "Binder");
            coordinator.RefreshEffects();
            CollectionAssert.Contains(view.ActiveSubsystemIds, "pact_magic");

            session.SetClassLevel(0, "Warblade");
            coordinator.RefreshEffects();
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "pact_magic");
            CollectionAssert.Contains(view.ActiveSubsystemIds, "martial_maneuvers");

            session.SetClassLevel(0, "Fighter");
            coordinator.RefreshEffects();
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "martial_maneuvers");
        }

        // Source: Tome of Battle, pp. 21, 31
        [TestMethod]
        public void SubsystemTabs_MartialStudyFeat_InjectsSublimeWayTab() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Steel Wind"
                }));
            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, SubsystemUIRegistry.CreateDefault());
            coordinator.Initialize(session);

            CollectionAssert.Contains(view.ActiveSubsystemIds, "martial_maneuvers");
        }

        [TestMethod]
        public void OnCharacterStateChanged_UpdatesSubsystemTabsWhileDeferred_WithoutFullRecalculate() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);
            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, SubsystemUIRegistry.CreateDefault());
            coordinator.Initialize(session);

            coordinator.OnBuildTabEntered();
            Assert.IsTrue(session.DeferRecalculation);

            // Choosing Binder on the Build tab immediately shows the Vestiges tab.
            session.SetClassLevel(0, "Binder");
            coordinator.OnCharacterStateChanged();
            CollectionAssert.Contains(view.ActiveSubsystemIds, "pact_magic");
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "martial_maneuvers");
            Assert.IsTrue(session.DeferRecalculation);

            // Subsequent Build tab edits do not refresh hidden subsystem tabs while deferred.
            int refreshBeforeEdit = view.RefreshSubsystemCount;
            session.SetIdentity("Valen", "CG", "Male", "human");
            coordinator.OnCharacterStateChanged();
            Assert.AreEqual(refreshBeforeEdit, view.RefreshSubsystemCount);

            // Switching to an initiator class swaps Vestiges for Maneuvers immediately.
            session.SetClassLevel(0, "Warblade");
            coordinator.OnCharacterStateChanged();
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "pact_magic");
            CollectionAssert.Contains(view.ActiveSubsystemIds, "martial_maneuvers");

            // Leaving the Build tab flushes recalculation and refreshes the active subsystem tab.
            coordinator.OnBuildTabLeft();
            Assert.IsFalse(session.DeferRecalculation);
            CollectionAssert.Contains(view.ActiveSubsystemIds, "martial_maneuvers");
            Assert.IsTrue(view.RefreshSubsystemCount > refreshBeforeEdit);

            // Re-entering Build tab after recalculation and switching to Fighter removes Maneuvers immediately.
            coordinator.OnBuildTabEntered();
            Assert.IsTrue(session.DeferRecalculation);
            session.SetClassLevel(0, "Fighter");
            coordinator.OnCharacterStateChanged();
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "martial_maneuvers");

            // Same stale-effects check for Binder -> Fighter after a full recalculation.
            session.SetClassLevel(0, "Binder");
            coordinator.OnCharacterStateChanged();
            coordinator.OnBuildTabLeft();
            CollectionAssert.Contains(view.ActiveSubsystemIds, "pact_magic");

            coordinator.OnBuildTabEntered();
            session.SetClassLevel(0, "Fighter");
            coordinator.OnCharacterStateChanged();
            CollectionAssert.DoesNotContain(view.ActiveSubsystemIds, "pact_magic");
        }

        [TestMethod]
        public void HostSeam_DelegatesRecalculateEffectsAndTimelineRefresh() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);
            var spyTab = new SpySubsystemTabPage();
            var registry = new SubsystemUIRegistry();
            registry.Register(new SpySubsystemUI(spyTab));

            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, registry);
            coordinator.Initialize(session);

            var host = (ISubsystemUIHost)coordinator;
            Assert.AreSame(session, host.Session);

            int initialRefreshCount = view.RefreshSubsystemCount;
            int initialEffectsCount = view.RefreshEffectsCount;
            int initialTimelineCount = view.RefreshTimelineCount;

            host.RequestRecalculate();
            host.RequestEffectsRefresh();
            Assert.IsTrue(view.RefreshEffectsCount > initialEffectsCount);
            Assert.IsTrue(view.RefreshSubsystemCount > initialRefreshCount);

            int beforeTimelineRefresh = view.RefreshSubsystemCount;
            host.RequestTimelineRefresh();
            Assert.IsTrue(view.RefreshTimelineCount > initialTimelineCount);
            Assert.IsTrue(view.RefreshBuildCount > 0);
            Assert.IsTrue(view.RefreshInventoryMoneyCount > 0);
            Assert.IsTrue(view.RefreshSubsystemCount > beforeTimelineRefresh);
        }

        [TestMethod]
        public void LoadCharacter_ClearsSubsystemTabsAndSwitchesToCharacterTab() {
            var catalog = new GameRulesCatalog();
            var binder = new Character { race = "human" };
            binder.classLevels.Add("Binder");
            var binderSession = new CharacterSession(binder, catalog);
            binderSession.Recalculate();

            var view = new FakeShellView();
            var coordinator = new ShellCoordinator(view, SubsystemUIRegistry.CreateDefault());
            coordinator.Initialize(binderSession);
            CollectionAssert.Contains(view.ActiveSubsystemIds, "pact_magic");
            int clearsBefore = view.ClearSubsystemTabsCount;

            string odricPath = TestEnvironment.FindOdricJsonPath();
            Assert.IsTrue(coordinator.LoadCharacter(odricPath));

            Assert.IsTrue(view.ClearSubsystemTabsCount > clearsBefore);
            Assert.AreEqual("Odric Greatshield", coordinator.Session.Character.name);
            Assert.AreEqual(ShellTab.Character, view.SelectedTab);
            Assert.IsFalse(coordinator.Session.DeferRecalculation);
        }

        [TestMethod]
        public void RequestNewCharacter_PromptsToSave_AbortsOnCancel_AndResetsToBuildTabOnDiscard() {
            var catalog = new GameRulesCatalog();
            var character = new Character { name = "Existing" };
            character.classLevels[0] = "Fighter";
            var session = new CharacterSession(character, catalog);

            string? promptCaption = null;
            SavePromptResult nextResult = SavePromptResult.Cancel;
            var view = new FakeShellView {
                OnPromptSave = caption => {
                    promptCaption = caption;
                    return nextResult;
                }
            };
            var coordinator = new ShellCoordinator(view, new SubsystemUIRegistry());
            coordinator.Initialize(session);
            Assert.AreEqual(ShellTab.Character, view.SelectedTab);

            Assert.IsFalse(coordinator.RequestNewCharacter());
            Assert.AreEqual("New Character", promptCaption);
            Assert.AreSame(session, coordinator.Session);
            Assert.AreEqual(ShellTab.Character, view.SelectedTab);

            nextResult = SavePromptResult.Discard;
            Assert.IsTrue(coordinator.RequestNewCharacter());
            Assert.AreNotSame(session, coordinator.Session);
            Assert.AreEqual(ShellTab.Build, view.SelectedTab);
            Assert.IsTrue(coordinator.Session.DeferRecalculation);
        }

        [TestMethod]
        public void RequestLoadCharacter_PromptsToSave_AbortsOnCancel_AndLoadsOnDiscard() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { name = "Existing" }, catalog);
            string? promptCaption = null;
            SavePromptResult nextResult = SavePromptResult.Cancel;
            string? tempPath = Path.Combine(Path.GetTempPath(), $"pm35_shell_{Guid.NewGuid():N}.json");

            try {
                var fighter = new Character { name = "Loaded Fighter" };
                fighter.classLevels[0] = "Fighter";
                File.WriteAllText(tempPath, fighter.ToJson().ToString());

                var view = new FakeShellView {
                    OnPromptSave = caption => {
                        promptCaption = caption;
                        return nextResult;
                    },
                    OnPromptOpenFile = _ => tempPath
                };
                var coordinator = new ShellCoordinator(view, new SubsystemUIRegistry());
                coordinator.Initialize(session);

                Assert.IsFalse(coordinator.RequestLoadCharacter());
                Assert.AreEqual("Load Character", promptCaption);
                Assert.AreEqual("Existing", coordinator.Session.Character.name);

                nextResult = SavePromptResult.Discard;
                Assert.IsTrue(coordinator.RequestLoadCharacter());
                Assert.AreEqual("Loaded Fighter", coordinator.Session.Character.name);
                Assert.AreEqual(ShellTab.Character, view.SelectedTab);
            } finally {
                if (File.Exists(tempPath)) {
                    File.Delete(tempPath);
                }
            }
        }

        [TestMethod]
        public void RequestNewCharacter_SaveOption_WritesCharacterAndResetsOnSuccess() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { name = "Saved Hero" }, catalog);
            string tempPath = Path.Combine(Path.GetTempPath(), $"pm35_save_{Guid.NewGuid():N}.json");

            try {
                var view = new FakeShellView {
                    OnPromptSave = _ => SavePromptResult.Save,
                    OnPromptSaveFile = _ => tempPath
                };
                var coordinator = new ShellCoordinator(view, new SubsystemUIRegistry());
                coordinator.Initialize(session);

                Assert.IsTrue(coordinator.RequestNewCharacter());
                Assert.IsTrue(File.Exists(tempPath));
                Assert.AreNotSame(session, coordinator.Session);
                Assert.AreEqual(ShellTab.Build, view.SelectedTab);
            } finally {
                if (File.Exists(tempPath)) {
                    File.Delete(tempPath);
                }
            }
        }

        [TestMethod]
        public void CanClose_PromptsWhenLoaded_AndRespectsCancel() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { name = "Existing" }, catalog);
            SavePromptResult nextResult = SavePromptResult.Cancel;
            var view = new FakeShellView {
                OnPromptSave = _ => nextResult
            };
            var coordinator = new ShellCoordinator(view, new SubsystemUIRegistry());
            coordinator.Initialize(session);

            Assert.IsFalse(coordinator.CanClose());

            nextResult = SavePromptResult.Discard;
            Assert.IsTrue(coordinator.CanClose());
        }

        private sealed class SpySubsystemTabPage : TabPage, ISubsystemTab {
            public int RefreshCount { get; private set; }
            public void RefreshTab() => RefreshCount++;
        }

        private sealed class SpySubsystemUI : ISubsystemUI {
            private readonly TabPage _tab;
            public SpySubsystemUI(TabPage tab) => _tab = tab;
            public string SubsystemId => "spy_subsystem";
            public bool IsActive(ICharacterSession session) => true;
            public TabPage? CreateDedicatedTab(ISubsystemUIHost host) => _tab;
            public PickerSpec CreatePickerSpec(ICharacterSession session, PickerContext context) =>
                new PickerSpec("Spy", Array.Empty<PickerOption>());
        }

        private sealed class FakeShellView : IShellView {
            public ShellTab SelectedTab { get; private set; } = ShellTab.Character;
            public ICharacterSession? BoundSession { get; private set; }
            public int RefreshEffectsCount { get; private set; }
            public int RefreshBuildCount { get; private set; }
            public int RefreshTimelineCount { get; private set; }
            public int RefreshInventoryMoneyCount { get; private set; }
            public int RefreshSubsystemCount { get; private set; }
            public List<string> ActiveSubsystemIds { get; } = new List<string>();
            public int ClearSubsystemTabsCount { get; private set; }
            public Func<string, SavePromptResult> OnPromptSave { get; set; } = _ => SavePromptResult.Discard;
            public Func<string, string?> OnPromptOpenFile { get; set; } = _ => null;
            public Func<string, string?> OnPromptSaveFile { get; set; } = _ => null;

            public void SelectTab(ShellTab tab) => SelectedTab = tab;

            public void BindSession(
                ICharacterSession session,
                Action onEffectsChanged,
                Action onLedgerGameTimesChanged,
                Action onTimelineDependentsChanged) {
                BoundSession = session;
            }

            public void RefreshBuildTab() => RefreshBuildCount++;
            public void RefreshCharacterTab() { }
            public void RefreshInventoryTab() { RefreshEffectsCount++; }
            public void RefreshInventoryMoney() => RefreshInventoryMoneyCount++;
            public void RefreshTimeline() => RefreshTimelineCount++;

            public bool AddSubsystemTab(ISubsystemUI provider, ISubsystemUIHost host) {
                ActiveSubsystemIds.Add(provider.SubsystemId);
                return true;
            }

            public void RemoveSubsystemTab(string subsystemId) {
                ActiveSubsystemIds.Remove(subsystemId);
            }

            public void RefreshSubsystemTab(string subsystemId) => RefreshSubsystemCount++;

            public void ClearSubsystemTabs() {
                ActiveSubsystemIds.Clear();
                ClearSubsystemTabsCount++;
            }

            public SavePromptResult PromptSaveCharacter(string caption) => OnPromptSave(caption);
            public string? PromptOpenCharacterFile(string initialDirectory) => OnPromptOpenFile(initialDirectory);
            public string? PromptSaveCharacterFile(string initialDirectory) => OnPromptSaveFile(initialDirectory);
        }
    }
}
