using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI.Subsystems.PactMagic {
    public class PactMagicTabPage : TabPage, ISubsystemTab {
        private readonly ISubsystemUIHost _host;
        private readonly Panel _leftColumn;
        private readonly Panel _detailsPanel;
        private readonly Panel _pactMagicPanel;
        private readonly EffectListView _pactMagicEffects;
        private readonly Panel _pickerHost;
        private readonly PactMagicElementPicker _picker;
        private readonly ElementDetailsDisplayDefinition _detailsDisplay;

        private readonly Label _lblEmptyPrompt;
        private readonly Panel _pnlDetailsContent;
        private readonly Label _lblDetailsTitle;
        private readonly Label _lblDetailsSign;
        private readonly Label _lblDetailsInfluence;
        private readonly Label _lblDetailsAbilities;

        public string DetailsTitleText => _lblDetailsTitle.Text;
        public string DetailsSignText => _lblDetailsSign.Text;
        public string DetailsInfluenceText => _lblDetailsInfluence.Text;
        public string DetailsAbilitiesText => _lblDetailsAbilities.Text;
        public Panel PactMagicEffectsPanel => _pactMagicPanel;
        public EffectListView PactMagicEffectsView => _pactMagicEffects;

        public PactMagicTabPage(ISubsystemUIHost host)
            : this(host, new PactMagicElementPicker(host.Session, new ElementPickerContext {
                ElementType = "vestige",
                WarningProvider = elem => host.Session.ValidateProgressionChoice(
                    new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, elem.Name, targetSource: host.Session.GetSubsystemActiveSources("pact_magic").FirstOrDefault()))
            })) {
        }

        public PactMagicTabPage(ISubsystemUIHost host, PactMagicElementPicker picker) {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _picker = picker ?? throw new ArgumentNullException(nameof(picker));
            _detailsDisplay = (_host.Session.Catalog != null && _host.Session.Catalog.TryGetSubsystem("pact_magic", out var subDef)
                ? subDef.DetailsDisplay
                : _host.Session.GetSubsystem("pact_magic")?.Definition?.DetailsDisplay) ?? ElementDetailsDisplayDefinition.Default;

            Text = "Vestiges";
            Font = AppFonts.Default;
            BackColor = SystemColors.Control;
            Size = new Size(1281, 623);

            _leftColumn = new Panel {
                Dock = DockStyle.Left,
                Width = 360,
                BackColor = Color.White,
                Padding = Padding.Empty,
                BorderStyle = BorderStyle.FixedSingle
            };

            _detailsPanel = new Panel {
                Name = "pnlVestigeDetails",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(12),
                AutoScroll = true
            };
            _detailsPanel.Resize += (s, e) => UpdateDetailsLabelsWidth();

            _lblEmptyPrompt = new Label {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = AppFonts.Scala(9.5f, FontStyle.Italic),
                ForeColor = Color.FromArgb(120, 120, 120),
                Text = "Select a vestige to view sign, influence, and granted abilities.",
                Visible = true
            };

            _pnlDetailsContent = new Panel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Visible = false
            };

            _lblDetailsTitle = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 69, 120),
                Padding = new Padding(0, 0, 0, 8)
            };

            _lblDetailsSign = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(68, 68, 68),
                Padding = new Padding(0, 0, 0, 8)
            };

            _lblDetailsInfluence = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(68, 68, 68),
                Padding = new Padding(0, 0, 0, 8)
            };

            _lblDetailsAbilities = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(51, 51, 51)
            };

            _pnlDetailsContent.Controls.Add(_lblDetailsAbilities);
            _pnlDetailsContent.Controls.Add(_lblDetailsInfluence);
            _pnlDetailsContent.Controls.Add(_lblDetailsSign);
            _pnlDetailsContent.Controls.Add(_lblDetailsTitle);

            _detailsPanel.Controls.Add(_lblEmptyPrompt);
            _detailsPanel.Controls.Add(_pnlDetailsContent);

            _pactMagicEffects = new EffectListView(
                PACT_MAGIC,
                _host.Session,
                () => {
                    _host.RequestRecalculate();
                    _host.RequestEffectsRefresh();
                    RefreshPactMagicEffects();
                },
                EffectListView.DisplayMode.MultiLine
            );

            _pactMagicPanel = new Panel {
                Name = "pnlPactMagicEffects",
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = BuildTabPalette.BgCanvas,
                Padding = new Padding(12, 8, 12, 10),
                Visible = false
            };
            _pactMagicPanel.Paint += (s, e) => {
                using var pen = new Pen(BuildTabPalette.RuleStrong, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _pactMagicPanel.Width, 0);
            };
            var pactMagicSection = new CharacterSectionControl(PACT_MAGIC, _pactMagicEffects);
            _pactMagicPanel.Controls.Add(pactMagicSection);

            _leftColumn.Controls.Add(_detailsPanel);
            _leftColumn.Controls.Add(_pactMagicPanel);

            _pickerHost = new Panel {
                Dock = DockStyle.Fill,
                Padding = new Padding(6)
            };

            _picker.VestigeSelected += OnVestigeSelected;
            _picker.VestigeBindRequested += OnVestigeBindRequested;
            _picker.VestigeUnbindRequested += OnVestigeUnbindRequested;
            _pickerHost.Controls.Add(_picker);

            Controls.Add(_pickerHost);
            Controls.Add(_leftColumn);

            Enter += (s, e) => RefreshTab();

            RefreshTab();
        }

        public void RefreshTab() {
            _picker.RefreshMaxVestigeLevel();
            _picker.RefreshBindingState();
            RefreshPactMagicEffects();

            if (_picker.ViewModel.SelectedCard != null) {
                ShowVestigeDetails(_picker.ViewModel.SelectedCard);
            } else {
                _pnlDetailsContent.Visible = false;
                _lblEmptyPrompt.Visible = true;
            }
        }

        private void RefreshPactMagicEffects() {
            _pactMagicEffects.Update(_host.Session.GetTextEffects());
            _pactMagicPanel.Visible = _pactMagicEffects.HasContent;
        }

        private void OnVestigeSelected(SubsystemElement? vestige) {
            if (vestige != null) {
                ShowVestigeDetails(vestige);
            } else {
                _pnlDetailsContent.Visible = false;
                _lblEmptyPrompt.Visible = true;
            }
        }

        public void ShowVestigeDetails(SubsystemElement vestige) {
            if (vestige == null) {
                _pnlDetailsContent.Visible = false;
                _lblEmptyPrompt.Visible = true;
                return;
            }

            var model = ElementDetailsModel.FromElement(vestige, _detailsDisplay);
            _lblEmptyPrompt.Visible = false;
            _pnlDetailsContent.Visible = true;

            UpdateDetailsLabelsWidth();
            _lblDetailsTitle.Text = !string.IsNullOrEmpty(model.Subtitle)
                ? $"{model.Title} ({model.Subtitle})"
                : model.Title;

            var detailLabels = new[] { _lblDetailsSign, _lblDetailsInfluence, _lblDetailsAbilities };
            for (int i = 0; i < detailLabels.Length; i++) {
                if (i < model.MetadataLines.Count && !string.IsNullOrWhiteSpace(model.MetadataLines[i].Value)) {
                    var line = model.MetadataLines[i];
                    detailLabels[i].Text = $"{line.Label}:\n{line.Value}";
                    detailLabels[i].Visible = true;
                } else {
                    detailLabels[i].Text = "";
                    detailLabels[i].Visible = false;
                }
            }
        }

        public void ShowVestigeDetails(VestigeCardViewModel card) {
            if (card == null) {
                _pnlDetailsContent.Visible = false;
                _lblEmptyPrompt.Visible = true;
                return;
            }
            ShowVestigeDetails(card.Vestige);
        }

        private void UpdateDetailsLabelsWidth() {
            int targetWidth = Math.Max(200, _detailsPanel.ClientSize.Width - _detailsPanel.Padding.Horizontal - 8);
            _lblDetailsTitle.MaximumSize = new Size(targetWidth, 0);
            _lblDetailsSign.MaximumSize = new Size(targetWidth, 0);
            _lblDetailsInfluence.MaximumSize = new Size(targetWidth, 0);
            _lblDetailsAbilities.MaximumSize = new Size(targetWidth, 0);
        }

        private void OnVestigeBindRequested(SubsystemElement vestige, string pactState) {
            var session = _host.Session;

            int capacity = session.GetSubsystemSlotCapacity("pact_magic", "vestiges");
            if (capacity <= 0) {
                capacity = session.GetStatistic("number of vestiges")?.Value ?? 0;
            }

            // Find first available slot index
            int targetSlotIndex = -1;
            for (int i = 0; i < capacity; i++) {
                var slot = session.GetSubsystemSlot("pact_magic", "vestiges", i);
                if (slot == null || string.IsNullOrEmpty(slot.Element) || slot.State == "empty") {
                    targetSlotIndex = i;
                    break;
                }
            }

            if (targetSlotIndex < 0) {
                // At capacity, cannot bind
                return;
            }

            string verb = string.Equals(pactState, "poor_pact", StringComparison.OrdinalIgnoreCase) ? "bind_poor_pact" : "bind_good_pact";

            session.PerformAction(new SheetAction {
                Name = $"Bind {vestige.Name} slot {targetSlotIndex}",
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = targetSlotIndex,
                Element = vestige.Name,
                Verb = verb,
                Source = session.GetSubsystemActiveSources("pact_magic").FirstOrDefault()
            });

            _host.RequestRecalculate();
            _host.RequestEffectsRefresh();
            _host.RequestTimelineRefresh();

            _picker.RefreshMaxVestigeLevel();
            _picker.RefreshBindingState();
            _picker.SelectVestige(vestige.Name);
            RefreshPactMagicEffects();
        }

        private void OnVestigeUnbindRequested(SubsystemElement vestige) {
            var session = _host.Session;
            var slots = session.GetSubsystemSlots("pact_magic", "vestiges");

            int targetIndex = -1;
            for (int i = 0; i < slots.Count; i++) {
                if (string.Equals(slots[i].Element, vestige.Name, StringComparison.OrdinalIgnoreCase) && slots[i].State != "empty") {
                    targetIndex = i;
                    break;
                }
            }

            if (targetIndex < 0) return;

            session.PerformAction(new SheetAction {
                Name = $"Unbind {vestige.Name} slot {targetIndex}",
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = targetIndex,
                Verb = "unbind"
            });

            _host.RequestRecalculate();
            _host.RequestEffectsRefresh();
            _host.RequestTimelineRefresh();

            _picker.RefreshMaxVestigeLevel();
            _picker.RefreshBindingState();
            RefreshPactMagicEffects();
        }
    }
}
