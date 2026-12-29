using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.CharacterChoices {
    public enum ChoiceScopeKind {
        Local,
        Source,
        Character
    }

    public readonly struct ChoiceBindingScope {
        public ChoiceScopeKind Kind { get; }
        public string? Source { get; }
        public ProgressionSlotKey? Slot { get; }
        public string? FeatureId { get; }
        public string? ProjectionScopeId { get; }
        public int? AsOfLevel { get; }
        public ProgressionSlotKey? ExcludeSlot { get; }
        public string? ExcludeChoiceId { get; }

        private ChoiceBindingScope(
            ChoiceScopeKind kind,
            string? source,
            ProgressionSlotKey? slot,
            string? featureId,
            string? projectionScopeId,
            int? asOfLevel,
            ProgressionSlotKey? excludeSlot,
            string? excludeChoiceId) {
            Kind = kind;
            Source = source;
            Slot = slot;
            FeatureId = featureId;
            ProjectionScopeId = string.IsNullOrWhiteSpace(projectionScopeId) ? null : projectionScopeId;
            AsOfLevel = asOfLevel;
            ExcludeSlot = excludeSlot;
            ExcludeChoiceId = excludeChoiceId;
        }

        public static ChoiceBindingScope Character(
            int? asOfLevel = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeChoiceId = null) =>
            new ChoiceBindingScope(ChoiceScopeKind.Character, null, null, null, null, asOfLevel, excludeSlot, excludeChoiceId);

        public static ChoiceBindingScope ForSource(
            string source,
            int? asOfLevel = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeChoiceId = null) =>
            new ChoiceBindingScope(ChoiceScopeKind.Source, source, null, null, null, asOfLevel, excludeSlot, excludeChoiceId);

        public static ChoiceBindingScope Local(
            ProgressionSlotKey slot,
            string featureId,
            string? source = null,
            string? projectionScopeId = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeChoiceId = null) =>
            new ChoiceBindingScope(ChoiceScopeKind.Local, source ?? slot?.Source, slot, featureId, projectionScopeId, null, excludeSlot, excludeChoiceId);

        public static ChoiceBindingScope EmptyLocal =>
            new ChoiceBindingScope(ChoiceScopeKind.Local, null, null, null, null, null, null, null);

        public ChoiceBindingScope ToScopeKind(ChoiceScopeKind kind, string? explicitSource = null) {
            switch (kind) {
                case ChoiceScopeKind.Local:
                    return Slot != null
                        ? new ChoiceBindingScope(ChoiceScopeKind.Local, Source ?? Slot.Source, Slot, FeatureId, ProjectionScopeId, AsOfLevel, ExcludeSlot, ExcludeChoiceId)
                        : EmptyLocal;
                case ChoiceScopeKind.Source:
                    string? src = !string.IsNullOrEmpty(explicitSource) ? explicitSource : Source;
                    return new ChoiceBindingScope(ChoiceScopeKind.Source, src, null, null, null, AsOfLevel, ExcludeSlot, ExcludeChoiceId);
                case ChoiceScopeKind.Character:
                default:
                    return new ChoiceBindingScope(ChoiceScopeKind.Character, null, null, null, null, AsOfLevel, ExcludeSlot, ExcludeChoiceId);
            }
        }
    }

    public sealed class ChoiceBinding {
        public string Key { get; }
        public string ChoiceId { get; }
        public string Source { get; }
        public int AcquisitionLevel { get; }
        public ProgressionSlotKey Slot { get; }
        public string FeatureId { get; }
        public string Value { get; }
        public SubsystemElement? Element { get; }
        public int DescriptorIndex { get; }
        public string? ProjectionScopeId { get; }

        public ChoiceBinding(
            string key,
            string choiceId,
            string source,
            int acquisitionLevel,
            ProgressionSlotKey slot,
            string featureId,
            string value,
            SubsystemElement? element,
            int descriptorIndex,
            string? projectionScopeId = null) {
            Key = key ?? "";
            ChoiceId = choiceId ?? "";
            Source = source ?? "";
            AcquisitionLevel = acquisitionLevel;
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            FeatureId = featureId ?? "";
            Value = value ?? "";
            Element = element;
            DescriptorIndex = descriptorIndex;
            ProjectionScopeId = string.IsNullOrWhiteSpace(projectionScopeId) ? null : projectionScopeId;
        }
    }

    public readonly struct MaterializedClassSkill {
        public string Skill { get; }
        public int AcquisitionLevel { get; }

        public MaterializedClassSkill(string skill, int acquisitionLevel) {
            Skill = skill ?? "";
            AcquisitionLevel = acquisitionLevel;
        }
    }

    public sealed class MaterializedSlotGrant {
        public string Subsystem { get; }
        public string SlotGroup { get; }
        public string Element { get; }
        public string Source { get; }
        public ProgressionSlotKey GrantSlot { get; }
        public int MinimumPrerequisiteCount { get; }

        public MaterializedSlotGrant(
            string subsystem,
            string slotGroup,
            string element,
            string source,
            ProgressionSlotKey grantSlot,
            int minimumPrerequisiteCount) {
            Subsystem = subsystem ?? "";
            SlotGroup = slotGroup ?? "";
            Element = element ?? "";
            Source = source ?? "";
            GrantSlot = grantSlot ?? throw new ArgumentNullException(nameof(grantSlot));
            MinimumPrerequisiteCount = minimumPrerequisiteCount;
        }
    }

    /// <summary>
    /// Immutable two-pass index of pure-value Choice Bindings (Pass 1) and materialized Effect projections
    /// with active nested ChoiceDescriptors and nested Choice Bindings (Pass 2).
    /// </summary>
    public sealed class ChoiceBindingIndex {
        public const int MaxProjectionDepth = 2;

        private readonly struct FeatureSlotKey : IEquatable<FeatureSlotKey> {
            public ProgressionSlotKey Slot { get; }
            public string FeatureId { get; }

            public FeatureSlotKey(ProgressionSlotKey slot, string featureId) {
                Slot = slot;
                FeatureId = featureId ?? "";
            }

            public bool Equals(FeatureSlotKey other) =>
                Equals(Slot, other.Slot) &&
                string.Equals(FeatureId, other.FeatureId, StringComparison.OrdinalIgnoreCase);

            public override bool Equals(object? obj) => obj is FeatureSlotKey other && Equals(other);

            public override int GetHashCode() {
                unchecked {
                    int hash = Slot != null ? Slot.GetHashCode() : 0;
                    hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(FeatureId);
                    return hash;
                }
            }
        }

        private readonly struct ProjectionScopeKey : IEquatable<ProjectionScopeKey> {
            public FeatureSlotKey Feature { get; }
            public string ProjectionScopeId { get; }

            public ProjectionScopeKey(ProgressionSlotKey slot, string featureId, string projectionScopeId) {
                Feature = new FeatureSlotKey(slot, featureId);
                ProjectionScopeId = projectionScopeId ?? "";
            }

            public bool Equals(ProjectionScopeKey other) =>
                Feature.Equals(other.Feature) &&
                string.Equals(ProjectionScopeId, other.ProjectionScopeId, StringComparison.OrdinalIgnoreCase);

            public override bool Equals(object? obj) => obj is ProjectionScopeKey other && Equals(other);

            public override int GetHashCode() {
                unchecked {
                    int hash = Feature.GetHashCode();
                    hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(ProjectionScopeId);
                    return hash;
                }
            }
        }

        private readonly struct FeatureProjectionTarget {
            public ProgressionSlotKey ClassSlot { get; }
            public string ClassName { get; }
            public string FeatureId { get; }
            public int AcquisitionLevel { get; }
            public ClassFeatureAssignment? Assignment { get; }

            public FeatureProjectionTarget(
                ProgressionSlotKey classSlot,
                string className,
                string featureId,
                int acquisitionLevel,
                ClassFeatureAssignment? assignment) {
                ClassSlot = classSlot;
                ClassName = className;
                FeatureId = featureId;
                AcquisitionLevel = acquisitionLevel;
                Assignment = assignment;
            }
        }

        private sealed class ProjectionContext {
            public Character Character { get; }
            public IRulesCatalog Catalog { get; }
            public Equipped SafeEquipped { get; }
            public EffectPool? BaseEffectPool { get; }
            public List<ChoiceBinding> WorkingBindings { get; }
            public ChoiceBindingIndex WorkingIndex { get; private set; }
            public EffectPool? EvalPool { get; private set; }
            public Dictionary<FeatureSlotKey, List<ChoiceDescriptor>> NestedDescriptors { get; } =
                new Dictionary<FeatureSlotKey, List<ChoiceDescriptor>>();
            public Dictionary<ProjectionScopeKey, HashSet<string>> ProjectedLocalKeys { get; } =
                new Dictionary<ProjectionScopeKey, HashSet<string>>();
            public List<Effect> MaterializedEffects { get; } = new List<Effect>();
            public List<MaterializedClassSkill> MaterializedClassSkills { get; } = new List<MaterializedClassSkill>();
            public List<FlagDefinition> MaterializedFlags { get; } = new List<FlagDefinition>();
            public List<MaterializedSlotGrant> MaterializedSlots { get; } = new List<MaterializedSlotGrant>();
            private int _nextNestedOrder;
            public bool BindingsMutated { get; set; }

            public int AllocateNestedDescriptorIndex() => 1000 + _nextNestedOrder++;

            public ProjectionContext(
                ChoiceBindingIndex initialIndex,
                Character character,
                IRulesCatalog catalog,
                EffectPool? baseEffectPool,
                Equipped safeEquipped) {
                Character = character;
                Catalog = catalog;
                BaseEffectPool = baseEffectPool;
                SafeEquipped = safeEquipped;
                WorkingBindings = new List<ChoiceBinding>(initialIndex._bindings);
                WorkingIndex = initialIndex;
                EvalPool = baseEffectPool != null ? baseEffectPool.WithChoiceBindings(initialIndex) : null;
            }

            public void RegisterProjectedLocalKey(ProjectionScopeKey scopeKey, string? keyOrId) {
                if (string.IsNullOrWhiteSpace(keyOrId)) {
                    return;
                }
                if (!ProjectedLocalKeys.TryGetValue(scopeKey, out var set)) {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    ProjectedLocalKeys[scopeKey] = set;
                }
                set.Add(keyOrId!);
            }

            public IReadOnlyDictionary<ProjectionScopeKey, IReadOnlyCollection<string>> FreezeProjectedLocalKeys() {
                if (ProjectedLocalKeys.Count == 0) {
                    return EmptyProjectedLocalKeys;
                }
                var frozen = new Dictionary<ProjectionScopeKey, IReadOnlyCollection<string>>(ProjectedLocalKeys.Count);
                foreach (var kvp in ProjectedLocalKeys) {
                    frozen[kvp.Key] = new HashSet<string>(kvp.Value, StringComparer.OrdinalIgnoreCase);
                }
                return frozen;
            }

            public void RebuildWorkingIndex() {
                WorkingIndex = new ChoiceBindingIndex(
                    WorkingBindings.AsReadOnly(),
                    EmptyNestedDescriptors,
                    FreezeProjectedLocalKeys(),
                    Array.Empty<Effect>(),
                    Array.Empty<MaterializedClassSkill>(),
                    Array.Empty<FlagDefinition>(),
                    Array.Empty<MaterializedSlotGrant>(),
                    BaseEffectPool,
                    SafeEquipped);
                if (BaseEffectPool != null) {
                    EvalPool = BaseEffectPool.WithChoiceBindings(WorkingIndex);
                }
            }
        }

        private static readonly IReadOnlyDictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>> EmptyNestedDescriptors =
            new Dictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>>();
        private static readonly IReadOnlyDictionary<ProjectionScopeKey, IReadOnlyCollection<string>> EmptyProjectedLocalKeys =
            new Dictionary<ProjectionScopeKey, IReadOnlyCollection<string>>();

        public static readonly ChoiceBindingIndex Empty = new ChoiceBindingIndex(
            Array.Empty<ChoiceBinding>(),
            EmptyNestedDescriptors,
            EmptyProjectedLocalKeys,
            Array.Empty<Effect>(),
            Array.Empty<MaterializedClassSkill>(),
            Array.Empty<FlagDefinition>(),
            Array.Empty<MaterializedSlotGrant>());

        private static readonly System.Text.RegularExpressions.Regex ChoiceExpressionRegex =
            new System.Text.RegularExpressions.Regex(@"\$\{choice:([^}]+)\}", System.Text.RegularExpressions.RegexOptions.Compiled);

        private readonly IReadOnlyList<ChoiceBinding> _bindings;
        private readonly IReadOnlyDictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>> _nestedDescriptors;
        private readonly IReadOnlyDictionary<ProjectionScopeKey, IReadOnlyCollection<string>> _projectedLocalKeys;
        private readonly EffectPool? _evaluationPool;
        private readonly Equipped? _evaluationEquipped;
        private readonly ResolvedClassProgression? _classProgression;

        public IReadOnlyList<Effect> MaterializedEffects { get; }
        public IReadOnlyList<MaterializedClassSkill> MaterializedClassSkills { get; }
        public IReadOnlyList<FlagDefinition> MaterializedFlags { get; }
        public IReadOnlyList<MaterializedSlotGrant> MaterializedSlots { get; }

        private ChoiceBindingIndex(
            IReadOnlyList<ChoiceBinding> bindings,
            IReadOnlyDictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>> nestedDescriptors,
            IReadOnlyDictionary<ProjectionScopeKey, IReadOnlyCollection<string>> projectedLocalKeys,
            IReadOnlyList<Effect> materializedEffects,
            IReadOnlyList<MaterializedClassSkill> materializedClassSkills,
            IReadOnlyList<FlagDefinition> materializedFlags,
            IReadOnlyList<MaterializedSlotGrant> materializedSlots,
            EffectPool? evaluationPool = null,
            Equipped? evaluationEquipped = null,
            ResolvedClassProgression? classProgression = null) {
            _bindings = bindings;
            _nestedDescriptors = nestedDescriptors;
            _projectedLocalKeys = projectedLocalKeys;
            MaterializedEffects = materializedEffects;
            MaterializedClassSkills = materializedClassSkills;
            MaterializedFlags = materializedFlags;
            MaterializedSlots = materializedSlots;
            _evaluationPool = evaluationPool;
            _evaluationEquipped = evaluationEquipped;
            _classProgression = classProgression;
        }

        public static ChoiceBindingIndex Collect(
            Character? character,
            IRulesCatalog? catalog,
            ResolvedClassProgression? classProgression = null) {
            if (character == null || catalog == null) {
                return Empty;
            }

            var progression = classProgression ?? ClassModificationResolver.Resolve(character, catalog);
            var collected = new List<ChoiceBinding>();

            for (int levelIndex = 0; levelIndex < progression.Levels.Count; levelIndex++) {
                var resolvedLevel = progression.Levels[levelIndex];
                if (resolvedLevel.IsEmpty || resolvedLevel.Slot == null || resolvedLevel.Features.Count == 0) {
                    continue;
                }

                int acquisitionLevel = resolvedLevel.LevelIndex + 1;
                var classSlot = resolvedLevel.Slot;
                string className = resolvedLevel.BaseClassName;

                foreach (var resolvedFeature in resolvedLevel.Features) {
                    var feature = resolvedFeature.Feature;
                    if (feature == null || feature.Choices.Count == 0) {
                        continue;
                    }

                    var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                        cf.Slot.Equals(classSlot) &&
                        string.Equals(cf.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase));

                    var originScope = ChoiceBindingScope.Local(classSlot, feature.Id, className);
                    for (int descIdx = 0; descIdx < feature.Choices.Count; descIdx++) {
                        var descriptor = feature.Choices[descIdx];
                        if (descriptor == null) continue;

                        if (descriptor.When != null) {
                            var snapshotSoFar = new ChoiceBindingIndex(
                                collected.AsReadOnly(),
                                EmptyNestedDescriptors,
                                EmptyProjectedLocalKeys,
                                Array.Empty<Effect>(),
                                Array.Empty<MaterializedClassSkill>(),
                                Array.Empty<FlagDefinition>(),
                                Array.Empty<MaterializedSlotGrant>(),
                                classProgression: progression);
                            if (!snapshotSoFar.EvaluateWhen(descriptor.When, originScope)) {
                                continue;
                            }
                        }

                        if (TryResolveDescriptorBinding(
                            character,
                            catalog,
                            classSlot,
                            descriptor,
                            assignment?.Choices,
                            descriptor.Key,
                            descriptor.Id,
                            className,
                            acquisitionLevel,
                            feature.Id,
                            descIdx,
                            projectionScopeId: null,
                            out var binding,
                            out _)) {
                            collected.Add(binding!);
                        }
                    }
                }
            }

            foreach (var fa in character.feats) {
                if (fa == null || string.IsNullOrWhiteSpace(fa.Feat)) {
                    continue;
                }

                var featDef = catalog.GetFeat(fa.Feat);
                if (featDef == null || featDef.Choices.Count == 0) {
                    continue;
                }

                int acquisitionLevel = Math.Max(1, DynamicState.GetSlotLevel(character, catalog, fa.Slot));
                string source = !string.IsNullOrWhiteSpace(fa.Slot.Source) ? fa.Slot.Source : "Feats";

                for (int descIdx = 0; descIdx < featDef.Choices.Count; descIdx++) {
                    var descriptor = featDef.Choices[descIdx];
                    if (descriptor == null) continue;

                    if (TryResolveDescriptorBinding(
                        character,
                        catalog,
                        fa.Slot,
                        descriptor,
                        fa.Choices,
                        descriptor.Key,
                        descriptor.Id,
                        source,
                        acquisitionLevel,
                        featDef.Name,
                        descIdx,
                        projectionScopeId: null,
                        out var binding,
                        out _)) {
                        collected.Add(binding!);
                    }
                }
            }

            if (collected.Count == 0) {
                return new ChoiceBindingIndex(
                    Array.Empty<ChoiceBinding>(),
                    EmptyNestedDescriptors,
                    EmptyProjectedLocalKeys,
                    Array.Empty<Effect>(),
                    Array.Empty<MaterializedClassSkill>(),
                    Array.Empty<FlagDefinition>(),
                    Array.Empty<MaterializedSlotGrant>(),
                    classProgression: progression);
            }

            collected.Sort(CompareBindings);
            return new ChoiceBindingIndex(
                collected.AsReadOnly(),
                EmptyNestedDescriptors,
                EmptyProjectedLocalKeys,
                Array.Empty<Effect>(),
                Array.Empty<MaterializedClassSkill>(),
                Array.Empty<FlagDefinition>(),
                Array.Empty<MaterializedSlotGrant>(),
                classProgression: progression);
        }

        /// <summary>
        /// Pure Pass 2: evaluates <see cref="ClassFeature"/> effects carrying <see cref="EffectProjection"/>
        /// against <paramref name="effectPool"/>, returning a new immutable <see cref="ChoiceBindingIndex"/>
        /// containing active nested bindings, active nested <see cref="ChoiceDescriptor"/>s, and materialized
        /// projected effects, class skills, flags, and slots (capped at depth 2).
        /// </summary>
        public ChoiceBindingIndex MaterializeFeatureEffects(
            Character? character,
            IRulesCatalog? catalog,
            EffectPool? effectPool,
            Equipped? equippedItems = null,
            ResolvedClassProgression? classProgression = null) {
            if (character == null || catalog == null) {
                return this;
            }

            var progression = classProgression ?? _classProgression ?? ClassModificationResolver.Resolve(character, catalog);
            var safeEquipped = equippedItems ?? new Equipped();
            var context = new ProjectionContext(this, character, catalog, effectPool, safeEquipped);

            for (int levelIndex = 0; levelIndex < progression.Levels.Count; levelIndex++) {
                var resolvedLevel = progression.Levels[levelIndex];
                if (resolvedLevel.IsEmpty || resolvedLevel.Slot == null || resolvedLevel.Features.Count == 0) {
                    continue;
                }

                int acquisitionLevel = resolvedLevel.LevelIndex + 1;
                var classSlot = resolvedLevel.Slot;
                string className = resolvedLevel.BaseClassName;

                foreach (var resolvedFeature in resolvedLevel.Features) {
                    var feature = resolvedFeature.Feature;
                    if (feature == null) {
                        continue;
                    }

                    var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                        cf.Slot.Equals(classSlot) &&
                        string.Equals(cf.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase));

                    var originScope = ChoiceBindingScope.Local(classSlot, feature.Id, className);

                    // Re-evaluate conditional top-level ChoiceDescriptors against the real EffectPool
                    // so non-ChoiceToggle IToggles (e.g., FlagToggle, ConditionalToggle) evaluate accurately.
                    if (context.EvalPool != null && feature.Choices.Count > 0) {
                        for (int descIdx = 0; descIdx < feature.Choices.Count; descIdx++) {
                            var descriptor = feature.Choices[descIdx];
                            if (descriptor?.When == null) {
                                continue;
                            }

                            bool isActive = context.WorkingIndex.EvaluateWhen(
                                descriptor.When,
                                originScope,
                                context.EvalPool,
                                context.SafeEquipped);

                            int existingIdx = context.WorkingBindings.FindIndex(b =>
                                b.ProjectionScopeId == null &&
                                b.Slot.Equals(classSlot) &&
                                string.Equals(b.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(b.ChoiceId, descriptor.Id, StringComparison.OrdinalIgnoreCase));

                            if (!isActive) {
                                if (existingIdx >= 0) {
                                    context.WorkingBindings.RemoveAt(existingIdx);
                                    context.BindingsMutated = true;
                                    context.RebuildWorkingIndex();
                                }
                            } else if (existingIdx < 0 &&
                                TryResolveDescriptorBinding(
                                    character,
                                    catalog,
                                    classSlot,
                                    descriptor,
                                    assignment?.Choices,
                                    descriptor.Key,
                                    descriptor.Id,
                                    className,
                                    acquisitionLevel,
                                    feature.Id,
                                    descIdx,
                                    projectionScopeId: null,
                                    out var binding,
                                    out _)) {
                                context.WorkingBindings.Add(binding!);
                                context.BindingsMutated = true;
                                context.RebuildWorkingIndex();
                            }
                        }
                    }

                    if (feature.Effects.Count == 0) {
                        continue;
                    }

                    string[]? choiceArray = null;
                    if (feature.Choices.Count > 0 || (assignment != null && assignment.Choices.Count > 0)) {
                        var (_, choiceValues) = DynamicState.BuildChoiceDictionary(
                            character, catalog, classSlot, feature.Choices, assignment?.Choices);
                        if (choiceValues.Count > 0) {
                            choiceArray = choiceValues.ToArray();
                        }
                    }

                    var target = new FeatureProjectionTarget(classSlot, className, feature.Id, acquisitionLevel, assignment);
                    foreach (var effect in feature.Effects) {
                        if (effect?.Projection == null) {
                            continue;
                        }

                        Effect applied = choiceArray != null ? effect.ApplyChoices(choiceArray) : effect;
                        applied = applied.ApplyBindings(context.WorkingIndex, originScope);

                        if (context.EvalPool != null && !applied.Toggle.On(context.EvalPool, safeEquipped)) {
                            continue;
                        }

                        ProjectFromDirective(context, target, applied.Projection!, originScope, depth: 1);
                    }
                }
            }

            bool hasEvaluationPoolChange = effectPool != null && !ReferenceEquals(_evaluationPool, effectPool);
            if (!context.BindingsMutated &&
                context.WorkingBindings.Count == _bindings.Count &&
                context.NestedDescriptors.Count == 0 &&
                context.ProjectedLocalKeys.Count == 0 &&
                context.MaterializedEffects.Count == 0 &&
                context.MaterializedClassSkills.Count == 0 &&
                context.MaterializedFlags.Count == 0 &&
                context.MaterializedSlots.Count == 0 &&
                !hasEvaluationPoolChange) {
                return this;
            }

            context.WorkingBindings.Sort(CompareBindings);
            var frozenDescriptors = new Dictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>>(context.NestedDescriptors.Count);
            foreach (var kvp in context.NestedDescriptors) {
                frozenDescriptors[kvp.Key] = kvp.Value.AsReadOnly();
            }

            return new ChoiceBindingIndex(
                context.WorkingBindings.AsReadOnly(),
                frozenDescriptors,
                context.FreezeProjectedLocalKeys(),
                context.MaterializedEffects.AsReadOnly(),
                context.MaterializedClassSkills.AsReadOnly(),
                context.MaterializedFlags.AsReadOnly(),
                context.MaterializedSlots.AsReadOnly(),
                effectPool,
                safeEquipped,
                progression);
        }

        public IReadOnlyList<ChoiceDescriptor> GetEffectiveDescriptors(ProgressionSlotKey? slot, ClassFeature? feature) {
            if (slot == null || feature == null) {
                return Array.Empty<ChoiceDescriptor>();
            }

            var originScope = ChoiceBindingScope.Local(slot, feature.Id, slot.Source);
            bool hasConditional = false;
            for (int i = 0; i < feature.Choices.Count; i++) {
                if (feature.Choices[i]?.When != null) {
                    hasConditional = true;
                    break;
                }
            }

            var key = new FeatureSlotKey(slot, feature.Id);
            bool hasNested = _nestedDescriptors.TryGetValue(key, out var nested) && nested.Count > 0;
            if (!hasConditional && !hasNested) {
                return feature.Choices;
            }

            var combined = new List<ChoiceDescriptor>(feature.Choices.Count + (hasNested ? nested!.Count : 0));
            for (int i = 0; i < feature.Choices.Count; i++) {
                var desc = feature.Choices[i];
                if (desc == null) continue;
                if (desc.When == null || EvaluateWhen(desc.When, originScope)) {
                    combined.Add(desc);
                }
            }
            if (hasNested) {
                combined.AddRange(nested!);
            }
            return combined.AsReadOnly();
        }

        internal bool EvaluateWhen(
            IToggle? when,
            ChoiceBindingScope originScope,
            EffectPool? evalPool = null,
            Equipped? equipped = null) {
            if (when == null) {
                return true;
            }
            IToggle bound = when.ApplyBindings(this, originScope);
            EffectPool? candidatePool = evalPool ?? _evaluationPool;
            EffectPool pool = candidatePool != null
                ? (ReferenceEquals(candidatePool.ChoiceBindings, this) ? candidatePool : candidatePool.WithChoiceBindings(this))
                : new EffectPool(new Character(), this);
            Equipped effectiveEquipped = equipped ?? _evaluationEquipped ?? new Equipped();
            return bound.On(pool, effectiveEquipped);
        }

        public IReadOnlyList<ValidationWarning> ValidateDescriptorConstraints(
            ChoiceDescriptor? descriptor,
            string choiceValue,
            ProgressionSlotKey? slot,
            string? featureId,
            string? targetSource,
            int acquisitionLevel,
            IRulesCatalog? catalog) {
            if (descriptor == null || string.IsNullOrWhiteSpace(choiceValue)) {
                return Array.Empty<ValidationWarning>();
            }

            if (descriptor.ExcludeValues.Count == 0 &&
                descriptor.DistinctFrom.Count == 0 &&
                descriptor.UniqueScope == ChoiceUniqueScope.None) {
                return Array.Empty<ValidationWarning>();
            }

            var warnings = new List<ValidationWarning>();
            string label = !string.IsNullOrWhiteSpace(descriptor.Label) ? descriptor.Label : descriptor.Id;
            string effectiveSource = !string.IsNullOrWhiteSpace(targetSource)
                ? targetSource!
                : (slot?.Source ?? "");

            // Resolve featureId and descriptor order on the slot if available.
            string effectiveFeatureId = featureId ?? "";
            int currentDescriptorIndex = -1;
            if (slot != null && slot.Kind == SlotKind.Class) {
                IEnumerable<ClassFeature>? slotFeatures = null;
                if (_classProgression != null) {
                    var matchedLevel = _classProgression.Levels.FirstOrDefault(l =>
                        !l.IsEmpty && l.Slot != null && l.Slot.Equals(slot));
                    if (matchedLevel != null) {
                        slotFeatures = matchedLevel.Features.Select(f => f.Feature);
                    }
                } else if (catalog != null && catalog.TryGetClass(slot.Source, out var cls)) {
                    int lvlIdx = slot.Level - 1;
                    if (lvlIdx >= 0 && lvlIdx < cls.ClassFeatures.Count) {
                        slotFeatures = cls.ClassFeatures[lvlIdx];
                    }
                }
                if (slotFeatures != null) {
                    var featureList = slotFeatures.ToList();
                    ClassFeature? matchedFeature = null;
                    if (!string.IsNullOrWhiteSpace(effectiveFeatureId)) {
                        matchedFeature = featureList.FirstOrDefault(f =>
                            f != null && string.Equals(f.Id, effectiveFeatureId, StringComparison.OrdinalIgnoreCase));
                    }
                    if (matchedFeature == null && !string.IsNullOrWhiteSpace(descriptor.Id)) {
                        foreach (var candidate in featureList) {
                            if (candidate == null) continue;
                            var descs = GetEffectiveDescriptors(slot, candidate);
                            if (descs.Any(d => d != null && string.Equals(d.Id, descriptor.Id, StringComparison.OrdinalIgnoreCase))) {
                                matchedFeature = candidate;
                                effectiveFeatureId = candidate.Id;
                                break;
                            }
                        }
                    }
                    if (matchedFeature != null) {
                        var effectiveDescs = GetEffectiveDescriptors(slot, matchedFeature);
                        for (int i = 0; i < effectiveDescs.Count; i++) {
                            if (effectiveDescs[i] != null &&
                                string.Equals(effectiveDescs[i].Id, descriptor.Id, StringComparison.OrdinalIgnoreCase)) {
                                currentDescriptorIndex = i;
                                break;
                            }
                        }
                    }
                }
            }

            // 1. Class-owned exclude_values
            for (int i = 0; i < descriptor.ExcludeValues.Count; i++) {
                if (string.Equals(descriptor.ExcludeValues[i], choiceValue, StringComparison.OrdinalIgnoreCase)) {
                    warnings.Add(new ValidationWarning(
                        $"'{choiceValue}' is excluded for {label}.",
                        WarningKind.Unmet,
                        ValidationCategory.Invalid,
                        tagText: "Excluded"));
                    break;
                }
            }

            // 2. Class-owned distinct_from
            for (int i = 0; i < descriptor.DistinctFrom.Count; i++) {
                string rawRef = descriptor.DistinctFrom[i];
                if (string.IsNullOrWhiteSpace(rawRef)) continue;

                TryParseScopePrefix(
                    rawRef,
                    slot != null ? ChoiceScopeKind.Local : ChoiceScopeKind.Source,
                    out ChoiceScopeKind refScopeKind,
                    out string refKey);

                ChoiceBindingScope queryScope;
                switch (refScopeKind) {
                    case ChoiceScopeKind.Local:
                        queryScope = slot != null
                            ? ChoiceBindingScope.Local(slot, effectiveFeatureId, effectiveSource, excludeSlot: slot, excludeChoiceId: descriptor.Id)
                            : ChoiceBindingScope.EmptyLocal;
                        break;
                    case ChoiceScopeKind.Source:
                        queryScope = ChoiceBindingScope.ForSource(effectiveSource, excludeSlot: slot, excludeChoiceId: descriptor.Id);
                        break;
                    case ChoiceScopeKind.Character:
                    default:
                        queryScope = ChoiceBindingScope.Character(excludeSlot: slot, excludeChoiceId: descriptor.Id);
                        break;
                }

                var refBindings = GetBindings(refKey, queryScope);
                if (refBindings.Any(b => string.Equals(b.Value, choiceValue, StringComparison.OrdinalIgnoreCase))) {
                    warnings.Add(new ValidationWarning(
                        $"'{choiceValue}' must be distinct from '{refKey}'.",
                        WarningKind.Unmet,
                        ValidationCategory.Invalid,
                        tagText: "Duplicate"));
                    break;
                }
            }

            // 3. Temporal cross-level / descriptor-order unique_scope
            if (descriptor.UniqueScope != ChoiceUniqueScope.None && !string.IsNullOrWhiteSpace(descriptor.Key)) {
                for (int i = 0; i < _bindings.Count; i++) {
                    var b = _bindings[i];
                    if (!string.Equals(b.Key, descriptor.Key, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(b.Value, choiceValue, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }

                    bool isSelf = slot != null &&
                        b.Slot.Equals(slot) &&
                        string.Equals(b.FeatureId, effectiveFeatureId, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(b.ChoiceId, descriptor.Id, StringComparison.OrdinalIgnoreCase);
                    if (isSelf) {
                        continue;
                    }

                    bool isEarlierConflict = false;
                    switch (descriptor.UniqueScope) {
                        case ChoiceUniqueScope.Slot:
                            isEarlierConflict = slot != null &&
                                b.Slot.Equals(slot) &&
                                string.Equals(b.FeatureId, effectiveFeatureId, StringComparison.OrdinalIgnoreCase) &&
                                currentDescriptorIndex >= 0 &&
                                b.DescriptorIndex < currentDescriptorIndex;
                            break;

                        case ChoiceUniqueScope.Source:
                            if (!string.IsNullOrEmpty(effectiveSource) &&
                                string.Equals(b.Source, effectiveSource, StringComparison.OrdinalIgnoreCase)) {
                                isEarlierConflict = IsStrictlyEarlierBinding(
                                    b, acquisitionLevel, slot, effectiveFeatureId, currentDescriptorIndex);
                            }
                            break;

                        case ChoiceUniqueScope.Character:
                            isEarlierConflict = IsStrictlyEarlierBinding(
                                b, acquisitionLevel, slot, effectiveFeatureId, currentDescriptorIndex);
                            break;
                    }

                    if (isEarlierConflict) {
                        string msg = b.AcquisitionLevel < acquisitionLevel
                            ? $"'{choiceValue}' was already selected at Level {b.AcquisitionLevel}."
                            : $"'{choiceValue}' was already selected for this feature.";
                        warnings.Add(new ValidationWarning(
                            msg,
                            WarningKind.Unmet,
                            ValidationCategory.SourceConflict,
                            tagText: "Duplicate"));
                        break;
                    }
                }
            }

            return warnings.Count == 0 ? (IReadOnlyList<ValidationWarning>)Array.Empty<ValidationWarning>() : warnings.AsReadOnly();
        }

        private static bool IsStrictlyEarlierBinding(
            ChoiceBinding binding,
            int acquisitionLevel,
            ProgressionSlotKey? currentSlot,
            string currentFeatureId,
            int currentDescriptorIndex) {
            if (acquisitionLevel > 0) {
                if (binding.AcquisitionLevel < acquisitionLevel) {
                    return true;
                }
                if (binding.AcquisitionLevel > acquisitionLevel) {
                    return false;
                }
            }

            if (currentSlot == null) {
                return false;
            }

            if (!binding.Slot.Equals(currentSlot)) {
                int slotKindCmp = binding.Slot.Kind.CompareTo(currentSlot.Kind);
                if (slotKindCmp != 0) return slotKindCmp < 0;
                int srcCmp = string.Compare(binding.Slot.Source, currentSlot.Source, StringComparison.OrdinalIgnoreCase);
                if (srcCmp != 0) return srcCmp < 0;
                return binding.Slot.Level < currentSlot.Level;
            }

            int featCmp = string.Compare(binding.FeatureId, currentFeatureId, StringComparison.OrdinalIgnoreCase);
            if (featCmp != 0) {
                return featCmp < 0;
            }

            return currentDescriptorIndex >= 0 && binding.DescriptorIndex < currentDescriptorIndex;
        }

        public IReadOnlyList<string> GetInactiveChoiceKeys(
            ProgressionSlotKey? slot,
            ClassFeature? feature,
            ClassFeatureAssignment? assignment) {
            if (slot == null || feature == null || assignment == null || assignment.Choices.Count == 0) {
                return Array.Empty<string>();
            }

            var effective = GetEffectiveDescriptors(slot, feature);
            var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < effective.Count; i++) {
                if (effective[i] != null) {
                    activeIds.Add(effective[i].Id);
                }
            }

            var inactive = new List<string>();
            foreach (var choiceKey in assignment.Choices.Keys) {
                if (!activeIds.Contains(choiceKey)) {
                    inactive.Add(choiceKey);
                }
            }

            return inactive.Count == 0 ? (IReadOnlyList<string>)Array.Empty<string>() : inactive.AsReadOnly();
        }

        private static bool TryResolveDescriptorBinding(
            Character character,
            IRulesCatalog catalog,
            ProgressionSlotKey slot,
            ChoiceDescriptor descriptor,
            IReadOnlyDictionary<string, string>? savedChoices,
            string bindingKey,
            string bindingChoiceId,
            string source,
            int acquisitionLevel,
            string featureId,
            int descriptorIndex,
            string? projectionScopeId,
            out ChoiceBinding? binding,
            out object? resolvedRaw) {
            binding = null;
            resolvedRaw = DynamicState.ResolveChoiceValue(
                character,
                catalog,
                slot,
                descriptor,
                savedChoices);

            if (resolvedRaw == null) {
                return false;
            }

            SubsystemElement? element = resolvedRaw as SubsystemElement;
            string valueStr = element != null ? element.Name : (resolvedRaw.ToString() ?? "");
            if (string.IsNullOrWhiteSpace(valueStr)) {
                return false;
            }

            if (element == null) {
                element = TryResolveCatalogElement(catalog, descriptor, valueStr);
            }

            binding = new ChoiceBinding(
                key: bindingKey,
                choiceId: bindingChoiceId,
                source: source,
                acquisitionLevel: acquisitionLevel,
                slot: slot,
                featureId: featureId,
                value: valueStr,
                element: element,
                descriptorIndex: descriptorIndex,
                projectionScopeId: projectionScopeId);
            return true;
        }

        private static bool TryParseScopePrefix(
            string rawExpression,
            ChoiceScopeKind defaultKind,
            out ChoiceScopeKind scopeKind,
            out string innerExpression) {
            string trimmed = rawExpression.Trim();
            scopeKind = defaultKind;
            innerExpression = trimmed;

            int colonIdx = trimmed.IndexOf(':');
            if (colonIdx > 0) {
                string prefix = trimmed.Substring(0, colonIdx).Trim();
                if (string.Equals(prefix, "local", StringComparison.OrdinalIgnoreCase)) {
                    scopeKind = ChoiceScopeKind.Local;
                    innerExpression = trimmed.Substring(colonIdx + 1).Trim();
                    return true;
                }
                if (string.Equals(prefix, "source", StringComparison.OrdinalIgnoreCase)) {
                    scopeKind = ChoiceScopeKind.Source;
                    innerExpression = trimmed.Substring(colonIdx + 1).Trim();
                    return true;
                }
                if (string.Equals(prefix, "character", StringComparison.OrdinalIgnoreCase)) {
                    scopeKind = ChoiceScopeKind.Character;
                    innerExpression = trimmed.Substring(colonIdx + 1).Trim();
                    return true;
                }
            }

            return false;
        }

        private bool IsDeclaredProjectedLocalKey(ChoiceBindingScope scope, string keyOrId) {
            if (scope.Slot == null ||
                string.IsNullOrEmpty(scope.ProjectionScopeId) ||
                string.IsNullOrWhiteSpace(keyOrId) ||
                _projectedLocalKeys.Count == 0) {
                return false;
            }

            var projKey = new ProjectionScopeKey(scope.Slot, scope.FeatureId ?? "", scope.ProjectionScopeId!);
            return _projectedLocalKeys.TryGetValue(projKey, out var declared) && declared.Contains(keyOrId);
        }

        private static void ProjectFromDirective(
            ProjectionContext context,
            FeatureProjectionTarget target,
            EffectProjection projection,
            ChoiceBindingScope originScope,
            int depth) {
            if (depth > MaxProjectionDepth ||
                projection == null ||
                string.IsNullOrWhiteSpace(projection.From) ||
                string.IsNullOrWhiteSpace(projection.Aspect)) {
                return;
            }

            var targets = ResolveProjectionTargets(context.WorkingIndex, context.Catalog, projection, originScope);
            if (targets.Count == 0) {
                return;
            }

            var featureKey = new FeatureSlotKey(target.ClassSlot, target.FeatureId);

            foreach (var (targetElement, parentChoiceId) in targets) {
                if (!targetElement.TryGetAspect(projection.Aspect, out var aspect) || aspect == null) {
                    continue;
                }

                var nestedChoiceValues = new List<string>();
                var nestedChoicesDict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                var aspectScope = ChoiceBindingScope.Local(target.ClassSlot, target.FeatureId, target.ClassName, projectionScopeId: parentChoiceId);
                if (aspect.Choices.Count > 0) {
                    if (!context.NestedDescriptors.TryGetValue(featureKey, out var featureNestedList)) {
                        featureNestedList = new List<ChoiceDescriptor>();
                        context.NestedDescriptors[featureKey] = featureNestedList;
                    }

                    var projKey = new ProjectionScopeKey(target.ClassSlot, target.FeatureId, parentChoiceId);
                    bool registeredAnyDeclaredKey = false;

                    foreach (var subDesc in aspect.Choices) {
                        if (subDesc == null) continue;

                        if (subDesc.When != null && !context.WorkingIndex.EvaluateWhen(subDesc.When, aspectScope, context.EvalPool, context.SafeEquipped)) {
                            continue;
                        }

                        string qualifiedId = string.IsNullOrEmpty(subDesc.Id)
                            ? $"{parentChoiceId}.choice"
                            : $"{parentChoiceId}.{subDesc.Id}";
                        string qualifiedDependsOn = !string.IsNullOrEmpty(subDesc.DependsOn)
                            ? $"{parentChoiceId}.{subDesc.DependsOn}"
                            : "";

                        context.RegisterProjectedLocalKey(projKey, subDesc.Key);
                        context.RegisterProjectedLocalKey(projKey, subDesc.Id);
                        context.RegisterProjectedLocalKey(projKey, qualifiedId);
                        registeredAnyDeclaredKey = true;

                        var emittedDesc = new ChoiceDescriptor(
                            id: qualifiedId,
                            label: subDesc.Label,
                            domain: subDesc.Domain,
                            filter: subDesc.Filter,
                            fallback: subDesc.Fallback,
                            dependsOn: qualifiedDependsOn,
                            minimumPrerequisiteCount: subDesc.MinimumPrerequisiteCount,
                            slotGroup: subDesc.SlotGroup,
                            key: subDesc.Key,
                            excludeValues: subDesc.ExcludeValues,
                            distinctFrom: subDesc.DistinctFrom,
                            when: subDesc.When,
                            uniqueScope: subDesc.UniqueScope);

                        if (!featureNestedList.Any(d => string.Equals(d.Id, emittedDesc.Id, StringComparison.OrdinalIgnoreCase))) {
                            featureNestedList.Add(emittedDesc);
                        }

                        if (TryResolveDescriptorBinding(
                            context.Character,
                            context.Catalog,
                            target.ClassSlot,
                            emittedDesc,
                            target.Assignment?.Choices,
                            subDesc.Key,
                            qualifiedId,
                            target.ClassName,
                            target.AcquisitionLevel,
                            target.FeatureId,
                            1000,
                            parentChoiceId,
                            out var nestedBinding,
                            out var resolved)) {
                            nestedChoiceValues.Add(nestedBinding!.Value);
                            if (!string.IsNullOrEmpty(subDesc.Id)) {
                                nestedChoicesDict[subDesc.Id] = resolved!;
                            }
                            nestedChoicesDict[qualifiedId] = resolved!;

                            context.WorkingBindings.Add(new ChoiceBinding(
                                key: nestedBinding.Key,
                                choiceId: nestedBinding.ChoiceId,
                                source: nestedBinding.Source,
                                acquisitionLevel: nestedBinding.AcquisitionLevel,
                                slot: nestedBinding.Slot,
                                featureId: nestedBinding.FeatureId,
                                value: nestedBinding.Value,
                                element: nestedBinding.Element,
                                descriptorIndex: context.AllocateNestedDescriptorIndex(),
                                projectionScopeId: nestedBinding.ProjectionScopeId));
                            context.BindingsMutated = true;
                            context.RebuildWorkingIndex();
                        }
                    }

                    if (registeredAnyDeclaredKey) {
                        context.RebuildWorkingIndex();
                    }
                }

                string[] nestedArray = nestedChoiceValues.ToArray();

                foreach (var skillTemplate in aspect.ClassSkills) {
                    if (string.IsNullOrWhiteSpace(skillTemplate)) continue;
                    string afterPositional = nestedArray.Length > 0
                        ? Effect.ExpandChoices(skillTemplate, nestedArray)
                        : skillTemplate;
                    foreach (var expanded in context.WorkingIndex.ExpandMultiValue(afterPositional, aspectScope)) {
                        string resolvedSkill = nestedChoicesDict.Count > 0
                            ? context.Catalog.ResolveTemplate(expanded, nestedChoicesDict)
                            : expanded;
                        if (!string.IsNullOrWhiteSpace(resolvedSkill)) {
                            context.MaterializedClassSkills.Add(new MaterializedClassSkill(resolvedSkill, target.AcquisitionLevel));
                        }
                    }
                }

                foreach (var flag in aspect.Flags) {
                    if (flag != null) {
                        context.MaterializedFlags.Add(flag);
                    }
                }

                int aspectMinPrereq = aspect.Choices
                    .Where(c => c != null)
                    .Select(c => c.MinimumPrerequisiteCount)
                    .DefaultIfEmpty(0)
                    .Max();

                foreach (var slotGrant in aspect.Slots) {
                    AddMaterializedSlotGrant(
                        slotGrant,
                        nestedArray,
                        nestedChoicesDict,
                        context.WorkingIndex,
                        aspectScope,
                        context.Catalog,
                        target.ClassSlot,
                        target.ClassName,
                        aspectMinPrereq,
                        context.MaterializedSlots);
                }

                foreach (var aspectEffect in aspect.Effects) {
                    if (aspectEffect == null) continue;
                    Effect applied = nestedArray.Length > 0
                        ? aspectEffect.ApplyChoices(nestedArray)
                        : aspectEffect;
                    applied = applied.ApplyBindings(context.WorkingIndex, aspectScope);
                    context.MaterializedEffects.Add(applied);

                    bool effectActive = context.EvalPool == null || applied.Toggle.On(context.EvalPool, context.SafeEquipped);
                    if (effectActive && applied.Slots.Count > 0) {
                        foreach (var slotGrant in applied.Slots) {
                            AddMaterializedSlotGrant(
                                slotGrant,
                                Array.Empty<string>(),
                                nestedChoicesDict,
                                context.WorkingIndex,
                                aspectScope,
                                context.Catalog,
                                target.ClassSlot,
                                target.ClassName,
                                aspectMinPrereq,
                                context.MaterializedSlots);
                        }
                    }

                    if (effectActive && applied.Projection != null && depth < MaxProjectionDepth) {
                        ProjectFromDirective(context, target, applied.Projection, aspectScope, depth + 1);
                    }
                }
            }
        }

        private static void AddMaterializedSlotGrant(
            SubsystemSlotGrant? slotGrant,
            string[] positionalChoices,
            IReadOnlyDictionary<string, object> choicesDict,
            ChoiceBindingIndex bindings,
            ChoiceBindingScope scope,
            IRulesCatalog catalog,
            ProgressionSlotKey classSlot,
            string defaultSource,
            int minPrereq,
            List<MaterializedSlotGrant> target) {
            if (slotGrant == null) return;
            var expanded = positionalChoices.Length > 0
                ? slotGrant.ApplyChoices(positionalChoices)
                : slotGrant;
            expanded = expanded.ApplyBindings(bindings, scope);

            string subsystem = choicesDict.Count > 0 ? catalog.ResolveTemplate(expanded.Subsystem, choicesDict) : expanded.Subsystem;
            string slotGroup = choicesDict.Count > 0 ? catalog.ResolveTemplate(expanded.SlotGroup, choicesDict) : expanded.SlotGroup;
            string element = choicesDict.Count > 0 ? catalog.ResolveTemplate(expanded.Element, choicesDict) : expanded.Element;
            string source = choicesDict.Count > 0 ? catalog.ResolveTemplate(expanded.Source, choicesDict) : expanded.Source;
            if (string.IsNullOrWhiteSpace(source)) {
                source = defaultSource;
            }

            if (!string.IsNullOrWhiteSpace(subsystem) &&
                !string.IsNullOrWhiteSpace(slotGroup) &&
                !string.IsNullOrWhiteSpace(element) &&
                !string.IsNullOrWhiteSpace(source)) {
                target.Add(new MaterializedSlotGrant(subsystem, slotGroup, element, source, classSlot, minPrereq));
            }
        }

        private static List<(SubsystemElement Element, string ParentChoiceId)> ResolveProjectionTargets(
            ChoiceBindingIndex index,
            IRulesCatalog catalog,
            EffectProjection projection,
            ChoiceBindingScope originScope) {
            var results = new List<(SubsystemElement, string)>();
            TryParseScopePrefix(projection.From, ChoiceScopeKind.Local, out ChoiceScopeKind kind, out string innerExpr);

            if (string.IsNullOrWhiteSpace(innerExpr)) {
                return results;
            }

            string[] parts = innerExpr.Split('.');
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0])) {
                return results;
            }

            ChoiceBindingScope queryScope = ResolveEffectiveScope(kind, originScope);
            var matching = index.GetBindings(parts[0], queryScope);
            if (matching.Count == 0) {
                return results;
            }

            if (parts.Length == 1) {
                for (int i = 0; i < matching.Count; i++) {
                    var b = matching[i];
                    SubsystemElement? target = string.IsNullOrEmpty(projection.Catalog)
                        ? (b.Element ?? LookupCatalogElement(catalog, null, b.Value))
                        : LookupCatalogElement(catalog, projection.Catalog, b.Value);
                    if (target != null) {
                        results.Add((target, b.ChoiceId));
                    }
                }
                return results;
            }

            for (int i = 0; i < matching.Count; i++) {
                var b = matching[i];
                if (b.Element == null) {
                    continue;
                }

                object? current = b.Element;
                bool found = true;
                for (int p = 1; p < parts.Length; p++) {
                    if (!TryTraverse(current, parts[p], out current)) {
                        found = false;
                        break;
                    }
                }

                if (!found || current == null) {
                    continue;
                }

                var names = new List<string>();
                FlattenValue(current, names);
                for (int n = 0; n < names.Count; n++) {
                    var target = LookupCatalogElement(catalog, projection.Catalog, names[n]);
                    if (target != null) {
                        results.Add((target, b.ChoiceId));
                    }
                }
            }

            return results;
        }

        private static SubsystemElement? LookupCatalogElement(IRulesCatalog catalog, string? catalogName, string elementName) {
            if (catalog == null || string.IsNullOrWhiteSpace(elementName)) {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(catalogName)) {
                string key = catalogName!.Trim();
                if (string.Equals(key, "feats", StringComparison.OrdinalIgnoreCase)) {
                    return catalog.TryGetFeat(elementName, out var feat) ? feat : null;
                }

                const string subPrefix = "subsystems:";
                if (key.StartsWith(subPrefix, StringComparison.OrdinalIgnoreCase)) {
                    key = key.Substring(subPrefix.Length).Trim();
                }

                if (catalog.Subsystems != null &&
                    catalog.TryGetSubsystem(key, out var subDef) &&
                    subDef.Elements.TryGetValue(elementName, out var elem)) {
                    return elem;
                }
                return null;
            }

            if (catalog.TryGetFeat(elementName, out var fallbackFeat)) {
                return fallbackFeat;
            }

            if (catalog.Subsystems != null) {
                foreach (var subDef in catalog.Subsystems.Values) {
                    if (subDef.Elements.TryGetValue(elementName, out var elem)) {
                        return elem;
                    }
                }
            }

            return null;
        }

        public IReadOnlyList<ChoiceBinding> GetBindings(string keyOrId, ChoiceBindingScope scope) {
            if (string.IsNullOrWhiteSpace(keyOrId) || _bindings.Count == 0) {
                return Array.Empty<ChoiceBinding>();
            }

            List<ChoiceBinding>? exactProjectionMatches = null;
            var results = new List<ChoiceBinding>();
            bool hasProjectionScope = scope.Kind == ChoiceScopeKind.Local && !string.IsNullOrEmpty(scope.ProjectionScopeId);
            string? qualifiedProjectedId = hasProjectionScope ? $"{scope.ProjectionScopeId}.{keyOrId}" : null;

            for (int i = 0; i < _bindings.Count; i++) {
                var b = _bindings[i];
                if (!MatchesScope(b, scope)) {
                    continue;
                }
                bool matchesKeyOrId =
                    string.Equals(b.Key, keyOrId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.ChoiceId, keyOrId, StringComparison.OrdinalIgnoreCase) ||
                    (qualifiedProjectedId != null && string.Equals(b.ChoiceId, qualifiedProjectedId, StringComparison.OrdinalIgnoreCase));
                if (matchesKeyOrId) {
                    if (hasProjectionScope &&
                        string.Equals(b.ProjectionScopeId, scope.ProjectionScopeId, StringComparison.OrdinalIgnoreCase)) {
                        if (exactProjectionMatches == null) exactProjectionMatches = new List<ChoiceBinding>();
                        exactProjectionMatches.Add(b);
                    } else {
                        results.Add(b);
                    }
                }
            }

            if (exactProjectionMatches != null && exactProjectionMatches.Count > 0) {
                return exactProjectionMatches.AsReadOnly();
            }

            if (hasProjectionScope && IsDeclaredProjectedLocalKey(scope, keyOrId)) {
                return Array.Empty<ChoiceBinding>();
            }

            return results.Count == 0 ? (IReadOnlyList<ChoiceBinding>)Array.Empty<ChoiceBinding>() : results.AsReadOnly();
        }

        public IReadOnlyList<string> Resolve(string expression, ChoiceBindingScope scope) {
            if (string.IsNullOrWhiteSpace(expression) || _bindings.Count == 0) {
                return Array.Empty<string>();
            }

            string trimmed = expression.Trim();
            string[] parts = trimmed.Split('.');
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0])) {
                return Array.Empty<string>();
            }

            var matching = GetBindings(parts[0], scope);
            if (matching.Count == 0) {
                return Array.Empty<string>();
            }

            var results = new List<string>();
            if (parts.Length == 1) {
                for (int i = 0; i < matching.Count; i++) {
                    if (!string.IsNullOrWhiteSpace(matching[i].Value)) {
                        results.Add(matching[i].Value);
                    }
                }
                return results.AsReadOnly();
            }

            for (int i = 0; i < matching.Count; i++) {
                var elem = matching[i].Element;
                if (elem == null) {
                    continue;
                }

                object? current = elem;
                bool found = true;
                for (int p = 1; p < parts.Length; p++) {
                    if (!TryTraverse(current, parts[p], out current)) {
                        found = false;
                        break;
                    }
                }

                if (found && current != null) {
                    FlattenValue(current, results);
                }
            }

            return results.Count == 0 ? (IReadOnlyList<string>)Array.Empty<string>() : results.AsReadOnly();
        }

        public static ChoiceScopeKind ParseScopeKind(string? scope) {
            if (string.IsNullOrWhiteSpace(scope)) {
                return ChoiceScopeKind.Character;
            }
            if (string.Equals(scope!.Trim(), "local", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceScopeKind.Local;
            }
            if (string.Equals(scope.Trim(), "source", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceScopeKind.Source;
            }
            return ChoiceScopeKind.Character;
        }

        public static ChoiceBindingScope ResolveEffectiveScope(
            ChoiceScopeKind kind,
            ChoiceBindingScope? originScope,
            string? explicitSource = null) {
            switch (kind) {
                case ChoiceScopeKind.Local:
                    return originScope.HasValue ? originScope.Value.ToScopeKind(ChoiceScopeKind.Local) : ChoiceBindingScope.EmptyLocal;
                case ChoiceScopeKind.Source:
                    if (!string.IsNullOrEmpty(explicitSource)) {
                        return ChoiceBindingScope.ForSource(explicitSource!);
                    }
                    return originScope.HasValue
                        ? originScope.Value.ToScopeKind(ChoiceScopeKind.Source)
                        : ChoiceBindingScope.ForSource("");
                case ChoiceScopeKind.Character:
                default:
                    return ChoiceBindingScope.Character();
            }
        }

        public IReadOnlyList<string> ResolveExpression(string expression, ChoiceBindingScope? originScope = null) {
            if (string.IsNullOrWhiteSpace(expression)) {
                return Array.Empty<string>();
            }

            bool hasExplicitPrefix = TryParseScopePrefix(expression, ChoiceScopeKind.Character, out ChoiceScopeKind kind, out string innerExpr);
            if (string.IsNullOrWhiteSpace(innerExpr)) {
                return Array.Empty<string>();
            }

            if (!hasExplicitPrefix &&
                originScope.HasValue &&
                !string.IsNullOrEmpty(originScope.Value.ProjectionScopeId)) {
                ChoiceBindingScope localScope = ResolveEffectiveScope(ChoiceScopeKind.Local, originScope);
                var localResults = Resolve(innerExpr, localScope);
                if (localResults.Count > 0) {
                    return localResults;
                }

                int dotIdx = innerExpr.IndexOf('.');
                string rootKey = dotIdx >= 0 ? innerExpr.Substring(0, dotIdx).Trim() : innerExpr;
                if (IsDeclaredProjectedLocalKey(originScope.Value, rootKey)) {
                    return Array.Empty<string>();
                }

                return Resolve(innerExpr, ChoiceBindingScope.Character());
            }

            ChoiceBindingScope scope = ResolveEffectiveScope(kind, originScope);
            return Resolve(innerExpr, scope);
        }

        public string ExpandTemplate(string? template, ChoiceBindingScope? originScope = null) {
            if (string.IsNullOrEmpty(template)) {
                return "";
            }
            if (template!.IndexOf("${choice:", StringComparison.Ordinal) < 0) {
                return template;
            }
            return ChoiceExpressionRegex.Replace(template, match => {
                string expr = match.Groups[1].Value;
                var values = ResolveExpression(expr, originScope);
                if (values.Count == 0) {
                    return "";
                }
                return string.Join(", ", values);
            });
        }

        public IReadOnlyList<string> ExpandMultiValue(string? template, ChoiceBindingScope? originScope = null) {
            if (template == null) {
                return Array.Empty<string>();
            }
            if (template.IndexOf("${choice:", StringComparison.Ordinal) < 0) {
                return new[] { template };
            }

            var matches = ChoiceExpressionRegex.Matches(template);
            if (matches.Count == 0) {
                return new[] { template };
            }

            var accumulator = new List<string> { "" };
            int cursor = 0;

            foreach (System.Text.RegularExpressions.Match match in matches) {
                string literal = template.Substring(cursor, match.Index - cursor);
                string expr = match.Groups[1].Value;
                var values = ResolveExpression(expr, originScope);
                if (values.Count == 0) {
                    return Array.Empty<string>();
                }

                var next = new List<string>(accumulator.Count * values.Count);
                for (int i = 0; i < accumulator.Count; i++) {
                    string prefix = accumulator[i] + literal;
                    for (int j = 0; j < values.Count; j++) {
                        next.Add(prefix + values[j]);
                    }
                }
                accumulator = next;
                cursor = match.Index + match.Length;
            }

            string tail = template.Substring(cursor);
            if (tail.Length > 0) {
                for (int i = 0; i < accumulator.Count; i++) {
                    accumulator[i] += tail;
                }
            }

            return accumulator.AsReadOnly();
        }

        private static bool MatchesScope(ChoiceBinding binding, ChoiceBindingScope scope) {
            if (scope.AsOfLevel.HasValue && binding.AcquisitionLevel > scope.AsOfLevel.Value) {
                return false;
            }

            if (scope.ExcludeSlot != null && binding.Slot.Equals(scope.ExcludeSlot)) {
                if (string.IsNullOrEmpty(scope.ExcludeChoiceId) ||
                    string.Equals(binding.ChoiceId, scope.ExcludeChoiceId, StringComparison.OrdinalIgnoreCase)) {
                    return false;
                }
            }

            switch (scope.Kind) {
                case ChoiceScopeKind.Local:
                    if (scope.Slot == null ||
                        !binding.Slot.Equals(scope.Slot) ||
                        !string.Equals(binding.FeatureId, scope.FeatureId ?? "", StringComparison.OrdinalIgnoreCase)) {
                        return false;
                    }
                    if (!string.IsNullOrEmpty(scope.ProjectionScopeId)) {
                        return string.IsNullOrEmpty(binding.ProjectionScopeId) ||
                               string.Equals(binding.ProjectionScopeId, scope.ProjectionScopeId, StringComparison.OrdinalIgnoreCase);
                    }
                    return true;

                case ChoiceScopeKind.Source:
                    return !string.IsNullOrEmpty(scope.Source) &&
                           string.Equals(binding.Source, scope.Source, StringComparison.OrdinalIgnoreCase);

                case ChoiceScopeKind.Character:
                default:
                    return true;
            }
        }

        private static SubsystemElement? TryResolveCatalogElement(
            IRulesCatalog catalog,
            ChoiceDescriptor descriptor,
            string value) {
            if (catalog.Subsystems == null || string.IsNullOrWhiteSpace(value)) {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(descriptor.Domain) &&
                catalog.TryGetSubsystem(descriptor.Domain, out var directSub) &&
                directSub.Elements.TryGetValue(value, out var directElem)) {
                return directElem;
            }

            if (string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                foreach (var subDef in catalog.Subsystems.Values) {
                    if (subDef.Elements.TryGetValue(value, out var elem)) {
                        if (string.IsNullOrWhiteSpace(descriptor.Filter) || elem.MatchesFilter(descriptor.Filter, subDef)) {
                            return elem;
                        }
                    }
                }
            }

            if (string.Equals(descriptor.Domain, "CatalogChoices", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(descriptor.Filter)) {
                string filter = descriptor.Filter.Trim();
                const string prefix = "subsystems:";
                if (filter.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) {
                    string remainder = filter.Substring(prefix.Length);
                    int colonIdx = remainder.IndexOf(':');
                    string subId = colonIdx >= 0 ? remainder.Substring(0, colonIdx) : remainder;
                    if (catalog.TryGetSubsystem(subId, out var queriedSub) &&
                        queriedSub.Elements.TryGetValue(value, out var queriedElem)) {
                        return queriedElem;
                    }
                } else if (catalog.TryGetSubsystem(filter, out var namedSub) &&
                           namedSub.Elements.TryGetValue(value, out var namedElem)) {
                    return namedElem;
                }
            }

            return null;
        }

        private static bool TryTraverse(object? current, string segment, out object? next) {
            next = null;
            if (current == null || string.IsNullOrWhiteSpace(segment)) {
                return false;
            }

            if (current is IPropertyProvider provider && provider.Properties != null) {
                if (provider.Properties.TryGetValue(segment, out var propVal)) {
                    next = propVal;
                    return true;
                }
                foreach (var kvp in provider.Properties) {
                    if (string.Equals(kvp.Key, segment, StringComparison.OrdinalIgnoreCase)) {
                        next = kvp.Value;
                        return true;
                    }
                }
                return false;
            }

            if (current is IDictionary<string, object> dict) {
                if (dict.TryGetValue(segment, out var val)) {
                    next = val;
                    return true;
                }
                foreach (var kvp in dict) {
                    if (string.Equals(kvp.Key, segment, StringComparison.OrdinalIgnoreCase)) {
                        next = kvp.Value;
                        return true;
                    }
                }
                return false;
            }

            if (current is IDictionary nonGenericDict) {
                foreach (DictionaryEntry entry in nonGenericDict) {
                    if (entry.Key != null && string.Equals(entry.Key.ToString(), segment, StringComparison.OrdinalIgnoreCase)) {
                        next = entry.Value;
                        return true;
                    }
                }
                return false;
            }

            return false;
        }

        private static void FlattenValue(object? value, List<string> target) {
            if (value == null) return;

            if (value is string s) {
                if (!string.IsNullOrWhiteSpace(s)) {
                    target.Add(s);
                }
                return;
            }

            if (value is IPropertyProvider provider) {
                string? str = provider.ToString();
                if (!string.IsNullOrWhiteSpace(str)) {
                    target.Add(str!);
                }
                return;
            }

            if (value is IDictionary dict) {
                var entries = new List<(string Key, object? Value)>();
                foreach (DictionaryEntry entry in dict) {
                    entries.Add((entry.Key?.ToString() ?? "", entry.Value));
                }
                bool allNumeric = entries.Count > 0 && entries.All(e => int.TryParse(e.Key, out _));
                IEnumerable<(string Key, object? Value)> ordered = allNumeric
                    ? entries.OrderBy(e => int.Parse(e.Key))
                    : entries.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase);
                foreach (var entry in ordered) {
                    FlattenValue(entry.Value, target);
                }
                return;
            }

            if (value is IEnumerable enumerable) {
                foreach (var item in enumerable) {
                    FlattenValue(item, target);
                }
                return;
            }

            string? fallback = value.ToString();
            if (!string.IsNullOrWhiteSpace(fallback)) {
                target.Add(fallback!);
            }
        }

        private static int CompareBindings(ChoiceBinding a, ChoiceBinding b) {
            int cmp = a.AcquisitionLevel.CompareTo(b.AcquisitionLevel);
            if (cmp != 0) return cmp;
            cmp = a.Slot.Kind.CompareTo(b.Slot.Kind);
            if (cmp != 0) return cmp;
            cmp = string.Compare(a.Slot.Source, b.Slot.Source, StringComparison.OrdinalIgnoreCase);
            if (cmp != 0) return cmp;
            cmp = a.Slot.Level.CompareTo(b.Slot.Level);
            if (cmp != 0) return cmp;
            cmp = string.Compare(a.FeatureId, b.FeatureId, StringComparison.OrdinalIgnoreCase);
            if (cmp != 0) return cmp;
            return a.DescriptorIndex.CompareTo(b.DescriptorIndex);
        }
    }
}
