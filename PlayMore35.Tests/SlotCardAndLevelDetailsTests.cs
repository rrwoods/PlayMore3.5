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
            using var host = new Panel();
            using var card = new FeatSlotCard(session, slot, "Level 1 Feat", "Martial Stance", "Choose feat...", null, nodes);
            host.Controls.Add(card);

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

            using var host = new Panel();
            using var card = new FeatSlotCard(session, slot, "Level 1 Feat", "Power Attack", "Choose feat...", null, Array.Empty<ResolvedChoiceNode>());
            host.Controls.Add(card);

            Assert.IsTrue(card.Chrome.IsClearButtonVisible);
            card.Chrome.ClearButton!.PerformClick();

            Assert.IsTrue(string.IsNullOrEmpty(session.GetFeat(slot)));
        }

        [TestMethod]
        public void ClassFeatureSlotCard_RendersSubChoicesWithWarningBadgeAndClearRaisesClearedEvent() {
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
                classFeatures: new[] { new[] { new ClassFeature(stanceFeatureJson) } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["ShadowDisciple"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("ShadowDisciple");
            var session = new CharacterSession(character, customCatalog);

            var granted = session.GetGrantedClassFeatures(0).Single();
            session.SetClassFeatureChoice(granted.Slot, granted.ClassFeature.Id, "stance", "Island of Blades");

            var nodes = ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, granted, 1);
            using var host = new Panel();
            using var card = new ClassFeatureSlotCard(new FeatureDisplayRow(granted, nodes));
            bool clearedRaised = false;
            card.Cleared += (s, e) => clearedRaised = true;
            host.Controls.Add(card);

            Assert.AreEqual(1, card.SubChoiceNodes.Count);
            Assert.IsTrue(card.SubChoiceNodes[0].IsPillVisible);
            Assert.IsTrue(card.SubChoiceNodes[0].WarningBadge.Visible);
            Assert.AreEqual("⚠", card.SubChoiceNodes[0].WarningBadge.Text);
            Assert.IsFalse(card.Chrome.IsClearButtonVisible);
            Assert.IsNotNull(card.ClearChoiceButton);
            Assert.IsTrue(card.ClearChoiceButton!.Visible);

            card.ClearChoiceButton.PerformClick();

            Assert.IsTrue(clearedRaised);
            Assert.AreEqual("Island of Blades", session.GetClassFeatureChoice(granted.Slot, granted.ClassFeature.Id, "stance"));
        }

        [TestMethod]
        public void ClassFeatureSlotCard_RendersDescriptionLabelAndGrowsVerticallyWhenPresent() {
            const string descriptionText =
                "Initiate martial maneuvers from Diamond Mind, Iron Heart, Stone Dragon, Tiger Claw, and White Raven. " +
                "Ready maneuvers by exercising for 5 minutes, and recover all expended maneuvers with a swift action.";
            var featureWithDesc = new ClassFeature(
                name: "martial maneuvers",
                description: descriptionText);
            var featureWithoutDesc = new ClassFeature(name: "uncanny dodge");
            var customClass = new CharacterClass(
                name: "TestBlade",
                hitDie: 12,
                classFeatures: new[] { new[] { featureWithDesc, featureWithoutDesc } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["TestBlade"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("TestBlade");
            var session = new CharacterSession(character, customCatalog);

            var granted = session.GetGrantedClassFeatures(0);
            using var host = new Panel();
            using var cardWithDesc = new ClassFeatureSlotCard(new FeatureDisplayRow(granted[0], System.Array.Empty<ResolvedChoiceNode>()));
            using var cardWithoutDesc = new ClassFeatureSlotCard(new FeatureDisplayRow(granted[1], System.Array.Empty<ResolvedChoiceNode>()));
            host.Controls.Add(cardWithDesc);
            host.Controls.Add(cardWithoutDesc);

            Assert.AreEqual(descriptionText, cardWithDesc.DescriptionText);
            Assert.IsTrue(cardWithDesc.Height > cardWithoutDesc.Height, "Card with description should grow vertically.");
            Assert.AreEqual("", cardWithoutDesc.DescriptionText);
            Assert.AreEqual(44, cardWithoutDesc.Height);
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
                classFeatures: new[] { new[] { new ClassFeature(featureJson) } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["Tracker"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Tracker");
            var session = new CharacterSession(character, customCatalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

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

            var granted = session.GetGrantedClassFeatures(0).Single();
            Assert.AreEqual("Undead", session.GetClassFeatureChoice(granted.Slot, "Favored Enemy", "enemy"));
            Assert.IsFalse(drawer.Visible);

            // Click '×' clear button next to the choice pill on the refreshed ClassFeatureSlotCard -> clears via PickerCoordinator
            var refreshedCfCard = details.ClassFeatureSlotCards[0];
            Assert.IsFalse(refreshedCfCard.Chrome.IsClearButtonVisible);
            Assert.IsNotNull(refreshedCfCard.ClearChoiceButton);
            refreshedCfCard.ClearChoiceButton!.PerformClick();

            Assert.IsNull(session.GetClassFeatureChoice(granted.Slot, "Favored Enemy", "enemy"));
            Assert.IsNull(details.ClassFeatureSlotCards[0].ClearChoiceButton);
        }

        [TestMethod]
        public void LevelDetailsControl_PassiveClassFeaturePanel_RendersClassFeatureDescription() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Barbarian w/pounce + frenzy");
            var session = new CharacterSession(character, catalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var allLabelTexts = GetAllLabels(details).Select(l => l.Text).ToList();
            var whirlingFrenzy = catalog.GetClass("Barbarian w/pounce + frenzy").ClassFeatures[0]
                .Single(f => f.Name == "whirling frenzy");

            CollectionAssert.Contains(allLabelTexts, whirlingFrenzy.Description);
        }

        private static IEnumerable<Label> GetAllLabels(Control root) {
            foreach (Control child in root.Controls) {
                if (child is Label lbl) yield return lbl;
                foreach (var nested in GetAllLabels(child)) yield return nested;
            }
        }

        [TestMethod]
        public void LevelDetailsControl_WeaponFocusChoice_UpdatesFeatSlotCardImmediatelyAfterSelection() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            // Open feat picker on first feat slot and select Weapon Focus
            details.FeatSlotCards[0].TriggerClick();
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "Weapon Focus";
            var cardsFlow = (FlowLayoutPanel)drawer.Controls.Find("flpPickerCards", true).Single();
            var wfCard = cardsFlow.Controls.OfType<DetailedOptionCard>().First(c => c.Visible && c.TitleText == "Weapon Focus");
            wfCard.Chrome.GetType();
            typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(wfCard, new object[] { EventArgs.Empty });

            // Drawer should auto-advance to Weapon Focus sub-choice ("Choose weapon")
            Assert.IsTrue(drawer.Visible);
            drawer.SearchText = "Longsword";
            drawer.SelectVisibleCard(0);

            // Drawer closes and FeatSlotCard immediately shows "longsword" without switching tabs
            Assert.IsFalse(drawer.Visible);
            Assert.AreEqual("Weapon Focus", details.FeatSlotCards[0].ValueText);
            Assert.AreEqual(1, details.FeatSlotCards[0].SubChoiceNodes.Count);
            Assert.AreEqual("→ longsword", details.FeatSlotCards[0].SubChoiceNodes[0].PillButton!.Text);
            Assert.IsTrue(details.FeatSlotCards[0].SubChoiceNodes[0].PillButton!.Visible);
        }

        [TestMethod]
        public void LevelDetailsControl_AndCoordinator_ShowPassiveClassFeaturesForWarbladeCaseInsensitively() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("warblade");
            var session = new CharacterSession(character, catalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var granted = tabControl.Coordinator.GetGrantedClassFeatures(0);
            Assert.IsTrue(granted.Count > 0);
            Assert.IsFalse(string.IsNullOrWhiteSpace(tabControl.Coordinator.GetClassFeatureSummary(0)));

            var details = tabControl.LevelDetailsControl;
            var labels = details.Controls.Find("flpLevelDetails", true).Single()
                .Controls.OfType<Control>()
                .SelectMany(c => c.Controls.OfType<Control>())
                .ToList();
            Assert.IsFalse(labels.Any(c => c.Text.Contains("No new class features")));
        }

        [TestMethod]
        public void LevelDetailsControl_TailorsSubsystemHeadings_OmitsWhenEmpty_AndUsesNoFeatsText() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter"); // Lv 1
            character.classLevels.Add("Warblade"); // Lv 2 (Warblade 1: no feat slots at Lv 2, has maneuvers/stances)
            character.classLevels.Add("Fighter"); // Lv 3 (Fighter 2: has Fighter bonus feat + Lv 3 feat, no subsystems)
            character.assignedAbilityScores[Constants.CON] = 14; // +2 CON
            var session = new CharacterSession(character, catalog);
            session.SetRolledHp(1, 8);

            using var host = new Panel { Size = new Size(1100, 900) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);

            // Level 2 (Warblade 1): no feat slots, has tailored subsystem headings
            tabControl.Coordinator.SelectLevel(1);
            var rightHeader = tabControl.RightPaneHeaderBar;
            var lblHitDie = (Label)rightHeader.Controls.Find("lblLevelHitDie", true).Single();
            Assert.AreEqual("+ 2 CON (10 total)", lblHitDie.Text);

            var lv2Labels = CollectLabels(tabControl.LevelDetailsControl);
            Assert.IsTrue(lv2Labels.Any(l => l.Text == "No feats at Level 2."));
            Assert.IsFalse(lv2Labels.Any(l => l.Text.Contains("OTHER PROGRESSION CHOICES")));
            Assert.IsTrue(lv2Labels.Any(l => l.Text == "MANEUVERS KNOWN"));

            // Level 3 (Fighter 2): no subsystem headings at all
            tabControl.Coordinator.SelectLevel(2);
            var lv3Labels = CollectLabels(tabControl.LevelDetailsControl);
            Assert.IsFalse(lv3Labels.Any(l => l.Text.Contains("OTHER PROGRESSION CHOICES")));
            Assert.IsFalse(lv3Labels.Any(l => l.Text.Contains("No subsystem choices")));

            // Open picker drawer -> should expand to ~50% of BuildTabControl height
            tabControl.Coordinator.SelectLevel(0);
            tabControl.LevelDetailsControl.FeatSlotCards[0].TriggerClick();
            Assert.IsTrue(tabControl.PickerDrawerControl.Visible);
            Assert.IsTrue(tabControl.PickerDrawerControl.Height >= 350, $"Expected taller drawer, got {tabControl.PickerDrawerControl.Height}");
        }

        private static List<Label> CollectLabels(Control root) {
            var result = new List<Label>();
            foreach (Control c in root.Controls) {
                if (c is Label lbl) {
                    result.Add(lbl);
                }
                result.AddRange(CollectLabels(c));
            }
            return result;
        }

        [TestMethod]
        public void ClassFeatureSlotCard_PlacesDescriptionBelowTitleAndSubChoicesBelowDescription() {
            var featureJson = new JObject {
                ["name"] = "Elemental Attunement",
                ["description"] = "Choose an elemental aspect to attune with.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "aspect_1",
                        ["key"] = "aspect",
                        ["label"] = "Choose Aspect",
                        ["domain"] = "FreeText"
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "Attuner",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature(featureJson) } });
            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.ClassesMap["Attuner"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Attuner");
            var session = new CharacterSession(character, customCatalog);

            var granted = session.GetGrantedClassFeatures(0).Single();
            var nodes = ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, granted, 1);

            using var host = new Panel();
            using var card = new ClassFeatureSlotCard(new FeatureDisplayRow(granted, nodes));
            host.Controls.Add(card);

            var labels = card.Controls.OfType<Label>().ToList();
            var titleLabel = labels.Single(l => l.Text == "Elemental Attunement");
            var descLabel = labels.Single(l => l.Text == "Choose an elemental aspect to attune with.");
            var subChoicesFlow = card.Controls.OfType<FlowLayoutPanel>().Single();

            int titleIndex = card.Controls.IndexOf(titleLabel);
            int descIndex = card.Controls.IndexOf(descLabel);
            int subChoicesIndex = card.Controls.IndexOf(subChoicesFlow);

            Assert.IsTrue(titleIndex >= 0 && descIndex > titleIndex,
                $"Expected description control (index={descIndex}) to follow title control (index={titleIndex}) in card hierarchy.");
            Assert.IsTrue(subChoicesIndex > descIndex,
                $"Expected SubChoiceFlow (index={subChoicesIndex}) to follow description control (index={descIndex}) in card hierarchy.");
            Assert.IsTrue(subChoicesFlow.Visible, "Expected SubChoiceFlow to be visible when inline choice nodes exist.");
            Assert.AreEqual(1, card.SubChoiceNodes.Count);
        }

        [TestMethod]
        public void LevelDetailsControl_CatalogOnlySubsystemClassFeatureChoice_PicksViaDockedPickerAndPublishesChoiceBinding() {
            var aspectsDef = new PlayMore35.Subsystems.SubsystemDefinition("synthetic_aspects", "Synthetic Aspects") {
                ElementType = "aspect"
            };
            var flame = new PlayMore35.Subsystems.SubsystemElement(new JObject {
                ["name"] = "Flame",
                ["type"] = "aspect",
                ["description"] = "Attune to fire.",
                ["favored_weapon"] = "scimitar"
            });
            var frost = new PlayMore35.Subsystems.SubsystemElement(new JObject {
                ["name"] = "Frost",
                ["type"] = "aspect",
                ["description"] = "Attune to ice.",
                ["favored_weapon"] = "halberd"
            });
            aspectsDef.Elements["Flame"] = flame;
            aspectsDef.Elements["Frost"] = frost;

            var featureJson = new JObject {
                ["name"] = "Elemental Attunement",
                ["description"] = "Select an elemental aspect.",
                ["choices"] = new JArray {
                    new JObject {
                        ["id"] = "aspect_1",
                        ["key"] = "aspect",
                        ["label"] = "Aspect",
                        ["domain"] = "synthetic_aspects"
                    }
                }
            };
            var customClass = new CharacterClass(
                name: "Attuner",
                hitDie: 8,
                classFeatures: new[] { new[] { new ClassFeature(featureJson) } });

            var customCatalog = new FakeRulesCatalog(inner: catalog);
            customCatalog.RegisterSubsystem(aspectsDef);
            customCatalog.ClassesMap["Attuner"] = customClass;

            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Attuner");
            var session = new CharacterSession(character, customCatalog);

            using var host = new Panel { Size = new Size(1100, 760) };
            using var tabControl = new BuildTabControl();
            host.Controls.Add(tabControl);

            tabControl.BindSession(session);
            tabControl.Coordinator.SelectLevel(0);

            var details = tabControl.LevelDetailsControl;
            var drawer = tabControl.PickerDrawerControl;

            Assert.AreEqual(1, details.ClassFeatureSlotCards.Count);
            var cfCard = details.ClassFeatureSlotCards[0];

            // Clicking the sub-choice pill opens PickerDrawerControl with catalog-only SubsystemElements (no ISubsystemUI required)
            cfCard.SubChoiceNodes[0].TriggerClick();
            Assert.IsTrue(drawer.Visible);
            Assert.IsFalse(drawer.IsFreeTextVisible);

            drawer.SearchText = "Flame";
            drawer.SelectVisibleCard(0);

            Assert.IsFalse(drawer.Visible);
            var granted = session.GetGrantedClassFeatures(0).Single();
            Assert.AreEqual("Flame", session.GetClassFeatureChoice(granted.Slot, "Elemental Attunement", "aspect_1"));
            Assert.AreEqual("→ Flame", details.ClassFeatureSlotCards[0].SubChoiceNodes[0].PillButton!.Text);

            CollectionAssert.AreEqual(
                new[] { "scimitar" },
                session.ChoiceBindings.Resolve("aspect.favored_weapon", ChoiceBindingScope.Character()).ToList());
        }
    }
}
