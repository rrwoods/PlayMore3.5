using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class EncumbrancePanelTests {
        [TestMethod]
        public void UpdateLoad_DisplaysWeightsLimitsAndCategoryBadge() {
            using var host = new Form();
            using var panel = new EncumbrancePanel();
            host.Controls.Add(panel);
            host.Show();

            var status = new CarryingCapacityStatus(42.5m, 28m, 58, 116, 175, LoadCategory.Light, false);
            panel.UpdateLoad(status);

            Assert.AreEqual("Total load: 42.5 / 175 lbs. (Equipped: 28 lbs.)", panel.SummaryText);
            Assert.AreEqual("Light", panel.CategoryBadgeText);
            Assert.AreEqual("Light \u2264 58", panel.LightTickText);
            Assert.AreEqual("Med \u2264 116", panel.MediumTickText);
            Assert.AreEqual("Heavy \u2264 175 lbs.", panel.HeavyTickText);
            Assert.IsFalse(panel.IsArmorNoteVisible);
        }

        [TestMethod]
        public void UpdateLoad_FormatsArmorEncumbranceNote_ByLoadCategory() {
            using var host = new Form();
            using var panel = new EncumbrancePanel();
            host.Controls.Add(panel);
            host.Show();

            panel.UpdateLoad(new CarryingCapacityStatus(25m, 25m, 58, 116, 175, LoadCategory.Light, true));
            Assert.IsTrue(panel.IsArmorNoteVisible);
            Assert.AreEqual("(encumbered by armor)", panel.ArmorNoteText);

            panel.UpdateLoad(new CarryingCapacityStatus(95m, 28m, 58, 116, 175, LoadCategory.Medium, true));
            Assert.IsTrue(panel.IsArmorNoteVisible);
            Assert.AreEqual("(also encumbered by armor)", panel.ArmorNoteText);

            panel.UpdateLoad(new CarryingCapacityStatus(140m, 28m, 58, 116, 175, LoadCategory.Heavy, true));
            Assert.IsTrue(panel.IsArmorNoteVisible);
            Assert.AreEqual("(also encumbered by armor)", panel.ArmorNoteText);
        }

        [TestMethod]
        public void UpdateLoad_DisplaysOverloadedWarningBadge_WhenExceedingHeavyLoad() {
            using var host = new Form();
            using var panel = new EncumbrancePanel();
            host.Controls.Add(panel);
            host.Show();

            panel.UpdateLoad(new CarryingCapacityStatus(190m, 28m, 58, 116, 175, LoadCategory.Overloaded, false));

            Assert.AreEqual("! Overloaded", panel.CategoryBadgeText);
        }

        [TestMethod]
        public void ComputeMeterLayout_MarksSurpassedThresholds_AndCapsFillAtWidth() {
            var mediumStatus = new CarryingCapacityStatus(95m, 28m, 58, 116, 175, LoadCategory.Medium, false);
            var mediumLayout = EncumbrancePanel.ComputeMeterLayout(300, mediumStatus);

            Assert.IsTrue(mediumLayout.ShowLightMarker);
            Assert.IsFalse(mediumLayout.ShowMediumMarker);
            Assert.IsTrue(mediumLayout.FillWidth > mediumLayout.LightX);
            Assert.IsTrue(mediumLayout.FillWidth < mediumLayout.MediumX);

            var overStatus = new CarryingCapacityStatus(220m, 28m, 58, 116, 175, LoadCategory.Overloaded, false);
            var overLayout = EncumbrancePanel.ComputeMeterLayout(300, overStatus);

            Assert.IsTrue(overLayout.ShowLightMarker);
            Assert.IsTrue(overLayout.ShowMediumMarker);
            Assert.AreEqual(300, overLayout.FillWidth);
        }

        [TestMethod]
        public void MainForm_DisplaysEncumbrancePanelInsideVisibleInventoryBounds() {
            var catalog = new GameRulesCatalog();
            var character = new Character();
            var session = new CharacterSession(character, catalog);
            session.Mutate(c => {
                c.race = "human";
                c.assignedAbilityScores["STR"] = 14;
                c.inventory["Backpack"] = new InventoryLocation() { weighs = true };
            });
            session.AddItem("Backpack", "bedroll", 1); // 5 lbs
            session.Recalculate();

            using var form = new MainForm(session);
            form.Show();
            var tabMain = form.Controls.Find("tabMain", true).OfType<TabControl>().FirstOrDefault();
            Assert.IsNotNull(tabMain);
            var pagInventory = tabMain.TabPages["pagInventory"];
            Assert.IsNotNull(pagInventory);

            var panel = pagInventory.Controls.OfType<EncumbrancePanel>().FirstOrDefault();
            Assert.IsNotNull(panel, "pagInventory should host an EncumbrancePanel.");
            Assert.IsTrue(panel.Bottom <= pagInventory.Height, $"EncumbrancePanel bottom ({panel.Bottom}) must be within pagInventory height ({pagInventory.Height}).");
            var txtLocationName = pagInventory.Controls.Find("txtLocationName", false).FirstOrDefault();
            Assert.IsNotNull(txtLocationName);
            Assert.IsTrue(panel.Right <= txtLocationName.Left, $"EncumbrancePanel right ({panel.Right}) must not overlap txtLocationName left ({txtLocationName.Left}).");
            Assert.AreEqual("Total load: 5 / 175 lbs. (Equipped: 0 lbs.)", panel.SummaryText);
            Assert.AreEqual("Light", panel.CategoryBadgeText);
        }
    }
}
