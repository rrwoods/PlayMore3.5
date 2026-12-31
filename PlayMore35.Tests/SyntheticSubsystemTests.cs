using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class SyntheticSubsystemTests {
        private (CharacterSession session, FakeRulesCatalog catalog, SubsystemEngine engine) CreateSyntheticSession(Random? rng = null) {
            var baseCatalog = new GameRulesCatalog();
            var catalog = new FakeRulesCatalog(inner: baseCatalog);
            var syntheticDef = FakeRulesCatalog.CreateSyntheticAlchemySubsystem();
            catalog.RegisterSubsystem(syntheticDef);

            var character = new Character();
            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("synthetic_alchemy")!;
            if (rng != null) {
                engine.SetRandom(rng);
            }
            return (session, catalog, engine);
        }

        [TestMethod]
        public void SubsystemEngine_InstantiatesFromDefinition_WithAllDeclarativeProperties() {
            var def = FakeRulesCatalog.CreateSyntheticAlchemySubsystem();
            var engine = new SubsystemEngine(def);
            var state = new SubsystemState();

            Assert.AreEqual("synthetic_alchemy", engine.Id);
            Assert.AreEqual("Synthetic Alchemy", engine.Name);
            Assert.IsTrue(engine.IsActive(state));
            Assert.AreEqual(3, engine.GetSlotCapacity("flasks"));
            Assert.AreEqual(2, engine.GetSlotCapacity("infusions"));
            Assert.AreEqual(10, engine.GetPoolCapacity("catalyst"));
            Assert.AreEqual(5, engine.GetPoolCapacity("heat"));
            Assert.IsNotNull(engine.GetElement("Acid Flask"));
            Assert.IsNotNull(engine.GetElement("Fire Flask"));
            Assert.IsNotNull(engine.GetElement("Speed Infusion"));
        }

        [TestMethod]
        public void SlotStateTransitions_Invoked_TransitionsTargetSlotOnly_WhenMatchingFromState() {
            var (session, _, _) = CreateSyntheticSession();

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 0, element: "Acid Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 1, element: "Fire Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 2, element: "Acid Flask"));

            var transition = SubsystemStep.Transition("flasks", "expended", fromState: "prepared", selector: "invoked");

            var req = session.ExecuteSubsystemStep("synthetic_alchemy", transition, new SubsystemTarget(slotIndex: 0));
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);

            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual("empty", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State);
            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 2)?.State);

            // Target slot 1: from state is "prepared", but slot 1 is "empty" -> no transition
            session.ExecuteSubsystemStep("synthetic_alchemy", transition, new SubsystemTarget(slotIndex: 1));
            Assert.AreEqual("empty", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State);
        }

        [TestMethod]
        public void SlotStateTransitions_All_TransitionsAllMatchingSlots_FilteredBySource() {
            var (session, _, _) = CreateSyntheticSession();

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "expended"), new SubsystemTarget(slotIndex: 0, element: "Acid Flask", source: "GuildAlchemist"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "expended"), new SubsystemTarget(slotIndex: 1, element: "Fire Flask", source: "HedgeWizard"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 2, element: "Acid Flask", source: "GuildAlchemist"));

            // Transition all expended with source GuildAlchemist
            var transitionSourceA = SubsystemStep.Transition("flasks", "prepared", fromState: "expended", selector: "all");
            session.ExecuteSubsystemStep("synthetic_alchemy", transitionSourceA, new SubsystemTarget(source: "GuildAlchemist"));

            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State); // Not matched by source
            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 2)?.State);

            // Transition all without source filter
            var transitionAll = SubsystemStep.Transition("flasks", "prepared", fromState: "expended", selector: "all");
            session.ExecuteSubsystemStep("synthetic_alchemy", transitionAll);
            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State);
        }

        [TestMethod]
        public void SlotStateTransitions_Select_TransitionsSelectedSlotsOnly() {
            var (session, _, _) = CreateSyntheticSession();

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "expended"), new SubsystemTarget(slotIndex: 0, element: "Acid Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "expended"), new SubsystemTarget(slotIndex: 1, element: "Fire Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "expended"), new SubsystemTarget(slotIndex: 2, element: "Acid Flask"));

            var selectTransition = SubsystemStep.Transition("flasks", "prepared", fromState: "expended", selector: "select");

            session.ExecuteSubsystemStep("synthetic_alchemy", selectTransition, new SubsystemTarget(selectedIndices: new List<int> { 1 }));

            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State);
            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 2)?.State);
        }

        [TestMethod]
        public void SlotStateTransitions_Random_DeterministicStochasticTransfer_WithInjectedSeed() {
            // First run with seed 42
            var (session1, _, _) = CreateSyntheticSession(new Random(42));
            session1.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 0, element: "Flask 0"));
            session1.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 1, element: "Flask 1"));
            session1.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 2, element: "Flask 2"));

            var randomTransition = SubsystemStep.Transition("flasks", "prepared", fromState: "empty", selector: "random", countExpression: "2");

            session1.ExecuteSubsystemStep("synthetic_alchemy", randomTransition);
            var statesRun1 = new[] {
                session1.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State,
                session1.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State,
                session1.GetSubsystemSlot("synthetic_alchemy", "flasks", 2)?.State
            };
            Assert.AreEqual(2, statesRun1.Count(s => s == "prepared"));
            Assert.AreEqual(1, statesRun1.Count(s => s == "empty"));

            // Second run with identical seed 42 must produce exactly identical stochastic outcome
            var (session2, _, _) = CreateSyntheticSession(new Random(42));
            session2.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 0, element: "Flask 0"));
            session2.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 1, element: "Flask 1"));
            session2.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 2, element: "Flask 2"));

            session2.ExecuteSubsystemStep("synthetic_alchemy", randomTransition);
            var statesRun2 = new[] {
                session2.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State,
                session2.GetSubsystemSlot("synthetic_alchemy", "flasks", 1)?.State,
                session2.GetSubsystemSlot("synthetic_alchemy", "flasks", 2)?.State
            };

            CollectionAssert.AreEqual(statesRun1, statesRun2, "Stochastic transfer must be 100% deterministic with injected RNG seed.");
        }

        [TestMethod]
        public void MultiStepVerb_ExecutesSequentialSteps_TransitionAndElementVerb() {
            var (session, _, _) = CreateSyntheticSession();

            // Register parameter for acid_splash_count on session effects
            session.SetParameter("acid_splash_count", 0);
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 0, element: "Acid Flask"));

            // Execute "throw" verb: Step 1 = transition prepared -> expended; Step 2 = invoke element verb execute
            session.ExecuteSubsystemVerb("synthetic_alchemy", "throw", new SubsystemTarget(slotGroup: "flasks", slotIndex: 0));

            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State, "Slot 0 should transition to expended.");
            Assert.AreEqual(1, session.Character.paramValues["acid_splash_count"], "Acid Flask's execute verb should increment acid_splash_count parameter.");
        }

        [TestMethod]
        public void ElementVerbInvocation_WithExplicitVerb_ExecutesElementAction() {
            var (session, _, engine) = CreateSyntheticSession();

            session.SetParameter("acid_splash_count", 0);
            var slot = new SubsystemSlot("Acid Flask", "prepared");
            var state = new SubsystemState();
            var env = new SubsystemEnvironment(session: session);

            engine.InvokeElementVerb(state, "execute", slot, env);

            Assert.AreEqual(1, session.Character.paramValues["acid_splash_count"]);
        }

        [TestMethod]
        public void ElementVerbInvocation_WithOmittedVerb_CleanlyFallsBackToSubsystemDefault() {
            var (session, _, _) = CreateSyntheticSession();

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 0, element: "Fire Flask"));

            // Fire Flask omits verbs.execute, so it cleanly falls back to subsystem default_element_verbs.execute (no-op)
            session.ExecuteSubsystemVerb("synthetic_alchemy", "throw", new SubsystemTarget(slotGroup: "flasks", slotIndex: 0));

            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
        }

        [TestMethod]
        public void ResourcePoolOperations_ConsumeRechargeSet_ClampToDynamicCapacity() {
            var (session, _, _) = CreateSyntheticSession();

            // Set dynamic catalyst_capacity on character
            session.SetParameter("catalyst_capacity", 8);

            Assert.AreEqual(8, session.GetSubsystemPoolCapacity("synthetic_alchemy", "catalyst"));
            Assert.AreEqual(8, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Consume 3
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "consume", 3));
            Assert.AreEqual(5, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Consume 10 (clamps to 0)
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "consume", 10));
            Assert.AreEqual(0, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Recharge 4
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "recharge", 4));
            Assert.AreEqual(4, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Recharge 20 (clamps to capacity 8)
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "recharge", 20));
            Assert.AreEqual(8, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Set 6
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", 6));
            Assert.AreEqual(6, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Set 15 (clamps to 8)
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", 15));
            Assert.AreEqual(8, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Set -5 (clamps to 0)
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", -5));
            Assert.AreEqual(0, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));

            // Dynamic capacity reduction: capacity stat drops to 5
            session.SetParameter("catalyst_capacity", 5);
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "set", 5));
            Assert.AreEqual(5, session.GetSubsystemPoolCapacity("synthetic_alchemy", "catalyst"));
            Assert.AreEqual(5, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));
        }

        [TestMethod]
        public void ResourcePoolOperations_RechargeAndSet_ViaDeclarativeSheetAction() {
            var (session, _, _) = CreateSyntheticSession();

            // Catalyst starts at default capacity 10; Heat starts at default capacity 5
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("catalyst", "consume", 7));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("heat", "consume", 4));

            Assert.AreEqual(3, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));
            Assert.AreEqual(1, session.GetSubsystemPoolValue("synthetic_alchemy", "heat"));

            // End combat does NOT reset pools ambiently
            session.EndCombat();
            Assert.AreEqual(3, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"), "Catalyst pool must not reset ambiently on EndCombat.");
            Assert.AreEqual(1, session.GetSubsystemPoolValue("synthetic_alchemy", "heat"), "Heat pool must not reset ambiently on EndCombat.");

            // Pool recharge via declarative SheetAction (e.g. resting or player action)
            session.PerformAction(new SheetAction {
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Pool("catalyst", "recharge", 7)
            });
            Assert.AreEqual(10, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"), "Catalyst pool should recharge to full via SheetAction.");

            // Pool set via declarative SheetAction
            session.PerformAction(new SheetAction {
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Pool("heat", "set", 5)
            });
            Assert.AreEqual(5, session.GetSubsystemPoolValue("synthetic_alchemy", "heat"), "Heat pool should be set to 5 via SheetAction.");
        }

        [TestMethod]
        public void EffectProjection_ProjectsModifiersIntoSessionEffects() {
            var (session, _, _) = CreateSyntheticSession();

            // Infusions slot group projects active -> "effects"
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("infusions", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Speed Infusion"));

            int baseDex = session.GetStatistic("DEX score").Value;

            // Transition to active
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Transition("infusions", "active", fromState: "inactive", selector: "invoked"),
                new SubsystemTarget(slotIndex: 0));

            int activeDex = session.GetStatistic("DEX score").Value;
            Assert.AreEqual(baseDex + 4, activeDex, "Speed Infusion in active state should project +4 DEX modifier onto session.");

            // Transition back to inactive
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Transition("infusions", "inactive", fromState: "active", selector: "invoked"),
                new SubsystemTarget(slotIndex: 0));

            int inactiveDex = session.GetStatistic("DEX score").Value;
            Assert.AreEqual(baseDex, inactiveDex, "Deactivated Speed Infusion should cease projecting modifiers.");
        }

        [TestMethod]
        public void DeepenedSheetAction_ExecutesSubsystemVerbsTransitionsAndPoolOperations_Declaratively() {
            var (session, _, _) = CreateSyntheticSession();

            session.SetParameter("acid_splash_count", 0);
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 0, element: "Acid Flask"));

            // Execute verb SheetAction
            var verbAction = new SheetAction {
                Name = "Throw Acid Flask",
                Subsystem = "synthetic_alchemy",
                Verb = "throw",
                SlotGroup = "flasks",
                SlotIndex = 0
            };

            session.PerformAction(verbAction);
            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual(1, session.Character.paramValues["acid_splash_count"]);

            // Execute transition SheetAction (prepare_all)
            var transitionAction = new SheetAction {
                Name = "Prepare All Flasks",
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Transition("flasks", "prepared", fromState: "expended", selector: "all")
            };

            session.PerformAction(transitionAction);
            Assert.AreEqual("prepared", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);

            // Execute pool operation SheetAction (consume 4 catalyst)
            var poolAction = new SheetAction {
                Name = "Consume Catalyst",
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Pool("catalyst", "consume", 4)
            };

            session.PerformAction(poolAction);
            Assert.AreEqual(6, session.GetSubsystemPoolValue("synthetic_alchemy", "catalyst"));
        }

        [TestMethod]
        public void DeepenedSheetAction_JsonRoundTrip_SerializesAndDeserializesDeclaratively() {
            var verbAction = new SheetAction {
                Name = "Throw Acid",
                Subsystem = "synthetic_alchemy",
                Verb = "throw",
                SlotGroup = "flasks",
                SlotIndex = 1,
                Element = "Acid Flask",
                Source = "Alchemist"
            };

            var jsonVerb = (JObject)verbAction.ToJson();
            Assert.AreEqual("synthetic_alchemy", (string?)jsonVerb["subsystem"]);
            Assert.AreEqual("throw", (string?)jsonVerb["verb"]);
            Assert.AreEqual("flasks", (string?)jsonVerb["slot_group"]);
            Assert.AreEqual(1, (int)jsonVerb["slot_index"]!);
            Assert.AreEqual("Acid Flask", (string?)jsonVerb["element"]);
            Assert.AreEqual("Alchemist", (string?)jsonVerb["source"]);

            var deserializedVerb = SheetAction.FromJson(jsonVerb);
            Assert.IsTrue(verbAction.Matches(deserializedVerb));

            var transitionAction = new SheetAction {
                Name = "Refill All",
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Transition("flasks", "prepared", fromState: "expended", selector: "all")
            };
            var jsonTrans = (JObject)transitionAction.ToJson();
            Assert.IsNotNull(jsonTrans["step"]);
            var deserializedTrans = SheetAction.FromJson(jsonTrans);
            Assert.IsTrue(transitionAction.Matches(deserializedTrans));

            var poolAction = new SheetAction {
                Name = "Recharge Catalyst",
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Pool("catalyst", "recharge", 5)
            };
            var jsonPool = (JObject)poolAction.ToJson();
            Assert.IsNotNull(jsonPool["step"]);
            var deserializedPool = SheetAction.FromJson(jsonPool);
            Assert.IsTrue(poolAction.Matches(deserializedPool));
        }

        [TestMethod]
        public void DeepenedSheetAction_WithDuration_RevertsTransitionAndPoolOperationUponTimelineExpiration() {
            var (session, _, _) = CreateSyntheticSession();

            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("infusions", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Speed Infusion"));
            int baseDex = session.GetStatistic("DEX score").Value;

            // SheetAction activating infusion for 3 rounds
            var timedAction = new SheetAction {
                Name = "Temporary Infusion Boost",
                Subsystem = "synthetic_alchemy",
                SlotIndex = 0,
                Step = SubsystemStep.Transition("infusions", "active", fromState: "inactive", selector: "invoked")
            }.Duration("3 rounds");

            session.PerformAction(timedAction);

            Assert.AreEqual("active", session.GetSubsystemSlot("synthetic_alchemy", "infusions", 0)?.State);
            Assert.AreEqual(baseDex + 4, session.GetStatistic("DEX score").Value);

            // Advance 2 rounds: still active
            session.AdvanceTimeline(2);
            Assert.AreEqual("active", session.GetSubsystemSlot("synthetic_alchemy", "infusions", 0)?.State);
            Assert.AreEqual(baseDex + 4, session.GetStatistic("DEX score").Value);

            // Advance 1 more round to round 3: expiration fires declarative revert!
            session.AdvanceTimeline(1);
            Assert.AreEqual("inactive", session.GetSubsystemSlot("synthetic_alchemy", "infusions", 0)?.State);
            Assert.AreEqual(baseDex, session.GetStatistic("DEX score").Value);
        }

        [TestMethod]
        public void FakeRulesCatalog_EndToEnd_ZeroContentLiteracy() {
            var (session, _, engine) = CreateSyntheticSession(new Random(99));

            // 1. Assign slots
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "prepared"), new SubsystemTarget(slotIndex: 0, element: "Acid Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 1, element: "Fire Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("flasks", "empty"), new SubsystemTarget(slotIndex: 2, element: "Acid Flask"));
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Assign("infusions", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Strength Infusion"));

            // 2. Projection verification
            int baseStr = session.GetStatistic("STR score").Value;
            session.ExecuteSubsystemStep("synthetic_alchemy",
                SubsystemStep.Transition("infusions", "active", fromState: "inactive", selector: "invoked"),
                new SubsystemTarget(slotIndex: 0));
            Assert.AreEqual(baseStr + 2, session.GetStatistic("STR score").Value);

            // 3. Verb execution with fallback check
            session.SetParameter("acid_splash_count", 0);
            session.ExecuteSubsystemVerb("synthetic_alchemy", "throw", new SubsystemTarget(slotGroup: "flasks", slotIndex: 0));
            Assert.AreEqual("expended", session.GetSubsystemSlot("synthetic_alchemy", "flasks", 0)?.State);
            Assert.AreEqual(1, session.Character.paramValues["acid_splash_count"]);

            // 4. Random deal with injected seed
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Transition("flasks", "prepared", fromState: "empty", selector: "random", countExpression: "1"));
            Assert.AreEqual(1, session.GetSubsystemSlots("synthetic_alchemy", "flasks").Count(s => s?.State == "prepared"));

            // 5. Pool operation via SheetAction
            session.ExecuteSubsystemStep("synthetic_alchemy", SubsystemStep.Pool("heat", "consume", 3));
            Assert.AreEqual(2, session.GetSubsystemPoolValue("synthetic_alchemy", "heat"));
            session.PerformAction(new SheetAction {
                Subsystem = "synthetic_alchemy",
                Step = SubsystemStep.Pool("heat", "recharge", 3)
            });
            Assert.AreEqual(5, session.GetSubsystemPoolValue("synthetic_alchemy", "heat"));

            // Complete zero content literacy verified end-to-end
            Assert.IsNotNull(engine);
        }

        [TestMethod]
        public void SystemEffects_FiltersBySlotStateAndProperties_GroupsByActionType_AndExpandsTemplates() {
            var json = new JObject {
                ["subsystem"] = new JObject {
                    ["id"] = "synthetic_gadgets",
                    ["name"] = "Synthetic Gadgets",
                    ["slot_groups"] = new JObject {
                        ["devices"] = new JObject {
                            ["name"] = "devices",
                            ["fixed_capacity"] = 6,
                            ["allow_duplicates"] = false,
                            ["states"] = new JArray("stowed", "ready", "spent"),
                            ["default_state"] = "stowed"
                        }
                    },
                    ["system_effects"] = new JArray(
                        new JObject {
                            ["slot_group"] = "devices",
                            ["state"] = "ready",
                            ["filter"] = new JObject {
                                ["kind"] = new JArray("Defensive")
                            },
                            ["action_type_property"] = "useCost",
                            ["category"] = Constants.REACT,
                            ["name"] = "{count} available defensive gadgets",
                            ["text"] = "Available: {elements}"
                        },
                        new JObject {
                            ["slot_group"] = "devices",
                            ["state"] = "ready",
                            ["filter"] = new JObject {
                                ["kind"] = new JArray("Offensive", "Utility")
                            },
                            ["action_type_property"] = "useCost",
                            ["category"] = Constants.ATK_OPTIONS,
                            ["name"] = "{count} available {actionType} gadgets",
                            ["text"] = "Available: {elements}"
                        },
                        new JObject {
                            ["slot_group"] = "devices",
                            ["state"] = "stowed",
                            ["category"] = Constants.SQ,
                            ["name"] = "{count} stowed gadgets",
                            ["text"] = "Stowed: {elements}"
                        }
                    )
                },
                ["elements"] = new JArray(
                    new JObject { ["name"] = "Aegis Module", ["kind"] = "Defensive", ["useCost"] = "immediate" },
                    new JObject { ["name"] = "Pulse Emitter", ["kind"] = "Offensive", ["useCost"] = "standard" },
                    new JObject { ["name"] = "Arc Projector", ["kind"] = "Offensive", ["useCost"] = "standard" },
                    new JObject { ["name"] = "Blink Thruster", ["kind"] = "Utility", ["useCost"] = "swift" },
                    new JObject { ["name"] = "Spent Shield", ["kind"] = "Defensive", ["useCost"] = "immediate" }
                )
            };

            var def = new SubsystemDefinition(json);
            Assert.AreEqual(3, def.SystemEffects.Count);

            var fakeCatalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            fakeCatalog.RegisterSubsystem(def);
            var character = new Character();
            var session = new CharacterSession(character, fakeCatalog);

            // Initially no slots assigned -> no system_effects emitted
            var initialText = session.GetTextEffects();
            Assert.AreEqual(0, initialText[Constants.REACT].Count(t => t.Name.Contains("gadgets")));
            Assert.AreEqual(0, initialText[Constants.ATK_OPTIONS].Count(t => t.Name.Contains("gadgets")));

            // Assign slots in various states
            session.ExecuteSubsystemStep("synthetic_gadgets", SubsystemStep.Assign("devices", "ready"), new SubsystemTarget(slotIndex: 0, element: "Aegis Module"));
            session.ExecuteSubsystemStep("synthetic_gadgets", SubsystemStep.Assign("devices", "ready"), new SubsystemTarget(slotIndex: 1, element: "Pulse Emitter"));
            session.ExecuteSubsystemStep("synthetic_gadgets", SubsystemStep.Assign("devices", "ready"), new SubsystemTarget(slotIndex: 2, element: "Arc Projector"));
            session.ExecuteSubsystemStep("synthetic_gadgets", SubsystemStep.Assign("devices", "ready"), new SubsystemTarget(slotIndex: 3, element: "Blink Thruster"));
            session.ExecuteSubsystemStep("synthetic_gadgets", SubsystemStep.Assign("devices", "spent"), new SubsystemTarget(slotIndex: 4, element: "Spent Shield"));

            var textEffects = session.GetTextEffects();

            // 1. React: 1 ready Defensive gadget (Spent Shield is excluded because state is spent)
            var reactEntry = textEffects[Constants.REACT].Single(t => t.Name.Contains("defensive gadgets"));
            Assert.AreEqual("1 available defensive gadgets", reactEntry.Name);
            Assert.AreEqual("Available: Aegis Module", reactEntry.Description);
            Assert.AreEqual("immediate", reactEntry.ActionType);
            Assert.IsNull(reactEntry.Resource);
            Assert.AreEqual(0, reactEntry.associatedAction.Count);

            // 2. Atk Options: grouped by useCost -> standard (2) and swift (1)
            var atkEntries = textEffects[Constants.ATK_OPTIONS].Where(t => t.Name.Contains("gadgets")).ToList();
            Assert.AreEqual(2, atkEntries.Count);

            var stdEntry = atkEntries.Single(t => t.ActionType == "standard");
            Assert.AreEqual("2 available standard gadgets", stdEntry.Name);
            Assert.AreEqual("Available: Pulse Emitter, Arc Projector", stdEntry.Description);
            Assert.IsNull(stdEntry.Resource);
            Assert.AreEqual(0, stdEntry.associatedAction.Count);

            var swiftEntry = atkEntries.Single(t => t.ActionType == "swift");
            Assert.AreEqual("1 available swift gadgets", swiftEntry.Name);
            Assert.AreEqual("Available: Blink Thruster", swiftEntry.Description);
            Assert.IsNull(swiftEntry.Resource);
            Assert.AreEqual(0, swiftEntry.associatedAction.Count);

            // 3. Stowed rule (no stowed slots yet -> not emitted)
            Assert.AreEqual(0, textEffects[Constants.SQ].Count(t => t.Name.Contains("stowed gadgets")));

            // Assign a stowed slot and verify ungrouped rule (ActionType == null)
            session.ExecuteSubsystemStep("synthetic_gadgets", SubsystemStep.Assign("devices", "stowed"), new SubsystemTarget(slotIndex: 5, element: "Spent Shield"));
            textEffects = session.GetTextEffects();
            var stowedEntry = textEffects[Constants.SQ].Single(t => t.Name.Contains("stowed gadgets"));
            Assert.AreEqual("1 stowed gadgets", stowedEntry.Name);
            Assert.AreEqual("Stowed: Spent Shield", stowedEntry.Description);
            Assert.IsNull(stowedEntry.ActionType);
        }
    }
}
