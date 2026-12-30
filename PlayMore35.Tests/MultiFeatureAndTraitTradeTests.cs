using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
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
    public class MultiFeatureAndTraitTradeTests {
        private static GameRulesCatalog? _sharedCatalog;
        private static GameRulesCatalog SharedCatalog => _sharedCatalog ??= new GameRulesCatalog();

        private static FakeRulesCatalog CreateDruidCatalog() {
            var catalog = new FakeRulesCatalog(inner: SharedCatalog);
            var druid = new CharacterClass(
                name: "Druid",
                hitDie: 8,
                skillPoints: 4,
                classSkills: new[] {
                    "Concentration", "Craft", "Diplomacy", "Handle Animal", "Heal",
                    "Knowledge (nature)", "Listen", "Profession", "Ride", "Spellcraft",
                    "Spot", "Survival", "Swim"
                },
                armorProficiencies: new[] { Armor.WeightCategory.LIGHT, Armor.WeightCategory.MEDIUM },
                shieldProficiencies: new[] { false },
                classFeatures: new[] {
                    new[] {
                        new ClassFeature("Animal Companion", id: "animal companion"),
                        new ClassFeature("Nature Sense", id: "nature sense"),
                        new ClassFeature("Wild Empathy", id: "wild empathy")
                    }
                });
            catalog.ClassesMap["Druid"] = druid;

            var urbanCompanion = new FeatureModification(
                id: "urban_companion",
                name: "Urban Companion",
                classes: new[] { "Druid" },
                levels: new[] { 1 },
                replacesFeatures: new[] { "animal companion" },
                addsFeatures: new[] { new ClassFeature("Urban Companion", id: "Urban Companion") });
            catalog.FeatureModificationsMap[urbanCompanion.Id] = urbanCompanion;

            var elementalCompanion = CreateSyntheticElementalCompanion();
            catalog.FeatureModificationsMap[elementalCompanion.Id] = elementalCompanion;

            return catalog;
        }

        private static FeatureModification CreateSyntheticElementalCompanion() {
            return new FeatureModification(JObject.Parse(@"{
                ""id"": ""elemental_companion"",
                ""name"": ""elemental companion"",
                ""is_feature_variant"": false,
                ""classes"": [ ""Druid"" ],
                ""levels"": [ 1 ],
                ""prerequisites"": [ { ""type"": ""stat"", ""stat"": ""Knowledge (the planes) ranks"", ""min"": 1 } ],
                ""description"": ""Replaces animal companion and wild empathy (Complete Mage, pp. 33-34)."",
                ""replaces_features"": [ ""animal companion"", ""wild empathy"" ],
                ""adds_features"": [
                    {
                        ""id"": ""Elemental Companion"",
                        ""name"": ""elemental companion"",
                        ""description"": ""Gain a Small elemental companion."",
                        ""choices"": [
                            {
                                ""id"": ""element"",
                                ""label"": ""Choose element"",
                                ""domain"": ""Options"",
                                ""options"": [ ""Air Elemental"", ""Earth Elemental"", ""Fire Elemental"", ""Water Elemental"" ]
                            }
                        ]
                    }
                ]
            }"));
        }

        // Source: Complete Mage, pp. 33-34
        [TestMethod]
        public void FeatureModification_ParsesElementalCompanionMultiFeatureAcfFromJson() {
            Assert.IsFalse(SharedCatalog.TryGetFeatureModification("elemental_companion", out _),
                "Unimplemented base class ACF elemental_companion must not be shipped in production feature_modifications.json.");
            var catalog = CreateDruidCatalog();
            Assert.IsTrue(catalog.TryGetFeatureModification("elemental_companion", out var mod));
            Assert.AreEqual("elemental companion", mod.Name);
            Assert.IsFalse(mod.IsFeatureVariant);
            CollectionAssert.Contains(mod.Classes.ToList(), "Druid");
            CollectionAssert.Contains(mod.Levels.ToList(), 1);
            CollectionAssert.AreEqual(new[] { "animal companion", "wild empathy" }, mod.ReplacesFeatures.ToList());
            Assert.AreEqual(1, mod.AddsFeatures.Count);
            Assert.AreEqual("Elemental Companion", mod.AddsFeatures[0].Id);
            Assert.AreEqual(1, mod.AddsFeatures[0].Choices.Count);
            Assert.AreEqual("element", mod.AddsFeatures[0].Choices[0].Id);
        }

        // Source: Dragon Magic, p. 12
        [TestMethod]
        public void Catalog_LoadsDragonscaleHuskWithProficiencyTradeFieldsAndRoundTrips() {
            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("dragonscale_husk", out var mod));
            Assert.AreEqual("dragonscale husk", mod.Name);
            Assert.IsFalse(mod.IsFeatureVariant);
            Assert.AreEqual(0, mod.Classes.Count, "Dragonscale Husk is class-agnostic (any class granting heavy armor at 1st).");
            CollectionAssert.AreEqual(new[] { 1 }, mod.Levels.ToList());
            Assert.AreEqual("Subtype: Dragonblood", mod.Prerequisites.FormatDisplay());
            CollectionAssert.AreEqual(new[] { "HEAVY" }, mod.RequiresProficiencies.ToList());
            CollectionAssert.AreEqual(new[] { "all armor" }, mod.ReplacesProficiencies.ToList());
            Assert.AreEqual(0, mod.ReplacesFeatures.Count);

            var roundTripped = new FeatureModification((JObject)mod.ToJson());
            CollectionAssert.AreEqual(mod.RequiresProficiencies.ToList(), roundTripped.RequiresProficiencies.ToList());
            CollectionAssert.AreEqual(mod.ReplacesProficiencies.ToList(), roundTripped.ReplacesProficiencies.ToList());
        }

        // Source: Cityscape, Part 1: Urban Class Features (web supplement), p. 1
        [TestMethod]
        public void Catalog_LoadsSkilledCityDwellerClassSkillSwapPairsAndRoundTrips() {
            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("skilled_city_dweller_ride", out var rideSwap));
            Assert.AreEqual(0, rideSwap.Classes.Count);
            CollectionAssert.AreEqual(new[] { 1 }, rideSwap.Levels.ToList());
            CollectionAssert.AreEqual(new[] { "Ride" }, rideSwap.ReplacesClassSkills.ToList());
            CollectionAssert.AreEqual(new[] { "Tumble" }, rideSwap.AddsClassSkills.ToList());

            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("skilled_city_dweller_handle_animal", out var handleSwap));
            CollectionAssert.AreEqual(new[] { "Handle Animal" }, handleSwap.ReplacesClassSkills.ToList());
            CollectionAssert.AreEqual(new[] { "Gather Information" }, handleSwap.AddsClassSkills.ToList());

            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("skilled_city_dweller_knowledge_nature", out var natureSwap));
            CollectionAssert.AreEqual(new[] { "Knowledge (nature)" }, natureSwap.ReplacesClassSkills.ToList());
            CollectionAssert.AreEqual(new[] { "Knowledge (local)" }, natureSwap.AddsClassSkills.ToList());

            Assert.IsTrue(SharedCatalog.TryGetFeatureModification("skilled_city_dweller_survival", out var survivalSwap));
            CollectionAssert.AreEqual(new[] { "Survival" }, survivalSwap.ReplacesClassSkills.ToList());
            CollectionAssert.AreEqual(new[] { "Sense Motive" }, survivalSwap.AddsClassSkills.ToList());

            var roundTripped = new FeatureModification((JObject)rideSwap.ToJson());
            CollectionAssert.AreEqual(rideSwap.ReplacesClassSkills.ToList(), roundTripped.ReplacesClassSkills.ToList());
            CollectionAssert.AreEqual(rideSwap.AddsClassSkills.ToList(), roundTripped.AddsClassSkills.ToList());
        }

        // Source: Complete Mage, pp. 33-34
        [TestMethod]
        public void Resolver_ElementalCompanionRequiresBothTargetsAndCollapsesProvenance() {
            var catalog = CreateDruidCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Druid");
            var session = new CharacterSession(character, catalog);

            // Both targets available -> Elemental Companion appears on both Animal Companion and Wild Empathy
            var opts = session.GetLevelModificationOptions(0);
            Assert.IsTrue(opts.PerFeatureEligible.TryGetValue("animal companion", out var acMods));
            Assert.IsTrue(acMods.Any(m => m.Id == "elemental_companion"));
            Assert.IsTrue(opts.PerFeatureEligible.TryGetValue("wild empathy", out var weMods));
            Assert.IsTrue(weMods.Any(m => m.Id == "elemental_companion"));

            // Trade away Animal Companion -> Elemental Companion immediately disappears from Wild Empathy's options
            var slot = ProgressionSlotKey.Class("Druid", 1);
            session.AddFeatureModification(slot, "urban_companion");
            var optsAfterUrban = session.GetLevelModificationOptions(0);
            bool stillOnWildEmpathy = optsAfterUrban.PerFeatureEligible.TryGetValue("wild empathy", out var weModsAfter) &&
                                      weModsAfter.Any(m => m.Id == "elemental_companion");
            Assert.IsFalse(stillOnWildEmpathy, "Trading away Animal Companion must immediately remove Elemental Companion from Wild Empathy.");
            Assert.ThrowsException<InvalidOperationException>(() =>
                session.AddFeatureModification(slot, "elemental_companion"));

            // Restore Animal Companion, then apply Elemental Companion
            session.RemoveFeatureModification(slot, "urban_companion");
            session.AddFeatureModification(slot, "elemental_companion");

            Assert.IsFalse(session.ClassProgression.HasFeature("animal companion"));
            Assert.IsFalse(session.ClassProgression.HasFeature("wild empathy"));
            Assert.IsTrue(session.ClassProgression.HasFeature("Elemental Companion"));
            Assert.IsTrue(session.ClassProgression.HasFeature("nature sense"));

            var level = session.ClassProgression.GetLevel(0);
            Assert.AreEqual(2, level.Features.Count, "Secondary consumed feature must be suppressed with no stub row.");
            Assert.AreEqual("Elemental Companion", level.Features[0].Feature.Id, "Should render at primary feature's site.");
            CollectionAssert.AreEqual(
                new[] { "Animal Companion", "Wild Empathy" },
                level.Features[0].ReplacedFeatureNames.ToList());
            Assert.AreEqual("nature sense", level.Features[1].Feature.Id);
        }

        // Source: Dragon Magic, p. 12
        [TestMethod]
        public void ResolverAndEffectPool_DragonscaleHuskRequiresHeavyArmorClearsAllArmorProficienciesAndValidatesSubtype() {
            // Barbarian 1 lacks Heavy armor proficiency -> ineligible & hard-blocked
            var barbChar = new Character();
            barbChar.classLevels.Clear();
            barbChar.classLevels.Add("Barbarian");
            var barbSession = new CharacterSession(barbChar, SharedCatalog);
            var barbOpts = barbSession.GetLevelModificationOptions(0);
            Assert.IsFalse(barbOpts.TopStripEligible.Any(m => m.Id == "dragonscale_husk"),
                "Barbarian 1 lacks heavy armor proficiency and must not be eligible for Dragonscale Husk.");
            Assert.ThrowsException<InvalidOperationException>(() =>
                barbSession.AddFeatureModification(ProgressionSlotKey.Class("Barbarian", 1), "dragonscale_husk"));

            // Fighter 1 grants Heavy armor proficiency -> eligible in TopStripEligible
            var fighterChar = new Character();
            fighterChar.classLevels.Clear();
            fighterChar.classLevels.Add("Fighter");
            var fighterSession = new CharacterSession(fighterChar, SharedCatalog);
            var fighterOpts = fighterSession.GetLevelModificationOptions(0);
            Assert.IsTrue(fighterOpts.TopStripEligible.Any(m => m.Id == "dragonscale_husk"));

            // Before Dragonscale Husk, Fighter is proficient with Light/Medium/Heavy armor and normal/tower shields
            var lightArmor = SharedCatalog.Armors.Values.First(a => a.Type == Armor.WeightCategory.LIGHT);
            var heavyArmor = SharedCatalog.Armors.Values.First(a => a.Type == Armor.WeightCategory.HEAVY);
            var normalShield = SharedCatalog.Shields.Values.First(s => !s.Tower && !s.Exotic);
            var lightArmorEquipped = new Equipped { DonnedArmor = lightArmor };
            var heavyArmorEquipped = new Equipped { DonnedArmor = heavyArmor };
            var shieldEquipped = new Equipped { OffHandShield = normalShield };
            Assert.IsTrue(fighterSession.Dynamic.Effects.ProficientWithArmor(lightArmorEquipped));
            Assert.IsTrue(fighterSession.Dynamic.Effects.ProficientWithArmor(heavyArmorEquipped));
            Assert.IsTrue(fighterSession.Dynamic.Effects.ProficientWithShield(shieldEquipped));

            // Apply Dragonscale Husk
            var slot = ProgressionSlotKey.Class("Fighter", 1);
            fighterSession.AddFeatureModification(slot, "dragonscale_husk");

            Assert.IsTrue(fighterSession.ClassProgression.TryGetClass("Fighter", out var fighterChassis));
            Assert.AreEqual(0, fighterChassis.ArmorProficiencies.Count, "Dragonscale Husk replaces all armor proficiencies.");
            Assert.IsTrue(fighterChassis.ShieldProficiencies.Count > 0, "Dragonscale Husk must not remove shield proficiencies.");
            Assert.IsFalse(fighterSession.Dynamic.Effects.ProficientWithArmor(lightArmorEquipped),
                "EffectPool.GenerateClassEffects must reflect cleared armor proficiencies.");
            Assert.IsFalse(fighterSession.Dynamic.Effects.ProficientWithArmor(heavyArmorEquipped));
            Assert.IsTrue(fighterSession.Dynamic.Effects.ProficientWithShield(shieldEquipped));
            Assert.IsTrue(fighterSession.ClassProgression.HasFeature("Dragonscale Husk"));

            var appliedTopStrip = fighterSession.ClassProgression.GetLevel(0).AppliedTopStripModifications;
            Assert.AreEqual(1, appliedTopStrip.Count);
            Assert.AreEqual("dragonscale_husk", appliedTopStrip[0].ModificationId);
            Assert.AreEqual("all armor proficiencies", appliedTopStrip[0].ReplacedTraitSummary);

            // No longer in TopStripEligible once applied
            Assert.IsFalse(fighterSession.GetLevelModificationOptions(0).TopStripEligible.Any(m => m.Id == "dragonscale_husk"));

            // Advisory prerequisite warning for missing Dragonblood subtype
            var warnings = fighterSession.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                "dragonscale_husk",
                acquisitionLevel: 1,
                slot: slot));
            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains(warnings[0].Message, "Dragonblood");

            // Restore restores armor proficiencies
            fighterSession.RemoveFeatureModification(slot, "dragonscale_husk");
            Assert.IsTrue(fighterSession.Dynamic.Effects.ProficientWithArmor(heavyArmorEquipped));
            Assert.IsFalse(fighterSession.ClassProgression.HasFeature("Dragonscale Husk"));
        }

        [TestMethod]
        public void ResolverAndEffectPool_AllShieldsGroupTokenClearsAllShieldProficiencies() {
            var customCatalog = new FakeRulesCatalog(inner: SharedCatalog);
            var shieldTrade = new FeatureModification(
                id: "shield_breaker_trade",
                name: "Shield Breaker Trade",
                levels: new[] { 1 },
                replacesProficiencies: new[] { "all shields" });
            customCatalog.FeatureModificationsMap[shieldTrade.Id] = shieldTrade;

            var fighterChar = new Character();
            fighterChar.classLevels.Clear();
            fighterChar.classLevels.Add("Fighter");
            var session = new CharacterSession(fighterChar, customCatalog);

            var normalShield = SharedCatalog.Shields.Values.First(s => !s.Tower && !s.Exotic);
            var shieldEquipped = new Equipped { OffHandShield = normalShield };
            Assert.IsTrue(session.Dynamic.Effects.ProficientWithShield(shieldEquipped));
            Assert.IsTrue(session.GetLevelModificationOptions(0).TopStripEligible.Any(m => m.Id == shieldTrade.Id));

            session.AddFeatureModification(ProgressionSlotKey.Class("Fighter", 1), shieldTrade.Id);

            Assert.IsTrue(session.ClassProgression.TryGetClass("Fighter", out var chassis));
            Assert.AreEqual(0, chassis.ShieldProficiencies.Count);
            Assert.AreEqual(0, chassis.ExoticShieldProficiencies.Count);
            Assert.IsFalse(session.Dynamic.Effects.ProficientWithShield(shieldEquipped));
        }

        // Source: Cityscape, Part 1: Urban Class Features (web supplement), p. 1
        [TestMethod]
        public void Resolver_SkilledCityDwellerSwapsClassSkillsAndPersistsAcrossClassLevels() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, SharedCatalog);

            var opts = session.GetLevelModificationOptions(0);
            Assert.IsTrue(opts.TopStripEligible.Any(m => m.Id == "skilled_city_dweller_ride"));
            Assert.IsTrue(opts.TopStripEligible.Any(m => m.Id == "skilled_city_dweller_handle_animal"));
            Assert.IsFalse(opts.TopStripEligible.Any(m => m.Id == "skilled_city_dweller_knowledge_nature"),
                "Fighter does not have Knowledge (nature) as a class skill.");
            Assert.IsFalse(opts.TopStripEligible.Any(m => m.Id == "skilled_city_dweller_survival"),
                "Fighter does not have Survival as a class skill.");

            Assert.IsTrue(session.IsClassSkill("Ride", 0));
            Assert.IsFalse(session.IsClassSkill("Tumble", 0));

            var slot = ProgressionSlotKey.Class("Fighter", 1);
            session.AddFeatureModification(slot, "skilled_city_dweller_ride");

            Assert.IsFalse(session.IsClassSkill("Ride", 0));
            Assert.IsTrue(session.IsClassSkill("Tumble", 0));
            Assert.IsFalse(session.IsClassSkill("Ride", 1));
            Assert.IsTrue(session.IsClassSkill("Tumble", 1));

            var applied = session.ClassProgression.GetLevel(0).AppliedTopStripModifications;
            Assert.AreEqual(1, applied.Count);
            Assert.AreEqual("skilled_city_dweller_ride", applied[0].ModificationId);
            Assert.AreEqual("Ride class skill", applied[0].ReplacedTraitSummary);

            // Restore restores Ride and removes Tumble
            session.RemoveFeatureModification(slot, "skilled_city_dweller_ride");
            Assert.IsTrue(session.IsClassSkill("Ride", 0));
            Assert.IsFalse(session.IsClassSkill("Tumble", 0));
        }

        // Source: Dragon Magic, p. 12; Cityscape, Part 1: Urban Class Features (web supplement), p. 1
        [TestMethod]
        public void CoordinatorAndPicker_TopStripProjectionAndNullTargetPickerShowTraitTradesWithReplacesSubheaders() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, SharedCatalog);

            var tabCoord = new BuildTabCoordinator(session);
            tabCoord.SelectLevel(0);

            // Level 1 Fighter has eligible top-strip trades
            var projLv1 = tabCoord.GetLevelModificationProjection(0);
            Assert.IsTrue(projLv1.TopStrip.IsVisible);
            Assert.IsTrue(projLv1.TopStrip.CanOpenPicker);
            Assert.AreEqual(0, projLv1.TopStrip.AppliedTrades.Count);

            // Level 2 Fighter has no eligible or applied top-strip trades -> hidden
            var projLv2 = tabCoord.GetLevelModificationProjection(1);
            Assert.IsFalse(projLv2.TopStrip.IsVisible);
            Assert.IsFalse(projLv2.TopStrip.CanOpenPicker);
            Assert.AreEqual(0, projLv2.TopStrip.AppliedTrades.Count);

            using var drawer = new PickerDrawerControl();
            using var picker = new PickerCoordinator(tabCoord, drawer, PlayMore35.UI.Subsystems.SubsystemUIRegistry.CreateDefault());

            picker.OpenClassModificationPicker(0, null);
            Assert.IsTrue(drawer.Visible);
            Assert.IsNotNull(picker.ActiveTarget);
            Assert.AreEqual(PickerTargetKind.ClassModification, picker.ActiveTarget!.Kind);
            Assert.IsNull(picker.ActiveTarget.FeatureId);

            var cards = GetVisibleDetailedCards(drawer);
            // With HideInvalidChoices = true (default), Dragonscale Husk is filtered out until unchecked
            Assert.IsFalse(cards.Any(c => c.TitleText == "dragonscale husk"),
                "Dragonscale Husk requires Dragonblood subtype and should be filtered when Hide invalid is checked.");
            var rideCard = cards.Single(c => c.TitleText == "skilled city-dweller (Ride → Tumble)");
            Assert.AreEqual("Replaces Ride class skill", rideCard.MetadataText);

            drawer.HideInvalidChoices = false;
            cards = GetVisibleDetailedCards(drawer);
            var huskCard = cards.Single(c => c.TitleText == "dragonscale husk");
            Assert.AreEqual("Replaces all armor proficiencies", huskCard.MetadataText);

            // Select Dragonscale Husk from picker
            drawer.SearchText = "Dragonscale";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);
            Assert.IsFalse(drawer.Visible);

            var updatedProj = tabCoord.GetLevelModificationProjection(0);
            Assert.IsTrue(updatedProj.TopStrip.IsVisible);
            Assert.AreEqual(1, updatedProj.TopStrip.AppliedTrades.Count);
            Assert.AreEqual("dragonscale_husk", updatedProj.TopStrip.AppliedTrades[0].ModificationId);
            Assert.AreEqual("all armor proficiencies", updatedProj.TopStrip.AppliedTrades[0].ReplacedTraitText);
            Assert.AreEqual("dragonscale husk", updatedProj.TopStrip.AppliedTrades[0].ModificationName);
            Assert.IsTrue(updatedProj.TopStrip.AppliedTrades[0].CanRestore);
            Assert.AreEqual(1, updatedProj.TopStrip.AppliedTrades[0].Warnings.Count);
        }

        // Source: Dragon Magic, p. 12; Cityscape, Part 1: Urban Class Features (web supplement), p. 1
        [TestMethod]
        public void LevelDetailsControl_TopStripHidesWhenEmptyAndRendersTriggerDiffWarningAndRestore() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, SharedCatalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            // Level 2 has no top-strip trades -> top strip hidden
            tabControl.Coordinator.SelectLevel(1);
            Assert.IsFalse(details.IsTopStripVisible, "Top strip must stay hidden when TopStrip.IsVisible == false.");
            Assert.IsNull(details.TopStripPickerButton);
            Assert.AreEqual(0, details.TopStripTradeRows.Count);

            // Level 1 has eligible top-strip trades -> dashed trigger visible
            tabControl.Coordinator.SelectLevel(0);
            Assert.IsTrue(details.IsTopStripVisible);
            Assert.IsNotNull(details.TopStripPickerButton);
            Assert.AreEqual("class-level trades …", details.TopStripPickerButton!.Text);
            Assert.AreEqual(0, details.TopStripTradeRows.Count);

            // Click dashed trigger -> opens Docked Picker for top-strip trades
            details.TopStripPickerButton.PerformClick();
            Assert.IsTrue(drawer.Visible);

            // Pick Dragonscale Husk (uncheck Hide invalid since Fighter lacks Dragonblood subtype)
            drawer.HideInvalidChoices = false;
            drawer.SearchText = "Dragonscale";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);
            Assert.IsFalse(drawer.Visible);

            // Verify compact single-row strikethrough diff with ⚠ badge and ↩ restore
            Assert.AreEqual(1, details.TopStripTradeRows.Count);
            var huskRow = details.TopStripTradeRows[0];
            Assert.AreEqual("all armor proficiencies", huskRow.ReplacedTraitText);
            Assert.AreEqual("dragonscale husk", huskRow.ModificationNameText);
            Assert.IsNotNull(huskRow.WarningBadge);
            Assert.IsTrue(huskRow.WarningBadge!.Visible);
            Assert.AreEqual("⚠", huskRow.WarningBadge.Text);
            Assert.IsNotNull(huskRow.RestoreButton);
            Assert.AreEqual("↩", huskRow.RestoreButton!.Text);

            // Also apply Skilled City-Dweller (Ride → Tumble) via trigger
            details.TopStripPickerButton!.PerformClick();
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "Ride";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);

            Assert.AreEqual(2, details.TopStripTradeRows.Count);
            Assert.IsTrue(session.IsClassSkill("Tumble", 0));
            Assert.IsFalse(session.IsClassSkill("Ride", 0));

            // Click ↩ restore on Dragonscale Husk -> removes it and restores armor proficiency
            details.TopStripTradeRows.Single(r => r.ModificationId == "dragonscale_husk").RestoreButton!.PerformClick();
            Assert.AreEqual(1, details.TopStripTradeRows.Count);
            Assert.AreEqual("skilled_city_dweller_ride", details.TopStripTradeRows[0].ModificationId);
            Assert.IsTrue(session.ClassProgression.TryGetClass("Fighter", out var chassis));
            Assert.IsTrue(chassis.ArmorProficiencies.Contains(Armor.WeightCategory.HEAVY));
        }

        // Source: Complete Mage, pp. 33-34
        [TestMethod]
        public void LevelDetailsControl_ElementalCompanionRendersCollapsedMultiFeatureDiffWithoutSecondaryStubRow() {
            var catalog = CreateDruidCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Druid");
            var session = new CharacterSession(character, catalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            // Initially 3 features: Animal Companion, Nature Sense, Wild Empathy
            Assert.AreEqual(3, details.ClassFeatureSlotCards.Count);
            var acCard = details.ClassFeatureSlotCards.Single(c => c.Row.FeatureId == "animal companion");
            Assert.IsNotNull(acCard.SwapButton);

            // Click ⇄ Swap on Animal Companion -> pick Elemental Companion
            acCard.SwapButton!.PerformClick();
            Assert.IsTrue(drawer.Visible);
            drawer.HideInvalidChoices = false;
            var elemCard = GetVisibleDetailedCards(drawer)
                .Single(c => c.TitleText == "elemental companion");
            Assert.AreEqual("Replaces Animal Companion + Wild Empathy", elemCard.MetadataText);

            drawer.SearchText = "Elemental";
            Assert.AreEqual(1, drawer.VisibleCardCount);
            drawer.SelectVisibleCard(0);
            // Auto-advances into element choice picker
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual(PickerTargetKind.ClassFeatureChoice, tabControl.PickerCoordinator.ActiveTarget!.Kind);
            drawer.SelectVisibleCard(0); // Air Elemental
            Assert.IsFalse(drawer.Visible);

            // Verify collapsed diff row at primary site with no secondary stub row
            Assert.AreEqual(2, details.ClassFeatureSlotCards.Count,
                "Secondary consumed feature (Wild Empathy) must not render a stub row.");
            var gainedCard = details.ClassFeatureSlotCards[0];
            Assert.AreEqual("Elemental Companion", gainedCard.Row.FeatureId);
            Assert.AreEqual("Animal Companion + Wild Empathy", gainedCard.ReplacedHeaderText);
            Assert.AreEqual("elemental companion", gainedCard.TitleText);
            Assert.AreEqual("", gainedCard.SubheaderText);
            Assert.IsNotNull(gainedCard.RestoreButton);
            Assert.AreEqual(1, gainedCard.SubChoiceNodes.Count);
            Assert.AreEqual("Air Elemental", gainedCard.SubChoiceNodes[0].State.Value);
            Assert.AreEqual("nature sense", details.ClassFeatureSlotCards[1].Row.FeatureId);
        }

        private static List<DetailedOptionCard> GetVisibleDetailedCards(Control root) {
            var result = new List<DetailedOptionCard>();
            void Visit(Control ctrl) {
                foreach (Control child in ctrl.Controls) {
                    if (child is DetailedOptionCard card) {
                        if (card.Visible) {
                            result.Add(card);
                        }
                    } else {
                        Visit(child);
                    }
                }
            }
            Visit(root);
            return result;
        }
    }
}
