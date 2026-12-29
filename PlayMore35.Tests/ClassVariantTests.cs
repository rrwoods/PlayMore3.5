using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class ClassVariantTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        private static ClassVariant CreateSyntheticCloisteredClericVariant() {
            return new ClassVariant(JObject.Parse(@"{
                ""id"": ""cloistered_cleric"",
                ""name"": ""Cloistered Cleric"",
                ""base_class"": ""Cleric"",
                ""description"": ""A scholarly cleric variant with d6 Hit Die, poor BAB, 6+Int skill points, light armor only, lore, and bonus Knowledge domain (Unearthed Arcana, pp. 50-51)."",
                ""hit_die"": 6,
                ""base_attack_bonus"": ""SLOW"",
                ""skill_points"": 6,
                ""add_class_skills"": [
                    ""Decipher Script"",
                    ""Speak Language"",
                    ""Knowledge (arcana)"",
                    ""Knowledge (architecture and engineering)"",
                    ""Knowledge (dungeoneering)"",
                    ""Knowledge (geography)"",
                    ""Knowledge (history)"",
                    ""Knowledge (local)"",
                    ""Knowledge (nature)"",
                    ""Knowledge (nobility and royalty)"",
                    ""Knowledge (psionics)"",
                    ""Knowledge (religion)"",
                    ""Knowledge (the planes)""
                ],
                ""weapon_proficiencies"": [ { ""proficiency"": [ ""SIMPLE"" ] } ],
                ""armor_proficiencies"": [ ""LIGHT"" ],
                ""shield_proficiencies"": [],
                ""add_features"": {
                    ""1"": [
                        { ""id"": ""Lore"", ""name"": ""lore"", ""description"": ""Identical to the bard's bardic knowledge class feature."" },
                        { ""id"": ""Knowledge Domain (Bonus)"", ""name"": ""knowledge domain (bonus)"", ""description"": ""Automatically gains Knowledge as a bonus domain."" }
                    ]
                }
            }"));
        }

        // Source: Unearthed Arcana, pp. 50-51
        [TestMethod]
        public void ClassVariant_ParsesCloisteredClericChassisAndFeatureDeltasFromJson() {
            Assert.IsFalse(SharedCatalog.TryGetClassVariant("cloistered_cleric", out _),
                "Unimplemented base class variant cloistered_cleric must not be shipped in production class_variants.json.");
            var catalog = CreateCatalogWithCleric();
            Assert.IsTrue(catalog.TryGetClassVariant("cloistered_cleric", out var variant));
            Assert.AreEqual("cloistered_cleric", variant.Id);
            Assert.AreEqual("Cloistered Cleric", variant.Name);
            Assert.AreEqual("Cleric", variant.BaseClass);
            Assert.AreEqual(6, variant.HitDie);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, variant.BaseAttackBonus);
            Assert.AreEqual(6, variant.SkillPoints);
            Assert.IsNull(variant.BaseFortSave);
            Assert.IsNull(variant.BaseRefSave);
            Assert.IsNull(variant.BaseWillSave);

            CollectionAssert.Contains(variant.AddClassSkills.ToList(), Constants.DECIPHER_SCRIPT);
            CollectionAssert.Contains(variant.AddClassSkills.ToList(), Constants.SPEAK_LANGUAGE);
            CollectionAssert.Contains(variant.AddClassSkills.ToList(), Constants.KNOWLEDGE_ARCANA);
            CollectionAssert.Contains(variant.AddClassSkills.ToList(), Constants.KNOWLEDGE_NATURE);
            CollectionAssert.Contains(variant.AddClassSkills.ToList(), Constants.KNOWLEDGE_THE_PLANES);

            Assert.IsNotNull(variant.WeaponProficiencies);
            Assert.AreEqual(1, variant.WeaponProficiencies.Count);
            Assert.IsNotNull(variant.ArmorProficiencies);
            CollectionAssert.AreEqual(new[] { Armor.WeightCategory.LIGHT }, variant.ArmorProficiencies.ToList());
            Assert.IsNotNull(variant.ShieldProficiencies);
            Assert.AreEqual(0, variant.ShieldProficiencies.Count);

            Assert.IsTrue(variant.AddFeaturesByLevel.TryGetValue(1, out var level1Features));
            Assert.IsTrue(level1Features.Any(f => string.Equals(f.Id, "Lore", StringComparison.OrdinalIgnoreCase)));
            Assert.IsTrue(level1Features.Any(f => string.Equals(f.Id, "Knowledge Domain (Bonus)", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Unearthed Arcana, pp. 48-49
        [TestMethod]
        public void GameRulesCatalog_LoadsWolfTotemBarbarianVariant_WithExactFeatureRemovalsAndAdditions() {
            Assert.IsTrue(SharedCatalog.TryGetClassVariant("wolf_totem_barbarian", out var variant));
            Assert.AreEqual("wolf_totem_barbarian", variant.Id);
            Assert.AreEqual("Wolf Totem Barbarian", variant.Name);
            Assert.AreEqual("Barbarian", variant.BaseClass);
            Assert.IsNull(variant.HitDie);
            Assert.IsNull(variant.BaseAttackBonus);
            Assert.IsNull(variant.SkillPoints);

            Assert.IsTrue(variant.RemoveFeaturesByLevel.TryGetValue(2, out var rem2));
            CollectionAssert.Contains(rem2.ToList(), "uncanny dodge");
            Assert.IsTrue(variant.RemoveFeaturesByLevel.TryGetValue(3, out var rem3));
            CollectionAssert.Contains(rem3.ToList(), "Trap sense 1");
            Assert.IsTrue(variant.RemoveFeaturesByLevel.TryGetValue(5, out var rem5));
            CollectionAssert.Contains(rem5.ToList(), "improved uncanny dodge");

            Assert.IsTrue(variant.AddFeaturesByLevel.TryGetValue(2, out var add2));
            Assert.IsTrue(add2.Any(f => string.Equals(f.Id, "Improved Trip", StringComparison.OrdinalIgnoreCase)));
            Assert.IsTrue(variant.AddFeaturesByLevel.TryGetValue(5, out var add5));
            Assert.IsTrue(add5.Any(f => string.Equals(f.Id, "Track", StringComparison.OrdinalIgnoreCase)));

            var barbVariants = SharedCatalog.GetClassVariantsForClass("Barbarian");
            Assert.IsTrue(barbVariants.Any(v => v.Id == "wolf_totem_barbarian"));
        }

        [TestMethod]
        public void Character_ClassVariants_RoundTripsLosslesslyThroughJson() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Cleric" }
            };
            character.classVariants["Barbarian"] = "wolf_totem_barbarian";
            character.classVariants["Cleric"] = "cloistered_cleric";

            JObject json = (JObject)character.ToJson();
            var reloaded = new Character(json);

            Assert.AreEqual(2, reloaded.classVariants.Count);
            Assert.AreEqual("wolf_totem_barbarian", reloaded.classVariants["Barbarian"]);
            Assert.AreEqual("cloistered_cleric", reloaded.classVariants["Cleric"]);
            Assert.AreEqual("wolf_totem_barbarian", reloaded.classVariants["barbarian"]);
        }

        [TestMethod]
        public void LevelSnapshotSlicer_SlicesClassVariants_ToClassesPresentInLevels1ThroughN() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Fighter", "Cleric" }
            };
            character.classVariants["Barbarian"] = "wolf_totem_barbarian";
            character.classVariants["Cleric"] = "cloistered_cleric";

            var physical = new PhysicalState(character);

            var slicedAt1 = LevelSnapshotSlicer.Slice(physical, SharedCatalog, level: 1).Character;
            Assert.AreEqual(1, slicedAt1.classVariants.Count);
            Assert.AreEqual("wolf_totem_barbarian", slicedAt1.classVariants["Barbarian"]);
            Assert.IsFalse(slicedAt1.classVariants.ContainsKey("Cleric"));

            var slicedAt3 = LevelSnapshotSlicer.Slice(physical, SharedCatalog, level: 3).Character;
            Assert.AreEqual(2, slicedAt3.classVariants.Count);
            Assert.AreEqual("wolf_totem_barbarian", slicedAt3.classVariants["Barbarian"]);
            Assert.AreEqual("cloistered_cleric", slicedAt3.classVariants["Cleric"]);
        }

        private static FakeRulesCatalog CreateCatalogWithCleric() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.ClassesMap["Cleric"] = new CharacterClass(
                name: "Cleric",
                hitDie: 8,
                skillPoints: 2,
                baseAttackBonus: CharacterClass.BonusProgression.MEDIUM,
                baseFortSave: CharacterClass.BonusProgression.FAST,
                baseRefSave: CharacterClass.BonusProgression.SLOW,
                baseWillSave: CharacterClass.BonusProgression.FAST,
                classSkills: new[] { Constants.CONCENTRATION, Constants.CRAFT, Constants.DIPLOMACY, Constants.HEAL, Constants.KNOWLEDGE_ARCANA, Constants.KNOWLEDGE_HISTORY, Constants.KNOWLEDGE_RELIGION, Constants.KNOWLEDGE_THE_PLANES, Constants.PROFESSION, Constants.SPELLCRAFT },
                weaponProficiencies: new[] { new AttackMatcher(JObject.Parse("{\"proficiency\":[\"SIMPLE\"]}")) },
                armorProficiencies: new[] { Armor.WeightCategory.LIGHT, Armor.WeightCategory.MEDIUM, Armor.WeightCategory.HEAVY },
                shieldProficiencies: new[] { false },
                classFeatures: new[] {
                    new[] { new ClassFeature("Turn or Rebuke Undead") },
                    Array.Empty<ClassFeature>()
                });
            var cloistered = CreateSyntheticCloisteredClericVariant();
            catalog.ClassVariantsMap[cloistered.Id] = cloistered;
            return catalog;
        }

        // Source: Unearthed Arcana, pp. 50-51
        [TestMethod]
        public void Resolve_CloisteredCleric_AppliesChassisAndFeatureDeltasAndLocksAllLevels() {
            var catalog = CreateCatalogWithCleric();
            var character = new Character {
                classLevels = new List<string> { "Cleric", "Cleric" }
            };
            character.classVariants["Cleric"] = "cloistered_cleric";

            var progression = ClassModificationResolver.Resolve(character, catalog);

            Assert.IsTrue(progression.TryGetClass("Cleric", out var chassis));
            Assert.AreEqual("Cleric", chassis.BaseClassName);
            Assert.AreEqual("Cloistered Cleric", chassis.DisplayName);
            Assert.AreEqual("cloistered_cleric", chassis.VariantId);
            Assert.AreEqual(2, chassis.LevelCount);
            Assert.AreEqual(6, chassis.HitDie);
            Assert.AreEqual(6, chassis.SkillPoints);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, chassis.BaseAttackBonus);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, chassis.BaseFortSave);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, chassis.BaseRefSave);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, chassis.BaseWillSave);
            CollectionAssert.AreEqual(new[] { Armor.WeightCategory.LIGHT }, chassis.ArmorProficiencies.ToList());
            Assert.AreEqual(0, chassis.ShieldProficiencies.Count);
            Assert.IsTrue(chassis.ClassSkills.Contains(Constants.DECIPHER_SCRIPT));
            Assert.IsTrue(chassis.ClassSkills.Contains(Constants.SPEAK_LANGUAGE));
            Assert.IsTrue(chassis.ClassSkills.Contains(Constants.KNOWLEDGE_NATURE));

            var lvl0 = progression.GetLevel(0);
            Assert.AreEqual("Cleric", lvl0.BaseClassName);
            Assert.AreEqual("Cloistered Cleric", lvl0.DisplayName);
            Assert.AreEqual("cloistered_cleric", lvl0.VariantId);
            Assert.AreEqual(6, lvl0.HitDie);
            Assert.AreEqual(6, lvl0.SkillPoints);
            Assert.IsTrue(lvl0.HasClassSkill(Constants.DECIPHER_SCRIPT));
            Assert.IsTrue(progression.HasFeature("Turn or Rebuke Undead"));
            Assert.IsTrue(progression.HasFeature("Lore"));
            Assert.IsTrue(progression.HasFeature("Knowledge Domain (Bonus)"));

            var lvl1 = progression.GetLevel(1);
            Assert.AreEqual("Cleric", lvl1.BaseClassName);
            Assert.AreEqual("Cloistered Cleric", lvl1.DisplayName);
            Assert.AreEqual("cloistered_cleric", lvl1.VariantId);
            Assert.AreEqual(6, lvl1.HitDie);
            Assert.AreEqual(6, lvl1.SkillPoints);

            var opts0 = ClassModificationResolver.GetLevelOptions(character, catalog, progression, 0);
            Assert.IsFalse(opts0.IsLockedToVariant);
            Assert.AreEqual("cloistered_cleric", opts0.ActiveVariantId);
            Assert.AreEqual("Cloistered Cleric", opts0.ActiveVariantName);
            Assert.IsTrue(opts0.EligibleVariants.Any(v => v.Id == "cloistered_cleric"));

            var opts1 = ClassModificationResolver.GetLevelOptions(character, catalog, progression, 1);
            Assert.IsTrue(opts1.IsLockedToVariant);
            Assert.AreEqual("cloistered_cleric", opts1.ActiveVariantId);
            Assert.AreEqual("Cloistered Cleric", opts1.ActiveVariantName);
            Assert.AreEqual(0, opts1.EligibleVariants.Count);
        }

        // Source: Unearthed Arcana, pp. 48-49
        [TestMethod]
        public void Resolve_WolfTotemBarbarian_ReplacesUncannyDodgeAndTrapSenseWithImprovedTripAndTrack() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Barbarian", "Barbarian", "Barbarian", "Barbarian" }
            };
            character.classVariants["Barbarian"] = "wolf_totem_barbarian";

            var progression = ClassModificationResolver.Resolve(character, SharedCatalog);

            Assert.IsTrue(progression.TryGetClass("Barbarian", out var chassis));
            Assert.AreEqual("Barbarian", chassis.BaseClassName);
            Assert.AreEqual("Wolf Totem Barbarian", chassis.DisplayName);
            Assert.AreEqual("wolf_totem_barbarian", chassis.VariantId);
            Assert.AreEqual(12, chassis.HitDie);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, chassis.BaseAttackBonus);
            Assert.AreEqual(4, chassis.SkillPoints);

            Assert.IsTrue(progression.HasFeature("fast movement"));
            Assert.IsTrue(progression.HasFeature("Rage 1"));
            Assert.IsFalse(progression.HasFeature("uncanny dodge"));
            Assert.IsFalse(progression.HasFeature("Trap sense 1"));
            Assert.IsFalse(progression.HasFeature("improved uncanny dodge"));
            Assert.IsTrue(progression.HasFeature("Improved Trip"));
            Assert.IsTrue(progression.HasFeature("Track"));

            Assert.IsTrue(progression.GetLevel(1).Features.Any(f => f.MatchesFeatureId("Improved Trip")));
            Assert.IsTrue(progression.GetLevel(4).Features.Any(f => f.MatchesFeatureId("Track")));
        }

        // Source: Unearthed Arcana, pp. 50-51
        [TestMethod]
        public void CharacterSession_CloisteredCleric_UpdatesStatsSkillPointsClassSkillsAndPreservesClericLevel() {
            var catalog = CreateCatalogWithCleric();
            var character = new Character {
                race = "",
                classLevels = new List<string> { "Cleric", "Cleric", "Cleric", "Cleric" }
            };
            foreach (var ability in new[] { "STR", "DEX", "CON", "INT", "WIS", "CHA" }) {
                character.assignedAbilityScores[ability] = 10;
            }

            ICharacterSession session = new CharacterSession(character, catalog);
            Assert.AreEqual(3, session.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(8, session.SkillPointsRemainingAtLevel(0));
            Assert.IsFalse(session.IsClassSkill(Constants.DECIPHER_SCRIPT, 0));

            session.SetClassVariant("Cleric", "cloistered_cleric");

            Assert.AreEqual(4, session.GetStatistic("Cleric level").Value);
            Assert.AreEqual(2, session.GetStatistic(Constants.BASE_ATTACK_BONUS).Value);
            Assert.AreEqual(24, session.SkillPointsRemainingAtLevel(0));
            Assert.AreEqual(6, session.SkillPointsRemainingAtLevel(1));
            Assert.IsTrue(session.IsClassSkill(Constants.DECIPHER_SCRIPT, 0));
            Assert.IsTrue(session.IsClassSkill(Constants.KNOWLEDGE_NATURE, 0));
            Assert.IsTrue(session.GetGrantedClassFeatures(0).Any(f => string.Equals(f.ClassFeature.Id, "Lore", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Unearthed Arcana, pp. 48-49
        [TestMethod]
        public void BuildTabCoordinator_ProjectsAndAppliesClassVariantAcrossLevels() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Barbarian", "Fighter" }
            };
            ICharacterSession session = new CharacterSession(character, SharedCatalog);
            var coordinator = new BuildTabCoordinator(session);

            // Level 0 (Barbarian 1): Selector mode, Standard active
            var proj0 = coordinator.GetLevelModificationProjection(0);
            Assert.AreEqual(HeaderModificationMode.Selector, proj0.Header.Mode);
            Assert.AreEqual(HeaderModificationKind.Standard, proj0.Header.ActiveKind);
            Assert.IsNull(proj0.Header.ActiveModificationId);
            var variantOpt = proj0.Header.Options.Single(o => o.Kind == HeaderModificationKind.ClassVariant && o.Id == "wolf_totem_barbarian");
            Assert.AreEqual("Wolf Totem Barbarian", variantOpt.DisplayName);
            Assert.AreEqual("Class Variants", variantOpt.GroupLabel);

            // Level 1 (Barbarian 2): Hidden when Standard (no variants selectable at class level 2+)
            var proj1Before = coordinator.GetLevelModificationProjection(1);
            Assert.AreEqual(HeaderModificationMode.Hidden, proj1Before.Header.Mode);

            // Level 2 (Fighter 1): Hidden because Fighter has no variants
            var proj2 = coordinator.GetLevelModificationProjection(2);
            Assert.AreEqual(HeaderModificationMode.Hidden, proj2.Header.Mode);

            // Apply Wolf Totem Barbarian at Barbarian 1
            int refreshCount = 0;
            coordinator.RefreshRequested += _ => refreshCount++;
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.ClassVariant, "wolf_totem_barbarian");

            Assert.AreEqual(1, refreshCount);
            var proj0After = coordinator.GetLevelModificationProjection(0);
            Assert.AreEqual(HeaderModificationMode.Selector, proj0After.Header.Mode);
            Assert.AreEqual(HeaderModificationKind.ClassVariant, proj0After.Header.ActiveKind);
            Assert.AreEqual("wolf_totem_barbarian", proj0After.Header.ActiveModificationId);
            Assert.AreEqual("Wolf Totem Barbarian", proj0After.Header.ActiveDisplayName);

            // Level 1 (Barbarian 2) is now LockedVariant
            var proj1After = coordinator.GetLevelModificationProjection(1);
            Assert.AreEqual(HeaderModificationMode.LockedVariant, proj1After.Header.Mode);
            Assert.AreEqual(HeaderModificationKind.ClassVariant, proj1After.Header.ActiveKind);
            Assert.AreEqual("Wolf Totem Barbarian", proj1After.Header.ActiveDisplayName);
            Assert.IsTrue(session.GetGrantedClassFeatures(1).Any(f => string.Equals(f.ClassFeature.Id, "Improved Trip", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetGrantedClassFeatures(1).Any(f => string.Equals(f.ClassFeature.Id, "uncanny dodge", StringComparison.OrdinalIgnoreCase)));

            // Revert to Standard at Barbarian 1
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.Standard, null);
            Assert.AreEqual(HeaderModificationKind.Standard, coordinator.GetLevelModificationProjection(0).Header.ActiveKind);
            Assert.AreEqual(HeaderModificationMode.Hidden, coordinator.GetLevelModificationProjection(1).Header.Mode);
            Assert.IsTrue(session.GetGrantedClassFeatures(1).Any(f => string.Equals(f.ClassFeature.Id, "uncanny dodge", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Unearthed Arcana, pp. 48-49
        [TestMethod]
        public void RightPaneHeaderBar_RendersFusedSelectorAtLevel1_LockedVariantAtLevel2_AndHidesWhenNoneOrSkillsMode() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Barbarian", "Fighter" }
            };
            ICharacterSession session = new CharacterSession(character, SharedCatalog);

            using var host = new System.Windows.Forms.Panel { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            tabControl.BindSession(session);

            var rightHeader = tabControl.RightPaneHeaderBar;

            // Level 0: Barbarian 1 -> fused selector visible, locked label hidden, Standard selected
            tabControl.Coordinator.SelectLevel(0);
            Assert.IsTrue(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsFalse(rightHeader.LockedVariantLabel.Visible);
            Assert.AreEqual("BARBARIAN 1 FEATURES", tabControl.LevelDetailsControl.ClassFeaturesHeaderText);
            var selected0 = rightHeader.HeaderModificationSelector.SelectedItem as HeaderModificationOption;
            Assert.IsNotNull(selected0);
            Assert.AreEqual(HeaderModificationKind.Standard, selected0.Kind);

            // Pick Wolf Totem Barbarian from the fused ComboBox
            int wolfIdx = -1;
            for (int i = 0; i < rightHeader.HeaderModificationSelector.Items.Count; i++) {
                if (rightHeader.HeaderModificationSelector.Items[i] is HeaderModificationOption opt &&
                    opt.Id == "wolf_totem_barbarian") {
                    wolfIdx = i;
                    break;
                }
            }
            Assert.IsTrue(wolfIdx >= 0, "Expected Wolf Totem Barbarian option in fused selector.");
            rightHeader.HeaderModificationSelector.SelectedIndex = wolfIdx;

            Assert.IsTrue(session.Character.classVariants.TryGetValue("Barbarian", out var activeVarId));
            Assert.AreEqual("wolf_totem_barbarian", activeVarId);
            Assert.AreEqual("Barbarian", tabControl.Coordinator.GetLevelRow(0).ClassName);
            Assert.AreEqual("Wolf Totem Barbarian", tabControl.Coordinator.GetLevelRow(0).DisplayClassName);
            Assert.AreEqual("WOLF TOTEM BARBARIAN (BARBARIAN) 1 FEATURES", tabControl.LevelDetailsControl.ClassFeaturesHeaderText);

            // Level 1: Barbarian 2 -> selector hidden, read-only locked label visible, header displays variant name
            tabControl.Coordinator.SelectLevel(1);
            Assert.IsFalse(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsTrue(rightHeader.LockedVariantLabel.Visible);
            Assert.AreEqual("↳ Wolf Totem Barbarian", rightHeader.LockedVariantLabel.Text);
            Assert.AreEqual("WOLF TOTEM BARBARIAN (BARBARIAN) 2 FEATURES", tabControl.LevelDetailsControl.ClassFeaturesHeaderText);

            // Level 2: Fighter 1 (no variants) -> both hidden, standard header
            tabControl.Coordinator.SelectLevel(2);
            Assert.IsFalse(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsFalse(rightHeader.LockedVariantLabel.Visible);
            Assert.AreEqual("FIGHTER 1 FEATURES", tabControl.LevelDetailsControl.ClassFeaturesHeaderText);

            // Back to Level 0, toggle Skills mode -> both hidden
            tabControl.Coordinator.SelectLevel(0);
            Assert.IsTrue(rightHeader.HeaderModificationSelector.Visible);
            rightHeader.SkillsModeButton.PerformClick();
            Assert.IsFalse(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsFalse(rightHeader.LockedVariantLabel.Visible);
        }
    }
}
