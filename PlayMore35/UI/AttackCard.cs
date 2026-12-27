using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Items;

namespace PlayMore35.UI {
    /// <summary>
    /// CardChrome-backed attack card rendering &lt;MODE&gt;: &lt;Weapon&gt;, a dashed divider,
    /// and a 3-column ATTACK | DAMAGE | CRIT strip with native explanation tooltips.
    /// </summary>
    public class AttackCard : UserControl {
        private readonly CardChrome _chrome;
        private readonly FlowLayoutPanel _headerFlow;
        private readonly Label _modeLabel;
        private readonly Label _weaponLabel;
        private readonly Panel _dividerPanel;
        private readonly TableLayoutPanel _stripTable;
        private readonly Label _attackValueLabel;
        private readonly Label _damageValueLabel;
        private readonly Label _critValueLabel;
        private readonly Label _attackTitleLabel;
        private readonly Label _damageTitleLabel;
        private readonly Label _critTitleLabel;
        private readonly Label _actionPillLabel;
        private CardActionState _actionState = CardActionState.NonAction;
        private string? _actionPillText;

        public Label ModeLabel => _modeLabel;
        public Label WeaponLabel => _weaponLabel;
        public Label AttackValueLabel => _attackValueLabel;
        public Label DamageValueLabel => _damageValueLabel;
        public Label CritValueLabel => _critValueLabel;
        public Label CritTitleLabel => _critTitleLabel;
        public Label ActionPillLabel => _actionPillLabel;

        public CardActionState ActionState {
            get => _actionState;
            set {
                _actionState = value;
                ApplyVisualState();
            }
        }

        public string? ActionPillText {
            get => _actionPillText;
            set {
                _actionPillText = value;
                ApplyVisualState();
            }
        }

        public AttackCard() {
            Name = "cardAttack";
            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Top;
            Font = AppFonts.Default;
            Margin = new Padding(0, 0, 0, 4);
            Padding = new Padding(10, 6, 10, 6);

            _chrome = new CardChrome(this, showClearButton: false, showWarningBadge: false) {
                BaseBackColor = BuildTabPalette.BgTint,
                UseLeftAccentStyle = false
            };

            _headerFlow = new FlowLayoutPanel {
                Name = "pnlAttackHeader",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, 0, 3)
            };

            _modeLabel = new Label {
                Name = "lblAttackMode",
                AutoSize = true,
                Font = AppFonts.Scala(9.25f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 4, 0)
            }.Initialize();

