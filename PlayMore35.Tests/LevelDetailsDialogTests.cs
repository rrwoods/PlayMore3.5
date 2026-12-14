using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class LevelDetailsDialogTests {
        private static ICharacterSession LoadOdricSession() {
            var catalog = new GameRulesCatalog();
            FormUtils.availableFeats = catalog.Feats.Keys.OrderBy(x => x).ToList();
            var odricPath = TestEnvironment.FindOdricJsonPath();
            var character = new Character(JObject.Parse(File.ReadAllText(odricPath)));
            return new CharacterSession(character, catalog);
        }

        private static void SimulateLevelDetailsClickAndClose(LevelDetailsDialog dialog, int levelIndex) {
            dialog.PrepareLevel(levelIndex);
            dialog.SaveChanges();
        }

        private static bool MatchesBinding(object? tag, ProgressionSlotKey slot, string descId) =>
            tag is LevelDetailsDialog.ElementReceptorBinding b && b.FeatSlot.Equals(slot) && string.Equals(b.Descriptor?.Id, descId, StringComparison.OrdinalIgnoreCase);

        private static ElementReceptorControl FindFeatReceptor(LevelDetailsDialog dialog, ProgressionSlotKey slot) =>
            dialog.Controls.OfType<ElementReceptorControl>()
                .First(r => Equals(r.Tag, slot));

        private static DefaultElementPicker SelectFeatViaPicker(LevelDetailsDialog dialog, ProgressionSlotKey slot, string featName) {
            var receptor = FindFeatReceptor(dialog, slot);
            receptor.PerformClick();
            var picker = dialog.PickerHost.Controls.OfType<DefaultElementPicker>().First();
            picker.ViewModel.SelectElementByName(featName);
            return picker;
        }

        [TestMethod]
        public void PrepareLevel_FeatSlotLabels_UseFriendlyDisplayNames() {
            var session = LoadOdricSession();
            using (var dialog = new LevelDetailsDialog(session)) {
                // Level 1 (index 0): Advancement feat slot -> "Feat: Level 1"
                dialog.PrepareLevel(0);
                var lvl1Labels = dialog.Controls.OfType<Label>()
                    .Where(l => l.Text.StartsWith("Feat: "))
                    .Select(l => l.Text)
                    .ToList();
                CollectionAssert.Contains(lvl1Labels, "Feat: Level 1");

                // Level 3 (index 2): Advancement level 3 + Fighter 1 class bonus feat
                dialog.PrepareLevel(2);
                var lvl3Labels = dialog.Controls.OfType<Label>()
                    .Where(l => l.Text.StartsWith("Feat: "))
                    .Select(l => l.Text)
                    .ToList();
                CollectionAssert.Contains(lvl3Labels, "Feat: Level 3");
                CollectionAssert.Contains(lvl3Labels, "Feat: Fighter 1");

                // Level 4 (index 3): Fighter 2 class bonus feat
                dialog.PrepareLevel(3);
                var lvl4Labels = dialog.Controls.OfType<Label>()
                    .Where(l => l.Text.StartsWith("Feat: "))
                    .Select(l => l.Text)
                    .ToList();
                CollectionAssert.Contains(lvl4Labels, "Feat: Fighter 2");
            }
        }

        [TestMethod]
        public void Odric_ClickLevel4ThenOtherLevels_DoesNotShowWeaponFocusChoiceOnOtherLevels() {
            var session = LoadOdricSession();
            using (var dialog = new LevelDetailsDialog(session)) {
                // Click level 4 (index 3) first
                SimulateLevelDetailsClickAndClose(dialog, 3);

                // Now check levels 1, 2, and 3 (indices 0, 1, 2)
                for (int otherLevelIndex = 0; otherLevelIndex <= 2; otherLevelIndex++) {
                    dialog.PrepareLevel(otherLevelIndex);

                    var choiceLabels = dialog.Controls.OfType<Label>()
                        .Where(lbl => lbl.Text.StartsWith("Choose "))
                        .ToList();

                    Assert.AreEqual(
                        0,
                        choiceLabels.Count,
                        $"Level {otherLevelIndex + 1} should have no feat choice prompts in Controls, but found {choiceLabels.Count}: {string.Join(", ", choiceLabels.Select(l => l.Text))}"
                    );
                    Assert.AreEqual(
                        0,
                        dialog.GetCurrentFeatAssignments().Sum(fa => fa.Choices.Count),
                        $"Level {otherLevelIndex + 1} should report 0 feat choices."
                    );
                }
            }
        }

        [TestMethod]
        public void Odric_ClickLevels1To3ThenLevel4_PreservesWeaponFocusChoiceForLevel4() {
            for (int firstLevelIndex = 0; firstLevelIndex <= 2; firstLevelIndex++) {
                var session = LoadOdricSession();
                using (var dialog = new LevelDetailsDialog(session)) {
                    // Click level 1, 2, or 3 first
                    SimulateLevelDetailsClickAndClose(dialog, firstLevelIndex);

                    // Now open level 4 (index 3)
                    dialog.PrepareLevel(3);

                    var assignments = dialog.GetCurrentFeatAssignments();
                    var fighter2Slot = ProgressionSlotKey.Class("Fighter", 2);
                    var f2Assignment = assignments.FirstOrDefault(fa => fa.Slot.Equals(fighter2Slot));
                    Assert.IsNotNull(
                        f2Assignment,
                        $"Expected 'Fighter 2' feat assignment to be present when opening level 4 after level {firstLevelIndex + 1}."
                    );
                    Assert.IsTrue(
                        f2Assignment.Choices.TryGetValue("", out var weaponChoice),
                        $"Expected 'Fighter 2' feat choice to be present when opening level 4 after level {firstLevelIndex + 1}."
                    );
                    Assert.AreEqual(
                        "dagger",
                        weaponChoice,
                        $"Expected Weapon Focus choice 'dagger' to be preserved on level 4 after opening level {firstLevelIndex + 1}."
                    );
                }
            }
        }

        private static ICharacterSession CreateMinimalTwoLevelSession() {
            var catalog = new GameRulesCatalog();
            FormUtils.availableFeats = catalog.Feats.Keys.OrderBy(x => x).ToList();
            var character = new Character();
            character.classLevels = new System.Collections.Generic.List<string> { "Fighter", "Fighter" };
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Class("Fighter", 1), "Endurance"));
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Class("Fighter", 2),
                "Weapon Focus",
                new System.Collections.Generic.Dictionary<string, string> { { "", "dagger" } }));
            return new CharacterSession(character, catalog);
        }

        [TestMethod]
        public void Minimal_PrepareLevelWithChoiceThenPrepareLevelWithoutChoice_ClearsChoiceControls() {
            var session = CreateMinimalTwoLevelSession();
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(1);
                dialog.PrepareLevel(0);

                var choiceLabels = dialog.Controls.OfType<Label>()
                    .Where(lbl => lbl.Text.StartsWith("Choose "))
                    .ToList();

                Assert.AreEqual(
                    0,
                    choiceLabels.Count,
                    $"Level 1 has no feat with a choice, but dialog still contains: {string.Join(", ", choiceLabels.Select(l => l.Text))}"
                );
                Assert.AreEqual(0, dialog.GetCurrentFeatAssignments().Sum(fa => fa.Choices.Count));
            }
        }

        [TestMethod]
        public void Minimal_ClickLevelWithoutChoiceThenLevelWithChoice_PreservesOtherLevelFeatChoices() {
            var session = CreateMinimalTwoLevelSession();
            using (var dialog = new LevelDetailsDialog(session)) {
                SimulateLevelDetailsClickAndClose(dialog, 0);
                dialog.PrepareLevel(1);

                var fighter2Slot = ProgressionSlotKey.Class("Fighter", 2);
                var choiceInSession = session.GetFeatChoice(fighter2Slot, "");
                Assert.IsNotNull(
                    choiceInSession,
                    "Expected 'Fighter 2' feat choice to remain in Character after closing Level 1 dialog."
                );
                Assert.AreEqual("dagger", choiceInSession);

                var dialogAssignment = dialog.GetCurrentFeatAssignments().FirstOrDefault(fa => fa.Slot.Equals(fighter2Slot));
                Assert.IsNotNull(dialogAssignment);
                Assert.AreEqual("dagger", dialogAssignment.Choices[""]);
            }
        }

        [TestMethod]
        public void Minimal_ReplaceFeatWithChoiceWithFeatWithoutChoice_RemovesStaleFeatChoiceForThatSlot() {
            var session = CreateMinimalTwoLevelSession();
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(1);

                var fighter2Slot = ProgressionSlotKey.Class("Fighter", 2);
                SelectFeatViaPicker(dialog, fighter2Slot, "Endurance");

                dialog.SaveChanges();

                Assert.AreEqual("Endurance", session.GetFeat(fighter2Slot));
                Assert.IsNull(
                    session.GetFeatChoice(fighter2Slot, ""),
                    "Changing 'Fighter 2' from Weapon Focus to Endurance should remove its stale feat choice."
                );
            }
        }

        private static ICharacterSession CreateAdeptSession(params string[] classes) {
            var catalog = new GameRulesCatalog();
            FormUtils.availableFeats = catalog.Feats.Keys.OrderBy(x => x).ToList();
            var character = new Character {
                race = "human",
                classLevels = classes.ToList()
            };
            return new CharacterSession(character, catalog);
        }

        [TestMethod]
        public void MartialStudy_ZeroAdeptClasses_AutoSelectsFeats_NoClassDropdown() {
            // Level 1 Fighter (0 adept classes possessed)
            var session = CreateAdeptSession("Fighter");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var slot1 = ProgressionSlotKey.Advancement(1);
                SelectFeatViaPicker(dialog, slot1, "Martial Study");

                // Class dropdown should not be rendered
                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot1, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 0 adept classes exist.");

                // Maneuver receptor should be rendered
                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot1, "maneuver"));
                Assert.AreEqual(ReceptorState.Unmade, receptor.ViewModel.State);

                // Clicking receptor activates picker
                receptor.PerformClick();
                var pickerHost = dialog.PickerHost;
                Assert.IsTrue(pickerHost.Height > 0);
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                var names = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                Assert.IsTrue(names.Contains("Steel Wind"));
                Assert.IsFalse(names.Contains("Flame's Blessing"));

                picker.SelectManeuver("Steel Wind");
                dialog.SaveChanges();

                Assert.AreEqual("Feats", session.GetFeatChoice(slot1, "class"));
                Assert.AreEqual("Steel Wind", session.GetFeatChoice(slot1, "maneuver"));
            }
        }

        [TestMethod]
        public void MartialStudy_SingleAdeptClass_AutoSelectsAdeptClass_NoClassDropdown() {
            // Level 3 character with Fighter 1, Warblade 2 (1 adept class possessed)
            var session = CreateAdeptSession("Fighter", "Warblade", "Warblade");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Study");

                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot3, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 1 adept class exists.");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "maneuver"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Steel Wind");
                dialog.SaveChanges();

                Assert.AreEqual("Warblade", session.GetFeatChoice(slot3, "class"));
                Assert.AreEqual("Steel Wind", session.GetFeatChoice(slot3, "maneuver"));
            }
        }

        [TestMethod]
        public void MartialStudy_TwoOrMoreAdeptClasses_RendersClassDropdown_ContainsOnlyEligibleAdeptClasses() {
            // Level 3 character with Warblade 1, Crusader 2 (2 adept classes possessed)
            var session = CreateAdeptSession("Warblade", "Crusader", "Crusader");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Study");

                var classCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => MatchesBinding(cbo.Tag, slot3, "class"));
                Assert.IsNotNull(classCombo, "Class dropdown should be rendered when 2+ adept classes exist.");
                CollectionAssert.AreEquivalent(
                    new[] { "Crusader", "Warblade" },
                    classCombo.Items.Cast<string>().ToList(),
                    "Class dropdown should contain only the eligible adept classes (and not 'Feats')."
                );

                classCombo.SelectedItem = "Crusader";
                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "maneuver"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Crusader's Strike");

                dialog.SaveChanges();

                Assert.AreEqual("Crusader", session.GetFeatChoice(slot3, "class"));
                Assert.AreEqual("Crusader's Strike", session.GetFeatChoice(slot3, "maneuver"));
            }
        }

        [TestMethod]
        public void MartialStudy_ExceedsMaxManeuverLevel_DisplaysAdvisoryWarningBadge() {
            // Level 1 Fighter: IL = 1 for Feats, max maneuver level = 1
            var session = CreateAdeptSession("Fighter");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var slot1 = ProgressionSlotKey.Advancement(1);
                SelectFeatViaPicker(dialog, slot1, "Martial Study");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot1, "maneuver"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();

                // Disarming Strike is level 2
                var elem = session.Catalog.GetSubsystem("martial_maneuvers").Elements["Disarming Strike"];
                receptor.SelectedElement = elem;
                // Deliver via element delivered or simulate choice delivery
                receptor.PerformClick(); // active
                picker.SelectManeuver("Disarming Strike");

                Assert.IsTrue(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should be visible when maneuver level exceeds max level.");
                StringAssert.Contains(receptor.ViewModel.WarningTooltip, "exceeds maximum maneuver level");

                // Switch to level 1 maneuver (Steel Wind)
                picker.SelectManeuver("Steel Wind");
                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should not be visible when selection is valid.");
            }
        }

        [TestMethod]
        public void MartialStudy_UnmetDisciplinePrerequisite_DisplaysAdvisoryWarningBadge() {
            // Level 3 Swordsage (IL = 3, max maneuver level = 2, 0 Desert Wind maneuvers known)
            var session = CreateAdeptSession("Swordsage", "Swordsage", "Swordsage");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Study");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "maneuver"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                // Flashing Sun is level 2, requires 1 Desert Wind maneuver
                picker.SelectManeuver("Flashing Sun");

                Assert.IsTrue(receptor.ViewModel.IsWarningBadgeVisible);
                StringAssert.Contains(receptor.ViewModel.WarningTooltip, "Requires 1 Desert Wind maneuver, but only 0 known.");
            }
        }

        [TestMethod]
        public void MartialStudy_PrerequisiteMetByEarlierManeuver_NoWarningBadge() {
            // Level 3 Swordsage who already took Burning Blade at Level 1
            var session = CreateAdeptSession("Swordsage", "Swordsage", "Swordsage");
            var slot1 = ProgressionSlotKey.Advancement(1);
            var slot3 = ProgressionSlotKey.Advancement(3);
            session.Mutate(c => {
                c.feats.Add(new FeatAssignment(
                    slot1,
                    "Martial Study",
                    new System.Collections.Generic.Dictionary<string, string> { { "class", "Swordsage" }, { "maneuver", "Burning Blade" } }));
            });

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                SelectFeatViaPicker(dialog, slot3, "Martial Study");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "maneuver"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Flashing Sun");

                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should be hidden when prerequisite is met by earlier maneuver.");
            }
        }

        [TestMethod]
        public void MartialStudy_ReplaceFeatWithOtherFeat_RemovesStaleCompositeChoices() {
            var session = CreateAdeptSession("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            session.Mutate(c => {
                c.feats.Add(new FeatAssignment(
                    slot1,
                    "Martial Study",
                    new System.Collections.Generic.Dictionary<string, string> { { "class", "Feats" }, { "maneuver", "Steel Wind" } }));
            });

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                SelectFeatViaPicker(dialog, slot1, "Endurance");

                dialog.SaveChanges();

                Assert.AreEqual("Endurance", session.GetFeat(slot1));
                Assert.IsNull(session.GetFeatChoice(slot1, "class"));
                Assert.IsNull(session.GetFeatChoice(slot1, "maneuver"));
            }
        }

        [TestMethod]
        public void MartialStance_ZeroAdeptClasses_AutoSelectsFeats_NoClassDropdown() {
            // Level 1 Fighter (0 adept classes possessed)
            var session = CreateAdeptSession("Fighter");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var slot1 = ProgressionSlotKey.Advancement(1);
                SelectFeatViaPicker(dialog, slot1, "Martial Stance");

                // Class dropdown should not be rendered
                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot1, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 0 adept classes exist.");

                // Stance receptor should be rendered
                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot1, "stance"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.HideInvalidChoices = false;
                var names = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                Assert.IsTrue(names.Contains("Punishing Stance"));
                Assert.IsFalse(names.Contains("Steel Wind"));

                picker.SelectManeuver("Punishing Stance");
                dialog.SaveChanges();

                Assert.AreEqual("Feats", session.GetFeatChoice(slot1, "class"));
                Assert.AreEqual("Punishing Stance", session.GetFeatChoice(slot1, "stance"));
            }
        }

        [TestMethod]
        public void MartialStance_SingleAdeptClass_AutoSelectsAdeptClass_NoClassDropdown() {
            // Level 3 character with Fighter 1, Warblade 2 (1 adept class possessed)
            var session = CreateAdeptSession("Fighter", "Warblade", "Warblade");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Stance");

                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot3, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 1 adept class exists.");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "stance"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Punishing Stance");
                dialog.SaveChanges();

                Assert.AreEqual("Warblade", session.GetFeatChoice(slot3, "class"));
                Assert.AreEqual("Punishing Stance", session.GetFeatChoice(slot3, "stance"));
            }
        }

        [TestMethod]
        public void MartialStance_TwoOrMoreAdeptClasses_RendersClassDropdown_ContainsOnlyEligibleAdeptClasses() {
            // Level 3 character with Warblade 1, Crusader 2 (2 adept classes possessed)
            var session = CreateAdeptSession("Warblade", "Crusader", "Crusader");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Stance");

                var classCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => MatchesBinding(cbo.Tag, slot3, "class"));
                Assert.IsNotNull(classCombo, "Class dropdown should be rendered when 2+ adept classes exist.");
                CollectionAssert.AreEquivalent(
                    new[] { "Crusader", "Warblade" },
                    classCombo.Items.Cast<string>().ToList(),
                    "Class dropdown should contain only the eligible adept classes (and not 'Feats')."
                );

                classCombo.SelectedItem = "Crusader";
                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "stance"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Iron Guard's Glare");

                dialog.SaveChanges();

                Assert.AreEqual("Crusader", session.GetFeatChoice(slot3, "class"));
                Assert.AreEqual("Iron Guard's Glare", session.GetFeatChoice(slot3, "stance"));
            }
        }

        [TestMethod]
        public void MartialStance_ExceedsMaxManeuverLevel_DisplaysAdvisoryWarningBadge() {
            // Level 1 Fighter: IL = 1 for Feats, max maneuver level = 1
            var session = CreateAdeptSession("Fighter");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var slot1 = ProgressionSlotKey.Advancement(1);
                SelectFeatViaPicker(dialog, slot1, "Martial Stance");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot1, "stance"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();

                // Giant's Stance is level 5
                picker.SelectManeuver("Giant's Stance");

                Assert.IsTrue(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should be visible when stance level exceeds max level.");
                StringAssert.Contains(receptor.ViewModel.WarningTooltip, "exceeds maximum maneuver level");
            }
        }

        [TestMethod]
        public void MartialStance_NoKnownDisciplineManeuvers_DisplaysAdvisoryWarningBadge() {
            // Level 3 Swordsage with 0 Devoted Spirit maneuvers known
            var session = CreateAdeptSession("Swordsage", "Swordsage", "Swordsage");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Stance");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "stance"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                // Iron Guard's Glare is Devoted Spirit level 1 (0 prereqs in discipline, but Martial Stance requires knowing a maneuver in the discipline)
                picker.SelectManeuver("Iron Guard's Glare");

                Assert.IsTrue(receptor.ViewModel.IsWarningBadgeVisible);
                StringAssert.Contains(receptor.ViewModel.WarningTooltip, "Requires 1 Devoted Spirit maneuver, but only 0 known.");
            }
        }

        [TestMethod]
        public void MartialStance_PrerequisiteMetByEarlierManeuver_NoWarningBadge() {
            // Level 3 Crusader who already has Crusader's Strike (Devoted Spirit)
            var session = CreateAdeptSession("Crusader", "Crusader", "Crusader");
            var engine = (SubsystemEngine)session.GetSubsystem("martial_maneuvers");
            engine.AssignSlot("maneuvers", 0, "Crusader's Strike", source: "Crusader");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, "Martial Stance");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, slot3, "stance"));
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Iron Guard's Glare");

                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should be hidden when discipline maneuver is known.");
            }
        }

        [TestMethod]
        public void MartialStance_ReplaceFeatWithOtherFeat_RemovesStaleCompositeChoices() {
            var session = CreateAdeptSession("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);
            session.Mutate(c => {
                c.feats.Add(new FeatAssignment(
                    slot1,
                    "Martial Stance",
                    new System.Collections.Generic.Dictionary<string, string> { { "class", "Feats" }, { "stance", "Bolstering Voice" } }));
            });

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                SelectFeatViaPicker(dialog, slot1, "Endurance");

                dialog.SaveChanges();

                Assert.AreEqual("Endurance", session.GetFeat(slot1));
                Assert.IsNull(session.GetFeatChoice(slot1, "class"));
                Assert.IsNull(session.GetFeatChoice(slot1, "stance"));
            }
        }

        [TestMethod]
        public void DialogValidation_PendingChoicesAcrossSlotsAtSameLevel_SatisfiesPrerequisitesWithoutSpuriousWarning() {
            var session = CreateAdeptSession("Fighter");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var humanSlot = ProgressionSlotKey.Race("human", 1);
                // Slot "Human": select Martial Study -> Burning Blade (Desert Wind, 0 prereq)
                SelectFeatViaPicker(dialog, humanSlot, "Martial Study");

                var humanReceptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, humanSlot, "maneuver"));
                humanReceptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var humanPicker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                humanPicker.SelectManeuver("Burning Blade");

                var level1Slot = ProgressionSlotKey.Advancement(1);
                // Slot "Level 1": select Martial Stance -> Flame's Blessing (Desert Wind, requires 1 Desert Wind maneuver)
                SelectFeatViaPicker(dialog, level1Slot, "Martial Stance");

                var level1Receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => MatchesBinding(r.Tag, level1Slot, "stance"));
                level1Receptor.PerformClick();
                var level1Picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                level1Picker.SelectManeuver("Flame's Blessing");

                // Prerequisite of 1 Desert Wind maneuver for Flame's Blessing is met by pending choice in Human slot
                Assert.IsFalse(level1Receptor.ViewModel.IsWarningBadgeVisible, "Warning badge on Level 1 should be hidden because Human slot selected Burning Blade.");

                // If Human slot changes to non-Desert Wind maneuver (e.g. Steel Wind from Iron Heart)
                humanReceptor.PerformClick();
                var switchHumanPicker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                switchHumanPicker.SelectManeuver("Steel Wind");
                Assert.IsTrue(level1Receptor.ViewModel.IsWarningBadgeVisible, "Warning badge on Level 1 should appear because Desert Wind prerequisite is no longer met.");
                StringAssert.Contains(level1Receptor.ViewModel.WarningTooltip, "Requires 1 Desert Wind maneuver, but only 0 known.");

                // If Human slot switches back to Burning Blade, warning badge clears immediately
                switchHumanPicker.SelectManeuver("Burning Blade");
                Assert.IsFalse(level1Receptor.ViewModel.IsWarningBadgeVisible, "Warning badge on Level 1 should clear when prerequisite is restored.");
            }
        }

        private static (ICharacterSession session, SubsystemElement syntheticFeat) CreateSyntheticFeatSession(SubsystemElement syntheticFeat, params string[] classes) {
            var innerCatalog = new GameRulesCatalog();
            var fakeCatalog = new FakeRulesCatalog(inner: innerCatalog);
            string featName = syntheticFeat.Name;
            fakeCatalog.FeatsMap[featName] = syntheticFeat;
            foreach (var kvp in innerCatalog.Feats) {
                if (!fakeCatalog.FeatsMap.ContainsKey(kvp.Key)) {
                    fakeCatalog.FeatsMap[kvp.Key] = kvp.Value;
                }
            }
            FormUtils.availableFeats = fakeCatalog.Feats.Keys.OrderBy(x => x).ToList();
            var character = new Character {
                race = "human",
                classLevels = classes.ToList()
            };
            var session = new CharacterSession(character, fakeCatalog);
            return (session, syntheticFeat);
        }

        private static SubsystemElement CreateSyntheticClassTargetedFeat(string featName = "Synthetic Adept Feat", string filter = "Adept", string fallback = "Feats") {
            return new SubsystemElement(new JObject(
                new JProperty("name", featName),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "class"),
                        new JProperty("label", "Target Class"),
                        new JProperty("domain", "CharacterClasses"),
                        new JProperty("filter", filter),
                        new JProperty("fallback", fallback)
                    )
                ))
            ));
        }

        [TestMethod]
        public void SyntheticClassTargetedFeat_ZeroEligibleClasses_AutoSelectsFallback_NoClassDropdown() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var (session, _) = CreateSyntheticFeatSession(syntheticFeat, "Fighter");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var slot1 = ProgressionSlotKey.Advancement(1);
                SelectFeatViaPicker(dialog, slot1, syntheticFeat.Name);

                // Class dropdown should not be rendered
                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot1, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 0 eligible classes exist.");

                dialog.SaveChanges();
                Assert.AreEqual("Feats", session.GetFeatChoice(slot1, "class"));
            }
        }

        [TestMethod]
        public void SyntheticClassTargetedFeat_SingleEligibleClass_AutoSelectsClass_NoClassDropdown() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var (session, _) = CreateSyntheticFeatSession(syntheticFeat, "Fighter", "Warblade", "Warblade");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, syntheticFeat.Name);

                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot3, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 1 eligible class exists.");

                dialog.SaveChanges();
                Assert.AreEqual("Warblade", session.GetFeatChoice(slot3, "class"));
            }
        }

        [TestMethod]
        public void SyntheticClassTargetedFeat_TwoOrMoreEligibleClasses_RendersClassDropdown_ContainsOnlyEligibleClasses() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var (session, _) = CreateSyntheticFeatSession(syntheticFeat, "Warblade", "Crusader", "Crusader");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, syntheticFeat.Name);

                var classCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => MatchesBinding(cbo.Tag, slot3, "class"));
                Assert.IsNotNull(classCombo, "Class dropdown should be rendered when 2+ eligible classes exist.");
                CollectionAssert.AreEquivalent(
                    new[] { "Crusader", "Warblade" },
                    classCombo.Items.Cast<string>().ToList(),
                    "Class dropdown should contain only the eligible classes."
                );

                classCombo.SelectedItem = "Crusader";
                dialog.SaveChanges();

                Assert.AreEqual("Crusader", session.GetFeatChoice(slot3, "class"));
            }
        }

        [TestMethod]
        public void SyntheticClassTargetedFeat_ExistingChoicePreserved_InitializesSelection() {
            var syntheticFeat = CreateSyntheticClassTargetedFeat();
            var (session, _) = CreateSyntheticFeatSession(syntheticFeat, "Warblade", "Crusader", "Crusader");
            var slot3 = ProgressionSlotKey.Advancement(3);
            session.Mutate(c => {
                c.feats.Add(new FeatAssignment(
                    slot3,
                    syntheticFeat.Name,
                    new System.Collections.Generic.Dictionary<string, string> { { "class", "Crusader" } }));
            });

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var classCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => MatchesBinding(cbo.Tag, slot3, "class"));
                Assert.IsNotNull(classCombo, "Class dropdown should be rendered when 2+ eligible classes exist.");
                Assert.AreEqual("Crusader", classCombo.SelectedItem, "Saved class choice should be selected on load.");
            }
        }

        private static SubsystemElement CreateSyntheticSubsystemFeat(
            string featName = "Synthetic Subsystem Feat", 
            string elementFilter = "maneuver", 
            string elementId = "maneuver", 
            string elementLabel = "Choose maneuver") 
        {
            return new SubsystemElement(new JObject(
                new JProperty("name", featName),
                new JProperty("choices", new JArray(
                    new JObject(
                        new JProperty("id", "class"),
                        new JProperty("label", "Target Class"),
                        new JProperty("domain", "CharacterClasses"),
                        new JProperty("filter", "Adept"),
                        new JProperty("fallback", "Feats")
                    ),
                    new JObject(
                        new JProperty("id", elementId),
                        new JProperty("label", elementLabel),
                        new JProperty("domain", "SubsystemElements"),
                        new JProperty("filter", elementFilter),
                        new JProperty("dependsOn", "class")
                    )
                ))
            ));
        }

        [TestMethod]
        public void SyntheticSubsystemFeat_DialogRendersDependentMultiChoiceControls_AndSavesChoices() {
            var syntheticFeat = CreateSyntheticSubsystemFeat();
            var (session, _) = CreateSyntheticFeatSession(syntheticFeat, "Fighter");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var slot1 = ProgressionSlotKey.Advancement(1);
                SelectFeatViaPicker(dialog, slot1, syntheticFeat.Name);

                // 1. Class dropdown should not be rendered (0 adept classes -> auto-resolves to Feats)
                var classCombos = dialog.Controls.OfType<ComboBox>()
                    .Where(cbo => MatchesBinding(cbo.Tag, slot1, "class"))
                    .ToList();
                Assert.AreEqual(0, classCombos.Count, "No class dropdown should be rendered when 0 adept classes exist.");

                // 2. Maneuver receptor should be rendered
                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .FirstOrDefault(r => MatchesBinding(r.Tag, slot1, "maneuver"));
                Assert.IsNotNull(receptor, "Maneuver receptor should be rendered for SubsystemElements choice.");

                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                Assert.IsTrue(picker.VisibleCards.Any(c => c.Element.Name == "Steel Wind"));

                // Valid choice: Level 1 maneuver -> badge hidden
                picker.SelectManeuver("Steel Wind");
                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should be hidden for valid Level 1 maneuver.");

                // Invalid choice: Level 2 maneuver exceeds level 1 max level for Feats -> badge visible
                picker.SelectManeuver("Mountain Hammer");
                Assert.IsTrue(receptor.ViewModel.IsWarningBadgeVisible, "Warning badge should appear when maneuver exceeds maximum maneuver level.");

                // Select valid maneuver and save
                picker.SelectManeuver("Wolf Fang Strike");
                dialog.SaveChanges();

                Assert.AreEqual("Feats", session.GetFeatChoice(slot1, "class"));
                Assert.AreEqual("Wolf Fang Strike", session.GetFeatChoice(slot1, "maneuver"));
            }
        }

        [TestMethod]
        public void SyntheticSubsystemFeat_DialogWithTwoAdeptClasses_RendersBothDropdowns_AndParameterizesLevelGating() {
            var syntheticFeat = CreateSyntheticSubsystemFeat();
            var (session, _) = CreateSyntheticFeatSession(syntheticFeat, "Warblade", "Crusader", "Crusader");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                SelectFeatViaPicker(dialog, slot3, syntheticFeat.Name);

                var classCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => MatchesBinding(cbo.Tag, slot3, "class"));
                Assert.IsNotNull(classCombo, "Class dropdown should be rendered for 2+ adept classes.");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .FirstOrDefault(r => MatchesBinding(r.Tag, slot3, "maneuver"));
                Assert.IsNotNull(receptor, "Maneuver receptor should be rendered.");

                classCombo.SelectedItem = "Crusader";
                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Crusader's Strike");

                dialog.SaveChanges();

                Assert.AreEqual("Crusader", session.GetFeatChoice(slot3, "class"));
                Assert.AreEqual("Crusader's Strike", session.GetFeatChoice(slot3, "maneuver"));
            }
        }

        [TestMethod]
        public void ComposableElementSelection_FullLifecycle_ActivationDeliverySwitchingClearAndCollapse() {
            var session = CreateAdeptSession("Fighter");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                // 1. Initially pnlPickerHost is collapsed
                var pickerHost = dialog.PickerHost;
                Assert.AreEqual(0, pickerHost.Height);

                var slot1 = ProgressionSlotKey.Advancement(1);
                var humanSlot = ProgressionSlotKey.Race("human", 1);

                // Select Martial Study in Level 1 slot
                SelectFeatViaPicker(dialog, slot1, "Martial Study");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>().First(r => MatchesBinding(r.Tag, slot1, "maneuver"));
                Assert.AreEqual(ReceptorState.Unmade, receptor.ViewModel.State);
                Assert.IsFalse(receptor.IsActiveSelecting);

                // 2. Click receptor: activates styling, expands picker host, embeds ManeuverPicker
                receptor.PerformClick();
                Assert.IsTrue(receptor.IsActiveSelecting);
                Assert.AreEqual(ReceptorState.ActiveSelecting, receptor.ViewModel.State);
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().FirstOrDefault();
                Assert.IsNotNull(picker);
                Assert.AreEqual(picker!.PreferredPickerSize, pickerHost.Size);

                // 3. Choice delivery: updates receptor text, evaluates warnings in real-time, keeps picker open
                picker.SelectManeuver("Steel Wind");
                Assert.AreEqual("Steel Wind", receptor.SelectedElement?.Name);
                Assert.AreEqual(ReceptorState.ActiveSelecting, receptor.ViewModel.State);
                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible);
                Assert.AreEqual(1, pickerHost.Controls.Count);

                // 4. Test Human slot to verify switching active receptors
                SelectFeatViaPicker(dialog, humanSlot, "Martial Stance");
                var humanFeatReceptor = FindFeatReceptor(dialog, humanSlot);
                var humanReceptor = dialog.Controls.OfType<ElementReceptorControl>().First(r => MatchesBinding(r.Tag, humanSlot, "stance"));

                humanReceptor.PerformClick();
                Assert.IsTrue(humanReceptor.IsActiveSelecting);
                Assert.IsFalse(receptor.IsActiveSelecting);

                // Human picker hosts stance choices
                var stancePicker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                stancePicker.SelectManeuver("Punishing Stance");
                Assert.AreEqual("Punishing Stance", humanReceptor.SelectedElement?.Name);

                // 5. Clear button on Level 1 receptor clears choice
                receptor.PerformClear();
                Assert.IsNull(receptor.SelectedElement);
                Assert.AreEqual(ReceptorState.Unmade, receptor.ViewModel.State);

                // 6. Clearing parent feat receptor collapses sub-choice picker host and disposes picker
                humanFeatReceptor.PerformClear();
                Assert.AreEqual(0, pickerHost.Height);
                Assert.AreEqual(0, pickerHost.Controls.Count);
            }
        }

        [TestMethod]
        public void ControlTags_AreTypedProgressionSlotKey_AndElementReceptorBinding() {
            var session = CreateAdeptSession("Warblade", "Crusader", "Crusader");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(2);

                var slot3 = ProgressionSlotKey.Advancement(3);
                var featReceptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => r.Tag is ProgressionSlotKey k && k.Equals(slot3));
                Assert.IsInstanceOfType(featReceptor.Tag, typeof(ProgressionSlotKey));
                Assert.AreEqual(slot3, (ProgressionSlotKey)featReceptor.Tag);

                SelectFeatViaPicker(dialog, slot3, "Martial Study");

                // Class choice ComboBox Tag must be typed ElementReceptorBinding
                var classCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => cbo.Tag is LevelDetailsDialog.ElementReceptorBinding binding
                                           && binding.FeatSlot.Equals(slot3)
                                           && binding.Descriptor.Id == "class");
                Assert.IsNotNull(classCombo, "Class dropdown should have typed ElementReceptorBinding in Tag.");
                var classBinding = (LevelDetailsDialog.ElementReceptorBinding)classCombo.Tag;
                Assert.AreEqual(slot3, classBinding.FeatSlot);
                Assert.AreEqual("class", classBinding.Descriptor.Id);

                // Maneuver receptor Tag must be typed ElementReceptorBinding
                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .FirstOrDefault(r => r.Tag is LevelDetailsDialog.ElementReceptorBinding binding
                                         && binding.FeatSlot.Equals(slot3)
                                         && binding.Descriptor.Id == "maneuver");
                Assert.IsNotNull(receptor, "Receptor should have typed ElementReceptorBinding in Tag.");
                var receptorBinding = (LevelDetailsDialog.ElementReceptorBinding)receptor.Tag;
                Assert.AreEqual(slot3, receptorBinding.FeatSlot);
                Assert.AreEqual("maneuver", receptorBinding.Descriptor.Id);
            }
        }

        [TestMethod]
        public void ClearingFeat_RemovesReceptorAndChoiceControls_AndRemovesAssignmentOnSave() {
            var session = CreateAdeptSession("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                SelectFeatViaPicker(dialog, slot1, "Martial Study");

                var receptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .FirstOrDefault(r => r.Tag is LevelDetailsDialog.ElementReceptorBinding b && b.FeatSlot.Equals(slot1));
                Assert.IsNotNull(receptor, "Receptor should be rendered when Martial Study is selected.");

                receptor.PerformClick();
                var pickerHost = dialog.Controls.OfType<Panel>().First(p => p.Name == "pnlPickerHost");
                var picker = pickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Steel Wind");

                var assignmentsBeforeClear = dialog.GetCurrentFeatAssignments();
                Assert.AreEqual(1, assignmentsBeforeClear.Count);
                Assert.AreEqual("Martial Study", assignmentsBeforeClear[0].Feat);
                Assert.AreEqual("Steel Wind", assignmentsBeforeClear[0].Choices["maneuver"]);

                // Now clear the feat
                FindFeatReceptor(dialog, slot1).PerformClear();

                // Sub-choice receptor and choice controls should be removed
                var remainingReceptors = dialog.Controls.OfType<ElementReceptorControl>()
                    .Where(r => r.Tag is LevelDetailsDialog.ElementReceptorBinding)
                    .ToList();
                Assert.AreEqual(0, remainingReceptors.Count, "All sub-choice receptors should be removed after feat is cleared.");

                var remainingChoiceLabels = dialog.Controls.OfType<Label>()
                    .Where(l => l.Text.StartsWith("Choose "))
                    .ToList();
                Assert.AreEqual(0, remainingChoiceLabels.Count, "All choice labels should be removed after feat is cleared.");

                Assert.AreEqual(0, dialog.GetCurrentFeatAssignments().Count, "GetCurrentFeatAssignments() should be empty after feat is cleared.");

                // Save changes and verify Character has no orphan assignment
                dialog.SaveChanges();
                Assert.IsNull(session.GetFeat(slot1));
                Assert.IsNull(session.GetFeatChoice(slot1, "maneuver"));
                Assert.IsFalse(session.Character.feats.Any(fa => fa.Slot.Equals(slot1)), "Feat assignment should be removed from Character.feats.");
            }
        }

        [TestMethod]
        public void FeatSlotReceptor_RendersInsteadOfComboBox_AndPickerDisplaysFeatDetails() {
            var session = CreateAdeptSession("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var featCombo = dialog.Controls.OfType<ComboBox>()
                    .FirstOrDefault(cbo => Equals(cbo.Tag, slot1));
                Assert.IsNull(featCombo, "Feat progression slot should render as ElementReceptorControl, not ComboBox.");

                var featReceptor = FindFeatReceptor(dialog, slot1);
                featReceptor.PerformClick();

                Assert.IsTrue(dialog.PickerHost.Height > 0);

                var picker = dialog.PickerHost.Controls.OfType<DefaultElementPicker>().First();
                picker.ViewModel.SearchText = "Brew Potion";
                picker.ViewModel.SelectElementByName("Brew Potion");

                var details = picker.ViewModel.SelectedDetails;
                Assert.IsTrue(details.HasElement);
                Assert.AreEqual("Brew Potion", details.Title);
                Assert.AreEqual("Item Creation", details.Subtitle);
                Assert.IsTrue(details.MetadataLines.Any(m => m.Label == "Prerequisites"));
                Assert.AreEqual("Player's Handbook, p. 89", details.SourceText);

                // Feat with description displays its description in DefaultElementPicker
                picker.ViewModel.SearchText = "Acrobatic";
                picker.ViewModel.SelectElementByName("Acrobatic");
                var acrobaticDetails = picker.ViewModel.SelectedDetails;
                Assert.AreEqual("Acrobatic", acrobaticDetails.Title);
                Assert.AreEqual("+2 bonus on all Jump checks and Tumble checks.", acrobaticDetails.Description);

                // Feat without description shows placeholder text in DefaultElementPicker
                picker.ViewModel.SearchText = "Constant Guardian";
                picker.ViewModel.SelectElementByName("Constant Guardian");
                var constantGuardianDetails = picker.ViewModel.SelectedDetails;
                Assert.AreEqual("Constant Guardian", constantGuardianDetails.Title);
                Assert.AreEqual("", constantGuardianDetails.Description);
                var detailsLabels = dialog.PickerHost.Controls.OfType<DefaultElementPicker>().First()
                    .Controls.OfType<Panel>().First(p => p.BorderStyle == BorderStyle.FixedSingle)
                    .Controls.OfType<FlowLayoutPanel>().First()
                    .Controls.OfType<Label>().Select(l => l.Text).ToList();
                CollectionAssert.Contains(detailsLabels, "(No description available yet.)");
            }
        }

        [TestMethod]
        public void FeatSlotPicker_SelectingAndClearingViaNone_UpdatesChoicesAndPersistsOnSave() {
            var session = CreateAdeptSession("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var featReceptor = FindFeatReceptor(dialog, slot1);
                featReceptor.PerformClick();
                var picker = dialog.PickerHost.Controls.OfType<DefaultElementPicker>().First();

                // Select a feat with choices: Weapon Focus
                picker.ViewModel.SelectElementByName("Weapon Focus");
                Assert.AreEqual("Weapon Focus", featReceptor.SelectedElement?.Name);
                Assert.IsTrue(dialog.PickerHost.Height > 0, "Feat picker should remain open while browsing/selecting feats.");

                var choiceBox = dialog.Controls.OfType<Control>()
                    .FirstOrDefault(c => Equals(c.Tag, slot1) && c != featReceptor);
                Assert.IsNotNull(choiceBox, "Selecting Weapon Focus via picker should dynamically reveal its choice control.");
                Assert.IsTrue(dialog.PickerHost.Top >= choiceBox.Bottom, "PickerHost should reposition below newly revealed choice controls.");

                choiceBox.Text = "longsword";
                dialog.SaveChanges();
                Assert.AreEqual("Weapon Focus", session.GetFeat(slot1));
                Assert.AreEqual("longsword", session.GetFeatChoice(slot1, ""));

                // Clear by selecting "(None)" (index 0) in the picker
                picker.ViewModel.SelectedIndex = 0;
                Assert.IsNull(featReceptor.SelectedElement);
                var choiceBoxAfterClear = dialog.Controls.OfType<Control>()
                    .FirstOrDefault(c => Equals(c.Tag, slot1) && c != featReceptor);
                Assert.IsNull(choiceBoxAfterClear, "Clearing feat via picker (None) should remove feat choice controls.");

                dialog.SaveChanges();
                Assert.IsNull(session.GetFeat(slot1));
                Assert.IsFalse(session.Character.feats.Any(fa => fa.Slot.Equals(slot1)));
            }
        }

        [TestMethod]
        public void MultiElementReceptorControl_RendersNSlots_SwitchesActive_ClearsIndividualAndShowsWarnings() {
            using (var strip = new MultiElementReceptorControl { SlotCount = 3 }) {
                Assert.AreEqual(3, strip.SlotCount);
                Assert.AreEqual(3, strip.Slots.Count);
                Assert.AreEqual(-1, strip.ActiveSlotIndex);
                Assert.IsFalse(strip.IsActiveSelecting);
                foreach (var slot in strip.Slots) {
                    Assert.AreEqual(ReceptorState.Unmade, slot.ViewModel.State);
                }

                // Clicking slot 1 activates only slot 1
                int? activatedIndex = null;
                strip.SlotActivated += (s, idx) => activatedIndex = idx;
                strip.PerformSlotClick(1);
                Assert.AreEqual(1, activatedIndex);
                Assert.AreEqual(1, strip.ActiveSlotIndex);
                Assert.IsTrue(strip.IsActiveSelecting);
                Assert.AreEqual(ReceptorState.Unmade, strip.Slots[0].ViewModel.State);
                Assert.AreEqual(ReceptorState.ActiveSelecting, strip.Slots[1].ViewModel.State);
                Assert.AreEqual(ReceptorState.Unmade, strip.Slots[2].ViewModel.State);

                // Switching active slot to 2 deactivates slot 1
                strip.PerformSlotClick(2);
                Assert.AreEqual(2, strip.ActiveSlotIndex);
                Assert.AreEqual(ReceptorState.Unmade, strip.Slots[1].ViewModel.State);
                Assert.AreEqual(ReceptorState.ActiveSelecting, strip.Slots[2].ViewModel.State);

                // Populate elements and set advisory warning on slot 0
                var elemA = new SubsystemElement { Name = "Alpha", Type = "test" };
                var elemB = new SubsystemElement { Name = "Beta", Type = "test" };
                strip.SetSelectedElements(new[] { elemA, elemB });
                Assert.AreSame(elemA, strip.Slots[0].SelectedElement);
                Assert.AreSame(elemB, strip.Slots[1].SelectedElement);
                Assert.IsNull(strip.Slots[2].SelectedElement);

                strip.SetSlotWarnings(0, new[] { new ValidationWarning("Ineligible choice", WarningKind.Unmet) });
                Assert.IsTrue(strip.Slots[0].ViewModel.IsWarningBadgeVisible);
                Assert.AreEqual("⚠", strip.Slots[0].ViewModel.WarningBadgeText);
                Assert.IsFalse(strip.Slots[1].ViewModel.IsWarningBadgeVisible);

                // Clearing slot 0 clears only slot 0 and its warning
                int? clearedIndex = null;
                strip.SlotCleared += (s, idx) => clearedIndex = idx;
                strip.PerformSlotClear(0);
                Assert.AreEqual(0, clearedIndex);
                Assert.IsNull(strip.Slots[0].SelectedElement);
                Assert.IsFalse(strip.Slots[0].ViewModel.IsWarningBadgeVisible);
                Assert.AreSame(elemB, strip.Slots[1].SelectedElement);
            }
        }

        private sealed class FakeMultiPicker : UserControl, ISubsystemElementPicker {
            public Control Control => this;
            public System.Drawing.Size PreferredPickerSize => new System.Drawing.Size(400, 160);
            public bool SupportsMultiSelect => true;
            public bool IsDisposedFlag { get; private set; }
            public event Action<SubsystemElement?>? ElementDelivered;
            public event Action<System.Collections.Generic.IReadOnlyList<SubsystemElement>>? ElementsDelivered;

            public void DeliverElements(params SubsystemElement[] elements) {
                ElementsDelivered?.Invoke(elements);
            }

            public void DeliverSingle(SubsystemElement? element) {
                ElementDelivered?.Invoke(element);
            }

            protected override void Dispose(bool disposing) {
                IsDisposedFlag = true;
                base.Dispose(disposing);
            }
        }

        private sealed class FakeSubsystemUI : ISubsystemUI {
            private readonly Func<FakeMultiPicker> _factory;
            public FakeSubsystemUI(string subsystemId, Func<FakeMultiPicker> factory) {
                SubsystemId = subsystemId;
                _factory = factory;
            }
            public string SubsystemId { get; }
            public bool IsActive(ICharacterSession session) => false;
            public Control? CreateDedicatedTab(ISubsystemUIHost host) => null;
            public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) => _factory();
        }

        [TestMethod]
        public void MultiElementReceptorControl_HostedInLevelDetailsDialog_RoundTripsElementsDeliveredAndSwitchesWithSingleReceptor() {
            var session = CreateAdeptSession("Fighter");
            var slot1 = ProgressionSlotKey.Advancement(1);

            FakeMultiPicker? createdPicker = null;
            var registry = SubsystemUIRegistry.CreateDefault();
            registry.Register(new FakeSubsystemUI("test_multi_sub", () => {
                createdPicker = new FakeMultiPicker();
                return createdPicker;
            }), "test_multi");

            using (var dialog = new LevelDetailsDialog(session, registry)) {
                dialog.PrepareLevel(0);

                var multiReceptor = new MultiElementReceptorControl {
                    SlotCount = 2,
                    Top = 115,
                    Left = 17
                };
                dialog.Controls.Add(multiReceptor);
                dialog.WireMultiReceptor(
                    multiReceptor,
                    elementType: "test_multi",
                    filter: null,
                    acquisitionLevel: 1,
                    warningProvider: elem => elem.Name == "Ineligible"
                        ? new[] { new ValidationWarning("Level too high", WarningKind.Unmet) }
                        : Array.Empty<ValidationWarning>());

                // 1. Clicking slot 0 expands PickerHost below multiReceptor
                multiReceptor.PerformSlotClick(0);
                Assert.IsNotNull(createdPicker);
                Assert.IsTrue(dialog.PickerHost.Height > 0);
                Assert.IsTrue(dialog.PickerHost.Top >= multiReceptor.Bottom);
                Assert.AreEqual(0, multiReceptor.ActiveSlotIndex);

                // 2. Delivering ElementsDelivered populates slots and applies advisory warnings
                var elemValid = new SubsystemElement { Name = "ValidChoice", Type = "test_multi" };
                var elemInvalid = new SubsystemElement { Name = "Ineligible", Type = "test_multi" };
                createdPicker.DeliverElements(elemValid, elemInvalid);

                Assert.AreSame(elemValid, multiReceptor.Slots[0].SelectedElement);
                Assert.IsFalse(multiReceptor.Slots[0].ViewModel.IsWarningBadgeVisible);
                Assert.AreSame(elemInvalid, multiReceptor.Slots[1].SelectedElement);
                Assert.IsTrue(multiReceptor.Slots[1].ViewModel.IsWarningBadgeVisible);
                Assert.AreEqual("⚠", multiReceptor.Slots[1].ViewModel.WarningBadgeText);
                Assert.IsTrue(dialog.PickerHost.Height > 0, "Picker should remain open after delivery.");

                // 3. Switching active slot on the same strip preserves the hosted picker
                var pickerBeforeSwitch = createdPicker;
                multiReceptor.PerformSlotClick(1);
                Assert.AreEqual(1, multiReceptor.ActiveSlotIndex);
                Assert.IsFalse(pickerBeforeSwitch.IsDisposedFlag);
                Assert.AreSame(pickerBeforeSwitch, dialog.PickerHost.Controls[0]);

                // 4. Clicking a single-slot feat receptor deactivates multiReceptor and switches picker
                var featReceptor = FindFeatReceptor(dialog, slot1);
                featReceptor.PerformClick();
                Assert.IsFalse(multiReceptor.IsActiveSelecting);
                Assert.AreEqual(-1, multiReceptor.ActiveSlotIndex);
                Assert.IsTrue(pickerBeforeSwitch.IsDisposedFlag);
                Assert.IsTrue(featReceptor.IsActiveSelecting);

                var defaultPicker = dialog.PickerHost.Controls.OfType<DefaultElementPicker>().FirstOrDefault();
                Assert.IsNotNull(defaultPicker);
                defaultPicker.ViewModel.SelectElementByName("Toughness");
                Assert.AreEqual("Toughness", featReceptor.SelectedElement?.Name);

                // 5. Inline clearing on slot 1 clears only slot 1
                multiReceptor.PerformSlotClear(1);
                Assert.IsNull(multiReceptor.Slots[1].SelectedElement);
                Assert.IsFalse(multiReceptor.Slots[1].ViewModel.IsWarningBadgeVisible);
                Assert.AreSame(elemValid, multiReceptor.Slots[0].SelectedElement);
            }
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void PrepareLevel_Warblade1_RendersManeuversKnownAndStancesKnownMultiReceptors_AndPersistsSelections() {
            var session = CreateAdeptSession("Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var strips = dialog.Controls.OfType<MultiElementReceptorControl>().ToList();
                Assert.AreEqual(2, strips.Count, "Expected Maneuvers Known and Stances Known strips for Warblade 1.");

                var labels = dialog.Controls.OfType<Label>().Select(l => l.Text).ToList();
                CollectionAssert.Contains(labels, "Maneuvers Known");
                CollectionAssert.Contains(labels, "Stances Known");

                var manStrip = strips[0];
                var staStrip = strips[1];
                Assert.AreEqual(3, manStrip.SlotCount);
                Assert.AreEqual(1, staStrip.SlotCount);

                // Select maneuvers into slots via ManeuverPicker (multi-select delivery)
                manStrip.PerformSlotClick(0);
                var manPicker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().FirstOrDefault();
                Assert.IsNotNull(manPicker);
                manPicker!.SelectManeuver("Steel Wind");
                manPicker.SelectManeuver("Wolf Fang Strike");

                Assert.AreEqual("Steel Wind", manStrip.Slots[0].SelectedElement?.Name);
                Assert.AreEqual("Wolf Fang Strike", manStrip.Slots[1].SelectedElement?.Name);
                Assert.AreEqual("Steel Wind", session.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers").SelectedElements[0]);
                Assert.AreEqual("Wolf Fang Strike", session.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers").SelectedElements[1]);
                Assert.IsTrue(session.GetSubsystem("martial_maneuvers")!.GetSlots("maneuvers", "Warblade")
                    .Any(s => s.Element == "Wolf Fang Strike" && Equals(s.GrantSlot, wb1)));

                // Select a stance into slot 0 via ManeuverPicker
                staStrip.PerformSlotClick(0);
                var staPicker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().FirstOrDefault();
                Assert.IsNotNull(staPicker);
                staPicker!.SelectManeuver("Punishing Stance");

                Assert.AreEqual("Punishing Stance", staStrip.Slots[0].SelectedElement?.Name);
                Assert.AreEqual("Punishing Stance", session.GetProgressionSlots(0).First(d => d.SlotGroup == "stances").SelectedElements[0]);

                // Clear slot 1 of maneuvers
                manStrip.PerformSlotClear(1);
                Assert.IsNull(manStrip.Slots[1].SelectedElement);
                Assert.AreEqual("", session.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers").SelectedElements[1]);
            }
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void SelectClass_SwitchingFromWarbladeToFighter_RemovesProgressionStripsAndPrunesSlots() {
            var session = CreateAdeptSession("Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);
                var manStrip = dialog.Controls.OfType<MultiElementReceptorControl>().First();
                manStrip.PerformSlotClick(0);
                var picker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Steel Wind");
                Assert.IsTrue(session.GetSubsystem("martial_maneuvers")!.GetSlots("maneuvers", "Warblade")
                    .Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));

                var cboClass = dialog.Controls.OfType<ComboBox>().First(c => c.Name == "cboClass");
                cboClass.SelectedItem = "Fighter";

                Assert.AreEqual(0, dialog.Controls.OfType<MultiElementReceptorControl>().Count());
                Assert.IsFalse(session.GetSubsystem("martial_maneuvers")!.GetSlots("maneuvers", "Warblade")
                    .Any(s => Equals(s.GrantSlot, wb1)));
            }
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void PrepareLevel_Warblade4_ShowsSwapOutReceptor_BumpsManeuversCapacityOnFill_AndRevertsOnClear() {
            var session = CreateAdeptSession("Warblade", "Warblade", "Warblade", "Warblade");

            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var wb2 = ProgressionSlotKey.Class("Warblade", 2);
            var wb3 = ProgressionSlotKey.Class("Warblade", 3);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 2, "Leading the Attack");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb2, 0, "Action Before Thought");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb3, 0, "Wall of Blades");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(3); // Level 4 = Warblade 4 (swap level, 0 new maneuvers known, 1 new stance)

                var labels = dialog.Controls.OfType<Label>().Select(l => l.Text).ToList();
                CollectionAssert.Contains(labels, "Swap out");
                CollectionAssert.Contains(labels, "Maneuvers Known");

                var swapOutReceptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .FirstOrDefault(r => string.Equals(r.Name, "swapOut_maneuvers", StringComparison.Ordinal));
                Assert.IsNotNull(swapOutReceptor, "Expected Swap out ElementReceptorControl on Warblade 4.");

                var strips = dialog.Controls.OfType<MultiElementReceptorControl>().ToList();
                var manStrip = strips[0];
                Assert.AreEqual(0, manStrip.SlotCount, "Base Maneuvers Known delta at Warblade 4 is 0 before Swap out is filled.");

                // 1. Clicking Swap out opens ManeuverPicker scoped to prior class-granted maneuvers
                swapOutReceptor!.PerformClick();
                var swapPicker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().FirstOrDefault();
                Assert.IsNotNull(swapPicker);
                var candidateNames = swapPicker!.VisibleCards
                    .Select(c => c.Element.Name)
                    .ToList();
                CollectionAssert.AreEquivalent(
                    new[] { "Steel Wind", "Sudden Leap", "Leading the Attack", "Action Before Thought", "Wall of Blades" },
                    candidateNames);

                // 2. Selecting Steel Wind bumps Maneuvers Known capacity to +1 without committing swap yet
                swapPicker.SelectManeuver("Steel Wind");
                Assert.AreEqual("Steel Wind", swapOutReceptor.SelectedElement?.Name);
                Assert.AreEqual(1, manStrip.SlotCount, "Filling Swap out must bump Maneuvers Known capacity by +1.");
                var engine = session.GetSubsystem("martial_maneuvers")!;
                Assert.AreEqual(0, engine.Swaps.Count);

                // 3. Selecting Mountain Hammer in the bonus slot commits the swap atomically
                manStrip.PerformSlotClick(0);
                var manPicker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                manPicker.SelectManeuver("Mountain Hammer");
                Assert.AreEqual("Mountain Hammer", manStrip.Slots[0].SelectedElement?.Name);
                Assert.AreEqual(1, engine.Swaps.Count);
                Assert.IsTrue(engine.GetSlots("maneuvers", "Warblade").Any(s => s.Element == "Mountain Hammer" && Equals(s.GrantSlot, wb1)));
                Assert.IsFalse(engine.GetSlots("maneuvers", "Warblade").Any(s => s.Element == "Steel Wind"));

                // 4. Clearing the bonus slot reverts the swap while keeping Swap out filled
                manStrip.PerformSlotClear(0);
                Assert.AreEqual(0, engine.Swaps.Count);
                Assert.IsTrue(engine.GetSlots("maneuvers", "Warblade").Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
                Assert.AreEqual(1, manStrip.SlotCount);

                // 5. Re-committing and then clearing Swap out drops bonus slot and reverts the swap
                manStrip.PerformSlotClick(0);
                dialog.PickerHost.Controls.OfType<ManeuverPicker>().First().SelectManeuver("Emerald Razor");
                Assert.AreEqual(1, engine.Swaps.Count);

                swapOutReceptor.PerformClear();
                Assert.AreEqual(0, manStrip.SlotCount, "Clearing Swap out must drop the bonus slot.");
                Assert.AreEqual(0, engine.Swaps.Count);
                Assert.IsTrue(engine.GetSlots("maneuvers", "Warblade").Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            }
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void SwapOut_ClearAndReselectInSameDialogSession_DoesNotRecommitStaleBonusManeuver() {
            var session = CreateAdeptSession("Warblade", "Warblade", "Warblade", "Warblade");

            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var wb2 = ProgressionSlotKey.Class("Warblade", 2);
            var wb3 = ProgressionSlotKey.Class("Warblade", 3);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 2, "Leading the Attack");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb2, 0, "Action Before Thought");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb3, 0, "Wall of Blades");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(3); // Warblade 4

                var swapOutReceptor = dialog.Controls.OfType<ElementReceptorControl>()
                    .First(r => string.Equals(r.Name, "swapOut_maneuvers", StringComparison.Ordinal));
                var manStrip = dialog.Controls.OfType<MultiElementReceptorControl>().First();

                // 1. Fill Swap out -> Steel Wind, then fill bonus slot -> Mountain Hammer
                swapOutReceptor.PerformClick();
                dialog.PickerHost.Controls.OfType<ManeuverPicker>().First().SelectManeuver("Steel Wind");
                manStrip.PerformSlotClick(0);
                dialog.PickerHost.Controls.OfType<ManeuverPicker>().First().SelectManeuver("Mountain Hammer");

                var engine = session.GetSubsystem("martial_maneuvers")!;
                Assert.AreEqual(1, engine.Swaps.Count);

                // 2. Clear Swap out -> drops bonus slot and clears stale element
                swapOutReceptor.PerformClear();
                Assert.AreEqual(0, manStrip.SlotCount);
                Assert.AreEqual(0, engine.Swaps.Count);

                // 3. Re-populate Swap out with Sudden Leap in the same dialog session -> bonus slot must be empty and no swap committed
                swapOutReceptor.PerformClick();
                dialog.PickerHost.Controls.OfType<ManeuverPicker>().First().SelectManeuver("Sudden Leap");
                Assert.AreEqual(1, manStrip.SlotCount);
                Assert.IsNull(manStrip.Slots[0].SelectedElement, "Re-populating Swap out must not retain stale bonus slot selection.");
                Assert.AreEqual(0, engine.Swaps.Count, "Re-populating Swap out must not auto-commit the previous replacement maneuver.");
            }
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void PrepareLevel_Warblade1_WithLayoutAndHandle_ShowsNonZeroProgressionStripsAndStackedHeaders() {
            var session = CreateAdeptSession("Warblade");

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);
                dialog.Show();
                Application.DoEvents();

                var strips = dialog.Controls.OfType<MultiElementReceptorControl>().ToList();
                Assert.AreEqual(2, strips.Count);
                var manStrip = strips[0];
                var stanceStrip = strips[1];

                Assert.IsTrue(manStrip.Width >= 180, $"Expected Maneuvers strip Width >= 180, got {manStrip.Width}");
                Assert.IsTrue(manStrip.Height >= 24, $"Expected Maneuvers strip Height >= 24, got {manStrip.Height}");
                foreach (var slot in manStrip.Slots) {
                    Assert.IsTrue(slot.Visible, "Maneuver slot should be visible.");
                    Assert.IsTrue(slot.Width > 0 && slot.Height > 0, $"Expected non-zero slot size, got {slot.Size}");
                }

                Assert.IsTrue(stanceStrip.Width >= 180, $"Expected Stances strip Width >= 180, got {stanceStrip.Width}");
                Assert.IsTrue(stanceStrip.Height >= 24, $"Expected Stances strip Height >= 24, got {stanceStrip.Height}");

                var stanceHeader = dialog.Controls.OfType<Label>().First(l => l.Text == "Stances Known");
                Assert.IsTrue(stanceHeader.Top >= manStrip.Bottom, $"Expected Stances header ({stanceHeader.Top}) below Maneuvers strip ({manStrip.Bottom}).");
                dialog.Close();
            }
        }

        [TestMethod]
        public void ReopeningLevelDetailsDialog_WithKnownManeuvers_SelectingAnotherDoesNotEraseExisting() {
            var session = CreateAdeptSession("Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.Recalculate();

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var manStrip = dialog.Controls.OfType<MultiElementReceptorControl>().First();
                Assert.AreEqual("Steel Wind", manStrip.Slots[0].SelectedElement?.Name);
                Assert.AreEqual("Sudden Leap", manStrip.Slots[1].SelectedElement?.Name);
                Assert.IsNull(manStrip.Slots[2].SelectedElement);

                // Click the empty 3rd slot and pick a maneuver via ManeuverPicker
                manStrip.PerformSlotClick(2);
                var picker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Leading the Attack");

                Assert.AreEqual("Steel Wind", manStrip.Slots[0].SelectedElement?.Name, "Slot 0 should not be erased.");
                Assert.AreEqual("Sudden Leap", manStrip.Slots[1].SelectedElement?.Name, "Slot 1 should not be erased.");
                Assert.AreEqual("Leading the Attack", manStrip.Slots[2].SelectedElement?.Name, "Slot 2 should be populated.");
            }
        }

        [TestMethod]
        public void ManeuverStrip_SlotTargetedSelection_AdvancesToNextFreeOrNextSlot_ReplacesAndTogglesOff() {
            var session = CreateAdeptSession("Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);

            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(0);

                var strips = dialog.Controls.OfType<MultiElementReceptorControl>().ToList();
                var manStrip = strips[0];     // 3 maneuver slots
                var stanceStrip = strips[1];  // 1 stance slot

                // 1. Click slot 1 (middle) -> pick Steel Wind -> advances to slot 2 (next free)
                manStrip.PerformSlotClick(1);
                var picker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                picker.SelectManeuver("Steel Wind");
                Assert.AreEqual("Steel Wind", manStrip.Slots[1].SelectedElement?.Name);
                Assert.AreEqual(2, manStrip.ActiveSlotIndex);

                // 2. Pick Sudden Leap into slot 2 -> wraps around to slot 0 (next free)
                picker.SelectManeuver("Sudden Leap");
                Assert.AreEqual("Sudden Leap", manStrip.Slots[2].SelectedElement?.Name);
                Assert.AreEqual(0, manStrip.ActiveSlotIndex);

                // 3. Pick Leading the Attack into slot 0 -> all full, advances to (0 + 1) % 3 = 1
                picker.SelectManeuver("Leading the Attack");
                Assert.AreEqual("Leading the Attack", manStrip.Slots[0].SelectedElement?.Name);
                Assert.AreEqual(1, manStrip.ActiveSlotIndex);

                // 4. All slots full: pick Wolf Fang Strike -> replaces slot 1 (Steel Wind), advances to slot 2
                picker.SelectManeuver("Wolf Fang Strike");
                Assert.AreEqual("Wolf Fang Strike", manStrip.Slots[1].SelectedElement?.Name);
                Assert.AreEqual(2, manStrip.ActiveSlotIndex);
                var steelWindCard = picker.VisibleCards.First(c => c.Element.Name == "Steel Wind");
                Assert.AreEqual("+ Add", steelWindCard.ActionButtonText, "Replaced maneuver should no longer be marked Selected.");

                // Verify session matches the 3 slots exactly
                var engine = session.GetSubsystem("martial_maneuvers")!;
                var slots = engine.GetSlots("maneuvers", "Warblade");
                Assert.AreEqual("Leading the Attack", slots[0].Element);
                Assert.AreEqual("Wolf Fang Strike", slots[1].Element);
                Assert.AreEqual("Sudden Leap", slots[2].Element);

                // 5. Clicking "✓ Selected" on a maneuver in another slot (Leading the Attack in slot 0 while active is 2)
                //    clears slot 0 and moves ActiveSlotIndex to 0
                picker.SelectManeuver("Leading the Attack");
                Assert.IsNull(manStrip.Slots[0].SelectedElement);
                Assert.AreEqual(0, manStrip.ActiveSlotIndex);
                Assert.AreEqual("", engine.GetSlots("maneuvers", "Warblade")[0].Element ?? "");

                // 6. Clicking 'x' on slot 2 while picker is open clears slot 2 and moves ActiveSlotIndex to 2
                manStrip.Slots[2].PerformClear();
                Assert.IsNull(manStrip.Slots[2].SelectedElement);
                Assert.AreEqual(2, manStrip.ActiveSlotIndex);
                Assert.AreEqual("", engine.GetSlots("maneuvers", "Warblade")[2].Element ?? "");

                // 7. Single-slot strip (Stances Known, SlotCount == 1): ActiveSlotIndex stays at 0
                stanceStrip.PerformSlotClick(0);
                var stancePicker = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                stancePicker.SelectManeuver("Punishing Stance");
                Assert.AreEqual("Punishing Stance", stanceStrip.Slots[0].SelectedElement?.Name);
                Assert.AreEqual(0, stanceStrip.ActiveSlotIndex);
            }
        }

        [TestMethod]
        public void ManeuverKnown_UnavailableAtLaterLevels_UnlessSwappedOut() {
            var session = CreateAdeptSession("Warblade", "Warblade", "Warblade", "Warblade", "Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 2, "Leading the Attack");
            session.SetProgressionSlot("martial_maneuvers", "stances", wb1, 0, "Punishing Stance");
            session.Recalculate();

            using (var dialog = new LevelDetailsDialog(session)) {
                // At Warblade 2, Steel Wind is already known at Level 1 -> hidden when HideInvalidChoices is true
                dialog.PrepareLevel(1);
                var manStrip2 = dialog.Controls.OfType<MultiElementReceptorControl>().First();
                manStrip2.PerformSlotClick(0);
                var picker2 = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                Assert.IsFalse(picker2.VisibleCards.Any(c => c.Element.Name == "Steel Wind"),
                    "Maneuver known at Level 1 should be hidden at Level 2 by HideInvalidChoices.");

                picker2.HideInvalidChoices = false;
                var steelWindCard2 = picker2.VisibleCards.First(c => c.Element.Name == "Steel Wind");
                Assert.IsTrue(steelWindCard2.HasWarnings, "Revealed duplicate maneuver should carry an Unmet warning.");

                // At Warblade 4, Punishing Stance is already known at Level 1 -> hidden at Level 4 stance slot
                dialog.PrepareLevel(3);
                var stanceStrip4 = dialog.Controls.OfType<MultiElementReceptorControl>().Last();
                stanceStrip4.PerformSlotClick(0);
                var stancePicker4 = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                Assert.IsFalse(stancePicker4.VisibleCards.Any(c => c.Element.Name == "Punishing Stance"),
                    "Stance known at Level 1 should be hidden at Level 4 by HideInvalidChoices.");
            }

            // Swap out Steel Wind at Warblade 4 -> Steel Wind becomes available again at Warblade 5
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "Mountain Hammer");
            using (var dialog = new LevelDetailsDialog(session)) {
                dialog.PrepareLevel(4); // Warblade 5
                var manStrip5 = dialog.Controls.OfType<MultiElementReceptorControl>().First();
                manStrip5.PerformSlotClick(0);
                var picker5 = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();
                Assert.IsTrue(picker5.VisibleCards.Any(c => c.Element.Name == "Steel Wind"),
                    "Maneuver swapped out at Level 4 should be available again at Level 5.");
            }
        }

        [TestMethod]
        public void ManeuverKnown_OutOfOrderSelection_ShowsAtLevelTagAndEjectsLaterSlotAndSwap() {
            var session = CreateAdeptSession("Warblade", "Warblade", "Warblade", "Warblade");
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var wb2 = ProgressionSlotKey.Class("Warblade", 2);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb2, 0, "Moment of Perfect Mind");
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "Leading the Attack");
            session.Recalculate();

            using (var dialog = new LevelDetailsDialog(session)) {
                // Open Level 1 (Warblade 1)
                dialog.PrepareLevel(0);
                var manStrip1 = dialog.Controls.OfType<MultiElementReceptorControl>().First();
                manStrip1.PerformSlotClick(2);
                var picker1 = dialog.PickerHost.Controls.OfType<ManeuverPicker>().First();

                // Moment of Perfect Mind (at Level 2) is visible with "At Lvl 2" tag even when HideInvalidChoices is true
                var mpmCard = picker1.VisibleCards.FirstOrDefault(c => c.Element.Name == "Moment of Perfect Mind");
                Assert.IsNotNull(mpmCard, "Later-level maneuver should remain visible at Level 1.");
                Assert.AreEqual("At Lvl 2", mpmCard!.WarningTagText);

                // Leading the Attack (swap replacement at Level 4) shows "At Lvl 4" tag
                var ltaCard = picker1.VisibleCards.FirstOrDefault(c => c.Element.Name == "Leading the Attack");
                Assert.IsNotNull(ltaCard);
                Assert.AreEqual("At Lvl 4", ltaCard!.WarningTagText);

                // Selecting Moment of Perfect Mind at Level 1 ejects Level 2's slot and clears the tag
                picker1.SelectManeuver("Moment of Perfect Mind");
                var engine = session.GetSubsystem("martial_maneuvers")!;
                var wb2Slots = engine.GetSlots("maneuvers", "Warblade")
                    .Where(s => s.GrantSlot != null && s.GrantSlot.Equals(wb2))
                    .ToList();
                Assert.AreEqual("", wb2Slots[0].Element ?? "", "Level 2 slot should be ejected when selected at Level 1.");
                Assert.AreEqual("", mpmCard.WarningTagText, "Warning tag should clear after ejection.");

                // Selecting Leading the Attack at Level 1 (into slot 0) ejects Level 4's swap
                manStrip1.PerformSlotClick(0);
                Assert.AreEqual(0, manStrip1.ActiveSlotIndex, "Slot 0 should be active.");
                picker1.SelectManeuver("Leading the Attack");
                Assert.AreEqual("Leading the Attack", manStrip1.Slots[0].SelectedElement?.Name, "Slot 0 should now hold Leading the Attack.");
                Assert.AreEqual(0, engine.Swaps.Count, "Level 4 swap should be cleared when its replacement is selected at Level 1.");
            }
        }
    }
}
