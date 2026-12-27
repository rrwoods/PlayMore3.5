using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class PlaceholderClassTests {
        [TestMethod]
        public void Catalog_RegistersPlaceholderClass_WithZeroedChassisAndPromptFeature() {
            var catalog = new GameRulesCatalog();

            Assert.IsTrue(catalog.TryGetClass("--- Choose class ---", out var placeholder),
                "Catalog should register the synthetic placeholder class.");
            Assert.AreEqual("--- Choose class ---", placeholder.Name);
            Assert.AreEqual(0, placeholder.HitDie);
            Assert.AreEqual(0, placeholder.SkillPoints);
            Assert.AreEqual(CharacterClass.BonusProgression.NONE, placeholder.BaseAttackBonus);
            Assert.AreEqual(CharacterClass.BonusProgression.NONE, placeholder.BaseFortSave);
            Assert.AreEqual(CharacterClass.BonusProgression.NONE, placeholder.BaseRefSave);
            Assert.AreEqual(CharacterClass.BonusProgression.NONE, placeholder.BaseWillSave);
            Assert.AreEqual(0, placeholder.ClassSkills.Count);

            Assert.IsTrue(placeholder.ClassFeatures.Count >= 1);
            var feature = placeholder.ClassFeatures[0].Single();
            Assert.AreEqual("Choose your class!", feature.Name);
            Assert.AreEqual("Select a class from the dropdown above.", feature.Description);
        }

        [TestMethod]
        public void NewCharacter_DefaultsToPlaceholderClass_AndDerivesWithoutError() {
            var catalog = new GameRulesCatalog();
            var character = new Character();

            CollectionAssert.AreEqual(new[] { "--- Choose class ---" }, character.classLevels);

            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            Assert.AreEqual(0, session.GetStatValue(Constants.BASE_ATTACK_BONUS));
            Assert.AreEqual(0, session.SkillPointsRemainingAtLevel(0));
        }

        [TestMethod]
        public void BuildTabCoordinator_PlaceholderClass_ShowsBlankHitDie_FirstInDropdown_AndFeatureAtMultipleLevels() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character(), catalog);
            var coordinator = new BuildTabCoordinator();
            coordinator.BindSession(session);

            Assert.AreEqual("--- Choose class ---", coordinator.AvailableClasses[0]);

            var row0 = coordinator.GetLevelRow(0);
            Assert.AreEqual("", row0.HitDieLabel);
            Assert.AreEqual("--- Choose class ---", row0.ClassName);

            coordinator.AddLevel();
            var row1 = coordinator.GetLevelRow(1);
            Assert.AreEqual("--- Choose class ---", row1.ClassName);
            Assert.AreEqual("", row1.HitDieLabel);

            var level2Features = coordinator.GetGrantedClassFeatures(1);
            Assert.AreEqual(1, level2Features.Count);
            Assert.AreEqual("Choose your class!", level2Features[0].ClassFeature.Name);
        }
    }
}
