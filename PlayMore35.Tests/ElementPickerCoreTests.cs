using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class ElementPickerCoreTests {
        private sealed class TestItem {
            public SubsystemElement? Element { get; }
            public string Category { get; }
            public bool IsPinned { get; }

            public TestItem(SubsystemElement? element, string category = "", bool isPinned = false) {
                Element = element;
                Category = category;
                IsPinned = isPinned;
            }
        }

        [TestMethod]
        public void ElementPickerCore_SearchTextAndHideInvalidChoices_NormalizeAndRaiseStateChanged() {
            var core = new ElementPickerCore<TestItem>(
                items: Array.Empty<TestItem>(),
                elementSelector: i => i.Element,
                defaultHideInvalidChoices: true);

            int stateChangedCount = 0;
            core.StateChanged += (_, __) => stateChangedCount++;

            Assert.AreEqual("", core.SearchText);
            Assert.IsTrue(core.HideInvalidChoices);

            // Setting null normalizes to "" without firing StateChanged since it was already ""
            core.SearchText = null!;
            Assert.AreEqual("", core.SearchText);
            Assert.AreEqual(0, stateChangedCount);

            core.SearchText = "strike";
            Assert.AreEqual("strike", core.SearchText);
            Assert.AreEqual(1, stateChangedCount);

            // Setting identical value does not fire StateChanged
            core.SearchText = "strike";
            Assert.AreEqual(1, stateChangedCount);

            core.HideInvalidChoices = false;
            Assert.IsFalse(core.HideInvalidChoices);
            Assert.AreEqual(2, stateChangedCount);

            core.HideInvalidChoices = false;
            Assert.AreEqual(2, stateChangedCount);
        }

        [TestMethod]
        public void ElementPickerCore_RefreshWarnings_CachesWarningsPerElementUntilRefreshed() {
            var alpha = new SubsystemElement { Name = "Alpha" };
            var beta = new SubsystemElement { Name = "Beta" };
            var sentinel = new TestItem(null);
            var items = new[] { sentinel, new TestItem(alpha), new TestItem(beta) };

            int providerCalls = 0;
            bool alphaUnmet = true;
            var core = new ElementPickerCore<TestItem>(
                items: items,
                elementSelector: i => i.Element,
                warningProvider: elem => {
                    providerCalls++;
                    if (elem == alpha && alphaUnmet) {
                        return new[] { new ValidationWarning("Prereq unmet", WarningKind.Unmet) };
                    }
                    if (elem == beta) {
                        return new[] { new ValidationWarning("Item reliant", WarningKind.ItemDependent) };
                    }
                    return Array.Empty<ValidationWarning>();
                });

            // Initial RefreshWarnings called on construction: 2 non-null elements
            Assert.AreEqual(2, providerCalls);
            Assert.AreEqual(1, core.GetWarnings(alpha).Count);
            Assert.IsTrue(core.HasUnmetWarnings(alpha));
            Assert.AreEqual(1, core.GetWarnings(beta).Count);
            Assert.IsFalse(core.HasUnmetWarnings(beta));
            Assert.AreEqual(0, core.GetWarnings(null).Count);
            Assert.IsFalse(core.HasUnmetWarnings(null));

            // Subsequent reads use cache without re-invoking provider
            _ = core.GetWarnings(alpha);
            _ = core.HasUnmetWarnings(alpha);
            Assert.AreEqual(2, providerCalls);

            // RefreshWarnings updates cached warnings
            alphaUnmet = false;
            core.RefreshWarnings();
            Assert.AreEqual(4, providerCalls);
            Assert.AreEqual(0, core.GetWarnings(alpha).Count);
            Assert.IsFalse(core.HasUnmetWarnings(alpha));
        }

        [TestMethod]
        public void ElementPickerCore_FilteredItems_AppliesBypassHideInvalidFacetAndSearchPredicates() {
            var alpha = new SubsystemElement { Name = "Alpha Strike" };
            var beta = new SubsystemElement { Name = "Beta Boost" };
            var gamma = new SubsystemElement { Name = "Gamma Strike" };
            var pinned = new TestItem(beta, category: "Boost", isPinned: true);
            var items = new[] {
                new TestItem(alpha, category: "Strike"),
                pinned,
                new TestItem(gamma, category: "Strike")
            };

            string? activeCategory = null;
            var core = new ElementPickerCore<TestItem>(
                items: items,
                elementSelector: i => i.Element,
                warningProvider: elem => elem == beta || elem == gamma
                    ? new[] { new ValidationWarning("Unmet", WarningKind.Unmet) }
                    : Array.Empty<ValidationWarning>(),
                defaultHideInvalidChoices: true,
                searchPredicate: (item, query, _) =>
                    item.Element != null &&
                    item.Element.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0,
                facetPredicate: item => activeCategory == null || item.Category == activeCategory,
                bypassFilterPredicate: item => item.IsPinned);

            // HideInvalidChoices=true hides gamma, but pinned beta bypasses filter
            Assert.AreEqual(2, core.FilteredItems.Count);
            Assert.AreSame(alpha, core.FilteredItems[0].Element);
            Assert.AreSame(beta, core.FilteredItems[1].Element);

            // SearchText trims whitespace and still keeps pinned item
            core.SearchText = "  gamma  ";
            Assert.AreEqual(1, core.FilteredItems.Count);
            Assert.AreSame(beta, core.FilteredItems[0].Element);

            // Show invalid reveals gamma matching "gamma"
            core.HideInvalidChoices = false;
            Assert.AreEqual(2, core.FilteredItems.Count);
            Assert.AreSame(beta, core.FilteredItems[0].Element);
            Assert.AreSame(gamma, core.FilteredItems[1].Element);

            // Facet predicate + RefreshFilter
            core.SearchText = "";
            activeCategory = "Strike";
            core.RefreshFilter();
            Assert.AreEqual(3, core.FilteredItems.Count); // alpha, pinned beta, gamma
            Assert.IsTrue(core.Matches(items[0]));
            Assert.IsTrue(core.Matches(pinned));
            Assert.IsTrue(core.Matches(items[2]));
        }

        [TestMethod]
        public void ElementPickerCore_Delivery_RaisesElementDeliveredAndElementsDelivered() {
            var alpha = new SubsystemElement { Name = "Alpha" };
            var beta = new SubsystemElement { Name = "Beta" };
            var core = new ElementPickerCore<TestItem>(
                items: new[] { new TestItem(alpha), new TestItem(beta) },
                elementSelector: i => i.Element);

            var singleDeliveries = new List<SubsystemElement?>();
            var batchDeliveries = new List<IReadOnlyList<SubsystemElement>>();
            core.ElementDelivered += e => singleDeliveries.Add(e);
            core.ElementsDelivered += list => batchDeliveries.Add(list);

            core.DeliverSingle(alpha);
            core.DeliverSingle(null);
            core.DeliverSelection(beta, new[] { alpha, beta });

            Assert.AreEqual(3, singleDeliveries.Count);
            Assert.AreSame(alpha, singleDeliveries[0]);
            Assert.IsNull(singleDeliveries[1]);
            Assert.AreSame(beta, singleDeliveries[2]);

            Assert.AreEqual(3, batchDeliveries.Count);
            Assert.AreEqual(1, batchDeliveries[0].Count);
            Assert.AreSame(alpha, batchDeliveries[0][0]);
            Assert.AreEqual(0, batchDeliveries[1].Count);
            Assert.AreEqual(2, batchDeliveries[2].Count);
            Assert.AreSame(alpha, batchDeliveries[2][0]);
            Assert.AreSame(beta, batchDeliveries[2][1]);
        }

        [TestMethod]
        public void DefaultElementPickerViewModel_PreservesFilterSearchHideInvalidBadgeAndDelivery() {
            var session = new CharacterSession(new Character { race = "Human" }, new GameRulesCatalog());
            var strike = new SubsystemElement { Name = "Steel Wind", Type = "Strike" };
            strike.SetProperty("description", "Attack two adjacent foes.");
            var stance = new SubsystemElement { Name = "Punishing Stance", Type = "Stance" };
            stance.SetProperty("description", "Deal extra damage.");
            var unmetStrike = new SubsystemElement { Name = "Iron Heart Surge", Type = "Strike" };
            unmetStrike.SetProperty("description", "End one effect.");

            var context = new ElementPickerContext {
                ElementType = "martial_maneuvers",
                Filter = "Strike",
                WarningProvider = elem => {
                    if (elem == unmetStrike) {
                        return new[] { new ValidationWarning("Requires 1 Iron Heart maneuver", WarningKind.Unmet) };
                    }
                    if (elem == strike) {
                        return new[] { new ValidationWarning("Item-dependent", WarningKind.ItemDependent) };
                    }
                    return Array.Empty<ValidationWarning>();
                }
            };

            var vm = new DefaultElementPickerViewModel(session, context, new[] { strike, stance, unmetStrike });

            // Facet filter ("Strike") excludes Stance; (None) is always index 0; HideInvalidChoices defaults false
            Assert.AreEqual(3, vm.FilteredItems.Count);
            Assert.IsNull(vm.FilteredItems[0].Element);
            Assert.AreEqual("Steel Wind", vm.FilteredItems[1].DisplayName);
            Assert.AreEqual("🛈", vm.FilteredItems[1].BadgeText);
            Assert.AreEqual("Iron Heart Surge", vm.FilteredItems[2].DisplayName);
            Assert.AreEqual("⚠", vm.FilteredItems[2].BadgeText);

            // HideInvalidChoices hides unmetStrike
            vm.HideInvalidChoices = true;
            Assert.AreEqual(2, vm.FilteredItems.Count);
            Assert.AreEqual("Steel Wind", vm.FilteredItems[1].DisplayName);

            // Search matches warning text when HideInvalidChoices is false
            vm.HideInvalidChoices = false;
            vm.SearchText = "Iron Heart";
            Assert.AreEqual(2, vm.FilteredItems.Count);
            Assert.AreEqual("Iron Heart Surge", vm.FilteredItems[1].DisplayName);

            // Delivery on selection
            SubsystemElement? deliveredSingle = null;
            IReadOnlyList<SubsystemElement>? deliveredList = null;
            vm.ElementDelivered += e => deliveredSingle = e;
            vm.ElementsDelivered += l => deliveredList = l;

            vm.SelectedIndex = 1;
            Assert.AreSame(unmetStrike, deliveredSingle);
            Assert.IsNotNull(deliveredList);
            Assert.AreEqual(1, deliveredList!.Count);
            Assert.AreSame(unmetStrike, deliveredList[0]);

            vm.SelectedIndex = 0; // (None)
            Assert.IsNull(deliveredSingle);
            Assert.AreEqual(0, deliveredList!.Count);
        }
    }
}
