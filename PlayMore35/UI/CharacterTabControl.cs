using System;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class CharacterTabControl : UserControl {
        private readonly CharacterTabCoordinator _coordinator;
        private readonly CharacterHeaderControl _headerControl;
        private readonly Panel _mainSplitHost;
        private readonly XpOverlayControl _xpOverlay;

        public event EventHandler? CharacterStateChanged;

        public CharacterTabCoordinator Coordinator => _coordinator;
        public CharacterHeaderControl HeaderControl => _headerControl;
        public Panel MainSplitHost => _mainSplitHost;
        public XpOverlayControl XpOverlay => _xpOverlay;

        public CharacterTabControl() {
            SuspendLayout();

            Font = AppFonts.Default;
            Dock = DockStyle.Fill;

            _coordinator = new CharacterTabCoordinator();
            _coordinator.CharacterStateChanged += OnCoordinatorCharacterStateChanged;

            _headerControl = new CharacterHeaderControl {
                Dock = DockStyle.Top
            };
            _headerControl.BindCoordinator(_coordinator);
            _headerControl.XpPillClicked += OnXpPillClicked;

            _mainSplitHost = new Panel {
                Name = "pnlMainSplitHost",
                Dock = DockStyle.Fill
            };

            _xpOverlay = new XpOverlayControl {
                Location = new Point(8, 6),
                Visible = false
            };
            _xpOverlay.BindCoordinator(_coordinator);
            _xpOverlay.SetToggleExclusionControl(_headerControl.XpPillControl);
            _mainSplitHost.Controls.Add(_xpOverlay);

            // Add Fill host first so Top-docked header stays above it in WinForms Z-order.
            Controls.Add(_mainSplitHost);
            Controls.Add(_headerControl);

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
                _coordinator.CharacterStateChanged -= OnCoordinatorCharacterStateChanged;
                _headerControl.XpPillClicked -= OnXpPillClicked;
            }
            base.Dispose(disposing);
        }

        private void OnXpPillClicked(object? sender, EventArgs e) {
            if (_xpOverlay.Visible) {
                _xpOverlay.Dismiss();
            } else {
                _xpOverlay.ShowOverlay();
            }
        }

        private void OnCoordinatorCharacterStateChanged(object? sender, EventArgs e) {
            CharacterStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
