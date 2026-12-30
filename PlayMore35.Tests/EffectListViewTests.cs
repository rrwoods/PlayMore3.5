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

            using var host = new Panel();
            using var stepper = new ParameterStepper("Power Attack", session, () => refreshCount++, "PA");
            host.Controls.Add(stepper);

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
            using var host = new Panel();
            using var listView = new EffectListView(SOCIAL, session, () => refreshCount++);
            host.Controls.Add(listView);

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
            character.featureModifications.Add(new FeatureModificationAssignment(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy"));
            var session = new CharacterSession(character, _catalog);

            using var host = new Panel();
            using var listView = new EffectListView(ATK_OPTIONS, session, () => { });
            host.Controls.Add(listView);

            listView.Update(session.GetTextEffects());

            var flagBox = listView.Controls.Find("chkFlag_whirling frenzy", true).OfType<CheckBox>().Single();
            Assert.IsFalse(string.IsNullOrEmpty(FormUtils.TOOLTIP.GetToolTip(flagBox)));
            Assert.IsNotNull(flagBox.ContextMenuStrip);
            Assert.AreEqual("Use whirling frenzy", flagBox.ContextMenuStrip.Items[0].Text);

            // Execute "Use whirling frenzy" -> consumes 1/1 daily use
            flagBox.ContextMenuStrip.Items[0].PerformClick();
            listView.Update(session.GetTextEffects());

            Assert.IsTrue(session.HasFlag("whirling frenzy"));
            Assert.AreEqual(1, session.Character.paramValues["whirling frenzy used"]);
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

            using var host = new Panel();
            using var listView = new EffectListView(RESIST, session, () => { }, EffectListView.DisplayMode.SingleLine);
            host.Controls.Add(listView);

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
            using var host = new Panel();
            using var defView = new EffectListView(DEF_OPTIONS, session, () => refreshCount++);
            using var actionsView = new EffectListView(ACTIONS, session, () => refreshCount++);
            host.Controls.Add(defView);
            host.Controls.Add(actionsView);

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

        [TestMethod]
        public void EffectListView_TextWithDirectActionType_ResolvesActionEconomyWithoutResourceOrActions() {
            var fakeCatalog = new FakeRulesCatalog(inner: _catalog);
            var effect = new Effect("1 available reaction");
            effect.Text.Add(new Text {
                Category = REACT,
                Description = "Available: Test Reaction",
                ActionType = "immediate"
            });
            fakeCatalog.ExternalEffectsMap["1 available reaction"] = new ExternalEffect(new JObject { ["effect"] = effect.ToJson() });

            var character = new Character();
            character.externalEffects.Add("1 available reaction");
            var session = new CharacterSession(character, fakeCatalog);

            // FillStatValues / GetTextEffects must preserve ActionType
            var textEntry = session.GetTextEffects()[REACT].Single(t => t.Name == "1 available reaction");
            Assert.AreEqual("immediate", textEntry.ActionType);
            Assert.IsNull(textEntry.Resource);
            Assert.AreEqual(0, textEntry.associatedAction.Count);

            session.StartCombat();
            session.BeginTurn();
            session.EndTurn();
            Assert.AreEqual(1, session.Timeline.SwiftActions);
            Assert.IsFalse(session.HasFlag(FLAT_FOOTED));

            string? resolvedActionType = EffectListView.ResolveTextActionType(textEntry);
            Assert.AreEqual("immediate", resolvedActionType);

            // Off-turn in combat with swift available: Usable
            Assert.IsTrue(session.CanPayActionCost(resolvedActionType!));
            Assert.AreEqual(
                CardActionState.Usable,
                ActionStateStyler.GetActionState(session.Timeline.Combat, session.CanPayActionCost(resolvedActionType!), depleted: false));

            // Flat-footed: Unusable
            session.SetFlag(FLAT_FOOTED, true);
            Assert.IsFalse(session.CanPayActionCost(resolvedActionType!));
            Assert.AreEqual(
                CardActionState.Unusable,
                ActionStateStyler.GetActionState(session.Timeline.Combat, session.CanPayActionCost(resolvedActionType!), depleted: false));

            // Recover from flat-footed, then spend swift action: Unusable
            session.SetFlag(FLAT_FOOTED, false);
            Assert.AreEqual(
                CardActionState.Usable,
                ActionStateStyler.GetActionState(session.Timeline.Combat, session.CanPayActionCost(resolvedActionType!), depleted: false));
            session.ConsumeAction("immediate");
            Assert.IsFalse(session.CanPayActionCost(resolvedActionType!));
            Assert.AreEqual(
                CardActionState.Unusable,
                ActionStateStyler.GetActionState(session.Timeline.Combat, session.CanPayActionCost(resolvedActionType!), depleted: false));

            // Text.ActionType takes precedence over Text.Resource.ActionType and Text.associatedAction
            var overrideEffect = new Effect("Override Reaction")
                .AddAction(new SheetAction { Name = "Spend Std", ActionType = "standard" });
            overrideEffect.Text.Add(new Text {
                Category = REACT,
                Description = "Immediate override.",
                ActionType = "immediate",
                Resource = new ActionResource(new JObject { ["action"] = "standard", ["recharge"] = "at-will" })
            });
            fakeCatalog.ExternalEffectsMap["Override Reaction"] = new ExternalEffect(new JObject { ["effect"] = overrideEffect.ToJson() });
            character.externalEffects.Add("Override Reaction");
            session.BeginTurn();
            session.EndTurn(); // refreshes swift/immediate and standard
            session.BeginTurn();
            session.ConsumeAction("standard"); // standard is 0, immediate is 1

            var overrideText = session.GetTextEffects()[REACT].Single(t => t.Name == "Override Reaction");
            string? overrideActionType = EffectListView.ResolveTextActionType(overrideText);
            Assert.AreEqual("immediate", overrideActionType);
            Assert.IsTrue(session.CanPayActionCost(overrideActionType!));
            Assert.AreEqual(
                CardActionState.Usable,
                ActionStateStyler.GetActionState(session.Timeline.Combat, session.CanPayActionCost(overrideActionType!), depleted: false));
        }
    }
}
