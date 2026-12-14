using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static PlayMore35.Global.FormUtils;

namespace PlayMore35 {
    public partial class LevelDetailsDialog : Form {
        private ICharacterSession session;
        private readonly SubsystemUIRegistry uiRegistry;

        private int levelIndex;
        private List<Label> slotNames = new List<Label>();
        private List<ElementReceptorControl> featReceptors = new List<ElementReceptorControl>();
        private Dictionary<ProgressionSlotKey, Label> choiceLabels = new Dictionary<ProgressionSlotKey, Label>();
        private Dictionary<ProgressionSlotKey, Control> featChoices = new Dictionary<ProgressionSlotKey, Control>();

        private Control? activeReceptor;
        private ISubsystemElementPicker? activePicker;

        private class FeatSlotChoiceState {
            public ProgressionSlotKey FeatSlot;
            public string FeatName;
            public SubsystemElement FeatDef;
            public Control SingleChoiceControl;
            public string AutoSelectedClass;
            public ComboBox ClassComboBox;
            public WarningBadge WarningBadge;
            public ChoiceDescriptor WarningDescriptor;
            public Dictionary<string, Control> ChoiceControls = new Dictionary<string, Control>();
            public Dictionary<string, string> AutoResolvedChoices = new Dictionary<string, string>();
            public bool IsMultiChoice => FeatDef != null && FeatDef.Choices.Any();
        }

        public class ElementReceptorBinding : IEquatable<ElementReceptorBinding> {
            public ProgressionSlotKey FeatSlot { get; }
            public ChoiceDescriptor Descriptor { get; }

            public ElementReceptorBinding(ProgressionSlotKey featSlot, ChoiceDescriptor descriptor) {
                FeatSlot = featSlot ?? throw new ArgumentNullException(nameof(featSlot));
                Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            }

            public bool Equals(ElementReceptorBinding? other) {
                if (other is null) return false;
                if (ReferenceEquals(this, other)) return true;
                return Equals(FeatSlot, other.FeatSlot) &&
                       string.Equals(Descriptor?.Id, other.Descriptor?.Id, StringComparison.OrdinalIgnoreCase);
            }

            public override bool Equals(object? obj) {
                if (obj is ElementReceptorBinding other) {
                    return Equals(other);
                }
                return false;
            }

            public static bool operator ==(ElementReceptorBinding? left, ElementReceptorBinding? right) {
                if (ReferenceEquals(left, right)) return true;
                if (ReferenceEquals(left, null)) return false;
                return left.Equals(right);
            }

            public static bool operator !=(ElementReceptorBinding? left, ElementReceptorBinding? right) {
                return !(left == right);
            }

            public override int GetHashCode() => (FeatSlot != null ? FeatSlot.GetHashCode() : 0) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(Descriptor?.Id ?? "");

            public override string ToString() => $"{FeatSlot}:{Descriptor?.Id}";
        }

        private readonly Dictionary<ElementReceptorControl, ElementReceptorBinding> receptorBindings = new Dictionary<ElementReceptorControl, ElementReceptorBinding>();

        private Dictionary<ProgressionSlotKey, FeatSlotChoiceState> slotChoiceStates = new Dictionary<ProgressionSlotKey, FeatSlotChoiceState>();
        private Dictionary<ProgressionSlotKey, List<Control>> dynamicSlotControls = new Dictionary<ProgressionSlotKey, List<Control>>();
        private readonly List<Control> progressionControls = new List<Control>();
        private readonly List<(MultiElementReceptorControl Strip, SubsystemProgressionSlotDescriptor Descriptor, Func<int, SubsystemElement, IReadOnlyList<ValidationWarning>> WarningProvider)> progressionStrips =
            new List<(MultiElementReceptorControl, SubsystemProgressionSlotDescriptor, Func<int, SubsystemElement, IReadOnlyList<ValidationWarning>>)>();

        public LevelDetailsDialog(ICharacterSession session, SubsystemUIRegistry? uiRegistry = null) {
            InitializeComponent();
            Font = AppFonts.Default;
            this.session = session;
            this.uiRegistry = uiRegistry ?? SubsystemUIRegistry.CreateDefault();

            foreach (string className in session.Catalog.Classes.Keys.OrderBy(x => x)) {
                cboClass.Items.Add(className);
            }
        }

        public Panel PickerHost => pnlPickerHost;

        public void PrepareLevel(int levelIndex) {
            // this MUST come first, because the SelectedItem change below triggers the SelectedItemChanged event.
            this.levelIndex = levelIndex;

            Text = $"Level {levelIndex + 1}";
            cboClass.SelectedItem = session.Character.classLevels[levelIndex];
            PrepareFeats();
        }

