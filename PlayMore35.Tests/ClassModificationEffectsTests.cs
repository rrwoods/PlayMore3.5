using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Tests {
    [TestClass]
    public class ClassModificationEffectsTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        private static Character CreateCharacterWithLevels(string className, int count, string race = "Human") {
            var character = new Character {
                race = race,
                classLevels = Enumerable.Repeat(className, count).ToList()
            };
            foreach (var ability in new[] { "STR", "DEX", "CON", "INT", "WIS", "CHA" }) {
                character.assignedAbilityScores[ability] = 14; // +2 mod
            }
            return character;
        }

        private static Attack CreateMeleeAttack() {
            return new Attack("longsword", (0, null), hand: Weapon.Hand.ONE_HANDED, range: Weapon.Range.MELEE);
        }

        private static int SumAttackModifiers(CharacterSession session, Attack attack) {
            return session.Dynamic.Effects
                .GetAttackModifiers(session.Dynamic.EquippedItems, attack)
                .Sum(m => m.ComputeAmount(session.Dynamic.Effects, session.Dynamic.EquippedItems));
        }

        private static List<Text> GetTexts(CharacterSession session, string category) {
            var texts = session.Dynamic.Effects.GetTextEffects(session.Dynamic.EquippedItems);
            return texts.TryGetValue(category, out var list) ? list : new List<Text>();
        }

        // Source: Unearthed Arcana, pp. 48-49
        [TestMethod]
        public void WolfTotemBarbarian_ProjectsImprovedTripAndTrackTextEffectsOntoDynamicState() {
            var character = CreateCharacterWithLevels("Barbarian", 5);
            var session = new CharacterSession(character, SharedCatalog);

            // Standard Barbarian 5 has Uncanny Dodge and Improved Uncanny Dodge, not Improved Trip or Track
            Assert.IsFalse(GetTexts(session, Constants.ATK_OPTIONS).Any(t => t.Name == "Improved Trip"));
            Assert.IsFalse(GetTexts(session, Constants.EXPLORATION).Any(t => t.Name == "Track"));

            session.SetClassVariant("Barbarian", "wolf_totem_barbarian");

            var atkOptions = GetTexts(session, Constants.ATK_OPTIONS);
            var exploration = GetTexts(session, Constants.EXPLORATION);
            var defOptions = GetTexts(session, Constants.DEF_OPTIONS);

            Assert.IsTrue(atkOptions.Any(t => t.Name == "Improved Trip" && t.Description.Contains("+4 bonus on the check")),
                "Wolf Totem Barbarian 2 should project Improved Trip text in Atk Options.");
            Assert.IsTrue(exploration.Any(t => t.Name == "Track" && t.Description.Contains("find and follow tracks")),
                "Wolf Totem Barbarian 5 should project Track text in Exploration.");
            Assert.IsFalse(defOptions.Any(t => t.Name == "uncanny dodge"));
            Assert.IsFalse(defOptions.Any(t => t.Name == "improved uncanny dodge"));
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void GoliathBarbarian_MountainRageFortificationAndSkinOfStoneProjectOntoDynamicState() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.RacesMap["Goliath"] = new Race { Name = "Goliath" };

            // Level 1: Mountain Rage flag, uses, duration, and toggleable bonuses/penalties
            var char1 = CreateCharacterWithLevels("Barbarian", 1, race: "Goliath");
            var session1 = new CharacterSession(char1, catalog);
            session1.SetSubstitutionLevel(ProgressionSlotKey.Class("Barbarian", 1), "goliath_barbarian");

            Assert.IsTrue(session1.Dynamic.Effects.controllableFlags.ContainsKey("Mountain Rage"));
            Assert.AreEqual(1, session1.GetStatistic("Mountain Rage uses").Value);
            Assert.AreEqual(5, session1.GetStatistic("Rage duration").Value, "3 + CON mod (+2) = 5 rounds.");

            int strBefore = session1.GetStatistic(Constants.STR_SCORE).Value;
            int conBefore = session1.GetStatistic(Constants.CON_SCORE).Value;
            int willBefore = session1.GetStatistic(Constants.WILL_SAVES).Value;
            int acBefore = session1.GetStatistic(Constants.AC).Value;
            var melee = CreateMeleeAttack();
            int atkModsBefore = SumAttackModifiers(session1, melee);

            session1.SetFlag("Mountain Rage", true);

            Assert.AreEqual(strBefore + 6, session1.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(conBefore + 4, session1.GetStatistic(Constants.CON_SCORE).Value);
            Assert.AreEqual(willBefore + 2, session1.GetStatistic(Constants.WILL_SAVES).Value);
            Assert.AreEqual(acBefore - 3, session1.GetStatistic(Constants.AC).Value, "Mountain Rage applies -2 untyped (rage) and -1 size (Large) to AC.");
            Assert.AreEqual(atkModsBefore + 2, SumAttackModifiers(session1, melee),
                "Mountain Rage grants +3 attack from +6 Str and -1 size penalty (net +2).");
            Assert.IsTrue(session1.Dynamic.Effects.GetAttackModifiers(session1.Dynamic.EquippedItems, melee)
                .Any(m => m.Type == ModifierTypes.SIZE && m.ComputeAmount(session1.Dynamic.Effects, session1.Dynamic.EquippedItems) == -1),
                "Mountain Rage must apply an explicit -1 size penalty to attack rolls.");
            Assert.IsTrue(GetTexts(session1, Constants.ATK_OPTIONS).Any(t => t.Description.Contains("Size increases to Large")));
            Assert.IsTrue(GetTexts(session1, Constants.DEF_OPTIONS).Any(t => t.Description.Contains("Size increases to Large")));

            session1.SetFlag("Mountain Rage", false);
            Assert.AreEqual(strBefore, session1.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(acBefore, session1.GetStatistic(Constants.AC).Value);

            // Level 11: Mountain Rage scales (+8 Str, +6 Con, +3 Will), Fortification at 5th, Skin of Stone DR 4/adamantine at 10th+
            var char11 = CreateCharacterWithLevels("Barbarian", 11, race: "Goliath");
            var session11 = new CharacterSession(char11, catalog);
            session11.SetSubstitutionLevel(ProgressionSlotKey.Class("Barbarian", 1), "goliath_barbarian");
            session11.SetSubstitutionLevel(ProgressionSlotKey.Class("Barbarian", 5), "goliath_barbarian");
            session11.SetSubstitutionLevel(ProgressionSlotKey.Class("Barbarian", 7), "goliath_barbarian");

            Assert.AreEqual(3, session11.GetStatistic("Mountain Rage uses").Value);
            Assert.IsTrue(GetTexts(session11, Constants.DEF_OPTIONS).Any(t => t.Name == "Fortification" && t.Description.Contains("25% chance")));
            Assert.AreEqual(4, session11.GetStatistic("Barbarian DR").Value, "Skin of Stone grants DR 4/adamantine at 10th-12th level.");
            Assert.IsTrue(GetTexts(session11, Constants.DR).Any(t => t.Description == "4/adamantine"));

            int str11Before = session11.GetStatistic(Constants.STR_SCORE).Value;
            int con11Before = session11.GetStatistic(Constants.CON_SCORE).Value;
            int will11Before = session11.GetStatistic(Constants.WILL_SAVES).Value;
            session11.SetFlag("Mountain Rage", true);
            Assert.AreEqual(str11Before + 8, session11.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(con11Before + 6, session11.GetStatistic(Constants.CON_SCORE).Value);
            Assert.AreEqual(will11Before + 3, session11.GetStatistic(Constants.WILL_SAVES).Value);
        }

        // Source: Complete Champion, p. 46
        [TestMethod]
        public void SpiritualTotem_DropsFastMovementAndProjectsSelectedTotemEffects() {
            var character = CreateCharacterWithLevels("Barbarian", 1);
            var session = new CharacterSession(character, SharedCatalog);
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);

            int speedWithFastMovement = session.GetStatistic(Constants.BASE_SPEED).Value;
            Assert.AreEqual(40, speedWithFastMovement, "Human Barbarian 1 with Fast Movement has 40 ft speed.");

            session.AddFeatureModification(slot1, "spiritual_totem");
            Assert.AreEqual(30, session.GetStatistic(Constants.BASE_SPEED).Value,
                "Swapping Fast Movement for Spiritual Totem must drop Base speed by 10 ft.");

            // Lion Totem -> Pounce in Atk Options
            session.SetClassFeatureChoice(slot1, "Spiritual Totem", "totem", "Lion Totem");
            Assert.IsTrue(GetTexts(session, Constants.ATK_OPTIONS).Any(t => t.Name == "pounce" && t.Description.Contains("full attack in place of the single attack")));

            // Bear Totem -> Improved Grab in Atk Options
            session.SetClassFeatureChoice(slot1, "Spiritual Totem", "totem", "Bear Totem");
            Assert.IsTrue(GetTexts(session, Constants.ATK_OPTIONS).Any(t => t.Description.Contains("Improved Grab")));
            Assert.IsFalse(GetTexts(session, Constants.ATK_OPTIONS).Any(t => t.Description.Contains("full attack in place of the single attack")));

            // Eagle Totem -> +4 Search and Spot
            int searchBefore = session.GetStatistic(Constants.SEARCH).Value;
            int spotBefore = session.GetStatistic(Constants.SPOT).Value;
            session.SetClassFeatureChoice(slot1, "Spiritual Totem", "totem", "Eagle Totem");
            Assert.AreEqual(searchBefore + 4, session.GetStatistic(Constants.SEARCH).Value);
            Assert.AreEqual(spotBefore + 4, session.GetStatistic(Constants.SPOT).Value);

            // Fox Totem -> +4 Hide and Move Silently (and Eagle bonuses drop)
            int hideBefore = session.GetStatistic(Constants.HIDE).Value;
            int moveSilentlyBefore = session.GetStatistic(Constants.MOVE_SILENTLY).Value;
            session.SetClassFeatureChoice(slot1, "Spiritual Totem", "totem", "Fox Totem");
            Assert.AreEqual(searchBefore, session.GetStatistic(Constants.SEARCH).Value);
            Assert.AreEqual(hideBefore + 4, session.GetStatistic(Constants.HIDE).Value);
            Assert.AreEqual(moveSilentlyBefore + 4, session.GetStatistic(Constants.MOVE_SILENTLY).Value);

            // Wolf Totem -> Atk Options reminder + extra +2 melee attack when flanking flag is active
            var melee = CreateMeleeAttack();
            int baseNotFlanking = SumAttackModifiers(session, melee);
            session.SetFlag("flanking", true);
            int flankingModsWithoutWolf = SumAttackModifiers(session, melee);
            session.SetFlag("flanking", false);

            session.SetClassFeatureChoice(slot1, "Spiritual Totem", "totem", "Wolf Totem");
            Assert.IsTrue(GetTexts(session, Constants.ATK_OPTIONS).Any(t => t.Description.Contains("+2 bonus on attack rolls when flanking")));
            int wolfNotFlanking = SumAttackModifiers(session, melee);
            Assert.AreEqual(baseNotFlanking, wolfNotFlanking);

            session.SetFlag("flanking", true);
            int wolfFlanking = SumAttackModifiers(session, melee);
            Assert.AreEqual(flankingModsWithoutWolf + 2, wolfFlanking,
                "Wolf Totem should add +2 untyped melee attack bonus on top of standard +2 flanking.");
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void WhirlingFrenzy_ScalesBonusesExtraAttackAndLevel14EvasionOnDynamicState() {
            var character = CreateCharacterWithLevels("Barbarian", 14);
            var session = new CharacterSession(character, SharedCatalog);
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);

            session.AddFeatureModification(slot1, "whirling_frenzy");

            Assert.IsTrue(session.Dynamic.Effects.controllableFlags.ContainsKey("whirling frenzy"));
            Assert.IsTrue(session.Dynamic.Effects.controllableFlags.ContainsKey("whirling frenzy (extra attack)"));
            Assert.AreEqual(4, session.GetStatistic("whirling frenzy uses").Value, "Barbarian 14 gets 4/day uses.");
            Assert.AreEqual(5, session.GetStatistic("Rage duration").Value, "3 + CON mod (+2) = 5 rounds.");

            int strBefore = session.GetStatistic(Constants.STR_SCORE).Value;
            int acBefore = session.GetStatistic(Constants.AC).Value;
            int refBefore = session.GetStatistic(Constants.REF_SAVES).Value;
            var melee = CreateMeleeAttack();
            int atkModsBefore = SumAttackModifiers(session, melee);
            int extraAttacksBefore = session.Dynamic.Effects.GetExtraAttacks(session.Dynamic.EquippedItems, melee).Count();

            // Evasion (Whirling Frenzy) is inactive when not in whirling frenzy
            Assert.IsFalse(GetTexts(session, Constants.DEF_OPTIONS).Any(t => t.Name == "Evasion (Whirling Frenzy)"));

            // Toggle whirling frenzy ON at Barbarian 14 (Greater Rage tier: +6 Str, +3 dodge AC, +3 dodge Ref)
            session.SetFlag("whirling frenzy", true);
            Assert.AreEqual(strBefore + 6, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(acBefore + 3, session.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(refBefore + 3, session.GetStatistic(Constants.REF_SAVES).Value);
            Assert.IsTrue(GetTexts(session, Constants.DEF_OPTIONS).Any(t => t.Name == "Evasion (Whirling Frenzy)" && t.Description.Contains("Evasion")));

            // Toggle extra attack ON -> +1 extra attack at highest BAB and -2 on all attack rolls
            int atkModsInFrenzy = SumAttackModifiers(session, melee);
            session.SetFlag("whirling frenzy (extra attack)", true);
            Assert.AreEqual(extraAttacksBefore + 1, session.Dynamic.Effects.GetExtraAttacks(session.Dynamic.EquippedItems, melee).Count());
            Assert.AreEqual(atkModsInFrenzy - 2, SumAttackModifiers(session, melee));

            // Toggle whirling frenzy OFF -> bonuses, extra attack, and evasion all deactivate
            session.SetFlag("whirling frenzy", false);
            Assert.AreEqual(strBefore, session.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(acBefore, session.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(refBefore, session.GetStatistic(Constants.REF_SAVES).Value);
            Assert.AreEqual(extraAttacksBefore, session.Dynamic.Effects.GetExtraAttacks(session.Dynamic.EquippedItems, melee).Count());
            Assert.AreEqual(atkModsBefore, SumAttackModifiers(session, melee));
            Assert.IsFalse(GetTexts(session, Constants.DEF_OPTIONS).Any(t => t.Name == "Evasion (Whirling Frenzy)"));
        }

        // Source: Dragon Magic, p. 12
        [TestMethod]
        public void DragonscaleHusk_ProjectsArmorAcAcpAndScalingEnergyResistanceWhenToggled() {
            // Level 1 Fighter: +6 armor AC, -4 ACP (-8 Swim), Def Options note, no Resist yet
            var char1 = CreateCharacterWithLevels("Fighter", 1);
            var session1 = new CharacterSession(char1, SharedCatalog);
            session1.AddFeatureModification(ProgressionSlotKey.Class("Fighter", 1), "dragonscale_husk");

            Assert.IsTrue(session1.Dynamic.Effects.controllableFlags.ContainsKey("Dragonscale Husk"));
            Assert.AreEqual(Constants.AC, session1.Dynamic.Effects.controllableFlags["Dragonscale Husk"].Category);
            int ac1Before = session1.GetStatistic(Constants.AC).Value;
            int climb1Before = session1.GetStatistic(Constants.CLIMB).Value;
            int swim1Before = session1.GetStatistic(Constants.SWIM).Value;

            session1.SetFlag("Dragonscale Husk", true);
            Assert.AreEqual(ac1Before + 6, session1.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(climb1Before - 4, session1.GetStatistic(Constants.CLIMB).Value);
            Assert.AreEqual(swim1Before - 8, session1.GetStatistic(Constants.SWIM).Value, "Swim takes double armor check penalty.");
            Assert.IsFalse(GetTexts(session1, Constants.DEF_OPTIONS).Any(t => t.Name == "Dragonscale Husk"));
            Assert.AreEqual(0, GetTexts(session1, Constants.RESIST).Count, "Energy resistance starts at 5th level.");

            // Level 5 Fighter: +7 armor AC, energy resistance 5
            var char5 = CreateCharacterWithLevels("Fighter", 5);
            var session5 = new CharacterSession(char5, SharedCatalog);
            session5.AddFeatureModification(ProgressionSlotKey.Class("Fighter", 1), "dragonscale_husk");
            int ac5Before = session5.GetStatistic(Constants.AC).Value;
            session5.SetFlag("Dragonscale Husk", true);
            Assert.AreEqual(ac5Before + 7, session5.GetStatistic(Constants.AC).Value);
            var resist5 = GetTexts(session5, Constants.RESIST).Select(t => t.Description).ToList();
            CollectionAssert.AreEquivalent(new[] { "acid 5", "cold 5", "electricity 5", "fire 5" }, resist5);

            // Level 20 Fighter: +12 armor AC, energy resistance 20
            var char20 = CreateCharacterWithLevels("Fighter", 20);
            var session20 = new CharacterSession(char20, SharedCatalog);
            session20.AddFeatureModification(ProgressionSlotKey.Class("Fighter", 1), "dragonscale_husk");
            int ac20Before = session20.GetStatistic(Constants.AC).Value;
            session20.SetFlag("Dragonscale Husk", true);
            Assert.AreEqual(ac20Before + 12, session20.GetStatistic(Constants.AC).Value);
            var resist20 = GetTexts(session20, Constants.RESIST).Select(t => t.Description).ToList();
            CollectionAssert.AreEquivalent(new[] { "acid 20", "cold 20", "electricity 20", "fire 20" }, resist20);
        }
    }
}
