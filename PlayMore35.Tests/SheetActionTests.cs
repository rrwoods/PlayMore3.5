using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using PlayMore35.Rules;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PlayMore35.Tests {
    [TestClass]
    public class SheetActionTests {
        private CharacterSession CreateTestSession() {
            var catalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            catalog.ExternalEffectsMap["TestFlagEff"] = new ExternalEffect(new JObject
            {
                ["effect"] = new Effect("TestFlagEff").ToJson(),
                ["flags"] = new JArray { new FlagDefinition("TestFlag").ToJson() }
            });
            catalog.ExternalEffectsMap["TestParamEff"] = new ExternalEffect(new JObject
            {
                ["effect"] = new Effect("TestParamEff").ToJson(),
                ["params"] = new JArray { new ParameterDefinition("TestParam").ToJson() }
            });

            var character = new Character();
            character.externalEffects.Add("TestFlagEff");
            character.externalEffects.Add("TestParamEff");
            return new CharacterSession(character, catalog);
        }

        [TestMethod]
        public void SheetAction_PerformsOnSession_AdjustsFlagsAndParams() {
            var session = CreateTestSession();

            var action = new SheetAction()
                .SetFlag("TestFlag")
                .AdjustParam("TestParam", 5);

            var requirement = session.PerformAction(action);

            Assert.IsTrue(session.HasFlag("TestFlag"));
            Assert.AreEqual(5, session.GetControllableParameters().First(p => p.Name == "TestParam").Value);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, requirement);
        }

        [TestMethod]
        public void SheetAction_FromJson_DeserializesDeclarativeActions() {
            var vestigeJson = new JObject(
                new JProperty("name", "Unbind Slot 1"),
                new JProperty("subsystem", "pact_magic"),
                new JProperty("slot_group", "vestiges"),
                new JProperty("slot_index", 1),
                new JProperty("verb", "unbind")
            );
            var parsed = SheetAction.FromJson(vestigeJson);

            Assert.IsInstanceOfType(parsed, typeof(SheetAction));
            Assert.AreEqual("pact_magic", parsed.Subsystem);
            Assert.AreEqual("vestiges", parsed.SlotGroup);
            Assert.AreEqual(1, parsed.SlotIndex);
            Assert.AreEqual("unbind", parsed.Verb);
            Assert.AreEqual("Unbind Slot 1", parsed.Name);

            var maneuverJson = new JObject(
                new JProperty("name", "Wind Stride (Swordsage)"),
                new JProperty("subsystem", "martial_maneuvers"),
                new JProperty("slot_group", "maneuvers"),
                new JProperty("element", "Wind Stride"),
                new JProperty("source", "Swordsage"),
                new JProperty("verb", "expend")
            );
            var parsedManeuver = SheetAction.FromJson(maneuverJson);
            Assert.IsInstanceOfType(parsedManeuver, typeof(SheetAction));
            Assert.AreEqual("martial_maneuvers", parsedManeuver.Subsystem);
            Assert.AreEqual("maneuvers", parsedManeuver.SlotGroup);
            Assert.AreEqual("Wind Stride", parsedManeuver.Element);
            Assert.AreEqual("Swordsage", parsedManeuver.Source);
            Assert.AreEqual("expend", parsedManeuver.Verb);

            var standardJson = new JObject(
                new JProperty("name", "Standard Action"),
                new JProperty("set", new JArray("SomeFlag"))
            );
            var parsedStandard = SheetAction.FromJson(standardJson);
            Assert.IsInstanceOfType(parsedStandard, typeof(SheetAction));
        }

        [TestMethod]
        public void DeclarativeSubsystemAction_SerializesAndPerforms_DirectlyOnSubsystemEngine() {
            var action = new SheetAction {
                Name = "Unbind vestige slot 2",
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 2,
                Verb = "unbind"
            };
            var json = (JObject)action.ToJson();

            Assert.AreEqual("pact_magic", (string?)json["subsystem"]);
            Assert.AreEqual("vestiges", (string?)json["slot_group"]);
            Assert.AreEqual(2, (int)json["slot_index"]!);
            Assert.AreEqual("unbind", (string?)json["verb"]);

            var deserialized = SheetAction.FromJson(json);
            Assert.IsNotNull(deserialized);
            Assert.IsTrue(action.Matches(deserialized));

            var character = new Character();
            for (int i = 0; i < 15; i++) character.classLevels.Add("Binder");
            var session = new CharacterSession(character, new GameRulesCatalog());
            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 2,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_good_pact"
            });
            Assert.AreEqual("Aym", session.GetSubsystemSlot("pact_magic", "vestiges", 2)?.Element);

            var req = session.PerformAction(deserialized);
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.IsTrue(string.IsNullOrEmpty(session.GetSubsystemSlot("pact_magic", "vestiges", 2)?.Element));
            Assert.AreEqual("empty", session.GetSubsystemSlot("pact_magic", "vestiges", 2)?.State);
        }

        [TestMethod]
        public void DeclarativeSubsystemAction_MatchesAndDefaultName_BehavesCorrectly() {
            var actionSlot0 = new SheetAction { Subsystem = "pact_magic", SlotGroup = "vestiges", SlotIndex = 0, Verb = "unbind" };
            var actionSlot1 = new SheetAction { Subsystem = "pact_magic", SlotGroup = "vestiges", SlotIndex = 1, Verb = "unbind" };
            var standardAction = new SheetAction { Name = "Unbind vestige slot 0" };

            Assert.IsTrue(actionSlot0.Matches(new SheetAction { Subsystem = "pact_magic", SlotGroup = "vestiges", SlotIndex = 0, Verb = "unbind" }));
            Assert.IsFalse(actionSlot0.Matches(actionSlot1));
            Assert.IsFalse(actionSlot0.Matches(standardAction));
            Assert.IsFalse(actionSlot0.Matches(null));

            var json = new JObject(
                new JProperty("name", "Unbind vestige slot 3"),
                new JProperty("subsystem", "pact_magic"),
                new JProperty("slot_group", "vestiges"),
                new JProperty("slot_index", 3),
                new JProperty("verb", "unbind")
            );
            var parsed = SheetAction.FromJson(json)!;
            Assert.AreEqual("Unbind vestige slot 3", parsed.Name);
            Assert.AreEqual(3, parsed.SlotIndex);

            Assert.IsNull(SheetAction.FromJson(null));
        }

        [TestMethod]
        public void SheetAction_WithDuration_SchedulesReversionOnTimeline() {
            var session = CreateTestSession();

            var action = new SheetAction()
                .SetFlag("TestFlag")
                .AdjustParam("TestParam", 4)
                .Duration("10 rounds");

            session.PerformAction(action);

            Assert.IsTrue(session.HasFlag("TestFlag"));
            Assert.AreEqual(4, session.GetControllableParameters().First(p => p.Name == "TestParam").Value);

            // Reversion should not have executed yet at round 0
            Assert.AreEqual(0L, session.Timeline.CurrentRound);

            // Advance 9 rounds: still active
            session.AdvanceTimeline(9);
            Assert.IsTrue(session.HasFlag("TestFlag"));
            Assert.AreEqual(4, session.GetControllableParameters().First(p => p.Name == "TestParam").Value);

            // Advance 1 more round to round 10: reversion fires!
            var advanceResult = session.AdvanceTimeline(1);
            Assert.IsFalse(session.HasFlag("TestFlag"));
            Assert.AreEqual(0, session.GetControllableParameters().First(p => p.Name == "TestParam").Value);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, advanceResult.RefreshRequirement);
        }

        [TestMethod]
        public void SheetAction_ChainedAction_FiresUponExpiration() {
            var catalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            catalog.ExternalEffectsMap["TestFlagEff"] = new ExternalEffect(new JObject
            {
                ["effect"] = new Effect("TestFlagEff").ToJson(),
                ["flags"] = new JArray { new FlagDefinition("TestFlag").ToJson(), new FlagDefinition("Fatigued").ToJson() }
            });
            var character = new Character();
            character.externalEffects.Add("TestFlagEff");
            var session = new CharacterSession(character, catalog);

            var action = new SheetAction()
                .SetFlag("TestFlag")
                .Duration("5 rounds")
                .AndThen(new SheetAction().SetFlag("Fatigued"));

            session.PerformAction(action);

            Assert.IsTrue(session.HasFlag("TestFlag"));
            Assert.IsFalse(session.HasFlag("Fatigued"));

            // Advance 4 rounds
            session.AdvanceTimeline(4);
            Assert.IsTrue(session.HasFlag("TestFlag"));
            Assert.IsFalse(session.HasFlag("Fatigued"));

            // Advance 1 round to round 5: duration expires, TestFlag reverts, Fatigued sets to true
            var advanceResult = session.AdvanceTimeline(1);
            Assert.IsFalse(session.HasFlag("TestFlag"));
            Assert.IsTrue(session.HasFlag("Fatigued"));
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, advanceResult.RefreshRequirement);
        }



        [TestMethod]
        public void SheetAction_Name_RoundTripsThroughJsonAndMatches() {
            var namedAction = new SheetAction { Name = "Custom Action" }
                .AdjustParam("TestParam", 1);

            var json = (JObject)namedAction.ToJson();
            Assert.AreEqual("Custom Action", (string?)json["name"]);

            var deserialized = new SheetAction(json);
            Assert.AreEqual("Custom Action", deserialized.Name);
            Assert.IsTrue(namedAction.Matches(deserialized));

            var differentlyNamed = new SheetAction { Name = "Other Action" }
                .AdjustParam("TestParam", 1);
            Assert.IsFalse(namedAction.Matches(differentlyNamed));

            var unnamedAction = new SheetAction().AdjustParam("TestParam", 1);
            var unnamedJson = (JObject)unnamedAction.ToJson();
            Assert.IsNull(unnamedJson["name"]);
            Assert.IsFalse(namedAction.Matches(unnamedAction));
        }

        [TestMethod]
        public void Effect_ParameterAndAssociatedActions_RoundTripThroughJsonAndApplyChoice() {
            var action = new SheetAction { Name = "Trigger Counter" }
                .AdjustParam("Test Effect counter", 1);
            var effect = new Effect("Test Effect") {
                Parameter = "counter ($)"
            };
            effect.associatedAction.Add(action);
            effect.AddText("Actions", "A test effect with $.");

            var json = (JObject)effect.ToJson();
            Assert.AreEqual("counter ($)", (string?)json["parameter"]);
            Assert.IsNotNull(json["actions"]);

            var deserialized = new Effect(json);
            Assert.AreEqual("counter ($)", deserialized.Parameter);
            Assert.AreEqual(1, deserialized.associatedAction.Count);
            Assert.AreEqual("Trigger Counter", deserialized.associatedAction[0].Name);
            Assert.IsTrue(action.Matches(deserialized.associatedAction[0]));

            var applied = deserialized.ApplyChoices(new[] { "alpha" });
            Assert.AreEqual("counter (alpha)", applied.Parameter);
            Assert.AreEqual(1, applied.associatedAction.Count);
            Assert.IsTrue(action.Matches(applied.associatedAction[0]));
        }

        [TestMethod]
        public void Timeline_StandaloneDeserialization_DeserializesDeclarativeSubsystemActionWithoutSessionOrRegistration() {
            var timelineJson = new JObject(
                new JProperty("round zero", "2026-10-06T20:11:30.0000000"),
                new JProperty("encounter start round", 5),
                new JProperty("current round", 10),
                new JProperty("combat", false),
                new JProperty("scheduled actions", new JObject(
                    new JProperty("15", new JArray(
                        new JObject(
                            new JProperty("name", "Unbind vestige slot 0"),
                            new JProperty("subsystem", "pact_magic"),
                            new JProperty("slot_group", "vestiges"),
                            new JProperty("slot_index", 0),
                            new JProperty("verb", "unbind")
                        )
                    ))
                )),
                new JProperty("encounter actions", new JArray())
            );

            var timeline = new Timeline(timelineJson);

            var actions = timeline.GetScheduledActions(15);
            Assert.AreEqual(1, actions.Count);
            Assert.AreEqual("pact_magic", actions[0].Subsystem);
            Assert.AreEqual("vestiges", actions[0].SlotGroup);
            Assert.AreEqual(0, actions[0].SlotIndex);
            Assert.AreEqual("unbind", actions[0].Verb);
        }

        [TestMethod]
        public void SheetAction_Perform_DispatchesViaSession() {
            var character = new Character();
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, new GameRulesCatalog());

            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 1,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_good_pact"
            });

            var action = new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 1,
                Verb = "unbind"
            };

            var req = session.PerformAction(action);

            Assert.AreEqual(TimelineRefreshRequirement.FullReload, req);
            Assert.IsTrue(string.IsNullOrEmpty(session.GetSubsystemSlot("pact_magic", "vestiges", 1)?.Element));
        }

        [TestMethod]
        public void SheetAction_WithStep_SerializesAndDeserializes_ViaStepKeyOnly() {
            var step = SubsystemStep.Transition("vestiges", "empty", fromState: "*", selector: "invoked");
            var action = new SheetAction {
                Name = "Unbind Vestige",
                Subsystem = "pact_magic",
                SlotIndex = 0,
                Step = step
            };

            var json = (JObject)action.ToJson();
            Assert.IsNotNull(json["step"], "Must serialize under 'step' key.");
            Assert.IsNull(json["transition"], "Must NOT serialize under 'transition' key.");
            Assert.IsNull(json["pool_operation"], "Must NOT serialize under 'pool_operation' key.");

            var deserialized = SheetAction.FromJson(json)!;
            Assert.IsNotNull(deserialized.Step);
            Assert.AreEqual("transition", deserialized.Step.Type);
            Assert.AreEqual("vestiges", deserialized.Step.SlotGroup);
            Assert.AreEqual("empty", deserialized.Step.ToState);
            Assert.AreEqual("*", deserialized.Step.FromState);

            // Legacy keys "transition" and "pool_operation" are not read as Step
            var legacyJson = new JObject(
                new JProperty("name", "Legacy Action"),
                new JProperty("subsystem", "pact_magic"),
                new JProperty("transition", new JObject(
                    new JProperty("slot_group", "vestiges"),
                    new JProperty("to", "empty")
                )),
                new JProperty("pool_operation", new JObject(
                    new JProperty("pool", "catalyst"),
                    new JProperty("op", "consume"),
                    new JProperty("amount", 2)
                ))
            );
            var parsedLegacy = SheetAction.FromJson(legacyJson)!;
            Assert.IsNull(parsedLegacy.Step, "Legacy fallback keys must not populate Step.");
        }

        [TestMethod]
        public void SheetAction_WithDuration_RevertsTransitionStepSymmetrically() {
            var character = new Character();
            for (int i = 0; i < 8; i++) character.classLevels.Add("Binder");
            var session = new CharacterSession(character, new GameRulesCatalog());
            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_good_pact"
            });

            var action = new SheetAction {
                Name = "Temporary Vestige Corruption",
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Step = SubsystemStep.Transition("vestiges", "poor_pact", fromState: "good_pact")
            }.Duration("2 rounds");

            session.PerformAction(action);
            Assert.AreEqual("poor_pact", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);

            // Advance 1 round: still corrupt
            session.AdvanceTimeline(1);
            Assert.AreEqual("poor_pact", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);

            // Advance 1 more round: duration expires, reversion fires swapping from/to
            session.AdvanceTimeline(1);
            Assert.AreEqual("good_pact", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);
        }

        [TestMethod]
        public void SheetAction_WithDuration_RevertsPoolStepSymmetrically() {
            var catalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            var syntheticDef = new SubsystemDefinition("alchemy", "Alchemy");
            syntheticDef.Pools["heat"] = new PoolDefinition("heat", defaultCapacity: 10);
            catalog.SubsystemsMap["alchemy"] = syntheticDef;
            var session = new CharacterSession(new Character(), catalog);

            session.ExecuteSubsystemStep("alchemy", SubsystemStep.Pool("heat", "set", 5));

            var action = new SheetAction {
                Name = "Heat Surge",
                Subsystem = "alchemy",
                Step = SubsystemStep.Pool("heat", "consume", 3)
            }.Duration("3 rounds");

            session.PerformAction(action);
            Assert.AreEqual(2, session.GetSubsystemPoolValue("alchemy", "heat"));

            // Advance 2 rounds: still active
            session.AdvanceTimeline(2);
            Assert.AreEqual(2, session.GetSubsystemPoolValue("alchemy", "heat"));

            // Advance 1 more round to round 3: expiration reverts consume -> recharge
            session.AdvanceTimeline(1);
            Assert.AreEqual(5, session.GetSubsystemPoolValue("alchemy", "heat"));
        }

        [TestMethod]
        public void SheetAction_Revert_NonReversibleSteps_SetsStepToNull() {
            var assignAction = new SheetAction {
                Subsystem = "pact_magic",
                Step = SubsystemStep.Assign("vestiges", "assigned")
            };
            Assert.IsNull(assignAction.Revert().Step, "Assign step must revert to Step = null.");

            var verbAction = new SheetAction {
                Subsystem = "martial_maneuvers",
                Step = SubsystemStep.ElementVerb("expend")
            };
            Assert.IsNull(verbAction.Revert().Step, "ElementVerb step must revert to Step = null.");

            var transitionNoFrom = new SheetAction {
                Subsystem = "pact_magic",
                Step = SubsystemStep.Transition("vestiges", "empty", fromState: null)
            };
            Assert.IsNull(transitionNoFrom.Revert().Step, "Transition without FromState must revert to Step = null.");

            var transitionEmptyFrom = new SheetAction {
                Subsystem = "pact_magic",
                Step = SubsystemStep.Transition("vestiges", "empty", fromState: "")
            };
            Assert.IsNull(transitionEmptyFrom.Revert().Step, "Transition with empty FromState must revert to Step = null.");

            var poolSetAction = new SheetAction {
                Subsystem = "alchemy",
                Step = SubsystemStep.Pool("heat", "set", 5)
            };
            Assert.IsNull(poolSetAction.Revert().Step, "Pool set operation must revert to Step = null.");

            var nullStepAction = new SheetAction {
                Subsystem = "alchemy",
                Step = null
            };
            Assert.IsNull(nullStepAction.Revert().Step, "Null step must remain null on Revert().");
        }

        [TestMethod]
        public void SheetAction_Revert_ReversibleSteps_InvertsSymmetrically() {
            var transitionAction = new SheetAction {
                Name = "Corrupt Vestige",
                Subsystem = "pact_magic",
                Step = SubsystemStep.Transition(
                    slotGroup: "vestiges",
                    toState: "corrupt",
                    fromState: "pure",
                    selector: "first",
                    countExpression: "2",
                    onEmptyVerb: "warn")
            };
            var transitionRevert = transitionAction.Revert();
            Assert.IsNotNull(transitionRevert.Step);
            Assert.IsTrue(transitionRevert.Step.IsTransition);
            Assert.AreEqual("vestiges", transitionRevert.Step.SlotGroup);
            Assert.AreEqual("pure", transitionRevert.Step.ToState);
            Assert.AreEqual("corrupt", transitionRevert.Step.FromState);
            Assert.AreEqual("first", transitionRevert.Step.Selector);
            Assert.AreEqual("2", transitionRevert.Step.CountExpression);
            Assert.AreEqual("warn", transitionRevert.Step.OnEmptyVerb);

            var consumeAction = new SheetAction {
                Subsystem = "alchemy",
                Step = SubsystemStep.Pool("heat", "consume", 3)
            };
            var consumeRevert = consumeAction.Revert();
            Assert.IsNotNull(consumeRevert.Step);
            Assert.AreEqual("pool", consumeRevert.Step.Type);
            Assert.AreEqual("heat", consumeRevert.Step.PoolId);
            Assert.AreEqual("recharge", consumeRevert.Step.Op);
            Assert.AreEqual(3, consumeRevert.Step.Amount);

            var rechargeAction = new SheetAction {
                Subsystem = "alchemy",
                Step = SubsystemStep.Pool("heat", "recharge", 5)
            };
            var rechargeRevert = rechargeAction.Revert();
            Assert.IsNotNull(rechargeRevert.Step);
            Assert.AreEqual("pool", rechargeRevert.Step.Type);
            Assert.AreEqual("heat", rechargeRevert.Step.PoolId);
            Assert.AreEqual("consume", rechargeRevert.Step.Op);
            Assert.AreEqual(5, rechargeRevert.Step.Amount);
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void ActionEconomy_OutOfCombat_AllActionTypesUsable_AndNoConsumption() {
            var session = CreateTestSession();
            string[] types = { "std", "standard", "attack", "move", "full-round", "swift", "imm", "immediate", "free", "auto", "variable" };

            foreach (var type in types) {
                Assert.IsTrue(session.CanPayActionCost(type), $"Out of combat '{type}' should be usable.");
                Assert.IsFalse(session.ConsumeAction(type), $"Out of combat '{type}' should not consume allowances.");
            }
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void ActionEconomy_StandardMoveFullRoundSwiftFreeAutoVariable_UsabilityAndConsumption() {
            var session = CreateTestSession();
            session.StartCombat();

            // Off-turn: only immediate and auto are usable (and immediate is blocked while flat-footed)
            Assert.IsFalse(session.CanPayActionCost("std"));
            Assert.IsFalse(session.CanPayActionCost("attack"));
            Assert.IsFalse(session.CanPayActionCost("move"));
            Assert.IsFalse(session.CanPayActionCost("full-round"));
            Assert.IsFalse(session.CanPayActionCost("swift"));
            Assert.IsFalse(session.CanPayActionCost("free"));
            Assert.IsFalse(session.CanPayActionCost("variable"));
            Assert.IsTrue(session.CanPayActionCost("auto"));

            // Enter turn 1
            session.BeginTurn();
            Assert.IsTrue(session.CanPayActionCost("std"));
            Assert.IsTrue(session.CanPayActionCost("attack"));
            Assert.IsTrue(session.CanPayActionCost("move"));
            Assert.IsTrue(session.CanPayActionCost("full-round"));
            Assert.IsTrue(session.CanPayActionCost("swift"));
            Assert.IsTrue(session.CanPayActionCost("free"));
            Assert.IsTrue(session.CanPayActionCost("auto"));
            Assert.IsTrue(session.CanPayActionCost("variable"));

            // Move-for-standard fallback: first move takes MoveActions (1->0), second move takes StandardActions (1->0)
            Assert.IsTrue(session.ConsumeAction("move"));
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.StandardActions);
            Assert.IsFalse(session.CanPayActionCost("full-round"));
            Assert.IsTrue(session.CanPayActionCost("move"));

            Assert.IsTrue(session.ConsumeAction("move"));
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.IsFalse(session.CanPayActionCost("move"));
            Assert.IsFalse(session.CanPayActionCost("std"));

            // Non-locking execution at 0 remaining actions: ConsumeAction returns false, counts stay 0
            Assert.IsFalse(session.ConsumeAction("std"));
            Assert.IsFalse(session.ConsumeAction("move"));
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(0, session.Timeline.MoveActions);

            // Free / auto / variable consume nothing
            Assert.IsFalse(session.ConsumeAction("free"));
            Assert.IsFalse(session.ConsumeAction("auto"));
            Assert.IsFalse(session.ConsumeAction("variable"));

            // Swift consumes 1 swift
            Assert.IsTrue(session.ConsumeAction("swift"));
            Assert.AreEqual(0, session.Timeline.SwiftActions);
            Assert.IsFalse(session.CanPayActionCost("swift"));

            // EndTurn refreshes; full-round consumes both standard and move
            session.EndTurn();
            session.BeginTurn();
            Assert.IsTrue(session.CanPayActionCost("full-round"));
            Assert.IsTrue(session.ConsumeAction("full-round"));
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void ActionEconomy_ImmediateAction_BlockedWhenFlatFooted_AndBorrowsNextTurnsSwift() {
            var session = CreateTestSession();
            session.StartCombat();

            // Before round 1, character is flat-footed -> immediate is not usable
            Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.IsFalse(session.CanPayActionCost("imm"));
            Assert.IsFalse(session.CanPayActionCost("immediate"));

            // Round 1 BeginTurn clears flat-footed; EndTurn leaves character off-turn & not flat-footed
            session.BeginTurn();
            session.EndTurn();
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.IsTrue(session.CanPayActionCost("imm"));
            Assert.IsTrue(session.CanPayActionCost("immediate"));

            // Use immediate off-turn -> consumes swift (1->0)
            Assert.IsTrue(session.ConsumeAction("immediate"));
            Assert.AreEqual(0, session.Timeline.SwiftActions);
            Assert.IsFalse(session.CanPayActionCost("imm"));

            // BeginTurn does not refresh -> swift & immediate remain unusable on upcoming turn
            session.BeginTurn();
            Assert.IsFalse(session.CanPayActionCost("swift"));
            Assert.IsFalse(session.CanPayActionCost("imm"));

            // EndTurn refreshes -> immediate usable again
            session.EndTurn();
            Assert.IsTrue(session.CanPayActionCost("imm"));
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void SheetAction_ActionType_SerializesDeserializes_AndConsumesOnPerform() {
            var action = new SheetAction()
                .SetFlag("TestFlag")
                .WithActionType("std");

            var json = (JObject)action.ToJson();
            Assert.AreEqual("std", (string?)json["action_type"]);

            var parsed = SheetAction.FromJson(json)!;
            Assert.AreEqual("std", parsed.ActionType);

            var session = CreateTestSession();
            session.StartCombat();
            session.BeginTurn();
            Assert.IsTrue(parsed.IsUsable(session));

            session.PerformAction(parsed);
            Assert.IsTrue(session.HasFlag("TestFlag"));
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.IsFalse(parsed.IsUsable(session));

            // Non-locking: PerformAction still executes even when 0 standard actions remain
            var second = new SheetAction()
                .AdjustParam("TestParam", 2)
                .WithActionType("std");
            Assert.IsFalse(second.IsUsable(session));
            session.PerformAction(second);
            Assert.AreEqual(2, session.GetControllableParameters().First(p => p.Name == "TestParam").Value);
            Assert.AreEqual(0, session.Timeline.StandardActions);
        }
    }
}

