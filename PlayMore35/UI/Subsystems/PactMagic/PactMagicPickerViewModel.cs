using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.PactMagic {
    public class PactMagicPickerViewModel {
        private readonly ICharacterSession _session;
        private readonly ElementPickerContext _context;
        private readonly List<SubsystemElement> _allVestiges;
        private readonly List<VestigeCardViewModel> _cards = new List<VestigeCardViewModel>();
        private readonly ElementPickerCore<VestigeCardViewModel> _core;

        private int _selectedLevelFilterIndex = 0;
        private VestigeCardViewModel? _selectedCard;
        private int _capacity = 1;

        public event Action<SubsystemElement?>? ElementDelivered;
        public event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered;
        public event Action<SubsystemElement, string>? VestigeBindRequested;
        public event Action<SubsystemElement>? VestigeUnbindRequested;
        public event Action<SubsystemElement?>? VestigeSelected;
        public event EventHandler? StateChanged;

        public ICharacterSession Session => _session;
        public ElementPickerContext Context => _context;
        public IReadOnlyList<VestigeCardViewModel> Cards => _cards;
        public VestigeCardViewModel? SelectedCard => _selectedCard;
        public int Capacity => _capacity;

        public PactMagicPickerViewModel(ICharacterSession session, ElementPickerContext context, IEnumerable<SubsystemElement>? vestiges = null) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _context = context ?? throw new ArgumentNullException(nameof(context));

            if (vestiges != null) {
                _allVestiges = vestiges.OrderBy(v => v.Name).ToList();
            } else if (session.Catalog != null && session.Catalog.TryGetSubsystem("pact_magic", out var pactDef)) {
                _allVestiges = pactDef.Elements.Values.OrderBy(v => v.Name).ToList();
            } else {
                _allVestiges = new List<SubsystemElement>();
            }

            PopulateCards();

            _core = new ElementPickerCore<VestigeCardViewModel>(
                items: _cards,
                elementSelector: c => c.Vestige,
                warningProvider: context.WarningProvider,
                defaultHideInvalidChoices: true,
                searchPredicate: (card, query, _) => MatchesVestigeSearch(card.Vestige, query),
                facetPredicate: card =>
                    _selectedLevelFilterIndex <= 0 ||
                    card.Vestige.GetProperty<int>("level") == _selectedLevelFilterIndex,
                bypassFilterPredicate: card => card.IsBound && _context.AcquisitionLevel <= 0);

            _core.ElementDelivered += e => ElementDelivered?.Invoke(e);
            _core.ElementsDelivered += list => ElementsDelivered?.Invoke(list);
            _core.StateChanged += (_, __) => {
                SyncCardVisibility();
                OnStateChanged();
            };

            RefreshMaxVestigeLevel();
            RefreshBindingState();
        }

        public string SearchText {
            get => _core.SearchText;
            set => _core.SearchText = value;
        }

        public bool HideUnavailable {
            get => _core.HideInvalidChoices;
            set => _core.HideInvalidChoices = value;
        }

        public int SelectedLevelFilterIndex {
            get => _selectedLevelFilterIndex;
            set {
                if (_selectedLevelFilterIndex != value) {
                    _selectedLevelFilterIndex = value;
                    _core.RefreshFilter();
                }
            }
        }

        public IReadOnlyList<VestigeCardViewModel> PinnedCards =>
            _cards.Where(c => c.IsBound && _context.AcquisitionLevel <= 0).ToList();

        public bool IsPinnedContainerVisible => PinnedCards.Count > 0;

        public int VisibleCardsCount =>
            _cards.Count(c => c.IsVisible && !c.IsBound);

        private void PopulateCards() {
            _cards.Clear();
            bool isProgression = _context.AcquisitionLevel > 0;

            foreach (var elem in _allVestiges) {
                var card = new VestigeCardViewModel(elem) {
                    IsProgressionMode = isProgression
                };

                card.BindRequested += (c, pactState) => RequestBind(c, pactState);
                card.UnbindRequested += c => RequestUnbind(c);
                card.Selected += c => SelectCard(c);

                _cards.Add(card);
            }
        }

        public void RefreshMaxVestigeLevel() {
            var engine = _session.GetSubsystem("pact_magic");
            var group = engine?.GetSlotGroup("vestiges");
            _capacity = group?.Capacity ?? _session.GetStatistic("number of vestiges")?.Value ?? 0;

            _core.RefreshWarnings();
            foreach (var card in _cards) {
                card.Warnings = _core.GetWarnings(card.Vestige);
            }
            _core.RefreshFilter();
        }

        public void RefreshBindingState() {
            bool isProgression = _context.AcquisitionLevel > 0;

            if (isProgression) {
                foreach (var card in _cards) {
                    card.IsProgressionMode = true;
                    card.IsBound = false;
                    card.PactState = null;
                    card.IsAtMaxCapacity = false;
                }
            } else {
                var engine = _session.GetSubsystem("pact_magic");
                var slots = engine?.GetSlots("vestiges") ?? Array.Empty<SubsystemSlot>();

                int boundCount = slots.Count(s => !string.IsNullOrEmpty(s.Element) && s.State != "empty");
                bool atMaxCapacity = boundCount >= _capacity;

                foreach (var card in _cards) {
                    card.IsProgressionMode = false;
                    var boundSlot = slots.FirstOrDefault(s => string.Equals(s.Element, card.Vestige.Name, StringComparison.OrdinalIgnoreCase) && s.State != "empty");
                    bool isBound = (boundSlot != null);

                    card.IsBound = isBound;
                    card.PactState = boundSlot?.State;
                    card.IsAtMaxCapacity = atMaxCapacity;
                }
            }

            _core.RefreshFilter();
        }

        public void SelectCard(VestigeCardViewModel? card) {
            foreach (var c in _cards) {
                c.IsSelected = (c == card);
            }
            _selectedCard = card;

            _core.DeliverSingle(card?.Vestige);
            VestigeSelected?.Invoke(card?.Vestige);
            OnStateChanged();
        }

        public void SelectVestige(string name) {
            var card = _cards.FirstOrDefault(c => string.Equals(c.Vestige.Name, name, StringComparison.OrdinalIgnoreCase));
            if (card != null) {
                SelectCard(card);
            }
        }

        public VestigeCardViewModel? FindCard(string name) =>
            _cards.FirstOrDefault(c => string.Equals(c.Vestige.Name, name, StringComparison.OrdinalIgnoreCase));

        public void RequestBind(VestigeCardViewModel card, string pactState) {
            VestigeBindRequested?.Invoke(card.Vestige, pactState);
        }

        public void RequestUnbind(VestigeCardViewModel card) {
            VestigeUnbindRequested?.Invoke(card.Vestige);
        }

        private void SyncCardVisibility() {
            var visible = new HashSet<VestigeCardViewModel>(_core.FilteredItems);
            foreach (var card in _cards) {
                card.IsVisible = visible.Contains(card);
            }
        }

        private static bool MatchesVestigeSearch(SubsystemElement vestige, string query) {
            string q = query.ToLowerInvariant();
            bool nameMatch = vestige.Name.ToLowerInvariant().Contains(q);
            bool abilityMatch = vestige.GetEffects("abilities").Any(a =>
                a.Name.ToLowerInvariant().Contains(q) ||
                a.Text.Any(t => t.Description != null && t.Description.ToLowerInvariant().Contains(q)));
            string signText = vestige.GetProperty<string>("sign");
            bool signMatch = signText.ToLowerInvariant().Contains(q);
            var influenceTexts = vestige.GetEffects("influence").SelectMany(eff => eff.Text).Select(t => t.Description ?? "");
            bool influenceMatch = influenceTexts.Any(t => t.ToLowerInvariant().Contains(q));
            return nameMatch || abilityMatch || signMatch || influenceMatch;
        }

        protected virtual void OnStateChanged() {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
