using System;
using System.Collections.Generic;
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
using PlayMore35.UI.Subsystems.PactMagic;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class BinderClassTests {
        private static CharacterSession CreateBinderSession(int binderLevel) {
            var catalog = new GameRulesCatalog();
            var character = new Character {
                race = "Human",
                assignedAbilityScores = new Dictionary<string, int> {
                    ["STR"] = 10,
                    ["DEX"] = 10,
                    ["CON"] = 10,
                    ["INT"] = 10,
                    ["WIS"] = 10,
                    ["CHA"] = 14
                }
            };
            character.classLevels.Clear();
            for (int i = 0; i < binderLevel; i++) {
                character.classLevels.Add("Binder");
                character.rolledHitDice.Add(5);
            }
            var session = new CharacterSession(character, catalog);
            session.Recalculate();
            return session;
        }

        private static void BindVestige(CharacterSession session, string vestigeName, string verb = "bind_good_pact", int slotIndex = 0) {
            session.PerformAction(new SheetAction {
                Name = $"Bind {vestigeName} slot {slotIndex}",
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = slotIndex,
                Element = vestigeName,
                Verb = verb,
                Source = "Binder"
            });
            session.Recalculate();
        }

        private static void UnbindVestige(CharacterSession session, int slotIndex = 0) {
            session.PerformAction(new SheetAction {
                Name = $"Unbind slot {slotIndex}",
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = slotIndex,
                Verb = "unbind"
            });
            session.Recalculate();
        }

        // Source: Tome of Magic, pp. 9-12 (Table 1-1)
        [TestMethod]
        public void Binder_ChassisAndBonusFeats_MatchTable1_1() {
            var catalog = new GameRulesCatalog();
            var binder = catalog.GetClass("Binder");
            Assert.IsNotNull(binder);
            Assert.AreEqual(8, binder.HitDie);
            Assert.AreEqual(2, binder.SkillPoints);
            Assert.AreEqual(CharacterClass.BonusProgression.MEDIUM, binder.BaseAttackBonus);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, binder.BaseFortSave);
            Assert.AreEqual(CharacterClass.BonusProgression.SLOW, binder.BaseRefSave);
            Assert.AreEqual(CharacterClass.BonusProgression.FAST, binder.BaseWillSave);
            Assert.AreEqual(20, binder.ClassFeatures.Count);

            var session = CreateBinderSession(20);
            var featSlots = session.GetFeatSlots();
            Assert.IsTrue(featSlots[4].Contains(ProgressionSlotKey.Class("Binder", 4)));
            Assert.IsTrue(featSlots[11].Contains(ProgressionSlotKey.Class("Binder", 11)));
            Assert.IsTrue(featSlots[18].Contains(ProgressionSlotKey.Class("Binder", 18)));
            Assert.AreEqual(4, session.GetStatistic("number of vestiges").Value);
        }

        // Source: Tome of Magic, p. 11 (Suppress Sign)
        [TestMethod]
        public void Binder_SuppressSign_ActiveOnlyWithGoodPact_InSpecialActions() {
            var session = CreateBinderSession(2);

            // Unbound: no Suppress Sign
            Assert.AreEqual(0, session.GetStatistic("bound vestiges").Value);
            Assert.AreEqual(0, session.GetStatistic("good pacts").Value);
            Assert.IsFalse(session.GetTextEffects()[SPECIAL_ACTIONS].Any(t => t.Name == "suppress sign"));

            // Poor pact: bound vestiges == 1, good pacts == 0 -> still no Suppress Sign
            BindVestige(session, "Amon", "bind_poor_pact", 0);
            Assert.AreEqual(1, session.GetStatistic("bound vestiges").Value);
            Assert.AreEqual(0, session.GetStatistic("good pacts").Value);
            Assert.IsFalse(session.GetTextEffects()[SPECIAL_ACTIONS].Any(t => t.Name == "suppress sign"));

            // Good pact: good pacts == 1 -> Suppress Sign appears in Special Actions
            UnbindVestige(session, 0);
            BindVestige(session, "Amon", "bind_good_pact", 0);
            Assert.AreEqual(1, session.GetStatistic("bound vestiges").Value);
            Assert.AreEqual(1, session.GetStatistic("good pacts").Value);
            var suppress = session.GetTextEffects()[SPECIAL_ACTIONS].FirstOrDefault(t => t.Name == "suppress sign");
            Assert.IsNotNull(suppress);
            Assert.IsNotNull(suppress.Resource);
            Assert.AreEqual("swift", suppress.Resource.ActionType);
            Assert.AreEqual(AT_WILL, suppress.Resource.RechargeTime.unit);
        }

        // Source: Tome of Magic, p. 11 (Pact Augmentation)
        [TestMethod]
        public void Binder_PactAugmentation_ScalesCountAndAppliesStackingEffectsWhileBound() {
            Assert.AreEqual(1, CreateBinderSession(2).GetControllableChoices().Single(c => c.Name == "Pact Augmentation").Count);
            Assert.AreEqual(2, CreateBinderSession(5).GetControllableChoices().Single(c => c.Name == "Pact Augmentation").Count);
            Assert.AreEqual(3, CreateBinderSession(10).GetControllableChoices().Single(c => c.Name == "Pact Augmentation").Count);
            Assert.AreEqual(4, CreateBinderSession(16).GetControllableChoices().Single(c => c.Name == "Pact Augmentation").Count);

            var session = CreateBinderSession(20);
            var choice = session.GetControllableChoices().Single(c => c.Name == "Pact Augmentation");
            Assert.AreEqual(5, choice.Count);
            Assert.AreEqual(PACT_MAGIC, choice.Category);
            Assert.IsFalse(choice.IsVisible, "Pact Augmentation should be hidden when no vestige is bound.");

            int baseHp = session.GetStatistic(MAX_HP).Value;
            int baseAc = session.GetStatistic(AC).Value;
            int baseFort = session.GetStatistic(FORT_SAVES).Value;
            int baseInit = session.GetStatistic(INITIATIVE).Value;

            session.SetRuntimeChoice("Pact Augmentation", 0, "+5 hit points");
            session.SetRuntimeChoice("Pact Augmentation", 1, "+5 hit points");
            session.SetRuntimeChoice("Pact Augmentation", 2, "+1 insight to AC");
            session.SetRuntimeChoice("Pact Augmentation", 3, "+1 insight to AC");
            session.SetRuntimeChoice("Pact Augmentation", 4, "Fire resistance 5");

            // Still unbound -> bonuses must not apply yet
            Assert.AreEqual(baseHp, session.GetStatistic(MAX_HP).Value);
            Assert.AreEqual(baseAc, session.GetStatistic(AC).Value);

            // Bind a vestige -> choices become visible and stack
            BindVestige(session, "Naberius", "bind_good_pact", 0);
            choice = session.GetControllableChoices().Single(c => c.Name == "Pact Augmentation");
            Assert.IsTrue(choice.IsVisible);
            Assert.AreEqual(baseHp + 10, session.GetStatistic(MAX_HP).Value);
            Assert.AreEqual(baseAc + 2, session.GetStatistic(AC).Value);
            Assert.IsTrue(session.GetTextEffects()[RESIST].Any(t => t.Description == "fire 5"));

            // Swap to DR 1/— x2, saves x1, initiative x1, fire resistance x1
            session.SetRuntimeChoice("Pact Augmentation", 0, "DR 1/—");
            session.SetRuntimeChoice("Pact Augmentation", 1, "DR 1/—");
            session.SetRuntimeChoice("Pact Augmentation", 2, "+1 insight on saves");
            session.SetRuntimeChoice("Pact Augmentation", 3, "+2 insight on initiative");
            session.SetRuntimeChoice("Pact Augmentation", 4, "Fire resistance 5");

            Assert.AreEqual(baseFort + 1, session.GetStatistic(FORT_SAVES).Value);
            Assert.AreEqual(baseInit + 2, session.GetStatistic(INITIATIVE).Value);
            Assert.IsTrue(session.GetTextEffects()[DR].Any(t => t.Description == "2/—"));

            // Character JSON round-trip preserves runtime choices
            var savedJson = (JObject)session.Character.ToJson();
            var reloaded = new Character(savedJson);
            CollectionAssert.AreEqual(
                new[] { "DR 1/—", "DR 1/—", "+1 insight on saves", "+2 insight on initiative", "Fire resistance 5" },
                reloaded.runtimeChoiceValues["Pact Augmentation"]);

            // Unbind -> bonuses deactivate
            UnbindVestige(session, 0);
            Assert.AreEqual(baseFort, session.GetStatistic(FORT_SAVES).Value);
            Assert.AreEqual(baseInit, session.GetStatistic(INITIATIVE).Value);
            Assert.IsFalse(session.GetTextEffects()[DR].Any(t => t.Description.Contains("/—")));
        }

        // Source: Tome of Magic, p. 11 (Soul Guardian)
        [TestMethod]
        public void Binder_SoulGuardian_GatesImmunitiesAndSlipperyMindOnBoundVestiges() {
            var session = CreateBinderSession(19);

            // Unbound: none of the Soul Guardian effects are active
            var unboundText = session.GetTextEffects();
            Assert.IsFalse(unboundText[IMMUNE].Any(t => t.Description == "fear"));
            Assert.IsFalse(unboundText[SAVES].Any(t => t.Name == "soul guardian (slippery mind)"));
            Assert.IsFalse(unboundText[IMMUNE].Any(t => t.Description == "energy drain and negative levels"));
            Assert.IsFalse(unboundText[IMMUNE].Any(t => t.Description == "mind-affecting spells and abilities"));

            // Bound (even on a poor pact): all four Soul Guardian abilities activate
            BindVestige(session, "Amon", "bind_poor_pact", 0);
            var boundText = session.GetTextEffects();
            Assert.IsTrue(boundText[IMMUNE].Any(t => t.Description == "fear"));
            Assert.IsTrue(boundText[SAVES].Any(t => t.Name == "soul guardian (slippery mind)"));
            Assert.IsTrue(boundText[IMMUNE].Any(t => t.Description == "energy drain and negative levels"));
            Assert.IsTrue(boundText[IMMUNE].Any(t => t.Description == "mind-affecting spells and abilities"));
        }

        private sealed class StubSubsystemUIHost : ISubsystemUIHost {
            public ICharacterSession Session { get; }
            public StubSubsystemUIHost(ICharacterSession session) => Session = session;
            public void RequestRecalculate() => Session.Recalculate();
            public void RequestEffectsRefresh() { }
            public void RequestTimelineRefresh() { }
        }

        // Source: Tome of Magic, p. 11 (Pact Augmentation UI on Vestiges tab)
        [TestMethod]
        public void PactMagicTabPage_ShowsPactMagicPanelWithDropdownsWhenBound() {
            var session = CreateBinderSession(5);
            var host = new StubSubsystemUIHost(session);

            using (var form = new Form { ShowInTaskbar = false, Opacity = 0 })
            using (var tabControl = new TabControl { Dock = DockStyle.Fill }) {
                var picker = new PactMagicElementPicker(session, new ElementPickerContext { ElementType = "vestige" });
                var tabPage = new PactMagicTabPage(host, picker);
                tabControl.TabPages.Add(tabPage);
                form.Controls.Add(tabControl);
                form.Show();

                Assert.IsFalse(tabPage.PactMagicEffectsPanel.Visible, "Panel should be hidden when no vestige is bound.");

                BindVestige(session, "Naberius", "bind_good_pact", 0);
                tabPage.RefreshTab();

                Assert.IsTrue(tabPage.PactMagicEffectsPanel.Visible, "Panel should be visible when bound with Pact Augmentation.");
                var combos = FindControls<ComboBox>(tabPage.PactMagicEffectsView).Where(c => c.Visible).ToList();
                Assert.AreEqual(2, combos.Count, "Level 5 Binder should have 2 Pact Augmentation dropdowns.");

                int baseAc = session.GetStatistic(AC).Value;
                combos[0].SelectedItem = "+1 insight to AC";
                Assert.AreEqual(baseAc + 1, session.GetStatistic(AC).Value);
            }
        }

        // Source: Tome of Magic, p. 11 (Soul Guardian: Slippery Mind in Saves section)
        [TestMethod]
        public void SavesSectionControl_DisplaysSavesCategoryEffectsBelowCards() {
            var session = CreateBinderSession(9);
            BindVestige(session, "Amon", "bind_good_pact", 0);

            using (var savesSection = new SavesSectionControl(session)) {
                savesSection.Update(session.GetTextEffects());
                Assert.IsTrue(savesSection.EffectListView.HasContent);
                Assert.IsTrue(savesSection.EffectListView.Visible);
            }
        }

        private static IEnumerable<T> FindControls<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T typed) {
                    yield return typed;
                }
                foreach (var nested in FindControls<T>(child)) {
                    yield return nested;
                }
            }
        }
    }
}
