using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Prerequisites;
using PlayMore35.Rules;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class FeatureModificationTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        // Source: Complete Champion, p. 46
        [TestMethod]
        public void Catalog_LoadsSpiritualTotemAcfWithChoiceBearingFeature() {
            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("spiritual_totem", out var mod));
            Assert.AreEqual("spiritual totem", mod.Name);
            Assert.IsFalse(mod.IsFeatureVariant);
            CollectionAssert.Contains(mod.Classes.ToList(), "Barbarian");
            CollectionAssert.Contains(mod.Levels.ToList(), 1);
            CollectionAssert.AreEqual(new[] { "fast movement" }, mod.ReplacesFeatures.ToList());
            Assert.AreEqual(1, mod.AddsFeatures.Count);

            var gained = mod.AddsFeatures[0];
            Assert.AreEqual("Spiritual Totem", gained.Id);
            Assert.AreEqual(1, gained.Choices.Count);
            Assert.AreEqual("totem", gained.Choices[0].Id);
            CollectionAssert.AreEquivalent(
                new[] { "Bear Totem", "Eagle Totem", "Fox Totem", "Lion Totem", "Wolf Totem" },
                gained.Choices[0].Options.ToList());

            // Lossless JSON round-trip
            var roundTripped = new FeatureModification((JObject)mod.ToJson());
            Assert.AreEqual(mod.Id, roundTripped.Id);
            Assert.AreEqual(mod.IsFeatureVariant, roundTripped.IsFeatureVariant);
            CollectionAssert.AreEqual(mod.ReplacesFeatures.ToList(), roundTripped.ReplacesFeatures.ToList());
            CollectionAssert.AreEqual(
                mod.AddsFeatures[0].Choices[0].Options.ToList(),
                roundTripped.AddsFeatures[0].Choices[0].Options.ToList());
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void Catalog_LoadsWhirlingFrenzyCfvForBarbarianLevel1() {
            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("whirling_frenzy", out var mod));
            Assert.AreEqual("whirling frenzy", mod.Name);
            Assert.IsTrue(mod.IsFeatureVariant);
            CollectionAssert.Contains(mod.Classes.ToList(), "Barbarian");
            CollectionAssert.Contains(mod.Levels.ToList(), 1);
            CollectionAssert.AreEqual(new[] { "Rage 1" }, mod.ReplacesFeatures.ToList());
            Assert.AreEqual(1, mod.AddsFeatures.Count);
            Assert.AreEqual("Whirling Frenzy", mod.AddsFeatures[0].Id);
        }

        [TestMethod]
        public void Character_FeatureModifications_RoundTripInOrderAndSliceByLevel() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            character.classLevels.Add("Barbarian");
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);
            var slot2 = ProgressionSlotKey.Class("Barbarian", 2);

            character.featureModifications.Add(new FeatureModificationAssignment(slot1, "spiritual_totem"));
            character.featureModifications.Add(new FeatureModificationAssignment(slot1, "whirling_frenzy"));
            character.featureModifications.Add(new FeatureModificationAssignment(slot2, "second_level_acf"));

            var roundTripped = new Character((JObject)character.ToJson());
            Assert.AreEqual(3, roundTripped.featureModifications.Count);
            Assert.AreEqual(slot1, roundTripped.featureModifications[0].Slot);
            Assert.AreEqual("spiritual_totem", roundTripped.featureModifications[0].ModificationId);
            Assert.AreEqual(slot1, roundTripped.featureModifications[1].Slot);
            Assert.AreEqual("whirling_frenzy", roundTripped.featureModifications[1].ModificationId);
            Assert.AreEqual(slot2, roundTripped.featureModifications[2].Slot);
            Assert.AreEqual("second_level_acf", roundTripped.featureModifications[2].ModificationId);

            IReadOnlyCharacter readOnly = new ReadOnlyCharacter(roundTripped);
            Assert.AreEqual(3, readOnly.featureModifications.Count);

            var sliced = LevelSnapshotSlicer.Slice(new PhysicalState(roundTripped), SharedCatalog, level: 1);
            Assert.AreEqual(2, sliced.Character.featureModifications.Count);
            Assert.AreEqual("spiritual_totem", sliced.Character.featureModifications[0].ModificationId);
            Assert.AreEqual("whirling_frenzy", sliced.Character.featureModifications[1].ModificationId);
        }

        // Source: Complete Champion, p. 46
        [TestMethod]
        public void Resolver_Stage3_SpiritualTotemReplacesFastMovementWithoutCountsAs() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var slot = ProgressionSlotKey.Class("Barbarian", 1);
            character.featureModifications.Add(new FeatureModificationAssignment(slot, "spiritual_totem"));

            var resolved = ClassModificationResolver.Resolve(character, SharedCatalog);
            var lvl = resolved.GetLevel(0);

            Assert.IsFalse(resolved.HasFeature("fast movement"));
            Assert.IsTrue(resolved.HasFeature("Spiritual Totem"));
            var totem = lvl.Features.Single(f => f.Feature.Id == "Spiritual Totem");
            Assert.AreEqual("spiritual_totem", totem.SourceModificationId);
            Assert.AreEqual("spiritual totem", totem.SourceModificationName);
            Assert.IsFalse(totem.IsFeatureVariant);
            Assert.IsTrue(totem.CanRestore);
            CollectionAssert.AreEqual(new[] { "fast movement" }, totem.ReplacedFeatureNames.ToList());
            Assert.AreEqual(0, totem.CountsAsFeatureIds.Count);
            Assert.AreEqual(0, resolved.InvalidatedEntries.Count);
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void Resolver_Stage4_WhirlingFrenzyReplacesRageAndCountsAsRage() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var slot = ProgressionSlotKey.Class("Barbarian", 1);
            character.featureModifications.Add(new FeatureModificationAssignment(slot, "whirling_frenzy"));

            var resolved = ClassModificationResolver.Resolve(character, SharedCatalog);
            var lvl = resolved.GetLevel(0);

            Assert.IsTrue(resolved.HasFeature("Whirling Frenzy"));
            Assert.IsTrue(resolved.HasFeature("Rage 1"));
            Assert.IsTrue(resolved.HasFeature("rage"));
            var wf = lvl.Features.Single(f => f.Feature.Id == "Whirling Frenzy");
            Assert.AreEqual("whirling_frenzy", wf.SourceModificationId);
            Assert.IsTrue(wf.IsFeatureVariant);
            Assert.IsTrue(wf.CanRestore);
            CollectionAssert.AreEqual(new[] { "rage" }, wf.ReplacedFeatureNames.ToList());
            Assert.IsTrue(wf.CountsAsFeatureIds.Any(id => string.Equals(id, "Rage 1", StringComparison.OrdinalIgnoreCase)));
            Assert.IsTrue(wf.CountsAsFeatureIds.Any(id => string.Equals(id, "rage", StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public void Resolver_Stage3_IterativeChainingAndTransitiveInvalidation() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var baseClass = new CharacterClass(
                name: "ChainClass",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature("Feature A", id: "feat_a") } });
            customCatalog.ClassesMap["ChainClass"] = baseClass;

            var acf1 = new FeatureModification(
                id: "acf_a_to_b",
                name: "Trade A for B",
                isFeatureVariant: false,
                classes: new[] { "ChainClass" },
                levels: new[] { 1 },
                replacesFeatures: new[] { "feat_a" },
                addsFeatures: new[] { new ClassFeature("Feature B", id: "feat_b") });
            var acf2 = new FeatureModification(
                id: "acf_b_to_c",
                name: "Trade B for C",
                isFeatureVariant: false,
                classes: new[] { "ChainClass" },
                levels: new[] { 1 },
                replacesFeatures: new[] { "feat_b" },
                addsFeatures: new[] { new ClassFeature("Feature C", id: "feat_c") });
            var cfvOnC = new FeatureModification(
                id: "cfv_c_to_d",
                name: "Variant C",
                isFeatureVariant: true,
                classes: new[] { "ChainClass" },
                levels: new[] { 1 },
                replacesFeatures: new[] { "feat_c" },
                addsFeatures: new[] { new ClassFeature("Feature D", id: "feat_d") });
            customCatalog.FeatureModificationsMap[acf1.Id] = acf1;
            customCatalog.FeatureModificationsMap[acf2.Id] = acf2;
            customCatalog.FeatureModificationsMap[cfvOnC.Id] = cfvOnC;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("ChainClass");
            var slot = ProgressionSlotKey.Class("ChainClass", 1);

            // Step 1: Apply acf1 -> GetLevelOptions must expose acf2 on newly granted feat_b
            character.featureModifications.Add(new FeatureModificationAssignment(slot, acf1.Id));
            var prog1 = ClassModificationResolver.Resolve(character, customCatalog);
            Assert.IsTrue(prog1.HasFeature("feat_b"));
            var opts1 = ClassModificationResolver.GetLevelOptions(character, customCatalog, prog1, 0);
            Assert.IsTrue(opts1.PerFeatureEligible.ContainsKey("feat_b"));
            CollectionAssert.AreEqual(new[] { acf2.Id }, opts1.PerFeatureEligible["feat_b"].Select(m => m.Id).ToList());

            // Step 2: Chain acf2 + cfvOnC (Stage 4 runs after Stage 3)
            character.featureModifications.Add(new FeatureModificationAssignment(slot, acf2.Id));
            character.featureModifications.Add(new FeatureModificationAssignment(slot, cfvOnC.Id));
            var prog2 = ClassModificationResolver.Resolve(character, customCatalog);
            Assert.IsTrue(prog2.HasFeature("feat_d"));
            Assert.IsTrue(prog2.HasFeature("feat_c"), "CFV on Stage-3 gained feature should count as feat_c.");
            Assert.IsFalse(prog2.HasFeature("feat_a"));
            Assert.AreEqual(0, prog2.InvalidatedEntries.Count);

            // Step 3: Remove acf1 -> both acf2 and cfvOnC must appear in InvalidatedEntries (full transitive cascade)
            character.featureModifications.RemoveAt(0);
            var prog3 = ClassModificationResolver.Resolve(character, customCatalog);
            Assert.IsTrue(prog3.HasFeature("feat_a"));
            Assert.IsFalse(prog3.HasFeature("feat_d"));
            CollectionAssert.AreEqual(
                new[] { acf2.Id, cfvOnC.Id },
                prog3.InvalidatedEntries.Select(e => e.ModificationId).ToList());
            Assert.IsTrue(prog3.InvalidatedEntries.All(e => e.Kind == InvalidatedModificationKind.FeatureModification));
        }

        [TestMethod]
        public void Resolver_PerSlotInstanceIsolation_AndClassAgnosticAcf() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var classA = new CharacterClass(
                name: "EvasiveClassA",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature("Evasion", id: "evasion") } });
            var classB = new CharacterClass(
                name: "EvasiveClassB",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature("Evasion", id: "evasion") } });
            customCatalog.ClassesMap["EvasiveClassA"] = classA;
            customCatalog.ClassesMap["EvasiveClassB"] = classB;

            // Class-agnostic ACF (empty Classes and Levels)
            var agnosticAcf = new FeatureModification(
                id: "spell_reflection_test",
                name: "Spell Reflection",
                isFeatureVariant: false,
                classes: null,
                levels: null,
                replacesFeatures: new[] { "evasion" },
                addsFeatures: new[] { new ClassFeature("Spell Reflection", id: "spell_reflection") });
            customCatalog.FeatureModificationsMap[agnosticAcf.Id] = agnosticAcf;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("EvasiveClassA");
            character.classLevels.Add("EvasiveClassB");

            var slotA = ProgressionSlotKey.Class("EvasiveClassA", 1);
            var slotB = ProgressionSlotKey.Class("EvasiveClassB", 1);

            // Trade Evasion at slotA only; slotB's Evasion remains intact and independently tradeable
            character.featureModifications.Add(new FeatureModificationAssignment(slotA, agnosticAcf.Id));
            var prog = ClassModificationResolver.Resolve(character, customCatalog);

            Assert.IsTrue(prog.GetLevel(0).Features.Any(f => f.Feature.Id == "spell_reflection"));
            Assert.IsFalse(prog.GetLevel(0).Features.Any(f => f.Feature.Id == "evasion"));
            Assert.IsTrue(prog.GetLevel(1).Features.Any(f => f.Feature.Id == "evasion"));
            Assert.IsTrue(prog.HasFeature("evasion"));

            var optsB = ClassModificationResolver.GetLevelOptions(character, customCatalog, prog, 1);
            Assert.IsTrue(optsB.PerFeatureEligible.ContainsKey("evasion"));
            CollectionAssert.AreEqual(new[] { agnosticAcf.Id }, optsB.PerFeatureEligible["evasion"].Select(m => m.Id).ToList());
        }

        // Source: Complete Champion, p. 46
        [TestMethod]
        public void Session_AddAndRemoveSpiritualTotem_PrunesOrphanedClassFeatureChoices() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, SharedCatalog);
            var slot = ProgressionSlotKey.Class("Barbarian", 1);

            session.AddFeatureModification(slot, "spiritual_totem");
            session.SetClassFeatureChoice(slot, "Spiritual Totem", "totem", "Lion Totem");
            Assert.AreEqual("Lion Totem", session.GetClassFeatureChoice(slot, "Spiritual Totem", "totem"));

            // Removing Spiritual Totem must restore fast movement and prune the orphaned totem choice
            session.RemoveFeatureModification(slot, "spiritual_totem");
            Assert.IsTrue(session.ClassProgression.HasFeature("fast movement"));
            Assert.IsFalse(session.ClassProgression.HasFeature("Spiritual Totem"));
            Assert.IsNull(session.GetClassFeatureChoice(slot, "Spiritual Totem", "totem"));
            Assert.AreEqual(0, session.Character.classFeatureChoices.Count);
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void Session_UpstreamSubstitutionLevelRemovesRage_CascadingAutoPrunesWhirlingFrenzy() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, SharedCatalog);
            var slot = ProgressionSlotKey.Class("Barbarian", 1);

            session.AddFeatureModification(slot, "whirling_frenzy");
            Assert.IsTrue(session.ClassProgression.HasFeature("Whirling Frenzy"));
            Assert.AreEqual(1, session.Character.featureModifications.Count);

            // Applying Goliath Barbarian 1 replaces Rage 1 with Mountain Rage -> Whirling Frenzy loses its target and auto-prunes
            session.SetSubstitutionLevel(slot, "goliath_barbarian");
            Assert.AreEqual(0, session.Character.featureModifications.Count);
            Assert.IsFalse(session.ClassProgression.HasFeature("Whirling Frenzy"));
            Assert.IsTrue(session.ClassProgression.HasFeature("Mountain Rage"));

            // Hard-block: attempting to add Whirling Frenzy while Rage 1 is absent throws InvalidOperationException
            Assert.ThrowsException<InvalidOperationException>(() =>
                session.AddFeatureModification(slot, "whirling_frenzy"));
        }

        [TestMethod]
        public void Session_Stage3CascadeAndTemporalPrerequisiteValidation() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var baseClass = new CharacterClass(
                name: "TestPrereqClass",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature("Base Feature", id: "base_feat") } });
            customCatalog.ClassesMap["TestPrereqClass"] = baseClass;

            var prereqAcf = new FeatureModification(
                id: "prereq_acf",
                name: "Arcane Trade",
                isFeatureVariant: false,
                classes: new[] { "TestPrereqClass" },
                levels: new[] { 1 },
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Knowledge (arcana) ranks"",""min"":1}]")),
                replacesFeatures: new[] { "base_feat" },
                addsFeatures: new[] { new ClassFeature("Arcane Benefit", id: "arcane_benefit") });
            var downstreamAcf = new FeatureModification(
                id: "downstream_acf",
                name: "Downstream Trade",
                isFeatureVariant: false,
                classes: new[] { "TestPrereqClass" },
                levels: new[] { 1 },
                replacesFeatures: new[] { "arcane_benefit" },
                addsFeatures: new[] { new ClassFeature("Final Benefit", id: "final_benefit") });
            customCatalog.FeatureModificationsMap[prereqAcf.Id] = prereqAcf;
            customCatalog.FeatureModificationsMap[downstreamAcf.Id] = downstreamAcf;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("TestPrereqClass");
            var session = new CharacterSession(character, customCatalog);
            var slot = ProgressionSlotKey.Class("TestPrereqClass", 1);

            // Advisory temporal prerequisite validation (ADR-0001): warns when unmet, clears when met
            var ctx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                prereqAcf.Id,
                acquisitionLevel: 1,
                slot: slot);
            var warningsBefore = session.ValidateProgressionChoice(ctx);
            Assert.IsTrue(warningsBefore.Count > 0, "Expected advisory warning for missing Knowledge (arcana) 1 rank.");

            session.SetSkillRanks("Knowledge (arcana)", 0, 1);
            var warningsAfter = session.ValidateProgressionChoice(ctx);
            Assert.AreEqual(0, warningsAfter.Count, "Expected zero warnings once Knowledge (arcana) 1 rank is met.");

            // Apply chain, then remove upstream -> downstream auto-prunes in single pass
            session.AddFeatureModification(slot, prereqAcf.Id);
            session.AddFeatureModification(slot, downstreamAcf.Id);
            Assert.AreEqual(2, session.Character.featureModifications.Count);
            Assert.IsTrue(session.ClassProgression.HasFeature("final_benefit"));

            session.RemoveFeatureModification(slot, prereqAcf.Id);
            Assert.AreEqual(0, session.Character.featureModifications.Count);
            Assert.IsTrue(session.ClassProgression.HasFeature("base_feat"));
        }

        // Source: Complete Champion, p. 46; Unearthed Arcana, p. 66
        [TestMethod]
        public void BuildTabCoordinator_ProjectsFeatureDisplayRows_AndRestoresTrades() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, SharedCatalog);
            var coordinator = new BuildTabCoordinator(session);
            coordinator.SelectLevel(0);

            var projBefore = coordinator.GetLevelModificationProjection(0);
            var fastMoveRow = projBefore.Features.Single(f => string.Equals(f.FeatureId, "fast movement", StringComparison.OrdinalIgnoreCase));
            var rageRow = projBefore.Features.Single(f => string.Equals(f.FeatureId, "Rage 1", StringComparison.OrdinalIgnoreCase));
            var illiteracyRow = projBefore.Features.Single(f => string.Equals(f.FeatureId, "illiteracy", StringComparison.OrdinalIgnoreCase));

            Assert.IsTrue(fastMoveRow.CanSwap, "fast movement should have Spiritual Totem eligible.");
            Assert.IsTrue(rageRow.CanSwap, "Rage 1 should have Whirling Frenzy eligible.");
            Assert.IsFalse(illiteracyRow.CanSwap, "illiteracy has no eligible modifications.");
            Assert.IsFalse(fastMoveRow.CanRestore);
            Assert.AreEqual("", fastMoveRow.SubheaderText);

            var slot = ProgressionSlotKey.Class("Barbarian", 1);
            session.AddFeatureModification(slot, "spiritual_totem");
            session.AddFeatureModification(slot, "whirling_frenzy");

            var projAfter = coordinator.GetLevelModificationProjection(0);
            var totemRow = projAfter.Features.Single(f => f.FeatureId == "Spiritual Totem");
            var wfRow = projAfter.Features.Single(f => f.FeatureId == "Whirling Frenzy");

            // ACF omits subheader, shows replaced feature, allows restore, exposes totem choice node
            Assert.AreEqual("", totemRow.SubheaderText);
            Assert.IsTrue(totemRow.CanRestore);
            Assert.IsFalse(totemRow.IsFeatureVariant);
            CollectionAssert.AreEqual(new[] { "fast movement" }, totemRow.ReplacedFeatureNames.ToList());
            Assert.AreEqual(1, totemRow.ChoiceNodes.Count);
            Assert.AreEqual("totem", totemRow.ChoiceNodes[0].Descriptor.Id);

            // CFV shows "Variant rage" subheader and allows restore
            Assert.AreEqual("Variant rage", wfRow.SubheaderText);
            Assert.IsTrue(wfRow.CanRestore);
            Assert.IsTrue(wfRow.IsFeatureVariant);
            CollectionAssert.AreEqual(new[] { "rage" }, wfRow.ReplacedFeatureNames.ToList());

            // RemoveFeatureModification restores fast movement cleanly
            coordinator.RemoveFeatureModification(0, "spiritual_totem");
            var projRestored = coordinator.GetLevelModificationProjection(0);
            Assert.IsTrue(projRestored.Features.Any(f => string.Equals(f.FeatureId, "fast movement", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(projRestored.Features.Any(f => f.FeatureId == "Spiritual Totem"));
        }

        // Source: Complete Champion, p. 46; Unearthed Arcana, p. 66
        [TestMethod]
        public void PickerCoordinator_ClassModificationPicker_AutoAdvancesIntoSpiritualTotemChoiceAndClosesStaleTargets() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, SharedCatalog);
            var tabCoord = new BuildTabCoordinator(session);
            tabCoord.SelectLevel(0);

            using var drawer = new PickerDrawerControl();
            drawer.BindCoordinator(tabCoord);
            using var picker = new PickerCoordinator(tabCoord, drawer, SubsystemUIRegistry.CreateDefault());

            // Open per-feature Swap picker for fast movement -> Spiritual Totem card with "Replaces fast movement"
            picker.OpenClassModificationPicker(0, "fast movement");
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual(PickerTargetKind.ClassModification, picker.ActiveTarget!.Kind);
            Assert.AreEqual(1, drawer.VisibleCardCount);

            // Select Spiritual Totem -> applies ACF and auto-advances directly into OpenClassFeatureChoicePicker for totem!
            drawer.SelectVisibleCard(0);
            Assert.IsTrue(session.ClassProgression.HasFeature("Spiritual Totem"));
            Assert.IsTrue(drawer.Visible, "Drawer should auto-advance to totem choice picker.");
            Assert.AreEqual(PickerTargetKind.ClassFeatureChoice, picker.ActiveTarget!.Kind);
            Assert.AreEqual("Spiritual Totem", picker.ActiveTarget.FeatureId);
            Assert.AreEqual(5, drawer.VisibleCardCount, "All 5 Spiritual Totem options should be visible.");

            // Pick Lion Totem -> commits choice and closes drawer
            drawer.SearchText = "Lion";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);
            Assert.IsFalse(drawer.Visible);
            var slot = ProgressionSlotKey.Class("Barbarian", 1);
            Assert.AreEqual("Lion Totem", session.GetClassFeatureChoice(slot, "Spiritual Totem", "totem"));

            // Open Swap picker for Rage 1 -> verify clean title/subheader -> apply Goliath Barbarian 1 upstream -> stale target auto-closes!
            picker.OpenClassModificationPicker(0, "Rage 1");
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual("Swap rage", drawer.TitleText);
            var whirlingCard = FindControlsOfType<DetailedOptionCard>(drawer).Single(c => c.Visible);
            Assert.AreEqual("Variant rage", whirlingCard.MetadataText);
            tabCoord.ApplyHeaderModification(0, HeaderModificationKind.SubstitutionLevel, "goliath_barbarian");
            Assert.IsFalse(drawer.Visible, "Stale ClassModification picker should auto-close when target feature disappears.");
            Assert.IsNull(picker.ActiveTarget);
        }

        [TestMethod]
        public void PickerCoordinator_ClassModificationPicker_HideInvalidFiltersPrerequisiteGatedAcfs() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var baseClass = new CharacterClass(
                name: "FilterClass",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature("Core Feature", id: "core_feat") } });
            customCatalog.ClassesMap["FilterClass"] = baseClass;

            var validAcf = new FeatureModification(
                id: "valid_acf",
                name: "Open Trade",
                classes: new[] { "FilterClass" },
                levels: new[] { 1 },
                replacesFeatures: new[] { "core_feat" },
                addsFeatures: new[] { new ClassFeature("Open Benefit", id: "open_benefit") });
            var gatedAcf = new FeatureModification(
                id: "gated_acf",
                name: "Gated Trade",
                classes: new[] { "FilterClass" },
                levels: new[] { 1 },
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Knowledge (arcana) ranks"",""min"":1}]")),
                replacesFeatures: new[] { "core_feat" },
                addsFeatures: new[] { new ClassFeature("Gated Benefit", id: "gated_benefit") });
            customCatalog.FeatureModificationsMap[validAcf.Id] = validAcf;
            customCatalog.FeatureModificationsMap[gatedAcf.Id] = gatedAcf;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("FilterClass");
            var session = new CharacterSession(character, customCatalog);
            var tabCoord = new BuildTabCoordinator(session);
            tabCoord.SelectLevel(0);

            using var drawer = new PickerDrawerControl();
            drawer.BindCoordinator(tabCoord);
            using var picker = new PickerCoordinator(tabCoord, drawer, SubsystemUIRegistry.CreateDefault());

            picker.OpenClassModificationPicker(0, "core_feat");
            Assert.IsTrue(drawer.HideInvalidChoices);
            Assert.AreEqual(1, drawer.VisibleCardCount, "Hide invalid should filter out unmet prerequisite ACF.");

            drawer.HideInvalidChoices = false;
            Assert.AreEqual(2, drawer.VisibleCardCount, "Unchecking Hide invalid should reveal prerequisite-gated ACF.");
        }

        // Source: Complete Champion, p. 46; Unearthed Arcana, p. 66
        [TestMethod]
        public void LevelDetailsControl_UnifiedClassFeatureSlotCard_SwapRestoreStrikethroughDiffAndCfvSubheader() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian");
            var session = new CharacterSession(character, SharedCatalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            // All Barbarian 1 features (passive + swappable) render through unified ClassFeatureSlotCard
            Assert.AreEqual(3, details.ClassFeatureSlotCards.Count);
            var fastMoveCard = details.ClassFeatureSlotCards.Single(c => string.Equals(c.Row.FeatureId, "fast movement", StringComparison.OrdinalIgnoreCase));
            var rageCard = details.ClassFeatureSlotCards.Single(c => string.Equals(c.Row.FeatureId, "Rage 1", StringComparison.OrdinalIgnoreCase));
            var illiteracyCard = details.ClassFeatureSlotCards.Single(c => string.Equals(c.Row.FeatureId, "illiteracy", StringComparison.OrdinalIgnoreCase));

            Assert.IsNotNull(fastMoveCard.SwapButton, "fast movement card should show inline ⇄ Swap trigger.");
            Assert.IsNull(fastMoveCard.RestoreButton, "Unswapped feature should not show ↩ restore.");
            Assert.IsNotNull(rageCard.SwapButton, "rage card should show inline ⇄ Swap trigger.");
            Assert.IsNull(illiteracyCard.SwapButton, "illiteracy has no eligible trades so Swap is omitted.");

            // Click ⇄ Swap on fast movement -> opens Docked Picker -> select Spiritual Totem -> auto-advances to totem choice
            fastMoveCard.SwapButton!.PerformClick();
            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(fastMoveCard.Chrome.IsActiveTarget);
            drawer.SelectVisibleCard(0);

            // Drawer auto-advanced to totem choice; select Lion Totem
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "Lion";
            drawer.SelectVisibleCard(0);
            Assert.IsFalse(drawer.Visible);

            // Verify Spiritual Totem card: strikethrough diff header, omitted ACF subheader, ↩ restore, inline choice pill
            var totemCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "Spiritual Totem");
            Assert.AreEqual("fast movement", totemCard.ReplacedHeaderText);
            Assert.AreEqual("spiritual totem", totemCard.TitleText);
            Assert.AreEqual("", totemCard.SubheaderText, "ACF cards must omit subheader.");
            Assert.IsNotNull(totemCard.RestoreButton);
            Assert.AreEqual(1, totemCard.SubChoiceNodes.Count);
            Assert.AreEqual("Lion Totem", totemCard.SubChoiceNodes[0].State.Value);

            // Click ⇄ Swap on Rage 1 -> select Whirling Frenzy CFV
            var refreshedRageCard = details.ClassFeatureSlotCards.Single(c => string.Equals(c.Row.FeatureId, "Rage 1", StringComparison.OrdinalIgnoreCase));
            refreshedRageCard.SwapButton!.PerformClick();
            Assert.IsTrue(drawer.Visible);
            drawer.SelectVisibleCard(0);
            Assert.IsFalse(drawer.Visible);

            var wfCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "Whirling Frenzy");
            Assert.AreEqual("rage", wfCard.ReplacedHeaderText);
            Assert.AreEqual("whirling frenzy", wfCard.TitleText);
            Assert.AreEqual("Variant rage", wfCard.SubheaderText, "CFV card must show pill-free 'Variant <feature>' subheader.");
            Assert.IsNotNull(wfCard.RestoreButton);

            // Click ↩ restore on Spiritual Totem -> restores fast movement and prunes totem choice
            var refreshedTotemCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "Spiritual Totem");
            refreshedTotemCard.RestoreButton!.PerformClick();
            Assert.IsTrue(details.ClassFeatureSlotCards.Any(c => string.Equals(c.Row.FeatureId, "fast movement", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(details.ClassFeatureSlotCards.Any(c => c.Row.FeatureId == "Spiritual Totem"));
            Assert.AreEqual(0, session.Character.classFeatureChoices.Count);
        }

        [TestMethod]
        public void ClassFeatureSlotCard_ShowsAdvisoryWarningBadgeWhenAppliedModificationHasUnmetPrerequisite() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var baseClass = new CharacterClass(
                name: "WarnClass",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature("Base Ability", id: "base_ab") } });
            customCatalog.ClassesMap["WarnClass"] = baseClass;

            var gatedAcf = new FeatureModification(
                id: "warn_acf",
                name: "Arcane Replacement",
                classes: new[] { "WarnClass" },
                levels: new[] { 1 },
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Knowledge (arcana) ranks"",""min"":1}]")),
                replacesFeatures: new[] { "base_ab" },
                addsFeatures: new[] { new ClassFeature("Arcane Gift", id: "arcane_gift") });
            customCatalog.FeatureModificationsMap[gatedAcf.Id] = gatedAcf;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("WarnClass");
            var session = new CharacterSession(character, customCatalog);
            session.AddFeatureModification(ProgressionSlotKey.Class("WarnClass", 1), gatedAcf.Id);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var card = tabControl.LevelDetailsControl.ClassFeatureSlotCards.Single();
            Assert.IsTrue(card.Chrome.WarningBadge != null && card.Chrome.WarningBadge.Visible,
                "Expected advisory ⚠ Warning Badge for unmet prerequisite on applied ACF.");
            Assert.AreEqual("⚠", card.Chrome.WarningBadge!.Text);
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void WhirlingFrenzy_CountsAsRage_SatisfiesProductionPrerequisiteEvaluator() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var ragePrereqClass = new CharacterClass(
                name: "RagePrereqPrC",
                hitDie: 10,
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""feature"",""name"":""Rage""}]")));
            var explicitFeaturePrereqClass = new CharacterClass(
                name: "ExplicitRagePrC",
                hitDie: 10,
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""feature"",""name"":""Rage""}]")));
            customCatalog.ClassesMap[ragePrereqClass.Name] = ragePrereqClass;
            customCatalog.ClassesMap[explicitFeaturePrereqClass.Name] = explicitFeaturePrereqClass;

            // Fighter without Rage fails both prerequisites
            var fighterChar = new Character {
                classLevels = new List<string> { "Fighter", "Fighter" }
            };
            var fighterSession = new CharacterSession(fighterChar, customCatalog);
            Assert.AreEqual(1, fighterSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class, "RagePrereqPrC", acquisitionLevel: 2)).Count);
            Assert.AreEqual(1, fighterSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class, "ExplicitRagePrC", acquisitionLevel: 2)).Count);

            // Barbarian with Whirling Frenzy CFV counts as having Rage through production evaluator
            var barbChar = new Character {
                classLevels = new List<string> { "Barbarian", "Barbarian" }
            };
            var barbSession = new CharacterSession(barbChar, customCatalog);
            barbSession.AddFeatureModification(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy");

            Assert.IsTrue(barbSession.ClassProgression.HasFeature("Whirling Frenzy"));
            Assert.IsTrue(barbSession.ClassProgression.HasFeature("Rage"));

            var bareWarnings = barbSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class, "RagePrereqPrC", acquisitionLevel: 2));
            var explicitWarnings = barbSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class, "ExplicitRagePrC", acquisitionLevel: 2));
            Assert.AreEqual(0, bareWarnings.Count, "Whirling Frenzy must satisfy bare 'Rage' prerequisite.");
            Assert.AreEqual(0, explicitWarnings.Count, "Whirling Frenzy must satisfy 'feature: Rage' prerequisite.");
        }

        // Source: Dragon Magic, p. 12
        [TestMethod]
        public void PickerCoordinator_ClassModificationAndClassPickers_RenderFormattedPrerequisites() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            customCatalog.ClassesMap["PrestigeChampion"] = new CharacterClass(
                name: "PrestigeChampion",
                hitDie: 10,
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Base attack bonus"",""min"":6}]")));

            var classChoiceDesc = new ChoiceDescriptor(
                id: "target_class",
                label: "Choose Class",
                domain: "CharacterClasses");
            customCatalog.ClassesMap["HostClass"] = new CharacterClass(
                name: "HostClass",
                hitDie: 8,
                classFeatures: new[] {
                    new[] {
                        new ClassFeature(new JObject {
                            ["name"] = "Class Affinity",
                            ["choices"] = new JArray { classChoiceDesc.ToJson() }
                        })
                    }
                });

            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter", "PrestigeChampion", "HostClass" }
            };
            ICharacterSession session = new CharacterSession(character, customCatalog);
            var tabCoord = new BuildTabCoordinator(session);

            using var drawer = new PickerDrawerControl();
            drawer.BindCoordinator(tabCoord);
            using var picker = new PickerCoordinator(tabCoord, drawer, SubsystemUIRegistry.CreateDefault());

            // 1. ACF top-strip picker for Fighter 1 -> Dragonscale Husk renders FormatDisplay() prerequisites
            tabCoord.SelectLevel(0);
            picker.OpenClassModificationPicker(0);
            drawer.HideInvalidChoices = false;
            var dragonscaleCard = FindControlsOfType<DetailedOptionCard>(drawer)
                .Single(c => string.Equals(c.TitleText, "dragonscale husk", StringComparison.OrdinalIgnoreCase));
            StringAssert.Contains(dragonscaleCard.DescriptionText, "Prerequisites: Subtype: Dragonblood");

            // 2. CharacterClasses choice picker -> PrestigeChampion card renders FormatDisplay() prerequisites
            tabCoord.SelectLevel(2);
            picker.OpenClassFeatureChoicePicker(2, ProgressionSlotKey.Class("HostClass", 1), "Class Affinity", classChoiceDesc);
            var prcCard = FindControlsOfType<SimpleOptionCard>(drawer)
                .Single(c => string.Equals(c.TitleText, "PrestigeChampion", StringComparison.OrdinalIgnoreCase));
            StringAssert.Contains(prcCard.SubtitleText, "Base attack bonus +6");
        }

        private static List<T> FindControlsOfType<T>(Control root) where T : Control {
            var results = new List<T>();
            void Visit(Control ctrl) {
                foreach (Control child in ctrl.Controls) {
                    if (child is T match) {
                        results.Add(match);
                    }
                    Visit(child);
                }
            }
            Visit(root);
            return results;
        }
    }
}
