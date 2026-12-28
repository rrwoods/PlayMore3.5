using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    /// <summary>
    /// Saves section rendering Fort, Ref, Will SaveCards and an amber "All saves:" footer
    /// that graduates any conditional "vs ..." delta identical across all three save types.
    /// </summary>
    public class SavesSectionControl : UserControl {
        private readonly ICharacterSession _session;
        private readonly SaveCard _fortCard;
        private readonly SaveCard _refCard;
        private readonly SaveCard _willCard;
        private readonly Panel _allSavesFooter;
        private readonly Label _allSavesFooterLabel;
        private readonly EffectListView _effectListView;

        public SaveCard FortCard => _fortCard;
        public SaveCard RefCard => _refCard;
        public SaveCard WillCard => _willCard;
        public Panel AllSavesFooter => _allSavesFooter;
        public Label AllSavesFooterLabel => _allSavesFooterLabel;
        public EffectListView EffectListView => _effectListView;

        public SavesSectionControl(ICharacterSession session, Action? refreshEffects = null) {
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
                Name = "tblSavesCards",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 4),
                Padding = Padding.Empty
            };
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
            cardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
            cardsRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _fortCard = new SaveCard("Fort") {
                Name = "cardSaveFort",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 4, 0)
            };
            _refCard = new SaveCard("Ref") {
                Name = "cardSaveRef",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 4, 0)
            };
            _willCard = new SaveCard("Will") {
                Name = "cardSaveWill",
                Dock = DockStyle.Fill,
                Margin = Padding.Empty
            };

            cardsRow.Controls.Add(_fortCard, 0, 0);
            cardsRow.Controls.Add(_refCard, 1, 0);
            cardsRow.Controls.Add(_willCard, 2, 0);

            _allSavesFooter = new Panel {
                Name = "pnlAllSavesFooter",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = BuildTabPalette.AmberBg,
                Margin = new Padding(0, 2, 0, 0),
                Padding = new Padding(8, 5, 8, 5),
                Visible = false
            };
            _allSavesFooter.Paint += OnFooterPaint;

            _allSavesFooterLabel = new Label {
                Name = "lblAllSavesFooter",
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Brass,
                BackColor = Color.Transparent
            }.Initialize();
            _allSavesFooter.SizeChanged += (s, e) => {
                int maxWidth = Math.Max(80, _allSavesFooter.ClientSize.Width - _allSavesFooter.Padding.Horizontal);
                if (_allSavesFooterLabel.MaximumSize.Width != maxWidth) {
                    _allSavesFooterLabel.MaximumSize = new Size(maxWidth, 0);
                }
            };
            _allSavesFooter.Controls.Add(_allSavesFooterLabel);

            _effectListView = new EffectListView(
                SAVES,
                _session,
                refreshEffects,
                EffectListView.DisplayMode.MultiLine
            );

            // Add bottom-first so Dock = Top stacks cardsRow (Fort | Ref | Will) -> All saves footer -> Saves EffectListView.
            Controls.Add(_effectListView);
            Controls.Add(_allSavesFooter);
            Controls.Add(cardsRow);

            ResumeLayout(performLayout: true);
        }

        public new void Update() {
            Update(_session.GetTextEffects());
        }

        public void Update(Dictionary<string, List<Effects.Text>> textEffects) {
            var fortBase = _session.GetStatistic(FORT_SAVES);
            var refBase = _session.GetStatistic(REF_SAVES);
            var willBase = _session.GetStatistic(WILL_SAVES);

            var fortConditionals = ExtractConditionals(FORT_SAVES, fortBase.Value);
            var refConditionals = ExtractConditionals(REF_SAVES, refBase.Value);
            var willConditionals = ExtractConditionals(WILL_SAVES, willBase.Value);

            var refBySuffix = refConditionals
                .Where(c => c.IsVsCondition)
                .ToDictionary(c => c.Suffix, c => c.Delta, StringComparer.OrdinalIgnoreCase);
            var willBySuffix = willConditionals
                .Where(c => c.IsVsCondition)
                .ToDictionary(c => c.Suffix, c => c.Delta, StringComparer.OrdinalIgnoreCase);

            var graduated = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var graduatedEntries = new List<string>();

            foreach (var cond in fortConditionals) {
                if (!cond.IsVsCondition) {
                    continue;
                }
                if (refBySuffix.TryGetValue(cond.Suffix, out int refDelta)
                    && willBySuffix.TryGetValue(cond.Suffix, out int willDelta)
                    && cond.Delta == refDelta
                    && cond.Delta == willDelta) {
                    graduated.Add(cond.Suffix);
                    graduatedEntries.Add($"{FormUtils.ValueText(cond.Delta, true)} {cond.Suffix}");
                }
            }

            _fortCard.SetSave(fortBase.Value, fortBase.Explanation, FilterConditionals(fortConditionals, graduated));
            _refCard.SetSave(refBase.Value, refBase.Explanation, FilterConditionals(refConditionals, graduated));
            _willCard.SetSave(willBase.Value, willBase.Explanation, FilterConditionals(willConditionals, graduated));

            if (graduatedEntries.Count > 0) {
                _allSavesFooterLabel.Text = $"All saves: {string.Join(", ", graduatedEntries)}";
                _allSavesFooter.Visible = true;
            } else {
                _allSavesFooter.Visible = false;
            }

            _effectListView.Update(textEffects ?? new Dictionary<string, List<Effects.Text>>());
        }

        private List<ConditionalSave> ExtractConditionals(string saveName, int baseValue) {
            var result = new List<ConditionalSave>();
            foreach (var stat in _session.GetRelevantStats(saveName)) {
                if (string.Equals(stat.Name, saveName, StringComparison.Ordinal)) {
                    continue;
                }
                int delta = stat.Value - baseValue;
                if (delta == 0) {
                    continue;
                }

                bool isVs = false;
                string suffix = stat.Name;
                if (stat.Name.StartsWith(saveName + " ", StringComparison.OrdinalIgnoreCase)) {
                    string candidate = stat.Name.Substring(saveName.Length + 1).Trim();
                    if (candidate.StartsWith("vs ", StringComparison.OrdinalIgnoreCase)) {
                        isVs = true;
                        suffix = candidate;
                    }
                }

                result.Add(new ConditionalSave(suffix, stat.Value, delta, isVs, stat.Explanation));
            }
            return result;
        }

        private static IReadOnlyList<(string Text, IReadOnlyList<string> Explanation)> FilterConditionals(
            List<ConditionalSave> conditionals,
            HashSet<string> graduated
        ) {
            return conditionals
                .Where(c => !(c.IsVsCondition && graduated.Contains(c.Suffix)))
                .Select(c => ($"{FormUtils.ValueText(c.Total, true)} {c.Suffix}", c.Explanation))
                .ToList();
        }

        private void OnFooterPaint(object? sender, PaintEventArgs e) {
            using var pen = new Pen(BuildTabPalette.AmberBorder, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(1, _allSavesFooter.Width - 1), Math.Max(1, _allSavesFooter.Height - 1));
        }

        private sealed class ConditionalSave {
            public string Suffix { get; }
            public int Total { get; }
            public int Delta { get; }
            public bool IsVsCondition { get; }
            public IReadOnlyList<string> Explanation { get; }

            public ConditionalSave(string suffix, int total, int delta, bool isVsCondition, IReadOnlyList<string> explanation) {
                Suffix = suffix;
                Total = total;
                Delta = delta;
                IsVsCondition = isVsCondition;
                Explanation = explanation;
            }
        }
    }
}
