using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Unified Senses section rendering Initiative (50%), Listen (25%), and Spot (25%)
    /// HeroStatCards above the Senses EffectListView.
    /// </summary>
    public class SensesSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly HeroStatCard _initiativeCard;
        private readonly HeroStatCard _listenCard;
        private readonly HeroStatCard _spotCard;
        private readonly EffectListView _effectListView;

        public HeroStatCard InitiativeCard => _initiativeCard;
        public HeroStatCard ListenCard => _listenCard;
        public HeroStatCard SpotCard => _spotCard;
        public EffectListView EffectListView => _effectListView;

        public SensesSectionControl(ICharacterSession session, Action? refreshEffects) {
            _session = session ?? throw new ArgumentNullException(nameof(session));

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            Font = AppFonts.Default;
            Margin = Padding.Empty;
            Padding = new Padding(0, 4, 0, 0);

            var cardsRow = new TableLayoutPanel {
                Name = "tblSensesCards",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 4),
                Padding = Padding.Empty
            };
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            cardsRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _initiativeCard = CreateSenseCard("cardInitiative", "Initiative", new Padding(0, 0, 4, 0));
            _listenCard = CreateSenseCard("cardListen", "Listen", new Padding(0, 0, 4, 0));
            _spotCard = CreateSenseCard("cardSpot", "Spot", Padding.Empty);

            cardsRow.Controls.Add(_initiativeCard, 0, 0);
            cardsRow.Controls.Add(_listenCard, 1, 0);
            cardsRow.Controls.Add(_spotCard, 2, 0);

            _effectListView = new EffectListView(SENSES, _session, refreshEffects, EffectListView.DisplayMode.MultiLine);

            // Add bottom-first so Dock = Top places cardsRow above EffectListView.
            Controls.Add(_effectListView);
            Controls.Add(cardsRow);

            ResumeLayout(performLayout: true);
        }

        public void Update(Dictionary<string, List<Text>> textEffects) {
            var initStat = _session.GetStatistic(INITIATIVE);
            _initiativeCard.HeroValue = FormUtils.ValueText(initStat.Value, true);
            _initiativeCard.HeroTooltip = string.Join("\n", initStat.Explanation);

            UpdatePerceptionCard(_listenCard, LISTEN, "deafened", "Deafened");
            UpdatePerceptionCard(_spotCard, SPOT, "blinded", "Blinded");

            _effectListView.Update(textEffects);
        }

        private void UpdatePerceptionCard(HeroStatCard card, string statName, string disableFlag, string disableReason) {
            if (_session.HasFlag(disableFlag)) {
                card.HeroValue = "\u2014";
                card.HeroTooltip = disableReason;
            } else {
                var stat = _session.GetStatistic(statName);
                card.HeroValue = FormUtils.ValueText(stat.Value, true);
                card.HeroTooltip = string.Join("\n", stat.Explanation);
            }
        }

        private static HeroStatCard CreateSenseCard(string name, string title, Padding margin) {
            return new HeroStatCard {
                Name = name,
                Title = title,
                Dock = DockStyle.Fill,
                Margin = margin
            };
        }
    }
}
