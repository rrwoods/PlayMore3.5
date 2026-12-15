using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class CharacterSheetPresenterTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void Identity_ProjectsAndRoutesEditsThroughSession() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            Assert.AreEqual("", presenter.Name);
            Assert.AreEqual("", presenter.Alignment);
            Assert.AreEqual("", presenter.Gender);
            Assert.IsTrue(presenter.AvailableRaces.Count > 0);
            CollectionAssert.AreEqual(
                catalog.Races.Keys.OrderBy(r => r).ToList(),
                presenter.AvailableRaces.ToList()
            );

            presenter.SetName("Odric");
            presenter.SetAlignment("Lawful Good");
            presenter.SetGender("Male");
            presenter.SetRace("Human");

            Assert.AreEqual("Odric", presenter.Name);
            Assert.AreEqual("Lawful Good", presenter.Alignment);
            Assert.AreEqual("Male", presenter.Gender);
            Assert.AreEqual("Human", presenter.Race);

            Assert.AreEqual("Odric", session.Character.name);
            Assert.AreEqual("Lawful Good", session.Character.alignment);
            Assert.AreEqual("Male", session.Character.gender);
            Assert.AreEqual("Human", session.Character.race);
        }

        [TestMethod]
        public void AbilityScores_ProjectsAssignedRacialAndTotalAndRoutesEdits() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            presenter.SetRace("Elf");
            Assert.IsTrue(presenter.SetAssignedAbilityScore(Constants.STR, "14"));
            Assert.IsTrue(presenter.SetAssignedAbilityScore(Constants.DEX, "16"));
            Assert.IsTrue(presenter.SetAssignedAbilityScore(Constants.CON, "12"));

            var str = presenter.GetAbilityScore(Constants.STR);
            Assert.AreEqual(14, str.AssignedScore);
            Assert.AreEqual("14", str.AssignedScoreText);
            Assert.AreEqual(0, str.RacialModifier);
            Assert.AreEqual("", str.RacialModifierText);
            Assert.AreEqual(14, str.TotalScore);
            Assert.AreEqual("14", str.TotalScoreText);

            var dex = presenter.GetAbilityScore(Constants.DEX);
            Assert.AreEqual(16, dex.AssignedScore);
            Assert.AreEqual(2, dex.RacialModifier);
            Assert.AreEqual("+2", dex.RacialModifierText);
            Assert.AreEqual(18, dex.TotalScore);
            Assert.AreEqual("18", dex.TotalScoreText);

            var con = presenter.GetAbilityScore(Constants.CON);
            Assert.AreEqual(12, con.AssignedScore);
            Assert.AreEqual(-2, con.RacialModifier);
            Assert.AreEqual("–2", con.RacialModifierText);
            Assert.AreEqual(10, con.TotalScore);
            Assert.AreEqual("10", con.TotalScoreText);

            Assert.IsFalse(presenter.SetAssignedAbilityScore(Constants.STR, "not-a-number"));
            Assert.AreEqual(0, session.Character.assignedAbilityScores[Constants.STR]);
            Assert.AreEqual(6, presenter.GetAbilityScores().Count);
        }

        [TestMethod]
        public void BonusLanguages_ProjectsAutomaticOptionsSlotsAndRoutesEdits() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            presenter.SetRace("Human");
            presenter.SetAssignedAbilityScore(Constants.INT, "14");

            Assert.AreEqual("Common", presenter.AutomaticLanguagesText);
            Assert.AreEqual(2, presenter.BonusLanguageCount);
            CollectionAssert.AreEqual(
                catalog.GetRace("Human").BonusLanguages.ToList(),
                presenter.AvailableBonusLanguages.ToList()
            );
            CollectionAssert.AreEqual(new[] { "", "" }, presenter.BonusLanguages.ToList());

            presenter.SetBonusLanguage(0, "Elven");
            Assert.AreEqual("Elven", presenter.BonusLanguages[0]);
            Assert.AreEqual("Elven", session.Character.bonusLanguages[0]);

            presenter.SetAssignedAbilityScore(Constants.INT, "10");
            Assert.AreEqual(0, presenter.BonusLanguageCount);
            Assert.AreEqual(0, presenter.BonusLanguages.Count);
        }

        [TestMethod]
        public void Skills_ProjectsClassStateRanksWarningsRemainingPointsAndRoutesEdits() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetIdentity("Odric", "LG", "Male", "Human");
            session.SetAssignedAbilityScore(Constants.INT, 10);
            session.AddLevel();
            session.SetClassLevel(0, "Fighter");

            var presenter = new CharacterSheetPresenter(session);

            Assert.IsTrue(presenter.AvailableSkillsToAdd.Contains(Constants.CLIMB));
            Assert.IsFalse(presenter.AddSkill("NotARealSkill"));
            Assert.IsTrue(presenter.AddSkill(Constants.CLIMB));
            Assert.IsTrue(presenter.AddSkill(Constants.TUMBLE));
            Assert.IsFalse(presenter.AvailableSkillsToAdd.Contains(Constants.CLIMB));
            CollectionAssert.Contains(presenter.ActiveSkills.ToList(), Constants.CLIMB);

            var climbCell = presenter.GetSkillCell(Constants.CLIMB, 0);
            Assert.IsTrue(climbCell.IsClassSkill);
            Assert.AreEqual(0, climbCell.Ranks);
            Assert.AreEqual("", climbCell.DisplayText);
            Assert.IsFalse(climbCell.HasTooManyRanks);

            var tumbleCell = presenter.GetSkillCell(Constants.TUMBLE, 0);
            Assert.IsFalse(tumbleCell.IsClassSkill);

            // Fighter level 1 with INT 10: (2 + 0) * 4 = 8 skill points
            Assert.AreEqual("8 skill points remaining", presenter.GetSkillPointsRemainingText(0));

            Assert.IsTrue(presenter.SetSkillRanks(Constants.CLIMB, 0, "4"));
            climbCell = presenter.GetSkillCell(Constants.CLIMB, 0);
            Assert.AreEqual(4, climbCell.Ranks);
            Assert.AreEqual("4", climbCell.DisplayText);
            Assert.IsFalse(climbCell.HasTooManyRanks);
            Assert.AreEqual(4, presenter.GetTotalSkillRanks(Constants.CLIMB));
            Assert.AreEqual("4 skill points remaining", presenter.GetSkillPointsRemainingText(0));

            // Over-rank warning (> 4 at level 1)
            Assert.IsTrue(presenter.SetSkillRanks(Constants.CLIMB, 0, "6"));
            climbCell = presenter.GetSkillCell(Constants.CLIMB, 0);
            Assert.IsTrue(climbCell.HasTooManyRanks);
            Assert.AreEqual("  6  ", climbCell.DisplayText);

            // Spend 3 cross-class ranks on Tumble (costs 6) + 6 on Climb = 12 -> 4 over budget
            Assert.IsTrue(presenter.SetSkillRanks(Constants.TUMBLE, 0, "3"));
            Assert.AreEqual("4 too many skill points", presenter.GetSkillPointsRemainingText(0));

            // 1 point remaining case
            Assert.IsTrue(presenter.SetSkillRanks(Constants.TUMBLE, 0, "0"));
            Assert.IsTrue(presenter.SetSkillRanks(Constants.CLIMB, 0, "7"));
            Assert.AreEqual("1 skill point remaining", presenter.GetSkillPointsRemainingText(0));

            // 0 points remaining case
            Assert.IsTrue(presenter.SetSkillRanks(Constants.CLIMB, 0, "8"));
            Assert.AreEqual("", presenter.GetSkillPointsRemainingText(0));

            // Invalid input resets to 0
            Assert.IsFalse(presenter.SetSkillRanks(Constants.CLIMB, 0, "abc"));
            Assert.AreEqual(0, presenter.GetSkillCell(Constants.CLIMB, 0).Ranks);
        }

        [TestMethod]
        public void XpToNextLevelText_FormatsRemainingXpOrLevelUpPrompt() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            Assert.AreEqual("1,000 XP to level 2", presenter.XpToNextLevelText);

            session.AddXpSession(new XpSessionEntry(1000, "First session", 0, DateTime.Today));
            Assert.AreEqual("Level Up!", presenter.XpToNextLevelText);

            session.AddLevel();
            Assert.AreEqual("2,000 XP to level 3", presenter.XpToNextLevelText);
        }

        [TestMethod]
        public void LevelRows_ProjectsClassHitDieRolledHpIncrementEligibilityAndRoutesEdits() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            Assert.IsTrue(presenter.AvailableClasses.Count > 0);
            CollectionAssert.AreEqual(
                catalog.Classes.Keys.OrderBy(c => c).ToList(),
                presenter.AvailableClasses.ToList()
            );

            // Start with 1 level (default class)
            Assert.AreEqual(1, presenter.LevelCount);
            presenter.SetAssignedAbilityScore(Constants.CON, "10");

            presenter.SetClassLevel(0, "Fighter");
            var row0 = presenter.GetLevelRow(0);
            Assert.AreEqual(0, row0.LevelIndex);
            Assert.AreEqual(1, row0.LevelNumber);
            Assert.AreEqual("Fighter", row0.ClassName);
            Assert.AreEqual("d10", row0.HitDieLabel);
            Assert.AreEqual(0, row0.RolledHp);
            Assert.AreEqual("d10", row0.RolledHpText);
            Assert.IsTrue(row0.IsRolledHpPlaceholder);
            Assert.IsFalse(row0.IsAbilityIncrementEligible);
            Assert.AreEqual("", row0.AbilityIncrement);

            // Roll HP
            Assert.IsTrue(presenter.SetRolledHp(0, "8"));
            row0 = presenter.GetLevelRow(0);
            Assert.AreEqual(8, row0.RolledHp);
            Assert.AreEqual("8", row0.RolledHpText);
            Assert.IsFalse(row0.IsRolledHpPlaceholder);
            Assert.AreEqual("8", presenter.TotalHpText);

            // Invalid HP resets to 0 and restores hit die placeholder
            Assert.IsFalse(presenter.SetRolledHp(0, "bad"));
            row0 = presenter.GetLevelRow(0);
            Assert.AreEqual(0, row0.RolledHp);
            Assert.AreEqual("d10", row0.RolledHpText);
            Assert.IsTrue(row0.IsRolledHpPlaceholder);

            // Advance to level 4 for ability increment eligibility
            presenter.AddLevel();
            presenter.AddLevel();
            presenter.AddLevel();
            Assert.AreEqual(4, presenter.LevelCount);
            Assert.AreEqual(4, presenter.GetLevelRows().Count);

            Assert.IsFalse(presenter.GetLevelRow(2).IsAbilityIncrementEligible);
            var row3 = presenter.GetLevelRow(3);
            Assert.IsTrue(row3.IsAbilityIncrementEligible);
            Assert.AreEqual("", row3.AbilityIncrement);

            presenter.SetAbilityIncrement(3, Constants.STR);
            row3 = presenter.GetLevelRow(3);
            Assert.AreEqual(Constants.STR, row3.AbilityIncrement);
            Assert.AreEqual(Constants.STR, session.Character.abilityScoreIncrements[4]);
        }

        [TestMethod]
        public void Feats_ProjectsCatalogOptionsPlaceholderSelectionAndClearing() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            Assert.IsTrue(presenter.AvailableFeats.Count > 0);
            CollectionAssert.AreEqual(
                catalog.Feats.Keys.OrderBy(f => f).ToList(),
                presenter.AvailableFeats.ToList()
            );

            var slots = presenter.GetFeatSlots();
            Assert.IsTrue(slots.Count >= 1);
            var firstSlot = slots[0];
            Assert.AreEqual(0, firstSlot.LevelIndex);
            Assert.AreEqual("Level 1", firstSlot.PlaceholderText);
            Assert.AreEqual("Level 1", firstSlot.DisplayText);
            Assert.IsTrue(firstSlot.IsPlaceholder);
            Assert.IsFalse(firstSlot.IsSelected);

            // Selecting a feat updates projection and session
            Assert.IsTrue(presenter.SetFeat(firstSlot.Slot, "Improved Binding"));
            var updated = presenter.GetFeatSlot(firstSlot.Slot);
            Assert.AreEqual("Improved Binding", updated.SelectedFeat);
            Assert.AreEqual("Improved Binding", updated.DisplayText);
            Assert.IsFalse(updated.IsPlaceholder);
            Assert.IsTrue(updated.IsSelected);
            Assert.AreEqual("Improved Binding", session.GetFeat(firstSlot.Slot));

            // Clearing via empty text restores placeholder and clears session feat
            Assert.IsFalse(presenter.SetFeat(firstSlot.Slot, ""));
            updated = presenter.GetFeatSlot(firstSlot.Slot);
            Assert.AreEqual("Level 1", updated.DisplayText);
            Assert.IsTrue(updated.IsPlaceholder);
            Assert.IsTrue(string.IsNullOrEmpty(session.GetFeat(firstSlot.Slot)));

            // Selecting and then calling ClearFeat restores placeholder
            Assert.IsTrue(presenter.SetFeat(firstSlot.Slot, "Improved Binding"));
            presenter.ClearFeat(firstSlot.Slot);
            updated = presenter.GetFeatSlot(firstSlot.Slot);
            Assert.AreEqual("Level 1", updated.DisplayText);
            Assert.IsTrue(updated.IsPlaceholder);
            Assert.IsTrue(string.IsNullOrEmpty(session.GetFeat(firstSlot.Slot)));
        }

        [TestMethod]
        public void Feats_HumanFighterLevel1_ProjectsLevel1HumanAndFighter1Placeholders() {
            var session = new CharacterSession(new Character(), catalog);
            var presenter = new CharacterSheetPresenter(session);

            presenter.SetRace("human");
            presenter.SetClassLevel(0, "Fighter");

            var placeholders = presenter.GetFeatSlots()
                .Where(s => s.LevelIndex == 0)
                .Select(s => s.PlaceholderText)
                .ToList();

            CollectionAssert.Contains(placeholders, "Level 1");
            Assert.IsTrue(placeholders.Any(p => string.Equals(p, "human", StringComparison.OrdinalIgnoreCase)));
            CollectionAssert.Contains(placeholders, "Fighter 1");
        }
    }
}
