using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Tests {
    [TestClass]
    public class BarbarianClassTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        private CharacterSession CreateBarbarian(int level, int str = 14, int dex = 14, int con = 14, int wis = 10) {
            var character = new Character {
                name = "Krusk",
                alignment = "CN",
                gender = "M",
                race = "human"
            };
            character.classLevels.Clear();
            for (int i = 0; i < level; i++) {
                character.classLevels.Add("Barbarian");
                character.rolledHitDice.Add(i == 0 ? 12 : 7);
            }
            var session = new CharacterSession(character, catalog);
            session.SetAssignedAbilityScore(Constants.STR, str);
            session.SetAssignedAbilityScore(Constants.DEX, dex);
            session.SetAssignedAbilityScore(Constants.CON, con);
            session.SetAssignedAbilityScore(Constants.INT, 10);
            session.SetAssignedAbilityScore(Constants.WIS, wis);
            session.SetAssignedAbilityScore(Constants.CHA, 10);
            return session;
        }

        // Source: Player's Handbook, pp. 24–25
        [TestMethod]
        public void Barbarian_DeserializationAndChassis_MatchesPhb() {
            Assert.IsTrue(catalog.TryGetClass("Barbarian", out var cls));
            Assert.AreEqual(12, cls.HitDie);
            Assert.AreEqual(4, cls.SkillPoints);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, cls.BaseAttackBonus);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, cls.BaseFortSave);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, cls.BaseRefSave);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, cls.BaseWillSave);
            CollectionAssert.AreEquivalent(
                new[] { "Climb", "Craft", "Handle Animal", "Intimidate", "Jump", "Listen", "Ride", "Survival", "Swim" },
                cls.ClassSkills);
            CollectionAssert.AreEquivalent(
                new[] { Armor.WeightCategory.LIGHT, Armor.WeightCategory.MEDIUM },
                cls.ArmorProficiencies);
            CollectionAssert.AreEqual(new[] { false }, cls.ShieldProficiencies);
            Assert.AreEqual(20, cls.ClassFeatures.Count);

            var session20 = CreateBarbarian(20, str: 10, dex: 10, con: 10, wis: 10);
            Assert.AreEqual(20, session20.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(12, session20.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(6, session20.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(6, session20.GetStatistic(Constants.WILL_SAVES).Value);
        }

        // Source: Player's Handbook, p. 25 (Fast Movement)
        [TestMethod]
        public void Barbarian_FastMovement_AppliesUnarmoredLightMediumAndDisablesInHeavyArmorOrHeavyLoad() {
            var session = CreateBarbarian(1, str: 10); // STR 10: light <= 33, medium <= 66, heavy <= 100

            // Unarmored human: 30 + 10 = 40 ft.
            Assert.AreEqual(40, session.GetStatistic(Constants.LAND_SPEED).Value);

            // Light armor (chain shirt, 25 lb -> light load): 30 + 10 = 40 ft.
            session.AddItem("on person", "chain shirt");
            session.Equip("on person", EquipmentSlot.Armor, "chain shirt");
            Assert.AreEqual(40, session.GetStatistic(Constants.LAND_SPEED).Value);

            // Medium armor (breastplate, 30 lb -> light load, medium armor): (30 + 10) * 0.666 rounded up to 5 = 30 ft.
            session.AddItem("on person", "breastplate");
            session.Equip("on person", EquipmentSlot.Armor, "breastplate");
            Assert.AreEqual(30, session.GetStatistic(Constants.LAND_SPEED).Value);

            // Heavy armor (full plate, 50 lb): fast movement disabled -> 30 * 0.666 rounded up to 5 = 20 ft.
            session.AddItem("on person", "full plate");
            session.Equip("on person", EquipmentSlot.Armor, "full plate");
            Assert.AreEqual(20, session.GetStatistic(Constants.LAND_SPEED).Value);

            // Unarmored under heavy load (> 66 lb for STR 10): fast movement disabled -> 20 ft.
            session.Unequip(EquipmentSlot.Armor, "on person");
            session.AddItem("on person", "full plate"); // 25 + 30 + 50 + 50 = 155 lb (> 66 lb medium load)
            Assert.AreEqual(20, session.GetStatistic(Constants.LAND_SPEED).Value);
        }

        // Source: Player's Handbook, p. 25 (Illiteracy)
        [TestMethod]
        public void Barbarian_Level1_GrantsIlliteracyText() {
            var session = CreateBarbarian(1);
            var languages = session.GetTextEffects()[Constants.LANGUAGES];
            Assert.IsTrue(languages.Any(t => t.Name == "Illiteracy" && t.Description.Contains("Illiterate")));
        }

        // Source: Player's Handbook, p. 25 (Table 3–3, Rage uses/day & Atk Options)
        [TestMethod]
        public void Barbarian_RageUsesAndCategory_ScaleViaLookupTable() {
            var expectedUses = new (int level, int uses)[] {
                (1, 1), (3, 1), (4, 2), (7, 2), (8, 3), (11, 3), (12, 4), (15, 4), (16, 5), (19, 5), (20, 6)
            };

            foreach (var (level, uses) in expectedUses) {
                var session = CreateBarbarian(level);
                var rageFlag = session.GetControllableFlags().Single(f => f.Name == "Rage");
                Assert.AreEqual(Constants.ATK_OPTIONS, rageFlag.Category, $"Level {level} Rage flag should be in Atk Options.");
                Assert.AreEqual(uses, session.GetStatistic("Rage uses").Value, $"Level {level} should have {uses} rage uses/day.");
                Assert.AreEqual(1, session.GetStatistic("Rage uses").Explanation.Count, $"Level {level} Rage uses should have a single lookup explanation line.");
            }
        }

        // Source: Player's Handbook, pp. 25–26 (Rage, Greater Rage, Mighty Rage)
        [TestMethod]
        public void Barbarian_RageModifiersAndDuration_ScaleAtLevels1_11_20() {
            // Level 1: +4 Str, +4 Con (+2 hp/HD), +2 morale Will, -2 AC; duration = 3 + improved Con mod (14+4=18 -> +4 -> 7 rounds)
            var lvl1 = CreateBarbarian(1, str: 14, dex: 14, con: 14, wis: 10);
            int baseHp1 = lvl1.GetStatistic(Constants.MAX_HP).Value;
            int baseAc1 = lvl1.GetStatistic(Constants.AC).Value;
            int baseWill1 = lvl1.GetStatistic(Constants.WILL_SAVES).Value;

            lvl1.SetFlag("Rage", true);
            Assert.AreEqual(18, lvl1.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(18, lvl1.GetStatistic(Constants.CON_SCORE).Value);
            Assert.AreEqual(baseHp1 + 2, lvl1.GetStatistic(Constants.MAX_HP).Value);
            Assert.AreEqual(baseWill1 + 2, lvl1.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(baseAc1 - 2, lvl1.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(7, lvl1.GetStatistic("Rage duration").Value);

            // Level 11 (Greater Rage): +6 Str, +6 Con (+3 hp/HD = +33 hp), +3 morale Will, -2 AC; duration = 3 + improved Con mod (14+6=20 -> +5 -> 8 rounds)
            var lvl11 = CreateBarbarian(11, str: 14, dex: 14, con: 14, wis: 10);
            int baseHp11 = lvl11.GetStatistic(Constants.MAX_HP).Value;
            int baseAc11 = lvl11.GetStatistic(Constants.AC).Value;
            int baseWill11 = lvl11.GetStatistic(Constants.WILL_SAVES).Value;

            lvl11.SetFlag("Rage", true);
            Assert.AreEqual(20, lvl11.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(20, lvl11.GetStatistic(Constants.CON_SCORE).Value);
            Assert.AreEqual(baseHp11 + 33, lvl11.GetStatistic(Constants.MAX_HP).Value);
            Assert.AreEqual(baseWill11 + 3, lvl11.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(baseAc11 - 2, lvl11.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(8, lvl11.GetStatistic("Rage duration").Value);

            // Level 20 (Mighty Rage): +8 Str, +8 Con (+4 hp/HD = +80 hp), +4 morale Will, -2 AC; duration = 3 + improved Con mod (14+8=22 -> +6 -> 9 rounds)
            var lvl20 = CreateBarbarian(20, str: 14, dex: 14, con: 14, wis: 10);
            int baseHp20 = lvl20.GetStatistic(Constants.MAX_HP).Value;
            int baseAc20 = lvl20.GetStatistic(Constants.AC).Value;
            int baseWill20 = lvl20.GetStatistic(Constants.WILL_SAVES).Value;

            lvl20.SetFlag("Rage", true);
            Assert.AreEqual(22, lvl20.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(22, lvl20.GetStatistic(Constants.CON_SCORE).Value);
            Assert.AreEqual(baseHp20 + 80, lvl20.GetStatistic(Constants.MAX_HP).Value);
            Assert.AreEqual(baseWill20 + 4, lvl20.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(baseAc20 - 2, lvl20.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(9, lvl20.GetStatistic("Rage duration").Value);
        }

        // Source: Player's Handbook, pp. 25–26 (Rage Fatigue & Tireless Rage)
        [TestMethod]
        public void Barbarian_RageFatigue_AppliesBeforeLevel17AndRemovedAtTirelessRage() {
            // Level 1: Rage resource has ActionAfter that fatigues for the encounter when rage ends.
            var lvl1 = CreateBarbarian(1, str: 14, dex: 14, con: 14);
            var lvl1Rage = lvl1.GetControllableFlags().Single(f => f.Name == "Rage");
            Assert.IsNotNull(lvl1Rage.ActionAfter, "Level 1 Rage must have a post-rage fatigue action.");

            lvl1.StartCombat();
            lvl1.BeginTurn();
            var rageAction = new SheetAction()
                .SetFlag("Rage")
                .Duration(lvl1Rage.EffectDuration)
                .WithActionType(lvl1Rage.ActionType)
                .AndThen(lvl1Rage.ActionAfter);
            lvl1.PerformAction(rageAction);
            Assert.IsTrue(lvl1.HasFlag("Rage"));
            Assert.AreEqual(0, lvl1.GetStatistic("Fatigue level").Value);

            // Advance 7 rounds (3 + improved Con mod +4): Rage expires and fatigue begins.
            lvl1.AdvanceTimeline(7);
            Assert.IsFalse(lvl1.HasFlag("Rage"));
            Assert.AreEqual(1, lvl1.GetStatistic("Fatigue level").Value);
            Assert.AreEqual(12, lvl1.GetStatistic(Constants.STR_SCORE).Value, "Fatigued should impose -2 STR.");
            Assert.AreEqual(12, lvl1.GetStatistic(Constants.DEX_SCORE).Value, "Fatigued should impose -2 DEX.");

            // Ending combat clears encounter-duration fatigue.
            lvl1.EndCombat();
            Assert.AreEqual(0, lvl1.GetStatistic("Fatigue level").Value);

            // Level 17 (Tireless Rage): Rage resource has no ActionAfter.
            var lvl17 = CreateBarbarian(17, str: 14, dex: 14, con: 14);
            var lvl17Rage = lvl17.GetControllableFlags().Single(f => f.Name == "Rage");
            Assert.IsNull(lvl17Rage.ActionAfter, "Level 17 Tireless Rage must not apply fatigue after rage.");
            Assert.AreEqual(5, lvl17.GetStatistic("Rage uses").Value, "Tireless Rage must preserve Rage uses/day.");
        }

        // Source: Player's Handbook, p. 26 (Uncanny Dodge & Improved Uncanny Dodge)
        [TestMethod]
        public void Barbarian_UncannyDodgeAndImprovedUncannyDodge_RetainDexWhenFlatFooted() {
            var lvl1 = CreateBarbarian(1, dex: 16); // +3 Dex
            Assert.AreEqual(13, lvl1.GetStatistic(Constants.AC).Value);
            lvl1.SetFlag(Constants.FLAT_FOOTED, true);
            Assert.AreEqual(10, lvl1.GetStatistic(Constants.AC).Value, "Level 1 barbarian loses Dex to AC when flat-footed.");

            var lvl2 = CreateBarbarian(2, dex: 16);
            Assert.IsTrue(lvl2.HasFlag(Constants.UNCANNY_DODGE));
            lvl2.SetFlag(Constants.FLAT_FOOTED, true);
            Assert.AreEqual(13, lvl2.GetStatistic(Constants.AC).Value, "Level 2 barbarian retains Dex to AC when flat-footed.");

            var lvl5 = CreateBarbarian(5, dex: 16);
            var defOptions = lvl5.GetTextEffects()[Constants.DEF_OPTIONS];
            Assert.IsTrue(defOptions.Any(t => t.Name == "Improved uncanny dodge" && t.Description.Contains("Barbarian 5")));
        }

        // Source: Player's Handbook, p. 26 (Trap Sense)
        [TestMethod]
        public void Barbarian_TrapSense_ScalesViaLookupTable() {
            var expected = new (int level, int bonus)[] {
                (3, 1), (5, 1), (6, 2), (9, 3), (12, 4), (15, 5), (18, 6), (20, 6)
            };

            foreach (var (level, bonus) in expected) {
                var session = CreateBarbarian(level, dex: 10);
                int baseRef = session.GetStatistic(Constants.REF_SAVES).Value;
                var refVsTraps = session.GetStatistic("Ref saves vs traps");
                Assert.AreEqual(baseRef + bonus, refVsTraps.Value, $"Level {level} Ref saves vs traps should be +{bonus} over base Ref.");
                Assert.AreEqual(bonus, session.GetStatistic("Trap sense").Value);
                Assert.AreEqual(1, session.GetStatistic("Trap sense").Explanation.Count, $"Level {level} Trap sense should have a single lookup explanation line.");

                var acText = session.GetTextEffects()[Constants.AC];
                Assert.IsTrue(acText.Any(t => t.Description == $"+{bonus} dodge vs traps"), $"Level {level} should render +{bonus} dodge vs traps.");
            }
        }

        // Source: Player's Handbook, p. 26 (Damage Reduction)
        [TestMethod]
        public void Barbarian_DamageReduction_ScalesViaLookupTable() {
            var expected = new (int level, int dr)[] {
                (7, 1), (9, 1), (10, 2), (13, 3), (16, 4), (19, 5), (20, 5)
            };

            foreach (var (level, dr) in expected) {
                var session = CreateBarbarian(level);
                var drStat = session.GetStatistic("Barbarian DR");
                Assert.AreEqual(dr, drStat.Value, $"Level {level} should have DR {dr}/—.");
                Assert.AreEqual(1, drStat.Explanation.Count, $"Level {level} DR should have a single lookup explanation line.");

                var drText = session.GetTextEffects()[Constants.DR];
                Assert.IsTrue(drText.Any(t => t.Description == $"{dr}/—"), $"Level {level} should render {dr}/— in DR text.");
            }
        }

        // Source: Player's Handbook, p. 26 (Indomitable Will)
        [TestMethod]
        public void Barbarian_IndomitableWill_GrantsPlus4VsEnchantmentsOnlyWhileRaging() {
            var session = CreateBarbarian(14, wis: 10);
            int baseWill = session.GetStatistic(Constants.WILL_SAVES).Value;
            Assert.AreEqual(baseWill, session.GetStatistic("Will saves vs enchantments").Value, "Indomitable Will must not apply while not raging.");

            session.SetFlag("Rage", true);
            // Greater Rage (+3 morale Will) + Indomitable Will (+4 untyped vs enchantments) = +7 over base Will
            Assert.AreEqual(baseWill + 3, session.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(baseWill + 7, session.GetStatistic("Will saves vs enchantments").Value);
        }
    }
}