        private void PrepareFeats() {
            CollapsePickerHost();
            ClearDynamicControls(this, featReceptors);
            ClearDynamicControls(this, slotNames);
            ClearDynamicControls(this, choiceLabels);
            ClearDynamicControls(this, featChoices);

            foreach (var list in dynamicSlotControls.Values) {
                foreach (var c in list) {
                    Controls.Remove(c);
                }
            }
            foreach (var c in progressionControls) {
                Controls.Remove(c);
                c.Dispose();
            }
            progressionControls.Clear();
            progressionStrips.Clear();
            receptorBindings.Clear();
            dynamicSlotControls.Clear();
            slotChoiceStates.Clear();

            SortedDictionary<int, List<ProgressionSlotKey>> featSlots = session.GetFeatSlots();
            if (featSlots.ContainsKey(levelIndex + 1)) {
                int featLeft = cboFeat1.Left;
                foreach (ProgressionSlotKey featSlot in featSlots[levelIndex + 1]) {
                    var featReceptor = new ElementReceptorControl {
                        Top = cboFeat1.Top,
                        Left = featLeft,
                        Width = cboFeat1.Width,
                        Tag = featSlot
                    };

                    string? featName = session.GetFeat(featSlot);
                    string lastFeat = featName ?? "";
                    if (!string.IsNullOrEmpty(featName)) {
                        if (session.Catalog.TryGetFeat(featName, out var featElem)) {
                            featReceptor.SelectedElement = featElem;
                        } else {
                            featReceptor.SelectedElement = new SubsystemElement { Name = featName, Type = "feat" };
                        }
                        PrepareFeatChoice(featName, featSlot, featLeft);
                    }

                    int capturedLeft = featLeft;
                    featReceptor.Activated += (s, e) => {
                        ActivateFeatReceptor(featReceptor, featSlot, capturedLeft, () => lastFeat, v => lastFeat = v);
                    };
                    featReceptor.ElementCleared += (s, e) => {
                        featReceptor.ClearWarning();
                        if (!string.IsNullOrEmpty(lastFeat)) {
                            lastFeat = "";
                            PrepareFeatChoice("", featSlot, capturedLeft, collapsePicker: false);
                        }
                        UpdateWarnings();
                    };
                    featReceptors.Add(featReceptor);
                    Controls.Add(featReceptor);

                    Label slotName = new Label {
                        Top = lblFeatSlot1.Top,
                        Left = featLeft,
                        Text = $"Feat: {FormUtils.FormatSlotDisplayName(featSlot)}"
                    };
                    slotNames.Add(slotName);
                    Controls.Add(slotName);

                    featLeft += cboFeat2.Left - cboFeat1.Left;
                }
            }

            PrepareSubsystemProgression();
            UpdateWarnings();
        }

        private void PrepareSubsystemProgression() {
            var descriptors = session.GetProgressionSlots(levelIndex);
            if (descriptors.Count == 0) return;

            int top = Math.Max(cboClass.Bottom, 110);
            foreach (var r in featReceptors) {
                if (r.Bottom > top) top = r.Bottom;
            }
            foreach (var list in dynamicSlotControls.Values) {
                foreach (var c in list) {
                    if (c.Bottom > top) top = c.Bottom;
                }
            }
            top += 12;
            int left = cboClass.Left;

            foreach (var desc in descriptors) {
                if (desc.SlotCount <= 0 && !desc.CanSwap) continue;

                var engine = session.GetSubsystem(desc.SubsystemId);
                int baseSlotCount = desc.SlotCount;
                bool hasSwappedOut = desc.CanSwap && !string.IsNullOrEmpty(desc.SwappedOutElement);
                ElementReceptorControl? swapOutReceptor = null;
                int stripLeft = left;
                int stripWidth = pnlPickerHost.Width;

                if (desc.CanSwap) {
                    var swapHeader = new Label {
                        Location = new Point(left, top),
                        AutoSize = true,
                        Text = "Swap out"
                    };
                    progressionControls.Add(swapHeader);
                    Controls.Add(swapHeader);

                    swapOutReceptor = new ElementReceptorControl {
                        Name = $"swapOut_{desc.SlotGroup}",
                        Location = new Point(left, top + swapHeader.Height + 4),
                        Width = 180
                    };
                    if (hasSwappedOut) {
                        swapOutReceptor.SelectedElement = engine?.GetElement(desc.SwappedOutElement)
                            ?? new SubsystemElement { Name = desc.SwappedOutElement, Type = desc.ElementType };
                    }
                    progressionControls.Add(swapOutReceptor);
                    Controls.Add(swapOutReceptor);

                    stripLeft = left + swapOutReceptor.Width + 12;
                    stripWidth = Math.Max(180, pnlPickerHost.Width - (swapOutReceptor.Width + 12));
                }

                var header = new Label {
                    Location = new Point(stripLeft, top),
                    AutoSize = true,
                    Text = desc.Label
                };
                progressionControls.Add(header);
                Controls.Add(header);
                top += header.Height + 4;

                var strip = new MultiElementReceptorControl {
                    Location = new Point(stripLeft, top),
                    Width = stripWidth,
                    SlotCount = hasSwappedOut ? baseSlotCount + 1 : baseSlotCount
                };

                for (int i = 0; i < baseSlotCount; i++) {
                    string elemName = i < desc.SelectedElements.Count ? desc.SelectedElements[i] : "";
                    if (!string.IsNullOrEmpty(elemName)) {
                        var elem = engine?.GetElement(elemName) ?? new SubsystemElement { Name = elemName, Type = desc.ElementType };
                        strip.SetSelectedElement(i, elem);
                    }
                }
                if (hasSwappedOut && !string.IsNullOrEmpty(desc.SwappedInElement)) {
                    var swapInElem = engine?.GetElement(desc.SwappedInElement)
                        ?? new SubsystemElement { Name = desc.SwappedInElement, Type = desc.ElementType };
                    strip.SetSelectedElement(baseSlotCount, swapInElem);
                }

                var choiceDesc = new ChoiceDescriptor(
                    id: desc.SlotGroup,
                    label: desc.Label,
                    domain: "SubsystemElements",
                    filter: desc.Filter,
                    slotGroup: desc.SlotGroup);

                Func<int, SubsystemElement, IReadOnlyList<ValidationWarning>> slotWarningProvider = (slotIdx, elem) => {
                    var progContext = new ProgressionChoiceContext(
                        ProgressionChoiceDomain.Subsystem,
                        elem.Name,
                        acquisitionLevel: levelIndex + 1,
                        targetSource: desc.Source,
                        descriptor: choiceDesc,
                        slot: desc.GrantKey,
                        slotIndex: slotIdx >= 0 ? (int?)slotIdx : null);
                    return session.ValidateProgressionChoice(progContext);
                };
                Func<SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider = (elem) => slotWarningProvider(strip.ActiveSlotIndex, elem);

                if (swapOutReceptor != null) {
                    var capturedSwapReceptor = swapOutReceptor;
                    capturedSwapReceptor.Activated += (s, e) => {
                        var candidates = session.GetSwapOutCandidates(levelIndex, desc.SubsystemId, desc.SlotGroup, desc.Source);
                        BeginReceptorSelection(
                            capturedSwapReceptor,
                            elementType: desc.ElementType,
                            filter: desc.Filter,
                            acquisitionLevel: levelIndex + 1,
                            warningProvider: _ => Array.Empty<ValidationWarning>(),
                            onDelivered: (oldElem) => {
                                if (oldElem != null && !string.IsNullOrEmpty(oldElem.Name)) {
                                    strip.SlotCount = baseSlotCount + 1;
                                    var bonusElem = strip.Slots[baseSlotCount].SelectedElement;
                                    if (bonusElem != null && !string.IsNullOrEmpty(bonusElem.Name)) {
                                        session.SetProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level, oldElem.Name, bonusElem.Name);
                                    }
                                } else {
                                    if (strip.SlotCount > baseSlotCount) {
                                        strip.SetSelectedElement(baseSlotCount, null);
                                    }
                                    strip.SlotCount = baseSlotCount;
                                    session.ClearProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level);
                                }
                            },
                            candidateElements: candidates);
                    };
                    capturedSwapReceptor.ElementCleared += (s, e) => {
                        if (strip.SlotCount > baseSlotCount) {
                            strip.SetSelectedElement(baseSlotCount, null);
                        }
                        strip.SlotCount = baseSlotCount;
                        session.ClearProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level);
                        UpdateWarnings();
                    };
                }

