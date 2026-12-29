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

        public ResolvedClassFeature(
            ProgressionSlotKey slot,
            string baseClassName,
            int classLevel,
            ClassFeature feature,
            IEnumerable<string>? countsAsFeatureIds = null) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            BaseClassName = baseClassName ?? "";
            ClassLevel = classLevel;
            Feature = feature ?? throw new ArgumentNullException(nameof(feature));
            CountsAsFeatureIds = countsAsFeatureIds != null
                ? countsAsFeatureIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToList().AsReadOnly()
                : (IReadOnlyList<string>)Array.Empty<string>();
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
    /// Immutable resolved per-level class data (Hit Die, skill points, class skills, and active features).
    /// </summary>
    public sealed class ResolvedClassLevel {
        private readonly HashSet<string> _classSkillLookup;

        public int LevelIndex { get; }
        public ProgressionSlotKey? Slot { get; }
        public string BaseClassName { get; }
        public string DisplayName { get; }
        public int ClassLevel { get; }
        public int HitDie { get; }
        public int SkillPoints { get; }
        public IReadOnlyList<string> ClassSkills { get; }
        public IReadOnlyList<ResolvedClassFeature> Features { get; }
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
            bool isEmpty = false) {
            LevelIndex = levelIndex;
            Slot = slot;
            BaseClassName = baseClassName ?? "";
            DisplayName = displayName ?? "";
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
        public IReadOnlyList<string> Tags { get; }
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
            IEnumerable<string>? tags,
            IDictionary<string, SubsystemFeature>? subsystems,
            IEnumerable<string>? unlockedSubsystems) {
            BaseClassName = baseClassName ?? "";
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? BaseClassName : displayName;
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
            Tags = (tags ?? Array.Empty<string>()).ToList().AsReadOnly();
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
        public ProgressionSlotKey SourceSlot { get; }

        public FutureFeatureReservation(
            string baseClassName,
            int targetClassLevel,
            string featureId,
            string sourceModificationId,
            ProgressionSlotKey sourceSlot) {
            BaseClassName = baseClassName ?? "";
            TargetClassLevel = targetClassLevel;
            FeatureId = featureId ?? "";
            SourceModificationId = sourceModificationId ?? "";
            SourceSlot = sourceSlot ?? throw new ArgumentNullException(nameof(sourceSlot));
        }
    }

    /// <summary>
    /// Immutable record of a class modification invalidated during resolution for auto-pruning.
    /// </summary>
    public sealed class InvalidatedClassModification {
        public ProgressionSlotKey Slot { get; }
        public string ModificationId { get; }
        public string Reason { get; }

        public InvalidatedClassModification(
            ProgressionSlotKey slot,
            string modificationId,
            string reason) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            ModificationId = modificationId ?? "";
            Reason = reason ?? "";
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
            var unlockedSubsystemsByClass = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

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

                if (!unlockedSubsystemsByClass.TryGetValue(canonicalName, out var unlockedSet)) {
                    unlockedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    unlockedSubsystemsByClass[canonicalName] = unlockedSet;
                }

                var slot = ProgressionSlotKey.Class(canonicalName, classLevel);
                var levelFeatures = new List<ResolvedClassFeature>();
                int featureLevelIdx = classLevel - 1;
                if (featureLevelIdx >= 0 && featureLevelIdx < cls.ClassFeatures.Count) {
                    foreach (var feature in cls.ClassFeatures[featureLevelIdx]) {
                        if (feature == null) {
                            continue;
                        }
                        levelFeatures.Add(new ResolvedClassFeature(
                            slot,
                            canonicalName,
                            classLevel,
                            feature));
                        foreach (var subId in feature.Subsystems) {
                            if (!string.IsNullOrWhiteSpace(subId)) {
                                unlockedSet.Add(subId);
                            }
                        }
                    }
                }

                resolvedLevels.Add(new ResolvedClassLevel(
                    levelIndex: levelIndex,
                    slot: slot,
                    baseClassName: canonicalName,
                    displayName: canonicalName,
                    classLevel: classLevel,
                    hitDie: cls.HitDie,
                    skillPoints: cls.SkillPoints,
                    classSkills: cls.ClassSkills,
                    features: levelFeatures,
                    isEmpty: false));
            }

            var resolvedClasses = new Dictionary<string, ResolvedClassChassis>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in classCounts) {
                string canonicalName = kvp.Key;
                int levelCount = kvp.Value;
                CharacterClass cls = classDefs[canonicalName];
                unlockedSubsystemsByClass.TryGetValue(canonicalName, out var unlockedSet);

                resolvedClasses[canonicalName] = new ResolvedClassChassis(
                    baseClassName: canonicalName,
                    displayName: canonicalName,
                    levelCount: levelCount,
                    hitDie: cls.HitDie,
                    skillPoints: cls.SkillPoints,
                    classSkills: cls.ClassSkills,
                    baseAttackBonus: cls.BaseAttackBonus,
                    baseFortSave: cls.BaseFortSave,
                    baseRefSave: cls.BaseRefSave,
                    baseWillSave: cls.BaseWillSave,
                    weaponProficiencies: cls.WeaponProficiencies,
                    armorProficiencies: cls.ArmorProficiencies,
                    shieldProficiencies: cls.ShieldProficiencies,
                    exoticShieldProficiencies: cls.ExoticShieldProficiencies,
                    newStats: cls.NewStats,
                    tags: cls.Tags,
                    subsystems: cls.Subsystems,
                    unlockedSubsystems: unlockedSet);
            }

            return new ResolvedClassProgression(
                resolvedClasses,
                resolvedLevels,
                Array.Empty<FutureFeatureReservation>(),
                Array.Empty<InvalidatedClassModification>());
        }
    }
}
