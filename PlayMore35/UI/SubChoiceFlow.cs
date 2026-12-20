using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;

namespace PlayMore35.UI {
    public sealed class SubChoiceNodeControl {
        public ChoiceDescriptor Descriptor { get; }
        public ResolvedChoiceNode State { get; }
        public bool IsPillVisible => State.IsPillVisible;
        public Button? PillButton { get; }
        public Label? ForcedValueLabel { get; }
        public WarningBadge WarningBadge { get; }
        public Control Container { get; }

        private readonly Action _onTrigger;

        internal SubChoiceNodeControl(
            ResolvedChoiceNode state,
            Control container,
            Button? pillButton,
            Label? forcedValueLabel,
            WarningBadge warningBadge,
            Action onTrigger) {
            State = state;
            Descriptor = state.Descriptor;
            Container = container;
            PillButton = pillButton;
            ForcedValueLabel = forcedValueLabel;
            WarningBadge = warningBadge;
            _onTrigger = onTrigger;
        }

        public void TriggerClick() => _onTrigger();
    }

    internal static class SubChoiceFlow {
        private static readonly Color PillBack = CharacterTabPalette.BgTint;
        private static readonly Color PillEmptyBack = CharacterTabPalette.AmberBg;
        private static readonly Color PillBorder = CharacterTabPalette.RuleStrong;
        private static readonly Color PillEmptyBorder = CharacterTabPalette.AmberBorder;
        private static readonly Color PillText = CharacterTabPalette.Ink;
        private static readonly Color PillEmptyText = CharacterTabPalette.Brass;
        private static readonly Color ForcedText = CharacterTabPalette.InkMuted;

        public static (FlowLayoutPanel Flow, IReadOnlyList<SubChoiceNodeControl> Nodes) Build(
            IReadOnlyList<ResolvedChoiceNode> resolvedNodes,
            Action<ChoiceDescriptor> onSubChoiceClicked) {
            var flow = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            var nodes = new List<SubChoiceNodeControl>(resolvedNodes.Count);
            foreach (var state in resolvedNodes) {
                var nodePanel = new FlowLayoutPanel {
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    FlowDirection = FlowDirection.LeftToRight,
                    Margin = new Padding(0, 2, 6, 2),
                    Padding = new Padding(0)
                };

                Button? pillBtn = null;
                Label? forcedLbl = null;
                var capturedDesc = state.Descriptor;

                if (state.IsPillVisible) {
                    bool isEmpty = string.IsNullOrWhiteSpace(state.Value);
                    string display = isEmpty
                        ? FormatPillPrompt(state.Descriptor)
                        : state.Value;
                    pillBtn = new Button {
                        Text = $"→ {display}",
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        FlatStyle = FlatStyle.Flat,
                        Font = AppFonts.Scala(8.25f, isEmpty ? FontStyle.Italic : FontStyle.Bold),
                        BackColor = isEmpty ? PillEmptyBack : PillBack,
                        ForeColor = isEmpty ? PillEmptyText : PillText,
                        Padding = new Padding(4, 1, 4, 1),
                        Margin = new Padding(0, 0, 2, 0),
                        Cursor = Cursors.Hand
                    };
                    pillBtn.FlatAppearance.BorderColor = isEmpty ? PillEmptyBorder : PillBorder;
                    pillBtn.FlatAppearance.BorderSize = 1;
                    pillBtn.Click += (s, e) => onSubChoiceClicked(capturedDesc);
                    nodePanel.Controls.Add(pillBtn);
                } else if (!string.IsNullOrWhiteSpace(state.ForcedInlineValue)) {
                    forcedLbl = new Label {
                        Text = state.ForcedInlineValue,
                        AutoSize = true,
                        Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                        ForeColor = ForcedText,
                        BackColor = CharacterTabPalette.BgCanvas,
                        Padding = new Padding(4, 3, 4, 3),
                        Margin = new Padding(0, 1, 2, 0)
                    };
                    nodePanel.Controls.Add(forcedLbl);
                }

                var badge = new WarningBadge {
                    Margin = new Padding(1, 3, 2, 0)
                };
                badge.SetWarnings(state.Warnings);
                nodePanel.Controls.Add(badge);

                if (pillBtn != null || forcedLbl != null || badge.Visible) {
                    flow.Controls.Add(nodePanel);
                }

                nodes.Add(new SubChoiceNodeControl(
                    state,
                    nodePanel,
                    pillBtn,
                    forcedLbl,
                    badge,
                    () => onSubChoiceClicked(capturedDesc)));
            }

            return (flow, nodes.AsReadOnly());
        }

        private static string FormatPillPrompt(ChoiceDescriptor desc) {
            if (!string.IsNullOrWhiteSpace(desc.Label)) {
                return desc.Label;
            }
            return string.IsNullOrWhiteSpace(desc.Id) ? "Choose..." : desc.Id;
        }
    }
}
