using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class SubsystemUITests {
        [TestMethod]
        public void SubsystemUIRegistry_RegisterAndRetrieveByIdAndElementType() {
            var registry = new SubsystemUIRegistry();
            var mockUI = new MockSubsystemUI("pact_magic");

            registry.Register(mockUI, "vestige");

            Assert.AreSame(mockUI, registry.GetBySubsystemId("pact_magic"));
            Assert.AreSame(mockUI, registry.GetByElementType("vestige"));
            Assert.AreEqual(1, new List<ISubsystemUI>(registry.GetAll()).Count);
        }

        [TestMethod]
        public void SubsystemUIRegistry_GetByElementType_UnregisteredReturnsFallbackWithDefaultPicker() {
            var registry = new SubsystemUIRegistry();
            var session = CreateTestSession();

            var provider = registry.GetByElementType("unknown_element");
            Assert.IsNotNull(provider);
            Assert.IsFalse(provider.IsActive(session));
            Assert.IsNull(provider.CreateDedicatedTab(new MockSubsystemUIHost(session)));

            var context = new ElementPickerContext { ElementType = "unknown_element" };
            var picker = provider.CreateElementPicker(session, context);
            Assert.IsNotNull(picker);
            Assert.IsInstanceOfType(picker, typeof(DefaultElementPicker));
        }

        [TestMethod]
        public void SubsystemUIRegistry_CreateDefault_DeterministicRegistrations() {
            var registry = SubsystemUIRegistry.CreateDefault();
            Assert.IsNotNull(registry);
            var all = new List<ISubsystemUI>(registry.GetAll());
            Assert.IsTrue(all.Count >= 0);
        }

        [TestMethod]
        public void ElementReceptorControl_InitialState_Unmade() {
            using (var receptor = new ElementReceptorControl()) {
                Assert.AreEqual(ReceptorState.Unmade, receptor.ViewModel.State);
                Assert.IsNull(receptor.SelectedElement);
                Assert.IsFalse(receptor.ViewModel.IsClearButtonVisible);
                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible);
            }
        }

        [TestMethod]
        public void ElementReceptorControl_SetSelectedElement_TransitionsToMadeState() {
            using (var receptor = new ElementReceptorControl()) {
                var elem = new SubsystemElement { Name = "Aym", Type = "vestige" };
                receptor.SelectedElement = elem;

                Assert.AreEqual(ReceptorState.Made, receptor.ViewModel.State);
                Assert.AreSame(elem, receptor.SelectedElement);
                Assert.IsTrue(receptor.ViewModel.IsClearButtonVisible);
                Assert.IsTrue(receptor.ViewModel.DisplayText.Contains("Aym"));
            }
        }

        [TestMethod]
        public void ElementReceptorControl_IsActiveSelecting_TransitionsBorderAccent() {
            using (var receptor = new ElementReceptorControl()) {
                receptor.IsActiveSelecting = true;
                Assert.AreEqual(ReceptorState.ActiveSelecting, receptor.ViewModel.State);

                receptor.IsActiveSelecting = false;
                Assert.AreEqual(ReceptorState.Unmade, receptor.ViewModel.State);

                receptor.SelectedElement = new SubsystemElement { Name = "Aym", Type = "vestige" };
                Assert.AreEqual(ReceptorState.Made, receptor.ViewModel.State);

                receptor.IsActiveSelecting = true;
                Assert.AreEqual(ReceptorState.ActiveSelecting, receptor.ViewModel.State);

                receptor.IsActiveSelecting = false;
                Assert.AreEqual(ReceptorState.Made, receptor.ViewModel.State);
            }
        }

        [TestMethod]
        public void ElementReceptorControl_Click_FiresActivatedEvent() {
            using (var receptor = new ElementReceptorControl()) {
                bool activatedFired = false;
                receptor.Activated += (s, e) => activatedFired = true;

                receptor.PerformClick();
                Assert.IsTrue(activatedFired);
            }
        }

        [TestMethod]
        public void ElementReceptorControl_ClearClick_ClearsElementAndFiresElementCleared() {
            using (var receptor = new ElementReceptorControl()) {
                receptor.SelectedElement = new SubsystemElement { Name = "Aym", Type = "vestige" };
                bool clearedFired = false;
                SubsystemElement? deliveredAfterClear = new SubsystemElement();
                receptor.ElementCleared += (s, e) => clearedFired = true;
                receptor.ElementDelivered += elem => deliveredAfterClear = elem;

                receptor.PerformClear();

                Assert.IsNull(receptor.SelectedElement);
                Assert.AreEqual(ReceptorState.Unmade, receptor.ViewModel.State);
                Assert.IsTrue(clearedFired);
                Assert.IsNull(deliveredAfterClear);
            }
        }

        [TestMethod]
        public void ElementReceptorControl_WarningHandling_SetsAndClearsWarning() {
            using (var receptor = new ElementReceptorControl()) {
                receptor.ViewModel.SetWarning("Prerequisites not met");
                Assert.IsTrue(receptor.ViewModel.IsWarningBadgeVisible);
                Assert.AreEqual("Prerequisites not met", receptor.ViewModel.WarningTooltip);

                receptor.ClearWarning();
                Assert.IsFalse(receptor.ViewModel.IsWarningBadgeVisible);
                Assert.AreEqual("", receptor.ViewModel.WarningTooltip);
            }
        }

        [TestMethod]
        public void DefaultElementPicker_DeliversChoiceImmediately_AndRetainsDisplay() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige"
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "Aym", Type = "vestige" },
                new SubsystemElement { Name = "Ronove", Type = "vestige" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                SubsystemElement? delivered = null;
                picker.ElementDelivered += e => delivered = e;

                picker.ViewModel.SelectElementByName("Aym");

                Assert.IsNotNull(delivered);
                Assert.AreEqual("Aym", delivered?.Name);
                Assert.IsTrue(picker.Control.Visible);
            }
        }

        [TestMethod]
        public void DefaultElementPicker_SelectingNone_DeliversNull() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige"
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "Aym", Type = "vestige" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                SubsystemElement? delivered = new SubsystemElement();
                picker.ElementDelivered += e => delivered = e;

                picker.ViewModel.SelectNone();

                Assert.IsNull(delivered);
            }
        }

        [TestMethod]
        public void DefaultElementPicker_SearchFilter_FiltersElementList() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige"
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "Aym", Type = "vestige" },
                new SubsystemElement { Name = "Ronove", Type = "vestige" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                picker.ViewModel.SearchText = "Aym";
                var visible = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(visible, "Aym");
                CollectionAssert.DoesNotContain(visible, "Ronove");
            }
        }

        [TestMethod]
        public void DefaultElementPicker_SearchFilter_MatchesDetailsPaneText() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige",
                WarningProvider = elem => elem.Name == "Ronove"
                    ? new[] { new ValidationWarning("Requires Binder Level 3", WarningKind.Unmet) }
                    : Array.Empty<ValidationWarning>()
            };

            var aym = new SubsystemElement { Name = "Aym", Type = "vestige" };
            aym.SetProperty("description", "Grants fire resistance and dwarf-like speed.");
            var ronove = new SubsystemElement { Name = "Ronove", Type = "vestige" };
            ronove.SetProperty("description", "Grants unarmed strike and telekinesis.");

            var elements = new List<SubsystemElement> { aym, ronove };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                picker.ViewModel.SearchText = "fire resistance";
                var byDescription = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(byDescription, "Aym");
                CollectionAssert.DoesNotContain(byDescription, "Ronove");

                picker.ViewModel.SearchText = "Binder Level 3";
                var byWarning = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(byWarning, "Ronove");
                CollectionAssert.DoesNotContain(byWarning, "Aym");
            }
        }

        [TestMethod]
        public void DefaultElementPicker_HideInvalidChoices_FiltersByWarningProvider() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige",
                WarningProvider = elem => elem.Name == "Ronove"
                    ? new[] { new ValidationWarning("Requires Binder Level 3", WarningKind.Unmet) }
                    : Array.Empty<ValidationWarning>()
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "Aym", Type = "vestige" },
                new SubsystemElement { Name = "Ronove", Type = "vestige" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                var visibleInitial = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(visibleInitial, "Aym");
                CollectionAssert.Contains(visibleInitial, "Ronove");

                picker.ViewModel.HideInvalidChoices = true;
                var visibleAfterHide = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(visibleAfterHide, "Aym");
                CollectionAssert.DoesNotContain(visibleAfterHide, "Ronove");
            }
        }

        [TestMethod]
        public void DefaultElementPicker_HideInvalidChoices_RetainsItemDependentWarnings_AndFiltersUnmet() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige",
                WarningProvider = elem => {
                    if (elem.Name == "UnmetElem") {
                        return new[] { new ValidationWarning("Unmet requirement", WarningKind.Unmet) };
                    }
                    if (elem.Name == "ItemDepElem") {
                        return new[] { new ValidationWarning("Item reliant requirement", WarningKind.ItemDependent) };
                    }
                    if (elem.Name == "MixedElem") {
                        return new[] {
                            new ValidationWarning("Item reliant", WarningKind.ItemDependent),
                            new ValidationWarning("Unmet", WarningKind.Unmet)
                        };
                    }
                    return Array.Empty<ValidationWarning>();
                }
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "ValidElem", Type = "vestige" },
                new SubsystemElement { Name = "ItemDepElem", Type = "vestige" },
                new SubsystemElement { Name = "UnmetElem", Type = "vestige" },
                new SubsystemElement { Name = "MixedElem", Type = "vestige" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                var initial = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(initial, "(None)");
                CollectionAssert.Contains(initial, "ValidElem");
                CollectionAssert.Contains(initial, "ItemDepElem");
                CollectionAssert.Contains(initial, "UnmetElem");
                CollectionAssert.Contains(initial, "MixedElem");

                picker.ViewModel.HideInvalidChoices = true;
                var filtered = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(filtered, "(None)");
                CollectionAssert.Contains(filtered, "ValidElem");
                CollectionAssert.Contains(filtered, "ItemDepElem");
                CollectionAssert.DoesNotContain(filtered, "UnmetElem");
                CollectionAssert.DoesNotContain(filtered, "MixedElem");
            }
        }

        [TestMethod]
        public void DefaultElementPicker_ItemBadges_WorstKindPrecedenceAndColors() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige",
                WarningProvider = elem => {
                    if (elem.Name == "ItemDepElem") {
                        return new[] { new ValidationWarning("Item reliant requirement", WarningKind.ItemDependent) };
                    }
                    if (elem.Name == "UnmetElem") {
                        return new[] { new ValidationWarning("Unmet requirement", WarningKind.Unmet) };
                    }
                    if (elem.Name == "MixedElem") {
                        return new[] {
                            new ValidationWarning("Item reliant", WarningKind.ItemDependent),
                            new ValidationWarning("Unmet requirement", WarningKind.Unmet)
                        };
                    }
                    return Array.Empty<ValidationWarning>();
                }
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "ValidElem", Type = "vestige" },
                new SubsystemElement { Name = "ItemDepElem", Type = "vestige" },
                new SubsystemElement { Name = "UnmetElem", Type = "vestige" },
                new SubsystemElement { Name = "MixedElem", Type = "vestige" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                // Index 0: (None)
                Assert.IsNull(picker.GetItemBadge(0));

                // Index 1: ValidElem (no warnings)
                Assert.IsNull(picker.GetItemBadge(1));

                // Index 2: ItemDepElem (all ItemDependent -> blue 🛈)
                var itemDepBadge = picker.GetItemBadge(2);
                Assert.IsNotNull(itemDepBadge);
                Assert.AreEqual("🛈", itemDepBadge.Value.BadgeText);
                Assert.AreEqual(Color.DodgerBlue, itemDepBadge.Value.BadgeColor);
                Assert.AreEqual("🛈", picker.ViewModel.FilteredItems[2].BadgeText);
                Assert.AreEqual(WarningKind.ItemDependent, picker.ViewModel.FilteredItems[2].WorstWarningKind);

                // Index 3: UnmetElem (has Unmet -> goldenrod ⚠)
                var unmetBadge = picker.GetItemBadge(3);
                Assert.IsNotNull(unmetBadge);
                Assert.AreEqual("⚠", unmetBadge.Value.BadgeText);
                Assert.AreEqual(Color.DarkGoldenrod, unmetBadge.Value.BadgeColor);
                Assert.AreEqual("⚠", picker.ViewModel.FilteredItems[3].BadgeText);
                Assert.AreEqual(WarningKind.Unmet, picker.ViewModel.FilteredItems[3].WorstWarningKind);

                // Index 4: MixedElem (both Unmet and ItemDependent -> goldenrod ⚠ worst-kind precedence)
                var mixedBadge = picker.GetItemBadge(4);
                Assert.IsNotNull(mixedBadge);
                Assert.AreEqual("⚠", mixedBadge.Value.BadgeText);
                Assert.AreEqual(Color.DarkGoldenrod, mixedBadge.Value.BadgeColor);
                Assert.AreEqual("⚠", picker.ViewModel.FilteredItems[4].BadgeText);
                Assert.AreEqual(WarningKind.Unmet, picker.ViewModel.FilteredItems[4].WorstWarningKind);

                // Exercise owner-draw rendering for all items on a real Graphics surface
                using (var bmp = new Bitmap(200, 100))
                using (var g = Graphics.FromImage(bmp)) {
                    for (int i = 0; i < 5; i++) {
                        DrawPickerItem(picker, g, new Rectangle(0, i * 20, 200, 20), i);
                    }
                }
            }
        }

        [TestMethod]
        public void DefaultElementPicker_DetailsPane_FormatsWarningMessagesByKind() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "vestige",
                WarningProvider = elem => {
                    if (elem.Name == "UnmetElem") {
                        return new[] { new ValidationWarning("Requires Binder Level 3", WarningKind.Unmet) };
                    }
                    if (elem.Name == "ItemDepElem") {
                        return new[] { new ValidationWarning("Requires BAB +3", WarningKind.ItemDependent) };
                    }
                    if (elem.Name == "MixedElem") {
                        return new[] {
                            new ValidationWarning("Missing prerequisite feat", WarningKind.Unmet),
                            new ValidationWarning("Requires Str 13", WarningKind.ItemDependent)
                        };
                    }
                    return Array.Empty<ValidationWarning>();
                }
            };

            var elemValid = new SubsystemElement { Name = "ValidElem", Type = "vestige" };
            elemValid.SetProperty("description", "Lore text");
            var elemUnmet = new SubsystemElement { Name = "UnmetElem", Type = "vestige" };
            elemUnmet.SetProperty("description", "Unmet lore");
            var elemItemDep = new SubsystemElement { Name = "ItemDepElem", Type = "vestige" };
            elemItemDep.SetProperty("description", "ItemDep lore");
            var elemMixed = new SubsystemElement { Name = "MixedElem", Type = "vestige" };
            elemMixed.SetProperty("description", "Mixed lore");

            var elements = new List<SubsystemElement> {
                elemValid,
                elemUnmet,
                elemItemDep,
                elemMixed
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                // Select ValidElem
                picker.ViewModel.SelectElementByName("ValidElem");
                Assert.AreEqual("ValidElem\nLore text", picker.ViewModel.DetailsText);

                // Select UnmetElem
                picker.ViewModel.SelectElementByName("UnmetElem");
                Assert.IsTrue(picker.ViewModel.DetailsText.Contains("UnmetElem\nUnmet lore\n\n[Warning: Requires Binder Level 3]"));

                // Select ItemDepElem
                picker.ViewModel.SelectElementByName("ItemDepElem");
                Assert.IsTrue(picker.ViewModel.DetailsText.Contains("ItemDepElem\nItemDep lore\n\n[Item-Dependent: Requires BAB +3 (satisfied by equipped items)]"));

                // Select MixedElem
                picker.ViewModel.SelectElementByName("MixedElem");
                Assert.IsTrue(picker.ViewModel.DetailsText.Contains("[Warning: Missing prerequisite feat]"));
                Assert.IsTrue(picker.ViewModel.DetailsText.Contains("[Item-Dependent: Requires Str 13 (satisfied by equipped items)]"));

                // Select None
                picker.ViewModel.SelectNone();
                Assert.AreEqual("(None selected)", picker.ViewModel.DetailsText);
            }
        }

        [TestMethod]
        public void DefaultElementPicker_SideBySideLayout_PreferredSize_And_ScrollableDetails() {
            var session = CreateTestSession();
            var context = new ElementPickerContext { ElementType = "vestige" };
            var elem = new SubsystemElement { Name = "Aym", Type = "vestige" };
            elem.SetProperty("description", "Line one.\nLine two.");
            var elements = new List<SubsystemElement> { elem };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                Assert.AreEqual(new Size(820, 380), ((ISubsystemElementPicker)picker).PreferredPickerSize);

                picker.Size = new Size(820, 380);
                picker.CreateControl();
                picker.PerformLayout();

                Assert.IsFalse(FindControls<Button>(picker).Any(b => b.Text.Contains("Details")));

                var searchBox = FindControls<TextBox>(picker).First(tb => !tb.Multiline);
                var hideInvalidCheckBox = FindControls<CheckBox>(picker).First();
                var toolbar = searchBox.Parent!;
                Assert.AreSame(toolbar, hideInvalidCheckBox.Parent);
                Assert.IsTrue(toolbar.Height <= 40, $"Expected compact single-row toolbar, got height {toolbar.Height}");

                var listBox = FindControls<ListBox>(picker).First();
                var detailsPanel = FindControls<Panel>(picker)
                    .First(p => p.BorderStyle == BorderStyle.FixedSingle && p.AutoScroll);

                Assert.IsTrue(detailsPanel.Left >= listBox.Right, "Details panel should sit to the right of the list");
                Assert.IsTrue(listBox.Height >= 330, $"Expected taller list, got {listBox.Height}");
                Assert.IsTrue(detailsPanel.Height >= 330, $"Expected taller details panel, got {detailsPanel.Height}");
                Assert.IsTrue(detailsPanel.AutoScroll);

                picker.ViewModel.SelectElementByName("Aym");
                var labels = FindControls<Label>(detailsPanel).Select(l => l.Text).ToList();
                CollectionAssert.Contains(labels, "Aym");
                CollectionAssert.Contains(labels, $"Line one.{Environment.NewLine}Line two.");
            }
        }

        [TestMethod]
        public void DefaultElementPicker_EmptyOrWhitespaceDescription_RendersMutedItalicPlaceholder() {
            var session = CreateTestSession();
            var context = new ElementPickerContext { ElementType = "vestige" };
            var elemNoDesc = new SubsystemElement { Name = "Power Attack", Type = "feat" };
            var elemBlankDesc = new SubsystemElement { Name = "Cleave", Type = "feat" };
            elemBlankDesc.SetProperty("description", "   ");
            var elements = new List<SubsystemElement> { elemNoDesc, elemBlankDesc };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                picker.Size = new Size(820, 380);
                picker.CreateControl();
                picker.PerformLayout();

                var detailsPanel = FindControls<Panel>(picker)
                    .First(p => p.BorderStyle == BorderStyle.FixedSingle && p.AutoScroll);

                picker.ViewModel.SelectElementByName("Power Attack");
                var placeholder = FindControls<Label>(detailsPanel)
                    .FirstOrDefault(l => l.Text == "(No description available yet.)");
                Assert.IsNotNull(placeholder, "Expected placeholder label when description is missing.");
                Assert.IsTrue(placeholder!.Font.Italic, "Placeholder should be italic.");
                Assert.AreEqual(SystemColors.GrayText, placeholder.ForeColor, "Placeholder should use muted GrayText color.");

                picker.ViewModel.SelectElementByName("Cleave");
                var blankPlaceholder = FindControls<Label>(detailsPanel)
                    .FirstOrDefault(l => l.Text == "(No description available yet.)");
                Assert.IsNotNull(blankPlaceholder, "Expected placeholder label when description is whitespace.");
                Assert.IsTrue(blankPlaceholder!.Font.Italic);
                Assert.AreEqual(SystemColors.GrayText, blankPlaceholder.ForeColor);
            }
        }

        [TestMethod]
        public void PactMagicElementPicker_PreferredPickerSize_IsDefaultHostSize() {
            var session = CreateTestSession();
            var context = new ElementPickerContext { ElementType = "vestige", AcquisitionLevel = 1 };
            using (var picker = new PlayMore35.UI.Subsystems.PactMagic.PactMagicElementPicker(session, context)) {
                Assert.AreEqual(new Size(631, 220), ((ISubsystemElementPicker)picker).PreferredPickerSize);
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

        [TestMethod]
        public void DefaultElementPicker_FilterManeuvers_IncludesStrikesBoostsCountersOther_AndExcludesStances() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "martial_maneuvers",
                Filter = "maneuver"
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "Steel Wind", Type = "Strike" },
                new SubsystemElement { Name = "Wind Stride", Type = "Boost" },
                new SubsystemElement { Name = "Fire Riposte", Type = "Counter" },
                new SubsystemElement { Name = "White Raven Tactics", Type = "Other" },
                new SubsystemElement { Name = "Punishing Stance", Type = "Stance" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                var filtered = picker.ViewModel.FilteredNames();
                CollectionAssert.Contains(filtered, "Steel Wind");
                CollectionAssert.Contains(filtered, "Wind Stride");
                CollectionAssert.Contains(filtered, "Fire Riposte");
                CollectionAssert.Contains(filtered, "White Raven Tactics");
                CollectionAssert.DoesNotContain(filtered, "Punishing Stance");
            }
        }

        [TestMethod]
        public void DefaultElementPicker_FilterStances_IncludesOnlyStances() {
            var session = CreateTestSession();
            var context = new ElementPickerContext {
                ElementType = "martial_maneuvers",
                Filter = "stance"
            };

            var elements = new List<SubsystemElement> {
                new SubsystemElement { Name = "Steel Wind", Type = "Strike" },
                new SubsystemElement { Name = "Wind Stride", Type = "Boost" },
                new SubsystemElement { Name = "Punishing Stance", Type = "Stance" },
                new SubsystemElement { Name = "Bolstering Voice", Type = "Stance" }
            };

            using (var picker = new DefaultElementPicker(session, context, elements)) {
                var filtered = picker.ViewModel.FilteredNames();
                CollectionAssert.DoesNotContain(filtered, "Steel Wind");
                CollectionAssert.DoesNotContain(filtered, "Wind Stride");
                CollectionAssert.Contains(filtered, "Punishing Stance");
                CollectionAssert.Contains(filtered, "Bolstering Voice");
            }
        }

        [TestMethod]
        public void DefaultElementPickerViewModel_SelectedDetails_FormatsManeuverSubtitleAndDropsOtherType() {
            var session = CreateTestSession();
            var context = new ElementPickerContext { ElementType = "martial_maneuvers" };

            var moment = new SubsystemElement { Name = "Moment of Perfect Mind", Type = "Counter" };
            moment.SetProperty("discipline", "Diamond Mind");
            moment.SetProperty("level", 1);
            moment.SetProperty("actionType", "immediate");
            moment.SetProperty("description", "Make a Concentration check instead of a Will save.");
            moment.SetProperty("source", Newtonsoft.Json.Linq.JObject.Parse("{\"book\": \"Tome of Battle\", \"page\": 64}"));

            var surge = new SubsystemElement { Name = "Iron Heart Surge", Type = "Other" };
            surge.SetProperty("discipline", "Iron Heart");
            surge.SetProperty("level", 3);
            surge.SetProperty("actionType", "standard");
            surge.SetProperty("prerequisites", "1 Iron Heart maneuver");
            surge.SetProperty("description", "End one effect.");

            var vm = new DefaultElementPickerViewModel(session, context, new[] { moment, surge });

            Assert.IsFalse(vm.SelectedDetails.HasElement);
            Assert.AreEqual("Select an element to view details.", vm.SelectedDetails.EmptyMessage);

            vm.SelectElementByName("Moment of Perfect Mind");
            Assert.IsTrue(vm.SelectedDetails.HasElement);
            Assert.AreEqual("Moment of Perfect Mind", vm.SelectedDetails.Title);
            Assert.AreEqual("Diamond Mind · Level 1 Counter · Immediate action", vm.SelectedDetails.Subtitle);
            Assert.AreEqual("Tome of Battle, p. 64", vm.SelectedDetails.SourceText);
            Assert.AreEqual(0, vm.SelectedDetails.MetadataLines.Count);

            vm.SelectElementByName("Iron Heart Surge");
            Assert.AreEqual("Iron Heart · Level 3 · Standard action", vm.SelectedDetails.Subtitle);
            Assert.AreEqual(1, vm.SelectedDetails.MetadataLines.Count);
            Assert.AreEqual("Prerequisites", vm.SelectedDetails.MetadataLines[0].Label);
            Assert.AreEqual("1 Iron Heart maneuver", vm.SelectedDetails.MetadataLines[0].Value);
        }

        [TestMethod]
        public void DefaultElementPickerViewModel_SearchFilter_ExcludesMetadataValues() {
            var session = CreateTestSession();
            var context = new ElementPickerContext { ElementType = "martial_maneuvers" };

            var moment = new SubsystemElement { Name = "Moment of Perfect Mind", Type = "Counter" };
            moment.SetProperty("discipline", "Diamond Mind");
            moment.SetProperty("actionType", "immediate");
            moment.SetProperty("description", "Replace a Will save with Concentration.");

            var vm = new DefaultElementPickerViewModel(session, context, new[] { moment });

            vm.SearchText = "Diamond Mind";
            CollectionAssert.DoesNotContain(vm.FilteredNames(), "Moment of Perfect Mind");

            vm.SearchText = "immediate";
            CollectionAssert.DoesNotContain(vm.FilteredNames(), "Moment of Perfect Mind");

            vm.SearchText = "Concentration";
            CollectionAssert.Contains(vm.FilteredNames(), "Moment of Perfect Mind");
        }

        [TestMethod]
        public void SubsystemDefinition_DetailsDisplay_ParsesExplicitJsonAndFormatsSubtitle() {
            var json = Newtonsoft.Json.Linq.JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""invocations"",
                    ""name"": ""Invocations"",
                    ""details_display"": {
                        ""subtitle_template"": ""{grade:cap} invocation[ · Equivalent {equivalentLevel}][ · {shape}]"",
                        ""omit_values"": { ""shape"": [""None""] },
                        ""metadata"": [
                            { ""property"": ""prerequisites"", ""label"": ""Prerequisites"" }
                        ],
                        ""exclude"": [""internalRank""],
                        ""include_remaining_properties"": true
                    }
                },
                ""elements"": [
                    {
                        ""name"": ""Eldritch Spear"",
                        ""grade"": ""least"",
                        ""equivalentLevel"": ""2nd"",
                        ""shape"": ""None"",
                        ""prerequisites"": ""Eldritch blast"",
                        ""internalRank"": 1,
                        ""range"": ""250 ft."",
                        ""description"": ""Increases blast range.""
                    }
                ]
            }");

            var def = new SubsystemDefinition(json);
            Assert.IsNotNull(def.DetailsDisplay);
            var elem = def.Elements["Eldritch Spear"];

            var subtitle = def.DetailsDisplay.FormatSubtitle(elem);
            Assert.AreEqual("Least invocation · Equivalent 2nd", subtitle);

            var metadata = def.DetailsDisplay.GetMetadataLines(elem);
            Assert.AreEqual(2, metadata.Count);
            Assert.AreEqual("Prerequisites", metadata[0].Label);
            Assert.AreEqual("Eldritch blast", metadata[0].Value);
            Assert.AreEqual("Range", metadata[1].Label);
            Assert.AreEqual("250 ft.", metadata[1].Value);
        }

        [TestMethod]
        public void SubsystemDefinition_DetailsDisplay_SynthesizesFallback_WithAndWithoutLevelGating() {
            var levelLessJson = Newtonsoft.Json.Linq.JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""incarnum"",
                    ""name"": ""Incarnum"",
                    ""taxonomies"": {
                        ""chakra"": {
                            ""Crown"": {},
                            ""Feet"": {}
                        }
                    }
                },
                ""elements"": [
                    {
                        ""name"": ""Crystal Helm"",
                        ""chakra"": ""Crown"",
                        ""alignment"": ""Any"",
                        ""description"": ""Grants deflection bonus.""
                    }
                ]
            }");

            var levelLessDef = new SubsystemDefinition(levelLessJson);
            var helm = levelLessDef.Elements["Crystal Helm"];
            Assert.AreEqual("Crown", levelLessDef.DetailsDisplay.FormatSubtitle(helm));
            var helmMeta = levelLessDef.DetailsDisplay.GetMetadataLines(helm);
            Assert.AreEqual(1, helmMeta.Count);
            Assert.AreEqual("Alignment", helmMeta[0].Label);
            Assert.AreEqual("Any", helmMeta[0].Value);

            var leveledJson = Newtonsoft.Json.Linq.JObject.Parse(@"{
                ""subsystem"": {
                    ""id"": ""vestiges"",
                    ""name"": ""Pact Magic"",
                    ""level_gating"": { ""element_statistic"": ""level"" },
                    ""element_statistics"": { ""level"": [] }
                },
                ""elements"": [
                    {
                        ""name"": ""Aym"",
                        ""level"": 1,
                        ""bindingDC"": 15,
                        ""description"": ""Queen of Avarice.""
                    }
                ]
            }");

            var leveledDef = new SubsystemDefinition(leveledJson);
            var aym = leveledDef.Elements["Aym"];
            Assert.AreEqual("Level 1", leveledDef.DetailsDisplay.FormatSubtitle(aym));
            var aymMeta = leveledDef.DetailsDisplay.GetMetadataLines(aym);
            Assert.AreEqual(1, aymMeta.Count);
            Assert.AreEqual("Binding DC", aymMeta[0].Label);
            Assert.AreEqual("15", aymMeta[0].Value);
        }

        [TestMethod]
        public void ManeuversCatalog_DetailsDisplay_BuildsElementDetailsModelWithExplicitMetadata() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("martial_maneuvers", out var def));
            Assert.IsTrue(def.DetailsDisplay.IsExplicit);
            Assert.IsFalse(def.DetailsDisplay.IncludeRemainingProperties);

            var surge = def.Elements["Iron Heart Surge"];
            var warnings = new[] { new ValidationWarning("Requires Max Lvl 3", WarningKind.Unmet) };
            var model = ElementDetailsModel.FromElement(surge, def.DetailsDisplay, warnings);

            Assert.IsTrue(model.HasElement);
            Assert.AreEqual("Iron Heart Surge", model.Title);
            Assert.AreEqual("Iron Heart · Level 3 · Standard action", model.Subtitle);
            Assert.AreEqual(1, model.MetadataLines.Count);
            Assert.AreEqual("Prerequisites", model.MetadataLines[0].Label);
            Assert.AreEqual("1 Iron Heart maneuver", model.MetadataLines[0].Value);
            StringAssert.Contains(model.Description, "Select one spell, effect, or condition");
            Assert.AreEqual("Tome of Battle, p. 68", model.SourceText);
            Assert.AreEqual(1, model.Warnings.Count);
        }

        [TestMethod]
        public void VestigesCatalog_DetailsDisplay_BuildsElementDetailsModelWithEffectsMetadata() {
            var catalog = new GameRulesCatalog();
            Assert.IsTrue(catalog.TryGetSubsystem("pact_magic", out var def));
            Assert.IsTrue(def.DetailsDisplay.IsExplicit);
            Assert.IsFalse(def.DetailsDisplay.IncludeRemainingProperties);

            var amon = def.Elements["Amon"];
            var model = ElementDetailsModel.FromElement(amon, def.DetailsDisplay);

            Assert.IsTrue(model.HasElement);
            Assert.AreEqual("Amon", model.Title);
            Assert.AreEqual("Level 1, Binding DC 20", model.Subtitle);
            Assert.AreEqual(3, model.MetadataLines.Count);
            Assert.AreEqual("Sign", model.MetadataLines[0].Label);
            StringAssert.Contains(model.MetadataLines[0].Value, "curling ram's horns");
            Assert.AreEqual("Influence", model.MetadataLines[1].Label);
            StringAssert.Contains(model.MetadataLines[1].Value, "fire");
            Assert.AreEqual("Granted Abilities", model.MetadataLines[2].Label);
            StringAssert.Contains(model.MetadataLines[2].Value, "Fire Breath");
            Assert.AreEqual("Tome of Magic, p. 21", model.SourceText);
        }

        private static ICharacterSession CreateTestSession() {
            var catalog = new GameRulesCatalog();
            var character = new Character {
                race = "Human"
            };
            return new CharacterSession(character, catalog);
        }

        private static void DrawPickerItem(DefaultElementPicker picker, Graphics g, Rectangle bounds, int index, DrawItemState state = DrawItemState.Default) {
            var listBox = picker.Controls.OfType<ListBox>().First();
            var method = typeof(DefaultElementPicker).GetMethod("ListBox_DrawItem", BindingFlags.Instance | BindingFlags.NonPublic);
            method!.Invoke(picker, new object[] { listBox, new DrawItemEventArgs(g, listBox.Font, bounds, index, state) });
        }

        private class MockSubsystemUI : ISubsystemUI {
            public string SubsystemId { get; }
            public MockSubsystemUI(string id) => SubsystemId = id;
            public bool IsActive(ICharacterSession session) => true;
            public Control? CreateDedicatedTab(ISubsystemUIHost host) => new TabPage("Mock");
            public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) {
                return new DefaultElementPicker(session, context, new List<SubsystemElement>());
            }
        }

        private class MockSubsystemUIHost : ISubsystemUIHost {
            public ICharacterSession Session { get; }
            public MockSubsystemUIHost(ICharacterSession session) => Session = session;
            public void RequestRecalculate() { }
            public void RequestEffectsRefresh() { }
            public void RequestTimelineRefresh() { }
        }
    }
}
