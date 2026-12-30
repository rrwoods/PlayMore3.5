using System.Drawing;
using System.Windows.Forms;

namespace PlayMore35.UI {
    /// <summary>
    /// 3-state visual mode for action-bearing cards and effect rows (Usable, Unusable, NonAction).
    /// </summary>
    public enum CardActionState {
        NonAction,
        Usable,
        Unusable
    }

    /// <summary>
    /// Pure visual style tokens resolved for a <see cref="CardActionState"/>.
    /// </summary>
    public readonly struct ActionVisualStyle {
        public CardActionState State { get; }
        public bool ShowLeftRail { get; }
        public bool IsDimmed { get; }
        public Color CardBackColor { get; }
        public Color? CardBorderColor { get; }
        public Color? LeftRailColor { get; }
        public Color RowBackColor { get; }
        public Color PrimaryForeColor { get; }
        public Color MutedForeColor { get; }

        public ActionVisualStyle(
            CardActionState state,
            bool showLeftRail,
            bool isDimmed,
            Color cardBackColor,
            Color? cardBorderColor,
            Color? leftRailColor,
            Color rowBackColor,
            Color primaryForeColor,
            Color mutedForeColor
        ) {
            State = state;
            ShowLeftRail = showLeftRail;
            IsDimmed = isDimmed;
            CardBackColor = cardBackColor;
            CardBorderColor = cardBorderColor;
            LeftRailColor = leftRailColor;
            RowBackColor = rowBackColor;
            PrimaryForeColor = primaryForeColor;
            MutedForeColor = mutedForeColor;
        }
    }

    /// <summary>
    /// Resolves 3-state Action Economy visual styles and applies them to cards and effect list rows.
    /// </summary>
    public static class ActionStateStyler {
        private static readonly ActionVisualStyle UsableStyle = new ActionVisualStyle(
            state: CardActionState.Usable,
            showLeftRail: true,
            isDimmed: false,
            cardBackColor: BuildTabPalette.ForestBg,
            cardBorderColor: null,
            leftRailColor: BuildTabPalette.ForestBorder,
            rowBackColor: BuildTabPalette.ForestBg,
            primaryForeColor: BuildTabPalette.Forest,
            mutedForeColor: BuildTabPalette.InkMuted
        );

        private static readonly ActionVisualStyle UnusableStyle = new ActionVisualStyle(
            state: CardActionState.Unusable,
            showLeftRail: false,
            isDimmed: true,
            cardBackColor: BuildTabPalette.BgTint,
            cardBorderColor: BuildTabPalette.Rule,
            leftRailColor: null,
            rowBackColor: Color.Transparent,
            primaryForeColor: BuildTabPalette.InkFaint,
            mutedForeColor: BuildTabPalette.InkFaint
        );

        private static readonly ActionVisualStyle NonActionStyle = new ActionVisualStyle(
            state: CardActionState.NonAction,
            showLeftRail: false,
            isDimmed: false,
            cardBackColor: BuildTabPalette.BgTint,
            cardBorderColor: null,
            leftRailColor: null,
            rowBackColor: Color.Transparent,
            primaryForeColor: BuildTabPalette.Ink,
            mutedForeColor: BuildTabPalette.InkMuted
        );

        /// <summary>
        /// Resolves the 3-state card action visual mode from combat state, action-cost affordability,
        /// resource depletion, and whether action-cost tracking is enabled. Out of combat or when
        /// action-cost tracking is disabled, non-depleted actions render neutrally as NonAction.
        /// </summary>
        public static CardActionState GetActionState(bool inCombat, bool usable, bool depleted = false, bool trackActionCosts = true) {
            if (depleted) return CardActionState.Unusable;
            if (!inCombat || !trackActionCosts) return CardActionState.NonAction;
            return usable ? CardActionState.Usable : CardActionState.Unusable;
        }

        /// <summary>
        /// Returns the pure <see cref="ActionVisualStyle"/> tokens for <paramref name="state"/>.
        /// </summary>
        public static ActionVisualStyle ResolveStyle(CardActionState state) {
            switch (state) {
                case CardActionState.Usable:
                    return UsableStyle;
                case CardActionState.Unusable:
                    return UnusableStyle;
                default:
                    return NonActionStyle;
            }
        }

        /// <summary>
        /// Applies 3-state Action Economy styling to a <see cref="CardChrome"/> host.
        /// </summary>
        public static void ApplyToCardChrome(CardChrome chrome, CardActionState state) {
            ActionVisualStyle style = ResolveStyle(state);
            chrome.BaseBackColor = style.CardBackColor;
            chrome.BorderColor = style.CardBorderColor;
            chrome.LeftRailColor = style.LeftRailColor;
        }

        /// <summary>
        /// Applies 3-state Action Economy styling to an effect list row container and its controls.
        /// </summary>
        public static void ApplyToEffectRow(
            FlowLayoutPanel container,
            Control primaryControl,
            Label? usesLabel,
            ParameterStepper? usedStepper,
            CardActionState state
        ) {
            ActionVisualStyle style = ResolveStyle(state);
            SetRowLeftRail(container, style.ShowLeftRail);
            container.BackColor = style.RowBackColor;
            primaryControl.ForeColor = style.PrimaryForeColor;
            if (usesLabel != null) {
                usesLabel.ForeColor = style.MutedForeColor;
            }
            usedStepper?.SetDimmed(style.IsDimmed);
        }

        /// <summary>
        /// Toggles left-rail state and padding on an effect list row container.
        /// </summary>
        public static void SetRowLeftRail(FlowLayoutPanel container, bool showRail) {
            bool current = container.Tag as bool? == true;
            if (current != showRail) {
                container.Tag = showRail;
                container.Padding = showRail ? new Padding(6, 2, 4, 2) : new Padding(0, 1, 0, 1);
                container.Invalidate();
            }
        }

        /// <summary>
        /// Paints the left accent rail on an effect list row container when enabled.
        /// </summary>
        public static void PaintRowLeftRail(FlowLayoutPanel container, Graphics g) {
            if (container.Tag as bool? == true) {
                using var brush = new SolidBrush(BuildTabPalette.ForestBorder);
                g.FillRectangle(brush, 0, 0, 3, container.Height);
            }
        }
    }
}
