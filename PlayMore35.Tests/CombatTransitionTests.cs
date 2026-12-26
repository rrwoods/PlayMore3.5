using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using System.Linq;

namespace PlayMore35.Tests {
    [TestClass]
    public class CombatTransitionTests {
        private static CharacterSession CreateSessionWithEncounterBuff() {
            var catalog = new FakeRulesCatalog(inner: new GameRulesCatalog());
            var eff = new Effect("Encounter Ability");
            eff.Text.Add(new Text {
                Category = Constants.ACTIONS,
                Description = "Per-encounter ability.",
                Resource = new ActionResource(new JObject { ["recharge"] = "encounter", ["uses"] = 5 })
            });
            catalog.ExternalEffectsMap["Encounter Ability"] = new ExternalEffect(new JObject { ["effect"] = eff.ToJson() });
            catalog.ExternalEffectsMap["Encounter Buff Tracker"] = new ExternalEffect(new JObject
            {
                ["effect"] = new Effect("Encounter Buff Tracker").ToJson(),
                ["flags"] = new JArray { new FlagDefinition("EncounterBuffEnded").ToJson() }
            });

            var character = new Character();
            character.externalEffects.Add("Encounter Ability");
            character.externalEffects.Add("Encounter Buff Tracker");
            return new CharacterSession(character, catalog);
        }

        [TestMethod]
        public void StartCombat_SwitchesCombatMode_AndInitializesEncounterTiming() {
            var session = CreateSessionWithEncounterBuff();
            session.AdvanceTimeline(10); // round 10

            Assert.IsFalse(session.Timeline.Combat);

            var result = session.StartCombat();

            Assert.IsTrue(session.Timeline.Combat);
            Assert.AreEqual(10L, session.Timeline.EncounterStartRound);
            Assert.AreEqual(session.Timeline.CurrentTime, session.Timeline.EncounterStartTime);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, result.RefreshRequirement);

            // Repeated call is no-op
            var secondResult = session.StartCombat();
            Assert.AreEqual(TimelineRefreshRequirement.None, secondResult.RefreshRequirement);
        }

        [TestMethod]
        public void EndCombat_SwitchesCombatMode_ZeroesEncounterParameters_AndExecutesEncounterActions() {
            var session = CreateSessionWithEncounterBuff();
            session.StartCombat();

            session.SetParameter("Encounter Ability used", 5);

            var encounterAction = new SheetAction()
                .Duration("encounter")
                .AndThen(new SheetAction().SetFlag("EncounterBuffEnded"));

            session.PerformAction(encounterAction);

            Assert.AreEqual(5, session.GetControllableParameters().First(p => p.Name == "Encounter Ability used").Value);
            Assert.IsFalse(session.HasFlag("EncounterBuffEnded"));

            var endResult = session.EndCombat();

            Assert.IsFalse(session.Timeline.Combat);
            Assert.AreEqual(0, session.GetControllableParameters().First(p => p.Name == "Encounter Ability used").Value);
            Assert.IsTrue(session.HasFlag("EncounterBuffEnded"));
            Assert.AreEqual(1, endResult.ExpiredActions.Count);
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, endResult.RefreshRequirement);

            // Repeated call is no-op
            var secondResult = session.EndCombat();
            Assert.AreEqual(TimelineRefreshRequirement.None, secondResult.RefreshRequirement);
        }

        // Source: Rules Compendium, p. 70
        [TestMethod]
        public void StartCombat_SetsOffTurnAndFlatFooted_ScheduledToClearInOneRound() {
            var session = CreateSessionWithEncounterBuff();
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.IsFalse(session.Timeline.IsInTurn);

            session.StartCombat();

            Assert.IsTrue(session.Timeline.Combat);
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.AreEqual(1, session.Timeline.GetScheduledActions(session.Timeline.CurrentRound + 1).Count);
        }

        // Source: Rules Compendium, p. 70
        [TestMethod]
        public void BeginTurn_EndTurn_Lifecycle_AdvancesRounds_AndClearsFlatFootedOnRound1() {
            var session = CreateSessionWithEncounterBuff();
            session.StartCombat();

            Assert.AreEqual(0L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));

            // Round 1 BeginTurn: advances 1 round, enters turn, clears flat-footed
            var begin1 = session.BeginTurn();
            Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.IsTrue(session.Timeline.IsInTurn);
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, begin1.RefreshRequirement);

            // Repeated BeginTurn while already in turn is no-op
            var repeatBegin = session.BeginTurn();
            Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.AreEqual(TimelineRefreshRequirement.None, repeatBegin.RefreshRequirement);

            // EndTurn: exits turn without advancing round
            var end1 = session.EndTurn();
            Assert.AreEqual(1L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.AreEqual(TimelineRefreshRequirement.None, end1.RefreshRequirement);

            // Repeated EndTurn while already off-turn is no-op
            var repeatEnd = session.EndTurn();
            Assert.AreEqual(TimelineRefreshRequirement.None, repeatEnd.RefreshRequirement);

            // Round 2 BeginTurn: advances to round 2, enters turn
            session.BeginTurn();
            Assert.AreEqual(2L, session.Timeline.CurrentRound - session.Timeline.EncounterStartRound);
            Assert.IsTrue(session.Timeline.IsInTurn);

            // EndCombat clears turn state
            session.EndCombat();
            Assert.IsFalse(session.Timeline.Combat);
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
        }

        // Source: Rules Compendium, p. 70
        [TestMethod]
        public void EndCombat_BeforeFirstTurn_ClearsFlatFootedAndTurnState() {
            var session = CreateSessionWithEncounterBuff();
            session.StartCombat();
            Assert.IsTrue(session.HasFlag(Constants.FLAT_FOOTED));

            session.EndCombat();

            Assert.IsFalse(session.Timeline.Combat);
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));
        }
    }
}
