using System;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.UI {
    public class BuildTabControl : UserControl {
        private readonly BuildTabCoordinator _coordinator;
        private readonly CharacterHeaderControl _headerControl;
        private readonly AbilityRailControl _abilityRailControl;
        private readonly Panel _mainSplitHost;
        private readonly Panel _splitHeaderHost;
        private readonly XpHeaderStrip _xpHeaderStrip;
        private readonly XpOverlayControl _xpOverlay;
        private readonly RightPaneHeaderBar _rightPaneHeaderBar;
        private readonly LevelsAndSkillsControl _levelsAndSkillsControl;
        private readonly Panel _detailsHost;
        private readonly LevelDetailsControl _levelDetailsControl;
        private readonly PickerDrawerControl _pickerDrawerControl;
        private readonly PickerCoordinator _pickerCoordinator;

        public event EventHandler? CharacterStateChanged;

        public BuildTabCoordinator Coordinator => _coordinator;
        public CharacterHeaderControl HeaderControl => _headerControl;
        public AbilityRailControl AbilityRail => _abilityRailControl;
        public Panel MainSplitHost => _mainSplitHost;
        public XpHeaderStrip XpHeaderStrip => _xpHeaderStrip;
        public XpOverlayControl XpOverlay => _xpOverlay;
        public RightPaneHeaderBar RightPaneHeaderBar => _rightPaneHeaderBar;
        public LevelsAndSkillsControl LevelsAndSkillsControl => _levelsAndSkillsControl;
        public Panel DetailsHost => _detailsHost;
        public LevelDetailsControl LevelDetailsControl => _levelDetailsControl;
        public PickerDrawerControl PickerDrawerControl => _pickerDrawerControl;
        public PickerCoordinator PickerCoordinator => _pickerCoordinator;

        public BuildTabControl() {
            SuspendLayout();

            Font = AppFonts.Default;
            Dock = DockStyle.Fill;
            BackColor = BuildTabPalette.BgCanvas;

            _coordinator = new BuildTabCoordinator();
            _coordinator.CharacterStateChanged += OnCoordinatorCharacterStateChanged;
            _coordinator.RefreshRequested += OnCoordinatorRefreshRequested;

            _headerControl = new CharacterHeaderControl {
                Dock = DockStyle.Top
            };
            _headerControl.BindCoordinator(_coordinator);

            _abilityRailControl = new AbilityRailControl {
                Dock = DockStyle.Left,
                Width = AbilityRailControl.RailWidth
            };
            _abilityRailControl.BindCoordinator(_coordinator);

            _mainSplitHost = new Panel {
                Name = "pnlMainSplitHost",
                Dock = DockStyle.Fill,
                BackColor = BuildTabPalette.BgCanvas
            };

            _splitHeaderHost = new Panel {
                Name = "pnlSplitHeaderHost",
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = BuildTabPalette.BgTint
            };

            _xpHeaderStrip = new XpHeaderStrip {
                Name = "xpHeaderStrip",
                Dock = DockStyle.Left,
                Width = LevelsAndSkillsControl.FrozenLevelColumnWidth + 2
            };
            _xpHeaderStrip.BindCoordinator(_coordinator);
            _xpHeaderStrip.LedgerToggleClicked += OnXpToggleClicked;

            _rightPaneHeaderBar = new RightPaneHeaderBar {
                Dock = DockStyle.Fill
            };
            _rightPaneHeaderBar.BindCoordinator(_coordinator);

            // Add Fill first, then Left so XpHeaderStrip aligns over the 400px Levels column and RightPaneHeaderBar fills the right.
            _splitHeaderHost.Controls.Add(_rightPaneHeaderBar);
            _splitHeaderHost.Controls.Add(_xpHeaderStrip);

            _levelsAndSkillsControl = new LevelsAndSkillsControl {
                Dock = DockStyle.Left,
                Width = LevelsAndSkillsControl.FrozenLevelColumnWidth + 2
            };
            _levelsAndSkillsControl.BindCoordinator(_coordinator);

            _detailsHost = new Panel {
                Name = "pnlDetailsHost",
                Dock = DockStyle.Fill,
                BackColor = BuildTabPalette.BgCanvas
            };

            _pickerDrawerControl = new PickerDrawerControl {
                Dock = DockStyle.Bottom
            };
            _pickerDrawerControl.BindCoordinator(_coordinator);

            _pickerCoordinator = new PickerCoordinator(
                _coordinator,
                _pickerDrawerControl,
                SubsystemUIRegistry.CreateDefault());

            _levelDetailsControl = new LevelDetailsControl {
                Dock = DockStyle.Fill
            };
            _levelDetailsControl.BindCoordinators(_coordinator, _pickerCoordinator);

            // Add Fill first, then Bottom so PickerDrawerControl docks at bottom without occluding LevelDetailsControl.
            _detailsHost.Controls.Add(_levelDetailsControl);
            _detailsHost.Controls.Add(_pickerDrawerControl);

            _xpOverlay = new XpOverlayControl {
                Location = new Point(0, _splitHeaderHost.Height),
                Visible = false
            };
            _xpOverlay.BindCoordinator(_coordinator);
            _xpOverlay.SetToggleExclusionControl(_xpHeaderStrip);
            _xpOverlay.OverlayVisibilityChanged += OnXpOverlayVisibilityChanged;

            // Add Fill first, then Left, then Top so Top spans full width and Fill takes remaining right space; XpOverlay floats on top.
            _mainSplitHost.Controls.Add(_detailsHost);
            _mainSplitHost.Controls.Add(_levelsAndSkillsControl);
            _mainSplitHost.Controls.Add(_splitHeaderHost);
            _mainSplitHost.Controls.Add(_xpOverlay);

            // Add Fill host first, then Left ability rail, then Top header so Top spans full width and Left sits below it.
            Controls.Add(_mainSplitHost);
            Controls.Add(_abilityRailControl);
            Controls.Add(_headerControl);

            UpdateSplitLayout();

            ResumeLayout(false);
            PerformLayout();
        }

        public void BindSession(ICharacterSession session) {
            _coordinator.BindSession(session);
        }

        public void RefreshFromSession() {
            _coordinator.RefreshFromSession();
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                _pickerCoordinator.Dispose();
                _coordinator.CharacterStateChanged -= OnCoordinatorCharacterStateChanged;
                _xpHeaderStrip.LedgerToggleClicked -= OnXpToggleClicked;
                _xpOverlay.OverlayVisibilityChanged -= OnXpOverlayVisibilityChanged;
                _coordinator.RefreshRequested -= OnCoordinatorRefreshRequested;
            }
            base.Dispose(disposing);
        }

        private void OnXpToggleClicked(object? sender, EventArgs e) {
            if (_xpOverlay.Visible) {
                _xpOverlay.Dismiss();
            } else {
                _xpOverlay.ShowOverlay();
            }
        }

        private void OnXpOverlayVisibilityChanged(object? sender, EventArgs e) {
            _xpHeaderStrip.IsExpanded = _xpOverlay.Visible;
        }

        private void OnCoordinatorRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.CharacterState) {
                UpdateSplitLayout();
            }
        }

        private void UpdateSplitLayout() {
            bool isSkills = _coordinator.RightPaneMode == RightPaneMode.Skills;
            if (isSkills) {
                _detailsHost.Visible = false;
                _levelsAndSkillsControl.Dock = DockStyle.Fill;
            } else {
                _levelsAndSkillsControl.Dock = DockStyle.Left;
                _levelsAndSkillsControl.Width = LevelsAndSkillsControl.FrozenLevelColumnWidth + 2;
                _detailsHost.Visible = true;
            }
        }

        private void OnCoordinatorCharacterStateChanged(object? sender, EventArgs e) {
            CharacterStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
