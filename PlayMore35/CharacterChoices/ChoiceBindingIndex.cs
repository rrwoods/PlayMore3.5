using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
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

        private static readonly IReadOnlyDictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>> EmptyNestedDescriptors =
            new Dictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>>();

        public static readonly ChoiceBindingIndex Empty = new ChoiceBindingIndex(
            Array.Empty<ChoiceBinding>(),
            EmptyNestedDescriptors,
            Array.Empty<Effect>(),
            Array.Empty<MaterializedClassSkill>(),
            Array.Empty<FlagDefinition>(),
            Array.Empty<MaterializedSlotGrant>());

        private static readonly System.Text.RegularExpressions.Regex ChoiceExpressionRegex =
            new System.Text.RegularExpressions.Regex(@"\$\{choice:([^}]+)\}", System.Text.RegularExpressions.RegexOptions.Compiled);

        private readonly IReadOnlyList<ChoiceBinding> _bindings;
        private readonly IReadOnlyDictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>> _nestedDescriptors;

        public IReadOnlyList<ChoiceBinding> AllBindings => _bindings;
        public IReadOnlyList<Effect> MaterializedEffects { get; }
        public IReadOnlyList<MaterializedClassSkill> MaterializedClassSkills { get; }
        public IReadOnlyList<FlagDefinition> MaterializedFlags { get; }
        public IReadOnlyList<MaterializedSlotGrant> MaterializedSlots { get; }

        private ChoiceBindingIndex(
            IReadOnlyList<ChoiceBinding> bindings,
            IReadOnlyDictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>> nestedDescriptors,
            IReadOnlyList<Effect> materializedEffects,
            IReadOnlyList<MaterializedClassSkill> materializedClassSkills,
            IReadOnlyList<FlagDefinition> materializedFlags,
            IReadOnlyList<MaterializedSlotGrant> materializedSlots) {
            _bindings = bindings;
            _nestedDescriptors = nestedDescriptors;
            MaterializedEffects = materializedEffects;
            MaterializedClassSkills = materializedClassSkills;
            MaterializedFlags = materializedFlags;
            MaterializedSlots = materializedSlots;
        }

        public static ChoiceBindingIndex Collect(Character? character, IRulesCatalog? catalog) {
            if (character == null || catalog == null) {
                return Empty;
            }

            var collected = new List<ChoiceBinding>();
            var detailed = character.DetailClassLevels();

            for (int levelIndex = 0; levelIndex < detailed.Count; levelIndex++) {
                int acquisitionLevel = levelIndex + 1;
                (string className, int classLevel) = detailed[levelIndex];
                if (string.IsNullOrWhiteSpace(className) || !catalog.TryGetClass(className, out var cls)) {
                    continue;
                }

                int featureLevelIdx = classLevel - 1;
                if (featureLevelIdx < 0 || featureLevelIdx >= cls.ClassFeatures.Count) {
                    continue;
                }

                var classSlot = ProgressionSlotKey.Class(className, classLevel);
                foreach (var feature in cls.ClassFeatures[featureLevelIdx]) {
                    if (feature == null || feature.Choices.Count == 0) {
                        continue;
                    }

                    var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                        cf.Slot.Equals(classSlot) &&
                        string.Equals(cf.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase));

                    var originScope = ChoiceBindingScope.Local(classSlot, feature.Id, cls.Name);
                    for (int descIdx = 0; descIdx < feature.Choices.Count; descIdx++) {
                        var descriptor = feature.Choices[descIdx];
                        if (descriptor == null) continue;

                        if (descriptor.When != null) {
                            var snapshotSoFar = new ChoiceBindingIndex(
                                collected.AsReadOnly(),
                                EmptyNestedDescriptors,
                                Array.Empty<Effect>(),
                                Array.Empty<MaterializedClassSkill>(),
                                Array.Empty<FlagDefinition>(),
                                Array.Empty<MaterializedSlotGrant>());
                            if (!snapshotSoFar.EvaluateWhen(descriptor.When, originScope)) {
                                continue;
                            }
                        }

                        object? resolved = DynamicState.ResolveChoiceValue(
                            character,
                            catalog,
                            classSlot,
                            descriptor,
                            assignment?.Choices);

                        if (resolved == null) continue;

                        SubsystemElement? element = resolved as SubsystemElement;
                        string valueStr = element != null ? element.Name : (resolved.ToString() ?? "");
                        if (string.IsNullOrWhiteSpace(valueStr)) continue;

                        if (element == null) {
                            element = TryResolveCatalogElement(catalog, descriptor, valueStr);
                        }

                        collected.Add(new ChoiceBinding(
                            key: descriptor.Key,
                            choiceId: descriptor.Id,
                            source: cls.Name,
                            acquisitionLevel: acquisitionLevel,
                            slot: classSlot,
                            featureId: feature.Id,
                            value: valueStr,
                            element: element,
                            descriptorIndex: descIdx));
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

                    object? resolved = DynamicState.ResolveChoiceValue(
                        character,
                        catalog,
                        fa.Slot,
                        descriptor,
                        fa.Choices);

                    if (resolved == null) continue;

                    SubsystemElement? element = resolved as SubsystemElement;
                    string valueStr = element != null ? element.Name : (resolved.ToString() ?? "");
                    if (string.IsNullOrWhiteSpace(valueStr)) continue;

                    if (element == null) {
                        element = TryResolveCatalogElement(catalog, descriptor, valueStr);
                    }

                    collected.Add(new ChoiceBinding(
                        key: descriptor.Key,
                        choiceId: descriptor.Id,
                        source: source,
                        acquisitionLevel: acquisitionLevel,
                        slot: fa.Slot,
                        featureId: featDef.Name,
                        value: valueStr,
                        element: element,
                        descriptorIndex: descIdx));
                }
            }

            if (collected.Count == 0) {
                return Empty;
            }

            collected.Sort(CompareBindings);
            return new ChoiceBindingIndex(
                collected.AsReadOnly(),
                EmptyNestedDescriptors,
                Array.Empty<Effect>(),
                Array.Empty<MaterializedClassSkill>(),
                Array.Empty<FlagDefinition>(),
                Array.Empty<MaterializedSlotGrant>());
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
            Equipped? equippedItems = null) {
            if (character == null || catalog == null) {
                return this;
            }

            var safeEquipped = equippedItems ?? new Equipped();
            var workingBindings = new List<ChoiceBinding>(_bindings);
            var workingIndex = this;
            EffectPool? evalPool = effectPool != null ? effectPool.WithChoiceBindings(workingIndex) : null;

            var nestedDescriptors = new Dictionary<FeatureSlotKey, List<ChoiceDescriptor>>();
            var materializedEffects = new List<Effect>();
            var materializedClassSkills = new List<MaterializedClassSkill>();
            var materializedFlags = new List<FlagDefinition>();
            var materializedSlots = new List<MaterializedSlotGrant>();
            int nextNestedOrder = 0;

            var detailed = character.DetailClassLevels();
            for (int levelIndex = 0; levelIndex < detailed.Count; levelIndex++) {
                int acquisitionLevel = levelIndex + 1;
                (string className, int classLevel) = detailed[levelIndex];
                if (string.IsNullOrWhiteSpace(className) || !catalog.TryGetClass(className, out var cls)) {
                    continue;
                }

                int featureLevelIdx = classLevel - 1;
                if (featureLevelIdx < 0 || featureLevelIdx >= cls.ClassFeatures.Count) {
                    continue;
                }

                var classSlot = ProgressionSlotKey.Class(className, classLevel);
                foreach (var feature in cls.ClassFeatures[featureLevelIdx]) {
                    if (feature == null || feature.Effects.Count == 0) {
                        continue;
                    }

                    var assignment = character.classFeatureChoices.FirstOrDefault(cf =>
                        cf.Slot.Equals(classSlot) &&
                        string.Equals(cf.FeatureId, feature.Id, StringComparison.OrdinalIgnoreCase));

                    var originScope = ChoiceBindingScope.Local(classSlot, feature.Id, cls.Name);
                    string[]? choiceArray = null;
                    if (feature.Choices.Count > 0 || (assignment != null && assignment.Choices.Count > 0)) {
                        var (_, choiceValues) = DynamicState.BuildChoiceDictionary(
                            character, catalog, classSlot, feature.Choices, assignment?.Choices);
                        if (choiceValues.Count > 0) {
                            choiceArray = choiceValues.ToArray();
                        }
                    }

                    foreach (var effect in feature.Effects) {
                        if (effect?.Projection == null) {
                            continue;
                        }

                        Effect applied = choiceArray != null ? effect.ApplyChoices(choiceArray) : effect;
                        applied = applied.ApplyBindings(workingIndex, originScope);

                        if (evalPool != null && !applied.Toggle.On(evalPool, safeEquipped)) {
                            continue;
                        }

                        ProjectFromDirective(
                            projection: applied.Projection!,
                            depth: 1,
                            character: character,
                            catalog: catalog,
                            classSlot: classSlot,
                            clsName: cls.Name,
                            featureId: feature.Id,
                            acquisitionLevel: acquisitionLevel,
                            assignment: assignment,
                            originScope: originScope,
                            safeEquipped: safeEquipped,
                            baseEffectPool: effectPool,
                            workingBindings: workingBindings,
                            workingIndex: ref workingIndex,
                            evalPool: ref evalPool,
                            nestedDescriptors: nestedDescriptors,
                            materializedEffects: materializedEffects,
                            materializedClassSkills: materializedClassSkills,
                            materializedFlags: materializedFlags,
                            materializedSlots: materializedSlots,
                            nextNestedOrder: ref nextNestedOrder);
                    }
                }
            }

            if (workingBindings.Count == _bindings.Count &&
                nestedDescriptors.Count == 0 &&
                materializedEffects.Count == 0 &&
                materializedClassSkills.Count == 0 &&
                materializedFlags.Count == 0 &&
                materializedSlots.Count == 0) {
                return this;
            }

            workingBindings.Sort(CompareBindings);
            var frozenDescriptors = new Dictionary<FeatureSlotKey, IReadOnlyList<ChoiceDescriptor>>(nestedDescriptors.Count);
            foreach (var kvp in nestedDescriptors) {
                frozenDescriptors[kvp.Key] = kvp.Value.AsReadOnly();
            }

            return new ChoiceBindingIndex(
                workingBindings.AsReadOnly(),
                frozenDescriptors,
                materializedEffects.AsReadOnly(),
                materializedClassSkills.AsReadOnly(),
                materializedFlags.AsReadOnly(),
                materializedSlots.AsReadOnly());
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
            EffectPool pool = evalPool != null
                ? evalPool.WithChoiceBindings(this)
                : new EffectPool(new Character(), this);
            return bound.On(pool, equipped ?? new Equipped());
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
            if (slot != null && slot.Kind == SlotKind.Class && catalog != null &&
                catalog.TryGetClass(slot.Source, out var cls)) {
                int lvlIdx = slot.Level - 1;
                if (lvlIdx >= 0 && lvlIdx < cls.ClassFeatures.Count) {
                    ClassFeature? matchedFeature = null;
                    if (!string.IsNullOrWhiteSpace(effectiveFeatureId)) {
                        matchedFeature = cls.ClassFeatures[lvlIdx].FirstOrDefault(f =>
                            f != null && string.Equals(f.Id, effectiveFeatureId, StringComparison.OrdinalIgnoreCase));
                    }
                    if (matchedFeature == null && !string.IsNullOrWhiteSpace(descriptor.Id)) {
                        foreach (var candidate in cls.ClassFeatures[lvlIdx]) {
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

                ChoiceScopeKind refScopeKind = slot != null ? ChoiceScopeKind.Local : ChoiceScopeKind.Source;
                string refKey = rawRef.Trim();
                int colonIdx = refKey.IndexOf(':');
                if (colonIdx > 0) {
                    string prefix = refKey.Substring(0, colonIdx).Trim();
                    if (string.Equals(prefix, "local", StringComparison.OrdinalIgnoreCase)) {
                        refScopeKind = ChoiceScopeKind.Local;
                        refKey = refKey.Substring(colonIdx + 1).Trim();
                    } else if (string.Equals(prefix, "source", StringComparison.OrdinalIgnoreCase)) {
                        refScopeKind = ChoiceScopeKind.Source;
                        refKey = refKey.Substring(colonIdx + 1).Trim();
                    } else if (string.Equals(prefix, "character", StringComparison.OrdinalIgnoreCase)) {
                        refScopeKind = ChoiceScopeKind.Character;
                        refKey = refKey.Substring(colonIdx + 1).Trim();
                    }
                }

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

        private static void ProjectFromDirective(
            EffectProjection projection,
            int depth,
            Character character,
            IRulesCatalog catalog,
            ProgressionSlotKey classSlot,
            string clsName,
            string featureId,
            int acquisitionLevel,
            ClassFeatureAssignment? assignment,
            ChoiceBindingScope originScope,
            Equipped safeEquipped,
            EffectPool? baseEffectPool,
            List<ChoiceBinding> workingBindings,
            ref ChoiceBindingIndex workingIndex,
            ref EffectPool? evalPool,
            Dictionary<FeatureSlotKey, List<ChoiceDescriptor>> nestedDescriptors,
            List<Effect> materializedEffects,
            List<MaterializedClassSkill> materializedClassSkills,
            List<FlagDefinition> materializedFlags,
            List<MaterializedSlotGrant> materializedSlots,
            ref int nextNestedOrder) {
            if (depth > MaxProjectionDepth ||
                projection == null ||
                string.IsNullOrWhiteSpace(projection.From) ||
                string.IsNullOrWhiteSpace(projection.Aspect)) {
                return;
            }

            var targets = ResolveProjectionTargets(workingIndex, catalog, projection, originScope);
            if (targets.Count == 0) {
                return;
            }

            var featureKey = new FeatureSlotKey(classSlot, featureId);

            foreach (var (targetElement, parentChoiceId) in targets) {
                if (!targetElement.TryGetAspect(projection.Aspect, out var aspect) || aspect == null) {
                    continue;
                }

                var nestedChoiceValues = new List<string>();
                var nestedChoicesDict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                var aspectScope = ChoiceBindingScope.Local(classSlot, featureId, clsName, projectionScopeId: parentChoiceId);
                if (aspect.Choices.Count > 0) {
                    if (!nestedDescriptors.TryGetValue(featureKey, out var featureNestedList)) {
                        featureNestedList = new List<ChoiceDescriptor>();
                        nestedDescriptors[featureKey] = featureNestedList;
                    }

                    foreach (var subDesc in aspect.Choices) {
                        if (subDesc == null) continue;

                        if (subDesc.When != null && !workingIndex.EvaluateWhen(subDesc.When, aspectScope, evalPool, safeEquipped)) {
                            continue;
                        }

                        string qualifiedId = string.IsNullOrEmpty(subDesc.Id)
                            ? $"{parentChoiceId}.choice"
                            : $"{parentChoiceId}.{subDesc.Id}";
                        string qualifiedDependsOn = !string.IsNullOrEmpty(subDesc.DependsOn)
                            ? $"{parentChoiceId}.{subDesc.DependsOn}"
                            : "";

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

                        object? resolved = DynamicState.ResolveChoiceValue(
                            character,
                            catalog,
                            classSlot,
                            emittedDesc,
                            assignment?.Choices);

                        if (resolved != null) {
                            SubsystemElement? subElement = resolved as SubsystemElement;
                            string valueStr = subElement != null ? subElement.Name : (resolved.ToString() ?? "");
                            if (!string.IsNullOrWhiteSpace(valueStr)) {
                                if (subElement == null) {
                                    subElement = TryResolveCatalogElement(catalog, emittedDesc, valueStr);
                                }

                                nestedChoiceValues.Add(valueStr);
                                if (!string.IsNullOrEmpty(subDesc.Id)) {
                                    nestedChoicesDict[subDesc.Id] = resolved;
                                }
                                nestedChoicesDict[qualifiedId] = resolved;

                                workingBindings.Add(new ChoiceBinding(
                                    key: subDesc.Key,
                                    choiceId: qualifiedId,
                                    source: clsName,
                                    acquisitionLevel: acquisitionLevel,
                                    slot: classSlot,
                                    featureId: featureId,
                                    value: valueStr,
                                    element: subElement,
                                    descriptorIndex: 1000 + nextNestedOrder++,
                                    projectionScopeId: parentChoiceId));

                                workingIndex = new ChoiceBindingIndex(
                                    workingBindings.AsReadOnly(),
                                    EmptyNestedDescriptors,
                                    Array.Empty<Effect>(),
                                    Array.Empty<MaterializedClassSkill>(),
                                    Array.Empty<FlagDefinition>(),
                                    Array.Empty<MaterializedSlotGrant>());
                                if (baseEffectPool != null) {
                                    evalPool = baseEffectPool.WithChoiceBindings(workingIndex);
                                }
                            }
                        }
                    }
                }

                string[] nestedArray = nestedChoiceValues.ToArray();

                foreach (var skillTemplate in aspect.ClassSkills) {
                    if (string.IsNullOrWhiteSpace(skillTemplate)) continue;
                    string afterPositional = nestedArray.Length > 0
                        ? Effect.ExpandChoices(skillTemplate, nestedArray)
                        : skillTemplate;
                    foreach (var expanded in workingIndex.ExpandMultiValue(afterPositional, aspectScope)) {
                        string resolvedSkill = nestedChoicesDict.Count > 0
                            ? catalog.ResolveTemplate(expanded, nestedChoicesDict)
                            : expanded;
                        if (!string.IsNullOrWhiteSpace(resolvedSkill)) {
                            materializedClassSkills.Add(new MaterializedClassSkill(resolvedSkill, acquisitionLevel));
                        }
                    }
                }

                foreach (var flag in aspect.Flags) {
                    if (flag != null) {
                        materializedFlags.Add(flag);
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
                        workingIndex,
                        aspectScope,
                        catalog,
                        classSlot,
                        clsName,
                        aspectMinPrereq,
                        materializedSlots);
                }

                foreach (var aspectEffect in aspect.Effects) {
                    if (aspectEffect == null) continue;
                    Effect applied = nestedArray.Length > 0
                        ? aspectEffect.ApplyChoices(nestedArray)
                        : aspectEffect;
                    applied = applied.ApplyBindings(workingIndex, aspectScope);
                    materializedEffects.Add(applied);

                    bool effectActive = evalPool == null || applied.Toggle.On(evalPool, safeEquipped);
                    if (effectActive && applied.Slots.Count > 0) {
                        foreach (var slotGrant in applied.Slots) {
                            AddMaterializedSlotGrant(
                                slotGrant,
                                Array.Empty<string>(),
                                nestedChoicesDict,
                                workingIndex,
                                aspectScope,
                                catalog,
                                classSlot,
                                clsName,
                                aspectMinPrereq,
                                materializedSlots);
                        }
                    }

                    if (effectActive && applied.Projection != null && depth < MaxProjectionDepth) {
                        ProjectFromDirective(
                            projection: applied.Projection,
                            depth: depth + 1,
                            character: character,
                            catalog: catalog,
                            classSlot: classSlot,
                            clsName: clsName,
                            featureId: featureId,
                            acquisitionLevel: acquisitionLevel,
                            assignment: assignment,
                            originScope: aspectScope,
                            safeEquipped: safeEquipped,
                            baseEffectPool: baseEffectPool,
                            workingBindings: workingBindings,
                            workingIndex: ref workingIndex,
                            evalPool: ref evalPool,
                            nestedDescriptors: nestedDescriptors,
                            materializedEffects: materializedEffects,
                            materializedClassSkills: materializedClassSkills,
                            materializedFlags: materializedFlags,
                            materializedSlots: materializedSlots,
                            nextNestedOrder: ref nextNestedOrder);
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
            string trimmed = projection.From.Trim();
            ChoiceScopeKind kind = ChoiceScopeKind.Local;
            string innerExpr = trimmed;

            int colonIdx = trimmed.IndexOf(':');
            if (colonIdx > 0) {
                string prefix = trimmed.Substring(0, colonIdx).Trim();
                if (string.Equals(prefix, "local", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Local;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                } else if (string.Equals(prefix, "source", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Source;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                } else if (string.Equals(prefix, "character", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Character;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                }
            }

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

            for (int i = 0; i < _bindings.Count; i++) {
                var b = _bindings[i];
                if (!MatchesScope(b, scope)) {
                    continue;
                }
                if (string.Equals(b.Key, keyOrId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.ChoiceId, keyOrId, StringComparison.OrdinalIgnoreCase)) {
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

            string trimmed = expression.Trim();
            ChoiceScopeKind kind = ChoiceScopeKind.Character;
            string innerExpr = trimmed;

            int colonIdx = trimmed.IndexOf(':');
            if (colonIdx > 0) {
                string prefix = trimmed.Substring(0, colonIdx).Trim();
                if (string.Equals(prefix, "local", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Local;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                } else if (string.Equals(prefix, "source", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Source;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                } else if (string.Equals(prefix, "character", StringComparison.OrdinalIgnoreCase)) {
                    kind = ChoiceScopeKind.Character;
                    innerExpr = trimmed.Substring(colonIdx + 1).Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(innerExpr)) {
                return Array.Empty<string>();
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

            if (current is JObject jObj) {
                var token = jObj.GetValue(segment, StringComparison.OrdinalIgnoreCase);
                if (token != null) {
                    next = token;
                    return true;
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

            if (value is JValue jv) {
                string? str = jv.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(str)) {
                    target.Add(str!);
                }
                return;
            }

            if (value is JArray ja) {
                foreach (var item in ja) {
                    FlattenValue(item, target);
                }
                return;
            }

            if (value is JObject jo) {
                var props = jo.Properties().ToList();
                bool allNumeric = props.Count > 0 && props.All(p => int.TryParse(p.Name, out _));
                IEnumerable<JProperty> ordered = allNumeric
                    ? props.OrderBy(p => int.Parse(p.Name))
                    : props.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase);
                foreach (var prop in ordered) {
                    FlattenValue(prop.Value, target);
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
