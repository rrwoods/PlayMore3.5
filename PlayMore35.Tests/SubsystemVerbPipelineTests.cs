using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class SubsystemVerbPipelineTests {
        private (SubsystemEngine engine, SubsystemVerbPipeline pipeline, SubsystemState state) CreateAlchemyEngine(Random? rng = null) {
            var def = FakeRulesCatalog.CreateSyntheticAlchemySubsystem();
            var engine = new SubsystemEngine(def, rng);
            return (engine, engine.VerbPipeline, new SubsystemState());
        }

        private (SubsystemEngine engine, SubsystemVerbPipeline pipeline, SubsystemState state) CreateManeuverEngine(Random? rng = null) {
            var catalog = new FakeRulesCatalog();
            catalog.TryGetSubsystem("martial_maneuvers", out var def);
            Assert.IsNotNull(def);
            var engine = new SubsystemEngine(def, rng);
            return (engine, engine.VerbPipeline, new SubsystemState());
        }

        #region Isolated Step Cascades

        [TestMethod]
        public void ExecuteVerb_MultiStepCascade_ExecutesSequentialSteps() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            // Set up a custom multi-step cascade:
            // Step 1: transition flask from prepared -> expended
            // Step 2: consume 2 catalyst
            // Step 3: recharge 1 heat
            engine.Definition.Verbs["alchemical_burst"] = new List<SubsystemStep> {
                new SubsystemStep(type: "transition", slotGroup: "flasks", selector: "invoked", fromState: "prepared", toState: "expended"),
                new SubsystemStep(type: "pool", pool: "catalyst", op: "consume", amount: 2),
                new SubsystemStep(type: "pool", pool: "heat", op: "recharge", amount: 1)
            };

            engine.AssignSlot(state, "flasks", 0, "Acid Flask", stateName: "prepared");
            engine.SetPoolValue(state, "catalyst", 10);
            engine.SetPoolValue(state, "heat", 1);

            var req = pipeline.ExecuteVerb(state, "alchemical_burst", slotGroup: "flasks", slotIndex: 0);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("expended", engine.GetSlotState(state, "flasks", 0));
            Assert.AreEqual(8, engine.GetPoolValue(state, "catalyst"));
            Assert.AreEqual(2, engine.GetPoolValue(state, "heat"));
        }

        [TestMethod]
        public void ExecuteVerb_MultiStepCascade_HaltsImmediately_WhenTransitionStepFails() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            // Step 1 expects fromState: "prepared", but slot is "empty"
            engine.Definition.Verbs["alchemical_burst"] = new List<SubsystemStep> {
                new SubsystemStep(type: "transition", slotGroup: "flasks", selector: "invoked", fromState: "prepared", toState: "expended"),
                new SubsystemStep(type: "pool", pool: "catalyst", op: "consume", amount: 3)
            };

            engine.AssignSlot(state, "flasks", 0, "Acid Flask", stateName: "empty");
            engine.SetPoolValue(state, "catalyst", 10);

            var req = pipeline.ExecuteVerb(state, "alchemical_burst", slotGroup: "flasks", slotIndex: 0);

            Assert.AreEqual(TimelineRefreshRequirement.None, req);
            Assert.AreEqual("empty", engine.GetSlotState(state, "flasks", 0));
            // Cascade must halt: catalyst must NOT be consumed
            Assert.AreEqual(10, engine.GetPoolValue(state, "catalyst"));
        }

        [TestMethod]
        public void ExecuteVerb_CascadeWithInvokeElementVerb_InvokesNestedElementSteps() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            // Element "Fire Flask" has an element verb "detonate" that consumes 2 heat
            var fireFlask = engine.GetElement("Fire Flask");
            Assert.IsNotNull(fireFlask);
            fireFlask.Verbs["detonate"] = new List<SubsystemStep> {
                new SubsystemStep(type: "pool", pool: "heat", op: "consume", amount: 2)
            };

            engine.Definition.Verbs["throw_and_detonate"] = new List<SubsystemStep> {
                SubsystemStep.Transition("flasks", "expended", fromState: "prepared", selector: "invoked"),
                SubsystemStep.ElementVerb("detonate")
            };

            engine.AssignSlot(state, "flasks", 0, "Fire Flask", stateName: "prepared");
            engine.SetPoolValue(state, "heat", 5);

            var req = pipeline.ExecuteVerb(state, "throw_and_detonate", slotGroup: "flasks", slotIndex: 0);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("expended", engine.GetSlotState(state, "flasks", 0));
            Assert.AreEqual(3, engine.GetPoolValue(state, "heat"));
        }

        [TestMethod]
        public void ExecuteStep_AssignStep_DirectlyAssignsSlotAndState() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            var assignStep = SubsystemStep.Assign("flasks", "prepared");

            var req = pipeline.ExecuteStep(state, assignStep, new SubsystemTarget(slotGroup: "flasks", slotIndex: 1, element: "Acid Flask"));

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            var slot = engine.GetSlots(state, "flasks")[1];
            Assert.AreEqual("Acid Flask", slot.Element);
            Assert.AreEqual("prepared", slot.State);
        }

        [TestMethod]
        public void ExecuteStep_ActionStep_ExecutesSheetAction() {
            var catalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            catalog.RegisterSubsystem(FakeRulesCatalog.CreateSyntheticAlchemySubsystem());
            var session = new CharacterSession(new Character(), catalog);

            // Create a custom SheetAction that recharges a pool
            var actionStep = new SubsystemStep(
                type: "action",
                action: new SheetAction {
                    Subsystem = "synthetic_alchemy",
                    Step = SubsystemStep.Pool("catalyst", "recharge", 4)
                }
            );

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", 2));
            var req = session.ExecuteSubsystemStep("synthetic_alchemy", actionStep);

            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, req);
            Assert.AreEqual(6, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));
        }

        #endregion

        #region Random Selection Fallback (on_empty_verb)

        [TestMethod]
        public void ExecuteStep_Transition_RandomSelector_TransitionsCandidate_WithoutExecutingFallback() {
            var (engine, pipeline, state) = CreateManeuverEngine(new Random(42));

            engine.AssignSlot(state, "maneuvers", 0, "Steel Wind", stateName: "withheld");
            engine.AssignSlot(state, "maneuvers", 1, "Sapphire Nightmare Blade", stateName: "withheld");

            var step = SubsystemStep.Transition(
                slotGroup: "maneuvers",
                selector: "random",
                fromState: "withheld",
                toState: "available",
                countExpression: "1",
                onEmptyVerb: "deal"
            );

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            var slots = engine.GetSlots(state, "maneuvers");
            int availableCount = slots.Count(s => s.State == "available");
            int withheldCount = slots.Count(s => s.State == "withheld");
            Assert.AreEqual(1, availableCount);
            Assert.AreEqual(1, withheldCount);
        }

        [TestMethod]
        public void ExecuteStep_Transition_RandomSelector_ExecutesOnEmptyVerb_WhenNoCandidatesMatch() {
            var (engine, pipeline, state) = CreateManeuverEngine(new Random(42));

            // Set up all slots in expended (zero in withheld)
            engine.AssignSlot(state, "maneuvers", 0, "Steel Wind", stateName: "expended");
            engine.AssignSlot(state, "maneuvers", 1, "Sapphire Nightmare Blade", stateName: "expended");

            // Define "deal" verb that moves expended -> withheld, then transitions 1 withheld -> available
            engine.Definition.Verbs["deal"] = new List<SubsystemStep> {
                new SubsystemStep(type: "transition", slotGroup: "maneuvers", selector: "all", fromState: "expended", toState: "withheld"),
                new SubsystemStep(type: "transition", slotGroup: "maneuvers", selector: "random", countExpression: "1", fromState: "withheld", toState: "available")
            };

            var step = SubsystemStep.Transition(
                slotGroup: "maneuvers",
                selector: "random",
                fromState: "withheld",
                toState: "available",
                countExpression: "1",
                onEmptyVerb: "deal"
            );

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            var slots = engine.GetSlots(state, "maneuvers");
            // Exactly 1 was dealt to available, and 1 remains in withheld
            Assert.AreEqual(1, slots.Count(s => s.State == "available"));
            Assert.AreEqual(1, slots.Count(s => s.State == "withheld"));
            Assert.AreEqual(0, slots.Count(s => s.State == "expended"));
        }

        [TestMethod]
        public void ExecuteStep_Transition_RandomSelector_TransitionsMultipleCandidates_WhenCountExceedsOne() {
            var (engine, pipeline, state) = CreateManeuverEngine(new Random(42));

            engine.AssignSlot(state, "maneuvers", 0, "Steel Wind", stateName: "withheld");
            engine.AssignSlot(state, "maneuvers", 1, "Sapphire Nightmare Blade", stateName: "withheld");
            engine.AssignSlot(state, "maneuvers", 2, "Leading the Attack", stateName: "withheld");

            var step = SubsystemStep.Transition(
                slotGroup: "maneuvers",
                selector: "random",
                fromState: "withheld",
                toState: "available",
                countExpression: "2"
            );

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            var slots = engine.GetSlots(state, "maneuvers");
            Assert.AreEqual(2, slots.Count(s => s.State == "available"));
            Assert.AreEqual(1, slots.Count(s => s.State == "withheld"));
        }

        [TestMethod]
        public void ExecuteStep_Transition_RandomSelector_TransitionsAllCandidates_WhenCountExceedsCandidateTotal() {
            var (engine, pipeline, state) = CreateManeuverEngine(new Random(42));

            engine.AssignSlot(state, "maneuvers", 0, "Steel Wind", stateName: "withheld");
            engine.AssignSlot(state, "maneuvers", 1, "Sapphire Nightmare Blade", stateName: "withheld");

            var step = SubsystemStep.Transition(
                slotGroup: "maneuvers",
                selector: "random",
                fromState: "withheld",
                toState: "available",
                countExpression: "5"
            );

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            var slots = engine.GetSlots(state, "maneuvers");
            Assert.AreEqual(2, slots.Count(s => s.State == "available"));
            Assert.AreEqual(0, slots.Count(s => s.State == "withheld"));
        }

        #endregion

        #region Active Slot Clamping

        [TestMethod]
        public void ExecuteStep_Transition_ActiveSlotClamping_DeactivatesOldestSlot_WhenExceedingCapacity() {
            var (engine, pipeline, state) = CreateManeuverEngine();

            // stances capacity is 1 by default
            engine.AssignSlot(state, "stances", 0, "Iron Guard's Glare", stateName: "active");
            engine.AssignSlot(state, "stances", 1, "Thicket of Blades", stateName: "inactive");

            var step = SubsystemStep.Transition(
                slotGroup: "stances",
                selector: "invoked",
                fromState: "*",
                toState: "active"
            );

            var req = pipeline.ExecuteStep(state, step, new SubsystemTarget(slotIndex: 1));

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1));
        }

        [TestMethod]
        public void ExecuteStep_Transition_ActiveSlotClamping_UsesSelectedIndices_ToDeactivateSpecificSlot() {
            var (engine, pipeline, state) = CreateManeuverEngine();

            // Set active stances capacity to 2 via EffectPool
            var effects = new EffectPool(new Character());
            effects.AddStat(new Statistic("active stances"));
            effects.AddEffect(new Effect("Dual Stance").AddModifier("active stances", new Modifier(2, "untyped")));
            var env = new SubsystemEnvironment(effects: effects);

            engine.AssignSlot(state, "stances", 0, "Stance A", stateName: "active", env: env);
            engine.AssignSlot(state, "stances", 1, "Stance B", stateName: "active", env: env);
            engine.AssignSlot(state, "stances", 2, "Stance C", stateName: "inactive", env: env);

            // Deactivate Slot 1 ("Stance B") explicitly via SelectedIndices
            var step = SubsystemStep.Transition(
                slotGroup: "stances",
                selector: "invoked",
                fromState: "*",
                toState: "active"
            );

            var req = pipeline.ExecuteStep(state, step, new SubsystemTarget(slotIndex: 2, selectedIndices: new List<int> { 1 }), env);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, env: env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1, env: env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 2, env: env));
        }

        [TestMethod]
        public void ExecuteStep_Transition_ActiveSlotClamping_PreservesFifoOrder_AcrossConsecutiveTransitions() {
            var (engine, pipeline, state) = CreateManeuverEngine();

            // stances capacity is 1
            engine.AssignSlot(state, "stances", 0, "Stance 0", stateName: "inactive");
            engine.AssignSlot(state, "stances", 1, "Stance 1", stateName: "inactive");
            engine.AssignSlot(state, "stances", 2, "Stance 2", stateName: "inactive");

            var step = SubsystemStep.Transition(slotGroup: "stances", selector: "invoked", fromState: "*", toState: "active");

            // Activate Slot 0
            pipeline.ExecuteStep(state, step, new SubsystemTarget(slotIndex: 0));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0));

            // Activate Slot 1 (clamps Slot 0)
            pipeline.ExecuteStep(state, step, new SubsystemTarget(slotIndex: 1));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1));

            // Activate Slot 2 (clamps Slot 1)
            pipeline.ExecuteStep(state, step, new SubsystemTarget(slotIndex: 2));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 2));
        }

        [TestMethod]
        public void ExecuteStep_Transition_ActiveSlotClamping_NoOp_WhenSlotAlreadyActive() {
            var (engine, pipeline, state) = CreateManeuverEngine();

            engine.AssignSlot(state, "stances", 0, "Stance 0", stateName: "active");
            engine.AssignSlot(state, "stances", 1, "Stance 1", stateName: "inactive");

            var step = SubsystemStep.Transition(
                slotGroup: "stances",
                selector: "invoked",
                fromState: "*",
                toState: "active"
            );

            var req = pipeline.ExecuteStep(state, step, new SubsystemTarget(slotIndex: 0));

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1));
        }

        #endregion

        #region Pool Operations

        [TestMethod]
        public void ExecuteStep_PoolStep_Consume_DecrementsPoolValue() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            engine.SetPoolValue(state, "catalyst", 10);
            var step = SubsystemStep.Pool("catalyst", "consume", 4);

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, req);
            Assert.AreEqual(6, engine.GetPoolValue(state, "catalyst"));
        }

        [TestMethod]
        public void ExecuteStep_PoolStep_Recharge_IncrementsPoolValue() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            engine.SetPoolValue(state, "heat", 2);
            var step = SubsystemStep.Pool("heat", "recharge", 3);

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, req);
            Assert.AreEqual(5, engine.GetPoolValue(state, "heat"));
        }

        [TestMethod]
        public void ExecuteStep_PoolStep_Set_SetsPoolValueDirectly() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            engine.SetPoolValue(state, "catalyst", 2);
            var step = SubsystemStep.Pool("catalyst", "set", 8);

            var req = pipeline.ExecuteStep(state, step);

            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, req);
            Assert.AreEqual(8, engine.GetPoolValue(state, "catalyst"));
        }

        [TestMethod]
        public void ExecuteStep_PoolStep_NullOrEmptyOperation_ReturnsNoneWithoutMutation() {
            var (engine, pipeline, state) = CreateAlchemyEngine();

            engine.SetPoolValue(state, "heat", 2);

            Assert.AreEqual(TimelineRefreshRequirement.None, pipeline.ExecuteStep(state, null!));
            Assert.AreEqual(TimelineRefreshRequirement.None, pipeline.ExecuteStep(state, SubsystemStep.Pool("", "consume", 1)));
            Assert.AreEqual(2, engine.GetPoolValue(state, "heat"));
        }

        [TestMethod]
        public void ExecuteStep_PoolStep_ForwardsSourceAndLevelFromTargetAndStep() {
            var def = new SubsystemDefinition("magic", "Magic");
            def.Pools["spell_slots"] = new PoolDefinition(
                id: "spell_slots",
                name: "Spell Slots",
                capacityStat: "{source} spell slots level {level}",
                defaultCapacity: 0,
                levels: new[] { 0, 1 });

            var character = new Character();
            character.paramValues["wizard spell slots level 1"] = 3;
            character.paramValues["cleric spell slots level 1"] = 2;

            var env = new SubsystemEnvironment(character: character);
            var engine = new SubsystemEngine(def);
            var pipeline = new SubsystemVerbPipeline(engine);
            var state = new SubsystemState();

            // 1. Forward from SubsystemTarget
            var targetStep = SubsystemStep.Pool("spell_slots", "consume", 1);
            var target = new SubsystemTarget(source: "Wizard", level: 1);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, pipeline.ExecuteStep(state, targetStep, target, env));
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Wizard", 1, env));
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env));

            // 2. Step-level source/level overrides target
            var overrideStep = SubsystemStep.Pool("spell_slots", "consume", 1, source: "Cleric", level: 1);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, pipeline.ExecuteStep(state, overrideStep, target, env));
            Assert.AreEqual(1, engine.GetPoolValue(state, "spell_slots", "Cleric", 1, env));
            Assert.AreEqual(2, engine.GetPoolValue(state, "spell_slots", "Wizard", 1, env));

            // 3. Step JSON round-trip preserves source and level
            var roundTripped = new SubsystemStep((Newtonsoft.Json.Linq.JObject)overrideStep.ToJson());
            Assert.AreEqual("Cleric", roundTripped.Source);
            Assert.AreEqual(1, roundTripped.Level);
        }

        #endregion

        #region SubsystemStep Encapsulation

        [TestMethod]
        public void SubsystemStep_PropertiesAreImmutable_AndPreserveConstructorValues() {
            var action = new SheetAction();
            var step = new SubsystemStep(
                type: "transition",
                slotGroup: "maneuvers",
                selector: "select",
                fromState: "withheld",
                toState: "available",
                countExpression: "2",
                onEmptyVerb: "deal",
                verb: "strike",
                action: action,
                pool: "catalyst",
                op: "recharge",
                amount: 5
            );

            Assert.AreEqual("transition", step.Type);
            Assert.AreEqual("maneuvers", step.SlotGroup);
            Assert.AreEqual("select", step.Selector);
            Assert.AreEqual("withheld", step.FromState);
            Assert.AreEqual("available", step.ToState);
            Assert.AreEqual("2", step.CountExpression);
            Assert.AreEqual("deal", step.OnEmptyVerb);
            Assert.AreEqual("strike", step.Verb);
            Assert.AreSame(action, step.Action);
            Assert.AreEqual("catalyst", step.PoolId);
            Assert.AreEqual("recharge", step.Op);
            Assert.AreEqual(5, step.Amount);
            Assert.IsTrue(step.IsTransition);
        }

        [TestMethod]
        public void SubsystemStep_IsTransition_ReturnsFalseForNonTransition() {
            var step = new SubsystemStep(type: "pool", pool: "heat", op: "consume", amount: 1);
            Assert.IsFalse(step.IsTransition);
        }

        [TestMethod]
        public void SubsystemStep_ToJson_ProducesExpectedFormat() {
            var step = new SubsystemStep(
                type: "transition",
                slotGroup: "flasks",
                selector: "invoked",
                fromState: "prepared",
                toState: "expended"
            );

            var json = step.ToJson();

            Assert.AreEqual("transition", (string?)json["type"]);
            Assert.AreEqual("flasks", (string?)json["slot_group"]);
            Assert.AreEqual("invoked", (string?)json["selector"]);
            Assert.AreEqual("prepared", (string?)json["from"]);
            Assert.AreEqual("expended", (string?)json["to"]);
        }

        #endregion
    }
}
