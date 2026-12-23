using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class SkillTextSectionControlTests {
        private IRulesCatalog catalog;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void SkillDeclaration_InitializesCleanlyWithDefaults() {
            var decl1 = new SkillDeclaration("Survival");
            Assert.AreEqual("Survival", decl1.Skill);
            Assert.IsNull(decl1.DisableCondition);
            Assert.IsNull(decl1.DisableReason);

            var decl2 = new SkillDeclaration(LISTEN, "deafened");
            Assert.AreEqual(LISTEN, decl2.Skill);
            Assert.AreEqual("deafened", decl2.DisableCondition);
            Assert.AreEqual("Deafened", decl2.DisableReason);

            var decl3 = new SkillDeclaration(SPOT, "blinded", "Sightless");
            Assert.AreEqual(SPOT, decl3.Skill);
            Assert.AreEqual("blinded", decl3.DisableCondition);
            Assert.AreEqual("Sightless", decl3.DisableReason);
        }

        [TestMethod]
        public void SkillTextSectionControl_InitializesControlsCorrectly() {
            var session = new CharacterSession(new Character(), catalog);
            var control = new SkillTextSectionControl(
                "Senses",
                session,
                null,
                new SkillDeclaration(LISTEN, disableCondition: "deafened"),
                new SkillDeclaration(SPOT, disableCondition: "blinded")
            );
            var section = new CharacterSectionControl("Senses", control);

            Assert.AreEqual("SENSES", section.HeaderLabel.Text);
            Assert.AreEqual(2, control.SkillLabels.Count);
            Assert.IsNotNull(control.EffectListView);
        }

        [TestMethod]
        public void SkillTextSectionControl_Update_HandlesActiveAndDisabledConditions() {
            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ExternalEffectsMap["Test Conditions"] = new ExternalEffect(new Newtonsoft.Json.Linq.JObject {
                ["effect"] = new Effect("Test Conditions").ToJson(),
                ["flags"] = new Newtonsoft.Json.Linq.JArray(
                    new Newtonsoft.Json.Linq.JObject { ["name"] = "deafened", ["category"] = "Conditions" },
                    new Newtonsoft.Json.Linq.JObject { ["name"] = "blinded", ["category"] = "Conditions" }
                )
            });

            var character = new Character();
            character.externalEffects.Add("Test Conditions");
            var session = new CharacterSession(character, fakeCatalog);

            using (var form = new Form()) {
                var control = new SkillTextSectionControl(
                    "Senses",
                    session,
                    null,
                    new SkillDeclaration(LISTEN, disableCondition: "deafened"),
                    new SkillDeclaration(SPOT, disableCondition: "blinded")
                );
                form.Controls.Add(control);

                var textEffects = session.GetTextEffects();

                // When neither condition is active:
                control.Update(textEffects);
                Assert.IsTrue(control.SkillLabels[0].Text.StartsWith("Listen"));
                Assert.IsTrue(control.SkillLabels[0].Text.EndsWith(","));
                Assert.IsFalse(control.SkillLabels[0].Text.Contains("\u2014"));
                Assert.IsTrue(control.SkillLabels[1].Text.StartsWith("Spot"));
                Assert.IsFalse(control.SkillLabels[1].Text.EndsWith(","));
                Assert.IsFalse(control.SkillLabels[1].Text.Contains("\u2014"));

                // When deafened:
                session.SetFlag("deafened", true);
                control.Update(session.GetTextEffects());
                Assert.AreEqual("Listen \u2014,", control.SkillLabels[0].Text);
                Assert.IsFalse(control.SkillLabels[1].Text.Contains("\u2014"));

                // When blinded as well:
                session.SetFlag("blinded", true);
                control.Update(session.GetTextEffects());
                Assert.AreEqual("Listen \u2014,", control.SkillLabels[0].Text);
                Assert.AreEqual("Spot \u2014", control.SkillLabels[1].Text);
            }
        }

        [TestMethod]
        public void SkillTextSectionControl_ExplorationSection_UpdatesWithSurvivalSearchAndExplorationTextEffects() {
            var character = new Character();
            var session = new CharacterSession(character, catalog);

            using (var form = new Form { StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-2000, -2000), ShowInTaskbar = false }) {
                var control = new SkillTextSectionControl(
                    EXPLORATION,
                    session,
                    null,
                    new SkillDeclaration(SURVIVAL),
                    new SkillDeclaration(SEARCH)
                );
                var section = new CharacterSectionControl("Exploration", control);
                form.Controls.Add(section);
                form.Show();

                Assert.AreEqual("EXPLORATION", section.HeaderLabel.Text);
                Assert.AreEqual(2, control.SkillLabels.Count);
                Assert.AreEqual(EXPLORATION, control.EffectListView.Category);

                // Give character Track and Endurance feats
                session.AddLevel();
                session.SetClassLevel(1, "Barbarian");
                session.AddLevel();
                session.SetClassLevel(2, "Barbarian");
                session.SetFeat(ProgressionSlotKey.Advancement(1), "Track");
                session.SetFeat(ProgressionSlotKey.Advancement(3), "Endurance");

                var textEffects = session.GetTextEffects();
                Assert.IsTrue(textEffects.ContainsKey(EXPLORATION), "Exploration category must be present in text effects.");
                Assert.IsTrue(textEffects[EXPLORATION].Any(t => t.Name == "Track"), "Track effect should be in Exploration.");
                Assert.IsTrue(textEffects[EXPLORATION].Any(t => t.Name == "Endurance"), "Endurance effect should be in Exploration.");

                control.Update(textEffects);

                // Verify single-row skill labels with commas
                Assert.IsTrue(control.SkillLabels[0].Text.StartsWith("Survival"));
                Assert.IsTrue(control.SkillLabels[0].Text.EndsWith(","));
                Assert.IsTrue(control.SkillLabels[1].Text.StartsWith("Search"));
                Assert.IsFalse(control.SkillLabels[1].Text.EndsWith(","));

                // Verify EffectListView is visible and contains the exploration text effects
                Assert.IsTrue(control.EffectListView.Visible, "EffectListView should be visible when character has exploration text effects.");
                Assert.IsTrue(control.Visible, "Exploration section control should be visible.");
            }
        }

        [TestMethod]
        public void SkillTextSectionControl_SocialSection_UpdatesWithDiplomacyBluffAndVestigeInfluenceTextEffects() {
            var character = new Character();
            character.classLevels[0] = "Binder";
            character.assignedAbilityScores[CHA] = 14;
            character.skillRanks[DIPLOMACY] = new List<int> { 4 };
            character.skillRanks[BLUFF] = new List<int> { 2 };
            var session = new CharacterSession(character, catalog);

            using (var form = new Form { StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-2000, -2000), ShowInTaskbar = false }) {
                var control = new SkillTextSectionControl(
                    SOCIAL,
                    session,
                    null,
                    new SkillDeclaration(DIPLOMACY),
                    new SkillDeclaration(BLUFF)
                );
                var section = new CharacterSectionControl("Social", control);
                form.Controls.Add(section);
                form.Show();

                Assert.AreEqual("SOCIAL", section.HeaderLabel.Text);
                Assert.AreEqual(2, control.SkillLabels.Count);
                Assert.AreEqual(SOCIAL, control.EffectListView.Category);

                // Bind a vestige with Social influence (Aym) with poor pact so influence is contributed
                Assert.IsTrue(session.IsSubsystemActive("pact_magic"), "pact_magic SubsystemEngine should be active for Binder.");
                session.PerformAction(new SheetAction {
                    Subsystem = "pact_magic",
                    SlotGroup = "vestiges",
                    SlotIndex = 0,
                    Element = "Aym",
                    Source = "Binder",
                    Verb = "bind_poor_pact"
                });

                var textEffects = session.GetTextEffects();
                Assert.IsTrue(textEffects.ContainsKey(SOCIAL), "Social category must be present in text effects.");
                Assert.IsTrue(textEffects[SOCIAL].Any(t => t.Name == "Aym's influence"), "Aym's influence should be in Social.");

                control.Update(textEffects);

                // Verify single-row skill labels with modifiers and commas
                Assert.AreEqual("Diplomacy +6,", control.SkillLabels[0].Text);
                Assert.AreEqual("Bluff +4", control.SkillLabels[1].Text);

                // Verify EffectListView is visible and contains vestige influence text effects
                Assert.IsTrue(control.EffectListView.Visible, "EffectListView should be visible when vestige influence is active.");
                Assert.IsTrue(control.Visible, "Social section control should be visible.");
            }
        }
    }
}
