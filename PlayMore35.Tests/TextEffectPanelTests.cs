using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class TextEffectPanelTests {
        private IRulesCatalog catalog;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void TextEffectPanel_EffectWithInlineParameterAndAssociatedActions_RendersInlineLabeledFieldAndContextMenu() {
            var panel = new TextEffectPanel {
                Tag = SOCIAL,
                DisplayStyle = TextEffectPanel.DisplayMode.MULTI_LINE_WITHOUT_HEADER
            };

            var namedAction = new SheetAction { Name = "Add Stack" }
                .AdjustParam("Test Aura stacks", 1);
            var unnamedAction = new SheetAction()
                .AdjustParam("Test Aura stacks", 2);

            var effect = new Effect("Test Aura")
                .SetParameter("stacks")
                .AddAction(namedAction)
                .AddAction(unnamedAction)
                .AddText(SOCIAL, "Aura social description.");

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ExternalEffectsMap["Test Aura"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject {
                ["effect"] = effect.ToJson()
            });

            var character = new Character();
            character.externalEffects.Add("Test Aura");
            var session = new CharacterSession(character, fakeCatalog);

            using (var form = new MainForm(session)) {
                panel.Initialize(form);
                panel.Update(session.GetTextEffects());

                var effectLabel = panel.Controls.OfType<Label>().FirstOrDefault(l => l.Text == FormUtils.INDENT + "Test Aura");
                Assert.IsNotNull(effectLabel, "Effect label should be rendered.");
                Assert.IsTrue(effectLabel.Visible);
                Assert.IsFalse(panel.GetFlowBreak(effectLabel), "Effect label should not break flow before its inline LabeledField.");

                var paramField = panel.Controls.OfType<LabeledField>().FirstOrDefault(f => f.lblName.Text == "stacks");
                Assert.IsNotNull(paramField, "Inline LabeledField with ParameterLabel should be rendered.");
                Assert.IsTrue(paramField.Visible);
                Assert.AreEqual(0, paramField.Value);
                Assert.IsTrue(panel.GetFlowBreak(paramField), "Inline LabeledField should end the flow row.");

                Assert.IsNotNull(effectLabel.ContextMenuStrip, "Effect label should have ContextMenuStrip for associatedAction entries.");
                Assert.AreEqual(2, effectLabel.ContextMenuStrip.Items.Count);
                Assert.AreEqual("Add Stack", effectLabel.ContextMenuStrip.Items[0].Text);
                Assert.AreEqual("Use Test Aura", effectLabel.ContextMenuStrip.Items[1].Text);

                effectLabel.ContextMenuStrip.Items[0].PerformClick();
                panel.Update(session.GetTextEffects());
                Assert.AreEqual(1, session.Character.paramValues["Test Aura stacks"]);
                Assert.AreEqual(1, paramField.Value);

                effectLabel.ContextMenuStrip.Items[1].PerformClick();
                panel.Update(session.GetTextEffects());
                Assert.AreEqual(3, session.Character.paramValues["Test Aura stacks"]);
                Assert.AreEqual(3, paramField.Value);

                // Removing the effect hides both the label and its inline parameter field
                character.externalEffects.Remove("Test Aura");
                session.Recalculate();
                panel.Update(session.GetTextEffects());
                Assert.IsFalse(effectLabel.Visible);
                Assert.IsFalse(paramField.Visible);
            }
        }

        [TestMethod]
        public void TextEffectPanel_MultiCategoryEffectWithInlineParameter_SynchronizesInlineLabeledFieldsAcrossPanels() {
            var socialPanel = new TextEffectPanel {
                Tag = SOCIAL,
                DisplayStyle = TextEffectPanel.DisplayMode.MULTI_LINE_WITHOUT_HEADER
            };
            var actionsPanel = new TextEffectPanel {
                Tag = ACTIONS,
                DisplayStyle = TextEffectPanel.DisplayMode.MULTI_LINE_WITH_HEADER
            };

            var effect = new Effect("Multi Category Aura")
                .SetParameter("counter")
                .AddText(SOCIAL, "Social part.")
                .AddText(ACTIONS, "Actions part.");

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ExternalEffectsMap["Multi Category Aura"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject {
                ["effect"] = effect.ToJson()
            });

            var character = new Character();
            character.externalEffects.Add("Multi Category Aura");
            var session = new CharacterSession(character, fakeCatalog);

            using (var form = new MainForm(session)) {
                socialPanel.Initialize(form);
                actionsPanel.Initialize(form);

                var textEffects = session.GetTextEffects();
                socialPanel.Update(textEffects);
                actionsPanel.Update(textEffects);

                var socialField = socialPanel.Controls.OfType<LabeledField>().FirstOrDefault(f => f.lblName.Text == "counter");
                var actionsField = actionsPanel.Controls.OfType<LabeledField>().FirstOrDefault(f => f.lblName.Text == "counter");

                Assert.IsNotNull(socialField, "Social panel should render inline LabeledField.");
                Assert.IsNotNull(actionsField, "Actions panel should render inline LabeledField.");
                Assert.AreEqual(0, socialField.Value);
                Assert.AreEqual(0, actionsField.Value);

                session.SetParameter("Multi Category Aura counter", 4);
                textEffects = session.GetTextEffects();
                socialPanel.Update(textEffects);
                actionsPanel.Update(textEffects);

                Assert.AreEqual(4, socialField.Value, "Social panel inline LabeledField should synchronize with updated parameter.");
                Assert.AreEqual(4, actionsField.Value, "Actions panel inline LabeledField should synchronize with updated parameter.");
                Assert.AreSame(socialField, socialPanel.Controls.OfType<LabeledField>().Single(f => f.lblName.Text == "counter"), "Social panel should recycle its LabeledField.");
                Assert.AreSame(actionsField, actionsPanel.Controls.OfType<LabeledField>().Single(f => f.lblName.Text == "counter"), "Actions panel should recycle its LabeledField.");
            }
        }

        [TestMethod]
        public void TextEffectPanel_RecycledEffectLabel_UpdatesContextMenuStripWhenAssociatedActionsChange() {
            var panel = new TextEffectPanel {
                Tag = SOCIAL,
                DisplayStyle = TextEffectPanel.DisplayMode.MULTI_LINE_WITHOUT_HEADER
            };

            var testCatalog = new FakeRulesCatalog(inner: catalog);
            var character = new Character();
            character.externalEffects.Add("Recycled Aura");

            var initialAction = new SheetAction { Name = "Initial Action" }
                .AdjustParam("Recycled Aura stacks", 1);

            var initialEffect = new Effect("Recycled Aura")
                .SetParameter("stacks")
                .AddAction(initialAction)
                .AddText(SOCIAL, "Initial social description.");

            testCatalog.ExternalEffectsMap["Recycled Aura"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject { ["effect"] = initialEffect.ToJson() });
            var session = new CharacterSession(character, testCatalog);

            using (var form = new MainForm(session)) {
                panel.Initialize(form);
                panel.Update(session.GetTextEffects());

                var effectLabel = panel.Controls.OfType<Label>().Single(l => l.Text == FormUtils.INDENT + "Recycled Aura");
                Assert.IsNotNull(effectLabel.ContextMenuStrip);
                Assert.AreEqual(1, effectLabel.ContextMenuStrip.Items.Count);
                Assert.AreEqual("Initial Action", effectLabel.ContextMenuStrip.Items[0].Text);

                var updatedEffect = new Effect("Recycled Aura")
                    .SetParameter("stacks")
                    .AddAction(new SheetAction { Name = "Updated Action 1" }.AdjustParam("Recycled Aura stacks", 2))
                    .AddAction(new SheetAction { Name = "Updated Action 2" }.AdjustParam("Recycled Aura stacks", 5))
                    .AddText(SOCIAL, "Updated social description.");

                testCatalog.ExternalEffectsMap["Recycled Aura"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject { ["effect"] = updatedEffect.ToJson() });
                session.Recalculate();
                panel.Update(session.GetTextEffects());

                var recycledLabel = panel.Controls.OfType<Label>().Single(l => l.Text == FormUtils.INDENT + "Recycled Aura");
                Assert.AreSame(effectLabel, recycledLabel, "Effect label should be recycled.");
                Assert.IsNotNull(recycledLabel.ContextMenuStrip);
                Assert.AreEqual(2, recycledLabel.ContextMenuStrip.Items.Count);
                Assert.AreEqual("Updated Action 1", recycledLabel.ContextMenuStrip.Items[0].Text);
                Assert.AreEqual("Updated Action 2", recycledLabel.ContextMenuStrip.Items[1].Text);

                recycledLabel.ContextMenuStrip.Items[1].PerformClick();
                panel.Update(session.GetTextEffects());
                Assert.AreEqual(5, session.Character.paramValues["Recycled Aura stacks"]);
            }
        }
        [TestMethod]
        public void MainForm_LoadCharacterAfterDefaultCharacter_WhirlingFrenzyContextMenuOperatesOnLoadedSession() {
            string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"pm35_barbarian_{System.Guid.NewGuid():N}.json");
            try {
                var loadedChar = new Character { name = "Loaded Barbarian" };
                loadedChar.classLevels.Clear();
                loadedChar.classLevels.Add("Barbarian");
                System.IO.File.WriteAllText(tempPath, loadedChar.ToJson().ToString());

                using (var form = new MainForm()) {
                    form.Show();
                    Application.DoEvents();

                    // On default character, whirling frenzy is present in atkOptionsPanel
                    var atkOptionsPanel = (TextEffectPanel)form.Controls.Find("atkOptionsPanel", true).First();
                    var defaultFlagBox = atkOptionsPanel.Controls.OfType<CheckBox>().FirstOrDefault(c => c.Text == "whirling frenzy");
                    Assert.IsNotNull(defaultFlagBox, "whirling frenzy should exist on default character");

                    // Right click "Use whirling frenzy" on default character works
                    var defaultMenuItem = defaultFlagBox.ContextMenuStrip.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Text == "Use whirling frenzy");
                    Assert.IsNotNull(defaultMenuItem, "'Use whirling frenzy' context menu item should exist");
                    defaultMenuItem.PerformClick();
                    Application.DoEvents();

                    Assert.IsTrue(form.Session.HasFlag("whirling frenzy"), "Default character should enter whirling frenzy");
                    Assert.AreEqual(1, form.Session.Character.paramValues["whirling frenzy used"], "Default character should have 1 used charge");
                    var defaultSession = form.Session;

                    // Now load the temp Barbarian character
                    form.LoadCharacter(tempPath);
                    Application.DoEvents();

                    // Loaded character should start without whirling frenzy active and 0 uses
                    Assert.IsFalse(form.Session.HasFlag("whirling frenzy"), "Loaded character should not be in whirling frenzy initially");
                    int initialUsed = form.Session.Character.paramValues.TryGetValue("whirling frenzy used", out int u) ? u : 0;
                    Assert.AreEqual(0, initialUsed, "Loaded character should have 0 whirling frenzy uses initially");

                    var loadedFlagBox = atkOptionsPanel.Controls.OfType<CheckBox>().FirstOrDefault(c => c.Text == "whirling frenzy");
                    Assert.IsNotNull(loadedFlagBox, "whirling frenzy should exist on loaded character");
                    var loadedMenuItem = loadedFlagBox.ContextMenuStrip.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Text == "Use whirling frenzy");
                    Assert.IsNotNull(loadedMenuItem, "'Use whirling frenzy' context menu item should exist on loaded character");

                    // Use whirling frenzy on loaded character
                    loadedMenuItem.PerformClick();
                    Application.DoEvents();

                    // Verify defaultSession is untouched
                    Assert.AreEqual(1, defaultSession.Character.paramValues["whirling frenzy used"], "Default session should not be mutated when acting on loaded character");

                    Assert.IsTrue(form.Session.HasFlag("whirling frenzy"), "Loaded character should enter whirling frenzy when 'Use whirling frenzy' is clicked");
                    Assert.AreEqual(1, form.Session.Character.paramValues["whirling frenzy used"], "Loaded character should have 1 used charge after 'Use whirling frenzy'");
                }
            } finally {
                if (System.IO.File.Exists(tempPath)) {
                    System.IO.File.Delete(tempPath);
                }
            }
        }

        [TestMethod]
        public void TextEffectPanel_RecycledFlagUsesLabel_UpdatesWhenMaxUsesChanges() {
            var catalog = new GameRulesCatalog();
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var atkOptionsPanel = (TextEffectPanel)form.Controls.Find("atkOptionsPanel", true).First();
                Assert.IsFalse(atkOptionsPanel.Controls.OfType<CheckBox>().Any(c => c.Text == "whirling frenzy"));

                // Add Barbarian 1 -> whirling frenzy appears with 1/day
                session.AddLevel();
                session.SetClassLevel(1, "Barbarian");
                form.RefreshEffects();
                Application.DoEvents();

                var usesLabel = atkOptionsPanel.Controls.OfType<Label>().FirstOrDefault(l => l.Text == "free 1/day");
                Assert.IsNotNull(usesLabel, "Expected 'free 1/day' uses label for whirling frenzy");

                // Add Extra Rage-like modifier (+2 uses) -> recycled usesLabel updates to 3/day
                var testCatalog = new FakeRulesCatalog(inner: catalog);
                testCatalog.ExternalEffectsMap["Extra Frenzy"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject {
                    ["effect"] = new Effect("Extra Frenzy")
                        .AddModifier("whirling frenzy uses", new Modifier(2, ModifierTypes.UNTYPED))
                        .ToJson()
                });
                character.externalEffects.Add("Extra Frenzy");
                var session2 = new CharacterSession(character, testCatalog);
                using (var form2 = new MainForm(session2)) {
                    form2.Show();
                    Application.DoEvents();
                    var panel2 = (TextEffectPanel)form2.Controls.Find("atkOptionsPanel", true).First();
                    Assert.IsTrue(panel2.Controls.OfType<Label>().Any(l => l.Text == "free 3/day"));
                }

                // Also verify directly on the same TextEffectPanel instance when recycled
                var freshChar = new Character();
                freshChar.classLevels.Clear();
                freshChar.classLevels.Add("Barbarian");
                var session1 = new CharacterSession(freshChar, testCatalog);
                var dummyPanel = new TextEffectPanel {
                    Tag = ATK_OPTIONS,
                    DisplayStyle = TextEffectPanel.DisplayMode.MULTI_LINE_WITH_HEADER
                };
                using (var hostForm = new MainForm(session1)) {
                    dummyPanel.Initialize(hostForm);
                    dummyPanel.Update(session1.GetTextEffects());
                    var firstUses = dummyPanel.Controls.OfType<Label>().First(l => l.Text == "free 1/day");

                    // Replace session with 3/day uses and update the same panel
                    freshChar.externalEffects.Add("Extra Frenzy");
                    var upgradedSession = new CharacterSession(freshChar, testCatalog);
                    using (var hostForm2 = new MainForm(upgradedSession)) {
                        dummyPanel.Initialize(hostForm2);
                        dummyPanel.Update(upgradedSession.GetTextEffects());
                        Assert.AreEqual("free 3/day", firstUses.Text, "Recycled usesLabel must update its Text when MaxUses changes.");
                    }
                }
            }
        }
    }
}

