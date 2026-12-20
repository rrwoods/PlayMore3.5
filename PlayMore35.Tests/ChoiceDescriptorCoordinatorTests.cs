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
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class ChoiceDescriptorCoordinatorTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void PickerDrawerControl_AllowFreeText_AcceptsInputAndRaisesOptionSelected() {
            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            PickerOption? selected = null;
            drawer.OptionSelected += (_, opt) => selected = opt;

            var spec = new PickerSpec(
                title: "Choose Custom",
                options: Array.Empty<PickerOption>(),
                showHideInvalidToggle: false,
                allowFreeText: true,
                initialFreeText: "Existing");

            drawer.Open(spec);

            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(drawer.IsFreeTextVisible);
            Assert.AreEqual("Existing", drawer.FreeTextInput);

            drawer.SubmitFreeText("Aberration");

            Assert.IsNotNull(selected);
            Assert.AreEqual("Aberration", selected!.Id);
        }

        [TestMethod]
        public void PickerCoordinator_FeatWithSingleOptionDependsOn_SkipsForcedClassAndAutoAdvancesToStance() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);

            // Give Warblade 1 maneuver so Martial Stance prerequisites can be met
            var maneuverGroup = session.GetProgressionSlots(0).First(g => g.ElementType == "maneuver");
            session.SetProgressionSlot(maneuverGroup.SubsystemId, maneuverGroup.SlotGroup, maneuverGroup.GrantKey, 0, "Steel Wind");

            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());
            var featSlot = session.GetFeatSlots()[1][0];

            pickerCoordinator.OpenFeatSlotPicker(0, featSlot);
            drawer.HideInvalidChoices = false;
            drawer.SearchText = "Martial Stance";
            drawer.SelectVisibleCard(0);

            // Should skip single-option "class" (Warblade) and auto-advance directly to "stance"
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual(PickerTargetKind.FeatChoice, pickerCoordinator.ActiveTarget?.Kind);
            Assert.AreEqual("stance", pickerCoordinator.ActiveTarget?.ChoiceDescriptor?.Id);

            // Pick a stance -> should commit and close drawer
            drawer.SearchText = "Punishing Stance";
            drawer.SelectVisibleCard(0);

            Assert.AreEqual("Punishing Stance", session.GetFeatChoice(featSlot, "stance"));
            Assert.IsFalse(drawer.Visible);
            Assert.IsNull(pickerCoordinator.ActiveTarget);
        }

        [TestMethod]
        public void PickerCoordinator_FeatWithMultiOptionDependsOn_AutoAdvancesClassThenStance() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Swordsage");
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);

            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(2);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());
            var featSlot = session.GetFeatSlots()[3][0];

            pickerCoordinator.OpenFeatSlotPicker(2, featSlot);
            drawer.HideInvalidChoices = false;
            drawer.SearchText = "Martial Stance";
            drawer.SelectVisibleCard(0);

            // 2 adept classes -> should auto-advance to "class" first
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual(PickerTargetKind.FeatChoice, pickerCoordinator.ActiveTarget?.Kind);
            Assert.AreEqual("class", pickerCoordinator.ActiveTarget?.ChoiceDescriptor?.Id);

            drawer.SearchText = "Swordsage";
            drawer.SelectVisibleCard(0);

            Assert.AreEqual("Swordsage", session.GetFeatChoice(featSlot, "class"));
            // Now auto-advanced to "stance"
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual("stance", pickerCoordinator.ActiveTarget?.ChoiceDescriptor?.Id);
        }

        [TestMethod]
        public void PickerCoordinator_UncatalogedLegacyChoiceFeat_UsesTemporaryFreeTextFallback() {
            var customFeatJson = new JObject {
                ["name"] = "Custom Legacy Feat",
                ["choice"] = "uncataloged custom topic"
            };
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.FeatsMap["Custom Legacy Feat"] = new SubsystemElement(customFeatJson);

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, customCatalog);
            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());
            var featSlot = session.GetFeatSlots()[1][0];

            pickerCoordinator.OpenFeatSlotPicker(0, featSlot);
            drawer.SearchText = "Custom Legacy Feat";
            drawer.SelectVisibleCard(0);

            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(drawer.IsFreeTextVisible);
            Assert.AreEqual(PickerTargetKind.FeatChoice, pickerCoordinator.ActiveTarget?.Kind);

            drawer.SubmitFreeText("Dragonkind");

            Assert.AreEqual("Dragonkind", session.GetFeatChoice(featSlot, ""));
            Assert.IsFalse(drawer.Visible);
        }

        [TestMethod]
        public void PickerCoordinator_ClassFeatureChoice_CommitsAndAutoAdvancesToNextChoice() {
            var featureJson = new JObject {
                ["name"] = "Scholarly Focus",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "field",
                        ["label"] = "Field of Study",
                        ["domain"] = "FreeText"
                    },
                    new JObject {
                        ["id"] = "specialty",
                        ["label"] = "Specialty",
                        ["domain"] = "FreeText"
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "Scholar",
                hitDie: 6,
                classFeatures: new[] { new[] { new ClassFeature(featureJson) } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["Scholar"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Scholar");
            var session = new CharacterSession(character, customCatalog);
            var tabCoordinator = new CharacterTabCoordinator(session);
            tabCoordinator.SelectLevel(0);

            using var host = new Form { Size = new Size(800, 600) };
            using var drawer = new PickerDrawerControl();
            host.Controls.Add(drawer);
            host.Show();

            using var pickerCoordinator = new PickerCoordinator(tabCoordinator, drawer, SubsystemUIRegistry.CreateDefault());
            var granted = session.GetGrantedClassFeatures(0).Single();

            pickerCoordinator.OpenClassFeatureChoicePicker(0, granted.Slot, granted.ClassFeature.Id, granted.ClassFeature.Choices[0]);
            Assert.IsTrue(drawer.Visible);
            Assert.IsTrue(drawer.IsFreeTextVisible);

            drawer.SubmitFreeText("Arcana");
            Assert.AreEqual("Arcana", session.GetClassFeatureChoice(granted.Slot, "Scholarly Focus", "field"));

            // Auto-advanced to second child sub-choice "specialty"
            Assert.IsTrue(drawer.Visible);
            Assert.AreEqual(PickerTargetKind.ClassFeatureChoice, pickerCoordinator.ActiveTarget?.Kind);
            Assert.AreEqual("specialty", pickerCoordinator.ActiveTarget?.ChoiceDescriptor?.Id);

            drawer.SubmitFreeText("Abjuration");
            Assert.AreEqual("Abjuration", session.GetClassFeatureChoice(granted.Slot, "Scholarly Focus", "specialty"));
            Assert.IsFalse(drawer.Visible);
        }
    }
}
