using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class SublimeWayUITests {
        private static CharacterSession CreateSession(params string[] classLevels) {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            foreach (var cls in classLevels) {
                character.classLevels.Add(cls);
            }
            var session = new CharacterSession(character, catalog);
            session.Recalculate();
            return session;
        }

        [TestMethod]
        public void SublimeWayUI_Registration_RegistersMartialManeuversAndAliases() {
            var registry = SubsystemUIRegistry.CreateDefault();
            var provider = registry.GetBySubsystemId("martial_maneuvers");
            Assert.IsNotNull(provider);
            Assert.IsInstanceOfType(provider, typeof(SublimeWayUI));

            Assert.AreSame(provider, registry.GetByElementType("maneuver"));
            Assert.AreSame(provider, registry.GetByElementType("stance"));
        }

        [TestMethod]
        public void SublimeWayUI_IsActive_TrueForClassOrFeatSublimeWayCapabilities() {
            var provider = new SublimeWayUI();

            // Fighter without Sublime Way feats -> inactive
            var fighterSession = CreateSession("Fighter");
            Assert.IsFalse(provider.IsActive(fighterSession));

            // Warblade -> active
            var warbladeSession = CreateSession("Warblade");
            Assert.IsTrue(provider.IsActive(warbladeSession));

            // Fighter with Martial Study -> active
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Steel Wind"
                }));
            var featSession = new CharacterSession(character, catalog);
            featSession.Recalculate();
            Assert.IsTrue(provider.IsActive(featSession));
        }

        [TestMethod]
        public void SublimeWayUI_CreateElementPicker_ReturnsManeuverPicker() {
            var session = CreateSession("Warblade");
            var provider = new SublimeWayUI();
            var context = new ElementPickerContext { ElementType = "maneuver" };

            using (var picker = provider.CreateElementPicker(session, context)) {
                Assert.IsNotNull(picker);
                Assert.IsInstanceOfType(picker, typeof(ManeuverPicker));
            }
        }

        [TestMethod]
        public void ManeuverCardControl_OtherType_ReplacesOtherWithActionCost_AndOmitsForStandardTypes() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));

            var ironHeartSurge = def.Elements["Iron Heart Surge"];
            var steelWind = def.Elements["Steel Wind"];
            var punishingStance = def.Elements["Punishing Stance"];

            using (var surgeCard = new ManeuverCardControl(ironHeartSurge))
            using (var strikeCard = new ManeuverCardControl(steelWind))
            using (var stanceCard = new ManeuverCardControl(punishingStance)) {
                Assert.AreEqual("Lvl 3 Standard", surgeCard.LevelTypeText);
                Assert.AreEqual("Iron Heart Surge", surgeCard.TitleText);
                Assert.AreEqual("Iron Heart", surgeCard.DisciplineText);

                Assert.AreEqual("Lvl 1 Strike", strikeCard.LevelTypeText);
                Assert.AreEqual("Lvl 1 Stance", stanceCard.LevelTypeText);
            }
        }

        [TestMethod]
        public void ManeuverDetailsControl_RendersKickerTitleMetadataWarningsAndDescription() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));

            var ironHeartSurge = def.Elements["Iron Heart Surge"];
            var punishingStance = def.Elements["Punishing Stance"];

            using (var details = new ManeuverDetailsControl()) {
                // Initially empty
                Assert.IsFalse(details.HasElement);

                // Maneuver with "Other" type -> displays Standard instead of Other
                var warnings = new[] { new ValidationWarning("Requires Max Lvl 3", WarningKind.Unmet) };
                details.SetManeuver(ironHeartSurge, warnings);
                Assert.IsTrue(details.HasElement);
                Assert.AreEqual("MANEUVER DETAILS", details.KickerText);
                Assert.AreEqual("Iron Heart Surge", details.TitleText);
                Assert.AreEqual(Color.FromArgb(0, 90, 158), details.TitleColor);
                Assert.AreEqual("Iron Heart · Level 3 Standard", details.SubtitleText);
                StringAssert.Contains(details.MetadataText, "Source: Tome of Battle, p. 68");
                StringAssert.Contains(details.MetadataText, "Prereq: 1 Iron Heart maneuver");
                StringAssert.Contains(details.DescriptionText, "Select one spell, effect, or condition");
                StringAssert.Contains(details.WarningsText, "Requires Max Lvl 3");

                // Stance -> STANCE DETAILS kicker, no Prereq when none
                details.SetManeuver(punishingStance);
                Assert.AreEqual("STANCE DETAILS", details.KickerText);
                Assert.AreEqual("Iron Heart · Level 1 Stance", details.SubtitleText);
                Assert.IsFalse(details.MetadataText.Contains("Prereq:"));
            }
        }

        private static Func<SubsystemElement, IReadOnlyList<ValidationWarning>> CreateWarbladeWarningProvider(
            ICharacterSession session,
            int level = 1,
            string slotGroup = "maneuvers",
            string filter = "maneuver") {
            var desc = new ChoiceDescriptor(slotGroup, slotGroup, "SubsystemElements", filter, slotGroup: slotGroup);
            var key = ProgressionSlotKey.Class("Warblade", level);
            return elem => session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, elem.Name, level, "Warblade", desc, slot: key));
        }

        [TestMethod]
        public void ManeuverPicker_HideInvalidChoices_HidesIneligibleCardsAndInvalidPills_AndUncheckedAllowsWarningSelection() {
            var session = CreateSession("Warblade");
            var warbladeWarningProvider = CreateWarbladeWarningProvider(session, 1);
            var warbladeDisciplines = new HashSet<string>(
                new[] { "Diamond Mind", "Iron Heart", "Stone Dragon", "Tiger Claw", "White Raven" },
                StringComparer.OrdinalIgnoreCase);

            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 1,
                WarningProvider = elem => {
                    var list = warbladeWarningProvider(elem).ToList();
                    var disc = ManeuverDisplayHelper.GetDiscipline(elem);
                    if (!warbladeDisciplines.Contains(disc)) {
                        list.Add(new ValidationWarning("Not a class discipline", WarningKind.Unmet));
                    }
                    return list;
                }
            };

            using (var picker = new ManeuverPicker(session, context)) {
                Assert.IsTrue(picker.HideInvalidChoices);

                // Only Level 1 Warblade-discipline maneuvers without unmet prerequisites should be visible
                var visibleNames = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                CollectionAssert.Contains(visibleNames, "Steel Wind");
                CollectionAssert.DoesNotContain(visibleNames, "Mountain Hammer"); // Level 2
                CollectionAssert.DoesNotContain(visibleNames, "Sudden Leap");     // Requires 1 Tiger Claw maneuver
                CollectionAssert.DoesNotContain(visibleNames, "Burning Blade");   // Desert Wind

                // Invalid Level and Discipline pills are hidden when HideInvalidChoices is checked
                CollectionAssert.AreEquivalent(new[] { "All", "Lvl 1" }, picker.VisibleLevelPillTexts.ToList());
                CollectionAssert.DoesNotContain(picker.VisibleDisciplinePillTexts.ToList(), "Desert Wind");
                CollectionAssert.Contains(picker.VisibleDisciplinePillTexts.ToList(), "Iron Heart");

                // Uncheck Hide invalid choices -> reveals ineligible cards with warnings and hidden pills
                picker.HideInvalidChoices = false;
                Assert.IsTrue(picker.VisibleLevelPillTexts.Contains("Lvl 2"));
                Assert.IsTrue(picker.VisibleDisciplinePillTexts.Contains("Desert Wind"));

                var mountainHammerCard = picker.VisibleCards.FirstOrDefault(c => c.Element.Name == "Mountain Hammer");
                Assert.IsNotNull(mountainHammerCard);
                Assert.IsTrue(mountainHammerCard!.HasWarnings);

                // Enable, Don't Enforce: selecting an out-of-access maneuver still delivers it
                SubsystemElement? delivered = null;
                picker.ElementDelivered += e => delivered = e;
                mountainHammerCard.PerformActionClick();
                Assert.IsNotNull(delivered);
                Assert.AreEqual("Mountain Hammer", delivered!.Name);
            }
        }

        [TestMethod]
        public void ManeuverPicker_FilterPills_FilterBySearchLevelDisciplineAndType() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 1,
                WarningProvider = CreateWarbladeWarningProvider(session, 1)
            };

            using (var picker = new ManeuverPicker(session, context)) {
                picker.HideInvalidChoices = false;

                // Filter by Level 3 + Discipline Iron Heart + Type Other -> Iron Heart Surge
                picker.SelectLevelFilter(3);
                picker.SelectDisciplineFilter("Iron Heart");
                picker.SelectTypeFilter("Other");

                var filtered = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                CollectionAssert.AreEquivalent(new[] { "Iron Heart Surge" }, filtered);
                Assert.AreEqual("Lvl 3 Standard", picker.VisibleCards[0].LevelTypeText);

                // Clear filters and search by text
                picker.SelectLevelFilter(null);
                picker.SelectDisciplineFilter(null);
                picker.SelectTypeFilter(null);
                picker.SearchText = "Sudden Leap";

                Assert.AreEqual(1, picker.VisibleCards.Count);
                Assert.AreEqual("Sudden Leap", picker.VisibleCards[0].Element.Name);
            }
        }

        [TestMethod]
        public void ManeuverPicker_CandidateElements_ScopesPoolToCandidates() {
            var session = CreateSession("Warblade");
            Assert.IsTrue(session.Catalog.TryGetSubsystem("martial_maneuvers", out var def));
            var candidates = new[] { def.Elements["Steel Wind"], def.Elements["Sudden Leap"] };

            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 4,
                CandidateElements = candidates
            };

            using (var picker = new ManeuverPicker(session, context)) {
                var names = picker.VisibleCards.Select(c => c.Element.Name).ToList();
                CollectionAssert.AreEquivalent(new[] { "Steel Wind", "Sudden Leap" }, names);
                Assert.AreEqual("Swap Out", picker.VisibleCards[0].ActionButtonText);
            }
        }

        [TestMethod]
        public void ManeuverPicker_StanceFilter_HidesTypePills() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "stance",
                Filter = "stance",
                AcquisitionLevel = 1,
                WarningProvider = CreateWarbladeWarningProvider(session, 1, "stances", "stance")
            };

            using (var picker = new ManeuverPicker(session, context)) {
                Assert.IsFalse(picker.IsTypeFilterRowVisible);
                Assert.IsTrue(picker.VisibleCards.All(c => string.Equals(c.Element.Type, "Stance", StringComparison.OrdinalIgnoreCase)));
            }
        }

        [TestMethod]
        public void ManeuverPicker_DeliverElements_FiresEventsAndKeepsPickerOpen() {
            var session = CreateSession("Warblade");
            var context = new ElementPickerContext {
                ElementType = "maneuver",
                Filter = "maneuver",
                AcquisitionLevel = 1,
                WarningProvider = CreateWarbladeWarningProvider(session, 1)
            };

            using (var picker = new ManeuverPicker(session, context)) {
                var deliveredBatches = new List<IReadOnlyList<SubsystemElement>>();
                picker.ElementsDelivered += list => deliveredBatches.Add(list);

                var steelWind = picker.VisibleCards.First(c => c.Element.Name == "Steel Wind");
                var wolfFang = picker.VisibleCards.First(c => c.Element.Name == "Wolf Fang Strike");

                // Clicking card focuses details inspector without delivering
                steelWind.PerformCardClick();
                Assert.AreEqual("Steel Wind", picker.DetailsControl.TitleText);
                Assert.AreEqual(0, deliveredBatches.Count);

                // Clicking + Add delivers [Steel Wind]
                steelWind.PerformActionClick();
                Assert.AreEqual(1, deliveredBatches.Count);
                CollectionAssert.AreEqual(new[] { "Steel Wind" }, deliveredBatches[0].Select(e => e.Name).ToArray());
                Assert.AreEqual("✓ Selected", steelWind.ActionButtonText);
                Assert.IsFalse(picker.IsDisposed);

                // Clicking + Add on Wolf Fang Strike delivers [Steel Wind, Wolf Fang Strike]
                wolfFang.PerformActionClick();
                Assert.AreEqual(2, deliveredBatches.Count);
                CollectionAssert.AreEqual(new[] { "Steel Wind", "Wolf Fang Strike" }, deliveredBatches[1].Select(e => e.Name).ToArray());

                // Toggling Steel Wind off delivers [Wolf Fang Strike]
                steelWind.PerformActionClick();
                Assert.AreEqual(3, deliveredBatches.Count);
                CollectionAssert.AreEqual(new[] { "Wolf Fang Strike" }, deliveredBatches[2].Select(e => e.Name).ToArray());
                Assert.AreEqual("+ Add", steelWind.ActionButtonText);
            }
        }
    }
}
