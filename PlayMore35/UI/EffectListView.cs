using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Composable view of controllable parameters, toggle checkboxes, and bulleted text effects
    /// for a single effect category, with hover tooltips, SheetAction context menus, and exhausted-use dimming.
    /// </summary>
    public class EffectListView : UserControl, ISectionContent {
        public enum DisplayMode {
            MultiLine,
            SingleLine
        }

        private readonly string _category;
        private readonly ICharacterSession _session;
        private readonly Action? _refreshEffects;
        private readonly DisplayMode _displayMode;
        private readonly HashSet<string> _excludedParameters;
        private readonly HashSet<string> _excludedToggles;

        private readonly Dictionary<string, ParameterStepper> _standaloneSteppers = new();
        private readonly Dictionary<string, ToggleRow> _toggleRows = new();
        private readonly Dictionary<string, ChoiceRow> _choiceRows = new();
        private readonly Dictionary<string, EffectRow> _effectRows = new();
        private Label? _singleLineLabel;
        private bool _suppressChoiceEvents;

        public event EventHandler? HasContentChanged;

        public string Category => _category;
        public bool HasContent { get; private set; }

        public EffectListView(
            string category,
            ICharacterSession session,
            Action? refreshEffects,
            DisplayMode displayMode = DisplayMode.MultiLine,
            IEnumerable<string>? excludedParameters = null,
            IEnumerable<string>? excludedToggles = null
        ) {
            _category = category ?? "";
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _refreshEffects = refreshEffects;
            _displayMode = displayMode;
            _excludedParameters = excludedParameters != null
                ? new HashSet<string>(excludedParameters, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            _excludedToggles = excludedToggles != null
                ? new HashSet<string>(excludedToggles, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
            ResumeLayout(performLayout: false);
        }

        public void Update(Dictionary<string, List<Text>> textEffects) {
            List<Text> effects = textEffects != null && textEffects.TryGetValue(_category, out var found)
                ? found
                : new List<Text>();

            SuspendLayout();
            try {
                bool any = false;
                var parameterValues = _session.GetControllableParameters()
                    .GroupBy(p => p.Name)
                    .ToDictionary(g => g.Key, g => g.First().Value);

                any |= UpdateStandaloneParameters();
                any |= UpdateToggles(parameterValues);
                any |= UpdateRuntimeChoices();
                any |= UpdateTextEffects(effects, parameterValues);

                HasContent = any;
                Visible = any;
                HasContentChanged?.Invoke(this, EventArgs.Empty);
            } finally {
                ResumeLayout(performLayout: true);
            }
        }

        private bool UpdateStandaloneParameters() {
            bool any = false;
            var inactive = new HashSet<string>(_standaloneSteppers.Keys);

            foreach (var parameter in _session.GetControllableParameters()) {
                if (parameter.Category != _category || _excludedParameters.Contains(parameter.Name)) {
                    continue;
                }

                string paramName = parameter.Name;
                if (_standaloneSteppers.TryGetValue(paramName, out var stepper)) {
                    inactive.Remove(paramName);
                    stepper.Visible = true;
                } else {
                    stepper = new ParameterStepper(paramName, _session, _refreshEffects) {
                        Name = $"stepperParam_{paramName}",
                        Dock = DockStyle.Top
                    };
                    _standaloneSteppers[paramName] = stepper;
                    AddRowBottomFirst(stepper);
                }

                stepper.Value = parameter.Value;
                stepper.SetTooltip(parameter.Description);
                any = true;
            }

            foreach (string name in inactive) {
                var stepper = _standaloneSteppers[name];
                stepper.Visible = false;
                stepper.Value = 0;
            }

            return any;
        }

        private bool UpdateToggles(Dictionary<string, int> parameterValues) {
            bool any = false;
            var inactive = new HashSet<string>(_toggleRows.Keys);

            foreach (var flag in _session.GetControllableFlags()) {
                if (flag.Category != _category || !flag.IsVisible || _excludedToggles.Contains(flag.Name)) {
                    continue;
                }

                string toggleName = flag.Name;
                string usedName = $"{toggleName} used";
                if (_toggleRows.TryGetValue(toggleName, out var row)) {
                    inactive.Remove(toggleName);
                    row.Container.Visible = true;
                } else {
                    row = CreateToggleRow(toggleName, usedName, flag);
                    _toggleRows[toggleName] = row;
                    AddRowBottomFirst(row.Container);
                }

                row.FlagBox.Checked = flag.IsActive;
                FormUtils.ToolTipTextLabel(row.FlagBox, flag.Description);
                UpdateFlagContextMenu(row.FlagBox, flag, usedName);

                if (flag.HasResource && row.UsesLabel != null) {
                    row.UsesLabel.Text = flag.ResourceDescription;
                    row.UsesLabel.Visible = true;

                    if (!flag.IsAtWill && row.UsedStepper != null) {
                        row.UsedStepper.Visible = true;
                        FormUtils.ToolTipTextLabel(row.UsesLabel, string.Join("\n", flag.UsesExplanation));
                    } else if (row.UsedStepper != null) {
                        row.UsedStepper.Visible = false;
                    }
                } else {
                    if (row.UsesLabel != null) row.UsesLabel.Visible = false;
                    if (row.UsedStepper != null) row.UsedStepper.Visible = false;
                }

                bool hasUsesRemaining = true;
                if (flag.HasResource && !flag.IsAtWill && row.UsedStepper != null && parameterValues.TryGetValue(usedName, out int used)) {
                    row.UsedStepper.Value = used;
                    hasUsesRemaining = used < flag.MaxUses;
                }

                ApplyRowActionVisualState(
                    row.Container,
                    row.FlagBox,
                    row.UsesLabel,
                    row.UsedStepper,
                    flag.HasResource ? flag.ActionType : null,
                    hasUsesRemaining
                );

                any = true;
            }

            foreach (string name in inactive) {
                var row = _toggleRows[name];
                row.Container.Visible = false;
                row.FlagBox.Checked = false;
            }

            return any;
        }

        private bool UpdateRuntimeChoices() {
            const string NoneOption = "(None)";
            bool any = false;
            var inactive = new HashSet<string>(_choiceRows.Keys);

            foreach (var choice in _session.GetControllableChoices()) {
                if (choice.Category != _category || !choice.IsVisible || choice.Count <= 0) {
                    continue;
                }

                string choiceName = choice.Name;
                if (_choiceRows.TryGetValue(choiceName, out var row)) {
                    inactive.Remove(choiceName);
                    row.Container.Visible = true;
                } else {
                    row = CreateChoiceRow(choiceName);
                    _choiceRows[choiceName] = row;
                    AddRowBottomFirst(row.Container);
                }

                row.HeaderLabel.Text = choiceName;
                FormUtils.ToolTipTextLabel(row.HeaderLabel, choice.Description);

                _suppressChoiceEvents = true;
                try {
                    while (row.Dropdowns.Count < choice.Count) {
                        int slotIndex = row.Dropdowns.Count;
                        var combo = new ComboBox {
                            Name = $"cmbChoice_{choiceName}_{slotIndex}",
                            DropDownStyle = ComboBoxStyle.DropDownList,
                            Dock = DockStyle.Top,
                            Font = AppFonts.Default,
                            Margin = new Padding(0, 2, 0, 2)
                        };
                        combo.SelectedIndexChanged += (s, e) => {
                            if (_suppressChoiceEvents) return;
                            string selected = combo.SelectedIndex <= 0 ? "" : (combo.SelectedItem?.ToString() ?? "");
                            _session.SetRuntimeChoice(choiceName, slotIndex, selected);
                            _refreshEffects?.Invoke();
                        };
                        row.Dropdowns.Add(combo);
                        row.DropdownHost.Controls.Add(combo);
                        row.DropdownHost.Controls.SetChildIndex(combo, 0);
                    }

                    for (int i = 0; i < row.Dropdowns.Count; i++) {
                        var combo = row.Dropdowns[i];
                        if (i >= choice.Count) {
                            combo.Visible = false;
                            continue;
                        }
                        combo.Visible = true;
                        var expectedItems = new List<string>(choice.Options.Count + 1) { NoneOption };
                        expectedItems.AddRange(choice.Options);

                        bool needsRebuild = combo.Items.Count != expectedItems.Count;
                        if (!needsRebuild) {
                            for (int j = 0; j < expectedItems.Count; j++) {
                                if (!string.Equals(combo.Items[j]?.ToString(), expectedItems[j], StringComparison.Ordinal)) {
                                    needsRebuild = true;
                                    break;
                                }
                            }
                        }
                        if (needsRebuild) {
                            combo.Items.Clear();
                            foreach (var item in expectedItems) {
                                combo.Items.Add(item);
                            }
                        }

                        string current = i < choice.SelectedValues.Count ? choice.SelectedValues[i] : "";
                        int targetIndex = 0;
                        if (!string.IsNullOrEmpty(current)) {
                            for (int j = 1; j < expectedItems.Count; j++) {
                                if (string.Equals(expectedItems[j], current, StringComparison.OrdinalIgnoreCase)) {
                                    targetIndex = j;
                                    break;
                                }
                            }
                        }
                        if (combo.SelectedIndex != targetIndex) {
                            combo.SelectedIndex = targetIndex;
                        }
                    }
                } finally {
                    _suppressChoiceEvents = false;
                }

                any = true;
            }

            foreach (string name in inactive) {
                _choiceRows[name].Container.Visible = false;
            }

            return any;
        }

        private ChoiceRow CreateChoiceRow(string choiceName) {
            var container = new Panel {
                Name = $"rowChoice_{choiceName}",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 2, 0, 4),
                Padding = Padding.Empty
            };

            var headerLabel = new Label {
                Name = $"lblChoice_{choiceName}",
                Dock = DockStyle.Top,
                AutoSize = true,
                Text = choiceName,
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 2)
            }.Initialize();

            var dropdownHost = new Panel {
                Name = $"pnlChoiceDropdowns_{choiceName}",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 2, 0, 0)
            };

            container.Controls.Add(dropdownHost);
            container.Controls.Add(headerLabel);

            return new ChoiceRow(container, headerLabel, dropdownHost);
        }

        private sealed class ChoiceRow {
            public Panel Container { get; }
            public Label HeaderLabel { get; }
            public Panel DropdownHost { get; }
            public List<ComboBox> Dropdowns { get; } = new();

            public ChoiceRow(Panel container, Label headerLabel, Panel dropdownHost) {
                Container = container;
                HeaderLabel = headerLabel;
                DropdownHost = dropdownHost;
            }
        }

        private bool UpdateTextEffects(List<Text> effects, Dictionary<string, int> parameterValues) {
            if (_displayMode == DisplayMode.SingleLine) {
                foreach (var existing in _effectRows.Values) {
                    existing.Container.Visible = false;
                }

                if (effects.Count == 0) {
                    if (_singleLineLabel != null) {
                        _singleLineLabel.Visible = false;
                    }
                    return false;
                }

                if (_singleLineLabel == null) {
                    _singleLineLabel = new Label {
                        Name = "lblSingleLine",
                        AutoSize = true,
                        Dock = DockStyle.Top,
                        ForeColor = BuildTabPalette.Ink,
                        Font = AppFonts.Default,
                        Padding = new Padding(0, 2, 0, 2)
                    }.Initialize();
                    AddRowBottomFirst(_singleLineLabel);
                }

                _singleLineLabel.Text = string.Join(", ", effects.Select(x => x.Description));
                _singleLineLabel.Visible = true;
                return true;
            }

            if (_singleLineLabel != null) {
                _singleLineLabel.Visible = false;
            }

            bool any = false;
            var inactive = new HashSet<string>(_effectRows.Keys);

            foreach (Text text in effects) {
                string name = text.Name;
                string usedName = $"{name} used";

                if (_effectRows.TryGetValue(name, out var row)) {
                    inactive.Remove(name);
                    row.Container.Visible = true;
                } else {
                    row = CreateEffectRow(name);
                    _effectRows[name] = row;
                    AddRowBottomFirst(row.Container);
                }

                row.EffectLabel.Text = $"• {name}";
                FormUtils.ToolTipTextLabel(row.EffectLabel, text.Description);
                UpdateEffectContextMenu(row.EffectLabel, text, usedName);

                SyncEffectResourceControls(row, text, usedName, parameterValues);
                SyncEffectParameterControl(row, text, parameterValues);

                any = true;
            }

            foreach (string name in inactive) {
                _effectRows[name].Container.Visible = false;
            }

            return any;
        }

        private void SyncEffectResourceControls(EffectRow row, Text text, string usedName, Dictionary<string, int> parameterValues) {
            bool hasUsesRemaining = true;
            if (text.Resource == null) {
                if (row.UsesLabel != null) row.UsesLabel.Visible = false;
                if (row.UsedStepper != null) row.UsedStepper.Visible = false;
            } else {
                if (row.UsesLabel == null) {
                    row.UsesLabel = new Label {
                        Name = $"lblUses_{text.Name}",
                        AutoSize = true,
                        ForeColor = BuildTabPalette.InkMuted,
                        Font = AppFonts.Scala(8.5f),
                        Margin = new Padding(4, 2, 4, 0)
                    }.Initialize();
                    row.Container.Controls.Add(row.UsesLabel);
                }
                row.UsesLabel.Text = text.Resource.Description();
                row.UsesLabel.Visible = true;

                if (text.Resource.RechargeTime.unit != AT_WILL) {
                    if (row.UsedStepper == null) {
                        row.UsedStepper = new ParameterStepper(usedName, _session, _refreshEffects, "used") {
                            Name = $"stepperUsed_{text.Name}"
                        };
                        row.Container.Controls.Add(row.UsedStepper);
                    }
                    row.UsedStepper.Visible = true;
                    FormUtils.ToolTipTextLabel(row.UsesLabel, string.Join("\n", text.Resource.DynamicUsesExplanation));
                    if (parameterValues.TryGetValue(usedName, out int used)) {
                        row.UsedStepper.Value = used;
                        hasUsesRemaining = used < text.Resource.DynamicUses;
                    }
                } else {
                    if (row.UsedStepper != null) row.UsedStepper.Visible = false;
                }
            }

            ApplyRowActionVisualState(
                row.Container,
                row.EffectLabel,
                row.UsesLabel,
                row.UsedStepper,
                ResolveTextActionType(text),
                hasUsesRemaining
            );
        }

        private void SyncEffectParameterControl(EffectRow row, Text text, Dictionary<string, int> parameterValues) {
            if (string.IsNullOrEmpty(text.ParameterName)) {
                if (row.ParamStepper != null) row.ParamStepper.Visible = false;
                return;
            }

            if (row.ParamStepper == null) {
                row.ParamStepper = new ParameterStepper(text.ParameterName, _session, _refreshEffects, text.ParameterLabel) {
                    Name = $"stepperParam_{text.ParameterName}"
                };
                row.Container.Controls.Add(row.ParamStepper);
            }
            row.ParamStepper.Visible = true;
            row.ParamStepper.Value = parameterValues.TryGetValue(text.ParameterName, out int paramVal) ? paramVal : 0;
        }

        private ToggleRow CreateToggleRow(string toggleName, string usedName, ToggleView flag) {
            var container = CreateRowFlowPanel($"rowFlag_{toggleName}");
            var flagBox = new CheckBox {
                Name = $"chkFlag_{toggleName}",
                AutoSize = true,
                Text = toggleName,
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Default,
                Margin = new Padding(0, 1, 4, 1)
            }.Initialize();
            flagBox.Click += (s, e) => {
                _session.SetFlag(toggleName, flagBox.Checked);
                _refreshEffects?.Invoke();
            };
            container.Controls.Add(flagBox);

            Label? usesLabel = null;
            ParameterStepper? usedStepper = null;
            if (flag.HasResource) {
                usesLabel = new Label {
                    Name = $"lblUses_{toggleName}",
                    AutoSize = true,
                    ForeColor = BuildTabPalette.InkMuted,
                    Font = AppFonts.Scala(8.5f),
                    Margin = new Padding(2, 2, 4, 0)
                }.Initialize();
                container.Controls.Add(usesLabel);

                if (!flag.IsAtWill) {
                    usedStepper = new ParameterStepper(usedName, _session, _refreshEffects, "used") {
                        Name = $"stepperUsed_{toggleName}"
                    };
                    container.Controls.Add(usedStepper);
                }
            }

            return new ToggleRow(container, flagBox, usesLabel, usedStepper);
        }

        private EffectRow CreateEffectRow(string effectName) {
            var container = CreateRowFlowPanel($"rowEffect_{effectName}");
            var effectLabel = new Label {
                Name = $"lblEffect_{effectName}",
                AutoSize = true,
                Text = $"• {effectName}",
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Default,
                Margin = new Padding(0, 2, 4, 2)
            }.Initialize();
            container.Controls.Add(effectLabel);
            return new EffectRow(container, effectLabel);
        }

        private static FlowLayoutPanel CreateRowFlowPanel(string name) {
            var panel = new FlowLayoutPanel {
                Name = name,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 1, 0, 1)
            };
            panel.Paint += (s, e) => ActionStateStyler.PaintRowLeftRail(panel, e.Graphics);
            return panel;
        }

        private void AddRowBottomFirst(Control row) {
            Controls.Add(row);
            row.SendToBack();
        }

        private void ApplyRowActionVisualState(
            FlowLayoutPanel container,
            Control primaryControl,
            Label? usesLabel,
            ParameterStepper? usedStepper,
            string? actionType,
            bool hasUsesRemaining
        ) {
            bool isAction = !string.IsNullOrWhiteSpace(actionType);
            CardActionState state = isAction
                ? ActionStateStyler.GetActionState(
                    _session.Timeline.Combat,
                    _session.CanPayActionCost(actionType),
                    depleted: !hasUsesRemaining,
                    trackActionCosts: _session.Timeline.TrackActionCosts)
                : (hasUsesRemaining ? CardActionState.NonAction : CardActionState.Unusable);

            ActionStateStyler.ApplyToEffectRow(container, primaryControl, usesLabel, usedStepper, state);
        }

        internal static string? ResolveTextActionType(Text text) {
            if (!string.IsNullOrWhiteSpace(text.ActionType)) {
                return text.ActionType;
            }
            if (text.Resource != null && !string.IsNullOrEmpty(text.Resource.ActionType)) {
                return text.Resource.ActionType;
            }
            if (text.associatedAction != null) {
                return text.associatedAction.FirstOrDefault(a => !string.IsNullOrEmpty(a.ActionType))?.ActionType;
            }
            return null;
        }

        private ToolStripMenuItem CreateActionMenuItem(string text, SheetAction action) {
            var menuItem = new ToolStripMenuItem { Text = text };
            menuItem.Click += (s, e) => {
                _session.PerformAction(action);
                _refreshEffects?.Invoke();
            };
            return menuItem;
        }

        private void UpdateEffectContextMenu(Label effectLabel, Text text, string usedName) {
            var items = new List<ToolStripMenuItem>();
            if (text.Resource != null) {
                if (text.Resource.RechargeTime.unit != AT_WILL) {
                    SheetAction use = new SheetAction().AdjustParam(usedName, 1);
                    if (!string.IsNullOrEmpty(text.Resource.ActionType)) {
                        use.WithActionType(text.Resource.ActionType);
                    }
                    if (!text.Resource.RechargeTime.quantity.IsSingleOne()) {
                        use.AndThen(new SheetAction()
                            .Duration(text.Resource.RechargeTime.ToString())
                            .AndThen(new SheetAction().AdjustParam(usedName, -1))
                        );
                    }
                    items.Add(CreateActionMenuItem($"Use {text.Name}", use));
                } else if (!string.IsNullOrEmpty(text.Resource.ActionType)) {
                    SheetAction use = new SheetAction().WithActionType(text.Resource.ActionType);
                    items.Add(CreateActionMenuItem($"Use {text.Name}", use));
                }
            }

            if (text.associatedAction != null && text.associatedAction.Any()) {
                foreach (SheetAction action in text.associatedAction) {
                    string actionText = action.Name is string name && name.Length > 0 ? name : $"Use {text.Name}";
                    items.Add(CreateActionMenuItem(actionText, action));
                }
            }

            SyncContextMenuItems(effectLabel, items);
        }

        private void UpdateFlagContextMenu(CheckBox flagBox, ToggleView flag, string usedName) {
            var items = new List<ToolStripMenuItem>();
            if (flag.HasResource) {
                SheetAction? useCharge = null;
                if (!flag.IsAtWill) {
                    useCharge = new SheetAction().AdjustParam(usedName, 1);
                    if (flag.RechargeDuration is string rechargeDur && rechargeDur.Length > 0) {
                        useCharge.Duration(rechargeDur);
                    }
                }

                SheetAction getEffect = new SheetAction().SetFlag(flag.Name).Duration(flag.EffectDuration);
                if (!string.IsNullOrEmpty(flag.ActionType)) {
                    getEffect.WithActionType(flag.ActionType);
                }
                if (flag.ActionAfter != null) {
                    getEffect.AndThen(flag.ActionAfter);
                }

                var menuItem = new ToolStripMenuItem { Text = $"Use {flag.Name}" };
                menuItem.Click += (s, e) => {
                    if (useCharge != null) {
                        _session.PerformAction(useCharge);
                    }
                    _session.PerformAction(getEffect);
                    _refreshEffects?.Invoke();
                };
                items.Add(menuItem);
            }

            SyncContextMenuItems(flagBox, items);
        }

        private static void SyncContextMenuItems(Control target, List<ToolStripMenuItem> items) {
            if (items.Count > 0) {
                target.ContextMenuStrip ??= new ContextMenuStrip();
                target.ContextMenuStrip.Items.Clear();
                target.ContextMenuStrip.Items.AddRange(items.ToArray());
            } else if (target.ContextMenuStrip != null) {
                target.ContextMenuStrip.Items.Clear();
            }
        }

        private sealed class ToggleRow {
            public FlowLayoutPanel Container { get; }
            public CheckBox FlagBox { get; }
            public Label? UsesLabel { get; }
            public ParameterStepper? UsedStepper { get; }

            public ToggleRow(FlowLayoutPanel container, CheckBox flagBox, Label? usesLabel, ParameterStepper? usedStepper) {
                Container = container;
                FlagBox = flagBox;
                UsesLabel = usesLabel;
                UsedStepper = usedStepper;
            }
        }

        private sealed class EffectRow {
            public FlowLayoutPanel Container { get; }
            public Label EffectLabel { get; }
            public Label? UsesLabel { get; set; }
            public ParameterStepper? UsedStepper { get; set; }
            public ParameterStepper? ParamStepper { get; set; }

            public EffectRow(FlowLayoutPanel container, Label effectLabel) {
                Container = container;
                EffectLabel = effectLabel;
            }
        }
    }
}
