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
using PlayMore35.Prerequisites;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class DualPassPrerequisiteTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void ValidationWarning_Properties_AndStringConversions() {
            var unmet = new ValidationWarning("Missing prerequisite", WarningKind.Unmet);
            Assert.AreEqual("Missing prerequisite", unmet.Message);
            Assert.AreEqual(WarningKind.Unmet, unmet.Kind);
            Assert.AreEqual(ValidationCategory.General, unmet.Category);
            Assert.AreEqual("Missing prerequisite", unmet.ToString());

            var itemDep = new ValidationWarning("Item reliant", WarningKind.ItemDependent);
            Assert.AreEqual(WarningKind.ItemDependent, itemDep.Kind);
            Assert.AreEqual(ValidationCategory.General, itemDep.Category);

            var levelGate = new ValidationWarning("Max level exceeded", ValidationCategory.LevelGate);
            Assert.AreEqual(WarningKind.Unmet, levelGate.Kind);
            Assert.AreEqual(ValidationCategory.LevelGate, levelGate.Category);

            var prereqDep = new ValidationWarning("Requires feat", WarningKind.ItemDependent, ValidationCategory.Prerequisite);
            Assert.AreEqual(WarningKind.ItemDependent, prereqDep.Kind);
            Assert.AreEqual(ValidationCategory.Prerequisite, prereqDep.Category);

            // Equality & HashCode
            var unmetCopy = new ValidationWarning("Missing prerequisite", WarningKind.Unmet);
            Assert.AreEqual(unmet, unmetCopy);
            Assert.AreEqual(unmet.GetHashCode(), unmetCopy.GetHashCode());
            Assert.AreNotEqual(unmet, itemDep);

            var generalWarning = new ValidationWarning("Same message", WarningKind.Unmet, ValidationCategory.General);
            var prereqWarning = new ValidationWarning("Same message", WarningKind.Unmet, ValidationCategory.Prerequisite);
            Assert.AreNotEqual(generalWarning, prereqWarning);
        }

        [TestMethod]
        public void WarningBadge_VisualModes_UnmetAndItemDependent() {
            using (var badge = new WarningBadge()) {
                // Initial state
                Assert.IsFalse(badge.Visible);
                Assert.AreEqual("⚠", badge.Text);

                // Unmet mode
                badge.SetWarning("Prerequisite unmet", WarningKind.Unmet);
                Assert.IsTrue(badge.Visible);
                Assert.AreEqual("⚠", badge.Text);
                Assert.AreEqual("Prerequisite unmet", badge.GetTooltip());

                // ItemDependent mode
                badge.SetWarning("Item reliant prerequisite", WarningKind.ItemDependent);
                Assert.IsTrue(badge.Visible);
                Assert.AreEqual("🛈", badge.Text);
                StringAssert.Contains(badge.GetTooltip(), "Item reliant prerequisite");

                // Clear
                badge.ClearWarning();
                Assert.IsFalse(badge.Visible);
                Assert.AreEqual("⚠", badge.Text);
                Assert.AreEqual("", badge.GetTooltip());
            }
        }

        [TestMethod]
        public void WarningBadge_SetWarnings_PrioritizesUnmetWhenMixed() {
            using (var badge = new WarningBadge()) {
                var warnings = new List<ValidationWarning> {
                    new ValidationWarning("Item reliant A", WarningKind.ItemDependent),
                    new ValidationWarning("Missing B", WarningKind.Unmet),
                    new ValidationWarning("Item reliant C", WarningKind.ItemDependent)
                };

                badge.SetWarnings(warnings);
                Assert.IsTrue(badge.Visible);
                Assert.AreEqual("⚠", badge.Text);
                StringAssert.Contains(badge.GetTooltip(), "Item reliant A");
                StringAssert.Contains(badge.GetTooltip(), "Missing B");

                // When all are ItemDependent
                var allItemDep = new List<ValidationWarning> {
                    new ValidationWarning("Item reliant A", WarningKind.ItemDependent),
                    new ValidationWarning("Item reliant C", WarningKind.ItemDependent)
                };

                badge.SetWarnings(allItemDep);
                Assert.IsTrue(badge.Visible);
                Assert.AreEqual("🛈", badge.Text);

                // Empty list clears
                badge.SetWarnings(new List<ValidationWarning>());
                Assert.IsFalse(badge.Visible);
            }
        }

        // Source: Tome of Battle pp. 39, 44; ADR-0017
        [TestMethod]
        public void DualPass_PrerequisiteUnmetIntrinsicallyAndWithGear_ReturnsWarningKindUnmet() {
            var martialStanceDef = catalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            // Level 10 Fighter with 0 Devoted Spirit maneuvers
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Fighter");

            var session = new CharacterSession(character, catalog);

            // Martial Spirit requires 1 Devoted Spirit maneuver
            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: ProgressionSlotKey.Advancement(1),
                targetSource: "Feats",
                descriptor: stanceDesc
            ));

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1)");
        }

        // Source: Tome of Battle pp. 39, 44, 149; ADR-0017
        [TestMethod]
        public void DualPass_PrerequisiteSatisfiedByEquippedItem_ReturnsWarningKindItemDependent() {
            // Create a custom item that grants Crusader's Strike (Devoted Spirit maneuver)
            var itemEffect = new Effect("Crown of the White Raven")
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "Crusader's Strike", "Item"));
            var crownItem = new Item(ItemSlotKind.HEAD, itemEffect, "Grants Crusader's Strike", weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Crown of the White Raven"] = crownItem;

            var martialStanceDef = fakeCatalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Fighter");

            // Equip the item on the character
            character.equipped.SlottedItems[Equipped.Slot.HEAD] = "Crown of the White Raven";

            var session = new CharacterSession(character, fakeCatalog);

            // Level 1 slot: Martial Spirit requires 1 Devoted Spirit maneuver.
            // Intrinsically (without gear), Devoted Spirit maneuvers known = 0 -> fails Pass 1.
            // With equipped gear applied to Level 1 snapshot, Crown grants Crusader's Strike -> passes Pass 2.
            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: ProgressionSlotKey.Advancement(1),
                targetSource: "Feats",
                descriptor: stanceDesc
            ));

            Assert.AreEqual(1, warnings.Count, "Must emit 1 warning.");
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind, "Prerequisite satisfied by gear must be categorized as ItemDependent.");
            Assert.AreEqual("Requires 1 Devoted Spirit maneuver (have 0, need 1).", warnings[0].Message);
        }

        // Source: Tome of Battle pp. 39, 52; ADR-0017
        [TestMethod]
        public void DualPass_LevelGating_RemainsUnmetEvenIfEquippedGearProvidesStatBoosts() {
            // Create an item that boosts initiator level (or stats)
            var beltItem = new Item(
                ItemSlotKind.WAIST,
                new Effect("Belt of Initiator Mastery")
                    .AddModifier("initiator level:feats", new Modifier(4, ModifierTypes.ENHANCEMENT))
                    .AddModifier("initiator level:warblade", new Modifier(4, ModifierTypes.ENHANCEMENT)),
                "Boosts initiator level",
                weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Belt of Initiator Mastery"] = beltItem;

            var martialStudyDef = fakeCatalog.GetFeat("Martial Study");
            var desc = martialStudyDef.Choices.First(c => c.Id == "maneuver");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Fighter");
            character.equipped.SlottedItems[Equipped.Slot.WAIST] = "Belt of Initiator Mastery";

            var session = new CharacterSession(character, fakeCatalog);

            // Level 1 slot choosing Mountain Hammer (Level 2 maneuver)
            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: ProgressionSlotKey.Advancement(1),
                targetSource: "Feats",
                descriptor: desc
            ));

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind, "Subsystem element level gating is strictly intrinsic and must remain WarningKind.Unmet.");
            StringAssert.Contains(warnings[0].Message, "exceeds maximum maneuver level 1 for Feats");
        }

        // Source: Tome of Battle pp. 39, 44; ADR-0017
        [TestMethod]
        public void DualPass_NoLevelLeakage_SubsequentClassLevelsDoNotSatisfyEarlierPrerequisites() {
            var martialStanceDef = catalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            // Multiclass: Level 1 Fighter, Levels 2..5 Crusader (learned Devoted Spirit at level 2), Levels 6..10 Fighter
            var character = new Character { race = "human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            for (int i = 0; i < 4; i++) character.classLevels.Add("Crusader");
            for (int i = 0; i < 5; i++) character.classLevels.Add("Fighter");

            var crusaderState = new SubsystemState();
            crusaderState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Crusader's Strike", "unreadied", "Crusader")
            };
            character.Subsystems["martial_maneuvers"] = crusaderState;

            var session = new CharacterSession(character, catalog);

            // Level 1 slot: Crusader class level not yet acquired at character level 1.
            // Live character has Crusader 4 at level 10, but level 1 snapshot must NOT leak later levels.
            var lvl1Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: ProgressionSlotKey.Advancement(1),
                targetSource: "Feats",
                descriptor: stanceDesc
            ));
            Assert.AreEqual(1, lvl1Warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, lvl1Warnings[0].Kind, "Subsequent class levels must not leak into Level 1 snapshot.");
            StringAssert.Contains(lvl1Warnings[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1)");

            // Level 3 slot: Crusader WAS acquired at level 2 -> satisfied intrinsically!
            var lvl3Warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: ProgressionSlotKey.Advancement(3),
                targetSource: "Feats",
                descriptor: stanceDesc
            ));
            Assert.AreEqual(0, lvl3Warnings.Count, "Level 3 slot intrinsically satisfies Devoted Spirit requirement.");
        }

        // Source: Player's Handbook 3.5, pp. 22, 58; Complete Warrior, p. 16; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_FirstLevelClass_EvaluatesAgainstLevel0Snapshot_WithoutThrowing() {
            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter" }
            };
            var session = new CharacterSession(character, catalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class,
                "Fighter",
                acquisitionLevel: 1
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(0, warnings.Count, "First level standard class choice without prerequisites must evaluate cleanly against level 0 state.");
        }

        // Source: Player's Handbook 3.5, pp. 22, 58; Complete Warrior, p. 16; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_FirstLevelClass_PrerequisitesEvaluatedAgainstLevel0State() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            var reqClass = new CharacterClass("Berserker", prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""STR score"",""min"":14}]")));
            fakeCatalog.ClassesMap["Berserker"] = reqClass;

            // Character with base STR 12 at level 0 (human)
            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter" }
            };
            character.assignedAbilityScores["STR"] = 12;

            var session = new CharacterSession(character, fakeCatalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class,
                "Berserker",
                acquisitionLevel: 1
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind);
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires STR 14");

            // Now with base STR 14 at level 0: should pass
            var char14 = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter" }
            };
            char14.assignedAbilityScores["STR"] = 14;
            var session14 = new CharacterSession(char14, fakeCatalog);
            var warnings14 = session14.ValidateProgressionChoice(context);
            Assert.AreEqual(0, warnings14.Count, "Meeting STR 14 at level 0 must produce 0 warnings.");
        }

        // Source: Player's Handbook 3.5, pp. 22, 58; Complete Warrior, p. 16; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassChoiceAtLevelL_EvaluatesAgainstLevelLMinus1_NoLeakageOfLevelLBenefits() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            var prcClass = new CharacterClass("Prestige Champion", prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[
                {""type"":""stat"",""stat"":""Base attack bonus"",""min"":4},
                {""type"":""stat"",""stat"":""STR score"",""min"":14},
                {""type"":""feat"",""name"":""Power Attack""},
                {""type"":""stat"",""stat"":""Jump ranks"",""min"":4}
            ]")));
            fakeCatalog.ClassesMap["Prestige Champion"] = prcClass;

            // Character has 4 levels: 3 levels Fighter, 4th level Fighter.
            // At level 3 (L - 1):
            // - BAB = +3 (Fighter 3)
            // - STR = 13
            // - Jump ranks = 3
            // - Feats: only "Weapon Focus" at level 1
            // At level 4 (L):
            // - BAB becomes +4
            // - STR increment at level 4 adds +1 STR (to 14)
            // - Jump ranks gets +1 (to 4)
            // - Feats: "Power Attack" taken at level 4 slot
            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter", "Fighter", "Fighter", "Fighter" }
            };
            character.assignedAbilityScores["STR"] = 13;
            character.abilityScoreIncrements[4] = "STR";
            character.rolledHitDice = new List<int> { 10, 8, 8, 8 };
            character.skillRanks["Jump"] = new List<int> { 1, 1, 1, 1 };
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Weapon Focus"));
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Class("Fighter", 4), "Power Attack"));

            var session = new CharacterSession(character, fakeCatalog);

            // Validating Prestige Champion for Level 4 must evaluate against Level 3 (L - 1).
            // At Level 3: BAB is +3 (needs +4), STR is 13 (needs 14), Jump is 3 (needs 4), lacks Power Attack (acquired at Lvl 4).
            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class,
                "Prestige Champion",
                acquisitionLevel: 4
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(4, warnings.Count, "All 4 prerequisites must fail because Level 4 benefits must not leak into Level 4 class selection.");
            foreach (var w in warnings) {
                Assert.AreEqual(WarningKind.Unmet, w.Kind);
                Assert.AreEqual(ValidationCategory.Prerequisite, w.Category);
            }
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("Base attack bonus +4")), "Must warn for BAB +4.");
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("STR 14")), "Must warn for STR 14.");
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("Jump 4 ranks")), "Must warn for Jump 4 ranks.");
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("Power Attack")), "Must warn for Power Attack.");
        }

        // Source: Complete Warrior, p. 16 ("Meeting Class Prerequisites"); ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassChoice_DualPassItemQualification_CategorizesAsItemDependent() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            var prcClass = new CharacterClass("Iron Mind", prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""STR score"",""min"":14}]")));
            fakeCatalog.ClassesMap["Iron Mind"] = prcClass;

            var gauntlets = new Item(
                ItemSlotKind.HANDS,
                new Effect("Gauntlets of Ogre Power")
                    .AddModifier(Constants.STR_SCORE, new Modifier(2, ModifierTypes.ENHANCEMENT)),
                "+2 enhancement bonus to Strength",
                weight: 1);
            fakeCatalog.ItemsMap["Gauntlets of Ogre Power"] = gauntlets;

            // Character at level 2 with base STR 12, equipping Gauntlets of Ogre Power
            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter", "Fighter" }
            };
            character.assignedAbilityScores["STR"] = 12;
            character.equipped.SlottedItems[Equipped.Slot.HANDS] = "Gauntlets of Ogre Power";

            var session = new CharacterSession(character, fakeCatalog);

            // Validating for level 2 (evaluates against level 1 state):
            // Intrinsically: STR = 12 < 14 -> fails Pass 1
            // Equipped: Gauntlets boost STR to 14 -> satisfies Pass 2
            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class,
                "Iron Mind",
                acquisitionLevel: 2
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind, "Prerequisite satisfied by gear in pre-advancement slice must be ItemDependent.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires STR 14");
        }

        // Source: Complete Warrior, p. 16 ("Meeting Class Prerequisites"); ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassChoice_PartialItemImprovement_RemainsUnmet() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            var prcClass = new CharacterClass("Iron Mind", prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""STR score"",""min"":16}]")));
            fakeCatalog.ClassesMap["Iron Mind"] = prcClass;

            var gauntlets = new Item(
                ItemSlotKind.HANDS,
                new Effect("Gauntlets of Ogre Power")
                    .AddModifier(Constants.STR_SCORE, new Modifier(2, ModifierTypes.ENHANCEMENT)),
                "+2 enhancement bonus to Strength",
                weight: 1);
            fakeCatalog.ItemsMap["Gauntlets of Ogre Power"] = gauntlets;

            // Character at level 2 with base STR 12, equipping Gauntlets of Ogre Power (+2 STR -> 14 < 16)
            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter", "Fighter" }
            };
            character.assignedAbilityScores["STR"] = 12;
            character.equipped.SlottedItems[Equipped.Slot.HANDS] = "Gauntlets of Ogre Power";

            var session = new CharacterSession(character, fakeCatalog);

            // Validating for level 2:
            // Intrinsically at level 1: STR 12 < 16 -> unmet
            // Equipped at level 1: STR 14 < 16 -> still unmet!
            // Must remain WarningKind.Unmet (not spuriously marked ItemDependent).
            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Class,
                "Iron Mind",
                acquisitionLevel: 2
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind, "Prerequisite only partially improved by gear must remain WarningKind.Unmet.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires STR 16");
        }

        // Source: Tome of Battle pp. 31, 39; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_FeatSourcedSubsystem_DualPassPrerequisiteSatisfiedByGear_CategorizesAsItemDependent() {
            var itemEffect = new Effect("Crown of the White Raven")
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "Crusader's Strike", "Item"));
            var crownItem = new Item(ItemSlotKind.HEAD, itemEffect, "Grants Crusader's Strike", weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Crown of the White Raven"] = crownItem;

            var martialStanceDef = fakeCatalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.equipped.SlottedItems[Equipped.Slot.HEAD] = "Crown of the White Raven";

            var session = new CharacterSession(character, fakeCatalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: ProgressionSlotKey.Advancement(1),
                targetSource: "Feats",
                descriptor: stanceDesc
            );

            var warnings = session.ValidateProgressionChoice(context);

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind, "Prerequisite satisfied by gear must transition to ItemDependent.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1).");
        }

        // Source: Tome of Battle pp. 39, 52; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_FeatSourcedSubsystem_LevelGateExceeded_RemainsUnmetEvenWithStatBoostItem() {
            var beltItem = new Item(
                ItemSlotKind.WAIST,
                new Effect("Belt of Initiator Mastery")
                    .AddModifier("initiator level:feats", new Modifier(4, ModifierTypes.ENHANCEMENT))
                    .AddModifier("initiator level:warblade", new Modifier(4, ModifierTypes.ENHANCEMENT)),
                "Boosts initiator level",
                weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Belt of Initiator Mastery"] = beltItem;

            var martialStudyDef = fakeCatalog.GetFeat("Martial Study");
            var desc = martialStudyDef.Choices.First(c => c.Id == "maneuver");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Fighter");
            character.equipped.SlottedItems[Equipped.Slot.WAIST] = "Belt of Initiator Mastery";

            var session = new CharacterSession(character, fakeCatalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Mountain Hammer",
                slot: ProgressionSlotKey.Advancement(1),
                targetSource: "Feats",
                descriptor: desc
            );

            var warnings = session.ValidateProgressionChoice(context);

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind, "Level gate must remain Unmet even if gear boosts initiator stats.");
            Assert.AreEqual(ValidationCategory.LevelGate, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "exceeds maximum maneuver level 1 for Feats");
        }

        // Source: Tome of Battle pp. 39, 44; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassGrantedSubsystem_DualPassPrerequisiteSatisfiedByGear_CategorizesAsItemDependent() {
            var itemEffect = new Effect("Iron Heart Ring")
                .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "Steely Strike", "Item"));
            var ringItem = new Item(ItemSlotKind.RING, itemEffect, "Grants Steely Strike", weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Iron Heart Ring"] = ringItem;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Warblade");
            character.equipped.SlottedItems[Equipped.Slot.RING1] = "Iron Heart Ring";

            var session = new CharacterSession(character, fakeCatalog);

            // Level 5 Warblade choosing Iron Heart Surge (requires 1 Iron Heart maneuver).
            // Intrinsically 0 Iron Heart maneuvers known -> fails Pass 1.
            // With equipped ring granting Steely Strike -> satisfied in Pass 2.
            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Iron Heart Surge",
                acquisitionLevel: 5,
                targetSource: "Warblade"
            );

            var warnings = session.ValidateProgressionChoice(context);

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind, "Prerequisite satisfied by gear must transition to ItemDependent.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Iron Heart maneuver (have 0, need 1).");
        }

        // Source: Tome of Battle pp. 39, 44; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassGrantedSubsystem_LevelGateExceeded_RemainsUnmetEvenWithStatBoostItem() {
            var beltItem = new Item(
                ItemSlotKind.WAIST,
                new Effect("Belt of Initiator Mastery")
                    .AddModifier("initiator level:warblade", new Modifier(4, ModifierTypes.ENHANCEMENT)),
                "Boosts initiator level",
                weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Belt of Initiator Mastery"] = beltItem;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.equipped.SlottedItems[Equipped.Slot.WAIST] = "Belt of Initiator Mastery";

            var session = new CharacterSession(character, fakeCatalog);

            // Warblade 1 choosing Mountain Hammer (Level 2 maneuver > max 1 for Warblade 1; 0 prereqs)
            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Mountain Hammer",
                acquisitionLevel: 1,
                targetSource: "Warblade"
            );

            var warnings = session.ValidateProgressionChoice(context);

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind, "Level gate must remain Unmet even if gear boosts initiator stats.");
            Assert.AreEqual(ValidationCategory.LevelGate, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "exceeds maximum maneuver level 1 for Warblade");
        }

        // Source: Tome of Battle pp. 22, 43–44; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassGrantedSubsystem_ValidChoice_EmitsZeroWarnings() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Steely Strike",
                acquisitionLevel: 1,
                targetSource: "Warblade"
            );

            var warnings = session.ValidateProgressionChoice(context);

            Assert.AreEqual(0, warnings.Count, "Valid maneuver choice must not emit warnings or false invalid warnings from other subsystems.");
        }

        // Source: Tome of Magic p. 19; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassGrantedSubsystem_VestigeChoice_ValidatesPactMagicWithoutMartialConflict() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Binder");

            var session = new CharacterSession(character, catalog);

            // Valid vestige at Level 1 (Amon is level 1)
            var contextAmon = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Amon",
                acquisitionLevel: 1,
                targetSource: "Binder"
            );

            var warningsAmon = session.ValidateProgressionChoice(contextAmon);
            Assert.AreEqual(0, warningsAmon.Count, "Valid vestige choice must emit 0 warnings.");

            // Level gate exceeded (Savnok is level 2 > max 1 for Binder 1)
            var contextSavnok = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Savnok",
                acquisitionLevel: 1,
                targetSource: "Binder"
            );

            var warningsSavnok = session.ValidateProgressionChoice(contextSavnok);
            Assert.AreEqual(1, warningsSavnok.Count);
            Assert.AreEqual(WarningKind.Unmet, warningsSavnok[0].Kind);
            Assert.AreEqual(ValidationCategory.LevelGate, warningsSavnok[0].Category);
            StringAssert.Contains(warningsSavnok[0].Message, "Level 2 exceeds maximum 1 for Binder.");
        }

        // Source: Player's Handbook p. 90; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_StandardFeatChoice_DoesNotFallThroughToSubsystems() {
            var character = new Character { race = "human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");

            var session = new CharacterSession(character, catalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Power Attack",
                slot: ProgressionSlotKey.Advancement(1)
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(0, warnings.Count, "Standard non-subsystem feat must not fall through to subsystem engines.");
        }

        // Source: Tome of Battle pp. 22, 43–44; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassGrantedSubsystem_MisspelledChoice_ScopesToClassSubsystem() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "NonexistentManeuver",
                acquisitionLevel: 1,
                targetSource: "Warblade"
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count, "Unrecognized element for Warblade must only emit a warning from Martial Maneuvers, not Pact Magic.");
            Assert.AreEqual(ValidationCategory.Invalid, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "'NonexistentManeuver' is not a valid element in subsystem 'Martial Maneuvers'.");
        }

        [TestMethod]
        public void ValidateProgressionChoice_ContextNullOrChoiceValueEmpty_ReturnsEmptyWarnings() {
            var character = new Character { race = "human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");

            var session = new CharacterSession(character, catalog);

            var nullResult = session.ValidateProgressionChoice(null!);
            Assert.AreEqual(0, nullResult.Count, "Null context must return empty warnings without throwing.");

            var emptyFeatResult = session.ValidateProgressionChoice(new ProgressionChoiceContext(ProgressionChoiceDomain.Feat, ""));
            Assert.AreEqual(0, emptyFeatResult.Count, "Empty feat choice value must return empty warnings.");

            var wsSubsystemResult = session.ValidateProgressionChoice(new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, "   "));
            Assert.AreEqual(0, wsSubsystemResult.Count, "Whitespace subsystem choice value must return empty warnings.");
        }

        // Source: Tome of Battle pp. 22, 43–44, 68; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_ClassGrantedManeuver_DisciplinePrerequisiteUnmet_EmitsPrerequisiteWarning() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Warblade"); // Level 5 Warblade (IL 5, max maneuver level 3)

            var session = new CharacterSession(character, catalog);

            // Iron Heart Surge is level 3, requires 1 Iron Heart maneuver
            var contextWithoutPrereq = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Iron Heart Surge",
                acquisitionLevel: 5,
                targetSource: "Warblade"
            );

            var warningsWithout = session.ValidateProgressionChoice(contextWithoutPrereq);
            Assert.AreEqual(1, warningsWithout.Count, "Lacking 1 Iron Heart maneuver prerequisite must emit 1 warning.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warningsWithout[0].Category);
            Assert.AreEqual(WarningKind.Unmet, warningsWithout[0].Kind);
            StringAssert.Contains(warningsWithout[0].Message, "Requires 1 Iron Heart maneuver (have 0, need 1)");

            // With an Iron Heart maneuver known in current choices, prerequisite is satisfied
            var choices = new Dictionary<string, string> {
                ["maneuver_1"] = "Steel Wind"
            };
            var contextWithPrereq = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Iron Heart Surge",
                acquisitionLevel: 5,
                targetSource: "Warblade",
                currentChoices: choices
            );

            var warningsWith = session.ValidateProgressionChoice(contextWithPrereq);
            Assert.IsFalse(warningsWith.Any(w => w.Category == ValidationCategory.Prerequisite), "When prerequisite is satisfied via current choices, 0 prerequisite warnings must be emitted.");
        }

        // Source: Tome of Magic pp. 19, 21, 48; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_VestigeChoice_HigherLevelBinder_AllowsHigherTierVestiges() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder");
            character.classLevels.Add("Binder"); // Level 3 Binder (max vestige level 2)

            var session = new CharacterSession(character, catalog);

            // Savnok is a 2nd-level vestige: valid for Binder 3
            var contextSavnok = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Savnok",
                acquisitionLevel: 3,
                targetSource: "Binder"
            );

            var warningsSavnok = session.ValidateProgressionChoice(contextSavnok);
            Assert.AreEqual(0, warningsSavnok.Count, "2nd-level vestige Savnok must be valid for Level 3 Binder.");

            // Dahlver-Nar is also a 2nd-level vestige: valid for Binder 3
            var contextDahlver = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Dahlver-Nar",
                acquisitionLevel: 3,
                targetSource: "Binder"
            );

            var warningsDahlver = session.ValidateProgressionChoice(contextDahlver);
            Assert.AreEqual(0, warningsDahlver.Count, "2nd-level vestige Dahlver-Nar must be valid for Level 3 Binder.");
        }

        // Source: Tome of Magic p. 19; ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_VestigeChoice_MisspelledVestige_ScopesToPactMagic() {
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Binder");

            var session = new CharacterSession(character, catalog);

            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "NonexistentVestige",
                acquisitionLevel: 1,
                targetSource: "Binder"
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count, "Unrecognized vestige for Binder must emit Invalid warning from Pact Magic.");
            Assert.AreEqual(ValidationCategory.Invalid, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "'NonexistentVestige' is not a valid element in subsystem 'Pact Magic'.");
        }

        // Source: Tome of Magic pp. 19, 21; Complete Warrior p. 16; ADR-0017, ADR-0018
        [TestMethod]
        public void ValidateProgressionChoice_VestigeChoice_LevelGateRemainsUnmetEvenWithEquippedItem() {
            var beltItem = new Item(
                ItemSlotKind.WAIST,
                new Effect("Belt of Binder Mastery")
                    .AddModifier("effective binder level", new Modifier(4, ModifierTypes.ENHANCEMENT)),
                "Boosts effective binder level",
                weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Belt of Binder Mastery"] = beltItem;

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Binder"); // Level 1 Binder (max vestige level 1)
            character.equipped.SlottedItems[Equipped.Slot.WAIST] = "Belt of Binder Mastery";

            var session = new CharacterSession(character, fakeCatalog);

            // Savnok is level 2 > max 1 for Binder 1
            var context = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                "Savnok",
                acquisitionLevel: 1,
                targetSource: "Binder"
            );

            var warnings = session.ValidateProgressionChoice(context);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(WarningKind.Unmet, warnings[0].Kind, "Vestige level gating is intrinsic and must remain WarningKind.Unmet.");
            Assert.AreEqual(ValidationCategory.LevelGate, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Level 2 exceeds maximum 1 for Binder.");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_InFlightFeatChoice_DoesNotCreateDuplicateSlots() {
            var martialStanceDef = catalog.GetFeat("Martial Stance");
            var baseStanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");
            var requireTwoDesc = new ChoiceDescriptor(
                id: baseStanceDesc.Id,
                label: baseStanceDesc.Label,
                domain: baseStanceDesc.Domain,
                filter: baseStanceDesc.Filter,
                slotGroup: baseStanceDesc.SlotGroup,
                minimumPrerequisiteCount: 2);

            var character = new Character { race = "human" };
            character.assignedAbilityScores["STR"] = 14;
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");
            character.classLevels.Add("Fighter");

            var session = new CharacterSession(character, catalog);

            var overlayAssignments = new List<FeatAssignment> {
                new FeatAssignment(
                    ProgressionSlotKey.Advancement(1),
                    "Martial Study",
                    new Dictionary<string, string> { ["maneuver"] = "Steel Wind" })
            };

            var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Punishing Stance",
                slot: ProgressionSlotKey.Advancement(3),
                targetSource: "Feats",
                descriptor: requireTwoDesc,
                overlayAssignments: overlayAssignments));

            Assert.AreEqual(1, warnings.Count, "Single in-flight Martial Study must grant 1 maneuver slot (not duplicates), so requiring 2 must warn.");
            StringAssert.Contains(warnings[0].Message, "Requires 2 Iron Heart maneuvers (have 1, need 2)");
        }

        // Source: Tome of Battle, p. 52
        [TestMethod]
        public void ValidateProgressionChoice_OnSnapshotSessionWithOverlay_EvaluatesDualPassItemDependency() {
            var item = new Item(
                ItemSlotKind.HEAD,
                new Effect("Crown of the White Raven")
                    .AddSlot(new SubsystemSlotGrant("martial_maneuvers", "maneuvers", "Crusader's Strike", "Item")),
                "Grants Crusader's Strike",
                weight: 1);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["Crown of the White Raven"] = item;

            var martialStanceDef = fakeCatalog.GetFeat("Martial Stance");
            var stanceDesc = martialStanceDef.Choices.First(c => c.Id == "stance");

            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 10; i++) character.classLevels.Add("Fighter");
            character.equipped.SlottedItems[Equipped.Slot.HEAD] = "Crown of the White Raven";

            var liveSession = new CharacterSession(character, fakeCatalog);
            var snapshotSession = liveSession.GetSessionAtLevel(10, includeEquipped: true);

            var slotKey = ProgressionSlotKey.Advancement(1);
            var progContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                "Martial Spirit",
                slot: slotKey,
                targetSource: "Feats",
                descriptor: stanceDesc,
                overlayAssignments: new[] { new FeatAssignment(slotKey, "Martial Stance") }
            );

            var warnings = snapshotSession.ValidateProgressionChoice(progContext);
            Assert.AreEqual(1, warnings.Count, "Must emit 1 warning.");
            Assert.AreEqual(WarningKind.ItemDependent, warnings[0].Kind, "Prerequisite satisfied by gear must be categorized as ItemDependent on snapshot session.");
            Assert.AreEqual(ValidationCategory.Prerequisite, warnings[0].Category);
            StringAssert.Contains(warnings[0].Message, "Requires 1 Devoted Spirit maneuver (have 0, need 1)");
        }

        // Source: Complete Warrior, p. 16 ("Meeting Class Prerequisites"); ADR-0017, ADR-0037
        [TestMethod]
        public void ValidateProgressionChoices_ClassAndModifications_CombinatorDualPassAndTiming_MatchSingleEvaluation() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);

            // Class with `any` combinator: STR 14 OR DEX 14
            fakeCatalog.ClassesMap["AgileOrMighty"] = new CharacterClass(
                name: "AgileOrMighty",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[
                    { ""type"": ""any"", ""clauses"": [
                        { ""type"": ""stat"", ""stat"": ""STR score"", ""min"": 14 },
                        { ""type"": ""stat"", ""stat"": ""DEX score"", ""min"": 14 }
                    ] }
                ]")));

            // ClassVariant with STR 14 (evaluated at L - 1)
            fakeCatalog.ClassVariantsMap["mighty_variant"] = new ClassVariant(
                id: "mighty_variant",
                name: "Mighty Variant",
                baseClass: "Fighter",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""STR score"",""min"":14}]")));

            // ACF with Jump 2 ranks (evaluated at L)
            fakeCatalog.FeatureModificationsMap["leaping_acf"] = new FeatureModification(
                id: "leaping_acf",
                name: "Leaping Trade",
                classes: new[] { "Fighter" },
                levels: new[] { 2 },
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Jump ranks"",""min"":2}]")));

            // SubstitutionLevelSet with Jump 2 ranks (evaluated at L - 1)
            fakeCatalog.SubstitutionLevelsMap["leaping_sub"] = new SubstitutionLevelSet(
                id: "leaping_sub",
                name: "Leaping Sub",
                baseClass: "Fighter",
                prerequisites: PrerequisiteSet.FromJson(JArray.Parse(@"[{""type"":""stat"",""stat"":""Jump ranks"",""min"":2}]")),
                levels: new[] { new SubstitutionLevelEntry(level: 2) });

            fakeCatalog.ItemsMap["Gauntlets of Ogre Power"] = new Item(
                ItemSlotKind.HANDS,
                new Effect("Gauntlets of Ogre Power")
                    .AddModifier(Constants.STR_SCORE, new Modifier(2, ModifierTypes.ENHANCEMENT)),
                "+2 enhancement bonus to Strength",
                weight: 1);

            var character = new Character {
                race = "human",
                classLevels = new List<string> { "Fighter", "Fighter" }
            };
            character.assignedAbilityScores["STR"] = 12;
            character.assignedAbilityScores["DEX"] = 10;
            // 1 rank at level 1, 1 rank at level 2 -> 1 at L-1 (level 1), 2 at L (level 2)
            character.skillRanks["Jump"] = new List<int> { 1, 1 };
            character.equipped.SlottedItems[Equipped.Slot.HANDS] = "Gauntlets of Ogre Power";

            ICharacterSession session = new CharacterSession(character, fakeCatalog);

            // Batch class validation: AgileOrMighty satisfied via gear -> ItemDependent; Fighter -> 0 warnings
            var classTemplate = new ProgressionChoiceContext(ProgressionChoiceDomain.Class, "", acquisitionLevel: 2);
            var classBatch = session.ValidateProgressionChoices(classTemplate, new[] { "Fighter", "AgileOrMighty" });
            Assert.AreEqual(0, classBatch["Fighter"].Count);
            Assert.AreEqual(1, classBatch["AgileOrMighty"].Count);
            Assert.AreEqual(WarningKind.ItemDependent, classBatch["AgileOrMighty"][0].Kind);
            Assert.AreEqual(ValidationCategory.Prerequisite, classBatch["AgileOrMighty"][0].Category);

            var classSingle = session.ValidateProgressionChoice(new ProgressionChoiceContext(ProgressionChoiceDomain.Class, "AgileOrMighty", acquisitionLevel: 2));
            CollectionAssert.AreEqual(classBatch["AgileOrMighty"].ToList(), classSingle.ToList());

            // Batch ClassModification validation:
            // - mighty_variant (L-1): STR 12 intrinsic, 14 equipped -> ItemDependent
            // - leaping_sub (L-1): Jump 1 rank at level 1 -> Unmet
            // - leaping_acf (L): Jump 2 ranks at level 2 -> Met (0 warnings)
            var modTemplate = new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification,
                "",
                acquisitionLevel: 2,
                slot: ProgressionSlotKey.Class("Fighter", 2));
            var modBatch = session.ValidateProgressionChoices(modTemplate, new[] { "mighty_variant", "leaping_sub", "leaping_acf" });

            Assert.AreEqual(1, modBatch["mighty_variant"].Count);
            Assert.AreEqual(WarningKind.ItemDependent, modBatch["mighty_variant"][0].Kind);
            Assert.AreEqual(1, modBatch["leaping_sub"].Count);
            Assert.AreEqual(WarningKind.Unmet, modBatch["leaping_sub"][0].Kind);
            Assert.AreEqual(0, modBatch["leaping_acf"].Count, "ACF evaluates at level L and must see level 2 skill ranks.");

            var variantSingle = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                ProgressionChoiceDomain.ClassModification, "mighty_variant", acquisitionLevel: 2, slot: ProgressionSlotKey.Class("Fighter", 2)));
            CollectionAssert.AreEqual(modBatch["mighty_variant"].ToList(), variantSingle.ToList());
        }
    }
}
