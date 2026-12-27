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
    public class EffectListView : UserControl {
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
        private readonly Dictionary<string, EffectRow> _effectRows = new();
        private Label? _singleLineLabel;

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

                var actionPill = row.ActionPill;
                ApplyRowActionVisualState(
                    row.Container,
                    row.FlagBox,
                    row.UsesLabel,
                    row.UsedStepper,
                    ref actionPill,
                    toggleName,
                    flag.HasResource ? flag.ActionType : null,
                    hasUsesRemaining
                );
                row.ActionPill = actionPill;

                any = true;
            }

            foreach (string name in inactive) {
                var row = _toggleRows[name];
                row.Container.Visible = false;
                row.FlagBox.Checked = false;
            }

            return any;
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

            var actionPill = row.ActionPill;
            ApplyRowActionVisualState(
                row.Container,
                row.EffectLabel,
                row.UsesLabel,
                row.UsedStepper,
                ref actionPill,
                text.Name,
                ResolveTextActionType(text),
                hasUsesRemaining
            );
            row.ActionPill = actionPill;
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
            panel.Paint += (s, e) => {
                if (panel.Tag as bool? == true) {
                    using var brush = new SolidBrush(BuildTabPalette.ForestBorder);
                    e.Graphics.FillRectangle(brush, 0, 0, 3, panel.Height);
                }
            };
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
            ref Label? actionPill,
            string rowKey,
            string? actionType,
            bool hasUsesRemaining
        ) {
            bool isAction = !string.IsNullOrWhiteSpace(actionType);
            if (!isAction) {
                SetLeftRail(container, false);
                container.BackColor = Color.Transparent;
                primaryControl.ForeColor = hasUsesRemaining ? BuildTabPalette.Ink : BuildTabPalette.InkFaint;
                if (usesLabel != null) {
                    usesLabel.ForeColor = hasUsesRemaining ? BuildTabPalette.InkMuted : BuildTabPalette.InkFaint;
                }
                usedStepper?.SetDimmed(!hasUsesRemaining);
                if (actionPill != null) {
                    actionPill.Visible = false;
                }
                return;
            }

            bool isUsable = hasUsesRemaining && _session.CanPayActionCost(actionType);
            if (actionPill == null) {
                actionPill = new Label {
                    Name = $"lblActionPill_{rowKey}",
                    AutoSize = true,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                    Padding = new Padding(4, 1, 4, 1),
                    Margin = new Padding(2, 2, 4, 1),
                    TextAlign = ContentAlignment.MiddleCenter
                }.Initialize();
                container.Controls.Add(actionPill);
                container.Controls.SetChildIndex(actionPill, 1);
            }

            actionPill.Text = FormatActionPill(actionType!);
            actionPill.Visible = true;

            if (isUsable) {
                SetLeftRail(container, true);
                container.BackColor = BuildTabPalette.ForestBg;
                primaryControl.ForeColor = BuildTabPalette.Forest;
                if (usesLabel != null) {
                    usesLabel.ForeColor = BuildTabPalette.InkMuted;
                }
                usedStepper?.SetDimmed(false);
                actionPill.ForeColor = BuildTabPalette.Forest;
                actionPill.BackColor = BuildTabPalette.ForestBg;
            } else {
                SetLeftRail(container, false);
                container.BackColor = Color.Transparent;
                primaryControl.ForeColor = BuildTabPalette.InkFaint;
                if (usesLabel != null) {
                    usesLabel.ForeColor = BuildTabPalette.InkFaint;
                }
                usedStepper?.SetDimmed(true);
                actionPill.ForeColor = BuildTabPalette.InkFaint;
                actionPill.BackColor = BuildTabPalette.BgTint;
            }
        }

        private static void SetLeftRail(FlowLayoutPanel container, bool showRail) {
            bool current = container.Tag as bool? == true;
            if (current != showRail) {
                container.Tag = showRail;
                container.Padding = showRail ? new Padding(6, 2, 4, 2) : new Padding(0, 1, 0, 1);
                container.Invalidate();
            }
        }

        private static string? ResolveTextActionType(Text text) {
            if (text.Resource != null && !string.IsNullOrEmpty(text.Resource.ActionType)) {
                return text.Resource.ActionType;
            }
            if (text.associatedAction != null) {
                return text.associatedAction.FirstOrDefault(a => !string.IsNullOrEmpty(a.ActionType))?.ActionType;
            }
            return null;
        }

        private static string FormatActionPill(string actionType) {
            return actionType.Trim().ToLowerInvariant() switch {
                "std" or "standard" => "STD",
                "move" => "MOVE",
                "full-round" or "full" => "FULL",
                "swift" => "SWIFT",
                "imm" or "immediate" => "IMM",
                "free" => "FREE",
                "attack" => "ATK",
                "auto" or "not-an-action" => "AUTO",
                "variable" => "VAR",
                _ => actionType.Trim().ToUpperInvariant()
            };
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
                    string actionText = !string.IsNullOrEmpty(action.Name) ? action.Name : $"Use {text.Name}";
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
                    if (!string.IsNullOrEmpty(flag.RechargeDuration)) {
                        useCharge.Duration(flag.RechargeDuration);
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
            public Label? ActionPill { get; set; }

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
            public Label? ActionPill { get; set; }

            public EffectRow(FlowLayoutPanel container, Label effectLabel) {
                Container = container;
                EffectLabel = effectLabel;
            }
        }
    }
}
