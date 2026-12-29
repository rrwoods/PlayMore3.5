using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Global {
    /// <summary>
    /// Immutable resolved class feature instance at a specific class progression slot.
    /// </summary>
    public sealed class ResolvedClassFeature {
        public ProgressionSlotKey Slot { get; }
        public string BaseClassName { get; }
        public int ClassLevel { get; }
        public ClassFeature Feature { get; }
        public IReadOnlyList<string> CountsAsFeatureIds { get; }
        public string? SourceModificationId { get; }
        public string? SourceModificationName { get; }
        public bool IsFeatureVariant { get; }
        public IReadOnlyList<string> ReplacedFeatureNames { get; }
        public bool CanRestore { get; }
        public bool IsDeferred { get; }
        public ProgressionSlotKey? SourceModificationSlot { get; }

        public ResolvedClassFeature(
            ProgressionSlotKey slot,
            string baseClassName,
            int classLevel,
            ClassFeature feature,
            IEnumerable<string>? countsAsFeatureIds = null,
            string? sourceModificationId = null,
            string? sourceModificationName = null,
            bool isFeatureVariant = false,
            IEnumerable<string>? replacedFeatureNames = null,
            bool canRestore = false,
            bool isDeferred = false,
            ProgressionSlotKey? sourceModificationSlot = null) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            BaseClassName = baseClassName ?? "";
            ClassLevel = classLevel;
            Feature = feature ?? throw new ArgumentNullException(nameof(feature));
            CountsAsFeatureIds = countsAsFeatureIds != null
                ? countsAsFeatureIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly()
                : (IReadOnlyList<string>)Array.Empty<string>();
            SourceModificationId = string.IsNullOrWhiteSpace(sourceModificationId) ? null : sourceModificationId;
            SourceModificationName = string.IsNullOrWhiteSpace(sourceModificationName) ? null : sourceModificationName;
            IsFeatureVariant = isFeatureVariant;
            ReplacedFeatureNames = replacedFeatureNames != null
                ? replacedFeatureNames.Where(n => !string.IsNullOrWhiteSpace(n)).ToList().AsReadOnly()
                : (IReadOnlyList<string>)Array.Empty<string>();
            CanRestore = canRestore;
            IsDeferred = isDeferred;
            SourceModificationSlot = sourceModificationSlot;
        }

        public bool MatchesFeatureId(string? featureId) {
            if (string.IsNullOrWhiteSpace(featureId)) {
                return false;
            }
            if (string.Equals(Feature.Id, featureId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Feature.Name, featureId, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            for (int i = 0; i < CountsAsFeatureIds.Count; i++) {
                if (string.Equals(CountsAsFeatureIds[i], featureId, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Immutable record of an applied non-single-feature (top-strip) class modification at a level.
    /// </summary>
    public sealed class AppliedTopStripModification {
        public ProgressionSlotKey Slot { get; }
        public string ModificationId { get; }
        public string ModificationName { get; }
        public string ReplacedTraitSummary { get; }
        public bool CanRestore { get; }

        public AppliedTopStripModification(
            ProgressionSlotKey slot,
            string modificationId,
            string modificationName,
            string replacedTraitSummary,
            bool canRestore = true) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            ModificationId = modificationId ?? "";
            ModificationName = string.IsNullOrWhiteSpace(modificationName) ? ModificationId : modificationName;
            ReplacedTraitSummary = replacedTraitSummary ?? "";
            CanRestore = canRestore;
        }
    }

    /// <summary>
    /// Immutable resolved per-level class data (Hit Die, skill points, class skills, and active features).
    /// </summary>
    public sealed class ResolvedClassLevel {
        private readonly HashSet<string> _classSkillLookup;

        public int LevelIndex { get; }
        public ProgressionSlotKey? Slot { get; }
        public string BaseClassName { get; }
        public string DisplayName { get; }
        public string? VariantId { get; }
        public string? SubstitutionLevelId { get; }
        public string? SubstitutionLevelName { get; }
        public int ClassLevel { get; }
        public int HitDie { get; }
        public int SkillPoints { get; }
        public IReadOnlyList<string> ClassSkills { get; }
        public IReadOnlyList<ResolvedClassFeature> Features { get; }
        public IReadOnlyList<AppliedTopStripModification> AppliedTopStripModifications { get; }
        public IReadOnlyList<FutureFeatureReservation> ReservedBonusFeatSlots { get; }
        public bool IsEmpty { get; }

        public ResolvedClassLevel(
            int levelIndex,
            ProgressionSlotKey? slot,
            string baseClassName,
            string displayName,
            int classLevel,
            int hitDie,
            int skillPoints,
            IEnumerable<string>? classSkills,
            IEnumerable<ResolvedClassFeature>? features,
            bool isEmpty = false,
            string? variantId = null,
            string? substitutionLevelId = null,
            string? substitutionLevelName = null,
            IEnumerable<AppliedTopStripModification>? appliedTopStripModifications = null,
            IEnumerable<FutureFeatureReservation>? reservedBonusFeatSlots = null) {
            LevelIndex = levelIndex;
            Slot = slot;
            BaseClassName = baseClassName ?? "";
            DisplayName = displayName ?? "";
            VariantId = string.IsNullOrWhiteSpace(variantId) ? null : variantId;
            SubstitutionLevelId = string.IsNullOrWhiteSpace(substitutionLevelId) ? null : substitutionLevelId;
            SubstitutionLevelName = string.IsNullOrWhiteSpace(substitutionLevelName) ? null : substitutionLevelName;
            ClassLevel = classLevel;
            HitDie = hitDie;
            SkillPoints = skillPoints;
            var skillsList = classSkills != null
                ? classSkills.Where(s => !string.IsNullOrWhiteSpace(s)).ToList()
                : new List<string>();
            ClassSkills = skillsList.AsReadOnly();
            _classSkillLookup = new HashSet<string>(skillsList, StringComparer.OrdinalIgnoreCase);
            Features = features != null
                ? features.Where(f => f != null).ToList().AsReadOnly()
                : (IReadOnlyList<ResolvedClassFeature>)Array.Empty<ResolvedClassFeature>();
            AppliedTopStripModifications = appliedTopStripModifications != null
                ? appliedTopStripModifications.Where(m => m != null).ToList().AsReadOnly()
                : (IReadOnlyList<AppliedTopStripModification>)Array.Empty<AppliedTopStripModification>();
            ReservedBonusFeatSlots = reservedBonusFeatSlots != null
                ? reservedBonusFeatSlots.Where(r => r != null).ToList().AsReadOnly()
                : (IReadOnlyList<FutureFeatureReservation>)Array.Empty<FutureFeatureReservation>();
            IsEmpty = isEmpty;
        }

        public static ResolvedClassLevel Empty(int levelIndex, string? baseClassName = null) =>
            new ResolvedClassLevel(
                levelIndex: levelIndex,
                slot: null,
                baseClassName: baseClassName ?? "",
                displayName: "",
                classLevel: 0,
                hitDie: 0,
                skillPoints: 0,
                classSkills: Array.Empty<string>(),
                features: Array.Empty<ResolvedClassFeature>(),
                isEmpty: true);

        public bool HasClassSkill(string? skill) {
            if (string.IsNullOrWhiteSpace(skill)) {
                return false;
            }
            return _classSkillLookup.Contains(skill!);
        }
    }

    /// <summary>
    /// Immutable effective per-class chassis preserving canonical base class identity.
    /// </summary>
    public sealed class ResolvedClassChassis {
        private readonly HashSet<string> _unlockedSubsystems;

        public string BaseClassName { get; }
        public string DisplayName { get; }
        public string? VariantId { get; }
        public int LevelCount { get; }
        public int HitDie { get; }
        public int SkillPoints { get; }
        public IReadOnlyList<string> ClassSkills { get; }
        public CharacterClass.BonusProgression BaseAttackBonus { get; }
        public CharacterClass.BonusProgression BaseFortSave { get; }
        public CharacterClass.BonusProgression BaseRefSave { get; }
        public CharacterClass.BonusProgression BaseWillSave { get; }
        public IReadOnlyList<AttackMatcher> WeaponProficiencies { get; }
        public IReadOnlyList<Armor.WeightCategory> ArmorProficiencies { get; }
        public IReadOnlyList<bool> ShieldProficiencies { get; }
        public IReadOnlyList<string> ExoticShieldProficiencies { get; }
        public IReadOnlyList<Statistic> NewStats { get; }
        public IReadOnlyDictionary<string, SubsystemFeature> Subsystems { get; }

        public ResolvedClassChassis(
            string baseClassName,
            string displayName,
            int levelCount,
            int hitDie,
            int skillPoints,
            IEnumerable<string>? classSkills,
            CharacterClass.BonusProgression baseAttackBonus,
            CharacterClass.BonusProgression baseFortSave,
            CharacterClass.BonusProgression baseRefSave,
            CharacterClass.BonusProgression baseWillSave,
            IEnumerable<AttackMatcher>? weaponProficiencies,
            IEnumerable<Armor.WeightCategory>? armorProficiencies,
            IEnumerable<bool>? shieldProficiencies,
            IEnumerable<string>? exoticShieldProficiencies,
            IEnumerable<Statistic>? newStats,
            IDictionary<string, SubsystemFeature>? subsystems,
            IEnumerable<string>? unlockedSubsystems,
            string? variantId = null) {
            BaseClassName = baseClassName ?? "";
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? BaseClassName : displayName;
            VariantId = string.IsNullOrWhiteSpace(variantId) ? null : variantId;
            LevelCount = levelCount;
            HitDie = hitDie;
            SkillPoints = skillPoints;
            ClassSkills = (classSkills ?? Array.Empty<string>()).ToList().AsReadOnly();
            BaseAttackBonus = baseAttackBonus;
            BaseFortSave = baseFortSave;
            BaseRefSave = baseRefSave;
            BaseWillSave = baseWillSave;
            WeaponProficiencies = (weaponProficiencies ?? Array.Empty<AttackMatcher>()).ToList().AsReadOnly();
            ArmorProficiencies = (armorProficiencies ?? Array.Empty<Armor.WeightCategory>()).ToList().AsReadOnly();
            ShieldProficiencies = (shieldProficiencies ?? Array.Empty<bool>()).ToList().AsReadOnly();
            ExoticShieldProficiencies = (exoticShieldProficiencies ?? Array.Empty<string>()).ToList().AsReadOnly();
            NewStats = (newStats ?? Array.Empty<Statistic>()).ToList().AsReadOnly();
            var subMap = new Dictionary<string, SubsystemFeature>(StringComparer.OrdinalIgnoreCase);
            if (subsystems != null) {
                foreach (var kvp in subsystems) {
                    subMap[kvp.Key] = kvp.Value;
                }
            }
            Subsystems = new ReadOnlyDictionary<string, SubsystemFeature>(subMap);
            _unlockedSubsystems = new HashSet<string>(
                unlockedSubsystems ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);
        }

        public bool IsSubsystemUnlocked(string? subsystemId) {
            if (string.IsNullOrWhiteSpace(subsystemId)) {
                return false;
            }
            return Subsystems.ContainsKey(subsystemId!) && _unlockedSubsystems.Contains(subsystemId!);
        }
    }

    /// <summary>
    /// Immutable record of a future-level feature trade reservation.
    /// </summary>
    public sealed class FutureFeatureReservation {
        public string BaseClassName { get; }
        public int TargetClassLevel { get; }
        public string FeatureId { get; }
        public string SourceModificationId { get; }
        public string SourceModificationName { get; }
        public ProgressionSlotKey SourceSlot { get; }
        public IReadOnlyList<ClassFeature> AddsFeatures { get; }

        public FutureFeatureReservation(
            string baseClassName,
            int targetClassLevel,
            string featureId,
            string sourceModificationId,
            ProgressionSlotKey sourceSlot,
            string? sourceModificationName = null,
            IEnumerable<ClassFeature>? addsFeatures = null) {
            BaseClassName = baseClassName ?? "";
            TargetClassLevel = targetClassLevel;
            FeatureId = featureId ?? "";
            SourceModificationId = sourceModificationId ?? "";
            SourceModificationName = string.IsNullOrWhiteSpace(sourceModificationName) ? SourceModificationId : sourceModificationName!;
            SourceSlot = sourceSlot ?? throw new ArgumentNullException(nameof(sourceSlot));
            AddsFeatures = (addsFeatures ?? Array.Empty<ClassFeature>())
                .Where(f => f != null)
                .ToList()
                .AsReadOnly();
        }
    }

    public enum InvalidatedModificationKind {
        SubstitutionLevel,
        FeatureModification
    }

    /// <summary>
    /// Immutable record of a class modification invalidated during resolution for auto-pruning.
    /// </summary>
    public sealed class InvalidatedClassModification {
        public ProgressionSlotKey Slot { get; }
        public string ModificationId { get; }
        public string Reason { get; }
        public InvalidatedModificationKind Kind { get; }

        public InvalidatedClassModification(
            ProgressionSlotKey slot,
            string modificationId,
            string reason,
            InvalidatedModificationKind kind = InvalidatedModificationKind.SubstitutionLevel) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            ModificationId = modificationId ?? "";
            Reason = reason ?? "";
            Kind = kind;
        }
    }

    /// <summary>
    /// Immutable whole-cloth resolution of a character's class progression.
    /// </summary>
    public sealed class ResolvedClassProgression {
        public static ResolvedClassProgression Empty { get; } = new ResolvedClassProgression(
            new Dictionary<string, ResolvedClassChassis>(StringComparer.OrdinalIgnoreCase),
            Array.Empty<ResolvedClassLevel>(),
            Array.Empty<FutureFeatureReservation>(),
            Array.Empty<InvalidatedClassModification>());

        public IReadOnlyDictionary<string, ResolvedClassChassis> Classes { get; }
        public IReadOnlyList<ResolvedClassLevel> Levels { get; }
        public IReadOnlyList<FutureFeatureReservation> ActiveReservations { get; }
        public IReadOnlyList<InvalidatedClassModification> InvalidatedEntries { get; }

        public ResolvedClassProgression(
            IDictionary<string, ResolvedClassChassis> classes,
            IEnumerable<ResolvedClassLevel> levels,
            IEnumerable<FutureFeatureReservation>? activeReservations = null,
            IEnumerable<InvalidatedClassModification>? invalidatedEntries = null) {
            var classMap = new Dictionary<string, ResolvedClassChassis>(StringComparer.OrdinalIgnoreCase);
            if (classes != null) {
                foreach (var kvp in classes) {
                    classMap[kvp.Key] = kvp.Value;
                }
            }
            Classes = new ReadOnlyDictionary<string, ResolvedClassChassis>(classMap);
            Levels = (levels ?? Array.Empty<ResolvedClassLevel>()).ToList().AsReadOnly();
            ActiveReservations = (activeReservations ?? Array.Empty<FutureFeatureReservation>()).ToList().AsReadOnly();
            InvalidatedEntries = (invalidatedEntries ?? Array.Empty<InvalidatedClassModification>()).ToList().AsReadOnly();
        }

        public ResolvedClassLevel GetLevel(int levelIndex) {
            if (levelIndex < 0 || levelIndex >= Levels.Count) {
                return ResolvedClassLevel.Empty(levelIndex);
            }
            return Levels[levelIndex];
        }

        public bool TryGetClass(string? baseClassName, [NotNullWhen(true)] out ResolvedClassChassis? chassis) {
            if (string.IsNullOrWhiteSpace(baseClassName)) {
                chassis = null;
                return false;
            }
            return Classes.TryGetValue(baseClassName!, out chassis);
        }

        public bool HasFeature(string? featureId, int? upToCharacterLevel = null) {
            if (string.IsNullOrWhiteSpace(featureId)) {
                return false;
            }
            int limit = upToCharacterLevel.HasValue
                ? Math.Min(upToCharacterLevel.Value, Levels.Count)
                : Levels.Count;
            for (int i = 0; i < limit; i++) {
                var level = Levels[i];
                for (int j = 0; j < level.Features.Count; j++) {
                    if (level.Features[j].MatchesFeatureId(featureId)) {
                        return true;
                    }
                }
            }
            return false;
        }

        public IReadOnlyList<(int CharacterLevel, ProgressionSlotKey Slot)> GetClassBonusFeatSlots() {
            var result = new List<(int CharacterLevel, ProgressionSlotKey Slot)>();
            for (int i = 0; i < Levels.Count; i++) {
                var level = Levels[i];
                if (level.IsEmpty || level.Slot == null) {
                    continue;
                }
                if (level.Features.Any(f => f.Feature.BonusFeat)) {
                    result.Add((level.LevelIndex + 1, level.Slot));
                }
            }
            return result.AsReadOnly();
        }

        public bool IsSubsystemUnlocked(string? baseClassName, string? subsystemId, int upToClassLevel) {
            if (string.IsNullOrWhiteSpace(baseClassName) || string.IsNullOrWhiteSpace(subsystemId) || upToClassLevel <= 0) {
                return false;
            }
            if (!TryGetClass(baseClassName, out var chassis) || !chassis.Subsystems.ContainsKey(subsystemId!)) {
                return false;
            }
            for (int i = 0; i < Levels.Count; i++) {
                var level = Levels[i];
                if (level.IsEmpty ||
                    level.ClassLevel > upToClassLevel ||
                    !string.Equals(level.BaseClassName, chassis.BaseClassName, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                for (int j = 0; j < level.Features.Count; j++) {
                    if (level.Features[j].Feature.Subsystems.Any(s =>
                        string.Equals(s, subsystemId, StringComparison.OrdinalIgnoreCase))) {
                        return true;
                    }
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Immutable domain eligibility options for class modifications at a specific character level.
    /// </summary>
    public sealed class LevelModificationOptions {
        public static LevelModificationOptions Empty() =>
            new LevelModificationOptions(
                baseClassName: "",
                classLevel: 0,
                activeVariantId: null,
                activeVariantName: null,
                isLockedToVariant: false,
                eligibleVariants: Array.Empty<ClassVariant>(),
                activeSubstitutionLevelId: null,
                activeSubstitutionLevelName: null,
                eligibleSubstitutionLevels: Array.Empty<SubstitutionLevelSet>());

        public string BaseClassName { get; }
        public int ClassLevel { get; }
        public string? ActiveVariantId { get; }
        public string? ActiveVariantName { get; }
        public bool IsLockedToVariant { get; }
        public IReadOnlyList<ClassVariant> EligibleVariants { get; }
        public string? ActiveSubstitutionLevelId { get; }
        public string? ActiveSubstitutionLevelName { get; }
        public IReadOnlyList<SubstitutionLevelSet> EligibleSubstitutionLevels { get; }
        public IReadOnlyList<FeatureModification> TopStripEligible { get; }
        public IReadOnlyDictionary<string, IReadOnlyList<FeatureModification>> PerFeatureEligible { get; }
        public IReadOnlyList<FutureFeatureReservation> ReservedFutureTrades { get; }

        public LevelModificationOptions(
            string baseClassName,
            int classLevel,
            string? activeVariantId,
            string? activeVariantName,
            bool isLockedToVariant,
            IEnumerable<ClassVariant>? eligibleVariants,
            string? activeSubstitutionLevelId = null,
            string? activeSubstitutionLevelName = null,
            IEnumerable<SubstitutionLevelSet>? eligibleSubstitutionLevels = null,
            IDictionary<string, IReadOnlyList<FeatureModification>>? perFeatureEligible = null,
            IEnumerable<FeatureModification>? topStripEligible = null,
            IEnumerable<FutureFeatureReservation>? reservedFutureTrades = null) {
            BaseClassName = baseClassName ?? "";
            ClassLevel = classLevel;
            ActiveVariantId = string.IsNullOrWhiteSpace(activeVariantId) ? null : activeVariantId;
            ActiveVariantName = string.IsNullOrWhiteSpace(activeVariantName) ? null : activeVariantName;
            IsLockedToVariant = isLockedToVariant;
            EligibleVariants = (eligibleVariants ?? Array.Empty<ClassVariant>()).ToList().AsReadOnly();
            ActiveSubstitutionLevelId = string.IsNullOrWhiteSpace(activeSubstitutionLevelId) ? null : activeSubstitutionLevelId;
            ActiveSubstitutionLevelName = string.IsNullOrWhiteSpace(activeSubstitutionLevelName) ? null : activeSubstitutionLevelName;
            EligibleSubstitutionLevels = (eligibleSubstitutionLevels ?? Array.Empty<SubstitutionLevelSet>()).ToList().AsReadOnly();
            TopStripEligible = (topStripEligible ?? Array.Empty<FeatureModification>()).ToList().AsReadOnly();
            var perFeatureMap = new Dictionary<string, IReadOnlyList<FeatureModification>>(StringComparer.OrdinalIgnoreCase);
            if (perFeatureEligible != null) {
                foreach (var kvp in perFeatureEligible) {
                    perFeatureMap[kvp.Key] = kvp.Value;
                }
            }
            PerFeatureEligible = new ReadOnlyDictionary<string, IReadOnlyList<FeatureModification>>(perFeatureMap);
            ReservedFutureTrades = (reservedFutureTrades ?? Array.Empty<FutureFeatureReservation>()).ToList().AsReadOnly();
        }
    }

    /// <summary>
    /// Concrete, acyclic resolver for class progression and modifications over Character and IRulesCatalog.
    /// </summary>
    public static class ClassModificationResolver {
        public static ResolvedClassProgression Resolve(Character? character, IRulesCatalog? catalog) {
            if (character == null || catalog == null || character.classLevels.Count == 0) {
                return ResolvedClassProgression.Empty;
            }

            var resolvedLevels = new List<ResolvedClassLevel>(character.classLevels.Count);
            var classCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var classDefs = new Dictionary<string, CharacterClass>(StringComparer.OrdinalIgnoreCase);
            var activeVariants = new Dictionary<string, ClassVariant?>(StringComparer.OrdinalIgnoreCase);
            var effectiveSkillsByClass = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
            var effectiveProfsByClass = new Dictionary<string, ClassProficiencyState>(StringComparer.OrdinalIgnoreCase);
            var unlockedSubsystemsByClass = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var activeReservations = new List<FutureFeatureReservation>();
            var reservationLookup = new Dictionary<string, FutureFeatureReservation>(StringComparer.OrdinalIgnoreCase);
            var invalidatedEntries = new List<InvalidatedClassModification>();
            var visitedSlots = new HashSet<ProgressionSlotKey>();

            for (int levelIndex = 0; levelIndex < character.classLevels.Count; levelIndex++) {
                string rawClassName = character.classLevels[levelIndex] ?? "";
                if (string.IsNullOrWhiteSpace(rawClassName)) {
                    resolvedLevels.Add(ResolvedClassLevel.Empty(levelIndex, rawClassName));
                    continue;
                }

                if (!catalog.TryGetClass(rawClassName, out var cls)) {
                    if (string.Equals(rawClassName, Character.DEFAULT_CLASS, StringComparison.OrdinalIgnoreCase)) {
                        resolvedLevels.Add(ResolvedClassLevel.Empty(levelIndex, rawClassName));
                        continue;
                    }
                    cls = catalog.GetClass(rawClassName);
                }

                string canonicalName = !string.IsNullOrWhiteSpace(cls.Name) ? cls.Name : rawClassName;
                classCounts.TryGetValue(canonicalName, out int prevCount);
                int classLevel = prevCount + 1;
                classCounts[canonicalName] = classLevel;
                classDefs[canonicalName] = cls;

                if (!activeVariants.TryGetValue(canonicalName, out var variant)) {
                    variant = ResolveActiveVariant(character, catalog, canonicalName);
                    activeVariants[canonicalName] = variant;
                }

                if (!effectiveSkillsByClass.TryGetValue(canonicalName, out var effectiveSkills)) {
                    effectiveSkills = ComputeEffectiveClassSkills(cls.ClassSkills, variant);
                    effectiveSkillsByClass[canonicalName] = effectiveSkills;
                }

                if (!effectiveProfsByClass.TryGetValue(canonicalName, out var profState)) {
                    profState = new ClassProficiencyState(
                        variant?.ArmorProficiencies ?? cls.ArmorProficiencies,
                        variant?.ShieldProficiencies ?? cls.ShieldProficiencies,
                        variant?.ExoticShieldProficiencies ?? cls.ExoticShieldProficiencies);
                    effectiveProfsByClass[canonicalName] = profState;
                }

                if (!unlockedSubsystemsByClass.TryGetValue(canonicalName, out var unlockedSet)) {
                    unlockedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    unlockedSubsystemsByClass[canonicalName] = unlockedSet;
                }

                string displayName = variant != null ? variant.Name : canonicalName;
                int hitDie = variant?.HitDie ?? cls.HitDie;
                int skillPoints = variant?.SkillPoints ?? cls.SkillPoints;

                var slot = ProgressionSlotKey.Class(canonicalName, classLevel);
                visitedSlots.Add(slot);

                SubstitutionLevelSet? activeSubSet = null;
                SubstitutionLevelEntry? activeSubEntry = null;
                if (character.substitutionLevels != null &&
                    character.substitutionLevels.TryGetValue(slot, out var subId) &&
                    !string.IsNullOrWhiteSpace(subId)) {
                    if (variant != null) {
                        invalidatedEntries.Add(new InvalidatedClassModification(
                            slot,
                            subId,
                            $"Substitution level '{subId}' cannot be used on class variant '{variant.Name}'."));
                    } else if (!catalog.TryGetSubstitutionLevel(subId, out var candidateSet) ||
                               !string.Equals(candidateSet.BaseClass, canonicalName, StringComparison.OrdinalIgnoreCase) ||
                               !candidateSet.TryGetLevel(classLevel, out var candidateEntry)) {
                        invalidatedEntries.Add(new InvalidatedClassModification(
                            slot,
                            subId,
                            $"Substitution level '{subId}' is not valid for {canonicalName} {classLevel}."));
                    } else {
                        activeSubSet = candidateSet;
                        activeSubEntry = candidateEntry;
                    }
                }

                if (activeSubEntry != null) {
                    if (activeSubEntry.HitDie.HasValue) {
                        hitDie = activeSubEntry.HitDie.Value;
                    }
                    if (activeSubEntry.SkillPoints.HasValue) {
                        skillPoints = activeSubEntry.SkillPoints.Value;
                    }
                }

                IReadOnlyList<string> levelSkills = activeSubEntry != null
                    ? ApplySkillDelta(effectiveSkills, activeSubEntry.AddClassSkills, activeSubEntry.RemoveClassSkills)
                    : effectiveSkills;

                var levelFeatures = BuildEffectiveLevelFeatures(
                    cls, variant, activeSubEntry, canonicalName, classLevel, slot);
                var appliedTopStrip = new List<AppliedTopStripModification>();
                var reservedBonusFeatSlots = new List<FutureFeatureReservation>();

                // Apply deferred future-level removals/replacements registered by earlier levels
                ApplyDeferredReservationsForLevel(
                    canonicalName,
                    classLevel,
                    slot,
                    levelFeatures,
                    activeReservations,
                    reservedBonusFeatSlots,
                    invalidatedEntries);

                // Stage 3 (ACFs, iterative in selection order) & Stage 4 (CFVs, afterward)
                ApplySlotFeatureModifications(
                    character,
                    catalog,
                    slot,
                    canonicalName,
                    classLevel,
                    levelFeatures,
                    profState,
                    ref levelSkills,
                    effectiveSkillsByClass,
                    appliedTopStrip,
                    activeReservations,
                    reservationLookup,
                    invalidatedEntries);

                foreach (var resolvedFeature in levelFeatures) {
                    foreach (var subsystemId in resolvedFeature.Feature.Subsystems) {
                        if (!string.IsNullOrWhiteSpace(subsystemId)) {
                            unlockedSet.Add(subsystemId);
                        }
                    }
                }

                resolvedLevels.Add(new ResolvedClassLevel(
                    levelIndex: levelIndex,
                    slot: slot,
                    baseClassName: canonicalName,
                    displayName: displayName,
                    classLevel: classLevel,
                    hitDie: hitDie,
                    skillPoints: skillPoints,
                    classSkills: levelSkills,
                    features: levelFeatures,
                    isEmpty: false,
                    variantId: variant?.Id,
                    substitutionLevelId: activeSubSet?.Id,
                    substitutionLevelName: activeSubSet?.Name,
                    appliedTopStripModifications: appliedTopStrip,
                    reservedBonusFeatSlots: reservedBonusFeatSlots));
            }

            if (character.substitutionLevels != null) {
                foreach (var kvp in character.substitutionLevels) {
                    if (!visitedSlots.Contains(kvp.Key)) {
                        invalidatedEntries.Add(new InvalidatedClassModification(
                            kvp.Key,
                            kvp.Value ?? "",
                            $"Substitution level slot '{kvp.Key}' is no longer present in class progression.",
                            InvalidatedModificationKind.SubstitutionLevel));
                    }
                }
            }

            if (character.featureModifications != null) {
                foreach (var assignment in character.featureModifications) {
                    if (assignment == null) continue;
                    if (!visitedSlots.Contains(assignment.Slot)) {
                        invalidatedEntries.Add(new InvalidatedClassModification(
                            assignment.Slot,
                            assignment.ModificationId,
                            $"Feature modification slot '{assignment.Slot}' is no longer present in class progression.",
                            InvalidatedModificationKind.FeatureModification));
                    }
                }
            }

            var resolvedClasses = new Dictionary<string, ResolvedClassChassis>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in classCounts) {
                string canonicalName = kvp.Key;
                int levelCount = kvp.Value;
                CharacterClass cls = classDefs[canonicalName];
                activeVariants.TryGetValue(canonicalName, out var variant);
                effectiveSkillsByClass.TryGetValue(canonicalName, out var effectiveSkills);
                effectiveProfsByClass.TryGetValue(canonicalName, out var profState);
                unlockedSubsystemsByClass.TryGetValue(canonicalName, out var unlockedSet);

                resolvedClasses[canonicalName] = new ResolvedClassChassis(
                    baseClassName: canonicalName,
                    displayName: variant != null ? variant.Name : canonicalName,
                    levelCount: levelCount,
                    hitDie: variant?.HitDie ?? cls.HitDie,
                    skillPoints: variant?.SkillPoints ?? cls.SkillPoints,
                    classSkills: effectiveSkills ?? cls.ClassSkills,
                    baseAttackBonus: variant?.BaseAttackBonus ?? cls.BaseAttackBonus,
                    baseFortSave: variant?.BaseFortSave ?? cls.BaseFortSave,
                    baseRefSave: variant?.BaseRefSave ?? cls.BaseRefSave,
                    baseWillSave: variant?.BaseWillSave ?? cls.BaseWillSave,
                    weaponProficiencies: variant?.WeaponProficiencies ?? cls.WeaponProficiencies,
                    armorProficiencies: profState != null ? profState.Armor : (variant?.ArmorProficiencies ?? cls.ArmorProficiencies),
                    shieldProficiencies: profState != null ? profState.Shields : (variant?.ShieldProficiencies ?? cls.ShieldProficiencies),
                    exoticShieldProficiencies: profState != null ? profState.ExoticShields : (variant?.ExoticShieldProficiencies ?? cls.ExoticShieldProficiencies),
                    newStats: cls.NewStats,
                    subsystems: cls.Subsystems,
                    unlockedSubsystems: unlockedSet,
                    variantId: variant?.Id);
            }

            return new ResolvedClassProgression(
                resolvedClasses,
                resolvedLevels,
                activeReservations,
                invalidatedEntries);
        }

        public static LevelModificationOptions GetLevelOptions(
            Character? character,
            IRulesCatalog? catalog,
            ResolvedClassProgression? progression,
            int levelIndex) {
            if (character == null || catalog == null || progression == null) {
                return LevelModificationOptions.Empty();
            }
            var level = progression.GetLevel(levelIndex);
            if (level.IsEmpty || string.IsNullOrWhiteSpace(level.BaseClassName) || level.ClassLevel <= 0) {
                return LevelModificationOptions.Empty();
            }

            string? activeVariantId = level.VariantId;
            string? activeVariantName = !string.IsNullOrWhiteSpace(activeVariantId) ? level.DisplayName : null;
            bool isLockedToVariant = level.ClassLevel > 1 && !string.IsNullOrWhiteSpace(activeVariantId);

            IReadOnlyList<ClassVariant> eligibleVariants = level.ClassLevel == 1
                ? catalog.GetClassVariantsForClass(level.BaseClassName)
                : Array.Empty<ClassVariant>();

            IReadOnlyList<SubstitutionLevelSet> eligibleSubLevels = isLockedToVariant
                ? Array.Empty<SubstitutionLevelSet>()
                : catalog.GetSubstitutionLevelsForClassAtLevel(level.BaseClassName, level.ClassLevel);

            progression.TryGetClass(level.BaseClassName, out var chassis);
            var perFeatureEligible = ComputePerFeatureEligible(character, catalog, level, chassis, progression.ActiveReservations);
            var topStripEligible = ComputeTopStripEligible(character, catalog, level, chassis, progression.ActiveReservations);
            var reservedAtLevel = progression.ActiveReservations
                .Where(r => string.Equals(r.BaseClassName, level.BaseClassName, StringComparison.OrdinalIgnoreCase) &&
                            r.TargetClassLevel == level.ClassLevel)
                .ToList();

            return new LevelModificationOptions(
                baseClassName: level.BaseClassName,
                classLevel: level.ClassLevel,
                activeVariantId: activeVariantId,
                activeVariantName: activeVariantName,
                isLockedToVariant: isLockedToVariant,
                eligibleVariants: eligibleVariants,
                activeSubstitutionLevelId: level.SubstitutionLevelId,
                activeSubstitutionLevelName: level.SubstitutionLevelName,
                eligibleSubstitutionLevels: eligibleSubLevels,
                perFeatureEligible: perFeatureEligible,
                topStripEligible: topStripEligible,
                reservedFutureTrades: reservedAtLevel);
        }

        private static ClassVariant? ResolveActiveVariant(Character character, IRulesCatalog catalog, string canonicalBaseClass) {
            if (character.classVariants == null || character.classVariants.Count == 0) {
                return null;
            }
            string? variantId = null;
            if (!character.classVariants.TryGetValue(canonicalBaseClass, out variantId)) {
                foreach (var kvp in character.classVariants) {
                    if (string.Equals(kvp.Key, canonicalBaseClass, StringComparison.OrdinalIgnoreCase)) {
                        variantId = kvp.Value;
                        break;
                    }
                }
            }
            if (string.IsNullOrWhiteSpace(variantId)) {
                return null;
            }
            if (catalog.TryGetClassVariant(variantId!, out var variant) &&
                string.Equals(variant.BaseClass, canonicalBaseClass, StringComparison.OrdinalIgnoreCase)) {
                return variant;
            }
            return null;
        }

        private static IReadOnlyList<string> ComputeEffectiveClassSkills(IEnumerable<string> baseSkills, ClassVariant? variant) {
            return ApplySkillDelta(baseSkills, variant?.AddClassSkills, variant?.RemoveClassSkills);
        }

        private static IReadOnlyList<string> ApplySkillDelta(
            IEnumerable<string> baseSkills,
            IReadOnlyList<string>? addSkills,
            IReadOnlyList<string>? removeSkills) {
            var skills = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string>? removed = null;
            if (removeSkills != null && removeSkills.Count > 0) {
                removed = new HashSet<string>(removeSkills, StringComparer.OrdinalIgnoreCase);
            }

            foreach (var skill in baseSkills) {
                if (string.IsNullOrWhiteSpace(skill)) continue;
                if (removed != null && removed.Contains(skill)) continue;
                if (seen.Add(skill)) {
                    skills.Add(skill);
                }
            }

            if (addSkills != null) {
                foreach (var skill in addSkills) {
                    if (string.IsNullOrWhiteSpace(skill)) continue;
                    if (seen.Add(skill)) {
                        skills.Add(skill);
                    }
                }
            }

            return skills.AsReadOnly();
        }

        private static Dictionary<string, IReadOnlyList<FeatureModification>> ComputePerFeatureEligible(
            Character character,
            IRulesCatalog catalog,
            ResolvedClassLevel level,
            ResolvedClassChassis? chassis,
            IReadOnlyList<FutureFeatureReservation> activeReservations) {
            var result = new Dictionary<string, IReadOnlyList<FeatureModification>>(StringComparer.OrdinalIgnoreCase);
            if (level.Slot == null || level.Features.Count == 0) {
                return result;
            }

            var appliedIdsAtSlot = CollectAppliedModificationIdsAtSlot(character, level.Slot);
            var candidates = catalog.GetFeatureModificationsForClassAtLevel(level.BaseClassName, level.ClassLevel);
            if (candidates.Count == 0) {
                return result;
            }

            var eligibleByFeature = new Dictionary<string, List<FeatureModification>>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in candidates) {
                if (appliedIdsAtSlot.Contains(mod.Id)) {
                    continue;
                }
                if (mod.IsTopStripTrade) {
                    continue;
                }
                if (!AreTraitTargetsAvailable(mod, chassis, level.ClassSkills)) {
                    continue;
                }
                if (!AreDeferredTargetsUnreserved(mod, level.BaseClassName, activeReservations)) {
                    continue;
                }
                if (!AreAllFeatureTargetsAvailable(level.Features, mod, out var matchedFeatureIds)) {
                    continue;
                }
                foreach (var featureId in matchedFeatureIds) {
                    if (!eligibleByFeature.TryGetValue(featureId, out var list)) {
                        list = new List<FeatureModification>();
                        eligibleByFeature[featureId] = list;
                    }
                    if (!list.Any(existing => string.Equals(existing.Id, mod.Id, StringComparison.OrdinalIgnoreCase))) {
                        list.Add(mod);
                    }
                }
            }

            foreach (var kvp in eligibleByFeature) {
                if (kvp.Value.Count > 0) {
                    result[kvp.Key] = kvp.Value.AsReadOnly();
                }
            }

            return result;
        }

        private static IReadOnlyList<FeatureModification> ComputeTopStripEligible(
            Character character,
            IRulesCatalog catalog,
            ResolvedClassLevel level,
            ResolvedClassChassis? chassis,
            IReadOnlyList<FutureFeatureReservation> activeReservations) {
            if (level.Slot == null) {
                return Array.Empty<FeatureModification>();
            }

            var appliedIdsAtSlot = CollectAppliedModificationIdsAtSlot(character, level.Slot);
            var candidates = catalog.GetFeatureModificationsForClassAtLevel(level.BaseClassName, level.ClassLevel);
            if (candidates.Count == 0) {
                return Array.Empty<FeatureModification>();
            }

            var eligible = new List<FeatureModification>();
            foreach (var mod in candidates) {
                if (appliedIdsAtSlot.Contains(mod.Id)) {
                    continue;
                }
                if (!mod.IsTopStripTrade) {
                    continue;
                }
                if (!AreTraitTargetsAvailable(mod, chassis, level.ClassSkills)) {
                    continue;
                }
                if (!AreDeferredTargetsUnreserved(mod, level.BaseClassName, activeReservations)) {
                    continue;
                }
                eligible.Add(mod);
            }

            return eligible.AsReadOnly();
        }

        private static bool AreDeferredTargetsUnreserved(
            FeatureModification mod,
            string baseClassName,
            IReadOnlyList<FutureFeatureReservation> activeReservations) {
            if (mod.DeferredReplacements.Count == 0 || activeReservations.Count == 0) {
                return true;
            }
            foreach (var deferred in mod.DeferredReplacements) {
                for (int i = 0; i < activeReservations.Count; i++) {
                    var res = activeReservations[i];
                    if (res.TargetClassLevel == deferred.TargetClassLevel &&
                        string.Equals(res.BaseClassName, baseClassName, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(res.FeatureId, deferred.ReplacesFeature, StringComparison.OrdinalIgnoreCase)) {
                        return false;
                    }
                }
            }
            return true;
        }

        private static string MakeReservationKey(string baseClassName, int targetClassLevel, string featureId) {
            return $"{baseClassName}|{targetClassLevel}|{featureId}";
        }

        private static void ApplyDeferredReservationsForLevel(
            string canonicalName,
            int classLevel,
            ProgressionSlotKey slot,
            List<ResolvedClassFeature> levelFeatures,
            List<FutureFeatureReservation> activeReservations,
            List<FutureFeatureReservation> reservedBonusFeatSlots,
            List<InvalidatedClassModification> invalidatedEntries) {
            if (activeReservations.Count == 0) {
                return;
            }
            foreach (var res in activeReservations) {
                if (res.TargetClassLevel != classLevel ||
                    !string.Equals(res.BaseClassName, canonicalName, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                int matchIdx = -1;
                for (int i = 0; i < levelFeatures.Count; i++) {
                    if (MatchesDirectFeature(levelFeatures[i].Feature, res.FeatureId)) {
                        matchIdx = i;
                        break;
                    }
                }
                if (matchIdx < 0) {
                    bool alreadyInvalidated = invalidatedEntries.Any(e =>
                        e.Kind == InvalidatedModificationKind.FeatureModification &&
                        e.Slot.Equals(res.SourceSlot) &&
                        string.Equals(e.ModificationId, res.SourceModificationId, StringComparison.OrdinalIgnoreCase));
                    if (!alreadyInvalidated) {
                        invalidatedEntries.Add(new InvalidatedClassModification(
                            res.SourceSlot,
                            res.SourceModificationId,
                            $"Feature modification '{res.SourceModificationName}' requires future feature '{res.FeatureId}' at {canonicalName} {classLevel}, which is no longer available.",
                            InvalidatedModificationKind.FeatureModification));
                    }
                    continue;
                }

                var replaced = levelFeatures[matchIdx];
                string replacedDisplayName = !string.IsNullOrWhiteSpace(replaced.Feature.Name)
                    ? replaced.Feature.Name
                    : replaced.Feature.Id;
                bool wasBonusFeat = replaced.Feature.BonusFeat;
                levelFeatures.RemoveAt(matchIdx);

                if (wasBonusFeat) {
                    reservedBonusFeatSlots.Add(res);
                }

                for (int i = 0; i < res.AddsFeatures.Count; i++) {
                    var addedFeature = res.AddsFeatures[i];
                    var resolved = new ResolvedClassFeature(
                        slot: slot,
                        baseClassName: canonicalName,
                        classLevel: classLevel,
                        feature: addedFeature,
                        countsAsFeatureIds: null,
                        sourceModificationId: res.SourceModificationId,
                        sourceModificationName: res.SourceModificationName,
                        isFeatureVariant: false,
                        replacedFeatureNames: i == 0 ? new[] { replacedDisplayName } : null,
                        canRestore: false,
                        isDeferred: true,
                        sourceModificationSlot: res.SourceSlot);
                    levelFeatures.Insert(matchIdx + i, resolved);
                }
            }
        }

        private static HashSet<string> CollectAppliedModificationIdsAtSlot(Character character, ProgressionSlotKey slot) {
            var appliedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (character.featureModifications != null) {
                foreach (var assignment in character.featureModifications) {
                    if (assignment != null && assignment.Slot.Equals(slot)) {
                        appliedIds.Add(assignment.ModificationId);
                    }
                }
            }
            return appliedIds;
        }

        private static bool AreTraitTargetsAvailable(
            FeatureModification mod,
            ResolvedClassChassis? chassis,
            IReadOnlyList<string> levelSkills) {
            if (mod.RequiresProficiencies.Count > 0 || mod.ReplacesProficiencies.Count > 0) {
                if (chassis == null) {
                    return false;
                }
                var profState = new ClassProficiencyState(
                    chassis.ArmorProficiencies,
                    chassis.ShieldProficiencies,
                    chassis.ExoticShieldProficiencies);
                foreach (var req in mod.RequiresProficiencies) {
                    if (!profState.HasProficiency(req)) {
                        return false;
                    }
                }
                foreach (var rep in mod.ReplacesProficiencies) {
                    if (!profState.HasProficiency(rep)) {
                        return false;
                    }
                }
            }

            if (mod.ReplacesClassSkills.Count > 0) {
                var skillSet = new HashSet<string>(levelSkills, StringComparer.OrdinalIgnoreCase);
                foreach (var skill in mod.ReplacesClassSkills) {
                    if (!skillSet.Contains(skill)) {
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool AreAllFeatureTargetsAvailable(
            IReadOnlyList<ResolvedClassFeature> levelFeatures,
            FeatureModification mod,
            out List<string> matchedFeatureIds) {
            matchedFeatureIds = new List<string>(mod.ReplacesFeatures.Count);
            var usedIndices = new HashSet<int>();
            foreach (var target in mod.ReplacesFeatures) {
                int matchIdx = -1;
                for (int i = 0; i < levelFeatures.Count; i++) {
                    if (usedIndices.Contains(i)) continue;
                    // Stage 3 ACFs run before Stage 4 CFVs, so a Stage 3 ACF cannot target a Stage 4 CFV feature.
                    if (levelFeatures[i].IsFeatureVariant && !mod.IsFeatureVariant) {
                        continue;
                    }
                    if (MatchesDirectFeature(levelFeatures[i].Feature, target)) {
                        matchIdx = i;
                        break;
                    }
                }
                if (matchIdx < 0) {
                    matchedFeatureIds.Clear();
                    return false;
                }
                usedIndices.Add(matchIdx);
                matchedFeatureIds.Add(levelFeatures[matchIdx].Feature.Id);
            }
            return matchedFeatureIds.Count == mod.ReplacesFeatures.Count;
        }

        private static void ApplySlotFeatureModifications(
            Character character,
            IRulesCatalog catalog,
            ProgressionSlotKey slot,
            string canonicalName,
            int classLevel,
            List<ResolvedClassFeature> levelFeatures,
            ClassProficiencyState profState,
            ref IReadOnlyList<string> levelSkills,
            Dictionary<string, IReadOnlyList<string>> effectiveSkillsByClass,
            List<AppliedTopStripModification> appliedTopStrip,
            List<FutureFeatureReservation> activeReservations,
            Dictionary<string, FutureFeatureReservation> reservationLookup,
            List<InvalidatedClassModification> invalidatedEntries) {
            if (character.featureModifications == null || character.featureModifications.Count == 0) {
                return;
            }

            var stage3Assignments = new List<(FeatureModificationAssignment Assignment, FeatureModification Mod)>();
            var stage4Assignments = new List<(FeatureModificationAssignment Assignment, FeatureModification Mod)>();

            foreach (var assignment in character.featureModifications) {
                if (assignment == null || !assignment.Slot.Equals(slot)) {
                    continue;
                }
                if (!catalog.TryGetFeatureModification(assignment.ModificationId, out var mod)) {
                    invalidatedEntries.Add(new InvalidatedClassModification(
                        slot,
                        assignment.ModificationId,
                        $"Feature modification '{assignment.ModificationId}' was not found in the rules catalog.",
                        InvalidatedModificationKind.FeatureModification));
                    continue;
                }
                if (!mod.MatchesClassAndLevel(canonicalName, classLevel)) {
                    invalidatedEntries.Add(new InvalidatedClassModification(
                        slot,
                        assignment.ModificationId,
                        $"Feature modification '{mod.Name}' is not valid for {canonicalName} {classLevel}.",
                        InvalidatedModificationKind.FeatureModification));
                    continue;
                }
                if (mod.IsFeatureVariant) {
                    stage4Assignments.Add((assignment, mod));
                } else {
                    stage3Assignments.Add((assignment, mod));
                }
            }

            // Stage 3: ACFs iteratively in persisted selection order
            foreach (var (_, mod) in stage3Assignments) {
                ApplySingleFeatureModification(
                    mod, slot, canonicalName, classLevel, levelFeatures, profState,
                    ref levelSkills, effectiveSkillsByClass, appliedTopStrip,
                    activeReservations, reservationLookup, invalidatedEntries);
            }

            // Stage 4: CFVs after Stage 3 ACFs
            foreach (var (_, mod) in stage4Assignments) {
                ApplySingleFeatureModification(
                    mod, slot, canonicalName, classLevel, levelFeatures, profState,
                    ref levelSkills, effectiveSkillsByClass, appliedTopStrip,
                    activeReservations, reservationLookup, invalidatedEntries);
            }
        }

        private static void ApplySingleFeatureModification(
            FeatureModification mod,
            ProgressionSlotKey slot,
            string canonicalName,
            int classLevel,
            List<ResolvedClassFeature> levelFeatures,
            ClassProficiencyState profState,
            ref IReadOnlyList<string> levelSkills,
            Dictionary<string, IReadOnlyList<string>> effectiveSkillsByClass,
            List<AppliedTopStripModification> appliedTopStrip,
            List<FutureFeatureReservation> activeReservations,
            Dictionary<string, FutureFeatureReservation> reservationLookup,
            List<InvalidatedClassModification> invalidatedEntries) {
            // Validate deferred future-level reservations before mutating anything
            foreach (var deferred in mod.DeferredReplacements) {
                string key = MakeReservationKey(canonicalName, deferred.TargetClassLevel, deferred.ReplacesFeature);
                if (reservationLookup.TryGetValue(key, out var existing)) {
                    invalidatedEntries.Add(new InvalidatedClassModification(
                        slot,
                        mod.Id,
                        $"Feature modification '{mod.Name}' requires future feature '{deferred.ReplacesFeature}' at {canonicalName} {deferred.TargetClassLevel}, which is already reserved by '{existing.SourceModificationName}'.",
                        InvalidatedModificationKind.FeatureModification));
                    return;
                }
            }

            // Validate required and replaced proficiencies before mutating anything
            foreach (var reqProf in mod.RequiresProficiencies) {
                if (!profState.HasProficiency(reqProf)) {
                    invalidatedEntries.Add(new InvalidatedClassModification(
                        slot,
                        mod.Id,
                        $"Feature modification '{mod.Name}' requires proficiency '{reqProf}' at {canonicalName} {classLevel}, which is not available.",
                        InvalidatedModificationKind.FeatureModification));
                    return;
                }
            }
            foreach (var repProf in mod.ReplacesProficiencies) {
                if (!profState.HasProficiency(repProf)) {
                    invalidatedEntries.Add(new InvalidatedClassModification(
                        slot,
                        mod.Id,
                        $"Feature modification '{mod.Name}' replaces proficiency '{repProf}' at {canonicalName} {classLevel}, which is not available.",
                        InvalidatedModificationKind.FeatureModification));
                    return;
                }
            }

            // Validate replaced class skills before mutating anything
            if (mod.ReplacesClassSkills.Count > 0) {
                var currentSkillSet = new HashSet<string>(levelSkills, StringComparer.OrdinalIgnoreCase);
                foreach (var repSkill in mod.ReplacesClassSkills) {
                    if (!currentSkillSet.Contains(repSkill)) {
                        invalidatedEntries.Add(new InvalidatedClassModification(
                            slot,
                            mod.Id,
                            $"Feature modification '{mod.Name}' replaces class skill '{repSkill}' at {canonicalName} {classLevel}, which is not available.",
                            InvalidatedModificationKind.FeatureModification));
                        return;
                    }
                }
            }

            var matchedIndices = new List<int>(mod.ReplacesFeatures.Count);
            var usedIndices = new HashSet<int>();

            foreach (var targetId in mod.ReplacesFeatures) {
                int matchIdx = -1;
                for (int i = 0; i < levelFeatures.Count; i++) {
                    if (usedIndices.Contains(i)) continue;
                    if (MatchesDirectFeature(levelFeatures[i].Feature, targetId)) {
                        matchIdx = i;
                        break;
                    }
                }
                if (matchIdx < 0) {
                    invalidatedEntries.Add(new InvalidatedClassModification(
                        slot,
                        mod.Id,
                        $"Feature modification '{mod.Name}' requires '{targetId}' at {canonicalName} {classLevel}, which is not available.",
                        InvalidatedModificationKind.FeatureModification));
                    return;
                }
                usedIndices.Add(matchIdx);
                matchedIndices.Add(matchIdx);
            }

            // Apply proficiency removals
            foreach (var repProf in mod.ReplacesProficiencies) {
                profState.RemoveProficiency(repProf);
            }

            // Apply class skill swaps (both for this level and subsequent levels of the class)
            if (mod.ReplacesClassSkills.Count > 0 || mod.AddsClassSkills.Count > 0) {
                levelSkills = ApplySkillDelta(levelSkills, mod.AddsClassSkills, mod.ReplacesClassSkills);
                if (effectiveSkillsByClass.TryGetValue(canonicalName, out var baseClassSkills)) {
                    effectiveSkillsByClass[canonicalName] = ApplySkillDelta(
                        baseClassSkills, mod.AddsClassSkills, mod.ReplacesClassSkills);
                }
            }

            if (mod.IsTopStripTrade) {
                appliedTopStrip.Add(new AppliedTopStripModification(
                    slot: slot,
                    modificationId: mod.Id,
                    modificationName: mod.Name,
                    replacedTraitSummary: mod.FormatReplacedTraitSummary(),
                    canRestore: true));
            }

            int insertIndex = matchedIndices.Count > 0 ? matchedIndices.Min() : levelFeatures.Count;
            var replacedNames = new List<string>(matchedIndices.Count);
            var primaryCountsAs = new List<string>();

            for (int m = 0; m < matchedIndices.Count; m++) {
                var replaced = levelFeatures[matchedIndices[m]];
                string displayName = !string.IsNullOrWhiteSpace(replaced.Feature.Name)
                    ? replaced.Feature.Name
                    : replaced.Feature.Id;
                replacedNames.Add(displayName);

                if (mod.IsFeatureVariant && m == 0) {
                    if (!string.IsNullOrWhiteSpace(replaced.Feature.Id)) {
                        primaryCountsAs.Add(replaced.Feature.Id);
                    }
                    if (!string.IsNullOrWhiteSpace(replaced.Feature.Name)) {
                        primaryCountsAs.Add(replaced.Feature.Name);
                    }
                    primaryCountsAs.AddRange(replaced.CountsAsFeatureIds);
                }
            }

            foreach (int idx in matchedIndices.OrderByDescending(i => i)) {
                levelFeatures.RemoveAt(idx);
            }

            for (int i = 0; i < mod.AddsFeatures.Count; i++) {
                var addedFeature = mod.AddsFeatures[i];
                IEnumerable<string>? countsAs = (mod.IsFeatureVariant && i == 0) ? primaryCountsAs : null;
                var resolved = new ResolvedClassFeature(
                    slot: slot,
                    baseClassName: canonicalName,
                    classLevel: classLevel,
                    feature: addedFeature,
                    countsAsFeatureIds: countsAs,
                    sourceModificationId: mod.Id,
                    sourceModificationName: mod.Name,
                    isFeatureVariant: mod.IsFeatureVariant,
                    replacedFeatureNames: i == 0 ? replacedNames : null,
                    canRestore: !mod.IsTopStripTrade);
                levelFeatures.Insert(insertIndex + i, resolved);
            }

            // Register deferred future-level reservations
            foreach (var deferred in mod.DeferredReplacements) {
                var reservation = new FutureFeatureReservation(
                    baseClassName: canonicalName,
                    targetClassLevel: deferred.TargetClassLevel,
                    featureId: deferred.ReplacesFeature,
                    sourceModificationId: mod.Id,
                    sourceSlot: slot,
                    sourceModificationName: mod.Name,
                    addsFeatures: deferred.AddsFeatures);
                string key = MakeReservationKey(canonicalName, deferred.TargetClassLevel, deferred.ReplacesFeature);
                reservationLookup[key] = reservation;
                activeReservations.Add(reservation);
            }
        }

        private sealed class ClassProficiencyState {
            public List<Armor.WeightCategory> Armor { get; }
            public List<bool> Shields { get; }
            public List<string> ExoticShields { get; }

            public ClassProficiencyState(
                IEnumerable<Armor.WeightCategory>? armor,
                IEnumerable<bool>? shields,
                IEnumerable<string>? exoticShields) {
                Armor = (armor ?? Array.Empty<Armor.WeightCategory>()).Distinct().ToList();
                Shields = (shields ?? Array.Empty<bool>()).Distinct().ToList();
                ExoticShields = (exoticShields ?? Array.Empty<string>())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            private enum ProficiencyTokenKind {
                None,
                AllArmor,
                AllShields,
                ArmorCategory,
                ShieldFlag,
                ExoticShield
            }

            private readonly struct ParsedProficiencyToken {
                public ProficiencyTokenKind Kind { get; }
                public Armor.WeightCategory ArmorCategory { get; }
                public bool IsTowerShield { get; }
                public string ExoticName { get; }

                public ParsedProficiencyToken(
                    ProficiencyTokenKind kind,
                    Armor.WeightCategory armorCategory = default,
                    bool isTowerShield = false,
                    string exoticName = "") {
                    Kind = kind;
                    ArmorCategory = armorCategory;
                    IsTowerShield = isTowerShield;
                    ExoticName = exoticName;
                }
            }

            public bool HasProficiency(string token) {
                var parsed = ParseToken(token);
                return parsed.Kind switch {
                    ProficiencyTokenKind.AllArmor => Armor.Count > 0,
                    ProficiencyTokenKind.AllShields => Shields.Count > 0 || ExoticShields.Count > 0,
                    ProficiencyTokenKind.ArmorCategory => Armor.Contains(parsed.ArmorCategory),
                    ProficiencyTokenKind.ShieldFlag => Shields.Contains(parsed.IsTowerShield),
                    ProficiencyTokenKind.ExoticShield => ExoticShields.Any(e => string.Equals(e, parsed.ExoticName, StringComparison.OrdinalIgnoreCase)),
                    _ => false
                };
            }

            public void RemoveProficiency(string token) {
                var parsed = ParseToken(token);
                switch (parsed.Kind) {
                    case ProficiencyTokenKind.AllArmor:
                        Armor.Clear();
                        break;
                    case ProficiencyTokenKind.AllShields:
                        Shields.Clear();
                        ExoticShields.Clear();
                        break;
                    case ProficiencyTokenKind.ArmorCategory:
                        Armor.RemoveAll(a => a == parsed.ArmorCategory);
                        break;
                    case ProficiencyTokenKind.ShieldFlag:
                        Shields.RemoveAll(s => s == parsed.IsTowerShield);
                        break;
                    case ProficiencyTokenKind.ExoticShield:
                        ExoticShields.RemoveAll(e => string.Equals(e, parsed.ExoticName, StringComparison.OrdinalIgnoreCase));
                        break;
                }
            }

            private static ParsedProficiencyToken ParseToken(string token) {
                string trimmed = (token ?? "").Trim();
                if (string.IsNullOrEmpty(trimmed)) {
                    return new ParsedProficiencyToken(ProficiencyTokenKind.None);
                }
                if (IsAllArmorToken(trimmed)) {
                    return new ParsedProficiencyToken(ProficiencyTokenKind.AllArmor);
                }
                if (IsAllShieldsToken(trimmed)) {
                    return new ParsedProficiencyToken(ProficiencyTokenKind.AllShields);
                }
                if (TryParseArmorCategory(trimmed, out var armorCat)) {
                    return new ParsedProficiencyToken(ProficiencyTokenKind.ArmorCategory, armorCategory: armorCat);
                }
                if (TryParseShieldFlag(trimmed, out var isTower)) {
                    return new ParsedProficiencyToken(ProficiencyTokenKind.ShieldFlag, isTowerShield: isTower);
                }
                return new ParsedProficiencyToken(ProficiencyTokenKind.ExoticShield, exoticName: trimmed);
            }

            private static bool IsAllArmorToken(string token) =>
                string.Equals(token, "all armor", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "all armor proficiencies", StringComparison.OrdinalIgnoreCase);

            private static bool IsAllShieldsToken(string token) =>
                string.Equals(token, "all shields", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "all shield proficiencies", StringComparison.OrdinalIgnoreCase);

            private static bool TryParseArmorCategory(string token, out Armor.WeightCategory category) {
                if (string.Equals(token, "LIGHT", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "light armor", StringComparison.OrdinalIgnoreCase)) {
                    category = Items.Armor.WeightCategory.LIGHT;
                    return true;
                }
                if (string.Equals(token, "MEDIUM", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "medium armor", StringComparison.OrdinalIgnoreCase)) {
                    category = Items.Armor.WeightCategory.MEDIUM;
                    return true;
                }
                if (string.Equals(token, "HEAVY", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "heavy armor", StringComparison.OrdinalIgnoreCase)) {
                    category = Items.Armor.WeightCategory.HEAVY;
                    return true;
                }
                category = default;
                return false;
            }

            private static bool TryParseShieldFlag(string token, out bool isTower) {
                if (string.Equals(token, "normal", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "shield", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "shields", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "normal shield", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "normal shields", StringComparison.OrdinalIgnoreCase)) {
                    isTower = false;
                    return true;
                }
                if (string.Equals(token, "tower", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "tower shield", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "tower shields", StringComparison.OrdinalIgnoreCase)) {
                    isTower = true;
                    return true;
                }
                isTower = false;
                return false;
            }
        }

        private static bool MatchesDirectFeature(ClassFeature feature, string target) {
            if (feature == null || string.IsNullOrWhiteSpace(target)) {
                return false;
            }
            return string.Equals(feature.Id, target, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(feature.Name, target, StringComparison.OrdinalIgnoreCase);
        }

        private static List<ResolvedClassFeature> BuildEffectiveLevelFeatures(
            CharacterClass cls,
            ClassVariant? variant,
            SubstitutionLevelEntry? substitutionLevel,
            string canonicalName,
            int classLevel,
            ProgressionSlotKey slot) {
            var levelFeatures = new List<ResolvedClassFeature>();

            HashSet<string>? removedIds = null;
            if (variant != null && variant.RemoveFeaturesByLevel.TryGetValue(classLevel, out var remList) && remList.Count > 0) {
                removedIds = new HashSet<string>(remList, StringComparer.OrdinalIgnoreCase);
            }
            if (substitutionLevel != null && substitutionLevel.RemoveFeatures.Count > 0) {
                removedIds ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var rem in substitutionLevel.RemoveFeatures) {
                    removedIds.Add(rem);
                }
            }

            int featureLevelIdx = classLevel - 1;
            if (featureLevelIdx >= 0 && featureLevelIdx < cls.ClassFeatures.Count) {
                foreach (var feature in cls.ClassFeatures[featureLevelIdx]) {
                    if (feature == null) continue;
                    if (removedIds != null &&
                        (removedIds.Contains(feature.Id) || removedIds.Contains(feature.Name))) {
                        continue;
                    }
                    levelFeatures.Add(new ResolvedClassFeature(slot, canonicalName, classLevel, feature));
                }
            }

            if (variant != null && variant.AddFeaturesByLevel.TryGetValue(classLevel, out var addList)) {
                foreach (var feature in addList) {
                    if (feature == null) continue;
                    levelFeatures.Add(new ResolvedClassFeature(slot, canonicalName, classLevel, feature));
                }
            }

            if (substitutionLevel != null && substitutionLevel.AddFeatures.Count > 0) {
                foreach (var feature in substitutionLevel.AddFeatures) {
                    if (feature == null) continue;
                    levelFeatures.Add(new ResolvedClassFeature(slot, canonicalName, classLevel, feature));
                }
            }

            return levelFeatures;
        }
    }
}
