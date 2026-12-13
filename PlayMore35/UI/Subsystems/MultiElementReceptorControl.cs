using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    /// <summary>
    /// Reusable strip of N <see cref="ElementReceptorControl"/> slots with single active-slot tracking,
    /// per-slot inline clearing, and advisory warning badges.
    /// </summary>
    public class MultiElementReceptorControl : UserControl {
        private readonly FlowLayoutPanel _flowPanel;
        private readonly List<ElementReceptorControl> _slots = new List<ElementReceptorControl>();
        private int _activeSlotIndex = -1;
        private int _slotWidth = 180;

        public event EventHandler<int>? SlotActivated;
        public event EventHandler<int>? SlotCleared;

        public MultiElementReceptorControl() {
            _flowPanel = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            Controls.Add(_flowPanel);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
            Width = 560;
        }

        public IReadOnlyList<ElementReceptorControl> Slots => _slots.AsReadOnly();

        public int SlotWidth {
            get => _slotWidth;
            set {
                if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value));
                if (_slotWidth == value) return;
                _slotWidth = value;
                foreach (var slot in _slots) {
                    slot.Width = _slotWidth;
                }
            }
        }

        public int SlotCount {
            get => _slots.Count;
            set {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                if (_slots.Count == value) return;

                _flowPanel.SuspendLayout();
                try {
                    while (_slots.Count < value) {
                        var slot = CreateSlotControl();
                        _slots.Add(slot);
                        _flowPanel.Controls.Add(slot);
                    }

                    while (_slots.Count > value) {
                        int lastIndex = _slots.Count - 1;
                        var removed = _slots[lastIndex];
                        _slots.RemoveAt(lastIndex);
                        _flowPanel.Controls.Remove(removed);
                        removed.Dispose();
                    }

                    if (_activeSlotIndex >= _slots.Count) {
                        _activeSlotIndex = -1;
                    }
                    SyncActiveStates();
                } finally {
                    _flowPanel.ResumeLayout(true);
                }
            }
        }

        public int ActiveSlotIndex {
            get => _activeSlotIndex;
            set {
                if (value < -1 || value >= _slots.Count) {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }
                if (_activeSlotIndex == value) return;
                _activeSlotIndex = value;
                SyncActiveStates();
            }
        }

        public bool IsActiveSelecting {
            get => _activeSlotIndex >= 0;
            set {
                if (value) {
                    if (_activeSlotIndex < 0 && _slots.Count > 0) {
                        ActiveSlotIndex = 0;
                    }
                } else {
                    ActiveSlotIndex = -1;
                }
            }
        }

        public IReadOnlyList<SubsystemElement?> SelectedElements =>
            _slots.Select(s => s.SelectedElement).ToList().AsReadOnly();

        public void SetSelectedElement(int slotIndex, SubsystemElement? element) {
            ValidateSlotIndex(slotIndex);
            _slots[slotIndex].SelectedElement = element;
        }

        public void SetSelectedElements(IEnumerable<SubsystemElement?>? elements) {
            var list = elements != null ? elements.ToList() : new List<SubsystemElement?>();
            for (int i = 0; i < _slots.Count; i++) {
                _slots[i].SelectedElement = i < list.Count ? list[i] : null;
            }
        }

        public void SetSlotWarnings(int slotIndex, IEnumerable<ValidationWarning>? warnings) {
            ValidateSlotIndex(slotIndex);
            _slots[slotIndex].SetWarnings(warnings);
        }

        public void ClearSlotWarning(int slotIndex) {
            ValidateSlotIndex(slotIndex);
            _slots[slotIndex].ClearWarning();
        }

        public void ClearAllWarnings() {
            foreach (var slot in _slots) {
                slot.ClearWarning();
            }
        }

        public void PerformSlotClick(int slotIndex) {
            ValidateSlotIndex(slotIndex);
            _slots[slotIndex].PerformClick();
        }

        public void PerformSlotClear(int slotIndex) {
            ValidateSlotIndex(slotIndex);
            _slots[slotIndex].PerformClear();
        }

        private ElementReceptorControl CreateSlotControl() {
            var slot = new ElementReceptorControl {
                Width = _slotWidth,
                Margin = new Padding(0, 0, 6, 4)
            };

            slot.Activated += (s, e) => {
                int index = _slots.IndexOf(slot);
                if (index >= 0) {
                    ActiveSlotIndex = index;
                    SlotActivated?.Invoke(this, index);
                }
            };

            slot.ElementCleared += (s, e) => {
                int index = _slots.IndexOf(slot);
                if (index >= 0) {
                    slot.ClearWarning();
                    SlotCleared?.Invoke(this, index);
                }
            };

            return slot;
        }

        private void SyncActiveStates() {
            for (int i = 0; i < _slots.Count; i++) {
                _slots[i].IsActiveSelecting = (i == _activeSlotIndex);
            }
        }

        private void ValidateSlotIndex(int slotIndex) {
            if (slotIndex < 0 || slotIndex >= _slots.Count) {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }
        }
    }
}
