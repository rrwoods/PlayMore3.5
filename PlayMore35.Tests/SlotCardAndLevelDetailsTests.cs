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
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class SlotCardAndLevelDetailsTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void FeatSlotCard_DependsOnSingleOption_HidesPillAndShowsNonFallbackInline_AndHidesFallback() {
            // Case 1: 1 adept class (Warblade) -> "class" pill hidden, "Warblade" shown inline; "stance" pill visible
            var wbChar = new Character();
            wbChar.classLevels.Clear();
            wbChar.classLevels.Add("Warblade");
            var wbSession = new CharacterSession(wbChar, catalog);
            var wbSlot = wbSession.GetFeatSlots()[1][0];
            wbSession.SetFeat(wbSlot, "Martial Stance");

            var wbNodes = ChoiceDescriptorResolver.ResolveFeatChoiceNodes(wbSession, wbSlot, 1, "Martial Stance");
            using var wbCard = new FeatSlotCard(wbSession, wbSlot, "Level 1 Feat", "Martial Stance", "Choose feat...", null, wbNodes);

            var classNode = wbCard.SubChoiceNodes.First(n => n.Descriptor.Id == "class");
            var stanceNode = wbCard.SubChoiceNodes.First(n => n.Descriptor.Id == "stance");

            Assert.IsFalse(classNode.IsPillVisible);
            Assert.IsNotNull(classNode.ForcedValueLabel);
            Assert.IsTrue(classNode.ForcedValueLabel!.Visible);
            Assert.AreEqual("Warblade", classNode.ForcedValueLabel.Text);
            Assert.IsTrue(stanceNode.IsPillVisible);

            // Case 2: 0 adept classes (Fighter) -> "class" falls back to "Feats" -> pill hidden AND fallback NOT shown inline
            var ftrChar = new Character();
            ftrChar.classLevels.Clear();
            ftrChar.classLevels.Add("Fighter");
            var ftrSession = new CharacterSession(ftrChar, catalog);
            var ftrSlot = ftrSession.GetFeatSlots()[1][0];
            ftrSession.SetFeat(ftrSlot, "Martial Stance");

            var ftrNodes = ChoiceDescriptorResolver.ResolveFeatChoiceNodes(ftrSession, ftrSlot, 1, "Martial Stance");
            using var ftrCard = new FeatSlotCard(ftrSession, ftrSlot, "Level 1 Feat", "Martial Stance", "Choose feat...", null, ftrNodes);

            var ftrClassNode = ftrCard.SubChoiceNodes.First(n => n.Descriptor.Id == "class");
            Assert.IsFalse(ftrClassNode.IsPillVisible);
            Assert.IsTrue(ftrClassNode.ForcedValueLabel == null || !ftrClassNode.ForcedValueLabel.Visible);
        }

        [TestMethod]
        public void FeatSlotCard_PerNodeWarningBadge_SurfacesEvaluateDualPassWarningOnSubChoice() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);
            var slot = session.GetFeatSlots()[1][0];
            session.SetFeat(slot, "Martial Stance");
            // Island of Blades requires 1 Shadow Hand maneuver -> Fighter 1 has 0 -> Unmet warning on "stance" node
            session.SetFeatChoice(slot, "stance", "Island of Blades");

            var nodes = ChoiceDescriptorResolver.ResolveFeatChoiceNodes(session, slot, 1, "Martial Stance");
            using var host = new Form();
            using var card = new FeatSlotCard(session, slot, "Level 1 Feat", "Martial Stance", "Choose feat...", null, nodes);
            host.Controls.Add(card);
            host.Show();

            var stanceNode = card.SubChoiceNodes.First(n => n.Descriptor.Id == "stance");
            Assert.IsTrue(stanceNode.WarningBadge.Visible);
            Assert.AreEqual("⚠", stanceNode.WarningBadge.Text);
        }

        [TestMethod]
        public void FeatSlotCard_ClearButton_CallsICharacterSessionClearFeatDirectly() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);
            var slot = session.GetFeatSlots()[1][0];
            session.SetFeat(slot, "Power Attack");

            using var host = new Form();
            using var card = new FeatSlotCard(session, slot, "Level 1 Feat", "Power Attack", "Choose feat...", null, Array.Empty<ResolvedChoiceNode>());
            host.Controls.Add(card);
            host.Show();

            Assert.IsTrue(card.Chrome.IsClearButtonVisible);
            card.Chrome.ClearButton!.PerformClick();

            Assert.IsTrue(string.IsNullOrEmpty(session.GetFeat(slot)));
        }

        [TestMethod]
        public void ClassFeatureSlotCard_RendersSubChoicesWithWarningBadgeAndClearCallsSessionDirectly() {
            var stanceFeatureJson = new JObject {
                ["name"] = "Shadow Stance",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "stance",
                        ["label"] = "Choose stance",
                        ["domain"] = "SubsystemElements",
                        ["filter"] = "stance",
                        ["slotGroup"] = "stances",
                        ["minimumPrerequisiteCount"] = 1
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "ShadowDisciple",
                hitDie: 8,
                classFeatures: new[] { new[] { new Effect(stanceFeatureJson) } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["ShadowDisciple"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("ShadowDisciple");
            var session = new CharacterSession(character, customCatalog);

            var cfSlot = session.GetClassFeatureSlots(0).Single();
            session.SetClassFeatureChoice(cfSlot.Slot, cfSlot.FeatureId, "stance", "Island of Blades");

            var nodes = ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, cfSlot, 1);
            using var host = new Form();
            using var card = new ClassFeatureSlotCard(session, cfSlot, nodes);
            host.Controls.Add(card);
            host.Show();

            Assert.AreEqual(1, card.SubChoiceNodes.Count);
            Assert.IsTrue(card.SubChoiceNodes[0].IsPillVisible);
            Assert.IsTrue(card.SubChoiceNodes[0].WarningBadge.Visible);
            Assert.AreEqual("⚠", card.SubChoiceNodes[0].WarningBadge.Text);
            Assert.IsTrue(card.Chrome.IsClearButtonVisible);

            card.Chrome.ClearButton!.PerformClick();

            Assert.IsNull(session.GetClassFeatureChoice(cfSlot.Slot, cfSlot.FeatureId, "stance"));
        }

        [TestMethod]
        public void LevelDetailsControl_HostsFeatAndClassFeatureSlotCards_AndCommitsSubChoicesViaPicker() {
            var featureJson = new JObject {
                ["name"] = "Favored Enemy",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "enemy",
                        ["label"] = "Favored Enemy",
                        ["domain"] = "FreeText"
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "Tracker",
                hitDie: 8,
                classFeatures: new[] { new[] { new Effect(featureJson) } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["Tracker"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Tracker");
            var session = new CharacterSession(character, customCatalog);

            using var host = new Form { Size = new Size(1100, 760) };
            using var tabControl = new CharacterTabControl();
            host.Controls.Add(tabControl);
            host.Show();

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            Assert.AreEqual(1, details.FeatSlotCards.Count);
            Assert.AreEqual(1, details.ClassFeatureSlotCards.Count);

            // Click class-feature '→' sub-choice pill -> opens drawer with temporary free-text -> submit "Undead"
            var cfCard = details.ClassFeatureSlotCards[0];
            cfCard.SubChoiceNodes[0].TriggerClick();

            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(drawer.IsFreeTextVisible);
            drawer.SubmitFreeText("Undead");

            var cfSlot = session.GetClassFeatureSlots(0).Single();
            Assert.AreEqual("Undead", session.GetClassFeatureChoice(cfSlot.Slot, "Favored Enemy", "enemy"));
            Assert.IsFalse(drawer.Visible);
        }
    }
}
