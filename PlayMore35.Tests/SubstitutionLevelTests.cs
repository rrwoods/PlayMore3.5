using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Prerequisites;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class SubstitutionLevelTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void GameRulesCatalog_LoadsGoliathBarbarianSubstitutionLevels_WithExactPerLevelOverrides() {
            Assert.IsTrue(SharedCatalog.TryGetSubstitutionLevel("goliath_barbarian", out var subSet));
            Assert.AreEqual("goliath_barbarian", subSet.Id);
            Assert.AreEqual("Goliath Barbarian", subSet.Name);
            Assert.AreEqual("Barbarian", subSet.BaseClass);
            Assert.AreEqual("Race: Goliath", subSet.Prerequisites.FormatDisplay());

            Assert.IsTrue(subSet.TryGetLevel(1, out var lvl1));
            Assert.AreEqual(12, lvl1.HitDie);
            Assert.AreEqual(4, lvl1.SkillPoints);
            CollectionAssert.Contains(lvl1.AddClassSkills.ToList(), Constants.KNOWLEDGE_NATURE);
            CollectionAssert.Contains(lvl1.RemoveFeatures.ToList(), "Rage 1");
            Assert.IsTrue(lvl1.AddFeatures.Any(f => string.Equals(f.Id, "Mountain Rage", StringComparison.OrdinalIgnoreCase)));

            Assert.IsTrue(subSet.TryGetLevel(5, out var lvl5));
            Assert.AreEqual(12, lvl5.HitDie);
            Assert.AreEqual(4, lvl5.SkillPoints);
            CollectionAssert.Contains(lvl5.AddClassSkills.ToList(), Constants.KNOWLEDGE_NATURE);
            CollectionAssert.Contains(lvl5.RemoveFeatures.ToList(), "improved uncanny dodge");
            Assert.IsTrue(lvl5.AddFeatures.Any(f => string.Equals(f.Id, "Fortification", StringComparison.OrdinalIgnoreCase)));

            Assert.IsTrue(subSet.TryGetLevel(7, out var lvl7));
            Assert.AreEqual(12, lvl7.HitDie);
            Assert.AreEqual(4, lvl7.SkillPoints);
            CollectionAssert.Contains(lvl7.AddClassSkills.ToList(), Constants.KNOWLEDGE_NATURE);
            CollectionAssert.Contains(lvl7.RemoveFeatures.ToList(), "Damage reduction 1");
            Assert.IsTrue(lvl7.AddFeatures.Any(f => string.Equals(f.Id, "Skin of Stone", StringComparison.OrdinalIgnoreCase)));

            Assert.IsFalse(subSet.TryGetLevel(2, out _));

            Assert.IsTrue(SharedCatalog.GetSubstitutionLevelsForClassAtLevel("Barbarian", 1).Any(s => s.Id == "goliath_barbarian"));
            Assert.IsTrue(SharedCatalog.GetSubstitutionLevelsForClassAtLevel("Barbarian", 5).Any(s => s.Id == "goliath_barbarian"));
            Assert.IsTrue(SharedCatalog.GetSubstitutionLevelsForClassAtLevel("Barbarian", 7).Any(s => s.Id == "goliath_barbarian"));
            Assert.AreEqual(0, SharedCatalog.GetSubstitutionLevelsForClassAtLevel("Barbarian", 2).Count);
        }

        [TestMethod]
        public void Character_SubstitutionLevels_RoundTripsLosslesslyThroughJson() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Barbarian", "Barbarian", "Barbarian", "Barbarian" }
            };
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);
            var slot5 = ProgressionSlotKey.Class("Barbarian", 5);
            character.substitutionLevels[slot1] = "goliath_barbarian";
            character.substitutionLevels[slot5] = "goliath_barbarian";

            IReadOnlyCharacter ro = new ReadOnlyCharacter(character);
            Assert.AreEqual(2, ro.substitutionLevels.Count);
            Assert.AreEqual("goliath_barbarian", ro.substitutionLevels[slot1]);

            JObject json = (JObject)character.ToJson();
            var reloaded = new Character(json);

            Assert.AreEqual(2, reloaded.substitutionLevels.Count);
            Assert.AreEqual("goliath_barbarian", reloaded.substitutionLevels[slot1]);
            Assert.AreEqual("goliath_barbarian", reloaded.substitutionLevels[slot5]);
            Assert.AreEqual("goliath_barbarian", reloaded.substitutionLevels[ProgressionSlotKey.Class("barbarian", 1)]);
        }

        [TestMethod]
        public void LevelSnapshotSlicer_SlicesSubstitutionLevels_ToLevelsUpToN() {
            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Fighter", "Barbarian", "Barbarian", "Barbarian", "Barbarian" }
            };
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1); // Character level 1
            var slot5 = ProgressionSlotKey.Class("Barbarian", 5); // Character level 6
            character.substitutionLevels[slot1] = "goliath_barbarian";
            character.substitutionLevels[slot5] = "goliath_barbarian";

            var physical = new PhysicalState(character);

            var slicedAt0 = LevelSnapshotSlicer.Slice(physical, SharedCatalog, level: 0).Character;
            Assert.AreEqual(0, slicedAt0.substitutionLevels.Count);

            var slicedAt5 = LevelSnapshotSlicer.Slice(physical, SharedCatalog, level: 5).Character;
            Assert.AreEqual(1, slicedAt5.substitutionLevels.Count);
            Assert.AreEqual("goliath_barbarian", slicedAt5.substitutionLevels[slot1]);
            Assert.IsFalse(slicedAt5.substitutionLevels.ContainsKey(slot5));

            var slicedAt6 = LevelSnapshotSlicer.Slice(physical, SharedCatalog, level: 6).Character;
            Assert.AreEqual(2, slicedAt6.substitutionLevels.Count);
            Assert.AreEqual("goliath_barbarian", slicedAt6.substitutionLevels[slot1]);
            Assert.AreEqual("goliath_barbarian", slicedAt6.substitutionLevels[slot5]);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void Resolve_GoliathBarbarian_AppliesPerLevelOverridesWithoutInterruptingProgression() {
            var character = new Character {
                classLevels = Enumerable.Repeat("Barbarian", 7).ToList()
            };
            character.substitutionLevels[ProgressionSlotKey.Class("Barbarian", 1)] = "goliath_barbarian";
            character.substitutionLevels[ProgressionSlotKey.Class("Barbarian", 5)] = "goliath_barbarian";
            character.substitutionLevels[ProgressionSlotKey.Class("Barbarian", 7)] = "goliath_barbarian";

            var progression = ClassModificationResolver.Resolve(character, SharedCatalog);

            Assert.AreEqual(0, progression.InvalidatedEntries.Count);
            Assert.IsTrue(progression.TryGetClass("Barbarian", out var chassis));
            Assert.AreEqual(7, chassis.LevelCount);
            Assert.IsNull(chassis.VariantId);

            // Level 1 (index 0): Mountain Rage replaces Rage 1; Knowledge (nature) added for this level only
            var lvl1 = progression.GetLevel(0);
            Assert.AreEqual("goliath_barbarian", lvl1.SubstitutionLevelId);
            Assert.AreEqual("Goliath Barbarian", lvl1.SubstitutionLevelName);
            Assert.AreEqual(12, lvl1.HitDie);
            Assert.AreEqual(4, lvl1.SkillPoints);
            Assert.IsTrue(lvl1.HasClassSkill(Constants.KNOWLEDGE_NATURE));
            Assert.IsTrue(lvl1.Features.Any(f => f.MatchesFeatureId("Mountain Rage")));
            Assert.IsTrue(lvl1.Features.Any(f => f.MatchesFeatureId("fast movement")));
            Assert.IsFalse(lvl1.Features.Any(f => f.MatchesFeatureId("Rage 1")));

            // Level 2 (index 1): Standard barbarian (Knowledge (nature) NOT a class skill)
            var lvl2 = progression.GetLevel(1);
            Assert.IsNull(lvl2.SubstitutionLevelId);
            Assert.IsFalse(lvl2.HasClassSkill(Constants.KNOWLEDGE_NATURE));
            Assert.IsTrue(lvl2.Features.Any(f => f.MatchesFeatureId("uncanny dodge")));

            // Level 5 (index 4): Fortification replaces improved uncanny dodge
            var lvl5 = progression.GetLevel(4);
            Assert.AreEqual("goliath_barbarian", lvl5.SubstitutionLevelId);
            Assert.IsTrue(lvl5.HasClassSkill(Constants.KNOWLEDGE_NATURE));
            Assert.IsTrue(lvl5.Features.Any(f => f.MatchesFeatureId("Fortification")));
            Assert.IsFalse(lvl5.Features.Any(f => f.MatchesFeatureId("improved uncanny dodge")));

            // Level 7 (index 6): Skin of Stone replaces Damage reduction 1
            var lvl7 = progression.GetLevel(6);
            Assert.AreEqual("goliath_barbarian", lvl7.SubstitutionLevelId);
            Assert.IsTrue(lvl7.HasClassSkill(Constants.KNOWLEDGE_NATURE));
            Assert.IsTrue(lvl7.Features.Any(f => f.MatchesFeatureId("Skin of Stone")));
            Assert.IsFalse(lvl7.Features.Any(f => f.MatchesFeatureId("Damage reduction 1")));

            // GetLevelOptions returns Goliath Barbarian at 1, 5, 7 and empty at 2
            var opts1 = ClassModificationResolver.GetLevelOptions(character, SharedCatalog, progression, 0);
            Assert.AreEqual("goliath_barbarian", opts1.ActiveSubstitutionLevelId);
            Assert.IsTrue(opts1.EligibleSubstitutionLevels.Any(s => s.Id == "goliath_barbarian"));

            var opts2 = ClassModificationResolver.GetLevelOptions(character, SharedCatalog, progression, 1);
            Assert.IsNull(opts2.ActiveSubstitutionLevelId);
            Assert.AreEqual(0, opts2.EligibleSubstitutionLevels.Count);

            var opts5 = ClassModificationResolver.GetLevelOptions(character, SharedCatalog, progression, 4);
            Assert.AreEqual("goliath_barbarian", opts5.ActiveSubstitutionLevelId);
            Assert.IsTrue(opts5.EligibleSubstitutionLevels.Any(s => s.Id == "goliath_barbarian"));
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void Resolve_SubstitutionLevel_OverridesHitDieAndSkillPointsForThatLevelOnly() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.SubstitutionLevelsMap["scholarly_barbarian"] = new SubstitutionLevelSet(
                id: "scholarly_barbarian",
                name: "Scholarly Barbarian",
                baseClass: "Barbarian",
                levels: new[] {
                    new SubstitutionLevelEntry(
                        level: 2,
                        hitDie: 10,
                        skillPoints: 6,
                        addClassSkills: new[] { Constants.KNOWLEDGE_ARCANA },
                        removeClassSkills: new[] { Constants.SWIM })
                });

            var character = new Character {
                classLevels = new List<string> { "Barbarian", "Barbarian", "Barbarian" }
            };
            character.substitutionLevels[ProgressionSlotKey.Class("Barbarian", 2)] = "scholarly_barbarian";

            var progression = ClassModificationResolver.Resolve(character, catalog);

            Assert.AreEqual(12, progression.GetLevel(0).HitDie);
            Assert.AreEqual(4, progression.GetLevel(0).SkillPoints);
            Assert.IsTrue(progression.GetLevel(0).HasClassSkill(Constants.SWIM));

            Assert.AreEqual(10, progression.GetLevel(1).HitDie);
            Assert.AreEqual(6, progression.GetLevel(1).SkillPoints);
            Assert.IsTrue(progression.GetLevel(1).HasClassSkill(Constants.KNOWLEDGE_ARCANA));
            Assert.IsFalse(progression.GetLevel(1).HasClassSkill(Constants.SWIM));

            Assert.AreEqual(12, progression.GetLevel(2).HitDie);
            Assert.AreEqual(4, progression.GetLevel(2).SkillPoints);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void Resolve_SubstitutionLevelOnVariantClassOrInvalidSlot_SkippedAndReportedInInvalidatedEntries() {
            var character = new Character {
                classLevels = Enumerable.Repeat("Barbarian", 5).ToList()
            };
            character.classVariants["Barbarian"] = "wolf_totem_barbarian";
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);
            var slot5 = ProgressionSlotKey.Class("Barbarian", 5);
            var orphanSlot = ProgressionSlotKey.Class("Barbarian", 7);
            character.substitutionLevels[slot1] = "goliath_barbarian";
            character.substitutionLevels[slot5] = "goliath_barbarian";
            character.substitutionLevels[orphanSlot] = "goliath_barbarian";

            var progression = ClassModificationResolver.Resolve(character, SharedCatalog);

            // Substitution levels must NOT be applied on a variant class
            Assert.IsNull(progression.GetLevel(0).SubstitutionLevelId);
            Assert.IsNull(progression.GetLevel(4).SubstitutionLevelId);
            Assert.IsFalse(progression.HasFeature("Mountain Rage"));
            Assert.IsFalse(progression.HasFeature("Fortification"));
            Assert.IsTrue(progression.HasFeature("Rage 1"));

            // All 3 invalid entries reported in InvalidatedEntries
            Assert.AreEqual(3, progression.InvalidatedEntries.Count);
            Assert.IsTrue(progression.InvalidatedEntries.Any(e => e.Slot.Equals(slot1) && e.ModificationId == "goliath_barbarian"));
            Assert.IsTrue(progression.InvalidatedEntries.Any(e => e.Slot.Equals(slot5) && e.ModificationId == "goliath_barbarian"));
            Assert.IsTrue(progression.InvalidatedEntries.Any(e => e.Slot.Equals(orphanSlot) && e.ModificationId == "goliath_barbarian"));

            // At level 5 (locked to variant), EligibleSubstitutionLevels must be empty
            var opts5 = ClassModificationResolver.GetLevelOptions(character, SharedCatalog, progression, 4);
            Assert.IsTrue(opts5.IsLockedToVariant);
            Assert.AreEqual(0, opts5.EligibleSubstitutionLevels.Count);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void CharacterSession_GoliathBarbarian_UpdatesPerLevelSkillsFeaturesAndTemporalPrerequisiteWarnings() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.RacesMap["Goliath"] = new Race { Name = "Goliath" };
            catalog.SubstitutionLevelsMap["rank_gated_barbarian"] = new SubstitutionLevelSet(
                id: "rank_gated_barbarian",
                name: "Rank-Gated Barbarian",
                baseClass: "Barbarian",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Climb ranks"",""min"":4}]")),
                levels: new[] {
                    new SubstitutionLevelEntry(level: 3)
                });

            var character = new Character {
                race = "Human",
                classLevels = new List<string> { "Barbarian", "Barbarian", "Barbarian" }
            };
            ICharacterSession session = new CharacterSession(character, catalog);

            // Initially Knowledge (nature) is not a Barbarian class skill
            Assert.IsFalse(session.IsClassSkill(Constants.KNOWLEDGE_NATURE, 0));
            Assert.IsFalse(session.IsClassSkill(Constants.KNOWLEDGE_NATURE, 1));

            // Select Goliath Barbarian at Barbarian 1 (advisory: not blocked even for Human)
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);
            session.SetSubstitutionLevel(slot1, "goliath_barbarian");

            Assert.IsTrue(session.IsClassSkill(Constants.KNOWLEDGE_NATURE, 0));
            Assert.IsFalse(session.IsClassSkill(Constants.KNOWLEDGE_NATURE, 1));
            Assert.IsTrue(session.GetGrantedClassFeatures(0).Any(f => string.Equals(f.ClassFeature.Id, "Mountain Rage", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetGrantedClassFeatures(0).Any(f => string.Equals(f.ClassFeature.Id, "Rage 1", StringComparison.OrdinalIgnoreCase)));

            // Advisory prerequisite warning for Human
            var humanWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                "goliath_barbarian",
                acquisitionLevel: 1,
                slot: slot1));
            Assert.AreEqual(1, humanWarnings.Count);
            Assert.AreEqual(ValidationCategory.Prerequisite, humanWarnings[0].Category);
            StringAssert.Contains(humanWarnings[0].Message, "Goliath");

            // Switching race to Goliath clears the warning
            session.SetIdentity("", "", "", "Goliath");
            var goliathWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                "goliath_barbarian",
                acquisitionLevel: 1,
                slot: slot1));
            Assert.AreEqual(0, goliathWarnings.Count);

            // Temporal rank prerequisite at level 3 (evaluated before level 3, i.e., levels 1..2):
            // Putting 4 ranks at level 3 (index 2) does NOT satisfy prerequisite at acquisition level 3
            session.SetSkillRanks(Constants.CLIMB, 2, 4);
            var unmetRankWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                "rank_gated_barbarian",
                acquisitionLevel: 3,
                slot: ProgressionSlotKey.Class("Barbarian", 3)));
            Assert.AreEqual(1, unmetRankWarnings.Count);
            StringAssert.Contains(unmetRankWarnings[0].Message, "Climb 4 ranks");

            // Putting 4 ranks at level 1 (index 0) satisfies prerequisite at acquisition level 3
            session.SetSkillRanks(Constants.CLIMB, 0, 4);
            var metRankWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                "rank_gated_barbarian",
                acquisitionLevel: 3,
                slot: ProgressionSlotKey.Class("Barbarian", 3)));
            Assert.AreEqual(0, metRankWarnings.Count);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void CharacterSession_SettingClassVariant_PrunesInvalidatedSubstitutionLevels() {
            var character = new Character {
                classLevels = Enumerable.Repeat("Barbarian", 5).ToList()
            };
            ICharacterSession session = new CharacterSession(character, SharedCatalog);
            session.SetSubstitutionLevel(ProgressionSlotKey.Class("Barbarian", 1), "goliath_barbarian");
            session.SetSubstitutionLevel(ProgressionSlotKey.Class("Barbarian", 5), "goliath_barbarian");
            Assert.AreEqual(2, session.Character.substitutionLevels.Count);

            session.SetClassVariant("Barbarian", "wolf_totem_barbarian");

            Assert.AreEqual(0, session.Character.substitutionLevels.Count);
            Assert.AreEqual("wolf_totem_barbarian", session.Character.classVariants["Barbarian"]);
            Assert.AreEqual(0, session.ClassProgression.InvalidatedEntries.Count);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void BuildTabCoordinator_ProjectsGroupedHeaderOptions_SwitchesAtomicallyAndSurfacesAdvisoryWarnings() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.RacesMap["Goliath"] = new Race { Name = "Goliath" };

            var character = new Character {
                race = "Human",
                classLevels = Enumerable.Repeat("Barbarian", 5).ToList()
            };
            ICharacterSession session = new CharacterSession(character, catalog);
            var coordinator = new BuildTabCoordinator(session);

            // Level 0 (Barbarian 1): Selector with BOTH Class Variants and Substitution Levels groups
            var proj0 = coordinator.GetLevelModificationProjection(0);
            Assert.AreEqual(HeaderModificationMode.Selector, proj0.Header.Mode);
            Assert.AreEqual(HeaderModificationKind.Standard, proj0.Header.ActiveKind);
            Assert.IsTrue(proj0.Header.Options.Any(o => o.Kind == HeaderModificationKind.ClassVariant && o.GroupLabel == "Class Variants" && o.Id == "wolf_totem_barbarian"));
            Assert.IsTrue(proj0.Header.Options.Any(o => o.Kind == HeaderModificationKind.SubstitutionLevel && o.GroupLabel == "Substitution Levels" && o.Id == "goliath_barbarian"));
            Assert.AreEqual(0, proj0.Header.ActiveWarnings.Count);

            // Level 1 (Barbarian 2): Hidden (neither variant nor sub level eligible)
            Assert.AreEqual(HeaderModificationMode.Hidden, coordinator.GetLevelModificationProjection(1).Header.Mode);

            // Level 4 (Barbarian 5): Selector with ONLY Substitution Levels group
            var proj4 = coordinator.GetLevelModificationProjection(4);
            Assert.AreEqual(HeaderModificationMode.Selector, proj4.Header.Mode);
            Assert.IsFalse(proj4.Header.Options.Any(o => o.Kind == HeaderModificationKind.ClassVariant));
            Assert.IsTrue(proj4.Header.Options.Any(o => o.Kind == HeaderModificationKind.SubstitutionLevel && o.GroupLabel == "Substitution Levels" && o.Id == "goliath_barbarian"));

            // Apply Goliath Barbarian at Barbarian 1 & Barbarian 5 -> advisory warning for Human
            int refreshCount = 0;
            coordinator.RefreshRequested += _ => refreshCount++;
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.SubstitutionLevel, "goliath_barbarian");
            coordinator.ApplyHeaderModification(4, HeaderModificationKind.SubstitutionLevel, "goliath_barbarian");
            Assert.AreEqual(2, refreshCount);

            var proj0Sub = coordinator.GetLevelModificationProjection(0);
            Assert.AreEqual(HeaderModificationKind.SubstitutionLevel, proj0Sub.Header.ActiveKind);
            Assert.AreEqual("goliath_barbarian", proj0Sub.Header.ActiveModificationId);
            Assert.AreEqual("Goliath Barbarian", proj0Sub.Header.ActiveDisplayName);
            Assert.AreEqual(1, proj0Sub.Header.ActiveWarnings.Count);
            StringAssert.Contains(proj0Sub.Header.ActiveWarnings[0].Message, "Goliath");

            // Switch to Goliath race -> warning clears
            coordinator.SetRace("Goliath");
            Assert.AreEqual(0, coordinator.GetLevelModificationProjection(0).Header.ActiveWarnings.Count);

            // Switch atomically to Wolf Totem Barbarian at level 0 -> prunes both substitution levels and locks level 5
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.ClassVariant, "wolf_totem_barbarian");
            Assert.AreEqual(0, session.Character.substitutionLevels.Count);
            Assert.AreEqual(HeaderModificationKind.ClassVariant, coordinator.GetLevelModificationProjection(0).Header.ActiveKind);
            Assert.AreEqual(HeaderModificationMode.LockedVariant, coordinator.GetLevelModificationProjection(4).Header.Mode);

            // Switch directly from ClassVariant to SubstitutionLevel at level 0 -> clears variant, applies sub level
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.SubstitutionLevel, "goliath_barbarian");
            Assert.AreEqual(0, session.Character.classVariants.Count);
            Assert.AreEqual(1, session.Character.substitutionLevels.Count);
            Assert.AreEqual(HeaderModificationKind.SubstitutionLevel, coordinator.GetLevelModificationProjection(0).Header.ActiveKind);
            Assert.AreEqual(HeaderModificationMode.Selector, coordinator.GetLevelModificationProjection(4).Header.Mode);

            // Revert to Standard at level 0 -> clears substitution level
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.Standard, null);
            Assert.AreEqual(0, session.Character.substitutionLevels.Count);
            Assert.AreEqual(HeaderModificationKind.Standard, coordinator.GetLevelModificationProjection(0).Header.ActiveKind);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void RightPaneHeaderBar_RendersGroupedOptionsAtLevel1_SubOnlyAtLevel5_AndShowsInlineAdvisoryWarningBadge() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.RacesMap["Goliath"] = new Race { Name = "Goliath" };

            var character = new Character {
                race = "Human",
                classLevels = Enumerable.Repeat("Barbarian", 5).ToList()
            };
            ICharacterSession session = new CharacterSession(character, catalog);

            using var host = new System.Windows.Forms.Panel { Size = new System.Drawing.Size(1100, 700) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);
            tabControl.BindSession(session);

            var rightHeader = tabControl.RightPaneHeaderBar;

            // Level 0 (Barbarian 1): grouped Class Variants + Substitution Levels visible, warning badge hidden
            tabControl.Coordinator.SelectLevel(0);
            Assert.IsTrue(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsFalse(rightHeader.HeaderModificationWarningBadge.Visible);

            var items0 = rightHeader.HeaderModificationSelector.Items.Cast<object>().ToList();
            Assert.IsTrue(items0.Any(i => i is HeaderModificationGroupHeader gh && gh.Label == "Class Variants"));
            Assert.IsTrue(items0.Any(i => i is HeaderModificationGroupHeader gh && gh.Label == "Substitution Levels"));

            // Select Goliath Barbarian at level 0 -> persists substitution level & shows inline ⚠ warning badge for Human
            int subIdx0 = items0.FindIndex(i => i is HeaderModificationOption opt &&
                opt.Kind == HeaderModificationKind.SubstitutionLevel && opt.Id == "goliath_barbarian");
            Assert.IsTrue(subIdx0 >= 0, "Expected Goliath Barbarian in grouped level 1 selector.");
            rightHeader.HeaderModificationSelector.SelectedIndex = subIdx0;

            Assert.AreEqual("goliath_barbarian", session.Character.substitutionLevels[ProgressionSlotKey.Class("Barbarian", 1)]);
            Assert.IsTrue(rightHeader.HeaderModificationWarningBadge.Visible);
            StringAssert.Contains(rightHeader.HeaderModificationWarningBadge.Text, "⚠");
            StringAssert.Contains(rightHeader.HeaderModificationWarningBadge.Text, "Goliath");

            // Level 1 (Barbarian 2): no variants or substitution levels -> selector & badge hidden
            tabControl.Coordinator.SelectLevel(1);
            Assert.IsFalse(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsFalse(rightHeader.HeaderModificationWarningBadge.Visible);

            // Level 4 (Barbarian 5): Substitution Levels group ONLY (no Class Variants group)
            tabControl.Coordinator.SelectLevel(4);
            Assert.IsTrue(rightHeader.HeaderModificationSelector.Visible);
            var items4 = rightHeader.HeaderModificationSelector.Items.Cast<object>().ToList();
            Assert.IsFalse(items4.Any(i => i is HeaderModificationGroupHeader gh && gh.Label == "Class Variants"));
            Assert.IsTrue(items4.Any(i => i is HeaderModificationGroupHeader gh && gh.Label == "Substitution Levels"));

            // Select Goliath Barbarian at level 4 -> badge shown for Human
            int subIdx4 = items4.FindIndex(i => i is HeaderModificationOption opt &&
                opt.Kind == HeaderModificationKind.SubstitutionLevel && opt.Id == "goliath_barbarian");
            Assert.IsTrue(subIdx4 >= 0, "Expected Goliath Barbarian in level 5 selector.");
            rightHeader.HeaderModificationSelector.SelectedIndex = subIdx4;
            Assert.IsTrue(rightHeader.HeaderModificationWarningBadge.Visible);

            // Change race to Goliath -> inline warning badge hides
            tabControl.Coordinator.SetRace("Goliath");
            Assert.IsFalse(rightHeader.HeaderModificationWarningBadge.Visible);

            // Switch to Skills mode -> selector and warning badge hidden
            tabControl.Coordinator.SetRace("Human");
            Assert.IsTrue(rightHeader.HeaderModificationWarningBadge.Visible);
            rightHeader.SkillsModeButton.PerformClick();
            Assert.IsFalse(rightHeader.HeaderModificationSelector.Visible);
            Assert.IsFalse(rightHeader.HeaderModificationWarningBadge.Visible);
        }

        [TestMethod]
        public void PrerequisiteSet_AlignmentPrerequisites_WarnsWhenUnmetAndClearsWhenSatisfied() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.SubstitutionLevelsMap["lawful_sub"] = new SubstitutionLevelSet(
                id: "lawful_sub",
                name: "Lawful Sub",
                baseClass: "Barbarian",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""alignment"",""rule"":""Lawful""}]")),
                levels: new[] { new SubstitutionLevelEntry(level: 1) });
            catalog.SubstitutionLevelsMap["non_chaotic_sub"] = new SubstitutionLevelSet(
                id: "non_chaotic_sub",
                name: "Non-Chaotic Sub",
                baseClass: "Barbarian",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""alignment"",""rule"":""any non-chaotic""}]")),
                levels: new[] { new SubstitutionLevelEntry(level: 1) });
            catalog.SubstitutionLevelsMap["non_good_sub"] = new SubstitutionLevelSet(
                id: "non_good_sub",
                name: "Non-Good Sub",
                baseClass: "Barbarian",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""alignment"",""rule"":""any non-good""}]")),
                levels: new[] { new SubstitutionLevelEntry(level: 1) });
            catalog.SubstitutionLevelsMap["cg_sub"] = new SubstitutionLevelSet(
                id: "cg_sub",
                name: "Chaotic Good Sub",
                baseClass: "Barbarian",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""alignment"",""rule"":""Chaotic Good""}]")),
                levels: new[] { new SubstitutionLevelEntry(level: 1) });

            var character = new Character {
                alignment = "",
                classLevels = new List<string> { "Barbarian" }
            };
            var session = new CharacterSession(character, catalog);
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);

            IReadOnlyList<ValidationWarning> Validate(string modId) =>
                session.ValidateProgressionChoice(new ProgressionChoiceContext(
                    ProgressionChoiceDomain.ClassModification,
                    modId,
                    acquisitionLevel: 1,
                    slot: slot1));

            // Empty alignment warns on alignment prerequisites (not treated as a feat)
            var emptyWarnings = Validate("lawful_sub");
            Assert.AreEqual(1, emptyWarnings.Count);
            StringAssert.Contains(emptyWarnings[0].Message, "Alignment");
            Assert.IsFalse(emptyWarnings[0].Message.Contains("feat"), "Alignment prerequisite must not fall through to feat warning.");

            // Chaotic Good satisfies cg_sub, fails lawful_sub, non_chaotic_sub, non_good_sub
            session.SetIdentity("", "Chaotic Good", "", "");
            Assert.AreEqual(0, Validate("cg_sub").Count);
            Assert.AreEqual(1, Validate("lawful_sub").Count);
            Assert.AreEqual(1, Validate("non_chaotic_sub").Count);
            Assert.AreEqual(1, Validate("non_good_sub").Count);

            // Lawful Neutral (abbreviated "LN") satisfies lawful_sub, non_chaotic_sub, non_good_sub; fails cg_sub
            session.SetIdentity("", "LN", "", "");
            Assert.AreEqual(0, Validate("lawful_sub").Count);
            Assert.AreEqual(0, Validate("non_chaotic_sub").Count);
            Assert.AreEqual(0, Validate("non_good_sub").Count);
            Assert.AreEqual(1, Validate("cg_sub").Count);
        }

        // Source: Races of Stone, pp. 150-151
        [TestMethod]
        public void BuildTabCoordinator_HeaderModificationOptions_ExposeFormattedPrerequisitesAndValidateVariant() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            catalog.ClassVariantsMap["gated_barbarian"] = new ClassVariant(
                id: "gated_barbarian",
                name: "Gated Barbarian",
                baseClass: "Barbarian",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""alignment"",""rule"":""Chaotic""}]")));

            var character = new Character {
                race = "Human",
                alignment = "Lawful Good",
                classLevels = new List<string> { "Barbarian" }
            };
            ICharacterSession session = new CharacterSession(character, catalog);
            var coordinator = new BuildTabCoordinator(session);

            var proj = coordinator.GetLevelModificationProjection(0);
            var goliathOpt = proj.Header.Options.Single(o => o.Id == "goliath_barbarian");
            Assert.AreEqual("Race: Goliath", goliathOpt.PrerequisiteText);

            var gatedVariantOpt = proj.Header.Options.Single(o => o.Id == "gated_barbarian");
            Assert.AreEqual("Alignment: Chaotic", gatedVariantOpt.PrerequisiteText);

            var wolfOpt = proj.Header.Options.Single(o => o.Id == "wolf_totem_barbarian");
            Assert.AreEqual("", wolfOpt.PrerequisiteText);

            // Applying gated_barbarian surfaces active prerequisite warning
            coordinator.ApplyHeaderModification(0, HeaderModificationKind.ClassVariant, "gated_barbarian");
            var projAfter = coordinator.GetLevelModificationProjection(0);
            Assert.AreEqual(1, projAfter.Header.ActiveWarnings.Count);
            StringAssert.Contains(projAfter.Header.ActiveWarnings[0].Message, "Alignment: Chaotic");
        }
    }
}