                WireMultiReceptor(
                    strip,
                    elementType: desc.ElementType,
                    filter: desc.Filter,
                    acquisitionLevel: levelIndex + 1,
                    warningProvider: warningProvider,
                    slotWarningProvider: slotWarningProvider,
                    onElementsDelivered: (elements) => {
                        for (int i = 0; i < baseSlotCount; i++) {
                            var elem = i < elements.Count ? elements[i] : null;
                            if (elem != null && !string.IsNullOrEmpty(elem.Name)) {
                                session.SetProgressionSlot(desc.SubsystemId, desc.SlotGroup, desc.GrantKey, i, elem.Name);
                            } else {
                                session.ClearProgressionSlot(desc.SubsystemId, desc.SlotGroup, desc.GrantKey, i);
                            }
                        }
                        if (desc.CanSwap && strip.SlotCount > baseSlotCount) {
                            var bonusElem = baseSlotCount < elements.Count ? elements[baseSlotCount] : null;
                            var oldElemName = swapOutReceptor?.SelectedElement?.Name ?? "";
                            if (bonusElem != null && !string.IsNullOrEmpty(bonusElem.Name) && !string.IsNullOrEmpty(oldElemName)) {
                                session.SetProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level, oldElemName, bonusElem.Name);
                            } else {
                                session.ClearProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level);
                            }
                        }
                    },
                    onSlotDelivered: (slotIndex, elem) => {
                        if (slotIndex < baseSlotCount) {
                            if (elem != null && !string.IsNullOrEmpty(elem.Name)) {
                                session.EjectLaterSubsystemChoices(desc.SubsystemId, elem.Name, levelIndex + 1);
                                session.SetProgressionSlot(desc.SubsystemId, desc.SlotGroup, desc.GrantKey, slotIndex, elem.Name);
                            } else {
                                session.ClearProgressionSlot(desc.SubsystemId, desc.SlotGroup, desc.GrantKey, slotIndex);
                            }
                        } else if (desc.CanSwap) {
                            var oldElemName = swapOutReceptor?.SelectedElement?.Name ?? "";
                            if (elem != null && !string.IsNullOrEmpty(elem.Name) && !string.IsNullOrEmpty(oldElemName)) {
                                session.EjectLaterSubsystemChoices(desc.SubsystemId, elem.Name, levelIndex + 1);
                                session.SetProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level, oldElemName, elem.Name);
                            } else {
                                session.ClearProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level);
                            }
                        }
                    });

                strip.SlotCleared += (s, slotIndex) => {
                    if (slotIndex < baseSlotCount) {
                        session.ClearProgressionSlot(desc.SubsystemId, desc.SlotGroup, desc.GrantKey, slotIndex);
                    } else if (desc.CanSwap) {
                        session.ClearProgressionSwap(desc.SubsystemId, desc.SlotGroup, desc.Source, desc.GrantKey.Level);
                    }
                };

                progressionControls.Add(strip);
                progressionStrips.Add((strip, desc, slotWarningProvider));
                Controls.Add(strip);
                int rowBottom = swapOutReceptor != null ? Math.Max(strip.Bottom, swapOutReceptor.Bottom) : strip.Bottom;
                top = rowBottom + 10;
            }
        }

        private static string FormatChoiceHeader(ChoiceDescriptor desc) {
            if (!string.IsNullOrWhiteSpace(desc?.Label)) {
                return desc.Label.StartsWith("Choose ", StringComparison.OrdinalIgnoreCase)
                    ? desc.Label
                    : $"Choose {desc.Label.ToLower()}";
            }
            return desc != null ? $"Choose {desc.Id}" : "";
        }

        private string ResolveTargetSource(FeatSlotChoiceState state, ChoiceDescriptor desc) {
            string target = null;
            if (desc != null && !string.IsNullOrEmpty(desc.DependsOn)) {
                if (state.ChoiceControls.TryGetValue(desc.DependsOn, out var parentCtrl)) {
                    target = parentCtrl.Text;
                } else if (state.AutoResolvedChoices.TryGetValue(desc.DependsOn, out var autoVal)) {
                    target = autoVal;
                }
            }
            if (string.IsNullOrWhiteSpace(target)) {
                target = state.ClassComboBox != null ? state.ClassComboBox.Text : state.AutoSelectedClass;
            }
            if (string.IsNullOrWhiteSpace(target)) {
                target = session.ResolveFeatTargetSource(state.FeatSlot);
            }
            return target;
        }

        private static string ExtractBracketedName(string formattedText) {
            if (string.IsNullOrWhiteSpace(formattedText)) return "";
            int closeBracket = formattedText.IndexOf("] ");
            if (formattedText.StartsWith("[") && closeBracket >= 0) {
                return formattedText.Substring(closeBracket + 2).Trim();
            }
            return formattedText.Trim();
        }

        private void PrepareFeatChoice(string featName, ProgressionSlotKey featSlot, int left, bool collapsePicker = true) {
            if (collapsePicker) {
                CollapsePickerHost();
            } else if (activeReceptor is ElementReceptorControl activeSingle &&
                       receptorBindings.TryGetValue(activeSingle, out var activeBinding) &&
                       activeBinding.FeatSlot.Equals(featSlot)) {
                CollapsePickerHost();
            }
            if (dynamicSlotControls.TryGetValue(featSlot, out var existingControls)) {
                foreach (var c in existingControls) {
                    if (c is ElementReceptorControl r) {
                        receptorBindings.Remove(r);
                    }
                    Controls.Remove(c);
                    c.Dispose();
                }
                dynamicSlotControls.Remove(featSlot);
                slotChoiceStates.Remove(featSlot);
            }
            if (choiceLabels.TryGetValue(featSlot, out var lbl)) {
                Controls.Remove(lbl);
                lbl.Dispose();
                choiceLabels.Remove(featSlot);
            }
            if (featChoices.TryGetValue(featSlot, out var ctrl)) {
                Controls.Remove(ctrl);
                ctrl.Dispose();
                featChoices.Remove(featSlot);
            }

            if (string.IsNullOrEmpty(featName)) {
                RepositionPickerHostIfVisible();
                UpdateWarnings();
                return;
            }

            if (!session.Catalog.TryGetFeat(featName, out var featDef)) {
                RepositionPickerHostIfVisible();
                UpdateWarnings();
                return;
            }
            if (featDef.Choices.Any()) {
                PrepareDeclarativeChoices(featDef, featSlot, left);
                return;
            }

            string choiceDescription = featDef.GetProperty<string>("choice", "");
            if (!choiceDescription.Any()) {
                RepositionPickerHostIfVisible();
                UpdateWarnings();
                return;
            }

            var slotControls = new List<Control>();
            var choiceState = new FeatSlotChoiceState {
                FeatSlot = featSlot,
                FeatName = featName
            };

            Label header = new Label {
                Top = lblFeatChoice.Top,
                Left = left,
                AutoSize = true,
                Text = $"Choose {choiceDescription}",
            };
            choiceLabels[featSlot] = header;
            slotControls.Add(header);
            Controls.Add(header);

            IEnumerable<string> choices = session.Catalog.ChoicesForKey(choiceDescription);
            Control choiceBox;
            if (choices.Any()) {
                choiceBox = new ComboBox {
                    Top = cboFeatChoice.Top,
                    Left = left,
                    Size = cboFeatChoice.Size,
                    Tag = featSlot,
                };
                foreach (string choice in choices) {
                    ((ComboBox)choiceBox).Items.Add(choice);
                }
            } else {
                choiceBox = new TextBox {
                    Top = cboFeatChoice.Top,
                    Left = left,
                    Size = cboFeatChoice.Size,
                    Tag = featSlot,
                };
            }
            string? savedChoice = session.GetFeatChoice(featSlot, "");
            if (!string.IsNullOrEmpty(savedChoice)) {
                choiceBox.Text = savedChoice;
            }
            slotControls.Add(choiceBox);
            Controls.Add(choiceBox);
            choiceState.SingleChoiceControl = choiceBox;
            featChoices[featSlot] = choiceBox;

            dynamicSlotControls[featSlot] = slotControls;
            slotChoiceStates[featSlot] = choiceState;
            RepositionPickerHostIfVisible();
            UpdateWarnings();
        }

        private void PrepareDeclarativeChoices(SubsystemElement featDef, ProgressionSlotKey featSlot, int left) {
            var slotControls = new List<Control>();
            var choiceState = new FeatSlotChoiceState {
                FeatSlot = featSlot,
                FeatName = featDef.Name,
                FeatDef = featDef
            };

            int slotLevel = session.GetFeatSlotLevel(featSlot);
            if (slotLevel <= 0) slotLevel = levelIndex + 1;

            int currentTop = lblFeatChoice.Top;

            foreach (var desc in featDef.Choices) {
                if (string.Equals(desc.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase)) {
                    var eligibleClasses = session.GetEligibleClassesAtLevel(slotLevel, desc.Filter);
                    if (eligibleClasses.Count >= 2) {
                        string headerText = FormatChoiceHeader(desc);
                        Label classHeader = new Label {
                            Top = currentTop,
                            Left = left,
                            AutoSize = true,
                            Text = headerText
                        };
                        slotControls.Add(classHeader);
                        Controls.Add(classHeader);

                        ComboBox classBox = new ComboBox {
                            Top = currentTop + (cboFeatChoice.Top - lblFeatChoice.Top),
                            Left = left,
                            Size = cboFeatChoice.Size,
                            Tag = new ElementReceptorBinding(featSlot, desc)
                        };
                        foreach (string eligibleClass in eligibleClasses.OrderBy(x => x)) {
                            classBox.Items.Add(eligibleClass);
                        }

                        string savedClass = session.GetFeatChoice(featSlot, desc.Id);
                        if (!string.IsNullOrWhiteSpace(savedClass) && classBox.Items.Contains(savedClass)) {
                            classBox.SelectedItem = savedClass;
                        } else {
                            classBox.SelectedIndex = 0;
                        }

                        classBox.SelectedValueChanged += (s, e) => UpdateWarnings();

                        slotControls.Add(classBox);
                        Controls.Add(classBox);
                        choiceState.ClassComboBox = classBox;
                        choiceState.ChoiceControls[desc.Id] = classBox;

                        currentTop = classBox.Bottom + 7;
                    } else if (eligibleClasses.Count == 1) {
                        choiceState.AutoSelectedClass = eligibleClasses[0];
                        choiceState.AutoResolvedChoices[desc.Id] = eligibleClasses[0];
                    } else {
                        string fallback = !string.IsNullOrEmpty(desc.Fallback) ? desc.Fallback : "Feats";
                        choiceState.AutoSelectedClass = fallback;
                        choiceState.AutoResolvedChoices[desc.Id] = fallback;
                    }
                } else if (string.Equals(desc.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                    string headerText = FormatChoiceHeader(desc);
                    Label header = new Label {
                        Top = currentTop,
                        Left = left,
                        AutoSize = true,
                        Text = headerText
                    };
                    slotControls.Add(header);
                    Controls.Add(header);

                    var receptorBinding = new ElementReceptorBinding(featSlot, desc);
                    var receptor = new ElementReceptorControl {
                        Top = currentTop + (cboFeatChoice.Top - lblFeatChoice.Top),
                        Left = left,
                        Width = cboFeatChoice.Width,
                        Tag = receptorBinding
                    };
                    receptorBindings[receptor] = receptorBinding;

                    string saved = session.GetFeatChoice(featSlot, desc.Id);
                    if (!string.IsNullOrWhiteSpace(saved)) {
                        var existingElem = session.Subsystems.Select(sub => sub.GetElement(saved)).FirstOrDefault(e => e != null);
                        if (existingElem != null) {
                            receptor.SelectedElement = existingElem;
                        } else {
                            receptor.SelectedElement = new SubsystemElement { Name = saved, Type = desc.Filter ?? desc.Id };
                        }
                    }

                    receptor.Activated += (s, e) => {
                        ActivateReceptor(receptor, desc, choiceState);
                    };

                    receptor.ElementCleared += (s, e) => {
                        choiceState.WarningBadge?.ClearWarning();
                        UpdateWarnings();
                    };

                    receptor.ElementDelivered += (elem) => {
                        string deliveredName = elem?.Name;
                        if (!string.IsNullOrWhiteSpace(deliveredName)) {
                            if (string.Equals(desc.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(desc.Domain, "martial_maneuvers", StringComparison.OrdinalIgnoreCase)) {
                                session.EjectLaterSubsystemChoices("martial_maneuvers", deliveredName!, slotLevel);
                            }
                            string target = ResolveTargetSource(choiceState, desc);
                            var progContext = new ProgressionChoiceContext(
                                ProgressionChoiceDomain.Feat,
                                deliveredName,
                                acquisitionLevel: slotLevel,
                                targetSource: target,
                                descriptor: desc,
                                slot: featSlot,
                                overlayAssignments: GetCurrentFeatAssignments()
                            );
                            var warnings = session.ValidateProgressionChoice(progContext);
                            if (warnings != null && warnings.Count > 0) {
                                receptor.SetWarnings(warnings);
                            } else {
                                receptor.ClearWarning();
                            }
                        } else {
                            receptor.ClearWarning();
                        }
                        UpdateWarnings();
                    };

                    slotControls.Add(receptor);
                    Controls.Add(receptor);
                    choiceState.ChoiceControls[desc.Id] = receptor;

                    currentTop = receptor.Bottom + 7;
                }
            }

            dynamicSlotControls[featSlot] = slotControls;
            slotChoiceStates[featSlot] = choiceState;
            RepositionPickerHostIfVisible();
            UpdateWarnings();
        }

        private void UpdateWarnings() {
            foreach (var state in slotChoiceStates.Values) {
                var desc = state.WarningDescriptor;
                if (desc == null && state.FeatDef != null) {
                    desc = state.FeatDef.Choices.FirstOrDefault(c => string.Equals(c.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase));
                }
                if (desc == null) {
                    state.WarningBadge?.ClearWarning();
                    continue;
                }

                string selectedValue = "";
                ElementReceptorControl receptor = null;
                if (state.ChoiceControls.TryGetValue(desc.Id, out var ctrl)) {
                    if (ctrl is ElementReceptorControl r) {
                        receptor = r;
                        selectedValue = r.SelectedElement?.Name ?? "";
                    } else if (ctrl is ComboBox cbo) {
                        selectedValue = ExtractBracketedName(cbo.Text);
                    } else {
                        selectedValue = ctrl.Text;
                    }
                }

                if (string.IsNullOrWhiteSpace(selectedValue)) {
                    state.WarningBadge?.ClearWarning();
                    receptor?.ClearWarning();
                    continue;
                }

                string target = ResolveTargetSource(state, desc);
                int slotLevel = session.GetFeatSlotLevel(state.FeatSlot);
                if (slotLevel <= 0) slotLevel = levelIndex + 1;

                var progContext = new ProgressionChoiceContext(
                    ProgressionChoiceDomain.Feat,
                    selectedValue,
                    acquisitionLevel: slotLevel,
                    targetSource: target,
                    descriptor: desc,
                    slot: state.FeatSlot,
                    overlayAssignments: GetCurrentFeatAssignments()
                );
                var warnings = session.ValidateProgressionChoice(progContext);
                if (warnings.Count > 0) {
                    state.WarningBadge?.SetWarnings(warnings);
                    receptor?.SetWarnings(warnings);
                } else {
                    state.WarningBadge?.ClearWarning();
                    receptor?.ClearWarning();
                }
            }

            foreach (var (strip, _, warningProvider) in progressionStrips) {
                for (int i = 0; i < strip.SlotCount; i++) {
                    var elem = strip.Slots[i].SelectedElement;
                    if (elem != null && !string.IsNullOrEmpty(elem.Name)) {
                        var warnings = warningProvider(i, elem);
                        if (warnings != null && warnings.Count > 0) {
                            strip.SetSlotWarnings(i, warnings);
                        } else {
                            strip.ClearSlotWarning(i);
                        }
                    } else {
                        strip.ClearSlotWarning(i);
                    }
                }
            }
        }

        public void SelectClass(object sender, EventArgs e) {
            string selected = cboClass.Text;
            if (!string.IsNullOrWhiteSpace(selected)) {
                session.Mutate(c => c.classLevels[levelIndex] = selected);
            }
            PrepareFeats();
        }

        public string GetClass() {
            return cboClass.Text;
        }

        public Dictionary<ProgressionSlotKey, string> GetFeats() {
            return featReceptors
                .Where(r => r.SelectedElement != null && !string.IsNullOrWhiteSpace(r.SelectedElement.Name))
                .ToDictionary(r => (ProgressionSlotKey)r.Tag, r => r.SelectedElement!.Name);
        }

        public List<FeatAssignment> GetCurrentFeatAssignments() {
            var assignments = new List<FeatAssignment>();
            foreach (var kvp in GetFeats()) {
                var slot = kvp.Key;
                var featName = kvp.Value;
                var choices = new Dictionary<string, string>();
                if (slotChoiceStates.TryGetValue(slot, out var state)) {
                    if (state.FeatDef != null && state.FeatDef.Choices.Any()) {
                        foreach (var desc in state.FeatDef.Choices) {
                            string val = "";
                            if (state.ChoiceControls.TryGetValue(desc.Id, out var ctrl)) {
                                if (ctrl is ElementReceptorControl r) {
                                    val = r.SelectedElement?.Name ?? "";
                                } else if (ctrl is ComboBox cbo) {
                                    if (string.Equals(desc.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                                        val = ExtractBracketedName(cbo.Text);
                                    } else {
                                        val = cbo.Text;
                                    }
                                } else {
                                    val = ctrl.Text;
                                }
                            } else if (state.AutoResolvedChoices.TryGetValue(desc.Id, out var autoVal)) {
                                val = autoVal;
                            }
                            if (!string.IsNullOrWhiteSpace(val)) {
                                choices[desc.Id] = val;
                            }
                        }
                    } else if (!state.IsMultiChoice) {
                        if (state.SingleChoiceControl != null && !string.IsNullOrWhiteSpace(state.SingleChoiceControl.Text)) {
                            choices[""] = state.SingleChoiceControl.Text;
                        }
                    }
                }
                assignments.Add(new FeatAssignment(slot, featName, choices));
            }
            return assignments;
        }

        public void SaveChanges() {
            session.Mutate(c => {
                string selectedClass = GetClass();
                if (!string.IsNullOrWhiteSpace(selectedClass)) {
                    c.classLevels[levelIndex] = selectedClass;
                }
                foreach (ElementReceptorControl featReceptor in featReceptors) {
                    var slot = (ProgressionSlotKey)featReceptor.Tag;
                    if (featReceptor.SelectedElement == null || string.IsNullOrWhiteSpace(featReceptor.SelectedElement.Name)) {
                        c.feats.RemoveAll(fa => fa.Slot.Equals(slot));
                    }
                }
                foreach (var assignment in GetCurrentFeatAssignments()) {
                    var existing = c.feats.FirstOrDefault(fa => fa.Slot.Equals(assignment.Slot));
                    if (existing != null) {
                        existing.Feat = assignment.Feat;
                        existing.Choices.Clear();
                        foreach (var kvp in assignment.Choices) {
                            existing.Choices[kvp.Key] = kvp.Value;
                        }
                    } else {
                        c.feats.Add(new FeatAssignment(assignment.Slot, assignment.Feat, assignment.Choices));
                    }
                }
            });
        }

        private void ActivateFeatReceptor(
            ElementReceptorControl receptor,
            ProgressionSlotKey featSlot,
            int left,
            Func<string> getLastFeat,
            Action<string> setLastFeat) {
            int slotLevel = session.GetFeatSlotLevel(featSlot);
            if (slotLevel <= 0) slotLevel = levelIndex + 1;

            Func<SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider = (elem) => {
                var progContext = new ProgressionChoiceContext(
                    ProgressionChoiceDomain.Feat,
                    elem.Name,
                    acquisitionLevel: slotLevel,
                    descriptor: null,
                    slot: featSlot,
                    overlayAssignments: GetCurrentFeatAssignments()
                );
                return session.ValidateProgressionChoice(progContext);
            };

            BeginReceptorSelection(
                receptor,
                elementType: "feats",
                filter: null,
                acquisitionLevel: slotLevel,
                warningProvider: warningProvider,
                onDelivered: (elem) => {
                    string currentFeat = elem?.Name ?? "";
                    if (!string.Equals(getLastFeat(), currentFeat, StringComparison.OrdinalIgnoreCase)) {
                        setLastFeat(currentFeat);
                        PrepareFeatChoice(currentFeat, featSlot, left, collapsePicker: false);
                    }
                });
        }

        private void ActivateReceptor(ElementReceptorControl receptor, ChoiceDescriptor desc, FeatSlotChoiceState state) {
            string elementType = desc.Filter ?? desc.Id;
            string targetSource = ResolveTargetSource(state, desc);
            int slotLevel = session.GetFeatSlotLevel(state.FeatSlot);
            if (slotLevel <= 0) slotLevel = levelIndex + 1;

            Func<SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider = (elem) => {
                var progContext = new ProgressionChoiceContext(
                    ProgressionChoiceDomain.Feat,
                    elem.Name,
                    acquisitionLevel: slotLevel,
                    targetSource: targetSource,
                    descriptor: desc,
                    slot: state.FeatSlot,
                    overlayAssignments: GetCurrentFeatAssignments()
                );
                return session.ValidateProgressionChoice(progContext);
            };

            BeginReceptorSelection(
                receptor,
                elementType: elementType,
                filter: desc.Filter,
                acquisitionLevel: slotLevel,
                warningProvider: warningProvider,
                onDelivered: null);
        }

        internal void WireMultiReceptor(
            MultiElementReceptorControl multiReceptor,
            string elementType,
            string? filter,
            int acquisitionLevel,
            Func<SubsystemElement, IReadOnlyList<ValidationWarning>>? warningProvider = null,
            Action<IReadOnlyList<SubsystemElement>>? onElementsDelivered = null,
            Action<int, SubsystemElement?>? onSlotDelivered = null,
            Func<int, SubsystemElement, IReadOnlyList<ValidationWarning>>? slotWarningProvider = null) {
            if (multiReceptor == null) throw new ArgumentNullException(nameof(multiReceptor));
            var resolvedWarningProvider = warningProvider ?? (_ => Array.Empty<ValidationWarning>());
            var resolvedSlotWarningProvider = slotWarningProvider ?? ((_, elem) => resolvedWarningProvider(elem));

            multiReceptor.SlotActivated += (s, slotIndex) => {
                BeginMultiReceptorSelection(
                    multiReceptor,
                    elementType,
                    filter,
                    acquisitionLevel,
                    resolvedSlotWarningProvider,
                    onElementsDelivered,
                    onSlotDelivered);
            };
            multiReceptor.SlotCleared += (s, slotIndex) => {
                onSlotDelivered?.Invoke(slotIndex, null);
                if (activeReceptor == multiReceptor) {
                    multiReceptor.ActiveSlotIndex = slotIndex;
                    if (activePicker != null) {
                        SyncStripToPicker(multiReceptor, activePicker);
                    }
                }
                UpdateWarnings();
            };
        }

        private static void SyncStripToPicker(MultiElementReceptorControl multiReceptor, ISubsystemElementPicker picker) {
            if (picker is ISyncableMultiSelectPicker syncable) {
                var remaining = multiReceptor.Slots
                    .Select(slot => slot.SelectedElement)
                    .Where(e => e != null)
                    .Cast<SubsystemElement>()
                    .ToList();
                syncable.SyncSelectedElements(remaining);
            }
        }

        private void BeginMultiReceptorSelection(
            MultiElementReceptorControl multiReceptor,
            string elementType,
            string? filter,
            int acquisitionLevel,
            Func<int, SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider,
            Action<IReadOnlyList<SubsystemElement>>? onElementsDelivered,
            Action<int, SubsystemElement?>? onSlotDelivered) {
            OpenPickerForReceptor(
                multiReceptor,
                elementType,
                filter,
                acquisitionLevel,
                elem => warningProvider(multiReceptor.ActiveSlotIndex, elem),
                picker => {
                    if (picker.SupportsMultiSelect) {
                        picker.ElementsDelivered += (elements) => {
                            multiReceptor.SetSelectedElements(elements);
                            for (int i = 0; i < multiReceptor.SlotCount; i++) {
                                ApplyMultiSlotWarnings(multiReceptor, i, multiReceptor.Slots[i].SelectedElement, warningProvider);
                            }
                            onElementsDelivered?.Invoke(elements);
                            UpdateWarnings();
                        };
                    } else {
                        if (picker is ISyncableMultiSelectPicker syncable) {
                            syncable.ElementDeselected += (deselectedElem) => {
                                int foundIdx = -1;
                                for (int i = 0; i < multiReceptor.SlotCount; i++) {
                                    var existing = multiReceptor.Slots[i].SelectedElement;
                                    if (existing != null &&
                                        (ReferenceEquals(existing, deselectedElem) ||
                                         string.Equals(existing.Name, deselectedElem.Name, StringComparison.OrdinalIgnoreCase))) {
                                        foundIdx = i;
                                        break;
                                    }
                                }
                                if (foundIdx >= 0) {
                                    multiReceptor.SetSelectedElement(foundIdx, null);
                                    ApplyMultiSlotWarnings(multiReceptor, foundIdx, null, warningProvider);
                                    onSlotDelivered?.Invoke(foundIdx, null);
                                    multiReceptor.ActiveSlotIndex = foundIdx;
                                    SyncStripToPicker(multiReceptor, picker);
                                    UpdateWarnings();
                                }
                            };
                        }

                        picker.ElementDelivered += (elem) => {
                            if (elem == null && picker is ISyncableMultiSelectPicker) {
                                return;
                            }
                            int targetIdx = multiReceptor.ActiveSlotIndex;
                            if (targetIdx >= 0 && targetIdx < multiReceptor.SlotCount) {
                                multiReceptor.SetSelectedElement(targetIdx, elem);
                                ApplyMultiSlotWarnings(multiReceptor, targetIdx, elem, warningProvider);
                                onSlotDelivered?.Invoke(targetIdx, elem);
                                if (elem != null) {
                                    multiReceptor.AdvanceActiveSlot();
                                }
                                SyncStripToPicker(multiReceptor, picker);
                            }
                            UpdateWarnings();
                        };
                    }
                });
        }

        private static void ApplyMultiSlotWarnings(
            MultiElementReceptorControl multiReceptor,
            int slotIndex,
            SubsystemElement? elem,
            Func<int, SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider) {
            if (elem != null) {
                var warnings = warningProvider(slotIndex, elem);
                if (warnings != null && warnings.Count > 0) {
                    multiReceptor.SetSlotWarnings(slotIndex, warnings);
                } else {
                    multiReceptor.ClearSlotWarning(slotIndex);
                }
            } else {
                multiReceptor.ClearSlotWarning(slotIndex);
            }
        }

        private void BeginReceptorSelection(
            ElementReceptorControl receptor,
            string elementType,
            string? filter,
            int acquisitionLevel,
            Func<SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider,
            Action<SubsystemElement?>? onDelivered,
            IReadOnlyList<SubsystemElement>? candidateElements = null) {
            OpenPickerForReceptor(
                receptor,
                elementType,
                filter,
                acquisitionLevel,
                warningProvider,
                picker => {
                    picker.ElementDelivered += (elem) => {
                        receptor.SelectedElement = elem;
                        onDelivered?.Invoke(elem);
                        if (elem != null) {
                            var warnings = warningProvider(elem);
                            if (warnings != null && warnings.Count > 0) {
                                receptor.SetWarnings(warnings);
                            } else {
                                receptor.ClearWarning();
                            }
                        } else {
                            receptor.ClearWarning();
                        }
                        UpdateWarnings();
                    };
                },
                candidateElements);
        }

        private void OpenPickerForReceptor(
            Control receptorControl,
            string elementType,
            string? filter,
            int acquisitionLevel,
            Func<SubsystemElement, IReadOnlyList<ValidationWarning>> warningProvider,
            Action<ISubsystemElementPicker> wirePickerDelivery,
            IReadOnlyList<SubsystemElement>? candidateElements = null) {
            if (activeReceptor == receptorControl && activePicker != null) {
                return;
            }

            DeactivateActiveReceptor();

            activeReceptor = receptorControl;
            if (activeReceptor is ElementReceptorControl single) {
                single.IsActiveSelecting = true;
            }

            DisposeActivePicker();

            var provider = uiRegistry.GetByElementType(elementType);
            var context = new ElementPickerContext {
                ElementType = elementType,
                Filter = filter,
                AcquisitionLevel = acquisitionLevel,
                CandidateElements = candidateElements,
                InitialSelections = receptorControl is MultiElementReceptorControl multi
                    ? multi.Slots.Select(s => s.SelectedElement).Where(e => e != null).Cast<SubsystemElement>().ToList()
                    : null,
                WarningProvider = warningProvider
            };

            activePicker = provider.CreateElementPicker(session, context);
            wirePickerDelivery(activePicker);

            ExpandPickerHost(activePicker);
        }

        private void DeactivateActiveReceptor() {
            if (activeReceptor is ElementReceptorControl single) {
                single.IsActiveSelecting = false;
            } else if (activeReceptor is MultiElementReceptorControl multi) {
                multi.IsActiveSelecting = false;
            }
            activeReceptor = null;
        }

        private int CalculatePickerHostTop() {
            int bottomMost = 120;
            foreach (var r in featReceptors) {
                if (r.Bottom > bottomMost) {
                    bottomMost = r.Bottom;
                }
            }
            foreach (var list in dynamicSlotControls.Values) {
                foreach (var c in list) {
                    if (c.Bottom > bottomMost) {
                        bottomMost = c.Bottom;
                    }
                }
            }
            foreach (var multi in Controls.OfType<MultiElementReceptorControl>()) {
                if (multi.Bottom > bottomMost) {
                    bottomMost = multi.Bottom;
                }
            }
            return bottomMost + 10;
        }

        private void RepositionPickerHostIfVisible() {
            if (pnlPickerHost != null && (pnlPickerHost.Visible || pnlPickerHost.Height > 0)) {
                pnlPickerHost.Top = CalculatePickerHostTop();
            }
        }

        private void ExpandPickerHost(ISubsystemElementPicker picker) {
            pnlPickerHost.SuspendLayout();
            pnlPickerHost.Controls.Clear();
            picker.Control.Dock = DockStyle.Fill;
            pnlPickerHost.Controls.Add(picker.Control);

            pnlPickerHost.Top = CalculatePickerHostTop();
            pnlPickerHost.Size = picker.PreferredPickerSize;
            pnlPickerHost.Visible = true;
            pnlPickerHost.ResumeLayout(true);
        }

        private void CollapsePickerHost() {
            DeactivateActiveReceptor();

            DisposeActivePicker();

            if (pnlPickerHost != null) {
                pnlPickerHost.Controls.Clear();
                pnlPickerHost.Visible = false;
                pnlPickerHost.Height = 0;
            }
        }

        private void DisposeActivePicker() {
            if (activePicker != null) {
                try {
                    activePicker.Dispose();
                } catch {
                }
                activePicker = null;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e) {
            CollapsePickerHost();
            base.OnFormClosing(e);
        }
    }
}
