using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Prerequisites;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Global {
    public class CharacterSession : ICharacterSession {
        private readonly PhysicalState physical;
        private Character character => physical.Character;
        private readonly IReadOnlyCharacter readOnlyCharacter;
        private readonly IRulesCatalog catalog;
        private readonly InventoryLoadout loadout = new InventoryLoadout();
        private DynamicState dynamicState;
        private readonly Dictionary<string, SubsystemEngine> _subsystems = new Dictionary<string, SubsystemEngine>(StringComparer.OrdinalIgnoreCase);

        private Dictionary<ProgressionSlotKey, FeatAssignment> rememberedFeats => physical.RememberedFeats;
        private Dictionary<ProgressionSlotKey, Dictionary<string, ClassFeatureAssignment>> rememberedClassFeatureChoices => physical.RememberedClassFeatureChoices;
        private readonly ConcurrentDictionary<(int level, bool includeEquipped, bool includeFeats), ICharacterSession> _levelSessionCache =
            new ConcurrentDictionary<(int level, bool includeEquipped, bool includeFeats), ICharacterSession>();
        private int _batchDepth;
        private bool _batchDirty;
        private bool _batchReconcileSlots;
        private bool _deferRecalculation;
        private bool _recalculationPending;
        private ResolvedClassProgression _classProgression;

        public bool DeferRecalculation {
            get => _deferRecalculation;
            set {
                _deferRecalculation = value;
                if (!value) {
                    FlushRecalculation();
                }
            }
        }

        public void FlushRecalculation() {
            if (_batchDepth > 0 || !_recalculationPending) {
                return;
            }
            _recalculationPending = false;
            Recalculate();
        }

        internal PhysicalState Physical => physical;
        internal DynamicState Dynamic => dynamicState;

        private sealed class BatchScope : IDisposable {
            private readonly CharacterSession _session;
            private bool _disposed;

            public BatchScope(CharacterSession session) {
                _session = session;
            }

            public void Dispose() {
                if (_disposed) return;
                _disposed = true;
                _session.EndBatch();
            }
        }

        public IReadOnlyCharacter Character => readOnlyCharacter;
        public Timeline Timeline => character.Timeline;
        public IRulesCatalog Catalog => catalog;
        public ResolvedClassProgression ClassProgression => _classProgression;
        public ChoiceBindingIndex ChoiceBindings => dynamicState.ChoiceBindings;
        public IEnumerable<SubsystemEngine> Subsystems => _subsystems.Values;

        public SubsystemEngine? GetSubsystem(string? id) {
            if (string.IsNullOrEmpty(id)) return null;
            return _subsystems.TryGetValue(id!, out var engine) ? engine : null;
        }

        public string CreatureType => dynamicState.Effects.CreatureType;
        public IReadOnlyList<string> SubTypes => dynamicState.Effects.SubTypes.AsReadOnly();
        public decimal TotalWeight => dynamicState.TotalWeight;
        public decimal EquippedWeight => dynamicState.EquippedWeight;

        public CarryingCapacityStatus GetCarryingCapacityStatus() => dynamicState.CarryingCapacity;

        internal SubsystemEnvironment CurrentEnvironment =>
            new SubsystemEnvironment(dynamicState.Effects, dynamicState.EquippedItems, character, catalog, GetGrantMinimumPrerequisite, this, dynamicState.ChoiceBindings);

        private SubsystemState? TryGetSubsystemState(string? id) {
            if (string.IsNullOrEmpty(id)) return null;
            return character.Subsystems.TryGetValue(id!, out var state) ? state : null;
        }

        private SubsystemState GetOrCreateSubsystemState(string id) {
            if (!character.Subsystems.TryGetValue(id, out var state) || state == null) {
                state = new SubsystemState();
                character.Subsystems[id] = state;
            }
            return state;
        }

        public int GetGrantMinimumPrerequisite(ProgressionSlotKey? grantSlot) =>
            DynamicState.GetGrantMinimumPrerequisite(character, catalog, grantSlot);

        public CharacterSession(Character character, IRulesCatalog catalog) {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (character == null) throw new ArgumentNullException(nameof(character));
            this.physical = new PhysicalState(character);
            this.readOnlyCharacter = new ReadOnlyCharacter(this.character);

            this.dynamicState = DynamicState.Derive(this.physical, this.catalog);
            this._classProgression = this.dynamicState.ClassProgression;

            if (this.catalog.Subsystems != null) {
                foreach (var subDef in this.catalog.Subsystems.Values) {
                    var engine = new SubsystemEngine(subDef);
                    _subsystems[subDef.Id] = engine;
                }
            }

            SyncCollectionInvariants();

            Recalculate();
        }

        private void SyncCollectionInvariants() {
            int levelCount = character.classLevels.Count;

            while (character.rolledHitDice.Count < levelCount) {
                character.rolledHitDice.Add(0);
            }
            if (character.rolledHitDice.Count > levelCount) {
                character.rolledHitDice.RemoveRange(levelCount, character.rolledHitDice.Count - levelCount);
            }

            foreach (var skill in character.skillRanks.Values) {
                while (skill.Count < levelCount) {
                    skill.Add(0);
                }
                if (skill.Count > levelCount) {
                    skill.RemoveRange(levelCount, skill.Count - levelCount);
                }
            }

            int bonusLanguageCount = GetBonusLanguageCount();
            while (character.bonusLanguages.Count < bonusLanguageCount) {
                character.bonusLanguages.Add("");
            }
            if (character.bonusLanguages.Count > bonusLanguageCount) {
                character.bonusLanguages.RemoveRange(bonusLanguageCount, character.bonusLanguages.Count - bonusLanguageCount);
            }

            if (character.classVariants.Count > 0) {
                var presentClasses = new HashSet<string>(
                    character.classLevels.Where(c => !string.IsNullOrWhiteSpace(c)),
                    StringComparer.OrdinalIgnoreCase);
                var staleKeys = character.classVariants.Keys
                    .Where(k => !presentClasses.Contains(k))
                    .ToList();
                foreach (var key in staleKeys) {
                    character.classVariants.Remove(key);
                }
            }
        }

        private void InvalidateLevelSnapshots() {
            _levelSessionCache.Clear();
        }

        public IDisposable BeginBatch() {
            _batchDepth++;
            return new BatchScope(this);
        }

        private void EndBatch() {
            if (_batchDepth <= 0) return;
            _batchDepth--;
            if (_batchDepth == 0 && _batchDirty) {
                bool reconcileSlots = _batchReconcileSlots;
                _batchDirty = false;
                _batchReconcileSlots = false;
                CommitMutationCore(reconcileSlots);
            }
        }

        private void CommitMutation(bool reconcileSlots = false) {
            SyncCollectionInvariants();
            PruneInvalidatedClassModifications();
            ReconcileClassFeatureChoices();
            if (_batchDepth > 0) {
                _batchDirty = true;
                if (reconcileSlots) {
                    _batchReconcileSlots = true;
                }
                return;
            }
            CommitMutationCore(reconcileSlots);
        }

        private void CommitMutationCore(bool reconcileSlots = false) {
            InvalidateLevelSnapshots();
            if (_deferRecalculation) {
                _recalculationPending = true;
                if (reconcileSlots) {
                    ReconcileSlotsLightweight();
                }
                return;
            }
            Recalculate();
        }

        private void ReconcileSlotsLightweight() {
            ReconcileFeats();
            if (catalog.Subsystems != null) {
                DynamicState.ReconcileSubsystems(character, CurrentEnvironment);
            }
        }

        public void SetIdentity(string name, string alignment, string gender, string race) {
            string previousRace = character.race ?? "";
            character.name = name ?? "";
            character.alignment = alignment ?? "";
            character.gender = gender ?? "";
            character.race = race ?? "";
            bool raceChanged = !string.Equals(previousRace, character.race, StringComparison.OrdinalIgnoreCase);
            CommitMutation(reconcileSlots: raceChanged);
        }

        public void SetAssignedAbilityScore(string ability, int score) {
            if (string.IsNullOrWhiteSpace(ability)) throw new ArgumentException("Ability name cannot be null or empty.", nameof(ability));
            character.assignedAbilityScores[ability] = score;
            CommitMutation();
        }

        public void SetBonusLanguage(int index, string language) {
            if (index < 0 || index >= character.bonusLanguages.Count) {
                throw new ArgumentOutOfRangeException(nameof(index), $"Bonus language index {index} is out of range.");
            }
            character.bonusLanguages[index] = language ?? "";
            CommitMutation();
        }

        public void SetClassLevel(int levelIndex, string className) {
            if (levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            character.classLevels[levelIndex] = className ?? "";
            CommitMutation(reconcileSlots: true);
        }

        public void SetClassVariant(string baseClassName, string? variantId) {
            if (string.IsNullOrWhiteSpace(baseClassName)) {
                throw new ArgumentException("Base class name cannot be null or empty.", nameof(baseClassName));
            }
            string canonicalBase = catalog.TryGetClass(baseClassName, out var cls) && !string.IsNullOrWhiteSpace(cls.Name)
                ? cls.Name
                : baseClassName;

            if (string.IsNullOrWhiteSpace(variantId)) {
                var keysToRemove = character.classVariants.Keys
                    .Where(k => string.Equals(k, canonicalBase, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var key in keysToRemove) {
                    character.classVariants.Remove(key);
                }
                CommitMutation(reconcileSlots: true);
                return;
            }

            if (!catalog.TryGetClassVariant(variantId!, out var variant)) {
                throw new ArgumentException($"Class variant '{variantId}' was not found in the rules catalog.", nameof(variantId));
            }
            if (!string.Equals(variant.BaseClass, canonicalBase, StringComparison.OrdinalIgnoreCase)) {
                throw new ArgumentException(
                    $"Class variant '{variant.Id}' targets '{variant.BaseClass}', not '{canonicalBase}'.",
                    nameof(variantId));
            }

            character.classVariants[canonicalBase] = variant.Id;
            CommitMutation(reconcileSlots: true);
        }

        public void SetSubstitutionLevel(ProgressionSlotKey slot, string? substitutionLevelId) {
            if (slot == null) {
                throw new ArgumentNullException(nameof(slot));
            }
            if (slot.Kind != SlotKind.Class || string.IsNullOrWhiteSpace(slot.Source) || slot.Level < 1) {
                throw new ArgumentException($"Substitution level slot must be a valid Class slot (got '{slot}').", nameof(slot));
            }

            string canonicalBase = catalog.TryGetClass(slot.Source, out var cls) && !string.IsNullOrWhiteSpace(cls.Name)
                ? cls.Name
                : slot.Source;
            var canonicalSlot = ProgressionSlotKey.Class(canonicalBase, slot.Level);

            if (string.IsNullOrWhiteSpace(substitutionLevelId)) {
                character.substitutionLevels.Remove(canonicalSlot);
                CommitMutation(reconcileSlots: true);
                return;
            }

            if (!catalog.TryGetSubstitutionLevel(substitutionLevelId!, out var subSet)) {
                throw new ArgumentException($"Substitution level '{substitutionLevelId}' was not found in the rules catalog.", nameof(substitutionLevelId));
            }
            if (!string.Equals(subSet.BaseClass, canonicalBase, StringComparison.OrdinalIgnoreCase)) {
                throw new ArgumentException(
                    $"Substitution level '{subSet.Id}' targets '{subSet.BaseClass}', not '{canonicalBase}'.",
                    nameof(substitutionLevelId));
            }
            if (!subSet.TryGetLevel(slot.Level, out _)) {
                throw new ArgumentException(
                    $"Substitution level '{subSet.Id}' does not define an override for {canonicalBase} level {slot.Level}.",
                    nameof(substitutionLevelId));
            }

            character.substitutionLevels[canonicalSlot] = subSet.Id;
            CommitMutation(reconcileSlots: true);
        }

        public void AddFeatureModification(ProgressionSlotKey slot, string modificationId) {
            if (slot == null) {
                throw new ArgumentNullException(nameof(slot));
            }
            if (slot.Kind != SlotKind.Class || string.IsNullOrWhiteSpace(slot.Source) || slot.Level < 1) {
                throw new ArgumentException($"Feature modification slot must be a valid Class slot (got '{slot}').", nameof(slot));
            }
            if (string.IsNullOrWhiteSpace(modificationId)) {
                throw new ArgumentException("Feature modification ID cannot be null or empty.", nameof(modificationId));
            }

            string canonicalBase = catalog.TryGetClass(slot.Source, out var cls) && !string.IsNullOrWhiteSpace(cls.Name)
                ? cls.Name
                : slot.Source;
            var canonicalSlot = ProgressionSlotKey.Class(canonicalBase, slot.Level);

            if (!catalog.TryGetFeatureModification(modificationId, out var mod)) {
                throw new ArgumentException($"Feature modification '{modificationId}' was not found in the rules catalog.", nameof(modificationId));
            }
            if (!mod.MatchesClassAndLevel(canonicalBase, canonicalSlot.Level)) {
                throw new InvalidOperationException(
                    $"Feature modification '{mod.Name}' is not eligible for {canonicalBase} {canonicalSlot.Level}.");
            }

            bool alreadyApplied = character.featureModifications.Any(fm =>
                fm.Slot.Equals(canonicalSlot) &&
                string.Equals(fm.ModificationId, mod.Id, StringComparison.OrdinalIgnoreCase));
            if (alreadyApplied) {
                return;
            }

            // Hard-block missing trade targets: verify the modification resolves cleanly without invalidation
            var candidateAssignment = new FeatureModificationAssignment(canonicalSlot, mod.Id);
            character.featureModifications.Add(candidateAssignment);
            var probe = ClassModificationResolver.Resolve(character, catalog);
            var invalid = probe.InvalidatedEntries.FirstOrDefault(e =>
                e.Kind == InvalidatedModificationKind.FeatureModification &&
                e.Slot.Equals(canonicalSlot) &&
                string.Equals(e.ModificationId, mod.Id, StringComparison.OrdinalIgnoreCase))
                ?? probe.InvalidatedEntries.FirstOrDefault(e =>
                    e.Kind == InvalidatedModificationKind.FeatureModification);
            if (invalid != null) {
                character.featureModifications.Remove(candidateAssignment);
                throw new InvalidOperationException(invalid.Reason);
            }

            CommitMutation(reconcileSlots: true);
        }

        public void RemoveFeatureModification(ProgressionSlotKey slot, string modificationId) {
            if (slot == null) {
                throw new ArgumentNullException(nameof(slot));
            }
            if (string.IsNullOrWhiteSpace(modificationId)) {
                return;
            }

            string canonicalBase = catalog.TryGetClass(slot.Source, out var cls) && !string.IsNullOrWhiteSpace(cls.Name)
                ? cls.Name
                : slot.Source;
            var canonicalSlot = ProgressionSlotKey.Class(canonicalBase, slot.Level);

            int removed = character.featureModifications.RemoveAll(fm =>
                fm.Slot.Equals(canonicalSlot) &&
                string.Equals(fm.ModificationId, modificationId, StringComparison.OrdinalIgnoreCase));
            if (removed > 0) {
                CommitMutation(reconcileSlots: true);
            }
        }

        private void PruneInvalidatedClassModifications() {
            const int maxPasses = 10;
            for (int pass = 0; pass < maxPasses; pass++) {
                if (character.substitutionLevels.Count == 0 && character.featureModifications.Count == 0) {
                    return;
                }
                var resolved = ClassModificationResolver.Resolve(character, catalog);
            _classProgression = resolved;
                if (resolved.InvalidatedEntries.Count == 0) {
                    return;
                }
                bool removedAny = false;
                foreach (var invalid in resolved.InvalidatedEntries) {
                    if (invalid.Kind == InvalidatedModificationKind.SubstitutionLevel) {
                        if (character.substitutionLevels.Remove(invalid.Slot)) {
                            removedAny = true;
                        }
                    } else if (invalid.Kind == InvalidatedModificationKind.FeatureModification) {
                        int removed = character.featureModifications.RemoveAll(fm =>
                            fm.Slot.Equals(invalid.Slot) &&
                            string.Equals(fm.ModificationId, invalid.ModificationId, StringComparison.OrdinalIgnoreCase));
                        if (removed > 0) {
                            removedAny = true;
                        }
                    }
                }
                if (!removedAny) {
                    return;
                }
            }
        }

        public LevelModificationOptions GetLevelModificationOptions(int levelIndex) {
            return ClassModificationResolver.GetLevelOptions(
                character,
                catalog,
                _classProgression,
                levelIndex);
        }

        public void SetAbilityIncrement(int level, string ability) {
            if (level < 1 || level > character.classLevels.Count || !IsAbilityIncrementLevel(level)) {
                throw new ArgumentOutOfRangeException(nameof(level), $"Level {level} is not an eligible ability increment level.");
            }
            if (string.IsNullOrWhiteSpace(ability)) {
                character.abilityScoreIncrements.Remove(level);
            } else {
                character.abilityScoreIncrements[level] = ability;
            }
            CommitMutation();
        }

        public void SetRolledHp(int levelIndex, int roll) {
            if (levelIndex < 0 || levelIndex >= character.rolledHitDice.Count) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            if (roll < 0) {
                throw new ArgumentOutOfRangeException(nameof(roll), "Rolled HP cannot be negative.");
            }
            character.rolledHitDice[levelIndex] = roll;
            CommitMutation();
        }

        public void SetSkillRanks(string skill, int levelIndex, int ranks) {
            if (string.IsNullOrWhiteSpace(skill)) {
                throw new ArgumentException("Skill name cannot be null or empty.", nameof(skill));
            }
            if (levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            if (ranks < 0) {
                throw new ArgumentOutOfRangeException(nameof(ranks), "Skill ranks cannot be negative.");
            }
            if (!character.skillRanks.TryGetValue(skill, out var list)) {
                list = Enumerable.Repeat(0, character.classLevels.Count).ToList();
                character.skillRanks[skill] = list;
            }
            list[levelIndex] = ranks;
            CommitMutation();
        }

        public void AddXpSession(XpSessionEntry entry) {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            character.sessions.Add(entry);
            CommitMutation();
        }

        public void RemoveXpSession(XpSessionEntry entry) {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (character.sessions.Remove(entry)) {
                CommitMutation();
            }
        }

        public void AddGpTransaction(GpTransaction transaction) {
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));
            character.transactions.Add(transaction);
            CommitMutation();
        }

        public void RemoveGpTransaction(GpTransaction transaction) {
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));
            if (character.transactions.Remove(transaction)) {
                CommitMutation();
            }
        }

        public void RenameInventoryLocation(string oldName, string newName) {
            if (string.IsNullOrWhiteSpace(oldName)) throw new ArgumentException("Old location name cannot be null or empty.", nameof(oldName));
            if (string.IsNullOrWhiteSpace(newName)) throw new ArgumentException("New location name cannot be null or empty.", nameof(newName));
            if (string.Equals(oldName, newName, StringComparison.Ordinal)) return;
            if (!character.inventory.TryGetValue(oldName, out var location)) {
                throw new KeyNotFoundException($"Inventory location '{oldName}' does not exist.");
            }
            if (character.inventory.ContainsKey(newName)) {
                throw new InvalidOperationException($"Inventory location '{newName}' already exists.");
            }
            character.inventory.Remove(oldName);
            character.inventory[newName] = location;
            CommitMutation();
        }

        public decimal WeightAtLocation(string location) {
            if (!character.inventory.ContainsKey(location)) {
                return 0;
            }
            return DynamicState.WeightAtLocation(character.inventory[location], catalog);
        }

        public virtual void Recalculate() {
            _recalculationPending = false;
            _classProgression = ClassModificationResolver.Resolve(character, catalog);
            ReconcileFeats();
            dynamicState = DynamicState.Derive(physical, catalog);
            _classProgression = dynamicState.ClassProgression;
            for (int pass = 0; pass < 3; pass++) {
                if (!ReconcileInactiveClassFeatureChoiceKeys(dynamicState.ChoiceBindings)) {
                    break;
                }
                dynamicState = DynamicState.Derive(physical, catalog);
                _classProgression = dynamicState.ClassProgression;
            }
            if (catalog.Subsystems != null) {
                DynamicState.ReconcileSubsystems(character, CurrentEnvironment);
                dynamicState = DynamicState.Derive(physical, catalog);
                _classProgression = dynamicState.ClassProgression;
            }
        }

        public ItemSlotKind SlotForItem(string itemName) {
            return catalog.TryGetItem(itemName, out var item) ? item.ItemSlot : ItemSlotKind.SLOTLESS;
        }

        public void CountWeight(string locationName, bool weighs) {
            if (character.inventory.ContainsKey(locationName)) {
                character.inventory[locationName].weighs = weighs;
                CommitMutation();
            }
        }

        public int RemoveItem(string from, object item, int quantity = 1) {
            int removed = loadout.RemoveItem(character, from, item, quantity);
            if (removed > 0) {
                CommitMutation();
            }
            return removed;
        }

        public void AddLocation(string location) {
            if (string.IsNullOrWhiteSpace(location)) {
                throw new ArgumentException("Location name cannot be null or empty.", nameof(location));
            }
            if (character.inventory.ContainsKey(location)) {
                throw new InvalidOperationException($"Inventory location '{location}' already exists.");
            }
            character.inventory[location] = new InventoryLocation();
            CommitMutation();
        }

        public void RemoveLocation(string location) {
            if (character.inventory.Remove(location)) {
                CommitMutation();
            }
        }

        public void Equip(string from, EquipmentSlot slot, object item) {
            if (loadout.Equip(character, catalog, from, slot, item)) {
                CommitMutation();
            }
        }

        public void Equip(string from, object item) {
            if (loadout.Equip(character, catalog, from, null, item)) {
                CommitMutation();
            }
        }

        public void Unequip(EquipmentSlot slot, string to) {
            if (loadout.Unequip(character, slot, to)) {
                CommitMutation();
            }
        }

        public void Unequip(object item, string to) {
            if (loadout.Unequip(character, item, to)) {
                CommitMutation();
            }
        }

        public void SwapWeapons() {
            if (loadout.SwapWeapons(character, catalog)) {
                CommitMutation();
            }
        }

        public string? GetSlotBlockedReason(EquipmentSlot slot) =>
            loadout.GetSlotBlockedReason(character, catalog, slot);

        public void MoveItem(string from, string to, object item, int quantity = 1) {
            if (loadout.MoveItem(character, from, to, item, quantity)) {
                CommitMutation();
            }
        }

        public void AddItem(string to, string itemName, int quantity = 1) {
            if (loadout.AddItem(character, catalog, to, itemName, quantity, GetSizeCategory())) {
                CommitMutation();
            }
        }

        public void AddItem(string to, object item, int quantity = 1) {
            if (loadout.AddItem(character, catalog, to, item, quantity, GetSizeCategory())) {
                CommitMutation();
            }
        }

        public SortedDictionary<int, List<ProgressionSlotKey>> GetFeatSlots() =>
            DynamicState.GetFeatSlots(character, catalog);

        private void ReconcileFeats() {
            var activeSlots = new HashSet<ProgressionSlotKey>();
            foreach (var levelSlots in GetFeatSlots().Values) {
                foreach (var slot in levelSlots) {
                    activeSlots.Add(slot);
                }
            }

            // 1. Clean up active slots: if explicitly cleared to empty/whitespace AND has no choices, remove and clear memory
            var activeAssignments = character.feats.Where(fa => activeSlots.Contains(fa.Slot)).ToList();
            foreach (var fa in activeAssignments) {
                if (string.IsNullOrWhiteSpace(fa.Feat) && fa.Choices.Count == 0) {
                    character.feats.Remove(fa);
                    rememberedFeats.Remove(fa.Slot);
                } else {
                    rememberedFeats.Remove(fa.Slot);
                }
            }

            // 2. Deactivate: move inactive slots and inlined choices from Character to session memory
            var inactiveAssignments = character.feats.Where(fa => !activeSlots.Contains(fa.Slot)).ToList();
            foreach (var fa in inactiveAssignments) {
                if (!string.IsNullOrWhiteSpace(fa.Feat) || fa.Choices.Count > 0) {
                    rememberedFeats[fa.Slot] = fa;
                }
                character.feats.Remove(fa);
            }

            // 3. Restore: for active slots not currently chosen, restore from remembered memory if present
            foreach (var slot in activeSlots) {
                if (!character.feats.Any(fa => fa.Slot.Equals(slot))) {
                    if (rememberedFeats.TryGetValue(slot, out var remembered) && (!string.IsNullOrWhiteSpace(remembered.Feat) || remembered.Choices.Count > 0)) {
                        character.feats.Add(remembered);
                        rememberedFeats.Remove(slot);
                    }
                }
            }
        }

        public int GetFeatSlotLevel(ProgressionSlotKey slot) =>
            DynamicState.GetFeatSlotLevel(character, catalog, slot);

        private int GetSlotLevel(ProgressionSlotKey slot) =>
            DynamicState.GetSlotLevel(character, catalog, slot);

        public string? GetFeat(ProgressionSlotKey slot) {
            if (slot == null) return null;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            return assignment?.Feat;
        }

        public void SetFeat(ProgressionSlotKey slot, string feat) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            var existing = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (existing != null) {
                if (!string.Equals(existing.Feat, feat, StringComparison.OrdinalIgnoreCase)) {
                    existing.Feat = feat ?? "";
                    existing.Choices.Clear();
                }
            } else {
                character.feats.Add(new FeatAssignment(slot, feat ?? ""));
            }
            if (string.IsNullOrWhiteSpace(feat)) {
                rememberedFeats.Remove(slot);
            }
            CommitMutation();
        }

        public string? GetFeatChoice(ProgressionSlotKey slot, string choiceId) {
            if (slot == null) return null;
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (assignment == null) return null;
            if (assignment.Choices.TryGetValue(choiceId ?? "", out var val)) {
                return val;
            }
            if (!string.IsNullOrEmpty(assignment.Feat)) {
                var featDef = catalog.GetFeat(assignment.Feat);
                string choiceDesc = featDef?.GetProperty<string>("choice", "") ?? "";
                if (!string.IsNullOrEmpty(choiceDesc)) {
                    if (string.IsNullOrEmpty(choiceId) && assignment.Choices.TryGetValue(choiceDesc, out var descVal)) {
                        return descVal;
                    }
                    if (string.Equals(choiceId, choiceDesc, StringComparison.OrdinalIgnoreCase) && assignment.Choices.TryGetValue("", out var emptyVal)) {
                        return emptyVal;
                    }
                }
            }
            if (string.IsNullOrEmpty(choiceId) && assignment.Choices.Count == 1) {
                return assignment.Choices.Values.First();
            }
            return null;
        }

        public void SetFeatChoice(ProgressionSlotKey slot, string choiceId, string value) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
            if (assignment == null) {
                assignment = new FeatAssignment(slot, "");
                character.feats.Add(assignment);
            }
            assignment.Choices[choiceId ?? ""] = value ?? "";
            CommitMutation();
        }

        public void ClearFeat(ProgressionSlotKey slot) {
            if (slot == null) return;
            character.feats.RemoveAll(fa => fa.Slot.Equals(slot));
            rememberedFeats.Remove(slot);
            CommitMutation();
        }

        public IReadOnlyList<GrantedClassFeature> GetGrantedClassFeatures(int levelIndex) =>
            DynamicState.GetGrantedClassFeatures(character, catalog, levelIndex, _classProgression);

        public string? GetClassFeatureChoice(ProgressionSlotKey slot, string featureId, string choiceId) {
            if (slot == null || string.IsNullOrWhiteSpace(featureId)) return null;
            var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                cf.Slot.Equals(slot) &&
                string.Equals(cf.FeatureId, featureId, StringComparison.OrdinalIgnoreCase));
            if (assignment == null) return null;
            if (assignment.Choices.TryGetValue(choiceId ?? "", out var val)) {
                return val;
            }
            if (assignment.Choices.Count == 1 && string.IsNullOrEmpty(choiceId)) {
                return assignment.Choices.Values.First();
            }
            return null;
        }

        public void SetClassFeatureChoice(ProgressionSlotKey slot, string featureId, string choiceId, string value) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            if (string.IsNullOrWhiteSpace(featureId)) throw new ArgumentException("Feature ID cannot be empty.", nameof(featureId));
            var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                cf.Slot.Equals(slot) &&
                string.Equals(cf.FeatureId, featureId, StringComparison.OrdinalIgnoreCase));
            if (assignment == null) {
                assignment = new ClassFeatureAssignment(slot, featureId);
                character.classFeatureChoices.Add(assignment);
            }
            string normalizedChoiceId = choiceId ?? "";
            assignment.Choices[normalizedChoiceId] = value ?? "";
            if (rememberedClassFeatureChoices.TryGetValue(slot, out var byFeature) &&
                byFeature.TryGetValue(featureId, out var remembered)) {
                remembered.Choices.Remove(normalizedChoiceId);
                if (remembered.Choices.Count == 0) {
                    RemoveRememberedClassFeatureChoice(slot, featureId);
                }
            }
            CommitMutation();
        }

        public void ClearClassFeatureChoice(ProgressionSlotKey slot, string featureId, string? choiceId = null) {
            if (slot == null || string.IsNullOrWhiteSpace(featureId)) return;
            if (choiceId == null) {
                character.classFeatureChoices.RemoveAll(cf =>
                    cf.Slot.Equals(slot) &&
                    string.Equals(cf.FeatureId, featureId, StringComparison.OrdinalIgnoreCase));
                RemoveRememberedClassFeatureChoice(slot, featureId);
            } else {
                var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                    cf.Slot.Equals(slot) &&
                    string.Equals(cf.FeatureId, featureId, StringComparison.OrdinalIgnoreCase));
                if (assignment != null) {
                    assignment.Choices.Remove(choiceId);
                    if (assignment.Choices.Count == 0) {
                        character.classFeatureChoices.Remove(assignment);
                    }
                }
                if (rememberedClassFeatureChoices.TryGetValue(slot, out var byFeature) &&
                    byFeature.TryGetValue(featureId, out var remembered)) {
                    remembered.Choices.Remove(choiceId);
                    if (remembered.Choices.Count == 0) {
                        RemoveRememberedClassFeatureChoice(slot, featureId);
                    }
                }
            }
            CommitMutation();
        }

        private void RemoveRememberedClassFeatureChoice(ProgressionSlotKey slot, string featureId) {
            if (rememberedClassFeatureChoices.TryGetValue(slot, out var byFeature)) {
                byFeature.Remove(featureId);
                if (byFeature.Count == 0) {
                    rememberedClassFeatureChoices.Remove(slot);
                }
            }
        }

        private void ReconcileClassFeatureChoices() {
            var activeSlots = new HashSet<ProgressionSlotKey>(
                character.DetailClassLevels().Select(x => ProgressionSlotKey.Class(x.Item1, x.Item2)));

            var resolved = ClassModificationResolver.Resolve(character, catalog);
            _classProgression = resolved;
            var grantedBySlot = new Dictionary<ProgressionSlotKey, HashSet<string>>();
            foreach (var lvl in resolved.Levels) {
                if (lvl.IsEmpty || lvl.Slot == null) continue;
                if (!grantedBySlot.TryGetValue(lvl.Slot, out var ids)) {
                    ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    grantedBySlot[lvl.Slot] = ids;
                }
                foreach (var f in lvl.Features) {
                    if (!string.IsNullOrWhiteSpace(f.Feature.Id)) {
                        ids.Add(f.Feature.Id);
                    }
                }
            }

            bool IsFeatureGranted(ProgressionSlotKey slot, string featureId) =>
                grantedBySlot.TryGetValue(slot, out var ids) && ids.Contains(featureId);

            // 1. Clean up active slots: prune orphaned choices for removed/swapped features and empty assignments
            var activeAssignments = character.classFeatureChoices.Where(cf => activeSlots.Contains(cf.Slot)).ToList();
            foreach (var cf in activeAssignments) {
                if (!IsFeatureGranted(cf.Slot, cf.FeatureId)) {
                    character.classFeatureChoices.Remove(cf);
                    RemoveRememberedClassFeatureChoice(cf.Slot, cf.FeatureId);
                    continue;
                }
                bool hasValue = cf.Choices.Values.Any(v => !string.IsNullOrWhiteSpace(v));
                if (!hasValue) {
                    character.classFeatureChoices.Remove(cf);
                }
                if (rememberedClassFeatureChoices.TryGetValue(cf.Slot, out var byFeature) &&
                    byFeature.TryGetValue(cf.FeatureId, out var remembered)) {
                    foreach (var activeKey in cf.Choices.Keys) {
                        remembered.Choices.Remove(activeKey);
                    }
                    if (remembered.Choices.Count == 0) {
                        RemoveRememberedClassFeatureChoice(cf.Slot, cf.FeatureId);
                    }
                }
            }

            // 2. Deactivate: move orphaned class-feature choices from Character to session cache
            var inactiveAssignments = character.classFeatureChoices.Where(cf => !activeSlots.Contains(cf.Slot)).ToList();
            foreach (var cf in inactiveAssignments) {
                if (cf.Choices.Values.Any(v => !string.IsNullOrWhiteSpace(v))) {
                    if (!rememberedClassFeatureChoices.TryGetValue(cf.Slot, out var byFeature)) {
                        byFeature = new Dictionary<string, ClassFeatureAssignment>(StringComparer.OrdinalIgnoreCase);
                        rememberedClassFeatureChoices[cf.Slot] = byFeature;
                    }
                    byFeature[cf.FeatureId] = cf;
                }
                character.classFeatureChoices.Remove(cf);
            }

            // 3. Restore: for active slots not currently chosen, restore from session cache if feature is granted
            foreach (var slot in activeSlots) {
                if (!rememberedClassFeatureChoices.TryGetValue(slot, out var byFeature)) continue;
                foreach (var kvp in byFeature.ToList()) {
                    if (!IsFeatureGranted(slot, kvp.Key)) {
                        continue;
                    }
                    bool alreadyPresent = character.classFeatureChoices.Any(cf =>
                        cf.Slot.Equals(slot) &&
                        string.Equals(cf.FeatureId, kvp.Key, StringComparison.OrdinalIgnoreCase));
                    if (!alreadyPresent && kvp.Value.Choices.Values.Any(v => !string.IsNullOrWhiteSpace(v))) {
                        character.classFeatureChoices.Add(kvp.Value);
                        RemoveRememberedClassFeatureChoice(slot, kvp.Key);
                    }
                }
            }
        }

        private bool ReconcileInactiveClassFeatureChoiceKeys(ChoiceBindingIndex choiceBindings) {
            if (choiceBindings == null) {
                return false;
            }

            bool changed = false;
            var progression = dynamicState.ClassProgression;
            for (int levelIndex = 0; levelIndex < progression.Levels.Count; levelIndex++) {
                var resolvedLevel = progression.Levels[levelIndex];
                if (resolvedLevel.IsEmpty || resolvedLevel.Slot == null || resolvedLevel.Features.Count == 0) {
                    continue;
                }

                var classSlot = resolvedLevel.Slot;
                foreach (var resolvedFeature in resolvedLevel.Features) {
                    var feature = resolvedFeature.Feature;
                    if (feature == null) continue;

                    var effective = choiceBindings.GetEffectiveDescriptors(classSlot, feature);
                    var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                        cf.Slot.Equals(classSlot) &&
                        string.Equals(cf.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase));

                    // 1. Restore any remembered keys that are now active and currently unset
                    if (rememberedClassFeatureChoices.TryGetValue(classSlot, out var byFeature) &&
                        byFeature.TryGetValue(feature.Id, out var remembered)) {
                        for (int i = 0; i < effective.Count; i++) {
                            var desc = effective[i];
                            if (desc == null) continue;
                            if (remembered.Choices.TryGetValue(desc.Id, out var rememberedVal) &&
                                !string.IsNullOrWhiteSpace(rememberedVal)) {
                                bool hasActiveVal = assignment != null &&
                                    assignment.Choices.TryGetValue(desc.Id, out var curVal) &&
                                    !string.IsNullOrWhiteSpace(curVal);
                                if (!hasActiveVal) {
                                    if (assignment == null) {
                                        assignment = new ClassFeatureAssignment(classSlot, feature.Id);
                                        character.classFeatureChoices.Add(assignment);
                                    }
                                    assignment.Choices[desc.Id] = rememberedVal;
                                    remembered.Choices.Remove(desc.Id);
                                    changed = true;
                                }
                            }
                        }

                        if (remembered.Choices.Count == 0) {
                            RemoveRememberedClassFeatureChoice(classSlot, feature.Id);
                        }
                    }

                    // 2. Prune any saved keys that are no longer active into RememberedClassFeatureChoices
                    if (assignment != null && assignment.Choices.Count > 0) {
                        var inactiveKeys = choiceBindings.GetInactiveChoiceKeys(classSlot, feature, assignment);
                        if (inactiveKeys.Count > 0) {
                            for (int i = 0; i < inactiveKeys.Count; i++) {
                                string inactiveKey = inactiveKeys[i];
                                if (assignment.Choices.TryGetValue(inactiveKey, out var val)) {
                                    if (!string.IsNullOrWhiteSpace(val)) {
                                        if (!rememberedClassFeatureChoices.TryGetValue(classSlot, out var rememberedByFeature)) {
                                            rememberedByFeature = new Dictionary<string, ClassFeatureAssignment>(StringComparer.OrdinalIgnoreCase);
                                            rememberedClassFeatureChoices[classSlot] = rememberedByFeature;
                                        }
                                        if (!rememberedByFeature.TryGetValue(feature.Id, out var rememberedEntry)) {
                                            rememberedEntry = new ClassFeatureAssignment(classSlot, feature.Id);
                                            rememberedByFeature[feature.Id] = rememberedEntry;
                                        }
                                        rememberedEntry.Choices[inactiveKey] = val;
                                    }
                                    assignment.Choices.Remove(inactiveKey);
                                    changed = true;
                                }
                            }

                            if (assignment.Choices.Count == 0) {
                                character.classFeatureChoices.Remove(assignment);
                            }
                        }
                    }
                }
            }

            return changed;
        }

        public string ResolveFeatTargetSource(ProgressionSlotKey? slot) {
            if (slot != null) {
                var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
                if (assignment != null && !string.IsNullOrWhiteSpace(assignment.Feat)) {
                    var featDef = catalog.GetFeat(assignment.Feat);
                    var classChoice = featDef?.Choices?.FirstOrDefault(c => string.Equals(c.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase));
                    if (classChoice != null) {
                        return ResolveClassChoice(slot, classChoice);
                    }
                }
            }

            int level = slot != null ? GetSlotLevel(slot) : 0;
            var adeptClasses = GetEligibleClassesAtLevel(level, "adept");

            if (slot != null) {
                var assignment = character.feats.FirstOrDefault(fa => fa.Slot.Equals(slot));
                if (assignment != null && assignment.Choices.TryGetValue("class", out var chosenClass) && !string.IsNullOrWhiteSpace(chosenClass)) {
                    var matched = adeptClasses.FirstOrDefault(c => string.Equals(c, chosenClass, StringComparison.OrdinalIgnoreCase));
                    if (matched != null) return matched;
                    if (string.Equals(chosenClass, "Feats", StringComparison.OrdinalIgnoreCase)) return "Feats";
                    return chosenClass;
                }
            }

            if (adeptClasses.Count == 0) {
                return "Feats";
            }
            return adeptClasses[0];
        }

        public object? ResolveFeatChoice(ProgressionSlotKey slot, ChoiceDescriptor descriptor) =>
            DynamicState.ResolveFeatChoice(character, catalog, slot, descriptor);

        public string ResolveClassChoice(ProgressionSlotKey slot, ChoiceDescriptor descriptor) =>
            DynamicState.ResolveClassChoice(character, catalog, slot, descriptor);

        public bool IsClassEligible(string className, string? filter) =>
            DynamicState.IsClassEligible(catalog, className, filter);

        public IReadOnlyList<string> GetEligibleClassesAtLevel(int level, string? filter = null) =>
            DynamicState.GetEligibleClassesAtLevel(character, catalog, level, filter);

        private IReadOnlyList<ValidationWarning> EvaluateDualPass(
            int evalLevel,
            Func<PhysicalState, DynamicState, (IReadOnlyList<ValidationWarning> NonPrerequisiteWarnings, IReadOnlyList<PrerequisiteResult> PrerequisiteResults)> evaluate,
            SnapshotOverlay? overlay = null) {
            int totalLevels = character.classLevels.Count;

            if (evalLevel >= 0 && evalLevel <= totalLevels) {
                bool hasOverlay = overlay != null &&
                    (overlay.ValidatingSlot != null ||
                     (overlay.OverlayAssignments != null && overlay.OverlayAssignments.Any()) ||
                     (overlay.CurrentChoices != null && overlay.CurrentChoices.Any()));
                SnapshotOverlay? effectiveOverlay = hasOverlay ? overlay : null;

                var (intrinsicPhysical, intrinsicDynamic) = LevelSnapshotSlicer.DeriveSnapshot(
                    physical, catalog, evalLevel, includeEquipped: false, includeFeats: true, effectiveOverlay);
                var intrinsic = evaluate(intrinsicPhysical, intrinsicDynamic);

                if (intrinsic.PrerequisiteResults.All(r => r.IsIntrinsicallySatisfied)) {
                    return CombineValidationOutput(intrinsic.NonPrerequisiteWarnings, intrinsic.PrerequisiteResults);
                }

                var (equippedPhysical, equippedDynamic) = LevelSnapshotSlicer.DeriveSnapshot(
                    physical, catalog, evalLevel, includeEquipped: true, includeFeats: true, effectiveOverlay);
                var equipped = evaluate(equippedPhysical, equippedDynamic);

                return CombineDualPassValidationOutput(
                    intrinsic.NonPrerequisiteWarnings,
                    intrinsic.PrerequisiteResults,
                    equipped.PrerequisiteResults);
            }

            var live = evaluate(physical, dynamicState);
            return CombineValidationOutput(live.NonPrerequisiteWarnings, live.PrerequisiteResults);
        }

        private static bool IsClassChoiceContext(ProgressionChoiceContext context) =>
            context.Domain == ProgressionChoiceDomain.Class ||
            (context.Descriptor != null && string.Equals(context.Descriptor.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase));

        private int ResolveAcquisitionLevel(ProgressionChoiceContext context) {
            int slotLevel = context.Slot != null ? GetSlotLevel(context.Slot) : 0;
            return context.AcquisitionLevel > 0
                ? context.AcquisitionLevel
                : (slotLevel > 0 ? slotLevel : character.classLevels.Count);
        }

        private static string? ResolveEffectiveTargetSource(ProgressionChoiceContext context) =>
            context.TargetSource ??
            (context.Domain == ProgressionChoiceDomain.ClassFeature ? context.Slot?.Source : null);

        public IReadOnlyList<ValidationWarning> ValidateProgressionChoice(ProgressionChoiceContext context) {
            if (context == null || string.IsNullOrWhiteSpace(context.ChoiceValue)) {
                return Array.Empty<ValidationWarning>();
            }

            if (IsClassChoiceContext(context)) {
                return ValidateClassProgressionChoice(context);
            }

            if (context.Domain == ProgressionChoiceDomain.ClassModification) {
                return ValidateClassModificationChoice(context);
            }

            if (context.Domain == ProgressionChoiceDomain.ClassFeature && context.Descriptor == null) {
                return Array.Empty<ValidationWarning>();
            }

            if (context.Domain == ProgressionChoiceDomain.Feat && context.Descriptor != null &&
                !IsSubsystemChoiceDescriptor(context.Descriptor) &&
                context.Descriptor.ExcludeValues.Count == 0 &&
                context.Descriptor.DistinctFrom.Count == 0 &&
                context.Descriptor.UniqueScope == ChoiceUniqueScope.None) {
                return Array.Empty<ValidationWarning>();
            }

            if (context.Domain == ProgressionChoiceDomain.Feat && context.Descriptor == null && catalog.TryGetFeat(context.ChoiceValue, out var featDef)) {
                return ValidateFeatProgressionChoice(context, featDef);
            }

            // ProgressionChoiceDomain.ClassFeature (subsystem), Feat (subsystem), or Subsystem
            int acquisitionLevel = ResolveAcquisitionLevel(context);
            string? effectiveTargetSource = ResolveEffectiveTargetSource(context);

            List<FeatAssignment> overlayAssignments = context.OverlayAssignments != null
                ? new List<FeatAssignment>(context.OverlayAssignments)
                : new List<FeatAssignment>();

            if (context.Domain == ProgressionChoiceDomain.Feat && context.Slot != null) {
                var assignment = overlayAssignments.FirstOrDefault(fa => fa.Slot.Equals(context.Slot))
                    ?? character.feats.FirstOrDefault(fa => fa.Slot.Equals(context.Slot));
                var overlay = assignment != null
                    ? new FeatAssignment(assignment.Slot, assignment.Feat, assignment.Choices)
                    : new FeatAssignment(context.Slot, "");

                if (context.Descriptor == null) {
                    overlay.Feat = context.ChoiceValue;
                } else {
                    if (string.IsNullOrEmpty(overlay.Feat)) {
                        var parentFeat = catalog.FindFeatByChoiceDescriptor(context.Descriptor);
                        if (parentFeat != null) {
                            overlay.Feat = parentFeat.Name;
                        }
                    }
                    if (!string.IsNullOrEmpty(context.TargetSource) && !overlay.Choices.ContainsKey("class")) {
                        overlay.Choices["class"] = context.TargetSource!;
                    }
                    if (!string.IsNullOrEmpty(context.Descriptor.Id)) {
                        overlay.Choices.Remove(context.Descriptor.Id);
                    }
                }
                overlayAssignments.RemoveAll(fa => fa.Slot.Equals(context.Slot));
                overlayAssignments.Add(overlay);
            }

            bool enforceSourceAccess = context.Domain == ProgressionChoiceDomain.Subsystem;
            string? validatingFeatureId = context.Domain == ProgressionChoiceDomain.ClassFeature ? context.FeatureId : null;
            string? validatingChoiceId = context.Domain == ProgressionChoiceDomain.ClassFeature ? context.Descriptor?.Id : null;
            var warnings = EvaluateDualPass(
                acquisitionLevel,
                (p, d) => EvaluateProgressionValidationDetailed(
                    p, d, context.Descriptor, context.ChoiceValue, effectiveTargetSource,
                    context.Slot, context.FeatureId, acquisitionLevel, context.SlotIndex, context.SlotLevel, enforceSourceAccess),
                new SnapshotOverlay(
                    validatingSlot: context.Slot,
                    overlayAssignments: overlayAssignments.Count > 0 ? overlayAssignments : null,
                    currentChoices: context.CurrentChoices,
                    validatingSlotGroup: context.Descriptor?.SlotGroup,
                    validatingSlotIndex: context.SlotIndex,
                    validatingFeatureId: validatingFeatureId,
                    validatingChoiceId: validatingChoiceId));

            string? ejectionSubsystemId = FindUniqueProgressionSubsystemId(context);
            if (!string.IsNullOrEmpty(ejectionSubsystemId)) {
                int? laterLevel = FindEarliestLaterSelectionLevel(ejectionSubsystemId!, context.ChoiceValue, acquisitionLevel);
                if (laterLevel.HasValue) {
                    var list = new List<ValidationWarning>(warnings) {
                        new ValidationWarning(
                            $"Selected at Level {laterLevel.Value} — selecting here will remove it from Level {laterLevel.Value}.",
                            WarningKind.Advisory,
                            ValidationCategory.SourceConflict,
                            tagText: $"At Lvl {laterLevel.Value}")
                    };
                    return list.AsReadOnly();
                }
            }

            return warnings;
        }

        public IReadOnlyDictionary<string, IReadOnlyList<ValidationWarning>> ValidateProgressionChoices(
            ProgressionChoiceContext templateContext,
            IEnumerable<string> choiceValues) {
            if (templateContext == null) throw new ArgumentNullException(nameof(templateContext));
            if (choiceValues == null) throw new ArgumentNullException(nameof(choiceValues));

            var results = new Dictionary<string, IReadOnlyList<ValidationWarning>>(StringComparer.OrdinalIgnoreCase);
            var distinctValues = new List<string>();
            foreach (var v in choiceValues) {
                if (!string.IsNullOrWhiteSpace(v) && !results.ContainsKey(v)) {
                    distinctValues.Add(v);
                    results[v] = Array.Empty<ValidationWarning>();
                }
            }
            if (distinctValues.Count == 0) {
                return results;
            }

            if (IsClassChoiceContext(templateContext)) {
                int evalLevel = GetClassEvalLevel(templateContext);
                var classOverlay = new SnapshotOverlay(validatingSlot: templateContext.Slot);
                PhysicalState? classIntrinsicP = null;
                DynamicState? classIntrinsicD = null;
                PhysicalState? classEquippedP = null;
                DynamicState? classEquippedD = null;

                foreach (var value in distinctValues) {
                    if (!catalog.TryGetClass(value, out var classDef)) {
                        results[value] = new List<ValidationWarning> {
                            new ValidationWarning($"Class '{value}' is not recognized.", ValidationCategory.Invalid)
                        }.AsReadOnly();
                        continue;
                    }

                    if (classDef.Prerequisites.IsEmpty) {
                        results[value] = Array.Empty<ValidationWarning>();
                        continue;
                    }

                    if (classIntrinsicP == null || classIntrinsicD == null) {
                        (classIntrinsicP, classIntrinsicD) = LevelSnapshotSlicer.DeriveSnapshot(
                            physical, catalog, evalLevel, includeEquipped: false, includeFeats: true, classOverlay);
                    }

                    var intrinsicResult = classDef.Prerequisites.Evaluate(
                        PrerequisiteEvaluationContext.FromState(classIntrinsicP, classIntrinsicD, catalog));
                    if (intrinsicResult.IsIntrinsicallySatisfied) {
                        results[value] = intrinsicResult.ToWarnings();
                    } else {
                        if (classEquippedP == null || classEquippedD == null) {
                            (classEquippedP, classEquippedD) = LevelSnapshotSlicer.DeriveSnapshot(
                                physical, catalog, evalLevel, includeEquipped: true, includeFeats: true, classOverlay);
                        }
                        var equippedResult = classDef.Prerequisites.Evaluate(
                            PrerequisiteEvaluationContext.FromState(classEquippedP, classEquippedD, catalog));
                        results[value] = PrerequisiteResult.CombineDualPass(intrinsicResult, equippedResult).ToWarnings();
                    }
                }
                return results;
            }

            if (templateContext.Domain == ProgressionChoiceDomain.ClassModification) {
                var modOverlay = new SnapshotOverlay(validatingSlot: templateContext.Slot);
                var intrinsicCache = new Dictionary<int, (PhysicalState P, DynamicState D)>();
                var equippedCache = new Dictionary<int, (PhysicalState P, DynamicState D)>();

                foreach (var value in distinctValues) {
                    if (!TryResolveModificationPrerequisites(value, out var prerequisites) || prerequisites.IsEmpty) {
                        results[value] = Array.Empty<ValidationWarning>();
                        continue;
                    }

                    int evalLevel = GetClassModificationEvalLevel(templateContext, value);
                    if (!intrinsicCache.TryGetValue(evalLevel, out var intrinsic)) {
                        intrinsic = LevelSnapshotSlicer.DeriveSnapshot(
                            physical, catalog, evalLevel, includeEquipped: false, includeFeats: true, modOverlay);
                        intrinsicCache[evalLevel] = intrinsic;
                    }

                    var intrinsicResult = prerequisites.Evaluate(
                        PrerequisiteEvaluationContext.FromState(intrinsic.P, intrinsic.D, catalog));
                    if (intrinsicResult.IsIntrinsicallySatisfied) {
                        results[value] = intrinsicResult.ToWarnings();
                    } else {
                        if (!equippedCache.TryGetValue(evalLevel, out var equipped)) {
                            equipped = LevelSnapshotSlicer.DeriveSnapshot(
                                physical, catalog, evalLevel, includeEquipped: true, includeFeats: true, modOverlay);
                            equippedCache[evalLevel] = equipped;
                        }
                        var equippedResult = prerequisites.Evaluate(
                            PrerequisiteEvaluationContext.FromState(equipped.P, equipped.D, catalog));
                        results[value] = PrerequisiteResult.CombineDualPass(intrinsicResult, equippedResult).ToWarnings();
                    }
                }
                return results;
            }

            if (templateContext.Domain == ProgressionChoiceDomain.Feat && templateContext.Descriptor == null) {
                int featAcquisitionLevel = ResolveAcquisitionLevel(templateContext);
                int featTotalLevels = character.classLevels.Count;
                var featOverlay = new SnapshotOverlay(
                    validatingSlot: templateContext.Slot,
                    overlayAssignments: templateContext.OverlayAssignments,
                    currentChoices: templateContext.CurrentChoices,
                    excludeValidatingFeatSlot: true);
                bool hasFeatOverlay = featOverlay.ValidatingSlot != null ||
                    (featOverlay.OverlayAssignments != null && featOverlay.OverlayAssignments.Any()) ||
                    (featOverlay.CurrentChoices != null && featOverlay.CurrentChoices.Any());
                SnapshotOverlay? effectiveFeatOverlay = hasFeatOverlay ? featOverlay : null;

                PhysicalState? featIntrinsicP = null;
                DynamicState? featIntrinsicD = null;
                PhysicalState? featEquippedP = null;
                DynamicState? featEquippedD = null;

                foreach (var value in distinctValues) {
                    if (!catalog.TryGetFeat(value, out var batchFeatDef) || batchFeatDef.Prerequisites.IsEmpty) {
                        results[value] = Array.Empty<ValidationWarning>();
                        continue;
                    }

                    var candidate = BuildFeatCandidateContext(batchFeatDef, WithChoiceValue(templateContext, value));
                    if (featAcquisitionLevel >= 0 && featAcquisitionLevel <= featTotalLevels) {
                        if (featIntrinsicP == null || featIntrinsicD == null) {
                            (featIntrinsicP, featIntrinsicD) = LevelSnapshotSlicer.DeriveSnapshot(
                                physical, catalog, featAcquisitionLevel, includeEquipped: false, includeFeats: true, effectiveFeatOverlay);
                        }

                        var intrinsicResult = batchFeatDef.Prerequisites.Evaluate(
                            PrerequisiteEvaluationContext.FromState(featIntrinsicP, featIntrinsicD, catalog, candidate));
                        if (intrinsicResult.IsIntrinsicallySatisfied) {
                            results[value] = intrinsicResult.ToWarnings();
                        } else {
                            if (featEquippedP == null || featEquippedD == null) {
                                (featEquippedP, featEquippedD) = LevelSnapshotSlicer.DeriveSnapshot(
                                    physical, catalog, featAcquisitionLevel, includeEquipped: true, includeFeats: true, effectiveFeatOverlay);
                            }
                            var equippedResult = batchFeatDef.Prerequisites.Evaluate(
                                PrerequisiteEvaluationContext.FromState(featEquippedP, featEquippedD, catalog, candidate));
                            results[value] = PrerequisiteResult.CombineDualPass(intrinsicResult, equippedResult).ToWarnings();
                        }
                    } else {
                        results[value] = batchFeatDef.Prerequisites.Evaluate(
                            PrerequisiteEvaluationContext.FromState(physical, dynamicState, catalog, candidate)).ToWarnings();
                    }
                }
                return results;
            }

            if (templateContext.Domain == ProgressionChoiceDomain.ClassFeature && templateContext.Descriptor == null) {
                return results;
            }

            bool isBatchEligible = templateContext.Domain == ProgressionChoiceDomain.Subsystem ||
                (templateContext.Domain == ProgressionChoiceDomain.ClassFeature && templateContext.Descriptor != null);

            if (!isBatchEligible) {
                foreach (var value in distinctValues) {
                    results[value] = ValidateProgressionChoice(WithChoiceValue(templateContext, value));
                }
                return results;
            }

            int totalLevels = character.classLevels.Count;
            int acquisitionLevel = ResolveAcquisitionLevel(templateContext);
            string? effectiveTargetSource = ResolveEffectiveTargetSource(templateContext);

            List<FeatAssignment> overlayAssignments = templateContext.OverlayAssignments != null
                ? new List<FeatAssignment>(templateContext.OverlayAssignments)
                : new List<FeatAssignment>();

            string? validatingFeatureId = templateContext.Domain == ProgressionChoiceDomain.ClassFeature ? templateContext.FeatureId : null;
            string? validatingChoiceId = templateContext.Domain == ProgressionChoiceDomain.ClassFeature ? templateContext.Descriptor?.Id : null;
            var overlay = new SnapshotOverlay(
                validatingSlot: templateContext.Slot,
                overlayAssignments: overlayAssignments,
                currentChoices: templateContext.CurrentChoices,
                validatingSlotGroup: templateContext.Descriptor?.SlotGroup,
                validatingSlotIndex: templateContext.SlotIndex,
                validatingFeatureId: validatingFeatureId,
                validatingChoiceId: validatingChoiceId);

            bool hasOverlay = overlay.ValidatingSlot != null ||
                (overlay.OverlayAssignments != null && overlay.OverlayAssignments.Any()) ||
                (overlay.CurrentChoices != null && overlay.CurrentChoices.Any());
            SnapshotOverlay? effectiveOverlay = hasOverlay ? overlay : null;

            PhysicalState intrinsicPhysical;
            DynamicState intrinsicDynamic;
            PhysicalState? equippedPhysical = null;
            DynamicState? equippedDynamic = null;

            if (acquisitionLevel >= 0 && acquisitionLevel <= totalLevels) {
                (intrinsicPhysical, intrinsicDynamic) = LevelSnapshotSlicer.DeriveSnapshot(
                    physical, catalog, acquisitionLevel, includeEquipped: false, includeFeats: true, effectiveOverlay);
            } else {
                intrinsicPhysical = physical;
                intrinsicDynamic = dynamicState;
            }

            bool enforceSourceAccess = templateContext.Domain == ProgressionChoiceDomain.Subsystem;
            foreach (var value in distinctValues) {
                var intrinsic = EvaluateProgressionValidationDetailed(
                    intrinsicPhysical, intrinsicDynamic, templateContext.Descriptor, value,
                    effectiveTargetSource, templateContext.Slot, templateContext.FeatureId, acquisitionLevel,
                    templateContext.SlotIndex, templateContext.SlotLevel, enforceSourceAccess);

                IReadOnlyList<ValidationWarning> warnings;
                if (intrinsic.PrerequisiteResults.All(r => r.IsIntrinsicallySatisfied)) {
                    warnings = CombineValidationOutput(intrinsic.NonPrerequisiteWarnings, intrinsic.PrerequisiteResults);
                } else if (acquisitionLevel >= 0 && acquisitionLevel <= totalLevels) {
                    if (equippedPhysical == null || equippedDynamic == null) {
                        (equippedPhysical, equippedDynamic) = LevelSnapshotSlicer.DeriveSnapshot(
                            physical, catalog, acquisitionLevel, includeEquipped: true, includeFeats: true, effectiveOverlay);
                    }
                    var equipped = EvaluateProgressionValidationDetailed(
                        equippedPhysical, equippedDynamic, templateContext.Descriptor, value,
                        effectiveTargetSource, templateContext.Slot, templateContext.FeatureId, acquisitionLevel,
                        templateContext.SlotIndex, templateContext.SlotLevel, enforceSourceAccess);
                    warnings = CombineDualPassValidationOutput(
                        intrinsic.NonPrerequisiteWarnings,
                        intrinsic.PrerequisiteResults,
                        equipped.PrerequisiteResults);
                } else {
                    warnings = CombineValidationOutput(intrinsic.NonPrerequisiteWarnings, intrinsic.PrerequisiteResults);
                }

                var candidateContext = WithChoiceValue(templateContext, value);
                string? ejectionSubsystemId = FindUniqueProgressionSubsystemId(candidateContext);
                if (!string.IsNullOrEmpty(ejectionSubsystemId)) {
                    int? laterLevel = FindEarliestLaterSelectionLevel(ejectionSubsystemId!, value, acquisitionLevel);
                    if (laterLevel.HasValue) {
                        var list = new List<ValidationWarning>(warnings) {
                            new ValidationWarning(
                                $"Selected at Level {laterLevel.Value} — selecting here will remove it from Level {laterLevel.Value}.",
                                WarningKind.Advisory,
                                ValidationCategory.SourceConflict,
                                tagText: $"At Lvl {laterLevel.Value}")
                        };
                        warnings = list.AsReadOnly();
                    }
                }

                results[value] = warnings;
            }

            return results;
        }

        private static ProgressionChoiceContext WithChoiceValue(ProgressionChoiceContext template, string choiceValue) =>
            new ProgressionChoiceContext(
                template.Domain,
                choiceValue,
                acquisitionLevel: template.AcquisitionLevel,
                targetSource: template.TargetSource,
                descriptor: template.Descriptor,
                currentChoices: template.CurrentChoices,
                slot: template.Slot,
                overlayAssignments: template.OverlayAssignments,
                slotIndex: template.SlotIndex,
                slotLevel: template.SlotLevel,
                featureId: template.FeatureId);

        private static IReadOnlyList<ValidationWarning> CombineValidationOutput(
            IReadOnlyList<ValidationWarning> nonPrerequisiteWarnings,
            IReadOnlyList<PrerequisiteResult> prerequisiteResults) {
            var prereqWarnings = new List<ValidationWarning>();
            foreach (var result in prerequisiteResults) {
                var warnings = result.ToWarnings();
                if (warnings.Count > 0) {
                    prereqWarnings.AddRange(warnings);
                }
            }
            if (prereqWarnings.Count == 0) {
                return nonPrerequisiteWarnings;
            }
            if (nonPrerequisiteWarnings.Count == 0) {
                return prereqWarnings.AsReadOnly();
            }
            var combined = new List<ValidationWarning>(nonPrerequisiteWarnings.Count + prereqWarnings.Count);
            combined.AddRange(nonPrerequisiteWarnings);
            combined.AddRange(prereqWarnings);
            return combined.AsReadOnly();
        }

        private static IReadOnlyList<ValidationWarning> CombineDualPassValidationOutput(
            IReadOnlyList<ValidationWarning> intrinsicNonPrerequisiteWarnings,
            IReadOnlyList<PrerequisiteResult> intrinsicPrerequisites,
            IReadOnlyList<PrerequisiteResult> equippedPrerequisites) {
            var combinedPrereqResults = new List<PrerequisiteResult>(intrinsicPrerequisites.Count);
            for (int i = 0; i < intrinsicPrerequisites.Count; i++) {
                var intrinsic = intrinsicPrerequisites[i];
                if (i < equippedPrerequisites.Count && !intrinsic.IsIntrinsicallySatisfied) {
                    combinedPrereqResults.Add(PrerequisiteResult.CombineDualPass(intrinsic, equippedPrerequisites[i]));
                } else {
                    combinedPrereqResults.Add(intrinsic);
                }
            }
            return CombineValidationOutput(intrinsicNonPrerequisiteWarnings, combinedPrereqResults);
        }

        private bool IsSubsystemChoiceDescriptor(ChoiceDescriptor desc) {
            if (string.Equals(desc.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            return !string.IsNullOrEmpty(desc.Domain) && GetSubsystem(desc.Domain) != null;
        }

        private string? FindUniqueProgressionSubsystemId(ProgressionChoiceContext context) {
            var env = CurrentEnvironment;
            foreach (var engine in _subsystems.Values) {
                var state = TryGetSubsystemState(engine.Id);
                if (!engine.IsActive(state, env)) continue;
                if (context.Descriptor != null &&
                    !string.Equals(context.Descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(context.Descriptor.Domain, engine.Id, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                if (engine.GetElement(context.ChoiceValue, catalog) == null) continue;

                if (!string.IsNullOrEmpty(context.Descriptor?.SlotGroup)) {
                    if (engine.Definition.SlotGroups.TryGetValue(context.Descriptor!.SlotGroup!, out var targetGroup) &&
                        !targetGroup.AllowDuplicates) {
                        return engine.Id;
                    }
                    continue;
                }

                if (!string.IsNullOrEmpty(context.TargetSource) &&
                    catalog.TryGetClass(context.TargetSource!, out var clsDef) &&
                    clsDef.Subsystems != null &&
                    clsDef.Subsystems.TryGetValue(engine.Id, out var feature) &&
                    feature.Progression != null &&
                    feature.Progression.Count > 0) {
                    if (feature.Progression.Any(rule =>
                        engine.Definition.SlotGroups.TryGetValue(rule.SlotGroup, out var progGroup) &&
                        !progGroup.AllowDuplicates)) {
                        return engine.Id;
                    }
                    continue;
                }

                if (engine.Definition.SlotGroups.Values.Any(g => !g.AllowDuplicates)) {
                    return engine.Id;
                }
            }
            return null;
        }

        private int? FindEarliestLaterSelectionLevel(string subsystemId, string elementName, int acquisitionLevel) {
            if (string.IsNullOrWhiteSpace(elementName) || acquisitionLevel <= 0) return null;
            int? earliest = null;
            void Record(int level) {
                if (level > acquisitionLevel && (!earliest.HasValue || level < earliest.Value)) {
                    earliest = level;
                }
            }

            if (character.Subsystems.TryGetValue(subsystemId, out var subState)) {
                foreach (var swap in subState.Swaps) {
                    if (string.Equals(swap.NewElement, elementName, StringComparison.OrdinalIgnoreCase)) {
                        int swapLevel = GetSlotLevel(ProgressionSlotKey.Class(swap.Source, swap.ClassLevel));
                        Record(swapLevel);
                    }
                }
                foreach (var grp in subState.Slots.Values) {
                    foreach (var s in grp) {
                        if (s != null && s.GrantSlot != null &&
                            string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase)) {
                            Record(GetSlotLevel(s.GrantSlot));
                        }
                    }
                }
            }

            foreach (var fa in character.feats) {
                int featLevel = GetSlotLevel(fa.Slot);
                if (featLevel <= acquisitionLevel || fa.Choices == null) continue;
                foreach (var val in fa.Choices.Values) {
                    if (string.Equals(val, elementName, StringComparison.OrdinalIgnoreCase)) {
                        Record(featLevel);
                        break;
                    }
                }
            }

            return earliest;
        }

        private int GetClassEvalLevel(ProgressionChoiceContext context) {
            int acquisitionLevel = context.AcquisitionLevel;
            if (acquisitionLevel <= 0 && context.Slot != null) {
                acquisitionLevel = GetSlotLevel(context.Slot);
            }
            if (acquisitionLevel <= 0) {
                acquisitionLevel = Math.Max(1, character.classLevels.Count);
            }
            return Math.Max(0, acquisitionLevel - 1);
        }

        private IReadOnlyList<ValidationWarning> ValidateClassProgressionChoice(ProgressionChoiceContext context) {
            if (!catalog.TryGetClass(context.ChoiceValue, out var classDef)) {
                return new List<ValidationWarning> {
                    new ValidationWarning($"Class '{context.ChoiceValue}' is not recognized.", ValidationCategory.Invalid)
                }.AsReadOnly();
            }

            int evalLevel = GetClassEvalLevel(context);
            return EvaluatePrerequisiteSetDualPass(
                evalLevel,
                classDef.Prerequisites,
                new SnapshotOverlay(validatingSlot: context.Slot));
        }

        private bool TryResolveModificationPrerequisites(string modificationId, out PrerequisiteSet prerequisites) {
            if (catalog.TryGetClassVariant(modificationId, out var variant)) {
                prerequisites = variant.Prerequisites;
                return true;
            }
            if (catalog.TryGetSubstitutionLevel(modificationId, out var subSet)) {
                prerequisites = subSet.Prerequisites;
                return true;
            }
            if (catalog.TryGetFeatureModification(modificationId, out var featMod)) {
                prerequisites = featMod.Prerequisites;
                return true;
            }
            prerequisites = PrerequisiteSet.None;
            return false;
        }

        private int GetClassModificationEvalLevel(ProgressionChoiceContext context, string modificationId) {
            if (catalog.TryGetClassVariant(modificationId, out _) ||
                catalog.TryGetSubstitutionLevel(modificationId, out _)) {
                return GetClassEvalLevel(context);
            }
            int acquisitionLevel = context.AcquisitionLevel;
            if (acquisitionLevel <= 0 && context.Slot != null) {
                acquisitionLevel = GetSlotLevel(context.Slot);
            }
            if (acquisitionLevel <= 0) {
                acquisitionLevel = character.classLevels.Count;
            }
            return Math.Max(0, Math.Min(acquisitionLevel, character.classLevels.Count));
        }

        private IReadOnlyList<ValidationWarning> ValidateClassModificationChoice(ProgressionChoiceContext context) {
            if (!TryResolveModificationPrerequisites(context.ChoiceValue, out var prerequisites)) {
                return Array.Empty<ValidationWarning>();
            }

            int evalLevel = GetClassModificationEvalLevel(context, context.ChoiceValue);
            return EvaluatePrerequisiteSetDualPass(
                evalLevel,
                prerequisites,
                new SnapshotOverlay(validatingSlot: context.Slot));
        }

        private IReadOnlyList<ValidationWarning> ValidateFeatProgressionChoice(
            ProgressionChoiceContext context,
            SubsystemElement featDef) {
            if (featDef.Prerequisites.IsEmpty) {
                return Array.Empty<ValidationWarning>();
            }

            int acquisitionLevel = ResolveAcquisitionLevel(context);
            var overlay = new SnapshotOverlay(
                validatingSlot: context.Slot,
                overlayAssignments: context.OverlayAssignments,
                currentChoices: context.CurrentChoices,
                excludeValidatingFeatSlot: true);
            var candidate = BuildFeatCandidateContext(featDef, context);
            return EvaluatePrerequisiteSetDualPass(acquisitionLevel, featDef.Prerequisites, overlay, candidate);
        }

        private CandidateContext BuildFeatCandidateContext(SubsystemElement featDef, ProgressionChoiceContext context) {
            string? boundChoice = null;

            if (context.CurrentChoices != null) {
                foreach (var val in context.CurrentChoices.Values) {
                    if (!string.IsNullOrWhiteSpace(val)) {
                        boundChoice = val.Trim();
                        break;
                    }
                }
            }

            if (boundChoice == null && context.Slot != null) {
                var existing = (context.OverlayAssignments != null
                    ? context.OverlayAssignments.FirstOrDefault(fa => fa.Slot.Equals(context.Slot))
                    : null)
                    ?? character.feats.FirstOrDefault(fa => fa.Slot.Equals(context.Slot));

                if (existing != null &&
                    string.Equals(existing.Feat, featDef.Name, StringComparison.OrdinalIgnoreCase) &&
                    existing.Choices != null) {
                    foreach (var val in existing.Choices.Values) {
                        if (!string.IsNullOrWhiteSpace(val)) {
                            boundChoice = val.Trim();
                            break;
                        }
                    }
                }
            }

            IEnumerable<string>? availableChoices = null;
            if (boundChoice == null) {
                string legacyChoiceKey = featDef.GetProperty<string>("choice", "");
                if (!string.IsNullOrWhiteSpace(legacyChoiceKey)) {
                    var choices = catalog.ChoicesForKey(legacyChoiceKey).ToList();
                    if (choices.Count > 0) {
                        availableChoices = choices;
                    }
                }
            }

            return new CandidateContext(
                boundChoice: boundChoice,
                availableChoices: availableChoices,
                candidateElement: featDef.Name,
                excludeSlot: context.Slot);
        }

        private IReadOnlyList<ValidationWarning> EvaluatePrerequisiteSetDualPass(
            int evalLevel,
            PrerequisiteSet prerequisites,
            SnapshotOverlay? overlay = null,
            CandidateContext? candidate = null) {
            if (prerequisites.IsEmpty) {
                return Array.Empty<ValidationWarning>();
            }

            int totalLevels = character.classLevels.Count;
            if (evalLevel >= 0 && evalLevel <= totalLevels) {
                bool hasOverlay = overlay != null &&
                    (overlay.ValidatingSlot != null ||
                     (overlay.OverlayAssignments != null && overlay.OverlayAssignments.Any()) ||
                     (overlay.CurrentChoices != null && overlay.CurrentChoices.Any()));
                SnapshotOverlay? effectiveOverlay = hasOverlay ? overlay : null;

                var (intrinsicPhysical, intrinsicDynamic) = LevelSnapshotSlicer.DeriveSnapshot(
                    physical, catalog, evalLevel, includeEquipped: false, includeFeats: true, effectiveOverlay);
                var intrinsicResult = prerequisites.Evaluate(
                    PrerequisiteEvaluationContext.FromState(intrinsicPhysical, intrinsicDynamic, catalog, candidate));

                if (intrinsicResult.IsIntrinsicallySatisfied) {
                    return intrinsicResult.ToWarnings();
                }

                var (equippedPhysical, equippedDynamic) = LevelSnapshotSlicer.DeriveSnapshot(
                    physical, catalog, evalLevel, includeEquipped: true, includeFeats: true, effectiveOverlay);
                var equippedResult = prerequisites.Evaluate(
                    PrerequisiteEvaluationContext.FromState(equippedPhysical, equippedDynamic, catalog, candidate));

                return PrerequisiteResult.CombineDualPass(intrinsicResult, equippedResult).ToWarnings();
            }

            return prerequisites.Evaluate(
                PrerequisiteEvaluationContext.FromState(physical, dynamicState, catalog, candidate)).ToWarnings();
        }

        private (IReadOnlyList<ValidationWarning> NonPrerequisiteWarnings, IReadOnlyList<PrerequisiteResult> PrerequisiteResults) EvaluateProgressionValidationDetailed(
            PhysicalState evalPhysical,
            DynamicState evalDynamic,
            ChoiceDescriptor? descriptor,
            string choiceValue,
            string? targetSource,
            ProgressionSlotKey? slot,
            string? featureId,
            int acquisitionLevel,
            int? slotIndex = null,
            int? slotLevel = null,
            bool enforceSourceAccess = true) {
            var descriptorWarnings = descriptor != null
                ? evalDynamic.ChoiceBindings.ValidateDescriptorConstraints(
                    descriptor, choiceValue, slot, featureId, targetSource, acquisitionLevel, catalog)
                : Array.Empty<ValidationWarning>();

            var (subsystemNonPrereq, subsystemPrereqs) = (descriptor == null || IsSubsystemChoiceDescriptor(descriptor))
                ? EvaluateSubsystemValidationDetailed(evalPhysical, evalDynamic, descriptor, choiceValue, targetSource, slot, slotIndex, slotLevel, enforceSourceAccess)
                : (Array.Empty<ValidationWarning>(), Array.Empty<PrerequisiteResult>());

            if (descriptorWarnings.Count == 0) {
                return (subsystemNonPrereq, subsystemPrereqs);
            }
            if (subsystemNonPrereq.Count == 0) {
                return (descriptorWarnings, subsystemPrereqs);
            }

            var combined = new List<ValidationWarning>(descriptorWarnings.Count + subsystemNonPrereq.Count);
            combined.AddRange(descriptorWarnings);
            combined.AddRange(subsystemNonPrereq);
            return (combined.AsReadOnly(), subsystemPrereqs);
        }

        private (IReadOnlyList<ValidationWarning> NonPrerequisiteWarnings, IReadOnlyList<PrerequisiteResult> PrerequisiteResults) EvaluateSubsystemValidationDetailed(
            PhysicalState evalPhysical,
            DynamicState evalDynamic,
            ChoiceDescriptor? descriptor,
            string choiceValue,
            string? targetSource,
            ProgressionSlotKey? slot = null,
            int? slotIndex = null,
            int? slotLevel = null,
            bool enforceSourceAccess = true) {
            IEnumerable<SubsystemEngine> candidateEngines = _subsystems.Values;

            if (descriptor != null &&
                !string.IsNullOrEmpty(descriptor.Domain) &&
                !string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                candidateEngines = candidateEngines.Where(e =>
                    string.Equals(e.Id, descriptor.Domain, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(e.Name, descriptor.Domain, StringComparison.OrdinalIgnoreCase));
            } else if (!string.IsNullOrEmpty(targetSource) &&
                       !string.Equals(targetSource, "Feats", StringComparison.OrdinalIgnoreCase) &&
                       catalog.TryGetClass(targetSource, out var cls) &&
                       cls.Subsystems != null && cls.Subsystems.Count > 0) {
                candidateEngines = candidateEngines.Where(e => cls.Subsystems.ContainsKey(e.Id));
            }

            var matchingEngines = candidateEngines
                .Where(e => e.GetElement(choiceValue, catalog) != null)
                .ToList();

            var targetEngines = matchingEngines.Count > 0 ? matchingEngines : candidateEngines.ToList();

            Character evalCharacter = evalPhysical.Character;
            var env = new SubsystemEnvironment(
                evalDynamic.Effects,
                evalDynamic.EquippedItems,
                evalCharacter,
                catalog,
                grantSlot => DynamicState.GetGrantMinimumPrerequisite(evalCharacter, catalog, grantSlot),
                choiceBindings: evalDynamic.ChoiceBindings);
            var allNonPrereq = new List<ValidationWarning>();
            var allPrereqs = new List<PrerequisiteResult>();
            foreach (var engine in targetEngines) {
                evalCharacter.Subsystems.TryGetValue(engine.Id, out var state);
                var (nonPrereq, prereqResult) = engine.ValidateChoiceDetailed(
                    state, descriptor, choiceValue, targetSource, slot, slotIndex, slotLevel: slotLevel, env: env, enforceSourceAccess: enforceSourceAccess);
                if (nonPrereq != null && nonPrereq.Count > 0) {
                    allNonPrereq.AddRange(nonPrereq);
                }
                allPrereqs.Add(prereqResult);
            }
            return (allNonPrereq.AsReadOnly(), allPrereqs.AsReadOnly());
        }

        private Race GetRequiredRace() {
            return catalog.GetRace(character.race);
        }

        public int GetSizeCategory() {
            return GetRequiredRace().SizeCategory;
        }

        public int GetStartingIntelligence() {
            return character.assignedAbilityScores[INT] + GetRequiredRace().Int;
        }

        public int GetBonusLanguageCount() {
            return Math.Max(0, (GetStartingIntelligence() / 2) - 5);
        }

        public bool IsAbilityIncrementLevel(int level) {
            return level > 0 && level % 4 == 0;
        }

        public int ExperienceToNextLevel() {
            return character.ExperienceToNextLevel();
        }

        public int BaseHp() {
            var race = GetRequiredRace();
            int conScore = character.assignedAbilityScores[CON] +
                race.Con +
                character.abilityScoreIncrements.Values.Where(x => x == "CON").Count();
            int conMod = (conScore / 2) - 5;
            int hp = 0;
            foreach (int roll in character.rolledHitDice) {
                if (roll == 0) continue;
                hp += Math.Max(1, roll + conMod);
            }
            return hp;
        }

        public bool TooManyRanks(string skill, int levelIndex) {
            decimal maxClassRanks = levelIndex + 4;
            decimal maxRanks = Enumerable.Range(0, levelIndex + 1).Any(i => IsClassSkill(skill, i))
                ? maxClassRanks
                : maxClassRanks / 2;
            decimal ranksAtLevel = character.skillRanks.ContainsKey(skill)
                ? character.skillRanks[skill].Take(levelIndex + 1).Sum()
                : 0;
            return ranksAtLevel > maxRanks;
        }

        public bool IsClassSkill(string skill, int levelIndex) {
            if (levelIndex >= 0 && levelIndex < _classProgression.Levels.Count) {
                var level = _classProgression.Levels[levelIndex];
                if (level.HasClassSkill(skill)) {
                    return true;
                }
            }
            if (dynamicState.Effects.HasGrantedClassSkill(skill, levelIndex)) {
                return true;
            }
            return false;
        }

        public int SkillPointsRemainingAtLevel(int levelIndex) {
            int spent = 0;
            foreach (var skillRanks in character.skillRanks) {
                int ranks = skillRanks.Value[levelIndex];
                spent += IsClassSkill(skillRanks.Key, levelIndex)
                    ? ranks
                    : 2 * ranks;
            }

            int intScore = GetStartingIntelligence();
            foreach (var asi in character.abilityScoreIncrements) {
                if ((asi.Key - 1 <= levelIndex) && (asi.Value == "INT")) {
                    intScore++;
                }
            }
            var resolvedLevel = _classProgression.GetLevel(levelIndex);
            int allowed = resolvedLevel.HitDie <= 0
                ? 0
                : Math.Max(1, resolvedLevel.SkillPoints + ((intScore / 2) - 5));
            if (levelIndex == 0) {
                allowed *= 4;
            }

            return allowed - spent;
        }

        public int TotalSkillRanks(string skill) {
            return character.skillRanks.ContainsKey(skill)
                ? character.skillRanks[skill].Sum()
                : 0;
        }

        public void SetFlag(string flagName, bool value) {
            character.flagValues[flagName] = value;
            CommitMutation();
        }

        public void SetParameter(string parameterName, int value) {
            character.paramValues[parameterName] = value;
            CommitMutation();
        }

        public void SetRuntimeChoice(string choiceName, int slotIndex, string value) {
            if (string.IsNullOrWhiteSpace(choiceName) || slotIndex < 0) return;
            if (!character.runtimeChoiceValues.TryGetValue(choiceName, out var list) || list == null) {
                list = new List<string>();
                character.runtimeChoiceValues[choiceName] = list;
            }
            while (list.Count <= slotIndex) {
                list.Add("");
            }
            list[slotIndex] = value ?? "";
            CommitMutation();
        }

        public bool AdjustParameter(string parameterName, int delta) {
            if (string.IsNullOrEmpty(parameterName)) return false;
            int current = dynamicState.Effects.controllableParameters.TryGetValue(parameterName, out var cp)
                ? cp.Value
                : (character.paramValues.TryGetValue(parameterName, out var pv) ? pv : 0);
            int updated = current + delta;
            character.paramValues[parameterName] = updated;
            if (cp != null) {
                cp.Value = updated;
            }
            CommitMutation();
            return true;
        }

        public bool ResetParametersForUnit(string unit) {
            if (string.IsNullOrEmpty(unit) || !dynamicState.Effects.resettableParameters.TryGetValue(unit, out var list)) {
                return false;
            }
            bool anyChanged = false;
            foreach (var param in list) {
                if (param.Value != 0) {
                    anyChanged = true;
                }
                param.Value = 0;
            }
            if (anyChanged) {
                CommitMutation();
            }
            return anyChanged;
        }

        public string FormatDurationFormula(string durationString) {
            if (string.IsNullOrEmpty(durationString)) return durationString;
            return durationString.FillStatValues(dynamicState.Effects, dynamicState.EquippedItems);
        }

        public void ForceHiddenFlagsOff() {
            bool anyChanged = false;
            foreach (var flag in dynamicState.Effects.controllableFlags) {
                if (flag.Value.On && !flag.Value.Show.On(dynamicState.Effects, dynamicState.EquippedItems)) {
                    character.flagValues[flag.Key] = false;
                    anyChanged = true;
                }
            }
            if (anyChanged) {
                CommitMutation();
            }
        }

        public bool HasFlag(string flag) {
            return dynamicState.Effects.HasFlag(flag, dynamicState.EquippedItems);
        }

        public bool CanPayActionCost(string? actionType) {
            return character.Timeline.CanPayActionCost(actionType, this);
        }

        public bool ConsumeAction(string? actionType) {
            bool consumed = character.Timeline.ConsumeAction(actionType, this);
            if (consumed) {
                CommitMutation();
            }
            return consumed;
        }

        public TimelineRefreshRequirement PerformAction(SheetAction? action) {
            if (action == null) return TimelineRefreshRequirement.None;
            using (BeginBatch()) {
                var req = action.Perform(this);
                if (req != TimelineRefreshRequirement.None || !string.IsNullOrEmpty(action.ActionType)) {
                    CommitMutation();
                }
                return req;
            }
        }

        public StatView GetStatistic(string name) {
            return dynamicState.Effects.GetStatistic(name, dynamicState.EquippedItems);
        }

        public int GetStatValue(string name, int defaultValue = 0) {
            return dynamicState.Effects.GetStatValue(name, dynamicState.EquippedItems, defaultValue);
        }

        public bool IsStatRelevant(string name) {
            if (dynamicState.Effects.stats.TryGetValue(name, out var stat)) {
                return stat.Relevant(dynamicState.Effects, dynamicState.EquippedItems);
            }
            return false;
        }

        public IEnumerable<StatView> GetRelevantStats(string tag) {
            return dynamicState.Effects.RelevantStatsWithTag(tag, dynamicState.EquippedItems).Select(s => {
                var (val, expl) = s.GetValue(dynamicState.Effects, dynamicState.EquippedItems);
                return new StatView(s.Name, val, expl.AsReadOnly());
            });
        }

        public IEnumerable<ToggleView> GetControllableFlags() => dynamicState.ControllableFlags;

        public IEnumerable<ParamView> GetControllableParameters() => dynamicState.ControllableParameters;

        public IEnumerable<RuntimeChoiceView> GetControllableChoices() => dynamicState.ControllableChoices;

        public IReadOnlyList<AttackRoutine> GetAllRoutines() => dynamicState.AllRoutines;

        public IReadOnlyList<AttackRoutine> GetVisibleRoutines() {
            var all = GetAllRoutines();
            var prefs = character.RoutinePreferences;
            return all.Where(r => prefs.IsCategoryVisible(r.Category)).ToList().AsReadOnly();
        }

        public Dictionary<string, List<Text>> GetTextEffects() {
            return dynamicState.Effects.GetTextEffects(dynamicState.EquippedItems);
        }

        private TimelineAdvanceResult ExecuteTimelineCommand(Func<TimelineAdvanceResult> action) {
            using (BeginBatch()) {
                var result = action();
                CommitMutation();
                return result;
            }
        }

        public TimelineAdvanceResult AdvanceTimeline(LengthOfTime? duration) {
            if (duration == null) return new TimelineAdvanceResult();
            return AdvanceTimeline(duration.InRounds());
        }

        public TimelineAdvanceResult AdvanceTimeline(long rounds) {
            return ExecuteTimelineCommand(() => character.Timeline.Advance(rounds, this));
        }

        public TimelineAdvanceResult AdvanceTo(DateTime targetTime) {
            return ExecuteTimelineCommand(() => character.Timeline.AdvanceTo(targetTime, this));
        }

        public void SetCampaignTime(DateTime currentCampaignTime) {
            character.Timeline.SetCampaignTime(currentCampaignTime);
            CommitMutation();
        }

        public TimelineAdvanceResult StartCombat() {
            return ExecuteTimelineCommand(() => character.Timeline.StartCombat(this));
        }

        public TimelineAdvanceResult BeginTurn() {
            return ExecuteTimelineCommand(() => character.Timeline.BeginTurn(this));
        }

        public TimelineAdvanceResult EndTurn() {
            return ExecuteTimelineCommand(() => character.Timeline.EndTurn(this));
        }

        public TimelineAdvanceResult EndCombat() {
            return ExecuteTimelineCommand(() => character.Timeline.EndCombat(this));
        }

        public void SetProgressionSlot(string subsystemId, string slotGroup, ProgressionSlotKey grantKey, int ordinal, string elementName) {
            if (grantKey == null) throw new ArgumentNullException(nameof(grantKey));
            var engine = GetSubsystem(subsystemId);
            if (engine == null) throw new ArgumentException($"Subsystem '{subsystemId}' not found.", nameof(subsystemId));
            var state = GetOrCreateSubsystemState(engine.Id);
            engine.SetProgressionSlot(state, slotGroup, grantKey.Source, grantKey, ordinal, elementName ?? "", CurrentEnvironment);
            CommitMutation();
        }

        public void ClearProgressionSlot(string subsystemId, string slotGroup, ProgressionSlotKey grantKey, int ordinal) {
            if (grantKey == null) return;
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return;
            var state = TryGetSubsystemState(engine.Id);
            if (state == null) return;
            engine.ClearProgressionSlot(state, slotGroup, grantKey.Source, grantKey, ordinal, CurrentEnvironment);
            CommitMutation();
        }

        public void SetProgressionSwap(string subsystemId, string slotGroup, string source, int classLevel, string oldElement, string newElement) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) throw new ArgumentException($"Subsystem '{subsystemId}' not found.", nameof(subsystemId));
            var state = GetOrCreateSubsystemState(engine.Id);
            engine.SetProgressionSwap(state, slotGroup, source, classLevel, oldElement, newElement, CurrentEnvironment);
            CommitMutation();
        }

        public void ClearProgressionSwap(string subsystemId, string slotGroup, string source, int classLevel) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return;
            var state = TryGetSubsystemState(engine.Id);
            if (state == null) return;
            engine.ClearProgressionSwap(state, slotGroup, source, classLevel, CurrentEnvironment);
            CommitMutation();
        }

        public bool EjectLaterSubsystemChoices(string subsystemId, string elementName, int acquisitionLevel) {
            if (string.IsNullOrWhiteSpace(subsystemId) || string.IsNullOrWhiteSpace(elementName) || acquisitionLevel <= 0) {
                return false;
            }
            var engine = GetSubsystem(subsystemId);
            bool anyChanged = false;
            if (engine != null) {
                var state = TryGetSubsystemState(engine.Id);
                if (state != null && engine.ClearLaterProgressionSlots(state, elementName, acquisitionLevel, GetSlotLevel, CurrentEnvironment)) {
                    anyChanged = true;
                }
            }
            foreach (var fa in character.feats) {
                if (GetSlotLevel(fa.Slot) <= acquisitionLevel || fa.Choices == null || fa.Choices.Count == 0) {
                    continue;
                }
                var keysToRemove = fa.Choices
                    .Where(kvp => string.Equals(kvp.Value, elementName, StringComparison.OrdinalIgnoreCase))
                    .Select(kvp => kvp.Key)
                    .ToList();
                foreach (var key in keysToRemove) {
                    fa.Choices.Remove(key);
                    anyChanged = true;
                }
            }
            if (anyChanged) {
                CommitMutation();
            }
            return anyChanged;
        }

        public IReadOnlyList<SubsystemElement> GetSwapOutCandidates(int levelIndex, string subsystemId, string slotGroup, string source) {
            if (levelIndex <= 0 || levelIndex >= character.classLevels.Count || string.IsNullOrEmpty(source)) {
                return Array.Empty<SubsystemElement>();
            }
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return Array.Empty<SubsystemElement>();

            var (prevPhysical, prevDynamic) = LevelSnapshotSlicer.DeriveSnapshot(physical, catalog, levelIndex, includeEquipped: false);
            var prevEnv = new SubsystemEnvironment(prevDynamic.Effects, prevDynamic.EquippedItems, prevPhysical.Character, catalog);
            prevPhysical.Character.Subsystems.TryGetValue(engine.Id, out var prevState);
            prevState ??= new SubsystemState();

            var candidates = new List<SubsystemElement>();
            foreach (var slot in engine.GetSlots(prevState, slotGroup, source, null, prevEnv)) {
                if (slot == null || string.IsNullOrEmpty(slot.Element) || slot.GrantSlot == null) continue;
                if (slot.GrantSlot.Kind != SlotKind.Class || !string.Equals(slot.GrantSlot.Source, source, StringComparison.OrdinalIgnoreCase)) continue;
                var elem = engine.GetElement(slot.Element, catalog);
                if (elem != null) {
                    candidates.Add(elem);
                }
            }
            return candidates.AsReadOnly();
        }

        public bool IsSubsystemActive(string subsystemId) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return false;
            return engine.IsActive(TryGetSubsystemState(engine.Id), CurrentEnvironment);
        }

        public IReadOnlyList<string> GetSubsystemActiveSources(string subsystemId) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return Array.Empty<string>();
            return engine.GetActiveSources(CurrentEnvironment);
        }

        public IReadOnlyList<SubsystemSlot> GetSubsystemSlots(string subsystemId, string groupName, string? source = null, int? level = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return Array.Empty<SubsystemSlot>();
            var state = GetOrCreateSubsystemState(engine.Id);
            return engine.GetSlots(state, groupName, source, level, CurrentEnvironment);
        }

        public SubsystemSlot? GetSubsystemSlot(string subsystemId, string groupName, int index, string? source = null, int? level = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return null;
            var state = TryGetSubsystemState(engine.Id) ?? new SubsystemState();
            return engine.GetSlot(state, groupName, index, source, level, CurrentEnvironment);
        }

        public int GetSubsystemSlotCapacity(string subsystemId, string groupName, string? source = null, int? level = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return 0;
            return engine.GetSlotCapacity(groupName, source, level, CurrentEnvironment);
        }

        public int GetSubsystemPoolValue(string subsystemId, string poolId, string? source = null, int? level = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return 0;
            var state = TryGetSubsystemState(engine.Id) ?? new SubsystemState();
            return engine.GetPoolValue(state, poolId, source, level, CurrentEnvironment);
        }

        public int GetSubsystemPoolCapacity(string subsystemId, string poolId, string? source = null, int? level = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return 0;
            return engine.GetPoolCapacity(poolId, source, level, CurrentEnvironment);
        }

        public TimelineRefreshRequirement ExecuteSubsystemVerb(string subsystemId, string verbName, SubsystemTarget? target = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return TimelineRefreshRequirement.None;
            using (BeginBatch()) {
                var state = GetOrCreateSubsystemState(engine.Id);
                var req = engine.ExecuteVerb(state, verbName, target, CurrentEnvironment);
                if (req != TimelineRefreshRequirement.None) {
                    CommitMutation();
                }
                return req;
            }
        }

        public TimelineRefreshRequirement ExecuteSubsystemStep(string subsystemId, SubsystemStep step, SubsystemTarget? target = null) {
            var engine = GetSubsystem(subsystemId);
            if (engine == null) return TimelineRefreshRequirement.None;
            using (BeginBatch()) {
                var state = GetOrCreateSubsystemState(engine.Id);
                var req = engine.ExecuteStep(state, step, target, CurrentEnvironment);
                if (req != TimelineRefreshRequirement.None) {
                    CommitMutation();
                }
                return req;
            }
        }

        public TimelineRefreshRequirement DispatchSubsystemLifecycle(string eventName) {
            if (string.IsNullOrEmpty(eventName)) return TimelineRefreshRequirement.None;
            using (BeginBatch()) {
                var env = CurrentEnvironment;
                TimelineRefreshRequirement highest = TimelineRefreshRequirement.None;
                foreach (var engine in _subsystems.Values) {
                    var state = TryGetSubsystemState(engine.Id);
                    if (state == null || !engine.IsActive(state, env)) continue;
                    var req = engine.DispatchLifecycle(state, eventName, env);
                    if (req > highest) {
                        highest = req;
                    }
                }
                if (highest != TimelineRefreshRequirement.None) {
                    CommitMutation();
                }
                return highest;
            }
        }

        public void AddLevel() {
            character.classLevels.Add(character.classLevels.DefaultIfEmpty(PlayMore35.CharacterChoices.Character.DEFAULT_CLASS).Last());
            CommitMutation(reconcileSlots: true);
        }

        public void RemoveLastLevel() {
            if (character.classLevels.Count == 0) {
                throw new InvalidOperationException("Character has no levels to remove.");
            }
            character.classLevels.RemoveAt(character.classLevels.Count - 1);
            CommitMutation(reconcileSlots: true);
        }

        public virtual ICharacterSession GetSessionAtLevel(int level, bool includeEquipped = false) {
            if (level < 0) {
                throw new ArgumentOutOfRangeException(nameof(level), "Level must be greater than or equal to 0.");
            }
            int maxLevel = character.classLevels.Count;
            if (level > maxLevel) {
                throw new ArgumentOutOfRangeException(nameof(level), $"Level {level} cannot exceed character level {maxLevel}.");
            }

            return _levelSessionCache.GetOrAdd((level, includeEquipped, true), key => {
                var sliced = LevelSnapshotSlicer.Slice(physical, catalog, key.level, key.includeEquipped, includeFeats: true);
                return CreateSnapshotSession(sliced);
            });
        }

        public IReadOnlyList<SubsystemProgressionSlotDescriptor> GetProgressionSlots(int levelIndex) {
            if (levelIndex < 0 || levelIndex >= character.classLevels.Count) {
                return Array.Empty<SubsystemProgressionSlotDescriptor>();
            }

            var resolvedLevel = _classProgression.GetLevel(levelIndex);
            if (resolvedLevel.IsEmpty || resolvedLevel.Slot == null ||
                !_classProgression.TryGetClass(resolvedLevel.BaseClassName, out var chassis) ||
                chassis.Subsystems.Count == 0) {
                return Array.Empty<SubsystemProgressionSlotDescriptor>();
            }

            string className = resolvedLevel.BaseClassName;
            int classLevel = resolvedLevel.ClassLevel;

            var result = new List<SubsystemProgressionSlotDescriptor>();
            int charLevel = levelIndex + 1;
            (PhysicalState Physical, DynamicState Dynamic)? snapL = null;
            (PhysicalState Physical, DynamicState Dynamic)? snapPrev = null;

            foreach (var kvp in chassis.Subsystems) {
                string subsystemId = kvp.Key;
                if (!_classProgression.IsSubsystemUnlocked(className, subsystemId, classLevel)) continue;
                var feature = kvp.Value;
                if (feature.Progression == null || feature.Progression.Count == 0) continue;

                var engine = GetSubsystem(subsystemId);
                var subDef = engine?.Definition ?? catalog.GetSubsystem(subsystemId);
                if (subDef == null) continue;
                engine ??= new SubsystemEngine(subDef);

                snapL ??= LevelSnapshotSlicer.DeriveSnapshot(physical, catalog, charLevel, includeEquipped: false, includeFeats: false);
                snapPrev ??= LevelSnapshotSlicer.DeriveSnapshot(physical, catalog, charLevel - 1, includeEquipped: false, includeFeats: false);

                var envL = new SubsystemEnvironment(snapL.Value.Dynamic.Effects, snapL.Value.Dynamic.EquippedItems, snapL.Value.Physical.Character, catalog);
                var envPrev = new SubsystemEnvironment(snapPrev.Value.Dynamic.Effects, snapPrev.Value.Dynamic.EquippedItems, snapPrev.Value.Physical.Character, catalog);
                var grantKey = ProgressionSlotKey.Class(className, classLevel);

                foreach (var rule in feature.Progression) {
                    if (!subDef.SlotGroups.TryGetValue(rule.SlotGroup, out var groupDef)) continue;

                    int capL = engine.GetSlotCapacity(rule.SlotGroup, className, null, envL);
                    int capPrev = engine.GetSlotCapacity(rule.SlotGroup, className, null, envPrev);
                    int delta = Math.Max(0, capL - capPrev);

                    string label = !string.IsNullOrWhiteSpace(rule.Label)
                        ? rule.Label
                        : (!string.IsNullOrWhiteSpace(groupDef.Name) ? groupDef.Name : rule.SlotGroup);
                    string elementType = !string.IsNullOrWhiteSpace(groupDef.Filter) ? groupDef.Filter! : subsystemId;
                    bool canSwap = rule.SwapLevels != null && rule.SwapLevels.Contains(classLevel);

                    var selected = new List<string>(delta);
                    if (delta > 0) {
                        snapL.Value.Physical.Character.Subsystems.TryGetValue(subsystemId, out var stateL);
                        stateL ??= new SubsystemState();
                        var matchingSlots = engine.GetSlots(stateL, rule.SlotGroup, className, null, envL)
                            .Where(s => s != null && s.GrantSlot != null && s.GrantSlot.Equals(grantKey))
                            .ToList();
                        for (int i = 0; i < delta; i++) {
                            selected.Add(i < matchingSlots.Count ? (matchingSlots[i].Element ?? "") : "");
                        }
                    }

                    var existingSwap = canSwap
                        ? TryGetSubsystemState(subsystemId)?.Swaps.FirstOrDefault(s =>
                            string.Equals(s.SlotGroup, rule.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(s.Source, className, StringComparison.OrdinalIgnoreCase) &&
                            s.ClassLevel == classLevel)
                        : null;

                    result.Add(new SubsystemProgressionSlotDescriptor(
                        subsystemId: subsystemId,
                        slotGroup: rule.SlotGroup,
                        label: label,
                        source: className,
                        elementType: elementType,
                        filter: groupDef.Filter,
                        grantKey: grantKey,
                        slotCount: delta,
                        canSwap: canSwap,
                        selectedElements: selected.AsReadOnly(),
                        swappedOutElement: existingSwap?.OldElement ?? "",
                        swappedInElement: existingSwap?.NewElement ?? ""));
                }
            }

            return result.AsReadOnly();
        }

        public virtual ICharacterSession GetSessionAtLevel(int level, ProgressionSlotKey? validatingSlot) {
            if (validatingSlot == null) {
                return GetSessionAtLevel(level, includeEquipped: false);
            }
            var sliced = LevelSnapshotSlicer.Slice(physical, catalog, level, includeEquipped: false, includeFeats: true, new SnapshotOverlay(validatingSlot));
            return CreateSnapshotSession(sliced);
        }

        ICharacterSession ICharacterSession.GetSessionAtLevel(int level, ProgressionSlotKey? validatingSlot) =>
            GetSessionAtLevel(level, validatingSlot);

        private CharacterSession CreateSnapshotSession(PhysicalState slicedPhysical) {
            var snapSession = new CharacterSession(slicedPhysical.Character, catalog);
            var snapEnv = snapSession.CurrentEnvironment;
            foreach (var engine in snapSession._subsystems.Values) {
                if (snapSession.character.Subsystems.TryGetValue(engine.Id, out var snapState) && snapState != null) {
                    engine.TrimSlotsToCapacity(snapState, snapEnv);
                }
            }
            snapSession.Recalculate();
            return snapSession;
        }
    }
}
