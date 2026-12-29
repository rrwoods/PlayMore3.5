using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class DeferredModificationAndReservedFeatTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void Catalog_WhirlingFrenzyDeclaresDeferredIndomitableWillReplacementAndRoundTrips() {
            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("whirling_frenzy", out var mod));
            Assert.IsTrue(mod.IsFeatureVariant);
            Assert.AreEqual(1, mod.DeferredReplacements.Count);

            var deferred = mod.DeferredReplacements[0];
            Assert.AreEqual(14, deferred.TargetClassLevel);
            Assert.AreEqual("indomitable will", deferred.ReplacesFeature);
            Assert.AreEqual(1, deferred.AddsFeatures.Count);
            Assert.AreEqual("Evasion (Whirling Frenzy)", deferred.AddsFeatures[0].Id);

            var roundTripped = new FeatureModification((JObject)mod.ToJson());
            Assert.AreEqual(1, roundTripped.DeferredReplacements.Count);
            Assert.AreEqual(14, roundTripped.DeferredReplacements[0].TargetClassLevel);
            Assert.AreEqual("indomitable will", roundTripped.DeferredReplacements[0].ReplacesFeature);
            Assert.AreEqual("Evasion (Whirling Frenzy)", roundTripped.DeferredReplacements[0].AddsFeatures[0].Id);
        }

        // Source: Unearthed Arcana, pp. 61, 63
        [TestMethod]
        public void Catalog_LoadsShadowShaperAndSocialProficiencyAsFutureOnlyTopStripAcfsAndRoundTrips() {
            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("shadow_shaper", out var shadow));
            Assert.AreEqual("Shadow Shaper", shadow.Name);
            Assert.IsFalse(shadow.IsFeatureVariant);
            Assert.IsTrue(shadow.IsTopStripTrade);
            CollectionAssert.AreEqual(new[] { "Wizard" }, shadow.Classes.ToList());
            CollectionAssert.AreEqual(new[] { 1 }, shadow.Levels.ToList());
            CollectionAssert.AreEqual(new[] { "Hide" }, shadow.AddsClassSkills.ToList());
            CollectionAssert.AreEqual(
                new[] { 5, 10, 15, 20 },
                shadow.DeferredReplacements.Select(d => d.TargetClassLevel).ToList());
            Assert.IsTrue(shadow.DeferredReplacements.All(d =>
                string.Equals(d.ReplacesFeature, "bonus feat", StringComparison.OrdinalIgnoreCase)));

            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("social_proficiency", out var social));
            Assert.AreEqual("Social Proficiency", social.Name);
            Assert.IsFalse(social.IsFeatureVariant);
            Assert.IsTrue(social.IsTopStripTrade);
            CollectionAssert.AreEqual(new[] { "Wizard" }, social.Classes.ToList());
            CollectionAssert.AreEqual(new[] { 1 }, social.Levels.ToList());
            CollectionAssert.AreEqual(
                new[] { "Bluff", "Diplomacy", "Gather Information", "Intimidate", "Sense Motive" },
                social.AddsClassSkills.ToList());
            CollectionAssert.AreEqual(
                new[] { 5, 10, 15, 20 },
                social.DeferredReplacements.Select(d => d.TargetClassLevel).ToList());
            Assert.IsTrue(social.DeferredReplacements.All(d =>
                string.Equals(d.ReplacesFeature, "bonus feat", StringComparison.OrdinalIgnoreCase)));

            var roundTripped = new FeatureModification((JObject)shadow.ToJson());
            Assert.AreEqual(4, roundTripped.DeferredReplacements.Count);
            Assert.AreEqual(5, roundTripped.DeferredReplacements[0].TargetClassLevel);
        }

        private static FakeRulesCatalog CreateWizardCatalog() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            var levelFeatures = new List<ClassFeature[]>();
            for (int lvl = 1; lvl <= 20; lvl++) {
                if (lvl == 1) {
                    levelFeatures.Add(new[] {
                        new ClassFeature("summon familiar", id: "summon familiar"),
                        new ClassFeature("Scribe Scroll", id: "scribe scroll")
                    });
                } else if (lvl == 5 || lvl == 10 || lvl == 15 || lvl == 20) {
                    levelFeatures.Add(new[] {
                        new ClassFeature("bonus feat", id: $"Wizard {lvl}", bonusFeat: true)
                    });
                } else {
                    levelFeatures.Add(Array.Empty<ClassFeature>());
                }
            }

            catalog.ClassesMap["Wizard"] = new CharacterClass(
                name: "Wizard",
                hitDie: 4,
                skillPoints: 2,
                classSkills: new[] { "Concentration", "Craft", "Decipher Script", "Knowledge (arcana)", "Profession", "Spellcraft" },
                classFeatures: levelFeatures);

            return catalog;
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void Resolver_WhirlingFrenzyReservesAndReplacesIndomitableWillAt14WithEmptyCountsAsAndUndoRestores() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            var earlyConflict = new FeatureModification(
                id: "early_will_conflict",
                name: "Early Will Conflict",
                classes: new[] { "Barbarian" },
                levels: new[] { 1 },
                deferredReplacements: new[] {
                    new DeferredFeatureReplacement(14, "indomitable will")
                });
            var level14Trade = new FeatureModification(
                id: "level14_will_trade",
                name: "Level 14 Will Trade",
                classes: new[] { "Barbarian" },
                levels: new[] { 14 },
                replacesFeatures: new[] { "indomitable will" },
                addsFeatures: new[] { new ClassFeature("Iron Resolve", id: "Iron Resolve") });
            catalog.FeatureModificationsMap[earlyConflict.Id] = earlyConflict;
            catalog.FeatureModificationsMap[level14Trade.Id] = level14Trade;

            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 14; i++) {
                character.classLevels.Add("Barbarian");
            }
            var session = new CharacterSession(character, catalog);
            var slot1 = ProgressionSlotKey.Class("Barbarian", 1);
            var slot14 = ProgressionSlotKey.Class("Barbarian", 14);

            // Before Whirling Frenzy, Barbarian 14 has Indomitable Will and level14Trade is eligible
            Assert.IsTrue(session.ClassProgression.HasFeature("indomitable will"));
            Assert.IsTrue(session.GetLevelModificationOptions(13).PerFeatureEligible.TryGetValue("indomitable will", out var beforeMods));
            Assert.IsTrue(beforeMods.Any(m => m.Id == "level14_will_trade"));

            // Apply Whirling Frenzy at Barbarian 1
            session.AddFeatureModification(slot1, "whirling_frenzy");

            // ActiveReservations immediately records (Barbarian, 14, indomitable will)
            Assert.AreEqual(1, session.ClassProgression.ActiveReservations.Count);
            var res = session.ClassProgression.ActiveReservations[0];
            Assert.AreEqual("Barbarian", res.BaseClassName);
            Assert.AreEqual(14, res.TargetClassLevel);
            Assert.AreEqual("indomitable will", res.FeatureId);
            Assert.AreEqual("whirling_frenzy", res.SourceModificationId);
            Assert.AreEqual(slot1, res.SourceSlot);

            // Early-level conflict targeting the same future feature is hard-blocked
            Assert.IsFalse(session.GetLevelModificationOptions(0).TopStripEligible.Any(m => m.Id == "early_will_conflict"));
            Assert.ThrowsException<InvalidOperationException>(() =>
                session.AddFeatureModification(slot1, "early_will_conflict"));

            // Level 14 Indomitable Will is suppressed and replaced by Evasion (Whirling Frenzy) with EMPTY CountsAs
            Assert.IsFalse(session.ClassProgression.HasFeature("indomitable will"),
                "Deferred replacement must NOT count as Indomitable Will.");
            Assert.IsTrue(session.ClassProgression.HasFeature("Evasion (Whirling Frenzy)"));
            Assert.IsTrue(session.ClassProgression.HasFeature("Rage 1"),
                "Primary acquisition-level Whirling Frenzy still counts as Rage.");

            var lv14 = session.ClassProgression.GetLevel(13);
            var evasion = lv14.Features.Single(f => f.Feature.Id == "Evasion (Whirling Frenzy)");
            Assert.AreEqual(0, evasion.CountsAsFeatureIds.Count);
            Assert.IsTrue(evasion.IsDeferred);
            Assert.IsFalse(evasion.CanRestore);
            Assert.AreEqual("whirling_frenzy", evasion.SourceModificationId);
            Assert.AreEqual("Whirling Frenzy", evasion.SourceModificationName);
            Assert.AreEqual(slot1, evasion.SourceModificationSlot);
            CollectionAssert.AreEqual(new[] { "indomitable will" }, evasion.ReplacedFeatureNames.ToList());

            // Later-level modification attempting to trade reserved Indomitable Will is hard-blocked
            var opts14 = session.GetLevelModificationOptions(13);
            Assert.IsFalse(opts14.PerFeatureEligible.ContainsKey("indomitable will"));
            Assert.ThrowsException<InvalidOperationException>(() =>
                session.AddFeatureModification(slot14, "level14_will_trade"));

            // Undoing Whirling Frenzy at Barbarian 1 releases the reservation and restores Indomitable Will
            session.RemoveFeatureModification(slot1, "whirling_frenzy");
            Assert.AreEqual(0, session.ClassProgression.ActiveReservations.Count);
            Assert.IsTrue(session.ClassProgression.HasFeature("indomitable will"));
            Assert.IsFalse(session.ClassProgression.HasFeature("Evasion (Whirling Frenzy)"));
            Assert.IsTrue(session.GetLevelModificationOptions(13).PerFeatureEligible.ContainsKey("indomitable will"));
        }

        // Source: Unearthed Arcana, pp. 61, 63
        [TestMethod]
        public void ResolverAndDynamicState_ShadowShaperBlocksSocialProficiencySuppressesWizardBonusFeatAndUndoRestores() {
            var catalog = CreateWizardCatalog();
            var lv5FeatTrade = new FeatureModification(
                id: "spontaneous_divination_test",
                name: "Spontaneous Divination",
                classes: new[] { "Wizard" },
                levels: new[] { 5 },
                replacesFeatures: new[] { "bonus feat" },
                addsFeatures: new[] { new ClassFeature("spontaneous divination", id: "Spontaneous Divination") });
            catalog.FeatureModificationsMap[lv5FeatTrade.Id] = lv5FeatTrade;

            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) {
                character.classLevels.Add("Wizard");
            }
            var session = new CharacterSession(character, catalog);
            var slot1 = ProgressionSlotKey.Class("Wizard", 1);
            var slot5 = ProgressionSlotKey.Class("Wizard", 5);

            // Initially both Shadow Shaper and Social Proficiency are eligible in Wizard 1 top strip
            var opts1Before = session.GetLevelModificationOptions(0);
            Assert.IsTrue(opts1Before.TopStripEligible.Any(m => m.Id == "shadow_shaper"));
            Assert.IsTrue(opts1Before.TopStripEligible.Any(m => m.Id == "social_proficiency"));
            Assert.IsTrue(session.ClassProgression.GetClassBonusFeatSlots().Any(s => s.Slot.Equals(slot5)));
            Assert.IsTrue(session.GetFeatSlots()[5].Contains(slot5));

            // Select Shadow Shaper at Wizard 1
            session.AddFeatureModification(slot1, "shadow_shaper");

            // 4 reservations registered for Wizard 5, 10, 15, 20
            Assert.AreEqual(4, session.ClassProgression.ActiveReservations.Count);
            CollectionAssert.AreEqual(
                new[] { 5, 10, 15, 20 },
                session.ClassProgression.ActiveReservations.Select(r => r.TargetClassLevel).ToList());
            Assert.IsTrue(session.IsClassSkill("Hide", 0));

            // Social Proficiency is immediately hard-blocked at Wizard 1
            var opts1After = session.GetLevelModificationOptions(0);
            Assert.IsFalse(opts1After.TopStripEligible.Any(m => m.Id == "social_proficiency"),
                "Social Proficiency claims the same Wizard 5/10/15/20 bonus feats and must be hard-blocked.");
            Assert.ThrowsException<InvalidOperationException>(() =>
                session.AddFeatureModification(slot1, "social_proficiency"));

            // Wizard 5 bonus feat slot is excluded from GetClassBonusFeatSlots and GetFeatSlots
            Assert.IsFalse(session.ClassProgression.GetClassBonusFeatSlots().Any(s => s.Slot.Equals(slot5)),
                "Reserved Wizard 5 bonus feat slot must be excluded from active class bonus feat slots.");
            bool hasFeatSlot5 = session.GetFeatSlots().TryGetValue(5, out var slotsAt5) && slotsAt5.Contains(slot5);
            Assert.IsFalse(hasFeatSlot5, "DynamicState.GetFeatSlots must exclude reserved bonus feat slot.");

            // Wizard 5 records the reserved bonus feat slot and emits the deferred Shadow Shaper feature
            var lv5 = session.ClassProgression.GetLevel(4);
            Assert.AreEqual(1, lv5.ReservedBonusFeatSlots.Count);
            Assert.AreEqual("shadow_shaper", lv5.ReservedBonusFeatSlots[0].SourceModificationId);
            Assert.AreEqual(slot1, lv5.ReservedBonusFeatSlots[0].SourceSlot);

            var deferredFeature = lv5.Features.Single(f => f.Feature.Id == "Shadow Shaper (5th)");
            Assert.IsTrue(deferredFeature.IsDeferred);
            Assert.IsFalse(deferredFeature.CanRestore);
            Assert.AreEqual(0, deferredFeature.CountsAsFeatureIds.Count);
            Assert.AreEqual(slot1, deferredFeature.SourceModificationSlot);

            // Wizard 5 ACF trading bonus feat is hard-blocked
            Assert.ThrowsException<InvalidOperationException>(() =>
                session.AddFeatureModification(slot5, "spontaneous_divination_test"));

            // Undo Shadow Shaper at Wizard 1 -> releases all reservations and restores Wizard 5 bonus feat slot & Social Proficiency eligibility
            session.RemoveFeatureModification(slot1, "shadow_shaper");
            Assert.AreEqual(0, session.ClassProgression.ActiveReservations.Count);
            Assert.IsTrue(session.ClassProgression.GetClassBonusFeatSlots().Any(s => s.Slot.Equals(slot5)));
            Assert.IsTrue(session.GetFeatSlots()[5].Contains(slot5));
            Assert.AreEqual(0, session.ClassProgression.GetLevel(4).ReservedBonusFeatSlots.Count);
            Assert.IsTrue(session.GetLevelModificationOptions(0).TopStripEligible.Any(m => m.Id == "social_proficiency"));
        }

        // Source: Unearthed Arcana, p. 66
        [TestMethod]
        public void CoordinatorAndControl_WhirlingFrenzyAtBarbarian14RendersDeferredReplacementWithDashedSteelAndNoLocalUndo() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 14; i++) {
                character.classLevels.Add("Barbarian");
            }
            var session = new CharacterSession(character, SharedCatalog);
            session.AddFeatureModification(ProgressionSlotKey.Class("Barbarian", 1), "whirling_frenzy");

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(13);

            var proj14 = tabControl.Coordinator.GetLevelModificationProjection(13);
            var evasionRow = proj14.Features.Single(f => f.FeatureId == "Evasion (Whirling Frenzy)");
            Assert.IsTrue(evasionRow.IsDeferred);
            Assert.IsFalse(evasionRow.CanRestore);
            Assert.AreEqual("via Whirling Frenzy (Barbarian 1)", evasionRow.SubheaderText);
            CollectionAssert.AreEqual(new[] { "indomitable will" }, evasionRow.ReplacedFeatureNames.ToList());

            var details = tabControl.LevelDetailsControl;
            var evasionCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "Evasion (Whirling Frenzy)");
            Assert.AreEqual("indomitable will", evasionCard.ReplacedHeaderText);
            Assert.AreEqual("evasion (while in whirling frenzy)", evasionCard.TitleText);
            Assert.AreEqual("via Whirling Frenzy (Barbarian 1)", evasionCard.SubheaderText);
            Assert.IsNull(evasionCard.RestoreButton, "Deferred replacements must not expose a local undo button.");
            Assert.IsTrue(evasionCard.Chrome.UseDashedLeftAccent);

            // Undo at Barbarian 1 restores Indomitable Will at Barbarian 14
            tabControl.Coordinator.SelectLevel(0);
            var wfCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "Whirling Frenzy");
            Assert.IsNotNull(wfCard.RestoreButton);
            wfCard.RestoreButton!.PerformClick();

            tabControl.Coordinator.SelectLevel(13);
            Assert.IsTrue(details.ClassFeatureSlotCards.Any(c =>
                string.Equals(c.TitleText, "indomitable will", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(details.ClassFeatureSlotCards.Any(c => c.Row.FeatureId == "Evasion (Whirling Frenzy)"));
        }

        // Source: Unearthed Arcana, pp. 61, 63
        [TestMethod]
        public void CoordinatorAndControl_ShadowShaperRendersReservedBonusFeatCardAtWizard5AndUndoRestoresActiveFeatSlot() {
            var catalog = CreateWizardCatalog();
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) {
                character.classLevels.Add("Wizard");
            }
            var session = new CharacterSession(character, catalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            // Open top-strip picker at Wizard 1 -> both Shadow Shaper and Social Proficiency visible
            Assert.IsTrue(details.IsTopStripVisible);
            Assert.IsNotNull(details.TopStripPickerButton);
            details.TopStripPickerButton!.PerformClick();
            Assert.IsTrue(drawer.Visible);
            drawer.HideInvalidChoices = false;

            drawer.SearchText = "Shadow Shaper";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);
            Assert.IsFalse(drawer.Visible);

            // Top strip at Wizard 1 shows applied Shadow Shaper diff with restore button
            Assert.AreEqual(1, details.TopStripTradeRows.Count);
            Assert.AreEqual("shadow_shaper", details.TopStripTradeRows[0].ModificationId);
            Assert.AreEqual("Shadow Shaper", details.TopStripTradeRows[0].ModificationNameText);
            Assert.IsNotNull(details.TopStripTradeRows[0].RestoreButton);

            // Navigate to Wizard 5
            tabControl.Coordinator.SelectLevel(4);
            var proj5 = tabControl.Coordinator.GetLevelModificationProjection(4);
            Assert.AreEqual(1, proj5.ReservedFeatSlots.Count);
            Assert.AreEqual("Wizard Feat", proj5.ReservedFeatSlots[0].SlotLabel);
            Assert.AreEqual("Reserved by Shadow Shaper (Wizard 1)", proj5.ReservedFeatSlots[0].ReservedByText);

            // Feats column has no active Wizard Feat card and 1 struck-through reserved feat card
            Assert.AreEqual(0, details.FeatSlotCards.Count);
            Assert.AreEqual(1, details.ReservedFeatSlotCards.Count);
            var reservedCard = details.ReservedFeatSlotCards[0];
            Assert.AreEqual("WIZARD FEAT", reservedCard.SlotLabel);
            Assert.AreEqual("Reserved by Shadow Shaper (Wizard 1)", reservedCard.ReservedByText);
            Assert.IsTrue(reservedCard.Chrome.UseDashedLeftAccent);

            // Features column shows deferred Shadow Shaper (5th) card with dashed steel accent and no local undo
            var deferredCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "Shadow Shaper (5th)");
            Assert.AreEqual("via Shadow Shaper (Wizard 1)", deferredCard.SubheaderText);
            Assert.IsNull(deferredCard.RestoreButton);
            Assert.IsTrue(deferredCard.Chrome.UseDashedLeftAccent);

            // Undo Shadow Shaper at Wizard 1 -> Wizard 5 regains active Wizard Feat card and clears reserved card
            tabControl.Coordinator.SelectLevel(0);
            details.TopStripTradeRows[0].RestoreButton!.PerformClick();

            tabControl.Coordinator.SelectLevel(4);
            Assert.AreEqual(0, details.ReservedFeatSlotCards.Count);
            Assert.AreEqual(1, details.FeatSlotCards.Count);
            Assert.AreEqual("WIZARD FEAT", details.FeatSlotCards[0].SlotLabel);
        }
    }
}
