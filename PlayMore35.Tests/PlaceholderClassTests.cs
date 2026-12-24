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

        [TestMethod]
        public void MainForm_StartupWithNoCharacterFile_LandsOnBuildTab_AndHasNewCharacterMenuItem() {
            using (var form = new MainForm()) {
                form.Show();
                Application.DoEvents();

                var tabMain = form.Controls.OfType<TabControl>().Single();
                Assert.AreEqual("Build", tabMain.SelectedTab?.Text);

                var fileMenu = GetFileMenu(form);
                Assert.AreEqual("New Character", fileMenu.DropDownItems[0].Text);
            }
        }

        [TestMethod]
        public void MainForm_LoadCharacter_LandsOnCharacterTab() {
            string tempPath = Path.Combine(Path.GetTempPath(), $"pm35_load_{System.Guid.NewGuid():N}.json");
            try {
                var fighter = new Character { name = "Test Fighter" };
                fighter.classLevels[0] = "Fighter";
                File.WriteAllText(tempPath, fighter.ToJson().ToString());

                using (var form = new MainForm()) {
                    form.Show();
                    Application.DoEvents();

                    var tabMain = form.Controls.OfType<TabControl>().Single();
                    Assert.AreEqual("Build", tabMain.SelectedTab?.Text);

                    Assert.IsTrue(form.LoadCharacter(tempPath));
                    Assert.AreEqual("Character", tabMain.SelectedTab?.Text);
                }
            } finally {
                if (File.Exists(tempPath)) {
                    File.Delete(tempPath);
                }
            }
        }

        [TestMethod]
        public void MainForm_NewCharacterMenuItem_PromptsToSave_AndResetsToBuildTab() {
            var catalog = new GameRulesCatalog();
            var character = new Character { name = "Existing" };
            character.classLevels[0] = "Fighter";
            var session = new CharacterSession(character, catalog);

            string? promptCaption = null;
            DialogResult nextResult = DialogResult.Cancel;

            using (var form = new MainForm(session, promptSaveCharacter: caption => {
                promptCaption = caption;
                return nextResult;
            })) {
                form.Show();
                Application.DoEvents();

                var tabMain = form.Controls.OfType<TabControl>().Single();
                Assert.AreEqual("Character", tabMain.SelectedTab?.Text);

                var newItem = GetFileMenu(form).DropDownItems[0];

                newItem.PerformClick();
                Assert.IsNotNull(promptCaption);
                Assert.AreEqual("Character", tabMain.SelectedTab?.Text, "Cancel should abort New Character.");

                nextResult = DialogResult.No;
                newItem.PerformClick();
                Assert.AreEqual("Build", tabMain.SelectedTab?.Text, "Confirming New Character should switch to Build tab.");
            }
        }

        [TestMethod]
        public void MainForm_LoadCharacterMenuItem_PromptsToSave_AndAbortsOnCancel() {
            var catalog = new GameRulesCatalog();
            var session = new CharacterSession(new Character { name = "Existing" }, catalog);
            string? promptCaption = null;

            using (var form = new MainForm(session, promptSaveCharacter: caption => {
                promptCaption = caption;
                return DialogResult.Cancel;
            })) {
                form.Show();
                Application.DoEvents();

                var loadItem = GetFileMenu(form).DropDownItems
                    .Cast<ToolStripItem>()
                    .Single(i => i.Text == "Load Character...");

                loadItem.PerformClick();
                Assert.IsNotNull(promptCaption, "Load Character menu item should prompt to save first.");
            }
        }

        private static ToolStripMenuItem GetFileMenu(MainForm form) =>
            form.MainMenuStrip!.Items
                .OfType<ToolStripMenuItem>()
                .Single(m => m.Text == "File");
    }
}
