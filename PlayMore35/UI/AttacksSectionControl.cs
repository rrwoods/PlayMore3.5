using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Items;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Attacks section content rendering Standard then multi-attack FullAttack grouped AttackCards,
    /// plus a BAB · Grp header right-slot control.
    /// </summary>
    public class AttacksSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly Action? _refreshEffects;
        private readonly FlowLayoutPanel _babGrpHeaderControl;
        private readonly Label _babLabel;
        private readonly Label _grpLabel;
        private readonly List<Control> _renderedItems = new();

        public Control BabGrpHeaderControl => _babGrpHeaderControl;
        public Label BabLabel => _babLabel;
        public Label GrpLabel => _grpLabel;

        public AttacksSectionControl(ICharacterSession session, Action? refreshEffects = null) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _refreshEffects = refreshEffects;

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 4, 0, 0);

            _babGrpHeaderControl = new FlowLayoutPanel {
                Name = "pnlBabGrpHeader",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _babLabel = new Label {
                Name = "lblBab",
                AutoSize = true,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }.Initialize();

            var sepLabel = new Label {
                AutoSize = true,
                Text = " \u00b7 ",
                Font = AppFonts.Scala(8.25f),
                ForeColor = BuildTabPalette.InkFaint,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };

            _grpLabel = new Label {
                Name = "lblGrp",
                AutoSize = true,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }.Initialize();

            _babGrpHeaderControl.Controls.Add(_babLabel);
            _babGrpHeaderControl.Controls.Add(sepLabel);
            _babGrpHeaderControl.Controls.Add(_grpLabel);

            ResumeLayout(performLayout: true);
        }

        public new void Update() {
            FormUtils.LabelStat(_babLabel, _session, "Base Atk", BASE_ATTACK_BONUS);
            FormUtils.LabelStat(_grpLabel, _session, "Grp", GRAPPLE);

            var visibleRoutines = _session.GetVisibleRoutines();
            var standardRoutines = visibleRoutines
                .Where(r => r.ActionType == RoutineActionType.Standard)
                .ToList();
            var fullRoutines = visibleRoutines
                .Where(r => r.ActionType == RoutineActionType.FullAttack && r.Attacks.Count > 1)
                .ToList();

            bool stdUsable = _session.CanPayActionCost("std");
            bool fullUsable = _session.CanPayActionCost("full-round");

            ContextMenuStrip CreateUseMenu(string actionCost) {
                var menu = new ContextMenuStrip();
                menu.Items.Add("Use", null, (s, e) => {
                    _session.ConsumeAction(actionCost);
                    _refreshEffects?.Invoke();
                });
                return menu;
            }

            var items = new List<Control>();
            void AddAttackCard(Attack attack, string pillText, bool usable, string actionCost) {
                if (items.Count > 0 && items[items.Count - 1] is AttackCard) {
                    items.Add(new Panel {
                        Height = 4,
                        Dock = DockStyle.Top,
                        BackColor = Color.Transparent,
                        Margin = Padding.Empty,
                        Padding = Padding.Empty
                    });
                }
                var card = new AttackCard();
                card.SetAttack(attack);
                card.ActionPillText = pillText;
                card.ActionState = usable ? CardActionState.Usable : CardActionState.Unusable;
                card.ContextMenuStrip = CreateUseMenu(actionCost);
                items.Add(card);
            }

            foreach (var routine in standardRoutines) {
                foreach (var attack in routine.Attacks) {
                    AddAttackCard(attack, "STD", stdUsable, "std");
                }
            }

            foreach (var routine in fullRoutines) {
                var fullState = fullUsable ? CardActionState.Usable : CardActionState.Unusable;
                var groupHeaderRow = new FlowLayoutPanel {
                    Name = "pnlFullAttackGroup",
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Dock = DockStyle.Top,
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = false,
                    BackColor = Color.Transparent,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty
                };
                var groupHeader = new Label {
                    Name = "lblFullAttackGroup",
                    AutoSize = true,
                    Text = FormatFullAttackHeader(routine),
                    Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                    ForeColor = fullUsable ? BuildTabPalette.InkMuted : BuildTabPalette.InkFaint,
                    BackColor = Color.Transparent,
                    Margin = Padding.Empty,
                    Padding = new Padding(0, 6, 0, 4)
                };
                var groupPill = CardChrome.CreateActionPill(margin: new Padding(6, 5, 0, 0));
                CardChrome.ApplyActionPillStyle(groupPill, fullState, "FULL");

                var headerMenu = CreateUseMenu("full-round");
                groupHeaderRow.ContextMenuStrip = headerMenu;
                groupHeader.ContextMenuStrip = headerMenu;
                groupPill.ContextMenuStrip = headerMenu;

                groupHeaderRow.Controls.Add(groupHeader);
                groupHeaderRow.Controls.Add(groupPill);
                items.Add(groupHeaderRow);

                foreach (var attack in routine.Attacks) {
                    AddAttackCard(attack, "FULL", fullUsable, "full-round");
                }
            }

            SuspendLayout();
            try {
                foreach (var old in _renderedItems) {
                    Controls.Remove(old);
                    old.Dispose();
                }
                _renderedItems.Clear();

                // Insert bottom-first so Dock = Top stacks items in top-to-bottom order.
                int contentWidth = ClientSize.Width - Padding.Horizontal;
                for (int i = items.Count - 1; i >= 0; i--) {
                    var item = items[i];
                    if (contentWidth > 0 && item is AttackCard) {
                        item.Size = item.GetPreferredSize(new Size(contentWidth, 0));
                    }
                    _renderedItems.Add(item);
                    Controls.Add(item);
                }
            } finally {
                ResumeLayout(performLayout: true);
            }
        }

        /// <summary>
        /// Formats an AttackRoutine into an uppercase "FULL ATTACK (...)" section header,
        /// distinguishing thrown weapons in two-weapon routines.
        /// </summary>
        public static string FormatFullAttackHeader(AttackRoutine routine) {
            if (routine == null) throw new ArgumentNullException(nameof(routine));

            string? core = StripFullAttackSuffix(routine.DisplayName);
            if (core == null) {
                return "FULL ATTACK";
            }

            string? separator = core.Contains(" / ") ? " / " : (core.Contains(" + ") ? " + " : null);
            if (separator != null) {
                int sepIdx = core.IndexOf(separator, StringComparison.Ordinal);
                string left = core.Substring(0, sepIdx).Trim();
                string right = core.Substring(sepIdx + separator.Length).Trim();

                bool leftThrown;
                bool rightThrown;
                if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase)) {
                    leftThrown = routine.Attacks.Count > 0 && routine.Attacks[0].RangeIncrement > 0;
                    rightThrown = leftThrown
                        ? routine.Attacks.All(a => a.RangeIncrement > 0)
                        : routine.Attacks.Any(a => a.RangeIncrement > 0);
                } else {
                    leftThrown = IsWeaponThrown(routine, left);
                    rightThrown = IsWeaponThrown(routine, right);
                }

                string leftText = (leftThrown ? "THROWN " : "") + left.ToUpperInvariant();
                string rightText = (rightThrown ? "THROWN " : "") + right.ToUpperInvariant();
                return $"FULL ATTACK ({leftText} + {rightText})";
            }

            return FormatFullAttackHeader(routine.DisplayName);
        }

        /// <summary>
        /// Formats an attack routine DisplayName into an uppercase "FULL ATTACK (...)" section header.
        /// </summary>
        public static string FormatFullAttackHeader(string? displayName) {
            string? core = StripFullAttackSuffix(displayName);
            if (core == null) {
                return "FULL ATTACK";
            }

            core = core.Replace(" / ", " + ");
            core = ReplaceOrdinalIgnoreCase(core, " (Two-Handed)", " \u00b7 TWO-HANDED");
            core = ReplaceOrdinalIgnoreCase(core, " (Two-Weapon)", " \u00b7 TWO-WEAPON");
            if (core.EndsWith(" Thrown", StringComparison.OrdinalIgnoreCase)) {
                core = core.Substring(0, core.Length - " Thrown".Length) + " \u00b7 THROWN";
            }

            return $"FULL ATTACK ({core.ToUpperInvariant()})";
        }

        private static string? StripFullAttackSuffix(string? displayName) {
            if (string.IsNullOrWhiteSpace(displayName)) {
                return null;
            }

            string core = displayName!.Trim();
            if (string.Equals(core, "Full Attack", StringComparison.OrdinalIgnoreCase)) {
                return null;
            }

            const string fullAttackSuffix = " Full Attack";
            if (core.EndsWith(fullAttackSuffix, StringComparison.OrdinalIgnoreCase)) {
                core = core.Substring(0, core.Length - fullAttackSuffix.Length).Trim();
            }

            return core.Length == 0 ? null : core;
        }

        private static bool IsWeaponThrown(AttackRoutine routine, string weaponName) {
            return routine.Attacks.Any(a =>
                string.Equals(a.WeaponName, weaponName, StringComparison.OrdinalIgnoreCase) &&
                a.RangeIncrement > 0);
        }

        private static string ReplaceOrdinalIgnoreCase(string source, string oldValue, string newValue) {
            int idx = source.IndexOf(oldValue, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) {
                return source;
            }
            return source.Substring(0, idx) + newValue + source.Substring(idx + oldValue.Length);
        }
    }
}
