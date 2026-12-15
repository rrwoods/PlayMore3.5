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

        [TestMethod]
        public void ProgressionSlots_ProjectsPerLevelSlots_SetsClearsAndEjectsLaterChoicesBySubsystemId() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetIdentity("Odric", "LG", "Male", "human");
            session.SetClassLevel(0, "Warblade");
            session.AddLevel();
            session.SetClassLevel(1, "Warblade");

            var presenter = new CharacterSheetPresenter(session);

            var lvl1Groups = presenter.GetProgressionSlots(0);
            Assert.AreEqual(2, lvl1Groups.Count);

            var maneuvers1 = lvl1Groups.First(g => g.SlotGroup == "maneuvers");
            Assert.AreEqual("martial_maneuvers", maneuvers1.SubsystemId);
            Assert.AreEqual(3, maneuvers1.BaseSlotCount);
            Assert.AreEqual(3, maneuvers1.EffectiveSlotCount);
            Assert.IsFalse(maneuvers1.CanSwap);
            Assert.AreEqual(3, maneuvers1.Slots.Count);
            Assert.IsTrue(maneuvers1.Slots.All(s => string.IsNullOrEmpty(s.ElementName)));

            // Select at level 2 first, then select same maneuver at level 1 -> level 2 is ejected
            var maneuvers2 = presenter.GetProgressionSlots(1).First(g => g.SlotGroup == "maneuvers");
            presenter.SetProgressionSlot(1, maneuvers2, 0, "Sudden Leap");
            Assert.AreEqual("Sudden Leap", presenter.GetProgressionSlots(1).First(g => g.SlotGroup == "maneuvers").Slots[0].ElementName);

            presenter.SetProgressionSlot(0, maneuvers1, 0, "Sudden Leap");
            Assert.AreEqual("Sudden Leap", presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers").Slots[0].ElementName);
            Assert.AreEqual("", presenter.GetProgressionSlots(1).First(g => g.SlotGroup == "maneuvers").Slots[0].ElementName);

            // Clearing slot 0 clears it in projection and session
            presenter.ClearProgressionSlot(0, maneuvers1, 0);
            Assert.AreEqual("", presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers").Slots[0].ElementName);

            // Parameterized subsystem ejection for a non-martial_maneuvers subsystem
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            var synthDef = new SubsystemDefinition(JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""arcane_traditions"",
                    ""name"": ""Arcane Traditions"",
                    ""slot_groups"": {
                        ""traditions"": {
                            ""name"": ""Traditions"",
                            ""allow_duplicates"": false,
                            ""capacity_stat"": ""traditions known:{source}"",
                            ""element_type"": ""tradition"",
                            ""states"": [""known""],
                            ""default_state"": ""known""
                        }
                    },
                    ""elements"": {
                        ""Shadow Weave"": { ""type"": ""tradition"" }
                    }
                }
            }"));
            fakeCatalog.SubsystemsMap["arcane_traditions"] = synthDef;

            var arcanistClass = new CharacterClass(JObject.Parse(@"{
                ""name"": ""Arcanist"",
                ""hit die"": 4,
                ""skill points"": 2,
                ""base attack bonus"": ""SLOW"",
                ""base fort save"": ""SLOW"",
                ""base ref save"": ""SLOW"",
                ""base will save"": ""FAST"",
                ""subsystems"": {
                    ""arcane_traditions"": {
                        ""stats"": [""traditions known:arcanist""],
                        ""effects"": [
                            {
                                ""name"": ""traditions known:arcanist"",
                                ""modifiers"": [{
                                    ""affects"": ""traditions known:arcanist"",
                                    ""mod"": {
                                        ""type"": ""untyped"",
                                        ""amounts"": [{
                                            ""lookup"": {
                                                ""value"": { ""stat value"": ""Arcanist level"" },
                                                ""table"": { ""0"": 0, ""1"": 1, ""2"": 2 }
                                            }
                                        }]
                                    }
                                }]
                            }
                        ],
                        ""progression"": [
                            { ""slot_group"": ""traditions"", ""label"": ""Traditions"" }
                        ]
                    }
                }
            }"));
            fakeCatalog.ClassesMap["Arcanist"] = arcanistClass;

            var synthSession = new CharacterSession(new Character(), fakeCatalog);
            synthSession.SetIdentity("Lyra", "N", "Female", "human");
            synthSession.SetClassLevel(0, "Arcanist");
            synthSession.AddLevel();
            synthSession.SetClassLevel(1, "Arcanist");

            var synthPresenter = new CharacterSheetPresenter(synthSession);
            var trad2 = synthPresenter.GetProgressionSlots(1).First(g => g.SubsystemId == "arcane_traditions");
            synthPresenter.SetProgressionSlot(1, trad2, 0, "Shadow Weave");
            Assert.AreEqual("Shadow Weave", synthPresenter.GetProgressionSlots(1).First().Slots[0].ElementName);

            var trad1 = synthPresenter.GetProgressionSlots(0).First(g => g.SubsystemId == "arcane_traditions");
            synthPresenter.SetProgressionSlot(0, trad1, 0, "Shadow Weave");
            Assert.AreEqual("Shadow Weave", synthPresenter.GetProgressionSlots(0).First().Slots[0].ElementName);
            Assert.AreEqual("", synthPresenter.GetProgressionSlots(1).First().Slots[0].ElementName);
        }

        [TestMethod]
        public void ProgressionSlots_SwapOutCandidatesCommitClearAndAdvisoryWarnings() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetIdentity("Odric", "LG", "Male", "human");
            session.SetClassLevel(0, "Warblade");
            session.AddLevel();
            session.SetClassLevel(1, "Warblade");
            session.AddLevel();
            session.SetClassLevel(2, "Warblade");
            session.AddLevel();
            session.SetClassLevel(3, "Warblade");

            var presenter = new CharacterSheetPresenter(session);

            // Fill level 1 maneuvers and test warning on level 2 maneuver at level 1
            var maneuvers1 = presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers");
            presenter.SetProgressionSlot(0, maneuvers1, 0, "Wolf Fang Strike");
            presenter.SetProgressionSlot(0, maneuvers1, 1, "Sudden Leap");
            presenter.SetProgressionSlot(0, maneuvers1, 2, "Mountain Hammer"); // Level 2 maneuver at Level 1

            var updated1 = presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers");
            Assert.AreEqual(0, updated1.Slots[0].Warnings.Count);
            Assert.IsTrue(updated1.Slots[2].Warnings.Count > 0, "Level 2 maneuver at Warblade 1 must produce advisory warning.");

            // Check candidate validation for out-of-order selection
            var maneuvers2 = presenter.GetProgressionSlots(1).First(g => g.SlotGroup == "maneuvers");
            presenter.SetProgressionSlot(1, maneuvers2, 0, "Steel Wind");
            var outOfOrderWarnings = presenter.ValidateProgressionSlotCandidate(0, maneuvers1, 0, "Steel Wind");
            Assert.IsTrue(outOfOrderWarnings.Any(w => w.Kind == WarningKind.Advisory));

            // Warblade 4 has CanSwap == true and BaseSlotCount == 0
            var maneuvers4 = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            Assert.IsTrue(maneuvers4.CanSwap);
            Assert.IsFalse(maneuvers4.HasSwappedOut);
            Assert.AreEqual(0, maneuvers4.EffectiveSlotCount);

            var candidates = presenter.GetSwapOutCandidates(3, maneuvers4);
            Assert.IsTrue(candidates.Any(c => c.Name == "Wolf Fang Strike"));

            presenter.SetProgressionSwap(3, maneuvers4, "Wolf Fang Strike", "Fountain of Blood");
            var swapped4 = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            Assert.IsTrue(swapped4.HasSwappedOut);
            Assert.AreEqual(1, swapped4.EffectiveSlotCount);
            Assert.AreEqual("Wolf Fang Strike", swapped4.SwappedOutElement);
            Assert.AreEqual("Fountain of Blood", swapped4.SwappedInElement);
            Assert.IsTrue(swapped4.Slots[0].IsSwapBonusSlot);
            Assert.AreEqual("Fountain of Blood", swapped4.Slots[0].ElementName);

            presenter.ClearProgressionSwap(3, maneuvers4);
            var cleared4 = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            Assert.IsFalse(cleared4.HasSwappedOut);
            Assert.AreEqual(0, cleared4.EffectiveSlotCount);
        }

        [TestMethod]
        public void FeatChoices_LegacyDeclarativeClassAutoResolutionWarningsOverlayAndEjection() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetIdentity("Odric", "LG", "Male", "human");
            session.SetClassLevel(0, "Fighter"); // Level 1: 3 feat slots (Level 1, Human, Fighter 1)
            session.AddLevel();
            session.SetClassLevel(1, "Fighter");
            session.AddLevel();
            session.SetClassLevel(2, "Fighter"); // Level 3: Level 3 feat slot

            var presenter = new CharacterSheetPresenter(session);

            // 1. Legacy choice (Weapon Focus)
            var slot1 = ProgressionSlotKey.Advancement(1);
            presenter.SetFeat(slot1, "Weapon Focus");
            var wfChoices = presenter.GetFeatChoices(slot1);
            Assert.AreEqual(1, wfChoices.Count);
            Assert.AreEqual(FeatChoiceKind.LegacyDropdown, wfChoices[0].Kind);
            Assert.IsTrue(wfChoices[0].Options.Contains("longsword", StringComparer.OrdinalIgnoreCase));
            presenter.SetFeatChoice(slot1, "", "Longsword");
            Assert.AreEqual("Longsword", session.GetFeatChoice(slot1, ""));
            Assert.AreEqual("Longsword", presenter.GetFeatChoices(slot1)[0].SelectedValue);

            // Replacing feat with one without choice clears stale choice
            presenter.SetFeat(slot1, "Power Attack");
            Assert.AreEqual(0, presenter.GetFeatChoices(slot1).Count);

            // 2. Declarative CharacterClasses auto-resolution (0 adept classes -> Feats)
            presenter.SetFeat(slot1, "Martial Study");
            var msChoices = presenter.GetFeatChoices(slot1);
            var classChoice = msChoices.First(c => c.Kind == FeatChoiceKind.CharacterClass);
            Assert.IsFalse(classChoice.RequiresUserSelection);
            Assert.AreEqual("Feats", classChoice.SelectedValue);

            // 3. SubsystemElement warning on unmet prerequisite / level gating
            var maneuverChoice = msChoices.First(c => c.Kind == FeatChoiceKind.SubsystemElement);
            presenter.SetFeatChoice(slot1, maneuverChoice.ChoiceId, "Mountain Hammer"); // Level 2 maneuver at Level 1
            var updatedChoices = presenter.GetFeatChoices(slot1);
            var updatedManeuver = updatedChoices.First(c => c.Kind == FeatChoiceKind.SubsystemElement);
            Assert.IsTrue(updatedManeuver.Warnings.Count > 0);

            // 4. Overlay validation across slots at same level (Shadow Hand maneuver + Shadow Hand stance)
            presenter.SetFeatChoice(slot1, maneuverChoice.ChoiceId, "Shadow Blade Technique");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            presenter.SetFeat(humanSlot, "Martial Stance");
            var stanceChoice = presenter.GetFeatChoices(humanSlot).First(c => c.Kind == FeatChoiceKind.SubsystemElement);
            presenter.SetFeatChoice(humanSlot, stanceChoice.ChoiceId, "Child of Shadow"); // Requires 1 Shadow Hand maneuver
            var updatedStance = presenter.GetFeatChoices(humanSlot).First(c => c.Kind == FeatChoiceKind.SubsystemElement);
            Assert.AreEqual(0, updatedStance.Warnings.Count, "Shadow Blade Technique in sibling slot at same level must satisfy prerequisite.");

            // 5. Ejection of later subsystem choice when same maneuver is chosen earlier
            var slot3 = ProgressionSlotKey.Advancement(3);
            presenter.SetFeat(slot3, "Martial Study");
            var ms3Choice = presenter.GetFeatChoices(slot3).First(c => c.Kind == FeatChoiceKind.SubsystemElement);
            presenter.SetFeatChoice(slot3, ms3Choice.ChoiceId, "Steel Wind");
            Assert.AreEqual("Steel Wind", session.GetFeatChoice(slot3, ms3Choice.ChoiceId));

            presenter.SetFeatChoice(slot1, maneuverChoice.ChoiceId, "Steel Wind");
            Assert.IsTrue(string.IsNullOrEmpty(session.GetFeatChoice(slot3, ms3Choice.ChoiceId)),
                "Selecting Steel Wind at level 1 must eject Steel Wind from level 3.");

            // 6. Two adept classes -> RequiresUserSelection == true with both classes
            var multiSession = new CharacterSession(new Character(), catalog);
            multiSession.SetClassLevel(0, "Warblade");
            multiSession.AddLevel();
            multiSession.SetClassLevel(1, "Crusader");
            multiSession.AddLevel();
            multiSession.SetClassLevel(2, "Fighter");
            var multiPresenter = new CharacterSheetPresenter(multiSession);
            var multiSlot = ProgressionSlotKey.Advancement(3);
            multiPresenter.SetFeat(multiSlot, "Martial Study");
            var multiClassChoice = multiPresenter.GetFeatChoices(multiSlot).First(c => c.Kind == FeatChoiceKind.CharacterClass);
            Assert.IsTrue(multiClassChoice.RequiresUserSelection);
            CollectionAssert.AreEquivalent(new[] { "Crusader", "Warblade" }, multiClassChoice.Options.ToList());
        }

        [TestMethod]
        public void MultiSlotCoordinator_HandlesSingleDeliveryDeselectionSlotAdvanceBulkDeliveryAndClear() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetIdentity("Odric", "LG", "Male", "human");
            session.SetClassLevel(0, "Warblade");

            var presenter = new CharacterSheetPresenter(session);
            var group = presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers");
            var coordinator = presenter.CreateMultiSlotCoordinator(0, group);

            Assert.AreEqual(3, coordinator.SlotCount);
            Assert.AreEqual(0, coordinator.ActiveSlotIndex);

            // Single-slot delivery advances active slot to next free slot
            var wf = session.GetSubsystem("martial_maneuvers")!.GetElement("Wolf Fang Strike")!;
            var sl = session.GetSubsystem("martial_maneuvers")!.GetElement("Sudden Leap")!;
            var mh = session.GetSubsystem("martial_maneuvers")!.GetElement("Mountain Hammer")!; // Level 2 maneuver -> warning

            coordinator.HandleElementDelivered(wf, isSyncablePicker: true);
            Assert.AreEqual("Wolf Fang Strike", coordinator.Slots[0].ElementName);
            Assert.AreEqual(1, coordinator.ActiveSlotIndex);
            Assert.AreEqual(1, coordinator.RemainingElements.Count);

            // Null delivery from syncable picker is ignored (handled via HandleElementDeselected)
            coordinator.HandleElementDelivered(null, isSyncablePicker: true);
            Assert.AreEqual("Wolf Fang Strike", coordinator.Slots[0].ElementName);

            coordinator.HandleElementDelivered(mh, isSyncablePicker: true);
            Assert.AreEqual("Mountain Hammer", coordinator.Slots[1].ElementName);
            Assert.IsTrue(coordinator.Slots[1].Warnings.Count > 0);
            Assert.AreEqual(2, coordinator.ActiveSlotIndex);

            // Deselection finds matching slot, clears it, and moves active slot there
            coordinator.HandleElementDeselected(wf);
            Assert.AreEqual("", coordinator.Slots[0].ElementName);
            Assert.AreEqual(0, coordinator.ActiveSlotIndex);
            Assert.AreEqual(1, coordinator.RemainingElements.Count);
            Assert.AreEqual("Mountain Hammer", coordinator.RemainingElements[0].Name);

            // ClearSlot clears specific slot and sets active slot
            coordinator.ClearSlot(1);
            Assert.AreEqual("", coordinator.Slots[1].ElementName);
            Assert.AreEqual(0, coordinator.Slots[1].Warnings.Count);
            Assert.AreEqual(1, coordinator.ActiveSlotIndex);

            // Bulk delivery (SupportsMultiSelect = true) populates all slots and commits to session
            coordinator.HandleElementsDelivered(new[] { wf, sl });
            Assert.AreEqual("Wolf Fang Strike", coordinator.Slots[0].ElementName);
            Assert.AreEqual("Sudden Leap", coordinator.Slots[1].ElementName);
            Assert.AreEqual("", coordinator.Slots[2].ElementName);
            var reloaded = presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers");
            Assert.AreEqual("Wolf Fang Strike", reloaded.Slots[0].ElementName);
            Assert.AreEqual("Sudden Leap", reloaded.Slots[1].ElementName);
        }

        [TestMethod]
        public void MultiSlotCoordinator_TwoStepSwapOutPersistsSwapWhenBonusSlotDelivered() {
            var session = new CharacterSession(new Character(), catalog);
            session.SetIdentity("Odric", "LG", "Male", "human");
            session.SetClassLevel(0, "Warblade");
            session.AddLevel();
            session.SetClassLevel(1, "Warblade");
            session.AddLevel();
            session.SetClassLevel(2, "Warblade");
            session.AddLevel();
            session.SetClassLevel(3, "Warblade");

            var presenter = new CharacterSheetPresenter(session);
            var maneuvers1 = presenter.GetProgressionSlots(0).First(g => g.SlotGroup == "maneuvers");
            presenter.SetProgressionSlot(0, maneuvers1, 0, "Wolf Fang Strike");
            presenter.SetProgressionSlot(0, maneuvers1, 1, "Sudden Leap");
            presenter.SetProgressionSlot(0, maneuvers1, 2, "Steel Wind");

            var maneuvers4 = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            var coordinator = presenter.CreateMultiSlotCoordinator(3, maneuvers4);
            Assert.AreEqual(0, coordinator.SlotCount);

            // Step 1: pick swap-out element when bonus swap-in slot is empty
            coordinator.SetPendingSwapOut("Wolf Fang Strike");
            Assert.AreEqual(1, coordinator.SlotCount);
            Assert.AreEqual(0, coordinator.ActiveSlotIndex);
            Assert.IsTrue(coordinator.Slots[0].IsSwapBonusSlot);
            Assert.AreEqual("", coordinator.Slots[0].ElementName);

            // Step 2: deliver swap-in element into the bonus slot (index == BaseSlotCount == 0)
            var fob = session.GetSubsystem("martial_maneuvers")!.GetElement("Fountain of Blood")!;
            coordinator.HandleElementDelivered(fob, isSyncablePicker: true);

            Assert.AreEqual("Fountain of Blood", coordinator.Slots[0].ElementName);
            var reloaded = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            Assert.IsTrue(reloaded.HasSwappedOut);
            Assert.AreEqual("Wolf Fang Strike", reloaded.SwappedOutElement);
            Assert.AreEqual("Fountain of Blood", reloaded.SwappedInElement);
            Assert.AreEqual("Wolf Fang Strike", reloaded.SwappedOutSubsystemElement?.Name);

            // Changing swap-out element while bonus slot already has swap-in updates persisted swap immediately
            coordinator.SetPendingSwapOut("Sudden Leap");
            var reswapped = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            Assert.AreEqual("Sudden Leap", reswapped.SwappedOutElement);
            Assert.AreEqual("Fountain of Blood", reswapped.SwappedInElement);

            // Clearing swap-out removes bonus slot and clears persisted swap
            coordinator.ClearSwapOut();
            Assert.AreEqual(0, coordinator.SlotCount);
            var cleared = presenter.GetProgressionSlots(3).First(g => g.SlotGroup == "maneuvers");
            Assert.IsFalse(cleared.HasSwappedOut);
        }
    }
}
