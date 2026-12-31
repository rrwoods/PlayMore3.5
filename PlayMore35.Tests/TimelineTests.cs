using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PlayMore35.Tests {
    [TestClass]
    public class TimelineTests {

        [TestMethod]
        public void Advance_IncrementsCurrentRound_AndProjectsCalendarDate() {
            var roundZero = new DateTime(612, 2, 28, 23, 59, 54); // Leap year 612
            var timeline = new Timeline();
            timeline.SetCampaignTime(roundZero);

            Assert.AreEqual(0L, timeline.CurrentRound);
            Assert.AreEqual(roundZero, timeline.CurrentTime);

            timeline.Advance(1);
            Assert.AreEqual(1L, timeline.CurrentRound);
            Assert.AreEqual(new DateTime(612, 2, 29, 0, 0, 0), timeline.CurrentTime);

            timeline.Advance(14400); // 1 full day across leap day
            Assert.AreEqual(14401L, timeline.CurrentRound);
            Assert.AreEqual(new DateTime(612, 3, 1, 0, 0, 0), timeline.CurrentTime);
            Assert.AreEqual(new DateTime(612, 2, 29, 0, 0, 0), timeline.GetTimeAtRound(1));
        }

        [TestMethod]
        public void AdvanceTo_UpdatesCurrentRound_AcrossMultiCenturyPre1900Spans() {
            var roundZero = new DateTime(1, 1, 1, 0, 0, 0);
            var timeline = new Timeline();
            timeline.SetCampaignTime(roundZero);

            var targetTime = new DateTime(1612, 5, 14, 20, 15, 0);
            TimelineAdvanceResult result = timeline.AdvanceTo(targetTime);

            Assert.IsNotNull(result);
            Assert.AreEqual(targetTime, timeline.CurrentTime);

            var maxTime = new DateTime(9999, 12, 31, 23, 59, 54);
            timeline.AdvanceTo(maxTime);
            Assert.AreEqual(maxTime, timeline.CurrentTime);
        }

        [TestMethod]
        public void AdvanceTo_ThrowsArgumentOutOfRange_WhenTargetTimePrecedesCurrentTime() {
            var timeline = new Timeline();
            timeline.SetCampaignTime(new DateTime(612, 5, 14, 20, 15, 0));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                timeline.AdvanceTo(new DateTime(612, 5, 14, 20, 14, 54))
            );
            Assert.AreEqual(0L, timeline.CurrentRound);
        }

        [TestMethod]
        public void SetCampaignTime_RebasesRoundZero_WhilePreservingCurrentRoundScheduledActionsAndParameters() {
            var initialRoundZero = new DateTime(2026, 10, 6, 20, 11, 30);
            var timeline = new Timeline();
            timeline.SetCampaignTime(initialRoundZero);
            timeline.Advance(5);
            timeline.StartCombat();
            timeline.EndCombat();
            timeline.Advance(28830);
            var catalog = new FakeRulesCatalog(inner: new PlayMore35.Rules.GameRulesCatalog());
            var dayAbility = new Effect("Day Ability");
            dayAbility.Text.Add(new Text {
                Category = Constants.ACTIONS,
                Description = "Daily.",
                Resource = new JObject { ["recharge"] = "1 day", ["uses"] = 3 } is var rj ? new ActionResource(rj) : null
            });
            catalog.ExternalEffectsMap["Day Ability"] = new ExternalEffect(new JObject { ["effect"] = dayAbility.ToJson() });

            var character = new Character { Timeline = timeline };
            character.externalEffects.Add("Day Ability");
            var session = new CharacterSession(character, catalog);
            session.SetParameter("Day Ability used", 2);

            var scheduled = new SheetAction { Name = "Unbind vestige slot 0" };
            session.Timeline.Schedule(scheduled, "1 day", session); // scheduled at 28835 + 14400 = 43235

            // Set campaign time to May 14, 612, 8:15:05 PM (quantizes to 8:15:00 PM)
            session.SetCampaignTime(new DateTime(612, 5, 14, 20, 15, 5));

            Assert.AreEqual(28835L, timeline.CurrentRound);
            Assert.AreEqual(new DateTime(612, 5, 14, 20, 15, 0), timeline.CurrentTime);
            Assert.AreEqual(new DateTime(612, 5, 12, 20, 11, 30), timeline.RoundZero);
            Assert.AreEqual(new DateTime(612, 5, 12, 20, 12, 0), timeline.EncounterStartTime);
            Assert.AreEqual(new DateTime(28835L * Timeline.TicksPerRound), timeline.MinCampaignTime);
            Assert.AreEqual(1, timeline.GetScheduledActions(43235).Count);
            Assert.AreEqual(2, session.GetControllableParameters().First(p => p.Name == "Day Ability used").Value, "SetCampaignTime must not reset periodic parameters.");

            var serialized = (JObject)timeline.ToJson();
            Assert.IsNull(serialized["encounter start time"], "Timeline JSON must omit redundant encounter start time.");
        }

        [TestMethod]
        public void SetCampaignTime_ThrowsArgumentOutOfRange_WhenRoundZeroWouldUnderflowOrExceedMax() {
            var timeline = new Timeline();
            timeline.SetCampaignTime(new DateTime(612, 5, 14, 0, 0, 0));
            timeline.Advance(10);

            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                timeline.SetCampaignTime(new DateTime(1, 1, 1, 0, 0, 54)) // 9 rounds after MinValue < 10 rounds needed
            );

            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                timeline.SetCampaignTime(new DateTime(9999, 12, 31, 23, 59, 55))
            );
        }

        [TestMethod]
        public void Advance_ZeroesPeriodicParameters_AcrossCadenceThresholds() {
            var roundZero = new DateTime(2026, 1, 1, 0, 0, 0); // Midnight Thursday
            var timeline = new Timeline();
            timeline.SetCampaignTime(roundZero);

            var catalog = new FakeRulesCatalog(inner: new PlayMore35.Rules.GameRulesCatalog());
            void AddPeriodic(string name, string recharge) {
                var eff = new Effect(name);
                eff.Text.Add(new Text {
                    Category = Constants.ACTIONS,
                    Description = name,
                    Resource = new ActionResource(new JObject { ["recharge"] = recharge, ["uses"] = 5 })
                });
                catalog.ExternalEffectsMap[name] = new ExternalEffect(new JObject { ["effect"] = eff.ToJson() });
            }
            AddPeriodic("Round Ability", "1 round");
            AddPeriodic("Min Ability", "1 minute");
            AddPeriodic("Hour Ability", "1 hour");
            AddPeriodic("Day Ability", "1 day");
            AddPeriodic("Week Ability", "1 week");

            var character = new Character { Timeline = timeline };
            character.externalEffects.AddRange(new[] { "Round Ability", "Min Ability", "Hour Ability", "Day Ability", "Week Ability" });
            var session = new CharacterSession(character, catalog);

            int GetParam(string name) => session.GetControllableParameters().First(p => p.Name == name).Value;

            session.SetParameter("Round Ability used", 3);
            session.SetParameter("Min Ability used", 3);
            session.SetParameter("Hour Ability used", 3);
            session.SetParameter("Day Ability used", 3);
            session.SetParameter("Week Ability used", 3);

            // 1. Advance 1 round (6s) -> only round parameter resets
            var resRound = session.AdvanceTimeline(1);
            Assert.AreEqual(0, GetParam("Round Ability used"));
            Assert.AreEqual(3, GetParam("Min Ability used"));
            Assert.AreEqual(3, GetParam("Hour Ability used"));
            Assert.AreEqual(3, GetParam("Day Ability used"));
            Assert.AreEqual(3, GetParam("Week Ability used"));
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, resRound.RefreshRequirement);

            // 2. Set round & minute param to 3, advance 9 rounds to reach 10 rounds (1 minute boundary)
            session.SetParameter("Round Ability used", 3);
            var resMin = session.AdvanceTimeline(9);
            Assert.AreEqual(0, GetParam("Round Ability used"));
            Assert.AreEqual(0, GetParam("Min Ability used"));
            Assert.AreEqual(3, GetParam("Hour Ability used"));
            Assert.AreEqual(3, GetParam("Day Ability used"));
            Assert.AreEqual(3, GetParam("Week Ability used"));
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, resMin.RefreshRequirement);

            // 3. Set minute & hour param to 3, advance 590 rounds to reach 600 rounds (1 hour boundary)
            session.SetParameter("Min Ability used", 3);
            session.AdvanceTimeline(590);
            Assert.AreEqual(0, GetParam("Min Ability used"));
            Assert.AreEqual(0, GetParam("Hour Ability used"));
            Assert.AreEqual(3, GetParam("Day Ability used"));
            Assert.AreEqual(3, GetParam("Week Ability used"));

            // 4. Set hour & day param to 3, advance 13800 rounds to reach 14400 rounds (1 day boundary)
            session.SetParameter("Hour Ability used", 3);
            session.AdvanceTimeline(13800);
            Assert.AreEqual(0, GetParam("Hour Ability used"));
            Assert.AreEqual(0, GetParam("Day Ability used"));
            Assert.AreEqual(3, GetParam("Week Ability used"));

            // 5. Set day & week param to 3, advance 86400 rounds to reach 100800 rounds (1 week boundary)
            session.SetParameter("Day Ability used", 3);
            session.AdvanceTimeline(86400);
            Assert.AreEqual(0, GetParam("Day Ability used"));
            Assert.AreEqual(0, GetParam("Week Ability used"));
        }

        [TestMethod]
        public void Character_DeserializesLegacyTimeJson_Seamlessly() {
            var roundZero = new DateTime(2026, 3, 15, 14, 30, 0);
            var characterJson = new JObject(
                new JProperty("name", "Odric"),
                new JProperty("gender", "Male"),
                new JProperty("alignment", "Chaotic Good"),
                new JProperty("race", "Human"),
                new JProperty("assigned", new JObject(
                    new JProperty("STR", 16), new JProperty("DEX", 14), new JProperty("CON", 14),
                    new JProperty("INT", 10), new JProperty("WIS", 12), new JProperty("CHA", 8)
                )),
                new JProperty("bonus languages", new JArray()),
                new JProperty("classes", new JArray("Binder")),
                new JProperty("incremented", new JObject()),
                new JProperty("hit die rolls", new JArray(8)),
                new JProperty("skill ranks", new JObject()),
                new JProperty("feats", new JArray()),
                new JProperty("transactions", new JArray()),
                new JProperty("inventory", new JObject()),
                new JProperty("equipped", new EquippedChoices().ToJson()),
                new JProperty("sessions", new JArray()),
                new JProperty("effects", new JArray()),
                new JProperty("subsystems", new JObject()),
                new JProperty("flag values", new JObject()),
                new JProperty("parameter values", new JObject()),
                new JProperty("time", new JObject(
                    new JProperty("round zero", roundZero.ToString("O")),
                    new JProperty("encounter start round", 5L),
                    new JProperty("current round", 42L),
                    new JProperty("combat", true),
                    new JProperty("scheduled actions", new JObject()),
                    new JProperty("encounter actions", new JArray())
                ))
            );

            var character = new Character(characterJson);
            Assert.IsNotNull(character.Timeline);
            Assert.AreEqual(42L, character.Timeline.CurrentRound);
            Assert.AreEqual(5L, character.Timeline.EncounterStartRound);
            Assert.IsTrue(character.Timeline.Combat);
            Assert.AreEqual(roundZero, character.Timeline.RoundZero);
            Assert.AreEqual(roundZero.AddSeconds(42 * 6), character.Timeline.CurrentTime);
        }

        [TestMethod]
        public void Timeline_ActiveActions_YieldsAcrossScheduledAndEncounterActions_AllocationFree() {
            var timeline = new Timeline();
            var schedAction1 = new SheetAction { Name = "Sched1" };
            var schedAction2 = new SheetAction { Name = "Sched2" };
            var encounterAction = new SheetAction { Name = "Enc1" };

            timeline.Schedule(schedAction1, "1 round");
            timeline.Schedule(schedAction2, "2 rounds");
            timeline.Schedule(encounterAction, "1 encounter");

            Assert.AreEqual(2, timeline.ScheduledActionCount);
            Assert.AreEqual(1, timeline.GetScheduledActions(1).Count);
            Assert.AreSame(schedAction1, timeline.GetScheduledActions(1)[0]);
            Assert.AreEqual(1, timeline.GetScheduledActions(2).Count);
            Assert.AreSame(schedAction2, timeline.GetScheduledActions(2)[0]);
            Assert.AreEqual(0, timeline.GetScheduledActions(99).Count);

            var active = timeline.ActiveActions.ToList();
            Assert.AreEqual(3, active.Count);
            CollectionAssert.Contains(active, schedAction1);
            CollectionAssert.Contains(active, schedAction2);
            CollectionAssert.Contains(active, encounterAction);
        }

        [TestMethod]
        public void CombatLifecycle_DispatchesStartRoundEndAndTenRoundOoc_ToActiveSubsystems() {
            var def = new SubsystemDefinition("lc_test", "Lifecycle Test");
            def.Pools["ticks"] = new PoolDefinition("ticks", capacityStat: "max_ticks", defaultCapacity: 100);
            def.SlotGroups["slots"] = new SlotGroupDefinition(
                name: "slots",
                capacityStat: "max_slots",
                states: new[] { "ready", "spent", "started" },
                defaultState: "ready");
            def.Verbs["mark_start"] = new List<SubsystemStep> {
                SubsystemStep.Transition("slots", "started", fromState: "*", selector: "all")
            };
            def.Verbs["tick_round"] = new List<SubsystemStep> {
                SubsystemStep.Pool("ticks", "consume", 1)
            };
            def.Verbs["reset_end"] = new List<SubsystemStep> {
                SubsystemStep.Transition("slots", "ready", fromState: "*", selector: "all")
            };
            def.Lifecycle["on_combat_start"] = "mark_start";
            def.Lifecycle["on_combat_round"] = "tick_round";
            def.Lifecycle["on_combat_end"] = "reset_end";
            def.Elements["Item1"] = new SubsystemElement { Name = "Item1" };
            var catalog = new FakeRulesCatalog(inner: new PlayMore35.Rules.GameRulesCatalog());
            catalog.SubsystemsMap["lc_test"] = def;
            var character = new Character();
            character.paramValues["max_ticks"] = 100;
            character.paramValues["max_slots"] = 1;
            var session = new CharacterSession(character, catalog);

            session.ExecuteSubsystemStep("lc_test", SubsystemStep.Assign("slots", "ready"), new SubsystemTarget(slotIndex: 0, element: "Item1"));

            // StartCombat -> dispatches on_combat_start -> FullReload
            var startRes = session.StartCombat();
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, startRes.RefreshRequirement);
            Assert.AreEqual("started", session.GetSubsystemSlot("lc_test", "slots", 0)?.State);

            // Advance 3 rounds in combat -> dispatches on_combat_round 3 times -> RecomputeDerived
            var roundRes = session.AdvanceTimeline(3);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, roundRes.RefreshRequirement);
            Assert.AreEqual(97, session.GetSubsystemPoolValue("lc_test", "ticks"));

            // EndCombat -> dispatches on_combat_end -> FullReload
            session.ExecuteSubsystemStep("lc_test", SubsystemStep.Assign("slots", "spent"), new SubsystemTarget(slotIndex: 0, element: "Item1"));
            var endRes = session.EndCombat();
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, endRes.RefreshRequirement);
            Assert.AreEqual("ready", session.GetSubsystemSlot("lc_test", "slots", 0)?.State);

            // Out of combat: < 10 rounds does not trigger on_combat_end
            session.ExecuteSubsystemStep("lc_test", SubsystemStep.Assign("slots", "spent"), new SubsystemTarget(slotIndex: 0, element: "Item1"));
            var ooc9 = session.AdvanceTimeline(9);
            Assert.AreEqual("spent", session.GetSubsystemSlot("lc_test", "slots", 0)?.State);
            Assert.AreEqual(TimelineRefreshRequirement.None, ooc9.RefreshRequirement);

            // Reaching 10+ rounds out of combat triggers on_combat_end once
            var ooc1 = session.AdvanceTimeline(1);
            Assert.AreEqual("ready", session.GetSubsystemSlot("lc_test", "slots", 0)?.State);
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, ooc1.RefreshRequirement);

            // Single Advance(10) out of combat also triggers on_combat_end once
            session.ExecuteSubsystemStep("lc_test", SubsystemStep.Assign("slots", "spent"), new SubsystemTarget(slotIndex: 0, element: "Item1"));
            var ooc10 = session.AdvanceTimeline(10);
            Assert.AreEqual("ready", session.GetSubsystemSlot("lc_test", "slots", 0)?.State);
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, ooc10.RefreshRequirement);
        }

        [TestMethod]
        public void Timeline_ToJsonAndConstructor_RoundTripsIsInTurn() {
            var timeline = new Timeline();
            timeline.StartCombat();
            Assert.IsFalse(timeline.IsInTurn);

            var offTurnCopy = new Timeline((JObject)timeline.ToJson());
            Assert.IsTrue(offTurnCopy.Combat);
            Assert.IsFalse(offTurnCopy.IsInTurn);

            timeline.BeginTurn();
            Assert.IsTrue(timeline.IsInTurn);

            var inTurnCopy = new Timeline((JObject)timeline.ToJson());
            Assert.IsTrue(inTurnCopy.Combat);
            Assert.IsTrue(inTurnCopy.IsInTurn);
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void CanPayActionCost_And_ConsumeAction_ShareCanonicalActionTypeNormalization() {
            // Standard aliases ("std", "standard", "attack", mixed case / whitespace)
            foreach (string alias in new[] { "std", "standard", "attack", " STD ", "Attack" }) {
                var timeline = new Timeline();
                timeline.StartCombat();
                timeline.BeginTurn();
                Assert.IsTrue(timeline.CanPayActionCost(alias), $"Expected '{alias}' to be payable on-turn.");
                Assert.IsTrue(timeline.ConsumeAction(alias), $"Expected '{alias}' to consume standard action.");
                Assert.AreEqual(0, timeline.StandardActions, $"Expected '{alias}' to decrement StandardActions.");
                Assert.IsFalse(timeline.CanPayActionCost(alias), $"Expected '{alias}' to be unpayable after spending standard.");
            }

            // Immediate aliases ("imm", "immediate", mixed case / whitespace)
            foreach (string alias in new[] { "imm", "immediate", " IMM ", "Immediate" }) {
                var timeline = new Timeline();
                timeline.StartCombat();
                Assert.IsTrue(timeline.CanPayActionCost(alias), $"Expected '{alias}' to be payable off-turn when not flat-footed.");
                Assert.IsTrue(timeline.ConsumeAction(alias), $"Expected '{alias}' to consume swift action.");
                Assert.AreEqual(0, timeline.SwiftActions, $"Expected '{alias}' to decrement SwiftActions.");
                Assert.IsFalse(timeline.CanPayActionCost(alias), $"Expected '{alias}' to be unpayable after spending swift.");
            }

            // Free / variable aliases (payable on-turn, non-consuming)
            var freeTimeline = new Timeline();
            freeTimeline.StartCombat();
            freeTimeline.BeginTurn();
            foreach (string alias in new[] { "free", "variable", " Free ", "VARIABLE" }) {
                Assert.IsTrue(freeTimeline.CanPayActionCost(alias), $"Expected '{alias}' to be payable on-turn.");
                Assert.IsFalse(freeTimeline.ConsumeAction(alias), $"Expected '{alias}' not to consume allowances.");
            }
            Assert.AreEqual(1, freeTimeline.StandardActions);
            Assert.AreEqual(1, freeTimeline.MoveActions);
            Assert.AreEqual(1, freeTimeline.SwiftActions);

            // Non-cost aliases (payable even off-turn, non-consuming)
            freeTimeline.EndTurn();
            foreach (string? alias in new[] { null, "", "   ", "auto", "not-an-action", "AUTO", " Not-An-Action " }) {
                Assert.IsTrue(freeTimeline.CanPayActionCost(alias), $"Expected '{alias}' to always be payable.");
                Assert.IsFalse(freeTimeline.ConsumeAction(alias), $"Expected '{alias}' not to consume allowances.");
            }
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void CanPayActionCost_OffTurnImmediateAndOnTurnRules_BehaveConsistently() {
            var catalog = new FakeRulesCatalog(inner: new PlayMore35.Rules.GameRulesCatalog());
            var session = new CharacterSession(new Character(), catalog);
            var timeline = session.Timeline;

            // StartCombat: off-turn and flat-footed -> immediate unavailable, on-turn actions unavailable
            session.StartCombat();
            Assert.IsFalse(timeline.IsInTurn);
            Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.IsFalse(timeline.CanPayActionCost("immediate", session));
            Assert.IsFalse(timeline.CanPayActionCost("imm", session));
            Assert.IsFalse(timeline.CanPayActionCost("swift", session));
            Assert.IsFalse(timeline.CanPayActionCost("standard", session));
            Assert.IsFalse(timeline.CanPayActionCost("move", session));
            Assert.IsFalse(timeline.CanPayActionCost("full-round", session));
            Assert.IsFalse(timeline.CanPayActionCost("free", session));

            // BeginTurn clears flat-footed; EndTurn leaves off-turn & not flat-footed
            session.BeginTurn();
            Assert.IsTrue(timeline.CanPayActionCost("swift", session));
            Assert.IsTrue(timeline.CanPayActionCost("standard", session));
            Assert.IsTrue(timeline.CanPayActionCost("move", session));
            Assert.IsTrue(timeline.CanPayActionCost("full-round", session));
            Assert.IsTrue(timeline.CanPayActionCost("free", session));
            Assert.IsTrue(timeline.CanPayActionCost("immediate", session));

            session.EndTurn();
            Assert.IsFalse(timeline.IsInTurn);
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.IsTrue(timeline.SwiftActions >= 1);
            Assert.IsTrue(timeline.CanPayActionCost("immediate", session));
            Assert.IsFalse(timeline.CanPayActionCost("swift", session));
            Assert.IsFalse(timeline.CanPayActionCost("standard", session));
            Assert.IsFalse(timeline.CanPayActionCost("move", session));
            Assert.IsFalse(timeline.CanPayActionCost("full-round", session));
            Assert.IsFalse(timeline.CanPayActionCost("free", session));

            // Spending swift/immediate makes off-turn immediate unavailable
            Assert.IsTrue(timeline.ConsumeAction("immediate", session));
            Assert.AreEqual(0, timeline.SwiftActions);
            Assert.IsFalse(timeline.CanPayActionCost("immediate", session));
        }

        // Source: Rules Compendium, p. 7
        [TestMethod]
        public void ConsumeAction_RemainsNonBlocking_WhenCanPayActionCostIsFalse() {
            var catalog = new FakeRulesCatalog(inner: new PlayMore35.Rules.GameRulesCatalog());
            var session = new CharacterSession(new Character(), catalog);
            var timeline = session.Timeline;

            // 1. Flat-footed off-turn: CanPayActionCost("immediate") is false, ConsumeAction still decrements SwiftActions
            session.StartCombat();
            Assert.IsFalse(timeline.CanPayActionCost("immediate", session));
            Assert.IsTrue(timeline.ConsumeAction("immediate", session));
            Assert.AreEqual(0, timeline.SwiftActions);

            // 2. Off-turn standard/move: CanPayActionCost is false, ConsumeAction still decrements available counts
            Assert.IsFalse(timeline.CanPayActionCost("standard", session));
            Assert.IsTrue(timeline.ConsumeAction("standard", session));
            Assert.AreEqual(0, timeline.StandardActions);

            Assert.IsFalse(timeline.CanPayActionCost("move", session));
            Assert.IsTrue(timeline.ConsumeAction("move", session));
            Assert.AreEqual(0, timeline.MoveActions);

            // 3. Partial full-round (only MoveActions remaining): CanPayActionCost is false, ConsumeAction consumes MoveActions
            session.BeginTurn();
            session.EndTurn();
            session.BeginTurn();
            Assert.IsTrue(timeline.ConsumeAction("standard", session));
            Assert.IsFalse(timeline.CanPayActionCost("full-round", session));
            Assert.IsTrue(timeline.ConsumeAction("full-round", session));
            Assert.AreEqual(0, timeline.StandardActions);
            Assert.AreEqual(0, timeline.MoveActions);

            // 4. Already spent (0 remaining): ConsumeAction returns false without throwing or going negative
            Assert.IsTrue(timeline.ConsumeAction("swift", session));
            Assert.IsFalse(timeline.ConsumeAction("standard", session));
            Assert.IsFalse(timeline.ConsumeAction("move", session));
            Assert.IsFalse(timeline.ConsumeAction("swift", session));
            Assert.AreEqual(0, timeline.StandardActions);
            Assert.AreEqual(0, timeline.MoveActions);
            Assert.AreEqual(0, timeline.SwiftActions);
        }
    }
}