            _weaponLabel = new Label {
                Name = "lblAttackWeapon",
                AutoSize = true,
                Font = AppFonts.Scala(9.25f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Crimson,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }.Initialize();

            _actionPillLabel = CardChrome.CreateActionPill(margin: new Padding(6, 1, 0, 0));

            _headerFlow.Controls.Add(_modeLabel);
            _headerFlow.Controls.Add(_weaponLabel);
            _headerFlow.Controls.Add(_actionPillLabel);

            _dividerPanel = new Panel {
                Name = "pnlAttackDivider",
                Dock = DockStyle.Top,
                Height = 6,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _dividerPanel.Paint += OnDividerPaint;

            _stripTable = new TableLayoutPanel {
                Name = "tblAttackStrip",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 2,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _stripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            _stripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            _stripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            _stripTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _stripTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _attackTitleLabel = CreateStripTitle("ATTACK");
            _damageTitleLabel = CreateStripTitle("DAMAGE");
            _critTitleLabel = CreateStripTitle("CRIT");

            _attackValueLabel = CreateStripValue("lblAttackBonus");
            _damageValueLabel = CreateStripValue("lblAttackDamage");
            _critValueLabel = CreateStripValue("lblAttackCrit");

            _stripTable.Controls.Add(_attackValueLabel, 0, 0);
            _stripTable.Controls.Add(_damageValueLabel, 1, 0);
            _stripTable.Controls.Add(_critValueLabel, 2, 0);
            _stripTable.Controls.Add(_attackTitleLabel, 0, 1);
            _stripTable.Controls.Add(_damageTitleLabel, 1, 1);
            _stripTable.Controls.Add(_critTitleLabel, 2, 1);

            // Add bottom-first so Dock = Top stacks Header -> Divider -> Strip.
            Controls.Add(_stripTable);
            Controls.Add(_dividerPanel);
            Controls.Add(_headerFlow);

            ResumeLayout(performLayout: true);
        }

        public override Size GetPreferredSize(Size proposedSize) {
            int targetWidth = proposedSize.Width > 0 ? proposedSize.Width : Width;
            int innerWidth = Math.Max(1, targetWidth - Padding.Horizontal);
            int headerHeight = _headerFlow.GetPreferredSize(new Size(innerWidth, 0)).Height;
            int stripHeight = _stripTable.GetPreferredSize(new Size(innerWidth, 0)).Height;
            int totalHeight = Padding.Vertical + headerHeight + _dividerPanel.Height + stripHeight;
            return new Size(targetWidth, totalHeight);
        }

        public void SetAttack(Attack attack) {
            if (attack == null) throw new ArgumentNullException(nameof(attack));

            string mode = attack.RangeIncrement > 0 ? "RANGED" : "MELEE";
            _modeLabel.Text = $"{mode}:";
            _weaponLabel.Text = (attack.WeaponName ?? "").ToUpperInvariant();

            _attackValueLabel.Text = FormUtils.ValueText(attack.AttackBonus.bonus, true);
            FormUtils.ToolTipStatLabel(_attackValueLabel, attack.AttackBonus.explanation);

            _damageValueLabel.Text = attack.Damage.dice.ToString();
            FormUtils.ToolTipStatLabel(_damageValueLabel, attack.Damage.explanation);

            _critValueLabel.Text = attack.CriticalDamage.dice.ToString();
            _critTitleLabel.Text = attack.ThreatRange < 20
                ? $"CRIT ({attack.ThreatRange}-20)"
                : "CRIT";
            FormUtils.ToolTipStatLabel(_critValueLabel, attack.CriticalDamage.explanation);
        }

        protected override void OnContextMenuStripChanged(EventArgs e) {
            base.OnContextMenuStripChanged(e);
            ApplyContextMenuRecursive(this, ContextMenuStrip);
        }

        private static void ApplyContextMenuRecursive(Control parent, ContextMenuStrip? menu) {
            foreach (Control child in parent.Controls) {
                child.ContextMenuStrip = menu;
                if (child.HasChildren) {
                    ApplyContextMenuRecursive(child, menu);
                }
            }
        }

        private void ApplyVisualState() {
            _chrome.ApplyActionState(_actionState);
            CardChrome.ApplyActionPillStyle(_actionPillLabel, _actionState, _actionPillText);
            if (_actionState == CardActionState.Unusable) {
                _modeLabel.ForeColor = BuildTabPalette.InkFaint;
                _weaponLabel.ForeColor = BuildTabPalette.InkFaint;
                _attackValueLabel.ForeColor = BuildTabPalette.InkFaint;
                _damageValueLabel.ForeColor = BuildTabPalette.InkFaint;
                _critValueLabel.ForeColor = BuildTabPalette.InkFaint;
                _attackTitleLabel.ForeColor = BuildTabPalette.InkFaint;
                _damageTitleLabel.ForeColor = BuildTabPalette.InkFaint;
                _critTitleLabel.ForeColor = BuildTabPalette.InkFaint;
            } else {
                _modeLabel.ForeColor = BuildTabPalette.InkMuted;
                _weaponLabel.ForeColor = BuildTabPalette.Crimson;
                _attackValueLabel.ForeColor = BuildTabPalette.Ink;
                _damageValueLabel.ForeColor = BuildTabPalette.Ink;
                _critValueLabel.ForeColor = BuildTabPalette.Ink;
                _attackTitleLabel.ForeColor = BuildTabPalette.InkMuted;
                _damageTitleLabel.ForeColor = BuildTabPalette.InkMuted;
                _critTitleLabel.ForeColor = BuildTabPalette.InkMuted;
            }
        }

        private void OnDividerPaint(object? sender, PaintEventArgs e) {
            using var pen = new Pen(BuildTabPalette.RuleStrong, 1f) { DashStyle = DashStyle.Dash };
            int y = _dividerPanel.Height / 2;
            e.Graphics.DrawLine(pen, 0, y, _dividerPanel.Width, y);
        }

        private static Label CreateStripTitle(string text) {
            return new Label {
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = text,
                Font = AppFonts.Scala(7f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };
        }

        private static Label CreateStripValue(string name) {
            return new Label {
                Name = name,
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            }.Initialize();
        }
    }
}
