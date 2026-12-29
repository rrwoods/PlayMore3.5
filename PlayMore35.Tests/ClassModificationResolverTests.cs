using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class ClassModificationResolverTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        [TestMethod]
        public void Resolve_MulticlassCharacter_PopulatesImmutableChassisLevelsFeaturesAndBonusFeats() {
            var character = new Character {
                classLevels = new List<string> { "Fighter", "Barbarian", "Fighter" }
            };

            ResolvedClassProgression progression = ClassModificationResolver.Resolve(character, SharedCatalog);

            Assert.IsNotNull(progression);
            Assert.AreEqual(2, progression.Classes.Count);
            Assert.AreEqual(3, progression.Levels.Count);
            Assert.AreEqual(0, progression.ActiveReservations.Count);
            Assert.AreEqual(0, progression.InvalidatedEntries.Count);

            Assert.IsTrue(progression.Classes.TryGetValue("Fighter", out var fighterChassis));
            Assert.AreEqual("Fighter", fighterChassis.BaseClassName);
            Assert.AreEqual("Fighter", fighterChassis.DisplayName);
            Assert.AreEqual(2, fighterChassis.LevelCount);
            Assert.AreEqual(10, fighterChassis.HitDie);
            Assert.AreEqual(2, fighterChassis.SkillPoints);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, fighterChassis.BaseAttackBonus);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, fighterChassis.BaseFortSave);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, fighterChassis.BaseRefSave);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, fighterChassis.BaseWillSave);
            Assert.IsTrue(fighterChassis.ClassSkills.Contains("Climb"));

            Assert.IsTrue(progression.Classes.TryGetValue("Barbarian", out var barbChassis));
            Assert.AreEqual("Barbarian", barbChassis.BaseClassName);
            Assert.AreEqual(1, barbChassis.LevelCount);
            Assert.AreEqual(12, barbChassis.HitDie);
            Assert.AreEqual(4, barbChassis.SkillPoints);

            // Level 0: Fighter 1
            var lvl0 = progression.Levels[0];
            Assert.IsFalse(lvl0.IsEmpty);
            Assert.AreEqual(0, lvl0.LevelIndex);
            Assert.AreEqual("Fighter", lvl0.BaseClassName);
            Assert.AreEqual(1, lvl0.ClassLevel);
            Assert.AreEqual(ProgressionSlotKey.Class("Fighter", 1), lvl0.Slot);
            Assert.AreEqual(10, lvl0.HitDie);
            Assert.AreEqual(2, lvl0.SkillPoints);
            Assert.IsTrue(lvl0.HasClassSkill("Climb"));
            Assert.IsFalse(lvl0.HasClassSkill("Survival"));

            // Level 1: Barbarian 1
            var lvl1 = progression.Levels[1];
            Assert.IsFalse(lvl1.IsEmpty);
            Assert.AreEqual(1, lvl1.LevelIndex);
            Assert.AreEqual("Barbarian", lvl1.BaseClassName);
            Assert.AreEqual(1, lvl1.ClassLevel);
            Assert.AreEqual(ProgressionSlotKey.Class("Barbarian", 1), lvl1.Slot);
            Assert.AreEqual(12, lvl1.HitDie);
            Assert.AreEqual(4, lvl1.SkillPoints);
            Assert.IsTrue(lvl1.HasClassSkill("Survival"));

            // Level 2: Fighter 2
            var lvl2 = progression.Levels[2];
            Assert.IsFalse(lvl2.IsEmpty);
            Assert.AreEqual(2, lvl2.LevelIndex);
            Assert.AreEqual("Fighter", lvl2.BaseClassName);
            Assert.AreEqual(2, lvl2.ClassLevel);
            Assert.AreEqual(ProgressionSlotKey.Class("Fighter", 2), lvl2.Slot);

            // HasFeature checks
            Assert.IsTrue(progression.HasFeature("Rage"));
            Assert.IsTrue(progression.HasFeature("Fast Movement"));
            Assert.IsFalse(progression.HasFeature("Uncanny Dodge"));

            // Bonus feat slots: Fighter 1 (char level 1) and Fighter 2 (char level 3)
            var bonusFeats = progression.GetClassBonusFeatSlots();
            Assert.AreEqual(2, bonusFeats.Count);
            Assert.AreEqual((1, ProgressionSlotKey.Class("Fighter", 1)), bonusFeats[0]);
            Assert.AreEqual((3, ProgressionSlotKey.Class("Fighter", 2)), bonusFeats[1]);
        }

        [TestMethod]
        public void Resolve_PlaceholderAndUnselectedClassLevels_ResolveSafelyToEmptyLevelWithoutThrowing() {
            var fakeCatalog = new FakeRulesCatalog();
            fakeCatalog.ClassesMap["Fighter"] = new CharacterClass(
                name: "Fighter",
                hitDie: 10,
                skillPoints: 2,
                baseAttackBonus: CharacterClass.BonusProgression.FAST,
                baseFortSave: CharacterClass.BonusProgression.FAST,
                classSkills: new[] { "Climb" });

            var character = new Character {
                classLevels = new List<string> { "", Character.DEFAULT_CLASS, "Fighter", "   " }
            };

            ResolvedClassProgression progression = ClassModificationResolver.Resolve(character, fakeCatalog);

            Assert.AreEqual(1, progression.Classes.Count);
            Assert.IsTrue(progression.Classes.ContainsKey("Fighter"));
            Assert.AreEqual(4, progression.Levels.Count);

            // Blank level
            Assert.IsTrue(progression.Levels[0].IsEmpty);
            Assert.AreEqual(0, progression.Levels[0].HitDie);
            Assert.AreEqual(0, progression.Levels[0].SkillPoints);
            Assert.AreEqual(0, progression.Levels[0].ClassSkills.Count);
            Assert.AreEqual(0, progression.Levels[0].Features.Count);

            // Unregistered placeholder level
            Assert.IsTrue(progression.Levels[1].IsEmpty);
            Assert.AreEqual(0, progression.Levels[1].HitDie);
            Assert.AreEqual(0, progression.Levels[1].Features.Count);

            // Valid Fighter level
            Assert.IsFalse(progression.Levels[2].IsEmpty);
            Assert.AreEqual("Fighter", progression.Levels[2].BaseClassName);
            Assert.AreEqual(1, progression.Levels[2].ClassLevel);
            Assert.AreEqual(10, progression.Levels[2].HitDie);

            // Whitespace unselected level
            Assert.IsTrue(progression.Levels[3].IsEmpty);
            Assert.AreEqual(0, progression.Levels[3].HitDie);
            Assert.AreEqual(0, progression.Levels[3].Features.Count);

            // Nonexistent real class name fails fast
            var badChar = new Character { classLevels = new List<string> { "NonexistentClass" } };
            Assert.ThrowsException<KeyNotFoundException>(() => ClassModificationResolver.Resolve(badChar, fakeCatalog));
        }

        [TestMethod]
        public void ClassModificationResolver_HasAcyclicSignature_DoesNotDependOnDynamicStateEffectPoolOrSlicer() {
            var forbiddenTypes = new HashSet<Type> {
                typeof(EffectPool),
                typeof(LevelSnapshotSlicer)
            };
            var dynamicStateType = typeof(CharacterSession).Assembly.GetType("PlayMore35.Global.DynamicState");
            if (dynamicStateType != null) {
                forbiddenTypes.Add(dynamicStateType);
            }

            var resolverTypes = new[] {
                typeof(ClassModificationResolver),
                typeof(ResolvedClassProgression),
                typeof(ResolvedClassChassis),
                typeof(ResolvedClassLevel),
                typeof(ResolvedClassFeature)
            };

            foreach (var type in resolverTypes) {
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)) {
                    Assert.IsFalse(forbiddenTypes.Contains(method.ReturnType),
                        $"{type.Name}.{method.Name} must not return {method.ReturnType.Name}.");
                    foreach (var param in method.GetParameters()) {
                        Assert.IsFalse(forbiddenTypes.Contains(param.ParameterType),
                            $"{type.Name}.{method.Name} parameter '{param.Name}' must not depend on {param.ParameterType.Name}.");
                    }
                }
            }
        }

        [TestMethod]
        public void Session_ExposesClassProgression_AndHandlesUnselectedClassLevelWithoutThrowing() {
            var fakeCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            fakeCatalog.ClassesMap["TestFighter"] = new CharacterClass(
                name: "TestFighter",
                hitDie: 10,
                skillPoints: 2,
                baseAttackBonus: CharacterClass.BonusProgression.FAST,
                baseFortSave: CharacterClass.BonusProgression.FAST,
                classSkills: new[] { "Climb", "Jump" },
                classFeatures: new[] {
                    new[] { new ClassFeature("Bonus Feat", bonusFeat: true) }
                });

            var character = new Character {
                race = "Human",
                classLevels = new List<string> { "", "TestFighter" },
                rolledHitDice = new List<int> { 0, 10 }
            };

            ICharacterSession session = new CharacterSession(character, fakeCatalog);

            Assert.IsNotNull(session.ClassProgression);
            Assert.AreEqual(2, session.ClassProgression.Levels.Count);
            Assert.IsTrue(session.ClassProgression.Levels[0].IsEmpty);
            Assert.AreEqual("TestFighter", session.ClassProgression.Levels[1].BaseClassName);

            Assert.AreEqual(0, session.SkillPointsRemainingAtLevel(0));
            Assert.IsFalse(session.IsClassSkill("Climb", 0));
            Assert.IsTrue(session.IsClassSkill("Climb", 1));
            Assert.AreEqual(0, session.GetGrantedClassFeatures(0).Count);
            Assert.AreEqual(1, session.GetGrantedClassFeatures(1).Count);

            var featSlots = session.GetFeatSlots();
            Assert.IsTrue(featSlots.ContainsKey(2));
            Assert.IsTrue(featSlots[2].Contains(ProgressionSlotKey.Class("TestFighter", 1)));

            var coordinator = new BuildTabCoordinator(session);
            var row0 = coordinator.GetLevelRow(0);
            var row1 = coordinator.GetLevelRow(1);
            Assert.AreEqual("", row0.HitDieLabel);
            Assert.AreEqual("d10", row1.HitDieLabel);
        }

        [TestMethod]
        public void EffectPool_GenerateClassEffects_AcceptsResolvedClassChassisOnly() {
            var legacyOverload = typeof(EffectPool).GetMethod(
                nameof(EffectPool.GenerateClassEffects),
                new[] { typeof(CharacterClass), typeof(int) });
            Assert.IsNull(legacyOverload, "EffectPool.GenerateClassEffects(CharacterClass, int) shim must be removed.");

            var chassis = new ResolvedClassChassis(
                baseClassName: "Cleric",
                displayName: "Cloistered Cleric",
                levelCount: 4,
                hitDie: 6,
                skillPoints: 6,
                classSkills: new[] { "Concentration", "Decipher Script" },
                baseAttackBonus: CharacterClass.BonusProgression.SLOW,
                baseFortSave: CharacterClass.BonusProgression.FAST,
                baseRefSave: CharacterClass.BonusProgression.SLOW,
                baseWillSave: CharacterClass.BonusProgression.FAST,
                weaponProficiencies: Array.Empty<AttackMatcher>(),
                armorProficiencies: new[] { Armor.WeightCategory.LIGHT },
                shieldProficiencies: Array.Empty<bool>(),
                exoticShieldProficiencies: Array.Empty<string>(),
                newStats: Array.Empty<Statistic>(),
                tags: Array.Empty<string>(),
                subsystems: null,
                unlockedSubsystems: Array.Empty<string>());

            var character = new Character();
            foreach (var ability in new[] { "STR", "DEX", "CON", "INT", "WIS", "CHA" }) {
                character.assignedAbilityScores[ability] = 10;
            }
            var pool = new EffectPool(character);
            pool.ReadJson(SharedCatalog.CoreRulesJson);
            pool.GenerateCharacterEffects();
            pool.GenerateClassEffects(chassis);

            Assert.AreEqual(4, pool.GetStatValue("Cleric level", new Equipped()));
            Assert.AreEqual(4, pool.GetStatValue(Constants.CHARACTER_LEVEL, new Equipped()));
            Assert.AreEqual(2, pool.GetStatValue(Constants.BASE_ATTACK_BONUS, new Equipped()));
            Assert.AreEqual(4, pool.GetStatValue(Constants.FORT_SAVES, new Equipped()));
            Assert.AreEqual(1, pool.GetStatValue(Constants.REF_SAVES, new Equipped()));
            Assert.AreEqual(4, pool.GetStatValue(Constants.WILL_SAVES, new Equipped()));
        }
    }
}
