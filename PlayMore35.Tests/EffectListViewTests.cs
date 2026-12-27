using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class EffectListViewTests {
        private IRulesCatalog _catalog = null!;

        [TestInitialize]
        public void Setup() {
            _catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void ParameterStepper_ProgrammaticSetDoesNotTriggerRefresh_UserChangeUpdatesSession() {
            var session = new CharacterSession(new Character(), _catalog);
            int refreshCount = 0;

            using var host = new Form();
            using var stepper = new ParameterStepper("Power Attack", session, () => refreshCount++, "PA");
            host.Controls.Add(stepper);
            host.Show();

            // Programmatic assignment must not trigger SetParameter or refreshEffects
            stepper.Value = 3;
            Assert.AreEqual(3, stepper.Value);
            Assert.AreEqual(0, refreshCount);
            Assert.IsFalse(session.Character.paramValues.ContainsKey("Power Attack"));

            // User-driven NumericUpDown value change updates session and invokes refreshEffects
            var nud = stepper.Controls.OfType<NumericUpDown>().Single();
            nud.Value = 5;
            Assert.AreEqual(5, session.Character.paramValues["Power Attack"]);
            Assert.AreEqual(1, refreshCount);
        }

        [TestMethod]
        public void EffectListView_BulletedEffectsTooltipsContextMenuAndInlineStepper_WorkAndRecycle() {
            var namedAction = new SheetAction { Name = "Add Stack" }
                .AdjustParam("Test Aura stacks", 1);
            var effect = new Effect("Test Aura")
                .SetParameter("stacks")
                .AddAction(namedAction)
                .AddText(SOCIAL, "Aura social description.");

            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            fakeCatalog.ExternalEffectsMap["Test Aura"] = new ExternalEffect(new JObject {
                ["effect"] = effect.ToJson()
            });

            var character = new Character();
            character.externalEffects.Add("Test Aura");
            var session = new CharacterSession(character, fakeCatalog);

            int refreshCount = 0;
            using var host = new Form();
            using var listView = new EffectListView(SOCIAL, session, () => refreshCount++);
            host.Controls.Add(listView);
            host.Show();

            listView.Update(session.GetTextEffects());

            var effectLabel = listView.Controls.Find("lblEffect_Test Aura", true).OfType<Label>().Single();
            Assert.AreEqual("• Test Aura", effectLabel.Text);
            Assert.IsTrue(effectLabel.Visible);
            Assert.AreEqual("Aura social description.", FormUtils.TOOLTIP.GetToolTip(effectLabel));

            var stepper = listView.Controls.Find("stepperParam_Test Aura stacks", true).OfType<ParameterStepper>().Single();
            Assert.AreEqual(0, stepper.Value);

            Assert.IsNotNull(effectLabel.ContextMenuStrip);
            Assert.AreEqual(1, effectLabel.ContextMenuStrip.Items.Count);
            Assert.AreEqual("Add Stack", effectLabel.ContextMenuStrip.Items[0].Text);

            effectLabel.ContextMenuStrip.Items[0].PerformClick();
            listView.Update(session.GetTextEffects());
            Assert.AreEqual(1, session.Character.paramValues["Test Aura stacks"]);
            Assert.AreEqual(1, stepper.Value);
            Assert.AreEqual(1, refreshCount);

            // Removing the effect hides the row and sets HasContent to false
            character.externalEffects.Remove("Test Aura");
            session.Recalculate();
            listView.Update(session.GetTextEffects());
            Assert.IsFalse(listView.HasContent);
            Assert.IsFalse(listView.Visible);
        }

        [TestMethod]
        public void EffectListView_ToggleWithExhaustedUses_DimsWithInkFaintAndExecutesUseMenu() {
            var character = new Character { name = "Test Barbarian" };
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, _catalog);

            using var host = new Form();
            using var listView = new EffectListView(ATK_OPTIONS, session, () => { });
            host.Controls.Add(listView);
            host.Show();

            listView.Update(session.GetTextEffects());

            var flagBox = listView.Controls.Find("chkFlag_whirling frenzy", true).OfType<CheckBox>().Single();
            var usesLabel = listView.Controls.Find("lblUses_whirling frenzy", true).OfType<Label>().Single();
            Assert.AreEqual(BuildTabPalette.Ink, flagBox.ForeColor);
            Assert.IsFalse(string.IsNullOrEmpty(FormUtils.TOOLTIP.GetToolTip(flagBox)));
            Assert.IsNotNull(flagBox.ContextMenuStrip);
            Assert.AreEqual("Use whirling frenzy", flagBox.ContextMenuStrip.Items[0].Text);

            // Execute "Use whirling frenzy" -> consumes 1/1 daily use -> dims to InkFaint
            flagBox.ContextMenuStrip.Items[0].PerformClick();
            listView.Update(session.GetTextEffects());

            Assert.IsTrue(session.HasFlag("whirling frenzy"));
            Assert.AreEqual(1, session.Character.paramValues["whirling frenzy used"]);
            Assert.AreEqual(BuildTabPalette.InkFaint, flagBox.ForeColor);
            Assert.AreEqual(BuildTabPalette.InkFaint, usesLabel.ForeColor);
        }

        [TestMethod]
        public void EffectListView_SingleLineMode_RendersCommaSeparatedDescriptions() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            fakeCatalog.ExternalEffectsMap["Fire Resist"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Fire Resist").AddText(RESIST, "fire 10").ToJson()
            });
            fakeCatalog.ExternalEffectsMap["Cold Resist"] = new ExternalEffect(new JObject {
                ["effect"] = new Effect("Cold Resist").AddText(RESIST, "cold 5").ToJson()
            });

            var character = new Character();
            character.externalEffects.Add("Fire Resist");
            character.externalEffects.Add("Cold Resist");
            var session = new CharacterSession(character, fakeCatalog);

            using var host = new Form();
            using var listView = new EffectListView(RESIST, session, () => { }, EffectListView.DisplayMode.SingleLine);
            host.Controls.Add(listView);
            host.Show();

            listView.Update(session.GetTextEffects());

            var singleLineLabel = listView.Controls.Find("lblSingleLine", true).OfType<Label>().Single();
            Assert.IsTrue(listView.HasContent);
            Assert.IsTrue(singleLineLabel.Visible);
            Assert.AreEqual("fire 10, cold 5", singleLineLabel.Text);
        }

        // Source: Rules Compendium, p. 55
        [TestMethod]
        public void EffectListView_TotalDefense_IsAtWillStdAction_InDefOptions() {
            var session = new CharacterSession(new Character(), _catalog);
            var flags = session.GetControllableFlags().Where(f => f.Category == DEF_OPTIONS).ToList();

            Assert.IsTrue(flags.Any(f => f.Name == "fighting defensively"));
            Assert.IsFalse(flags.Any(f => f.Name == "defensive"));
            Assert.IsFalse(flags.Any(f => f.Name == "defensive (total)"));

            var totalDefense = flags.Single(f => f.Name == "Total defense");
            Assert.IsTrue(totalDefense.HasResource);
            Assert.IsTrue(totalDefense.IsAtWill);
            Assert.AreEqual("1 round", totalDefense.EffectDuration);
        }

        // Source: Rules Compendium, p. 7, 55
        [TestMethod]
        public void EffectListView_UseMenuItems_ConsumeActionCosts_AndRemainClickableWhenDimmed() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            var moveEffect = new Effect("Swift Stride");
            moveEffect.Text.Add(new Text {
                Category = ACTIONS,
                Description = "Move up to half speed.",
                Resource = new ActionResource(new JObject {
                    ["action"] = "move",
                    ["recharge"] = "day",
                    ["uses"] = 2
                })
            });
            var immEffect = new Effect("Sudden Ward");
            immEffect.Text.Add(new Text {
                Category = ACTIONS,
                Description = "Immediate ward.",
                Resource = new ActionResource(new JObject {
                    ["action"] = "imm",
                    ["recharge"] = "at-will"
                })
            });
            fakeCatalog.ExternalEffectsMap["Swift Stride"] = new ExternalEffect(new JObject { ["effect"] = moveEffect.ToJson() });
            fakeCatalog.ExternalEffectsMap["Sudden Ward"] = new ExternalEffect(new JObject { ["effect"] = immEffect.ToJson() });

            var character = new Character();
            character.externalEffects.Add("Swift Stride");
            character.externalEffects.Add("Sudden Ward");
            var session = new CharacterSession(character, fakeCatalog);

            session.StartCombat();
            session.BeginTurn();
            Assert.AreEqual(1, session.Timeline.StandardActions);
            Assert.AreEqual(1, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            int refreshCount = 0;
            using var host = new Form();
            using var defView = new EffectListView(DEF_OPTIONS, session, () => refreshCount++);
            using var actionsView = new EffectListView(ACTIONS, session, () => refreshCount++);
            host.Controls.Add(defView);
            host.Controls.Add(actionsView);
            host.Show();

            defView.Update(session.GetTextEffects());
            actionsView.Update(session.GetTextEffects());

            // 1. Toggle action: Total defense (at-will std, 1 round)
            var totalDefenseBox = defView.Controls.Find("chkFlag_Total defense", true).OfType<CheckBox>().Single();
            Assert.IsNotNull(totalDefenseBox.ContextMenuStrip);
            var useTotalDefense = totalDefenseBox.ContextMenuStrip.Items.Cast<ToolStripItem>().Single(i => i.Text == "Use Total defense");
            useTotalDefense.PerformClick();

            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.IsTrue(session.HasFlag("Total defense"));
            Assert.AreEqual(1, refreshCount);

            // Still clickable when dimmed (0 std actions remaining)
            session.SetFlag("Total defense", false);
            defView.Update(session.GetTextEffects());
            Assert.IsTrue(useTotalDefense.Enabled);
            useTotalDefense.PerformClick();
            Assert.IsTrue(session.HasFlag("Total defense"));

            // 2. Limited-use Text action: Swift Stride (move, 2/day)
            var moveLabel = actionsView.Controls.Find("lblEffect_Swift Stride", true).OfType<Label>().Single();
            Assert.IsNotNull(moveLabel.ContextMenuStrip);
            moveLabel.ContextMenuStrip.Items.Cast<ToolStripItem>().Single(i => i.Text == "Use Swift Stride").PerformClick();

            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Character.paramValues["Swift Stride used"]);

            // 3. At-will Text action: Sudden Ward (imm, at-will)
            var immLabel = actionsView.Controls.Find("lblEffect_Sudden Ward", true).OfType<Label>().Single();
            Assert.IsNotNull(immLabel.ContextMenuStrip);
            immLabel.ContextMenuStrip.Items.Cast<ToolStripItem>().Single(i => i.Text == "Use Sudden Ward").PerformClick();

            Assert.AreEqual(0, session.Timeline.SwiftActions);
        }

        // Source: Rules Compendium, p. 7, 55, 70
        [TestMethod]
        public void EffectListView_ThreeStateRowVisuals_StylesUsableUnusableAndNonAction() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            var moveEffect = new Effect("Swift Stride");
            moveEffect.Text.Add(new Text {
                Category = ACTIONS,
                Description = "Move up to half speed.",
                Resource = new ActionResource(new JObject {
                    ["action"] = "move",
                    ["recharge"] = "day",
                    ["uses"] = 2
                })
            });
            var immEffect = new Effect("Sudden Ward");
            immEffect.Text.Add(new Text {
                Category = ACTIONS,
                Description = "Immediate ward.",
                Resource = new ActionResource(new JObject {
                    ["action"] = "imm",
                    ["recharge"] = "at-will"
                })
            });
            var passiveEffect = new Effect("Passive Ward")
                .AddText(ACTIONS, "Always-on passive ward.");
            fakeCatalog.ExternalEffectsMap["Swift Stride"] = new ExternalEffect(new JObject { ["effect"] = moveEffect.ToJson() });
            fakeCatalog.ExternalEffectsMap["Sudden Ward"] = new ExternalEffect(new JObject { ["effect"] = immEffect.ToJson() });
            fakeCatalog.ExternalEffectsMap["Passive Ward"] = new ExternalEffect(new JObject { ["effect"] = passiveEffect.ToJson() });

            var character = new Character();
            character.externalEffects.Add("Swift Stride");
            character.externalEffects.Add("Sudden Ward");
            character.externalEffects.Add("Passive Ward");
            var session = new CharacterSession(character, fakeCatalog);

            using var host = new Form();
            using var defView = new EffectListView(DEF_OPTIONS, session, () => { });
            using var actionsView = new EffectListView(ACTIONS, session, () => { });
            host.Controls.Add(defView);
            host.Controls.Add(actionsView);
            host.Show();

            // Out of combat: at-will and available-use actions stay neutral (Ink, transparent bg, no left rail),
            // while 0-use actions dim to InkFaint.
            defView.Update(session.GetTextEffects());
            actionsView.Update(session.GetTextEffects());

            var totalDefRow = defView.Controls.Find("rowFlag_Total defense", true).OfType<FlowLayoutPanel>().Single();
            var totalDefBox = defView.Controls.Find("chkFlag_Total defense", true).OfType<CheckBox>().Single();
            Assert.AreEqual(System.Drawing.Color.Transparent, totalDefRow.BackColor);
            Assert.AreEqual(0, totalDefRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.Ink, totalDefBox.ForeColor);

            var immRow = actionsView.Controls.Find("rowEffect_Sudden Ward", true).OfType<FlowLayoutPanel>().Single();
            var immLabel = actionsView.Controls.Find("lblEffect_Sudden Ward", true).OfType<Label>().Single();
            Assert.AreEqual(System.Drawing.Color.Transparent, immRow.BackColor);
            Assert.AreEqual(0, immRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.Ink, immLabel.ForeColor);

            var moveRow = actionsView.Controls.Find("rowEffect_Swift Stride", true).OfType<FlowLayoutPanel>().Single();
            var moveLabel = actionsView.Controls.Find("lblEffect_Swift Stride", true).OfType<Label>().Single();
            Assert.AreEqual(System.Drawing.Color.Transparent, moveRow.BackColor);
            Assert.AreEqual(0, moveRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.Ink, moveLabel.ForeColor);

            session.SetParameter("Swift Stride used", 2);
            actionsView.Update(session.GetTextEffects());
            Assert.AreEqual(System.Drawing.Color.Transparent, moveRow.BackColor);
            Assert.AreEqual(0, moveRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.InkFaint, moveLabel.ForeColor);
            session.SetParameter("Swift Stride used", 0);

            // Off-turn + flat-footed at start of combat
            session.StartCombat();
            defView.Update(session.GetTextEffects());
            actionsView.Update(session.GetTextEffects());

            Assert.AreEqual(System.Drawing.Color.Transparent, totalDefRow.BackColor);
            Assert.AreEqual(0, totalDefRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.InkFaint, totalDefBox.ForeColor);

            var fightDefRow = defView.Controls.Find("rowFlag_fighting defensively", true).OfType<FlowLayoutPanel>().Single();
            var fightDefBox = defView.Controls.Find("chkFlag_fighting defensively", true).OfType<CheckBox>().Single();
            Assert.AreEqual(System.Drawing.Color.Transparent, fightDefRow.BackColor);
            Assert.AreEqual(0, fightDefRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.Ink, fightDefBox.ForeColor);

            Assert.AreEqual(System.Drawing.Color.Transparent, immRow.BackColor);
            Assert.AreEqual(BuildTabPalette.InkFaint, immLabel.ForeColor);

            var passiveRow = actionsView.Controls.Find("rowEffect_Passive Ward", true).OfType<FlowLayoutPanel>().Single();
            var passiveLabel = actionsView.Controls.Find("lblEffect_Passive Ward", true).OfType<Label>().Single();
            Assert.AreEqual(System.Drawing.Color.Transparent, passiveRow.BackColor);
            Assert.AreEqual(BuildTabPalette.Ink, passiveLabel.ForeColor);

            // BeginTurn: on-turn, flat-footed cleared -> actions become usable
            session.BeginTurn();
            defView.Update(session.GetTextEffects());
            actionsView.Update(session.GetTextEffects());

            Assert.AreEqual(BuildTabPalette.ForestBg, totalDefRow.BackColor);
            Assert.IsTrue(totalDefRow.Padding.Left > 0);
            Assert.AreEqual(BuildTabPalette.Forest, totalDefBox.ForeColor);

            Assert.AreEqual(BuildTabPalette.ForestBg, immRow.BackColor);
            Assert.IsTrue(immRow.Padding.Left > 0);
            Assert.AreEqual(BuildTabPalette.Forest, immLabel.ForeColor);

            Assert.AreEqual(BuildTabPalette.ForestBg, moveRow.BackColor);
            Assert.IsTrue(moveRow.Padding.Left > 0);
            Assert.AreEqual(BuildTabPalette.Forest, moveLabel.ForeColor);

            // Consume std -> Total defense dims back to Unusable
            totalDefBox.ContextMenuStrip!.Items.Cast<ToolStripItem>().Single(i => i.Text == "Use Total defense").PerformClick();
            defView.Update(session.GetTextEffects());

            Assert.AreEqual(System.Drawing.Color.Transparent, totalDefRow.BackColor);
            Assert.AreEqual(0, totalDefRow.Padding.Left);
            Assert.AreEqual(BuildTabPalette.InkFaint, totalDefBox.ForeColor);
        }
    }
}
