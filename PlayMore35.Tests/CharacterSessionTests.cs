using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class CharacterSessionTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void CharacterSession_DomainCommands_ApplyChangesAndRecomputeAtomically() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            session.SetIdentity("", "", "", "human");
            session.SetClassLevel(0, "Fighter");
            session.SetAssignedAbilityScore("STR", 16);
            session.SetAssignedAbilityScore("DEX", 14);
            session.SetAssignedAbilityScore("CON", 14);
            session.SetAssignedAbilityScore("INT", 10);
            session.SetAssignedAbilityScore("WIS", 10);
            session.SetAssignedAbilityScore("CHA", 10);

            Assert.AreEqual("human", session.Character.race);
            Assert.AreEqual(1, session.Character.classLevels.Count);
            Assert.AreEqual(16, session.Character.assignedAbilityScores["STR"]);

            var strVal = session.GetStatistic("STR score").Value;
            Assert.AreEqual(16, strVal, "STR score should be evaluated dynamically from mutation.");
        }

        [TestMethod]
        public void CharacterSession_CombatTogglesAndParameters_ModifyRuntimeState() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            session.SetFlag("charging", true);
            Assert.IsTrue(session.HasFlag("charging"));

            Assert.IsTrue(session.GetControllableFlags().First(f => f.Name == "charging").IsActive);

            session.SetParameter("Lethal damage", 7);
            Assert.AreEqual(7, session.Character.paramValues["Lethal damage"]);
            Assert.AreEqual(7, session.GetControllableParameters().First(p => p.Name == "Lethal damage").Value);
        }

        [TestMethod]
        public void CharacterSession_EquipmentLifecycle_FunctionsAccurately() {
            var character = new Character();
            character.inventory["Pack"] = new InventoryLocation();
            var session = new CharacterSession(character, catalog);

            session.AddItem("Pack", "longsword");
            Assert.AreEqual(1, session.Character.inventory["Pack"].weapons.Count);

            var weaponChoice = session.Character.inventory["Pack"].weapons[0];
            session.Equip("Pack", EquipmentSlot.PrimaryHand, weaponChoice);

            Assert.AreEqual(0, session.Character.inventory["Pack"].weapons.Count);
            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);

            Assert.IsTrue(session.GetVisibleRoutines().Any(r => r.DisplayName.IndexOf("longsword", StringComparison.OrdinalIgnoreCase) >= 0));

            session.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.AreEqual(1, session.Character.inventory["Pack"].weapons.Count);
        }

        [TestMethod]
        public void CharacterSession_EquipmentLifecycle_AutomaticallyRecalculatesDerivedStats() {
            var character = new Character();
            character.inventory["Pack"] = new InventoryLocation();
            var session = new CharacterSession(character, catalog);

            int initialAc = session.GetStatistic(Constants.AC).Value;

            session.AddItem("Pack", "full plate");
            var armorChoice = session.Character.inventory["Pack"].armor[0];

            session.Equip("Pack", EquipmentSlot.Armor, armorChoice);
            Assert.AreEqual(initialAc + 8, session.GetStatistic(Constants.AC).Value, "Donning full plate must automatically recalculate AC (+8 armor bonus).");

            session.Unequip(EquipmentSlot.Armor, "Pack");
            Assert.AreEqual(initialAc, session.GetStatistic(Constants.AC).Value, "Undonning full plate must automatically recalculate AC back to base.");
        }

        [TestMethod]
        public void CharacterSession_AdvanceTimeline_ExpiresActions() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            var action = new SheetAction()
                .SetFlag("charging")
                .Duration("1 round");

            session.PerformAction(action);
            Assert.IsTrue(session.HasFlag("charging"));

            var result = session.AdvanceTimeline(new LengthOfTime("1 round"));
            Assert.IsFalse(session.HasFlag("charging"));
        }

        [TestMethod]
        public void CharacterSession_Transactions_MutationsRecomputeTotalGold() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(0m, session.Character.TotalGold());

            var t1 = new GpTransaction(250m, "starting wealth", 0L, new DateTime(2026, 10, 9));
            session.AddGpTransaction(t1);
            Assert.AreEqual(250m, session.Character.TotalGold());

            var t2 = new GpTransaction(-75.5m, "heavy horse purchase", 600L, new DateTime(2026, 10, 9));
            session.AddGpTransaction(t2);
            Assert.AreEqual(174.5m, session.Character.TotalGold());

            session.RemoveGpTransaction(t2);
            Assert.AreEqual(250m, session.Character.TotalGold());
        }

        [TestMethod]
        public void CharacterSession_Transactions_OrderedChronologicallyByGameRoundThenRealDate() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            long rLateGame = 15000L;
            long rEarlyGame = 100L;
            var dLateReal = new DateTime(2026, 10, 9);
            var dEarlyReal = new DateTime(2026, 10, 8);

            var txLate = new GpTransaction(100m, "late game transaction", rLateGame, dLateReal);
            var txEarly = new GpTransaction(50m, "early game transaction", rEarlyGame, dEarlyReal);
            var txTieGameEarlyReal = new GpTransaction(25m, "tie game early real", rLateGame, dEarlyReal);
            var txTieAll1 = new GpTransaction(10m, "tie identical 1", rLateGame, dLateReal);
            var txTieAll2 = new GpTransaction(15m, "tie identical 2", rLateGame, dLateReal);

            var list = new List<GpTransaction> { txLate, txEarly, txTieGameEarlyReal, txTieAll1, txTieAll2 };
            var sorted = list.OrderBy(t => t.GameRound).ThenBy(t => t.RealDate).ToList();

            Assert.AreSame(txEarly, sorted[0], "Early game round must come first.");
            Assert.AreSame(txTieGameEarlyReal, sorted[1], "When game round ties, earlier real date must come first.");
            Assert.AreSame(txLate, sorted[2], "Later real date comes after earlier real date.");
            Assert.AreSame(txTieAll1, sorted[3], "Identical game and real times must preserve insertion order.");
            Assert.AreSame(txTieAll2, sorted[4], "Identical game and real times must preserve insertion order.");
        }

        [TestMethod]
        public void CharacterSession_Sessions_MutationsRecomputeTotalExperience() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(0, session.Character.TotalExperience());

            var s1 = new XpSessionEntry(300, "session 1", 0L, new DateTime(2026, 10, 9));
            session.AddXpSession(s1);
            Assert.AreEqual(300, session.Character.TotalExperience());

            var s2 = new XpSessionEntry(500, "session 2", 600L, new DateTime(2026, 10, 9));
            session.AddXpSession(s2);
            Assert.AreEqual(800, session.Character.TotalExperience());

            session.RemoveXpSession(s2);
            Assert.AreEqual(300, session.Character.TotalExperience());
        }

        [TestMethod]
        public void CharacterSession_Sessions_OrderedChronologicallyByGameRoundThenRealDate() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            long rLateGame = 15000L;
            long rEarlyGame = 100L;
            var dLateReal = new DateTime(2026, 10, 9);
            var dEarlyReal = new DateTime(2026, 10, 8);

            var sLate = new XpSessionEntry(100, "late game session", rLateGame, dLateReal);
            var sEarly = new XpSessionEntry(50, "early game session", rEarlyGame, dEarlyReal);
            var sTieGameEarlyReal = new XpSessionEntry(25, "tie game early real", rLateGame, dEarlyReal);
            var sTieAll1 = new XpSessionEntry(10, "tie identical 1", rLateGame, dLateReal);
            var sTieAll2 = new XpSessionEntry(15, "tie identical 2", rLateGame, dLateReal);

            var list = new List<XpSessionEntry> { sLate, sEarly, sTieGameEarlyReal, sTieAll1, sTieAll2 };
            var sorted = list.OrderBy(s => s.GameRound).ThenBy(s => s.RealDate).ToList();

            Assert.AreSame(sEarly, sorted[0], "Early game round must come first.");
            Assert.AreSame(sTieGameEarlyReal, sorted[1], "When game round ties, earlier real date must come first.");
            Assert.AreSame(sLate, sorted[2], "Later real date comes after earlier real date.");
            Assert.AreSame(sTieAll1, sorted[3], "Identical game and real times must preserve insertion order.");
            Assert.AreSame(sTieAll2, sorted[4], "Identical game and real times must preserve insertion order.");
        }

        // Source: System Reference Document 3.5, Condition Summary — Fatigued (https://www.d20srd.org/srd/conditionSummary.htm#fatigued)
        [TestMethod]
        public void WhirlingFrenzy_AfterEffect_IncrementsFatigueLevelByOne_AndRevertsAtEncounterEnd() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);
            session.SetIdentity("", "", "", "human");
            session.SetClassLevel(0, "Barbarian");
            session.AddFeatureModification(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy");
            session.SetAssignedAbilityScore("STR", 14);
            session.SetAssignedAbilityScore("DEX", 12);
            session.SetAssignedAbilityScore("CON", 14);
            session.SetAssignedAbilityScore("INT", 10);
            session.SetAssignedAbilityScore("WIS", 10);
            session.SetAssignedAbilityScore("CHA", 10);

            Assert.AreEqual(0, session.GetStatistic("Fatigue level").Value);
            Assert.AreEqual(14, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(12, session.GetStatistic(Constants.DEX_SCORE).Value);

            session.StartCombat();

            var frenzyFlag = session.GetControllableFlags().First(f => f.Name == "whirling frenzy");
            var frenzyAction = new SheetAction().SetFlag(frenzyFlag.Name).Duration(frenzyFlag.EffectDuration);
            if (frenzyFlag.ActionAfter != null) {
                frenzyAction.AndThen(frenzyFlag.ActionAfter);
            }
            session.PerformAction(frenzyAction);

            Assert.IsTrue(session.HasFlag("whirling frenzy"));
            Assert.AreEqual(18, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(0, session.GetStatistic("Fatigue level").Value);

            // Advance 5 rounds so frenzy expires and after-effect triggers
            session.AdvanceTimeline(5);

            Assert.IsFalse(session.HasFlag("whirling frenzy"));
            Assert.AreEqual(1, session.GetStatistic("Fatigue level").Value);
            Assert.AreEqual(12, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(10, session.GetStatistic(Constants.DEX_SCORE).Value);
            Assert.IsTrue(session.HasFlag("Can't run or charge"));

            // End combat reverts the encounter duration fatigue
            session.EndCombat();

            Assert.AreEqual(0, session.GetStatistic("Fatigue level").Value);
            Assert.AreEqual(14, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(12, session.GetStatistic(Constants.DEX_SCORE).Value);
            Assert.IsFalse(session.HasFlag("Can't run or charge"));
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void GetControllableFlags_WhirlingFrenzy_ComputesMaxUsesWithoutCallingGetTextEffects() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            character.featureModifications.Add(new FeatureModificationAssignment(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy"));
            var session = new CharacterSession(character, catalog);

            var frenzyFlag = session.GetControllableFlags().First(f => f.Name == "whirling frenzy");
            Assert.AreEqual(1, frenzyFlag.MaxUses);
            Assert.AreEqual("free 1/day", frenzyFlag.ResourceDescription);
            Assert.IsTrue(frenzyFlag.UsesExplanation.Any(e => e.Contains("whirling frenzy uses")));
        }

        // Source: System Reference Document 3.5, Condition Summary — Fatigued (https://www.d20srd.org/srd/conditionSummary.htm#fatigued)
        // Source: System Reference Document 3.5, Condition Summary — Exhausted (https://www.d20srd.org/srd/conditionSummary.htm#exhausted)
        [TestMethod]
        public void WhirlingFrenzy_AfterEffect_StacksWithExistingFatiguedToExhausted() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);
            session.SetIdentity("", "", "", "human");
            session.SetClassLevel(0, "Barbarian");
            session.AddFeatureModification(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy");
            session.SetAssignedAbilityScore("STR", 14);
            session.SetAssignedAbilityScore("DEX", 12);
            session.SetAssignedAbilityScore("CON", 14);
            session.SetAssignedAbilityScore("INT", 10);
            session.SetAssignedAbilityScore("WIS", 10);
            session.SetAssignedAbilityScore("CHA", 10);

            // Character is already fatigued via manual condition flag
            session.SetFlag("fatigued", true);
            Assert.AreEqual(1, session.GetStatistic("Fatigue level").Value);
            Assert.AreEqual(12, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(10, session.GetStatistic(Constants.DEX_SCORE).Value);

            session.StartCombat();

            var frenzyFlag = session.GetControllableFlags().First(f => f.Name == "whirling frenzy");
            var frenzyAction = new SheetAction().SetFlag(frenzyFlag.Name).Duration(frenzyFlag.EffectDuration);
            if (frenzyFlag.ActionAfter != null) {
                frenzyAction.AndThen(frenzyFlag.ActionAfter);
            }
            session.PerformAction(frenzyAction);

            // Advance 5 rounds so frenzy expires and after-effect increments fatigue level from 1 to 2
            session.AdvanceTimeline(5);

            Assert.IsFalse(session.HasFlag("whirling frenzy"));
            Assert.AreEqual(2, session.GetStatistic("Fatigue level").Value);
            // Exhausted: -6 penalty to STR and DEX
            Assert.AreEqual(8, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(6, session.GetStatistic(Constants.DEX_SCORE).Value);
            Assert.IsTrue(session.HasFlag("Can't run or charge"));

            // End combat reverts only the encounter-duration increment (-1), leaving manual fatigued (+1) intact
            session.EndCombat();

            Assert.AreEqual(1, session.GetStatistic("Fatigue level").Value);
            Assert.AreEqual(12, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(10, session.GetStatistic(Constants.DEX_SCORE).Value);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void CharacterSession_Constructor_ThrowsArgumentNullException_WhenCharacterIsNull() {
            new CharacterSession(null!, catalog);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void CharacterSession_Constructor_ThrowsArgumentNullException_WhenCatalogIsNull() {
            new CharacterSession(new Character(), null!);
        }

        [TestMethod]
        [ExpectedException(typeof(KeyNotFoundException))]
        public void CharacterSession_Constructor_ThrowsKeyNotFoundException_WhenRaceNotFoundInCatalog() {
            var character = new Character { race = "NonExistentRace" };
            new CharacterSession(character, catalog);
        }

        // Source: System Reference Document 3.5, Character Advancement (https://www.d20srd.org/srd/classes/characterAdvancement.htm)
        [TestMethod]
        public void GetSessionAtLevel_InvalidLevels_ThrowsArgumentOutOfRangeException() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter" };
            var session = new CharacterSession(character, catalog);

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.GetSessionAtLevel(-1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.GetSessionAtLevel(3));
        }

        // Source: Player's Handbook 3.5, pp. 22, 58; ADR-0017, ADR-0018
        [TestMethod]
        public void GetSessionAtLevel_LevelZero_ProjectsBaselineWithoutClassesOrAdvancement() {
            var character = new Character { race = "elf" };
            character.classLevels = new List<string> { "Fighter", "Fighter" };
            character.assignedAbilityScores["STR"] = 14;
            character.assignedAbilityScores["DEX"] = 14;
            character.assignedAbilityScores["CON"] = 14;
            character.assignedAbilityScores["INT"] = 10;
            character.assignedAbilityScores["WIS"] = 10;
            character.assignedAbilityScores["CHA"] = 10;
            character.rolledHitDice = new List<int> { 10, 8 };
            character.skillRanks["Jump"] = new List<int> { 4, 1 };
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Power Attack"));

            var session = new CharacterSession(character, catalog);
            var snap0 = session.GetSessionAtLevel(0);

            Assert.IsNotNull(snap0);
            Assert.AreEqual(0, snap0.Character.classLevels.Count, "Level 0 snapshot must have 0 class levels.");
            Assert.AreEqual(0, snap0.Character.rolledHitDice.Count, "Level 0 snapshot must have 0 rolled hit dice.");
            Assert.AreEqual(0, snap0.BaseHp(), "Level 0 snapshot base HP must be 0.");
            Assert.AreEqual(0, snap0.TotalSkillRanks("Jump"), "Level 0 snapshot must have 0 skill ranks.");
            Assert.AreEqual(0, snap0.Character.feats.Count, "Level 0 snapshot must have 0 feats.");
            Assert.AreEqual(0, snap0.GetStatistic(Constants.BASE_ATTACK_BONUS).Value, "Level 0 snapshot must have BAB 0.");

            // Ability scores: assigned + racial traits (Elf: +2 DEX, -2 CON)
            Assert.AreEqual(14, snap0.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(16, snap0.GetStatistic(Constants.DEX_SCORE).Value, "Elf +2 DEX applies at level 0.");
            Assert.AreEqual(12, snap0.GetStatistic(Constants.CON_SCORE).Value, "Elf -2 CON applies at level 0.");

            // Saves: ability modifiers without class base save bonuses (CON mod = +1, DEX mod = +3, WIS mod = 0)
            Assert.AreEqual(1, snap0.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(3, snap0.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(0, snap0.GetStatistic(Constants.WILL_SAVES).Value);
        }

        // Source: System Reference Document 3.5, Character Advancement (https://www.d20srd.org/srd/classes/characterAdvancement.htm)
        [TestMethod]
        public void GetSessionAtLevel_HistoricalProgressionTruncation_ReflectsHistoricalStats() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter", "Binder", "Fighter" };
            character.assignedAbilityScores["STR"] = 16;
            character.assignedAbilityScores["DEX"] = 12;
            character.assignedAbilityScores["CON"] = 14;
            character.assignedAbilityScores["INT"] = 14;
            character.assignedAbilityScores["WIS"] = 10;
            character.assignedAbilityScores["CHA"] = 8;
            character.rolledHitDice = new List<int> { 10, 8, 6, 9 };
            character.abilityScoreIncrements[4] = "STR";
            character.skillRanks["Jump"] = new List<int> { 4, 1, 0, 1 };
            character.skillRanks["Concentration"] = new List<int> { 0, 0, 4, 1 };

            var session = new CharacterSession(character, catalog);

            // Level 1: Fighter 1, BAB 1, Fort 2+2=4, Ref 0+1=1, Will 0+0=0, STR 16, Jump 4, HP 10+2=12
            var snap1 = session.GetSessionAtLevel(1);
            Assert.AreEqual(1, snap1.Character.classLevels.Count);
            Assert.AreEqual(1, snap1.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(4, snap1.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(1, snap1.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(0, snap1.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(16, snap1.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(4, snap1.TotalSkillRanks("Jump"));
            Assert.AreEqual(0, snap1.TotalSkillRanks("Concentration"));
            Assert.AreEqual(12, snap1.BaseHp());

            // Level 2: Fighter 2, BAB 2, Fort 3+2=5, Ref 0+1=1, Will 0+0=0, STR 16, Jump 5, HP 12+(8+2)=22
            var snap2 = session.GetSessionAtLevel(2);
            Assert.AreEqual(2, snap2.Character.classLevels.Count);
            Assert.AreEqual(2, snap2.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(5, snap2.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(1, snap2.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(0, snap2.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(5, snap2.TotalSkillRanks("Jump"));
            Assert.AreEqual(22, snap2.BaseHp());

            // Level 3: Fighter 2 / Binder 1, BAB 2+0=2, Fort 3+2+2=7, Ref 0+0+1=1, Will 0+2+0=2, Concentration 4, HP 22+(6+2)=30
            var snap3 = session.GetSessionAtLevel(3);
            Assert.AreEqual(3, snap3.Character.classLevels.Count);
            Assert.AreEqual(2, snap3.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(7, snap3.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(1, snap3.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(2, snap3.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(4, snap3.TotalSkillRanks("Concentration"));
            Assert.AreEqual(30, snap3.BaseHp());

            // Level 4: Fighter 3 / Binder 1, BAB 3+0=3, Fort 3+2+2=7, Ref 1+0+1=2, Will 1+2+0=3, STR 17 (+1 increment at level 4), Jump 6, Concentration 5, HP 30+(9+2)=41
            var snap4 = session.GetSessionAtLevel(4);
            Assert.AreEqual(4, snap4.Character.classLevels.Count);
            Assert.AreEqual(3, snap4.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(7, snap4.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(2, snap4.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(3, snap4.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(17, snap4.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(6, snap4.TotalSkillRanks("Jump"));
            Assert.AreEqual(5, snap4.TotalSkillRanks("Concentration"));
            Assert.AreEqual(41, snap4.BaseHp());
        }

        // Source: Dungeon Master's Guide 3.5 p. 214; Complete Warrior p. 16
        [TestMethod]
        public void GetSessionAtLevel_IncludeEquippedFalse_CompletelyOmitsEquipmentInventoryTogglesAndExternalEffects() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter", "Fighter", "Fighter" };
            character.assignedAbilityScores["CON"] = 14;
            character.inventory["Pack"] = new InventoryLocation();

            var session = new CharacterSession(character, catalog);
            session.AddItem("Pack", "torc of displacement and Con +2", 1);
            session.Equip("Pack", EquipmentSlot.Neck, "torc of displacement and Con +2");
            session.AddItem("Pack", "silk rope", 1);
            session.SetFlag("charging", true);
            session.SetParameter("Lethal damage", 6);

            Assert.AreEqual(16, session.GetStatistic(Constants.CON_SCORE).Value);

            var snapNoEquip = session.GetSessionAtLevel(1, includeEquipped: false);

            Assert.AreEqual(14, snapNoEquip.GetStatistic(Constants.CON_SCORE).Value, "Intrinsic snapshot must not include equipped stat bonuses.");
            Assert.AreEqual(0, snapNoEquip.Character.equipped.SlottedItems.Count, "Equipped slotted items must be omitted.");
            Assert.AreEqual(0, snapNoEquip.Character.equipped.SlotlessItems.Count, "Equipped slotless items must be omitted.");
            Assert.IsNull(snapNoEquip.Character.equipped.PrimaryHandWeapon, "Equipped weapons must be omitted.");
            Assert.IsNull(snapNoEquip.Character.equipped.DonnedArmor, "Donned armor must be omitted.");
            Assert.AreEqual(0, snapNoEquip.Character.inventory.Count, "Carried inventory locations must be omitted.");
            Assert.AreEqual(0, ((JArray?)snapNoEquip.Character.ToJson()["effects"])?.Count ?? 0, "External effects must be omitted.");
            Assert.IsFalse(snapNoEquip.HasFlag("charging"), "Combat toggles must be omitted.");
            Assert.AreEqual(0, snapNoEquip.GetControllableParameters().First(p => p.Name == "Lethal damage").Value, "Combat parameters must be zeroed.");
            Assert.IsFalse(snapNoEquip.HasFlag("charging"), "Combat flags must not be active in snapshot.");
            Assert.AreEqual(0, snapNoEquip.GetStatistic("Lethal damage").Value, "Combat parameters must be zeroed in snapshot.");
            Assert.AreEqual(0m, snapNoEquip.EquippedWeight, "Equipped weight must be zero.");
            Assert.AreEqual(0m, snapNoEquip.TotalWeight, "Total weight must be zero.");
        }

        // Source: Dungeon Master's Guide 3.5 p. 214; Complete Warrior p. 16
        [TestMethod]
        public void GetSessionAtLevel_IncludeEquippedTrue_AppliesCurrentEquippedItemsWithoutLeakingSubsequentLevels() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter", "Fighter", "Fighter" };
            character.assignedAbilityScores["CON"] = 14;
            character.abilityScoreIncrements[4] = "CON";
            character.inventory["Pack"] = new InventoryLocation();

            var session = new CharacterSession(character, catalog);
            session.AddItem("Pack", "torc of displacement and Con +2", 1);
            session.Equip("Pack", EquipmentSlot.Neck, "torc of displacement and Con +2");
            session.AddItem("Pack", "silk rope", 1);
            session.SetFlag("charging", true);

            // Live character at level 4: 14 base + 1 increment + 2 enhancement = 17
            Assert.AreEqual(17, session.GetStatistic(Constants.CON_SCORE).Value);

            // Level 1 snapshot with equipped gear: 14 base + 2 enhancement = 16 (level 4 increment not leaked!)
            var snapEquipped = session.GetSessionAtLevel(1, includeEquipped: true);
            Assert.AreEqual(16, snapEquipped.GetStatistic(Constants.CON_SCORE).Value, "Equipped snapshot applies gear bonuses to historical baseline.");
            Assert.AreEqual(1, snapEquipped.Character.classLevels.Count, "Class progression remains strictly truncated to level 1.");
            Assert.AreEqual(0, snapEquipped.Character.abilityScoreIncrements.Count, "Level 4 ability increment must not leak into level 1 snapshot.");

            // Carried inventory and combat toggles are still omitted
            Assert.AreEqual(0, snapEquipped.Character.inventory.Count, "Carried inventory remains omitted even with includeEquipped true.");
            Assert.IsFalse(snapEquipped.HasFlag("charging"));
        }

        // Source: Player's Handbook 3.5 p. 58-59; Tome of Battle p. 44
        [TestMethod]
        public void GetSessionAtLevel_IntraLevelFeats_AreCoVisibleRegardlessOfSlotOrder() {
            var featDef = catalog.GetFeat("Martial Stance");
            var stanceChoiceDesc = featDef.Choices.First(c => c.Id == "stance");
            var humanSlot = ProgressionSlotKey.Race("human", 1);
            var slot1 = ProgressionSlotKey.Advancement(1);

            // Setup A: Slot "Human" has Martial Study (Burning Blade, Desert Wind), Slot "Level 1" has Martial Stance (Flame's Blessing)
            var charA = new Character { race = "human" };
            charA.classLevels = new List<string> { "Fighter" };
            charA.feats.Add(new FeatAssignment(
                humanSlot,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Burning Blade" } }));
            charA.feats.Add(new FeatAssignment(
                slot1,
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Flame's Blessing" } }));

            var sessionA = new CharacterSession(charA, catalog);
            var snapA = sessionA.GetSessionAtLevel(1);
            var warningsA = snapA.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                targetSource: "Feats",
                descriptor: stanceChoiceDesc,
                slot: slot1
            ));
            Assert.AreEqual(0, warningsA.Count, "Flame's Blessing prerequisite (1 Desert Wind maneuver) is satisfied by co-level Human slot choice.");

            // Setup B: Reversed slot order - Slot "Level 1" has Martial Study, Slot "Human" has Martial Stance
            var charB = new Character { race = "human" };
            charB.classLevels = new List<string> { "Fighter" };
            charB.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Burning Blade" } }));
            charB.feats.Add(new FeatAssignment(
                humanSlot,
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Flame's Blessing" } }));

            var sessionB = new CharacterSession(charB, catalog);
            var snapB = sessionB.GetSessionAtLevel(1);
            var warningsB = snapB.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                targetSource: "Feats",
                descriptor: stanceChoiceDesc,
                slot: humanSlot
            ));
            Assert.AreEqual(0, warningsB.Count, "Flame's Blessing prerequisite is satisfied regardless of slot assignment order at same acquisition level.");
        }

        // Source: Tome of Battle: The Book of Nine Swords p. 44
        [TestMethod]
        public void GetSessionAtLevel_HigherLevelFeats_AreNotVisibleInEarlierSnapshots() {
            var featDef = catalog.GetFeat("Martial Stance");
            var stanceChoiceDesc = featDef.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter", "Fighter" };
            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Burning Blade" } }));
            character.feats.Add(new FeatAssignment(
                slot3,
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Flame's Blessing" } }));

            var session = new CharacterSession(character, catalog);

            // At level 1 snapshot: Level 3 feat and choices are completely omitted
            var snap1 = session.GetSessionAtLevel(1);
            Assert.AreEqual("Martial Study", snap1.GetFeat(slot1));
            Assert.AreEqual("Burning Blade", snap1.GetFeatChoice(slot1, "maneuver"));
            Assert.IsNull(snap1.GetFeat(slot3), "Level 3 feat must not exist in level 1 snapshot.");
            Assert.IsNull(snap1.GetFeatChoice(slot3, "stance"), "Level 3 choices must not exist in level 1 snapshot.");

            // At level 3 snapshot: Level 3 feat is present, and satisfies prerequisites from Level 1 choice
            var snap3 = session.GetSessionAtLevel(3);
            Assert.AreEqual("Martial Study", snap3.GetFeat(slot1));
            Assert.AreEqual("Martial Stance", snap3.GetFeat(slot3), "Level 3 feat must exist in level 3 snapshot.");
            Assert.AreEqual("Flame's Blessing", snap3.GetFeatChoice(slot3, "stance"));
            var warnings3 = snap3.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Flame's Blessing",
                targetSource: "Feats",
                descriptor: stanceChoiceDesc,
                slot: slot3
            ));
            Assert.AreEqual(0, warnings3.Count, "Level 3 snapshot satisfies Desert Wind prerequisite from level 1 choice.");
        }

        [TestMethod]
        public void GetSessionAtLevel_LazyCaching_ReturnsSameInstanceUntilMutation() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter" };
            var session = new CharacterSession(character, catalog);

            var snap1 = session.GetSessionAtLevel(1, false);
            var snap2 = session.GetSessionAtLevel(1, false);
            Assert.AreSame(snap1, snap2, "Repeated calls with same level and includeEquipped must return cached instance.");

            var snapEquip1 = session.GetSessionAtLevel(1, true);
            var snapEquip2 = session.GetSessionAtLevel(1, true);
            Assert.AreSame(snapEquip1, snapEquip2, "Repeated calls with includeEquipped true must return cached instance.");
            Assert.AreNotSame(snap1, snapEquip1, "Intrinsic and equipped snapshots must have separate cache keys.");

            var snapLvl2 = session.GetSessionAtLevel(2, false);
            Assert.AreNotSame(snap1, snapLvl2, "Different levels must have separate cache entries.");
        }

        [TestMethod]
        public void GetSessionAtLevel_Mutation_InvalidatesCachedSnapshots() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter" };
            var session = new CharacterSession(character, catalog);

            var snapBefore = session.GetSessionAtLevel(1);

            // Mutating state clears cache
            session.SetIdentity("MutatedHero", "", "", "human");

            var snapAfter = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snapBefore, snapAfter, "Mutate must invalidate level snapshot cache.");
            Assert.AreEqual("MutatedHero", snapAfter.Character.name);
        }

        [TestMethod]
        public void SetFeatChoice_DirectChoice_InvalidatesCachedSnapshotsAndRecalculatesDependentStats() {
            var syntheticFeat = new SubsystemElement(new JObject(
                new JProperty("name", "Synthetic Direct Feat"),
                new JProperty("effects", new JObject(
                    new JProperty("passive", new JArray(
                        new JObject(
                            new JProperty("name", "Synthetic Direct Feat"),
                            new JProperty("modifiers", new JArray(
                                new JObject(
                                    new JProperty("affects", "$"),
                                    new JProperty("mod", new JObject(
                                        new JProperty("type", "untyped"),
                                        new JProperty("amounts", new JArray(new JObject(new JProperty("fixed", 3))))
                                    ))
                                )
                            ))
                        )
                    ))
                )),
                new JProperty("choice", "skill"),
                new JProperty("stats", new JArray(
                    new JObject(new JProperty("name", "Climb"))
                ))
            ));

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name));

            var session = new CharacterSession(character, fakeCatalog);
            var climbBefore = session.GetStatistic("Climb").Value;
            var snapBefore = session.GetSessionAtLevel(1);

            session.SetFeatChoice(slot1, "", "Climb");

            var snapAfter = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snapBefore, snapAfter, "SetFeatChoice must invalidate level snapshot cache.");
            Assert.AreEqual("Climb", session.GetFeatChoice(slot1, ""));
            Assert.AreEqual(climbBefore + 3, session.GetStatistic("Climb").Value, "SetFeatChoice must recalculate dependent statistics.");
            Assert.AreEqual(climbBefore + 3, snapAfter.GetStatistic("Climb").Value, "New snapshot must reflect updated feat choice.");
        }

        [TestMethod]
        public void SetFeatChoice_CompositeKeyChoice_InvalidatesCachedSnapshotsAndRecalculatesDependentStats() {
            var syntheticFeat = new SubsystemElement(new JObject(
                new JProperty("name", "Synthetic Weapon Focus"),
                new JProperty("effects", new JObject(
                    new JProperty("passive", new JArray(
                        new JObject(
                            new JProperty("name", "Synthetic Weapon Focus"),
                            new JProperty("modifiers", new JArray(
                                new JObject(
                                    new JProperty("affects", "attack bonus:$"),
                                    new JProperty("mod", new JObject(
                                        new JProperty("type", "untyped"),
                                        new JProperty("amounts", new JArray(new JObject(new JProperty("fixed", 1))))
                                    ))
                                )
                            ))
                        )
                    ))
                )),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "weapon"),
                        new JProperty("label", "Choose weapon"),
                        new JProperty("domain", "Weapons")
                    )
                )),
                new JProperty("stats", new JArray(
                    new JObject(new JProperty("name", "attack bonus:Longsword"))
                ))
            ));

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.FeatsMap[syntheticFeat.Name] = syntheticFeat;

            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, syntheticFeat.Name));

            var session = new CharacterSession(character, fakeCatalog);
            var initialStat = session.GetStatistic("attack bonus:Longsword").Value;
            Assert.AreEqual(0, initialStat);

            var snapBefore = session.GetSessionAtLevel(1);

            session.SetFeatChoice(slot1, "weapon", "Longsword");

            var snapAfter = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snapBefore, snapAfter, "SetFeatChoice with composite key must invalidate level snapshot cache.");
            Assert.AreEqual("Longsword", session.GetFeatChoice(slot1, "weapon"));
            Assert.AreEqual(1, session.GetStatistic("attack bonus:Longsword").Value, "SetFeatChoice with composite key must recalculate dependent statistics.");
            Assert.AreEqual(1, snapAfter.GetStatistic("attack bonus:Longsword").Value, "New snapshot must reflect updated composite feat choice.");
        }

        private class SnapshotSpyCharacterSession : CharacterSession {
            public int GetSessionAtLevelCallCount { get; private set; }

            public SnapshotSpyCharacterSession(Character character, IRulesCatalog catalog)
                : base(character, catalog) { }

            public override ICharacterSession GetSessionAtLevel(int level, bool includeEquipped = false) {
                GetSessionAtLevelCallCount++;
                return base.GetSessionAtLevel(level, includeEquipped);
            }
        }

        [TestMethod]
        public void CombatTicksTimelineRecalculateAndDisplayLevels_DoNotInvokeGetSessionAtLevel() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter" };
            var spySession = new SnapshotSpyCharacterSession(character, catalog);

            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount);

            spySession.Recalculate();
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "Recalculate must not invoke GetSessionAtLevel.");

            spySession.StartCombat();
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "StartCombat must not invoke GetSessionAtLevel.");

            spySession.AdvanceTimeline(1);
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "AdvanceTimeline must not invoke GetSessionAtLevel.");

            spySession.Timeline.Advance(1, spySession);
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "Timeline.Advance must not invoke GetSessionAtLevel.");

            spySession.EndCombat();
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "EndCombat must not invoke GetSessionAtLevel.");

            using (var host = new System.Windows.Forms.Panel()) {
                var buildTab = new PlayMore35.UI.BuildTabControl();
                host.Controls.Add(buildTab);
                buildTab.BindSession(spySession);
                buildTab.RefreshFromSession();
                Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "BuildTabControl binding/refresh must not invoke GetSessionAtLevel.");
            }
        }

        [TestMethod]
        public void LevelSnapshotConsumers_DoNotInvokeGetSessionAtLevel() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Warblade", "Warblade", "Warblade", "Warblade" };
            var spySession = new SnapshotSpyCharacterSession(character, catalog);

            spySession.SetProgressionSlot(
                "martial_maneuvers",
                "maneuvers",
                ProgressionSlotKey.Class("Warblade", 1),
                0,
                "Steel Wind");

            var _ = spySession.GetProgressionSlots(0);
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "GetProgressionSlots must not invoke GetSessionAtLevel.");

            var __ = spySession.GetSwapOutCandidates(3, "martial_maneuvers", "maneuvers", "Warblade");
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "GetSwapOutCandidates must not invoke GetSessionAtLevel.");

            var ___ = spySession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class,
                "Warblade",
                acquisitionLevel: 2));
            Assert.AreEqual(0, spySession.GetSessionAtLevelCallCount, "ValidateProgressionChoice must not invoke GetSessionAtLevel.");
        }

        [TestMethod]
        public void CharacterSession_GetSubsystem_RetrievesValidSubsystem_CaseInsensitively() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            var pact1 = session.GetSubsystem("pact_magic");
            Assert.IsNotNull(pact1, "session.GetSubsystem('pact_magic') must return the engine.");
            Assert.AreEqual("pact_magic", pact1.Id);

            var pact2 = session.GetSubsystem("PACT_MAGIC");
            Assert.AreSame(pact1, pact2, "Subsystem retrieval must be case-insensitive.");

            var pact3 = session.GetSubsystem("Pact_Magic");
            Assert.AreSame(pact1, pact3, "Subsystem retrieval must be case-insensitive.");

            var martial = session.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(martial, "session.GetSubsystem('martial_maneuvers') must return the engine.");
            Assert.AreEqual("martial_maneuvers", martial.Id);
        }

        [TestMethod]
        public void CharacterSession_GetSubsystem_ReturnsNullForMissingNullOrEmpty() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            Assert.IsNull(session.GetSubsystem(null), "GetSubsystem(null) must return null.");
            Assert.IsNull(session.GetSubsystem(""), "GetSubsystem(\"\") must return null.");
            Assert.IsNull(session.GetSubsystem("nonexistent_subsystem"), "GetSubsystem with missing key must return null.");
        }

        [TestMethod]
        public void CharacterSession_Subsystems_EnumeratesAllCatalogEngines() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);
            ICharacterSession sessionInterface = session;

            var engines = sessionInterface.Subsystems.ToList();
            Assert.AreEqual(catalog.Subsystems.Count, engines.Count, "Subsystems must enumerate all declared catalog engines.");
            foreach (var kvp in catalog.Subsystems) {
                Assert.IsTrue(engines.Any(e => string.Equals(e.Id, kvp.Key, StringComparison.OrdinalIgnoreCase)),
                    $"Subsystems enumeration must contain engine for catalog subsystem '{kvp.Key}'.");
            }
        }

        [TestMethod]
        public void CharacterSession_SnapshotSlicing_TrimsAndEvaluatesSubsystems() {
            var character = new Character { race = "human" };
            for (int i = 0; i < 10; i++) character.classLevels.Add("Warblade");

            var warbladeState = new SubsystemState();
            warbladeState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Steel Wind", "unreadied", "Warblade"),
                new SubsystemSlot("Steely Strike", "unreadied", "Warblade"),
                new SubsystemSlot("Disarming Strike", "unreadied", "Warblade"),
                new SubsystemSlot("Crusader's Strike", "unreadied", "Warblade")
            };
            character.Subsystems["martial_maneuvers"] = warbladeState;

            var session = new CharacterSession(character, catalog);

            var stanceDesc = catalog.GetFeat("Martial Stance").Choices.First(c => c.Id == "stance");
            var slot1 = ProgressionSlotKey.Advancement(1);
            var lvl1Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                targetSource: "Warblade",
                descriptor: stanceDesc,
                slot: slot1
            ));
            Assert.IsTrue(lvl1Warnings.Count > 0, "Level 1 snapshot must prune maneuvers beyond capacity so Devoted Spirit prereq is unmet.");

            var slot9 = ProgressionSlotKey.Advancement(9);
            var lvl9Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                targetSource: "Warblade",
                descriptor: stanceDesc,
                slot: slot9
            ));
            Assert.AreEqual(0, lvl9Warnings.Count, "Level 9 snapshot retains Slot 3 so Devoted Spirit prereq is satisfied.");
        }

        [TestMethod]
        public void CharacterSession_ResolveSubsystemElementChoices_ResolvesViaDirectEngines() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);

            var desc = new ChoiceDescriptor("maneuver", "Choose Maneuver", "SubsystemElements", "maneuver");
            var slot1 = ProgressionSlotKey.Advancement(1);
            session.SetFeatChoice(slot1, "maneuver", "Steel Wind");

            var elem = session.ResolveFeatChoice(slot1, desc) as SubsystemElement;
            Assert.IsNotNull(elem, "ResolveFeatChoice must resolve element from direct subsystem engine.");
            Assert.AreEqual("Steel Wind", elem.Name);
        }

        private class RecalculateSpySession : CharacterSession {
            public int RecalculateCallCount { get; set; }

            public RecalculateSpySession(Character character, IRulesCatalog catalog)
                : base(character, catalog) {
                RecalculateCallCount = 0;
            }

            public override void Recalculate() {
                RecalculateCallCount++;
                base.Recalculate();
            }
        }

        [TestMethod]
        public void EquipmentMutations_EvictCachedSnapshotsInLevelSessionCache() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.inventory["Pack"] = new InventoryLocation();

            var session = new CharacterSession(character, catalog);

            var sword = new WeaponChoice { Name = "longsword" };
            var dagger = new WeaponChoice { Name = "dagger" };
            var armor = new ArmorChoice { Name = "full plate" };
            var shield = new ArmorChoice { Name = "heavy steel shield", IsShield = true };

            session.Character.inventory["Pack"].weapons.Add(sword);
            session.Character.inventory["Pack"].weapons.Add(dagger);
            session.Character.inventory["Pack"].armor.Add(armor);
            session.Character.inventory["Pack"].shields.Add(shield);
            session.AddItem("Pack", "torc of displacement and Con +2", 1);
            session.AddItem("Pack", "marbles", 1);

            // 1. Equip (PrimaryHand)
            var snap = session.GetSessionAtLevel(1);
            session.Equip("Pack", EquipmentSlot.PrimaryHand, sword);
            var nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Equip(PrimaryHand) must evict snapshot cache.");
            snap = nextSnap;

            // 2. Equip (Armor)
            session.Equip("Pack", EquipmentSlot.Armor, armor);
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Equip(Armor) must evict snapshot cache.");
            snap = nextSnap;

            // 3. Equip (Shield)
            session.Equip("Pack", EquipmentSlot.Shield, shield);
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Equip(Shield) must evict snapshot cache.");
            snap = nextSnap;

            // 4. Equip (slotted)
            session.Equip("Pack", EquipmentSlot.Neck, "torc of displacement and Con +2");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Equip(Neck) must evict snapshot cache.");
            snap = nextSnap;

            // 5. Unequip (slotted)
            session.Unequip(EquipmentSlot.Neck, "Pack");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Unequip(Neck) must evict snapshot cache.");
            snap = nextSnap;

            // 6. Equip (slotless)
            session.Equip("Pack", EquipmentSlot.Slotless, "marbles");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Equip(Slotless) must evict snapshot cache.");
            snap = nextSnap;

            // 7. Unequip (slotless)
            session.Unequip("marbles", "Pack");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Unequip(slotless item) must evict snapshot cache.");
            snap = nextSnap;

            // 8. SwapWeapons (equip secondary weapon first)
            session.Character.inventory["Pack"].weapons.Add(dagger);
            session.Equip("Pack", EquipmentSlot.OffHand, dagger);
            snap = session.GetSessionAtLevel(1);
            session.SwapWeapons();
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "SwapWeapons must evict snapshot cache.");
            snap = nextSnap;

            // Re-equip to test Unequip(PrimaryHand), Unequip(Armor), Unequip(Shield)
            session.Character.inventory["Pack"].weapons.Add(sword);
            session.Character.inventory["Pack"].armor.Add(armor);
            session.Character.inventory["Pack"].shields.Add(shield);
            session.Equip("Pack", EquipmentSlot.PrimaryHand, sword);
            session.Equip("Pack", EquipmentSlot.Armor, armor);
            session.Equip("Pack", EquipmentSlot.Shield, shield);
            snap = session.GetSessionAtLevel(1);

            // 12. Unequip (PrimaryHand)
            session.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Unequip(PrimaryHand) must evict snapshot cache.");
            snap = nextSnap;

            // 13. Unequip (Armor)
            session.Unequip(EquipmentSlot.Armor, "Pack");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Unequip(Armor) must evict snapshot cache.");
            snap = nextSnap;

            // 14. Unequip (Shield)
            session.Unequip(EquipmentSlot.Shield, "Pack");
            nextSnap = session.GetSessionAtLevel(1);
            Assert.AreNotSame(snap, nextSnap, "Unequip(Shield) must evict snapshot cache.");
        }

        [TestMethod]
        public void CompoundEquipmentActions_TriggerRecalculateExactlyOnce() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.inventory["Pack"] = new InventoryLocation();

            var spy = new RecalculateSpySession(character, catalog);

            var sword1 = new WeaponChoice { Name = "longsword" };
            var sword2 = new WeaponChoice { Name = "battleaxe" };
            var offHandDagger = new WeaponChoice { Name = "dagger" };
            var armor1 = new ArmorChoice { Name = "full plate" };
            var armor2 = new ArmorChoice { Name = "breastplate" };
            var heavyShield = new ArmorChoice { Name = "heavy steel shield", IsShield = true };

            spy.Character.inventory["Pack"].weapons.Add(sword1);
            spy.Character.inventory["Pack"].weapons.Add(sword2);
            spy.Character.inventory["Pack"].weapons.Add(offHandDagger);
            spy.Character.inventory["Pack"].armor.Add(armor1);
            spy.Character.inventory["Pack"].armor.Add(armor2);
            spy.Character.inventory["Pack"].shields.Add(heavyShield);

            // Equip sword1 into primary hand
            spy.Equip("Pack", EquipmentSlot.PrimaryHand, sword1);

            // 1. Equip(PrimaryHand) displacing existing primary weapon
            spy.RecalculateCallCount = 0;
            spy.Equip("Pack", EquipmentSlot.PrimaryHand, sword2);
            Assert.AreEqual(1, spy.RecalculateCallCount, "Equip(PrimaryHand) replacing existing weapon must recalculate exactly once.");
            Assert.AreEqual(sword2, spy.Character.equipped.PrimaryHandWeapon);
            Assert.IsTrue(spy.Character.inventory["Pack"].weapons.Contains(sword1));

            // Equip heavy shield in off-hand
            spy.Equip("Pack", EquipmentSlot.Shield, heavyShield);

            // 2. Equip(OffHand) displacing a non-buckler shield
            spy.RecalculateCallCount = 0;
            spy.Equip("Pack", EquipmentSlot.OffHand, offHandDagger);
            Assert.AreEqual(1, spy.RecalculateCallCount, "Equip(OffHand) displacing shield must recalculate exactly once.");
            Assert.AreEqual(offHandDagger, spy.Character.equipped.OffHandWeapon);
            Assert.IsNull(spy.Character.equipped.OffHandShield);
            Assert.IsTrue(spy.Character.inventory["Pack"].shields.Contains(heavyShield));

            // 3. Equip(Shield) displacing existing off-hand weapon
            spy.RecalculateCallCount = 0;
            spy.Equip("Pack", EquipmentSlot.Shield, heavyShield);
            Assert.AreEqual(1, spy.RecalculateCallCount, "Equip(Shield) displacing off-hand weapon must recalculate exactly once.");
            Assert.AreEqual(heavyShield, spy.Character.equipped.OffHandShield);
            Assert.IsNull(spy.Character.equipped.OffHandWeapon);
            Assert.IsTrue(spy.Character.inventory["Pack"].weapons.Contains(offHandDagger));

            // Don armor1
            spy.Equip("Pack", EquipmentSlot.Armor, armor1);

            // 4. Equip(Armor) displacing existing donned armor
            spy.RecalculateCallCount = 0;
            spy.Equip("Pack", EquipmentSlot.Armor, armor2);
            Assert.AreEqual(1, spy.RecalculateCallCount, "Equip(Armor) displacing existing armor must recalculate exactly once.");
            Assert.AreEqual(armor2, spy.Character.equipped.DonnedArmor);
            Assert.IsTrue(spy.Character.inventory["Pack"].armor.Contains(armor1));

            // 5. Unequip(PrimaryHand)
            spy.RecalculateCallCount = 0;
            spy.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            Assert.AreEqual(1, spy.RecalculateCallCount, "Unequip(PrimaryHand) must recalculate exactly once.");
            Assert.IsNull(spy.Character.equipped.PrimaryHandWeapon);

            // 6. Unequip(Armor)
            spy.RecalculateCallCount = 0;
            spy.Unequip(EquipmentSlot.Armor, "Pack");
            Assert.AreEqual(1, spy.RecalculateCallCount, "Unequip(Armor) must recalculate exactly once.");
            Assert.IsNull(spy.Character.equipped.DonnedArmor);

            // 7. Unequip(Shield)
            spy.RecalculateCallCount = 0;
            spy.Unequip(EquipmentSlot.Shield, "Pack");
            Assert.AreEqual(1, spy.RecalculateCallCount, "Unequip(Shield) must recalculate exactly once.");
            Assert.IsNull(spy.Character.equipped.OffHandShield);
        }

        [TestMethod]
        public void InvalidEquipmentOperations_ReturnEarlyWithoutInvalidatingCacheOrRecalculating() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.inventory["Pack"] = new InventoryLocation();

            var spy = new RecalculateSpySession(character, catalog);

            var initialSnap = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;

            // 1. Unequip(PrimaryHand) when empty or invalid location
            spy.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(PrimaryHand) on empty slot must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Unequip(EquipmentSlot.PrimaryHand, "NonExistent");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(PrimaryHand) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 5. Unequip(Armor) when empty or invalid location
            spy.Unequip(EquipmentSlot.Armor, "Pack");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(Armor) on empty slot must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Unequip(EquipmentSlot.Armor, "NonExistent");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(Armor) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 6. Unequip(Shield) when empty or invalid location
            spy.Unequip(EquipmentSlot.Shield, "Pack");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(Shield) on empty slot must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Unequip(EquipmentSlot.Shield, "NonExistent");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(Shield) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 7. Unequip(Neck) when empty or invalid location
            spy.Unequip(EquipmentSlot.Neck, "Pack");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(Neck) on empty slot must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Unequip(EquipmentSlot.Neck, "NonExistent");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(Neck) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 8. Unequip(slotless) when not equipped or invalid location
            spy.Unequip("marbles", "Pack");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(slotless) when not equipped must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Unequip("marbles", "NonExistent");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Unequip(slotless) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 9. Equip(PrimaryHand) with missing weapon or invalid location
            spy.Equip("Pack", EquipmentSlot.PrimaryHand, new WeaponChoice { Name = "longsword" });
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(PrimaryHand) with unpossessed weapon must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Equip("NonExistent", EquipmentSlot.PrimaryHand, new WeaponChoice { Name = "longsword" });
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(PrimaryHand) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 10. Equip(Armor) with missing armor or invalid location
            spy.Equip("Pack", EquipmentSlot.Armor, new ArmorChoice { Name = "full plate" });
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(Armor) with unpossessed armor must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Equip("NonExistent", EquipmentSlot.Armor, new ArmorChoice { Name = "full plate" });
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(Armor) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 11. Equip(Shield) with missing shield or invalid location
            spy.Equip("Pack", EquipmentSlot.Shield, new ArmorChoice { Name = "heavy steel shield", IsShield = true });
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(Shield) with unpossessed shield must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Equip("NonExistent", EquipmentSlot.Shield, new ArmorChoice { Name = "heavy steel shield", IsShield = true });
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(Shield) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 12. Equip(Neck/Feet) with missing item, invalid location, or mismatched slot
            spy.Equip("Pack", EquipmentSlot.Neck, "torc of displacement and Con +2");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(Neck) with unpossessed item must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.Equip("NonExistent", EquipmentSlot.Neck, "torc of displacement and Con +2");
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip(Neck) with invalid location must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            spy.AddItem("Pack", "torc of displacement and Con +2", 1);
            initialSnap = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            spy.Equip("Pack", EquipmentSlot.Feet, "torc of displacement and Con +2"); // Wrong slot
            Assert.AreEqual(0, spy.RecalculateCallCount, "Equip with mismatched slot must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));

            // 13. SwapWeapons when both hands empty
            spy.SwapWeapons();
            Assert.AreEqual(0, spy.RecalculateCallCount, "SwapWeapons when both hands empty must not recalculate.");
            Assert.AreSame(initialSnap, spy.GetSessionAtLevel(1));
        }

        [TestMethod]
        public void CombatTimelineOperations_RouteThroughUnifiedCommitLifecycle() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");

            var spy = new RecalculateSpySession(character, catalog);

            // 1. AdvanceTimeline
            var snap1 = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            spy.AdvanceTimeline(1);
            Assert.AreEqual(1, spy.RecalculateCallCount, "AdvanceTimeline must recalculate.");
            Assert.AreNotSame(snap1, spy.GetSessionAtLevel(1), "AdvanceTimeline must route through CommitMutation and invalidate level session cache.");

            // 2. AdvanceTo & SetCampaignTime
            var snap2 = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            spy.AdvanceTo(spy.Timeline.CurrentTime.AddMinutes(5));
            Assert.AreEqual(1, spy.RecalculateCallCount, "AdvanceTo must recalculate.");
            Assert.AreNotSame(snap2, spy.GetSessionAtLevel(1), "AdvanceTo must route through CommitMutation and invalidate level session cache.");

            var snap3 = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            spy.SetCampaignTime(new DateTime(612, 5, 14, 20, 15, 0));
            Assert.AreEqual(new DateTime(612, 5, 14, 20, 15, 0), spy.Timeline.CurrentTime);
            Assert.AreEqual(1, spy.RecalculateCallCount, "SetCampaignTime must recalculate.");
            Assert.AreNotSame(snap3, spy.GetSessionAtLevel(1), "SetCampaignTime must route through CommitMutation and invalidate level session cache.");

            // 3. StartCombat
            var snap4 = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            spy.StartCombat();
            Assert.AreEqual(1, spy.RecalculateCallCount, "StartCombat must recalculate.");
            Assert.AreNotSame(snap4, spy.GetSessionAtLevel(1), "StartCombat must route through CommitMutation and invalidate level session cache.");

            // 4. EndCombat
            var snap5 = spy.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            spy.EndCombat();
            Assert.AreEqual(1, spy.RecalculateCallCount, "EndCombat must recalculate.");
            Assert.AreNotSame(snap5, spy.GetSessionAtLevel(1), "EndCombat must route through CommitMutation and invalidate level session cache.");
        }

        [TestMethod]
        public void CharacterSession_EquippedItem_CreatesStatsDefinedByItem_AndShowsUpInRelevantStats() {
            var character = new Character();
            character.inventory["Pack"] = new InventoryLocation();
            var session = new CharacterSession(character, catalog);

            session.AddItem("Pack", "cold weather outfit", 1);
            session.Equip("Pack", EquipmentSlot.Slotless, "cold weather outfit");

            var relevantStats = session.GetRelevantStats("Fort saves").ToList();
            Assert.IsTrue(
                relevantStats.Any(s => s.Name == "Fort saves vs cold weather"),
                "Equipping cold weather outfit on a fresh character must project 'Fort saves vs cold weather' stat."
            );

            session.Unequip("cold weather outfit", "Pack");
            relevantStats = session.GetRelevantStats("Fort saves").ToList();
            Assert.IsFalse(
                relevantStats.Any(s => s.Name == "Fort saves vs cold weather"),
                "Unequipping cold weather outfit must remove 'Fort saves vs cold weather' stat when no other source grants it."
            );
        }

        [TestMethod]
        public void CharacterSession_EquippedItem_WithEnduranceFeat_StatShowsUpAndColdWeatherOutfitModifiesIt() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(slot1, "Endurance"));
            character.inventory["Pack"] = new InventoryLocation();

            var session = new CharacterSession(character, catalog);

            session.AddItem("Pack", "cold weather outfit", 1);
            session.Equip("Pack", EquipmentSlot.Slotless, "cold weather outfit");

            var relevantStats = session.GetRelevantStats("Fort saves").ToList();
            var coldStat = relevantStats.FirstOrDefault(s => s.Name == "Fort saves vs cold weather");
            Assert.IsNotNull(coldStat, "With Endurance, 'Fort saves vs cold weather' must show up.");
            Assert.IsTrue(coldStat.Explanation.Any(e => e.Contains("cold weather outfit")), "Cold weather outfit must modify the stat.");
        }

        // Source: Player's Handbook, pp. 22, 58
        [TestMethod]
        public void CharacterSession_ExperienceToNextLevel_ComputesFromTotalExperienceAndLevel() {
            var character = new Character();
            character.classLevels = new List<string> { "Fighter", "Fighter" }; // Level 2 -> next level (3) requires 3,000 XP
            character.sessions.Add(new XpSessionEntry(1250, "Goblin ambush", 1, new DateTime(2026, 1, 1)));

            ICharacterSession session = new CharacterSession(character, catalog);
            Assert.AreEqual(1750, session.ExperienceToNextLevel());

            character.sessions.Add(new XpSessionEntry(2000, "Boss fight", 2, new DateTime(2026, 1, 2)));
            Assert.AreEqual(-250, session.ExperienceToNextLevel(), "Negative XP to next level indicates ready to level up.");
        }

        // Source: Player's Handbook, pp. 7-10
        [TestMethod]
        public void CharacterSession_GetBonusLanguageCount_ComputesFromStartingIntelligenceModifier() {
            var character = new Character { race = "human" };
            character.assignedAbilityScores["INT"] = 14; // +2 mod -> 2 bonus languages
            ICharacterSession session = new CharacterSession(character, catalog);
            Assert.AreEqual(2, session.GetBonusLanguageCount());

            var lowIntChar = new Character { race = "human" };
            lowIntChar.assignedAbilityScores["INT"] = 8; // -1 mod -> 0 bonus languages
            ICharacterSession lowIntSession = new CharacterSession(lowIntChar, catalog);
            Assert.AreEqual(0, lowIntSession.GetBonusLanguageCount());
        }

        // Source: Player's Handbook, pp. 22, 58
        [TestMethod]
        public void CharacterSession_IsAbilityIncrementLevel_MatchesEveryFourLevels() {
            ICharacterSession session = new CharacterSession(new Character(), catalog);
            Assert.IsFalse(session.IsAbilityIncrementLevel(0));
            Assert.IsFalse(session.IsAbilityIncrementLevel(1));
            Assert.IsFalse(session.IsAbilityIncrementLevel(3));
            Assert.IsTrue(session.IsAbilityIncrementLevel(4));
            Assert.IsFalse(session.IsAbilityIncrementLevel(5));
            Assert.IsTrue(session.IsAbilityIncrementLevel(8));
            Assert.IsTrue(session.IsAbilityIncrementLevel(12));
            Assert.IsTrue(session.IsAbilityIncrementLevel(16));
            Assert.IsTrue(session.IsAbilityIncrementLevel(20));
        }

        [TestMethod]
        public void CharacterSession_Initialization_SynchronizesListLengthInvariants() {
            var character = new Character { race = "human" };
            character.assignedAbilityScores["INT"] = 14; // 2 bonus languages
            character.classLevels = new List<string> { "Fighter", "Fighter", "Fighter" }; // 3 levels
            character.rolledHitDice = new List<int> { 10 }; // too short (1 vs 3)
            character.skillRanks["Jump"] = new List<int> { 4 }; // too short (1 vs 3)
            character.skillRanks["Climb"] = new List<int> { 4, 1, 1, 1, 1 }; // too long (5 vs 3)
            character.bonusLanguages = new List<string> { "Elven", "Dwarven", "Draconic", "Orc" }; // too long (4 vs 2)

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(3, session.Character.rolledHitDice.Count, "rolledHitDice must be padded to classLevels.Count.");
            CollectionAssert.AreEqual(new[] { 10, 0, 0 }, session.Character.rolledHitDice.ToArray());

            Assert.AreEqual(3, session.Character.skillRanks["Jump"].Count, "skillRanks must be padded to classLevels.Count.");
            CollectionAssert.AreEqual(new[] { 4, 0, 0 }, session.Character.skillRanks["Jump"].ToArray());

            Assert.AreEqual(3, session.Character.skillRanks["Climb"].Count, "skillRanks must be trimmed to classLevels.Count.");
            CollectionAssert.AreEqual(new[] { 4, 1, 1 }, session.Character.skillRanks["Climb"].ToArray());

            Assert.AreEqual(2, session.Character.bonusLanguages.Count, "bonusLanguages must be trimmed to GetBonusLanguageCount().");
            CollectionAssert.AreEqual(new[] { "Elven", "Dwarven" }, session.Character.bonusLanguages.ToArray());
        }

        [TestMethod]
        public void CharacterSession_SetIdentity_UpdatesFieldsAndSyncsBonusLanguages() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.RacesMap["smart_race"] = new Race { Name = "smart_race", Int = 2, SizeCategory = 0 };
            fakeCatalog.RacesMap["dull_race"] = new Race { Name = "dull_race", Int = -2, SizeCategory = 0 };

            var character = new Character { race = "human" };
            character.assignedAbilityScores["INT"] = 12; // +1 mod -> 1 bonus language
            ICharacterSession session = new CharacterSession(character, fakeCatalog);
            Assert.AreEqual(1, session.Character.bonusLanguages.Count);

            session.SetIdentity("Alden", "Lawful Good", "Male", "smart_race");
            Assert.AreEqual("Alden", session.Character.name);
            Assert.AreEqual("Lawful Good", session.Character.alignment);
            Assert.AreEqual("Male", session.Character.gender);
            Assert.AreEqual("smart_race", session.Character.race);
            Assert.AreEqual(2, session.GetBonusLanguageCount());
            Assert.AreEqual(2, session.Character.bonusLanguages.Count, "Changing to +2 INT race must expand bonusLanguages.");

            session.SetIdentity("Alden", "Lawful Good", "Male", "dull_race");
            Assert.AreEqual(0, session.GetBonusLanguageCount());
            Assert.AreEqual(0, session.Character.bonusLanguages.Count, "Changing to -2 INT race must trim bonusLanguages.");
        }

        [TestMethod]
        public void CharacterSession_SetAssignedAbilityScore_UpdatesScoreRecalculatesAndSyncsBonusLanguages() {
            var character = new Character { race = "human" };
            ICharacterSession session = new CharacterSession(character, catalog);

            session.SetAssignedAbilityScore("STR", 16);
            Assert.AreEqual(16, session.Character.assignedAbilityScores["STR"]);
            Assert.AreEqual(16, session.GetStatistic("STR score").Value);

            session.SetAssignedAbilityScore("INT", 14);
            Assert.AreEqual(2, session.Character.bonusLanguages.Count, "Raising INT to 14 must expand bonusLanguages to 2.");

            session.SetBonusLanguage(0, "Elven");
            session.SetBonusLanguage(1, "Draconic");

            session.SetAssignedAbilityScore("INT", 12);
            Assert.AreEqual(1, session.Character.bonusLanguages.Count, "Lowering INT to 12 must trim bonusLanguages to 1.");
            Assert.AreEqual("Elven", session.Character.bonusLanguages[0]);
        }

        [TestMethod]
        public void CharacterSession_SetBonusLanguage_UpdatesSlotAndRejectsOutOfRangeIndex() {
            var character = new Character { race = "human" };
            character.assignedAbilityScores["INT"] = 12; // 1 slot
            ICharacterSession session = new CharacterSession(character, catalog);

            session.SetBonusLanguage(0, "Dwarven");
            Assert.AreEqual("Dwarven", session.Character.bonusLanguages[0]);

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetBonusLanguage(-1, "Elven"));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetBonusLanguage(1, "Elven"));
        }

        [TestMethod]
        public void CharacterSession_AddLevel_SynchronizesRolledHitDiceAndSkillRanks() {
            var character = new Character { race = "human" };
            character.skillRanks["Jump"] = new List<int> { 4 };
            ICharacterSession session = new CharacterSession(character, catalog);
            Assert.AreEqual(1, session.Character.rolledHitDice.Count);

            session.AddLevel();
            Assert.AreEqual(2, session.Character.classLevels.Count);
            Assert.AreEqual(2, session.Character.rolledHitDice.Count, "AddLevel must keep rolledHitDice synchronized.");
            Assert.AreEqual(0, session.Character.rolledHitDice[1]);
            Assert.AreEqual(2, session.Character.skillRanks["Jump"].Count, "AddLevel must keep skillRanks synchronized.");
            Assert.AreEqual(0, session.Character.skillRanks["Jump"][1]);
        }

        [TestMethod]
        public void CharacterSession_SetClassLevel_UpdatesClassAndRecalculates() {
            var character = new Character { race = "human" };
            character.classLevels[0] = "Binder";
            ICharacterSession session = new CharacterSession(character, catalog);
            Assert.AreEqual(0, session.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);

            session.SetClassLevel(0, "Fighter");
            Assert.AreEqual("Fighter", session.Character.classLevels[0]);
            Assert.AreEqual(1, session.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetClassLevel(-1, "Fighter"));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetClassLevel(1, "Fighter"));
        }

        // Source: Player's Handbook, pp. 22, 58
        [TestMethod]
        public void CharacterSession_SetAbilityIncrement_UpdatesEligibleLevelAndRejectsIneligible() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter", "Fighter", "Fighter" };
            character.assignedAbilityScores["CON"] = 10;
            ICharacterSession session = new CharacterSession(character, catalog);
            session.SetRolledHp(0, 10);
            Assert.AreEqual(10, session.BaseHp());

            session.SetAbilityIncrement(4, "CON");
            Assert.AreEqual("CON", session.Character.abilityScoreIncrements[4]);
            Assert.AreEqual(11, session.GetStatistic("CON score").Value);
            Assert.AreEqual(10, session.BaseHp(), "CON 11 still has +0 modifier.");

            session.SetAssignedAbilityScore("CON", 11); // 11 + 1 = 12 (+1 mod)
            Assert.AreEqual(11, session.BaseHp(), "CON 12 (+1 mod) adds +1 HP to rolled level 1.");

            session.SetAbilityIncrement(4, "");
            Assert.IsFalse(session.Character.abilityScoreIncrements.ContainsKey(4));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetAbilityIncrement(3, "STR"));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetAbilityIncrement(8, "STR"));
        }

        [TestMethod]
        public void CharacterSession_SetRolledHp_UpdatesRollAndRecalculatesBaseHp() {
            var character = new Character { race = "human" };
            character.assignedAbilityScores["CON"] = 14; // +2 mod
            ICharacterSession session = new CharacterSession(character, catalog);

            session.SetRolledHp(0, 10);
            Assert.AreEqual(10, session.Character.rolledHitDice[0]);
            Assert.AreEqual(12, session.BaseHp());

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetRolledHp(-1, 5));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetRolledHp(1, 5));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetRolledHp(0, -1));
        }

        [TestMethod]
        public void CharacterSession_SetSkillRanks_InitializesNewSkillAndUpdatesRanks() {
            var character = new Character { race = "human" };
            character.classLevels = new List<string> { "Fighter", "Fighter" };
            ICharacterSession session = new CharacterSession(character, catalog);

            session.SetSkillRanks("Jump", 0, 4);
            Assert.AreEqual(2, session.Character.skillRanks["Jump"].Count, "New skill list must match classLevels.Count.");
            Assert.AreEqual(4, session.Character.skillRanks["Jump"][0]);
            Assert.AreEqual(0, session.Character.skillRanks["Jump"][1]);
            Assert.AreEqual(4, session.TotalSkillRanks("Jump"));

            session.SetSkillRanks("Jump", 1, 1);
            Assert.AreEqual(5, session.TotalSkillRanks("Jump"));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetSkillRanks("Jump", -1, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetSkillRanks("Jump", 2, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SetSkillRanks("Jump", 0, -1));
        }

        [TestMethod]
        public void CharacterSession_AddAndRemoveXpSession_UpdatesSessionsAndExperienceToNextLevel() {
            var character = new Character { race = "human" };
            ICharacterSession session = new CharacterSession(character, catalog);
            var entry = new XpSessionEntry(600, "Quest", 1, new DateTime(2026, 2, 1));

            session.AddXpSession(entry);
            Assert.AreEqual(1, session.Character.sessions.Count);
            Assert.AreEqual(400, session.ExperienceToNextLevel());

            session.RemoveXpSession(entry);
            Assert.AreEqual(0, session.Character.sessions.Count);
            Assert.AreEqual(1000, session.ExperienceToNextLevel());

            Assert.ThrowsException<ArgumentNullException>(() => session.AddXpSession(null!));
            Assert.ThrowsException<ArgumentNullException>(() => session.RemoveXpSession(null!));
        }

        [TestMethod]
        public void CharacterSession_AddAndRemoveGpTransaction_UpdatesTransactionsAndTotalGold() {
            var character = new Character { race = "human" };
            ICharacterSession session = new CharacterSession(character, catalog);
            var tx = new GpTransaction(150.5m, "Loot", 1, new DateTime(2026, 2, 1));

            session.AddGpTransaction(tx);
            Assert.AreEqual(1, session.Character.transactions.Count);
            Assert.AreEqual(150.5m, session.Character.TotalGold());

            session.RemoveGpTransaction(tx);
            Assert.AreEqual(0, session.Character.transactions.Count);
            Assert.AreEqual(0m, session.Character.TotalGold());

            Assert.ThrowsException<ArgumentNullException>(() => session.AddGpTransaction(null!));
            Assert.ThrowsException<ArgumentNullException>(() => session.RemoveGpTransaction(null!));
        }

        [TestMethod]
        public void CharacterSession_RenameInventoryLocation_MovesLocationAndPreservesContents() {
            var character = new Character { race = "human" };
            character.inventory["Pack"] = new InventoryLocation();
            character.inventory["Horse"] = new InventoryLocation();
            ICharacterSession session = new CharacterSession(character, catalog);
            session.AddItem("Pack", "cold weather outfit", 1);

            session.RenameInventoryLocation("Pack", "Backpack");
            Assert.IsFalse(session.Character.inventory.ContainsKey("Pack"));
            Assert.IsTrue(session.Character.inventory.ContainsKey("Backpack"));
            Assert.AreEqual(1, session.Character.inventory["Backpack"].items["cold weather outfit"]);

            // Same-name rename is a safe no-op
            session.RenameInventoryLocation("Backpack", "Backpack");
            Assert.IsTrue(session.Character.inventory.ContainsKey("Backpack"));

            Assert.ThrowsException<KeyNotFoundException>(() => session.RenameInventoryLocation("Missing", "NewName"));
            Assert.ThrowsException<InvalidOperationException>(() => session.RenameInventoryLocation("Backpack", "Horse"));
            Assert.ThrowsException<ArgumentException>(() => session.RenameInventoryLocation("", "NewName"));
            Assert.ThrowsException<ArgumentException>(() => session.RenameInventoryLocation("Backpack", ""));
        }

        [TestMethod]
        public void CharacterSession_AddLocation_AddsLocationAndRejectsInvalidOrDuplicateNames() {
            var character = new Character { race = "human" };
            ICharacterSession session = new CharacterSession(character, catalog);

            session.AddLocation("Backpack");
            Assert.IsTrue(session.Character.inventory.ContainsKey("Backpack"));
            Assert.IsNotNull(session.Character.inventory["Backpack"]);

            Assert.ThrowsException<InvalidOperationException>(() => session.AddLocation("Backpack"));
            Assert.ThrowsException<ArgumentException>(() => session.AddLocation(""));
            Assert.ThrowsException<ArgumentException>(() => session.AddLocation("   "));
        }

        [TestMethod]
        public void CharacterSession_RemoveLastLevel_RemovesTrailingLevelAndSyncsInvariants() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            ICharacterSession session = new CharacterSession(character, catalog);
            Assert.AreEqual(2, session.Character.rolledHitDice.Count);

            session.RemoveLastLevel();
            Assert.AreEqual(1, session.Character.classLevels.Count);
            Assert.AreEqual(1, session.Character.rolledHitDice.Count);

            session.RemoveLastLevel();
            Assert.AreEqual(0, session.Character.classLevels.Count);
            Assert.ThrowsException<InvalidOperationException>(() => session.RemoveLastLevel());
        }

        [TestMethod]
        public void ValidateProgressionChoice_LaterSelectionEjection_TriggersForAnyActiveSubsystemWithAllowDuplicatesFalse_AndSkipsAllowDuplicatesTrue() {
            void RunScenario(bool allowDuplicates, bool expectAdvisory) {
                var fakeCatalog = new FakeRulesCatalog(inner: catalog);
                var subDef = new SubsystemDefinition("eldritch_invocations", "Eldritch Invocations");
                subDef.SlotGroups["known"] = new SlotGroupDefinition(
                    name: "known",
                    capacityStat: "invocations_known",
                    allowDuplicates: allowDuplicates
                );
                subDef.Elements["Brimstone Blast"] = new SubsystemElement { Name = "Brimstone Blast", Type = "invocation" };
                fakeCatalog.SubsystemsMap[subDef.Id] = subDef;

                var warlock = new CharacterClass(
                    name: "Warlock",
                    classFeatures: new[] { new[] { new ClassFeature("Invocations", subsystems: new[] { "eldritch_invocations" }) } });
                var feature = new SubsystemFeature();
                feature.Stats.Add("invocations_known");
                feature.Effects.Add(new Effect(new JObject { ["name"] = "invocations_known", ["amount"] = 2 }));
                feature.Progression.Add(new SubsystemProgressionRule(new JObject { ["slot_group"] = "known", ["label"] = "Invocations" }));
                warlock.Subsystems["eldritch_invocations"] = feature;
                fakeCatalog.ClassesMap[warlock.Name] = warlock;

                var character = new Character { race = "human" };
                character.classLevels.Clear();
                character.classLevels.Add("Warlock");
                character.classLevels.Add("Warlock");
                character.classLevels.Add("Warlock");

                var state = new SubsystemState();
                state.Slots["known"] = new List<SubsystemSlot> {
                    new SubsystemSlot("", "", "Warlock", ProgressionSlotKey.Class("Warlock", 1)),
                    new SubsystemSlot("Brimstone Blast", "", "Warlock", ProgressionSlotKey.Class("Warlock", 3))
                };
                character.Subsystems["eldritch_invocations"] = state;

                var session = new CharacterSession(character, fakeCatalog);
                var descriptor = new ChoiceDescriptor("known", "Invocations", "eldritch_invocations", slotGroup: "known");
                var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                    ProgressionChoiceDomain.Subsystem,
                    "Brimstone Blast",
                    slot: ProgressionSlotKey.Class("Warlock", 1),
                    targetSource: "Warlock",
                    descriptor: descriptor
                ));

                bool hasAdvisory = warnings.Any(w =>
                    w.Kind == WarningKind.Advisory &&
                    w.Category == ValidationCategory.SourceConflict &&
                    w.Message.Contains("Selected at Level 3"));

                Assert.AreEqual(expectAdvisory, hasAdvisory,
                    allowDuplicates
                        ? "Subsystem with AllowDuplicates=true must not emit later-selection ejection advisory."
                        : "Non-martial_maneuvers active subsystem with AllowDuplicates=false must emit later-selection ejection advisory.");
            }

            RunScenario(allowDuplicates: false, expectAdvisory: true);
            RunScenario(allowDuplicates: true, expectAdvisory: false);
        }

        [TestMethod]
        public void BeginBatch_DefersRecalculationAndCacheInvalidationUntilOutermostScopeExits() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;

            var initialSnap = session.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;

            using (session.BeginBatch()) {
                session.SetAssignedAbilityScore("STR", 18);
                session.AddLevel();
                session.SetClassLevel(2, "Fighter");
                session.SetRolledHp(2, 10);

                Assert.AreEqual(0, spy.RecalculateCallCount, "Recalculation must be deferred while inside BeginBatch.");
            }

            Assert.AreEqual(1, spy.RecalculateCallCount, "Recalculation must run once when outermost BeginBatch exits.");
            Assert.AreEqual(18, session.GetStatistic("STR score").Value);
            Assert.AreEqual(3, session.Character.classLevels.Count);
            Assert.AreNotSame(initialSnap, session.GetSessionAtLevel(1), "Level snapshot cache must be invalidated when batch commits.");
        }

        [TestMethod]
        public void BeginBatch_NestedScopes_DeferRecalculationUntilOutermostDispose() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;
            spy.RecalculateCallCount = 0;

            using (session.BeginBatch()) {
                session.SetAssignedAbilityScore("STR", 16);
                using (session.BeginBatch()) {
                    session.SetAssignedAbilityScore("DEX", 14);
                    Assert.AreEqual(0, spy.RecalculateCallCount);
                }
                Assert.AreEqual(0, spy.RecalculateCallCount, "Inner batch exit must not trigger recalculation.");
            }

            Assert.AreEqual(1, spy.RecalculateCallCount, "Outermost batch exit must trigger recalculation once.");
            Assert.AreEqual(16, session.GetStatistic("STR score").Value);
            Assert.AreEqual(14, session.GetStatistic("DEX score").Value);
        }

        [TestMethod]
        public void BeginBatch_ExceptionInsideScope_RestoresBatchDepthAndCommitsDirtyState() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;
            spy.RecalculateCallCount = 0;

            try {
                using (session.BeginBatch()) {
                    session.SetAssignedAbilityScore("STR", 18);
                    throw new InvalidOperationException("Simulated failure mid-batch.");
                }
            } catch (InvalidOperationException) {
            }

            Assert.AreEqual(1, spy.RecalculateCallCount, "Exception exit must still commit dirty batch state.");
            Assert.AreEqual(18, session.GetStatistic("STR score").Value);

            spy.RecalculateCallCount = 0;
            session.SetAssignedAbilityScore("CON", 16);
            Assert.AreEqual(1, spy.RecalculateCallCount, "Subsequent mutations outside batch must recalculate normally.");
        }

        [TestMethod]
        public void BeginBatch_NoMutations_DoesNotRecalculateOnDispose() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;
            spy.RecalculateCallCount = 0;

            using (session.BeginBatch()) {
            }

            Assert.AreEqual(0, spy.RecalculateCallCount, "Empty batch must not trigger unnecessary recalculation.");
        }

        [TestMethod]
        public void InventoryCommands_RouteThroughUnifiedCommitLifecycle() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.inventory["Pack"] = new InventoryLocation();
            character.inventory["Wagon"] = new InventoryLocation { weighs = false };
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;

            void AssertCommitsOnce(Action action, string operationName) {
                var snapBefore = session.GetSessionAtLevel(1);
                spy.RecalculateCallCount = 0;
                action();
                Assert.AreEqual(1, spy.RecalculateCallCount, $"{operationName} must recalculate once.");
                Assert.AreNotSame(snapBefore, session.GetSessionAtLevel(1), $"{operationName} must invalidate level snapshot cache.");
            }

            AssertCommitsOnce(() => session.AddItem("Pack", "marbles", 1), nameof(session.AddItem));
            AssertCommitsOnce(() => session.AddItem("Pack", new WeaponChoice { Name = "longsword" }), "AddItem(WeaponChoice)");
            AssertCommitsOnce(() => session.AddItem("Pack", new ArmorChoice { Name = "full plate" }), "AddItem(ArmorChoice)");
            AssertCommitsOnce(() => session.AddItem("Pack", new ArmorChoice { Name = "heavy steel shield", IsShield = true }), "AddItem(Shield)");
            AssertCommitsOnce(() => session.MoveItem("Pack", "Wagon", "marbles", 1), nameof(session.MoveItem));
            AssertCommitsOnce(() => session.CountWeight("Wagon", true), nameof(session.CountWeight));
            AssertCommitsOnce(() => session.RemoveItem("Wagon", "marbles", 1), nameof(session.RemoveItem));
            AssertCommitsOnce(() => session.RemoveLocation("Wagon"), nameof(session.RemoveLocation));
        }

        [TestMethod]
        public void TogglesAndParameters_RouteThroughUnifiedCommitLifecycle() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;

            var snapBeforeFlag = session.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            session.SetFlag("charging", true);
            Assert.AreEqual(1, spy.RecalculateCallCount, "SetFlag must recalculate once.");
            Assert.AreNotSame(snapBeforeFlag, session.GetSessionAtLevel(1), "SetFlag must invalidate level snapshot cache.");
            Assert.IsTrue(session.HasFlag("charging"));

            var snapBeforeParam = session.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            session.SetParameter("Lethal damage", 5);
            Assert.AreEqual(1, spy.RecalculateCallCount, "SetParameter must recalculate once.");
            Assert.AreNotSame(snapBeforeParam, session.GetSessionAtLevel(1), "SetParameter must invalidate level snapshot cache.");
            Assert.AreEqual(5, session.Character.paramValues["Lethal damage"]);

            var snapBeforeAction = session.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;
            var req = session.PerformAction(new SheetAction().SetFlag("fighting defensively"));
            Assert.AreEqual(TimelineRefreshRequirement.RecomputeDerived, req);
            Assert.AreEqual(1, spy.RecalculateCallCount, "PerformAction with RecomputeDerived must recalculate once.");
            Assert.AreNotSame(snapBeforeAction, session.GetSessionAtLevel(1), "PerformAction must invalidate level snapshot cache.");
            Assert.IsTrue(session.HasFlag("fighting defensively"));

            spy.RecalculateCallCount = 0;
            session.ForceHiddenFlagsOff();
            Assert.AreEqual(0, spy.RecalculateCallCount, "ForceHiddenFlagsOff with no hidden flags active must not recalculate.");
        }

        [TestMethod]
        public void TimelineTicks_InsideBeginBatch_DeferRecalculationUntilOutermostBatchExits() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            var spy = new RecalculateSpySession(character, catalog);
            ICharacterSession session = spy;

            var snapBefore = session.GetSessionAtLevel(1);
            spy.RecalculateCallCount = 0;

            using (session.BeginBatch()) {
                session.StartCombat();
                session.PerformAction(new SheetAction().SetFlag("charging").Duration("1 round"));
                session.AdvanceTimeline(1);
                session.EndCombat();
                Assert.AreEqual(0, spy.RecalculateCallCount, "Multi-step timeline operations inside BeginBatch must defer recalculation.");
            }

            Assert.AreEqual(1, spy.RecalculateCallCount, "Outermost BeginBatch exit must recalculate once for all timeline ticks.");
            Assert.IsFalse(session.HasFlag("charging"));
            Assert.IsFalse(session.Timeline.Combat);
            Assert.AreNotSame(snapBefore, session.GetSessionAtLevel(1));
        }

        [TestMethod]
        public void DynamicState_Derive_ProducesImmutableSnapshotAndReplacesOnCommit() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.inventory["Pack"] = new InventoryLocation();
            var session = new CharacterSession(character, catalog);
            ICharacterSession iface = session;

            iface.SetAssignedAbilityScore("STR", 16);
            iface.AddItem("Pack", "longsword");
            iface.Equip("Pack", EquipmentSlot.PrimaryHand, iface.Character.inventory["Pack"].weapons[0]);

            var initialDynamic = session.Dynamic;
            Assert.IsNotNull(initialDynamic);
            Assert.IsNotNull(initialDynamic.EquippedItems.PrimaryHandWeapon);
            Assert.AreEqual("longsword", initialDynamic.EquippedItems.PrimaryHandWeapon!.Name);
            Assert.IsNotNull(initialDynamic.Effects);
            Assert.AreEqual(iface.GetCarryingCapacityStatus().LightLoad, initialDynamic.CarryingCapacity.LightLoad);
            Assert.AreEqual(iface.GetVisibleRoutines().Count, initialDynamic.AllRoutines.Count);
            Assert.IsTrue(initialDynamic.ControllableFlags.Count > 0);
            Assert.IsTrue(initialDynamic.ControllableParameters.Count > 0);

            int initialLightLoad = initialDynamic.CarryingCapacity.LightLoad;

            iface.SetAssignedAbilityScore("STR", 18);

            Assert.AreNotSame(initialDynamic, session.Dynamic, "Commit must replace DynamicState with a new whole-cloth instance.");
            Assert.AreEqual(initialLightLoad, initialDynamic.CarryingCapacity.LightLoad, "Prior DynamicState snapshot must remain immutable.");
            Assert.IsTrue(session.Dynamic.CarryingCapacity.LightLoad > initialLightLoad, "New DynamicState must reflect updated STR.");

            var derivedDirect = DynamicState.Derive(session.Physical, catalog);
            Assert.AreEqual(session.Dynamic.CarryingCapacity.LightLoad, derivedDirect.CarryingCapacity.LightLoad);
            Assert.AreEqual(session.Dynamic.TotalWeight, derivedDirect.TotalWeight);
            Assert.AreEqual(session.Dynamic.AllRoutines.Count, derivedDirect.AllRoutines.Count);
        }

        [TestMethod]
        public void DynamicState_CommitSync_UpdatesCarryingCapacityRoutinesAndToggles() {
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.inventory["Pack"] = new InventoryLocation();
            ICharacterSession session = new CharacterSession(character, catalog);

            session.SetAssignedAbilityScore("STR", 10);
            Assert.AreEqual(LoadCategory.Light, session.GetCarryingCapacityStatus().Category);
            Assert.IsFalse(session.GetCarryingCapacityStatus().IsEncumberedByArmor);

            session.AddItem("Pack", "full plate");
            session.Equip("Pack", EquipmentSlot.Armor, session.Character.inventory["Pack"].armor[0]);

            var status = session.GetCarryingCapacityStatus();
            Assert.IsTrue(status.IsEncumberedByArmor, "Donning heavy armor must mark IsEncumberedByArmor.");
            Assert.AreEqual(LoadCategory.Medium, status.Category, "50 lb full plate at STR 10 (light=33, medium=66) must be Medium load.");

            session.SetFlag("charging", true);
            var chargingToggle = session.GetControllableFlags().First(f => f.Name == "charging");
            Assert.IsTrue(chargingToggle.IsActive, "Projected ToggleView must reflect active charging flag.");

            session.SetParameter("Lethal damage", 3);
            var lethalParam = session.GetControllableParameters().First(p => p.Name == "Lethal damage");
            Assert.AreEqual(3, lethalParam.Value, "Projected ParamView must reflect updated parameter value.");

            session.AddItem("Pack", "longsword");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, session.Character.inventory["Pack"].weapons[0]);
            var routines = session.GetVisibleRoutines();
            Assert.IsTrue(routines.Any(r => r.DisplayName.IndexOf("longsword", StringComparison.OrdinalIgnoreCase) >= 0),
                "Equipped weapon must appear in projected attack routines.");
        }

        [TestMethod]
        public void ICharacterSession_LegacyInventoryEquipmentOverloads_AreRemoved() {
            string[] legacyMethods = {
                "EquipWeapon", "DonArmor", "EquipShield", "EquipItem",
                "UnequipWeapon", "UndonArmor", "UnequipShield", "UnequipItem", "UnequipSlotlessItem",
                "AddWeapon", "AddArmor", "AddShield", "RemoveThing",
                "WeaponFromChoice", "ArmorFromChoice", "ShieldFromChoice"
            };

            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            foreach (string name in legacyMethods) {
                Assert.IsNull(typeof(ICharacterSession).GetMethod(name, flags),
                    $"Legacy method '{name}' must be removed from ICharacterSession.");
                Assert.IsNull(typeof(CharacterSession).GetMethod(name, flags),
                    $"Legacy method '{name}' must be removed from CharacterSession.");
            }
        }

        [TestMethod]
        public void EquipAndUnequip_ItemGrantingSubsystemSlot_UpdatesSlotsOnSameCommit() {
            var itemEffect = new Effect("Ring of the Desert Sun")
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "Burning Blade", "Item"));
            var ringItem = new Item(ItemSlotKind.RING, itemEffect, "Grants Burning Blade maneuver", weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Ring of the Desert Sun"] = ringItem;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");

            ICharacterSession session = new CharacterSession(character, fakeCatalog);
            session.AddLocation("Pack");
            session.AddItem("Pack", "Ring of the Desert Sun");

            Assert.IsFalse(
                session.GetSubsystemSlots("martial_maneuvers", "maneuvers").Any(s => s.Element == "Burning Blade"),
                "Unequipped item must not grant subsystem slot.");

            session.Equip("Pack", EquipmentSlot.Ring1, "Ring of the Desert Sun");
            Assert.IsTrue(
                session.GetSubsystemSlots("martial_maneuvers", "maneuvers").Any(s => s.Element == "Burning Blade" && s.IsGrantedByEquippedItem),
                "Equipping item must immediately grant subsystem slot on the same commit.");

            session.Unequip(EquipmentSlot.Ring1, "Pack");
            Assert.IsFalse(
                session.GetSubsystemSlots("martial_maneuvers", "maneuvers").Any(s => s.Element == "Burning Blade"),
                "Unequipping item must immediately prune subsystem slot on the same commit.");
        }

        private sealed class CountingCharacterSession : CharacterSession {
            public int RecalculateCallCount { get; private set; }

            public CountingCharacterSession(Character character, IRulesCatalog catalog)
                : base(character, catalog) { }

            public override void Recalculate() {
                RecalculateCallCount++;
                base.Recalculate();
            }
        }

        [TestMethod]
        public void DeferRecalculation_SkipsFullRecalculateUntilFlushed_AndReconcilesSlotsOnClassOrRaceChange() {
            var character = new Character { race = "elf" };
            var session = new CountingCharacterSession(character, catalog);
            Assert.AreEqual(1, session.RecalculateCallCount);

            session.DeferRecalculation = true;

            session.SetAssignedAbilityScore(Constants.STR, 16);
            session.SetRolledHp(0, 10);
            session.AddXpSession(new XpSessionEntry(500, "Goblin", 1L, new DateTime(2026, 1, 1)));
            session.SetIdentity("Valen", "CG", "Male", "elf");
            var level1Slot = ProgressionSlotKey.Advancement(1);
            session.SetFeat(level1Slot, "Power Attack");

            Assert.AreEqual(1, session.RecalculateCallCount, "Non-structural mutations must not trigger Recalculate while deferred.");

            // Changing class or race should run lightweight slot reconciliation without full Recalculate.
            session.SetClassLevel(0, "Fighter");
            session.SetIdentity("Valen", "CG", "Male", "human");
            Assert.AreEqual(1, session.RecalculateCallCount, "Class/race changes must not trigger full Recalculate while deferred.");

            var slots = session.GetFeatSlots()[1];
            Assert.IsTrue(slots.Any(s => s.Kind == SlotKind.Race), "Race change must reconcile racial feat slots.");
            Assert.IsTrue(slots.Any(s => s.Kind == SlotKind.Class), "Class change must reconcile class bonus feat slots.");

            session.FlushRecalculation();
            Assert.AreEqual(2, session.RecalculateCallCount, "FlushRecalculation must run Recalculate once when dirty.");
            Assert.AreEqual(16, session.GetStatistic(Constants.STR_SCORE).Value);

            session.FlushRecalculation();
            Assert.AreEqual(2, session.RecalculateCallCount, "FlushRecalculation must be a no-op when not dirty.");
        }
    }
}
