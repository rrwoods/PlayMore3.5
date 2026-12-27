using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public enum SublimeWayRecoverMode {
        None,
        BulkAll,
        Select
    }

    public sealed class SublimeWaySourceSummary {
        public string Name { get; }
        public string DisplayName { get; }
        public bool IsFeatSource => string.Equals(Name, "Feats", StringComparison.OrdinalIgnoreCase);
        public int InitiatorLevel { get; }
        public int ReadiedCount { get; }
        public int ReadiedCapacity { get; }
        public bool IsSelected { get; }

        public SublimeWaySourceSummary(
            string name,
            int initiatorLevel,
            int readiedCount,
            int readiedCapacity,
            bool isSelected,
            string? displayName = null) {
            Name = name;
            DisplayName = string.IsNullOrEmpty(displayName) ? name : displayName!;
            InitiatorLevel = initiatorLevel;
            ReadiedCount = readiedCount;
            ReadiedCapacity = readiedCapacity;
            IsSelected = isSelected;
        }
    }

    public sealed class SublimeWayManeuverEntry {
        public int SlotIndex { get; }
        public SubsystemElement Element { get; }

        public SublimeWayManeuverEntry(int slotIndex, SubsystemElement element) {
            SlotIndex = slotIndex;
            Element = element;
        }
    }

    public sealed class SublimeWayStanceEntry {
        public SubsystemSlot Slot { get; }
        public int SlotIndex { get; }
        public string Source { get; }
        public SubsystemElement Element { get; }
        public bool IsActive => string.Equals(Slot.State, "active", StringComparison.OrdinalIgnoreCase);

        public SublimeWayStanceEntry(SubsystemSlot slot, int slotIndex, string source, SubsystemElement element) {
            Slot = slot;
            SlotIndex = slotIndex;
            Source = source;
            Element = element;
        }
    }

    public sealed class SublimeWayModel {
        public const string SubsystemId = "martial_maneuvers";

        private readonly ICharacterSession _session;
        private readonly List<SublimeWaySourceSummary> _sources = new List<SublimeWaySourceSummary>();
        private readonly List<SublimeWayStanceEntry> _stances = new List<SublimeWayStanceEntry>();
        private readonly List<SublimeWayManeuverEntry> _readiedManeuvers = new List<SublimeWayManeuverEntry>();
        private readonly List<SublimeWayManeuverEntry> _knownManeuvers = new List<SublimeWayManeuverEntry>();
        private readonly List<SublimeWayManeuverEntry> _availableManeuvers = new List<SublimeWayManeuverEntry>();
        private readonly List<SublimeWayManeuverEntry> _withheldManeuvers = new List<SublimeWayManeuverEntry>();
        private readonly List<SublimeWayManeuverEntry> _expendedManeuvers = new List<SublimeWayManeuverEntry>();

        private string _selectedSource = "";

        public IReadOnlyList<SublimeWaySourceSummary> Sources => _sources;
        public string SelectedSource => _selectedSource;
        public IReadOnlyList<SublimeWayStanceEntry> Stances => _stances;
        public int ActiveStanceCount { get; private set; }
        public int MaxActiveStances { get; private set; } = 1;
        public bool IsStancesOverCapacity => ActiveStanceCount > MaxActiveStances;
        public bool IsInCombat => _session.Timeline.Combat;
        public int ReadiedCapacity { get; private set; }
        public bool IsReadiedOverCapacity => !IsInCombat && _readiedManeuvers.Count > ReadiedCapacity;
        public IReadOnlyList<SublimeWayManeuverEntry> ReadiedManeuvers => _readiedManeuvers;
        public IReadOnlyList<SublimeWayManeuverEntry> KnownManeuvers => _knownManeuvers;
        public IReadOnlyList<SublimeWayManeuverEntry> AvailableManeuvers => _availableManeuvers;
        public IReadOnlyList<SublimeWayManeuverEntry> WithheldManeuvers => _withheldManeuvers;
        public IReadOnlyList<SublimeWayManeuverEntry> ExpendedManeuvers => _expendedManeuvers;
        public bool HasWithheldLane { get; private set; }
        public string? ActiveRoundGrantVerb { get; private set; }
        public bool CanGrantNext => IsInCombat && HasWithheldLane && !string.IsNullOrEmpty(ActiveRoundGrantVerb);
        public SublimeWayRecoverMode RecoverMode { get; private set; }
        public bool CanRecoverAll => IsInCombat && RecoverMode == SublimeWayRecoverMode.BulkAll && _expendedManeuvers.Count > 0;
        public ElementDetailsDisplayDefinition? DetailsDisplay { get; private set; }

        public SublimeWayModel(ICharacterSession session) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            Refresh();
        }

        public void SelectSource(string source) {
            if (string.IsNullOrEmpty(source)) return;
            _selectedSource = source;
            Refresh();
        }

        public void GrantNext() {
            if (!CanGrantNext || string.IsNullOrEmpty(_selectedSource)) return;
            ExecuteSourceVerb(ActiveRoundGrantVerb!, $"Grant Next ({_selectedSource})");
        }

        public void RecoverAll() {
            if (!CanRecoverAll || string.IsNullOrEmpty(_selectedSource)) return;
            ExecuteSourceVerb("recover", $"Recover All ({_selectedSource})");
        }

        public bool CanPayActionCost(SubsystemElement element) {
            if (element == null) return true;
            string? actionType = element.GetProperty<string>("actionType", "");
            return _session.CanPayActionCost(actionType);
        }

        public void ExecuteManeuverVerb(SublimeWayManeuverEntry entry, string verb) {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (string.IsNullOrEmpty(verb) || string.IsNullOrEmpty(_selectedSource)) return;

            string? actionType = string.Equals(verb, "expend", StringComparison.OrdinalIgnoreCase)
                ? entry.Element.GetProperty<string>("actionType", "")
                : null;

            _session.PerformAction(new SheetAction {
                Name = $"{verb} {entry.Element.Name}",
                Subsystem = SubsystemId,
                SlotGroup = "maneuvers",
                SlotIndex = entry.SlotIndex,
                Source = _selectedSource,
                Verb = verb,
                ActionType = string.IsNullOrWhiteSpace(actionType) ? null : actionType
            });
            Refresh();
        }

        private void ExecuteSourceVerb(string verb, string actionName) {
            _session.PerformAction(new SheetAction {
                Name = actionName,
                Subsystem = SubsystemId,
                SlotGroup = "maneuvers",
                Source = _selectedSource,
                Verb = verb
            });
            Refresh();
        }

        public void ToggleStance(SublimeWayStanceEntry entry) {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            string verb = entry.IsActive ? "exit_stance" : "adopt_stance";
            _session.PerformAction(new SheetAction {
                Name = $"{(entry.IsActive ? "Exit" : "Adopt")} {entry.Element.Name}",
                Subsystem = SubsystemId,
                SlotGroup = "stances",
                SlotIndex = entry.SlotIndex,
                Source = entry.Source,
                Verb = verb
            });
            Refresh();
        }

        public void Refresh() {
            var engine = _session.GetSubsystem(SubsystemId);
            DetailsDisplay = engine?.Definition?.DetailsDisplay;
            RefreshStances(engine);
            RefreshSources(engine);
            RefreshManeuverLanes(engine);
        }

        private void RefreshStances(SubsystemEngine? engine) {
            _stances.Clear();
            ActiveStanceCount = 0;
            MaxActiveStances = Math.Max(1, _session.GetStatistic("active stances")?.Value ?? 1);

            if (engine == null) {
                return;
            }

            foreach (var src in _session.GetSubsystemActiveSources(SubsystemId)) {
                var slots = _session.GetSubsystemSlots(SubsystemId, "stances", src);
                for (int i = 0; i < slots.Count; i++) {
                    var slot = slots[i];
                    if (string.IsNullOrEmpty(slot.Element)) continue;
                    var elem = engine.GetElement(slot.Element!);
                    if (elem == null) continue;
                    var entry = new SublimeWayStanceEntry(slot, i, src, elem);
                    _stances.Add(entry);
                    if (entry.IsActive) {
                        ActiveStanceCount++;
                    }
                }
            }
        }

        private void RefreshSources(SubsystemEngine? engine) {
            _sources.Clear();
            if (engine == null) {
                _selectedSource = "";
                return;
            }

            var activeSources = _session.GetSubsystemActiveSources(SubsystemId);
            if (activeSources.Count == 0) {
                _selectedSource = "";
                return;
            }

            if (string.IsNullOrEmpty(_selectedSource) ||
                !activeSources.Any(s => string.Equals(s, _selectedSource, StringComparison.OrdinalIgnoreCase))) {
                _selectedSource = activeSources[0];
            }

            foreach (var src in activeSources) {
                string key = src.ToLowerInvariant();
                int il = _session.GetStatistic($"initiator level:{key}")?.Value ?? 0;
                int readiedCapacity = _session.GetStatistic($"maneuvers readied:{key}")?.Value ?? 0;
                var slots = _session.GetSubsystemSlots(SubsystemId, "maneuvers", src);
                int readiedCount = slots.Count(s =>
                    !string.IsNullOrEmpty(s.Element) &&
                    !string.Equals(s.State, "unreadied", StringComparison.OrdinalIgnoreCase));
                bool isSelected = string.Equals(src, _selectedSource, StringComparison.OrdinalIgnoreCase);
                string? displayName = null;
                engine.Definition?.SourceDisplayNames.TryGetValue(src, out displayName);
                _sources.Add(new SublimeWaySourceSummary(src, il, readiedCount, readiedCapacity, isSelected, displayName));
            }
        }

        private void RefreshManeuverLanes(SubsystemEngine? engine) {
            _readiedManeuvers.Clear();
            _knownManeuvers.Clear();
            _availableManeuvers.Clear();
            _withheldManeuvers.Clear();
            _expendedManeuvers.Clear();
            ReadiedCapacity = 0;
            HasWithheldLane = false;
            ActiveRoundGrantVerb = null;
            RecoverMode = SublimeWayRecoverMode.None;

            if (engine == null || string.IsNullOrEmpty(_selectedSource)) {
                return;
            }

            var slots = _session.GetSubsystemSlots(SubsystemId, "maneuvers", _selectedSource);
            if (!IsInCombat) {
                ReadiedCapacity = _session.GetStatistic($"maneuvers readied:{_selectedSource.ToLowerInvariant()}")?.Value ?? 0;
                for (int i = 0; i < slots.Count; i++) {
                    var slot = slots[i];
                    if (string.IsNullOrEmpty(slot.Element)) continue;
                    var elem = engine.GetElement(slot.Element!);
                    if (elem == null) continue;

                    var entry = new SublimeWayManeuverEntry(i, elem);
                    if (string.Equals(slot.State, "unreadied", StringComparison.OrdinalIgnoreCase)) {
                        _knownManeuvers.Add(entry);
                    } else {
                        _readiedManeuvers.Add(entry);
                    }
                }
                return;
            }

            var feature = engine.GetSourceFeature(_selectedSource, _session.Catalog);
            HasWithheldLane = HasWithheldDeckBehavior(feature, slots);
            ActiveRoundGrantVerb = engine.ResolveLifecycleVerb("on_combat_round", _selectedSource, _session.Catalog);
            RecoverMode = ResolveRecoverMode(engine.GetVerbSelector("recover", "maneuvers", _selectedSource, _session.Catalog));

            for (int i = 0; i < slots.Count; i++) {
                var slot = slots[i];
                if (string.IsNullOrEmpty(slot.Element)) continue;
                var elem = engine.GetElement(slot.Element!);
                if (elem == null) continue;

                var entry = new SublimeWayManeuverEntry(i, elem);
                if (string.Equals(slot.State, "available", StringComparison.OrdinalIgnoreCase)) {
                    _availableManeuvers.Add(entry);
                } else if (string.Equals(slot.State, "withheld", StringComparison.OrdinalIgnoreCase)) {
                    _withheldManeuvers.Add(entry);
                } else if (string.Equals(slot.State, "expended", StringComparison.OrdinalIgnoreCase)) {
                    _expendedManeuvers.Add(entry);
                }
            }
        }

        private static bool HasWithheldDeckBehavior(SubsystemFeature? feature, IReadOnlyList<SubsystemSlot> slots) {
            if (slots.Any(s => string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase))) {
                return true;
            }
            if (feature == null) return false;
            if (feature.Lifecycle.ContainsKey("on_combat_round")) return true;
            return feature.Verbs.Values
                .SelectMany(steps => steps)
                .Any(step => string.Equals(step.ToState, "withheld", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(step.FromState, "withheld", StringComparison.OrdinalIgnoreCase));
        }

        private static SublimeWayRecoverMode ResolveRecoverMode(string? recoverSelector) {
            if (string.Equals(recoverSelector, "all", StringComparison.OrdinalIgnoreCase)) {
                return SublimeWayRecoverMode.BulkAll;
            }
            if (string.Equals(recoverSelector, "select", StringComparison.OrdinalIgnoreCase)) {
                return SublimeWayRecoverMode.Select;
            }
            return SublimeWayRecoverMode.None;
        }
    }
}
