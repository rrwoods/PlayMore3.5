using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.UI;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class EffectListViewIntegrationTests {
        private IRulesCatalog catalog;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        private static IEnumerable<T> FindDescendants<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T match) {
                    yield return match;
                }
                foreach (var nested in FindDescendants<T>(child)) {
                    yield return nested;
                }
            }
        }

        private static EffectListView FindEffectListView(Control root, string category) {
            return FindDescendants<EffectListView>(root).First(v => v.Category == category);
        }

        [TestMethod]
        public void EffectListView_EffectWithInlineParameterAndAssociatedActions_RendersInlineParameterStepperAndContextMenu() {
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

            using (var form = new Form { StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-2000, -2000), ShowInTaskbar = false }) {
                var view = new EffectListView(SOCIAL, session, null, EffectListView.DisplayMode.MultiLine);
                form.Controls.Add(view);
                form.Show();
                view.Update(session.GetTextEffects());

                var effectLabel = FindDescendants<Label>(view).FirstOrDefault(l => l.Text == "\u2022 Test Aura");
                Assert.IsNotNull(effectLabel, "Effect label should be rendered.");
                Assert.IsTrue(effectLabel.Visible);

                var paramStepper = FindDescendants<ParameterStepper>(view).FirstOrDefault(p => p.NameLabel.Text == "stacks");
                Assert.IsNotNull(paramStepper, "Inline ParameterStepper with ParameterLabel should be rendered.");
                Assert.IsTrue(paramStepper.Visible);
                Assert.AreEqual(0, paramStepper.Value);
                Assert.AreSame(effectLabel.Parent, paramStepper.Parent, "Effect label and inline ParameterStepper should share the same row container.");

                Assert.IsNotNull(effectLabel.ContextMenuStrip, "Effect label should have ContextMenuStrip for associatedAction entries.");
                Assert.AreEqual(2, effectLabel.ContextMenuStrip.Items.Count);
                Assert.AreEqual("Add Stack", effectLabel.ContextMenuStrip.Items[0].Text);
                Assert.AreEqual("Use Test Aura", effectLabel.ContextMenuStrip.Items[1].Text);

                effectLabel.ContextMenuStrip.Items[0].PerformClick();
                view.Update(session.GetTextEffects());
                Assert.AreEqual(1, session.Character.paramValues["Test Aura stacks"]);
                Assert.AreEqual(1, paramStepper.Value);

                effectLabel.ContextMenuStrip.Items[1].PerformClick();
                view.Update(session.GetTextEffects());
                Assert.AreEqual(3, session.Character.paramValues["Test Aura stacks"]);
                Assert.AreEqual(3, paramStepper.Value);

                // Removing the effect hides the row and clears HasContent
                character.externalEffects.Remove("Test Aura");
                session.Recalculate();
                view.Update(session.GetTextEffects());
                Assert.IsFalse(effectLabel.Parent.Visible);
                Assert.IsFalse(view.HasContent);
            }
        }

        [TestMethod]
        public void EffectListView_MultiCategoryEffectWithInlineParameter_SynchronizesInlineParameterSteppersAcrossViews() {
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

            using (var form = new Form()) {
                var socialView = new EffectListView(SOCIAL, session, null, EffectListView.DisplayMode.MultiLine);
                var actionsView = new EffectListView(ACTIONS, session, null, EffectListView.DisplayMode.MultiLine);
                form.Controls.Add(socialView);
                form.Controls.Add(actionsView);

                var textEffects = session.GetTextEffects();
                socialView.Update(textEffects);
                actionsView.Update(textEffects);

                var socialStepper = FindDescendants<ParameterStepper>(socialView).FirstOrDefault(p => p.NameLabel.Text == "counter");
                var actionsStepper = FindDescendants<ParameterStepper>(actionsView).FirstOrDefault(p => p.NameLabel.Text == "counter");

                Assert.IsNotNull(socialStepper, "Social view should render inline ParameterStepper.");
                Assert.IsNotNull(actionsStepper, "Actions view should render inline ParameterStepper.");
                Assert.AreEqual(0, socialStepper.Value);
                Assert.AreEqual(0, actionsStepper.Value);

                session.SetParameter("Multi Category Aura counter", 4);
                textEffects = session.GetTextEffects();
                socialView.Update(textEffects);
                actionsView.Update(textEffects);

                Assert.AreEqual(4, socialStepper.Value, "Social view inline ParameterStepper should synchronize with updated parameter.");
                Assert.AreEqual(4, actionsStepper.Value, "Actions view inline ParameterStepper should synchronize with updated parameter.");
                Assert.AreSame(socialStepper, FindDescendants<ParameterStepper>(socialView).Single(p => p.NameLabel.Text == "counter"), "Social view should recycle its ParameterStepper.");
                Assert.AreSame(actionsStepper, FindDescendants<ParameterStepper>(actionsView).Single(p => p.NameLabel.Text == "counter"), "Actions view should recycle its ParameterStepper.");
            }
        }

        [TestMethod]
        public void EffectListView_RecycledEffectLabel_UpdatesContextMenuStripWhenAssociatedActionsChange() {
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

            using (var form = new Form { StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-2000, -2000), ShowInTaskbar = false }) {
                var view = new EffectListView(SOCIAL, session, null, EffectListView.DisplayMode.MultiLine);
                form.Controls.Add(view);
                form.Show();
                view.Update(session.GetTextEffects());

                var effectLabel = FindDescendants<Label>(view).Single(l => l.Text == "\u2022 Recycled Aura");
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
                view.Update(session.GetTextEffects());

                var recycledLabel = FindDescendants<Label>(view).Single(l => l.Text == "\u2022 Recycled Aura");
                Assert.AreSame(effectLabel, recycledLabel, "Effect label should be recycled.");
                Assert.IsNotNull(recycledLabel.ContextMenuStrip);
                Assert.AreEqual(2, recycledLabel.ContextMenuStrip.Items.Count);
                Assert.AreEqual("Updated Action 1", recycledLabel.ContextMenuStrip.Items[0].Text);
                Assert.AreEqual("Updated Action 2", recycledLabel.ContextMenuStrip.Items[1].Text);

                recycledLabel.ContextMenuStrip.Items[1].PerformClick();
                view.Update(session.GetTextEffects());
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

                var initialChar = new Character();
                initialChar.classLevels[0] = "Barbarian";
                var initialSession = new CharacterSession(initialChar, new GameRulesCatalog());
                using (var form = new MainForm(initialSession)) {
                    form.Show();
                    Application.DoEvents();

                    // On default character, whirling frenzy is present in ATK_OPTIONS EffectListView
                    var atkOptionsView = FindEffectListView(form, ATK_OPTIONS);
                    var defaultFlagBox = FindDescendants<CheckBox>(atkOptionsView).FirstOrDefault(c => c.Text == "whirling frenzy");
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

                    var loadedAtkOptionsView = FindEffectListView(form, ATK_OPTIONS);
                    var loadedFlagBox = FindDescendants<CheckBox>(loadedAtkOptionsView).FirstOrDefault(c => c.Text == "whirling frenzy");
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
        public void EffectListView_RecycledFlagUsesLabel_UpdatesWhenMaxUsesChanges() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            var session = new CharacterSession(character, catalog);

            using (var form = new MainForm(session)) {
                form.Show();
                Application.DoEvents();

                var atkOptionsView = FindEffectListView(form, ATK_OPTIONS);
                Assert.IsFalse(FindDescendants<CheckBox>(atkOptionsView).Any(c => c.Text == "whirling frenzy"));

                // Add Barbarian 1 -> whirling frenzy appears with 1/day
                session.AddLevel();
                session.SetClassLevel(1, "Barbarian");
                form.RefreshEffects();
                Application.DoEvents();

                var usesLabel = FindDescendants<Label>(atkOptionsView).FirstOrDefault(l => l.Text == "free 1/day");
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
                    var view2 = FindEffectListView(form2, ATK_OPTIONS);
                    Assert.IsTrue(FindDescendants<Label>(view2).Any(l => l.Text == "free 3/day"));
                }

                // Also verify directly on the same EffectListView instance when recycled
                var freshChar = new Character();
                freshChar.classLevels.Clear();
                freshChar.classLevels.Add("Barbarian");
                var session1 = new CharacterSession(freshChar, testCatalog);
                using (var hostForm = new Form()) {
                    var dummyView = new EffectListView(ATK_OPTIONS, session1, null, EffectListView.DisplayMode.MultiLine);
                    hostForm.Controls.Add(dummyView);
                    dummyView.Update(session1.GetTextEffects());
                    var firstUses = FindDescendants<Label>(dummyView).First(l => l.Text == "free 1/day");

                    freshChar.externalEffects.Add("Extra Frenzy");
                    session1.Recalculate();
                    dummyView.Update(session1.GetTextEffects());
                    Assert.AreEqual("free 3/day", firstUses.Text, "Recycled usesLabel must update its Text when MaxUses changes.");
                }
            }
        }
    }
}
