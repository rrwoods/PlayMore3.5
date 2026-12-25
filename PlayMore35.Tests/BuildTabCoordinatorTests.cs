using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class BuildTabCoordinatorTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void BindSession_ProjectsIdentityAndAvailableRaces_AndRoutesEditsWithCharacterStateRefresh() {
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator();
            var refreshScopes = new List<RefreshScope>();
            int stateChangedCount = 0;

            coordinator.RefreshRequested += scope => refreshScopes.Add(scope);
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            coordinator.BindSession(session);

            Assert.AreSame(session, coordinator.Session);
            Assert.AreEqual("", coordinator.Name);
            Assert.AreEqual("", coordinator.Alignment);
            Assert.AreEqual("", coordinator.Gender);
            Assert.AreEqual("", coordinator.Race);
            CollectionAssert.AreEqual(
                catalog.Races.Keys.OrderBy(r => r).ToList(),
                coordinator.AvailableRaces.ToList()
            );
            CollectionAssert.AreEqual(new[] { RefreshScope.CharacterState }, refreshScopes);
            Assert.AreEqual(0, stateChangedCount);

            refreshScopes.Clear();

            coordinator.SetName("Odric");
            coordinator.SetAlignment("Lawful Good");
            coordinator.SetGender("Male");
            coordinator.SetRace("Human");

            Assert.AreEqual("Odric", session.Character.name);
            Assert.AreEqual("Lawful Good", session.Character.alignment);
            Assert.AreEqual("Male", session.Character.gender);
            Assert.AreEqual("Human", session.Character.race);
            Assert.AreEqual(4, refreshScopes.Count);
            Assert.IsTrue(refreshScopes.All(s => s == RefreshScope.CharacterState));
            Assert.AreEqual(4, stateChangedCount);
        }

        [TestMethod]
        public void AbilityScores_ProjectsAssignedRacialAndTotal_AndRoutesEditsThroughSession() {
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator(session);
            var refreshScopes = new List<RefreshScope>();
            int stateChangedCount = 0;

            coordinator.RefreshRequested += scope => refreshScopes.Add(scope);
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            coordinator.SetRace("Elf");
            Assert.IsTrue(coordinator.SetAssignedAbilityScore(Constants.STR, "14"));
            Assert.IsTrue(coordinator.SetAssignedAbilityScore(Constants.DEX, "16"));
            Assert.IsTrue(coordinator.SetAssignedAbilityScore(Constants.CON, "12"));

            Assert.AreEqual(14, coordinator.GetAssignedAbilityScore(Constants.STR));
            Assert.AreEqual(0, coordinator.GetRacialAbilityModifier(Constants.STR));
            Assert.AreEqual("", coordinator.GetRacialAbilityModifierText(Constants.STR));
            Assert.AreEqual(14, coordinator.GetTotalAbilityScore(Constants.STR));

            Assert.AreEqual(16, coordinator.GetAssignedAbilityScore(Constants.DEX));
            Assert.AreEqual(2, coordinator.GetRacialAbilityModifier(Constants.DEX));
            Assert.AreEqual("+2", coordinator.GetRacialAbilityModifierText(Constants.DEX));
            Assert.AreEqual(18, coordinator.GetTotalAbilityScore(Constants.DEX));

            Assert.AreEqual(12, coordinator.GetAssignedAbilityScore(Constants.CON));
            Assert.AreEqual(-2, coordinator.GetRacialAbilityModifier(Constants.CON));
            Assert.AreEqual("–2", coordinator.GetRacialAbilityModifierText(Constants.CON));
            Assert.AreEqual(10, coordinator.GetTotalAbilityScore(Constants.CON));

            Assert.IsFalse(coordinator.SetAssignedAbilityScore(Constants.STR, "invalid"));
            Assert.AreEqual(0, session.Character.assignedAbilityScores[Constants.STR]);
            Assert.AreEqual(5, refreshScopes.Count);
            Assert.IsTrue(refreshScopes.All(s => s == RefreshScope.CharacterState));
            Assert.AreEqual(5, stateChangedCount);
        }

        [TestMethod]
        public void XpSummary_ProjectsTotalAndNextLevelText_AndXpOnlyScopeDoesNotEmitCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator(session);
            var refreshScopes = new List<RefreshScope>();
            int stateChangedCount = 0;

            coordinator.RefreshRequested += scope => refreshScopes.Add(scope);
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            Assert.AreEqual(0, coordinator.TotalExperience);
            Assert.AreEqual(1000, coordinator.ExperienceToNextLevel);
            Assert.AreEqual("0 XP · 1,000 to Lv 2", coordinator.XpPillText);

            session.AddXpSession(new XpSessionEntry(1200, "Quest", 1L, new DateTime(2026, 1, 1)));
            coordinator.NotifySessionChanged(RefreshScope.XpOnly);

            Assert.AreEqual(1200, coordinator.TotalExperience);
            Assert.IsTrue(coordinator.ExperienceToNextLevel <= 0);
            Assert.AreEqual("1,200 XP · Level Up!", coordinator.XpPillText);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly }, refreshScopes);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void RefreshFromSession_FansOutCharacterStateWithoutRaisingCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator(session);
            var refreshScopes = new List<RefreshScope>();
            int stateChangedCount = 0;

            coordinator.RefreshRequested += scope => refreshScopes.Add(scope);
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            coordinator.RefreshFromSession();

            CollectionAssert.AreEqual(new[] { RefreshScope.CharacterState }, refreshScopes);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void XpSessionLog_AddAndRemove_UpdatesSessionAndFansOutXpOnlyWithoutCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator(session);
            var refreshScopes = new List<RefreshScope>();
            int stateChangedCount = 0;

            coordinator.RefreshRequested += scope => refreshScopes.Add(scope);
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            Assert.IsFalse(coordinator.TryAddXpSession("not-a-number", "Invalid", new DateTime(2026, 3, 1)));
            Assert.AreEqual(0, coordinator.XpSessions.Count);
            Assert.AreEqual(0, refreshScopes.Count);

            Assert.IsTrue(coordinator.TryAddXpSession("600", "Goblin ambush", new DateTime(2026, 3, 1)));
            Assert.IsTrue(coordinator.TryAddXpSession("500", "Bridge troll", new DateTime(2026, 3, 2)));

            Assert.AreEqual(2, coordinator.XpSessions.Count);
            Assert.AreEqual(1100, coordinator.TotalExperience);
            Assert.AreEqual("1,100 XP · Level Up!", coordinator.XpPillText);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly, RefreshScope.XpOnly }, refreshScopes);
            Assert.AreEqual(0, stateChangedCount);

            var firstEntry = coordinator.XpSessions[0];
            coordinator.RemoveXpSession(firstEntry);

            Assert.AreEqual(1, coordinator.XpSessions.Count);
            Assert.AreEqual(500, coordinator.TotalExperience);
            Assert.AreEqual("500 XP · 500 to Lv 2", coordinator.XpPillText);
            CollectionAssert.AreEqual(new[] { RefreshScope.XpOnly, RefreshScope.XpOnly, RefreshScope.XpOnly }, refreshScopes);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void RightPaneModeAndSelectedLevel_ToggleAndSelectWithoutRaisingCharacterStateChanged() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddLevel();
            var coordinator = new BuildTabCoordinator(session);
            var refreshScopes = new List<RefreshScope>();
            int stateChangedCount = 0;

            coordinator.RefreshRequested += scope => refreshScopes.Add(scope);
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            Assert.AreEqual(RightPaneMode.Details, coordinator.RightPaneMode);
            Assert.AreEqual(0, coordinator.SelectedLevelIndex);

            coordinator.SetRightPaneMode(RightPaneMode.Skills);
            Assert.AreEqual(RightPaneMode.Skills, coordinator.RightPaneMode);

            coordinator.SelectLevel(1);
            Assert.AreEqual(1, coordinator.SelectedLevelIndex);

            coordinator.SelectLevel(99);
            Assert.AreEqual(1, coordinator.SelectedLevelIndex);

            Assert.AreEqual(2, refreshScopes.Count);
            Assert.AreEqual(0, stateChangedCount);
        }

        [TestMethod]
        public void AddLevel_AutoAdvancesSelectedLevelIndexAndPreservesRightPaneMode() {
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator(session);
            coordinator.SetRightPaneMode(RightPaneMode.Skills);

            int stateChangedCount = 0;
            coordinator.CharacterStateChanged += (s, e) => stateChangedCount++;

            Assert.AreEqual(1, coordinator.CurrentLevelCount);
            Assert.AreEqual(0, coordinator.SelectedLevelIndex);

            coordinator.AddLevel();

            Assert.AreEqual(2, coordinator.CurrentLevelCount);
            Assert.AreEqual(1, coordinator.SelectedLevelIndex);
            Assert.AreEqual(RightPaneMode.Skills, coordinator.RightPaneMode);
            Assert.AreEqual(1, stateChangedCount);
        }

        [TestMethod]
        public void LevelHeaderEdits_RouteClassHpAndAbilityIncrementThroughSession() {
            var session = new CharacterSession(new Character(), catalog);
            session.AddLevel();
            session.AddLevel();
            session.AddLevel(); // 4 levels total; level 4 (index 3) is ability increment eligible
            var coordinator = new BuildTabCoordinator(session);

            coordinator.SelectLevel(3);
            coordinator.SetClassLevel(3, "Fighter");
            coordinator.SetRolledHp(3, "9");
            coordinator.SetAbilityIncrement(3, Constants.STR);

            var projection = coordinator.GetLevelRow(3);
            Assert.AreEqual(4, projection.LevelNumber);
            Assert.AreEqual("Fighter", projection.ClassName);
            Assert.AreEqual("d10", projection.HitDieLabel);
            Assert.AreEqual(9, projection.RolledHp);
            Assert.IsTrue(projection.IsAbilityIncrementEligible);
            Assert.AreEqual(Constants.STR, projection.AbilityIncrement);
            Assert.AreEqual("Fighter", session.Character.classLevels[3]);
            Assert.AreEqual(9, session.Character.rolledHitDice[3]);
            Assert.AreEqual(Constants.STR, session.Character.abilityScoreIncrements[4]);
        }

        [TestMethod]
        public void SkillEdits_AddSkillAndUpdateRanksAndRemainingPoints() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetAssignedAbilityScore(Constants.INT, 10);
            session.SetClassLevel(0, "Fighter");
            var coordinator = new BuildTabCoordinator(session);

            Assert.IsTrue(coordinator.AddSkill(Constants.CLIMB));
            Assert.IsFalse(coordinator.AddSkill(Constants.CLIMB));
            CollectionAssert.Contains(coordinator.ActiveSkills.ToList(), Constants.CLIMB);

            int initialRemaining = coordinator.GetLevelRow(0).RemainingSkillPoints;
            coordinator.SetSkillRanks(Constants.CLIMB, 0, 3);

            Assert.AreEqual(3, coordinator.GetSkillRanks(Constants.CLIMB, 0));
            Assert.IsTrue(coordinator.IsClassSkill(Constants.CLIMB, 0));
            Assert.AreEqual(initialRemaining - 3, coordinator.GetLevelRow(0).RemainingSkillPoints);
        }

        [TestMethod]
        public void BuildTabCalculations_ComputeScoresModifiersAndTotalHpFromPhysicalStateWithoutRecalculate() {
            var beltEffect = new Effect("Belt of Giant Strength")
                .AddModifier(Constants.STR_SCORE, new Modifier(4, "enhancement"));
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Belt of Giant Strength"] = new Item(ItemSlotKind.WAIST, beltEffect, "+4 enhancement bonus to Strength", weight: 1);

            var session = new CharacterSession(new Character(), fakeCatalog);
            session.AddLocation("Pack");
            session.AddItem("Pack", "Belt of Giant Strength");
            session.Equip("Pack", EquipmentSlot.Waist, "Belt of Giant Strength");

            session.DeferRecalculation = true;
            var coordinator = new BuildTabCoordinator(session);

            coordinator.SetRace("elf");
            coordinator.SetAssignedAbilityScore(Constants.STR, "14");
            coordinator.SetAssignedAbilityScore(Constants.DEX, "16");
            coordinator.SetAssignedAbilityScore(Constants.CON, "14");
            coordinator.AddLevel();
            coordinator.AddLevel();
            coordinator.AddLevel(); // 4 levels
            coordinator.SetAbilityIncrement(3, Constants.STR);
            coordinator.SetRolledHp(0, "10");
            coordinator.SetRolledHp(1, "6");

            // Build tab must show base + racial + level (ignoring equipped +4 STR belt and stale DynamicState).
            Assert.AreEqual(15, coordinator.GetTotalAbilityScore(Constants.STR));
            Assert.AreEqual(2, coordinator.GetAbilityModifier(Constants.STR));
            Assert.AreEqual("+2", coordinator.GetAbilityModifierText(Constants.STR));

            Assert.AreEqual(18, coordinator.GetTotalAbilityScore(Constants.DEX));
            Assert.AreEqual(4, coordinator.GetAbilityModifier(Constants.DEX));

            Assert.AreEqual(12, coordinator.GetTotalAbilityScore(Constants.CON));
            Assert.AreEqual(1, coordinator.ConModifier);
            Assert.AreEqual(18, coordinator.TotalHp);

            // Even after flushing Recalculate (so DynamicState STR is 19), Build tab still shows 15.
            session.FlushRecalculation();
            Assert.AreEqual(19, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(15, coordinator.GetTotalAbilityScore(Constants.STR));
        }
    }
}
