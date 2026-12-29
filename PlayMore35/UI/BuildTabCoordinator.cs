using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public enum RefreshScope {
        CharacterState,
        XpOnly
    }

    public enum RightPaneMode {
        Details,
        Skills
    }

    public enum HeaderModificationKind {
        Standard,
        ClassVariant,
        SubstitutionLevel
    }

    public enum HeaderModificationMode {
        Hidden,
        Selector,
        LockedVariant
    }

    public sealed class HeaderModificationOption {
        public HeaderModificationKind Kind { get; }
        public string Id { get; }
        public string DisplayName { get; }
        public string GroupLabel { get; }

        public HeaderModificationOption(
            HeaderModificationKind kind,
            string id,
            string displayName,
            string groupLabel = "") {
            Kind = kind;
            Id = id ?? "";
            DisplayName = displayName ?? "";
            GroupLabel = groupLabel ?? "";
        }

        public override string ToString() => DisplayName;
    }

    public sealed class HeaderModificationProjection {
        public static HeaderModificationProjection Hidden { get; } = new HeaderModificationProjection(
            mode: HeaderModificationMode.Hidden,
            activeKind: HeaderModificationKind.Standard,
            activeModificationId: null,
            activeDisplayName: null,
            baseClassName: "",
            classLevel: 0,
            options: Array.Empty<HeaderModificationOption>());

        public HeaderModificationMode Mode { get; }
        public HeaderModificationKind ActiveKind { get; }
        public string? ActiveModificationId { get; }
        public string? ActiveDisplayName { get; }
        public string BaseClassName { get; }
        public int ClassLevel { get; }
        public IReadOnlyList<HeaderModificationOption> Options { get; }
        public IReadOnlyList<ValidationWarning> ActiveWarnings { get; }

        public HeaderModificationProjection(
            HeaderModificationMode mode,
            HeaderModificationKind activeKind,
            string? activeModificationId,
            string? activeDisplayName,
            string baseClassName,
            int classLevel,
            IEnumerable<HeaderModificationOption>? options,
            IEnumerable<ValidationWarning>? activeWarnings = null) {
            Mode = mode;
            ActiveKind = activeKind;
            ActiveModificationId = string.IsNullOrWhiteSpace(activeModificationId) ? null : activeModificationId;
            ActiveDisplayName = string.IsNullOrWhiteSpace(activeDisplayName) ? null : activeDisplayName;
            BaseClassName = baseClassName ?? "";
            ClassLevel = classLevel;
            Options = (options ?? Array.Empty<HeaderModificationOption>()).ToList().AsReadOnly();
            ActiveWarnings = (activeWarnings ?? Array.Empty<ValidationWarning>()).ToList().AsReadOnly();
        }
    }

    public sealed class FeatureDisplayRow {
        public ProgressionSlotKey Slot { get; }
        public string FeatureId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public GrantedClassFeature GrantedFeature { get; }
        public IReadOnlyList<ResolvedChoiceNode> ChoiceNodes { get; }
        public bool CanSwap { get; }
        public string? SourceModificationId { get; }
        public string? SourceModificationName { get; }
        public bool IsFeatureVariant { get; }
        public bool IsDeferred { get; }
        public ProgressionSlotKey? SourceModificationSlot { get; }
        public IReadOnlyList<string> ReplacedFeatureNames { get; }
        public string SubheaderText { get; }
        public bool CanRestore { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }

        public FeatureDisplayRow(
            GrantedClassFeature grantedFeature,
            IReadOnlyList<ResolvedChoiceNode>? choiceNodes = null,
            bool canSwap = false,
            string? sourceModificationId = null,
            string? sourceModificationName = null,
            bool isFeatureVariant = false,
            IEnumerable<string>? replacedFeatureNames = null,
            bool canRestore = false,
            IEnumerable<ValidationWarning>? warnings = null,
            bool isDeferred = false,
            ProgressionSlotKey? sourceModificationSlot = null) {
            GrantedFeature = grantedFeature ?? throw new ArgumentNullException(nameof(grantedFeature));
            Slot = grantedFeature.Slot;
            FeatureId = grantedFeature.ClassFeature.Id;
            DisplayName = !string.IsNullOrWhiteSpace(grantedFeature.ClassFeature.Name)
                ? grantedFeature.ClassFeature.Name
                : grantedFeature.ClassFeature.Id;
            Description = grantedFeature.ClassFeature.Description ?? "";
            ChoiceNodes = (choiceNodes ?? Array.Empty<ResolvedChoiceNode>()).ToList().AsReadOnly();
            CanSwap = canSwap;
            SourceModificationId = string.IsNullOrWhiteSpace(sourceModificationId) ? null : sourceModificationId;
            SourceModificationName = string.IsNullOrWhiteSpace(sourceModificationName) ? null : sourceModificationName;
            IsFeatureVariant = isFeatureVariant;
            IsDeferred = isDeferred;
            SourceModificationSlot = sourceModificationSlot;
            var replacedList = (replacedFeatureNames ?? Array.Empty<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .ToList();
            ReplacedFeatureNames = replacedList.AsReadOnly();
            if (isDeferred) {
                string modName = SourceModificationName ?? SourceModificationId ?? "";
                SubheaderText = sourceModificationSlot != null
                    ? $"via {modName} ({sourceModificationSlot.Source} {sourceModificationSlot.Level})"
                    : $"via {modName}";
            } else if (isFeatureVariant && replacedList.Count > 0) {
                SubheaderText = $"Variant {string.Join(" + ", replacedList)}";
            } else {
                SubheaderText = "";
            }
            CanRestore = isDeferred ? false : canRestore;
            Warnings = (warnings ?? Array.Empty<ValidationWarning>()).ToList().AsReadOnly();
        }
    }

    public sealed class TopStripTradeRow {
        public string ModificationId { get; }
        public string ModificationName { get; }
        public string ReplacedTraitText { get; }
        public bool CanRestore { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }

        public TopStripTradeRow(
            string modificationId,
            string modificationName,
            string replacedTraitText,
            bool canRestore = true,
            IEnumerable<ValidationWarning>? warnings = null) {
            ModificationId = modificationId ?? "";
            ModificationName = string.IsNullOrWhiteSpace(modificationName) ? ModificationId : modificationName;
            ReplacedTraitText = replacedTraitText ?? "";
            CanRestore = canRestore;
            Warnings = (warnings ?? Array.Empty<ValidationWarning>()).ToList().AsReadOnly();
        }
    }

    public sealed class TopStripProjection {
        public static TopStripProjection Hidden { get; } = new TopStripProjection(
            canOpenPicker: false,
            appliedTrades: Array.Empty<TopStripTradeRow>());

        public bool CanOpenPicker { get; }
        public IReadOnlyList<TopStripTradeRow> AppliedTrades { get; }
        public bool IsVisible => CanOpenPicker || AppliedTrades.Count > 0;

        public TopStripProjection(
            bool canOpenPicker,
            IEnumerable<TopStripTradeRow>? appliedTrades = null) {
            CanOpenPicker = canOpenPicker;
            AppliedTrades = (appliedTrades ?? Array.Empty<TopStripTradeRow>()).ToList().AsReadOnly();
        }
    }

    public sealed class ReservedFeatSlotRow {
        public ProgressionSlotKey Slot { get; }
        public string SlotLabel { get; }
        public string SourceModificationId { get; }
        public string SourceModificationName { get; }
        public ProgressionSlotKey SourceModificationSlot { get; }
        public string ReservedByText { get; }

        public ReservedFeatSlotRow(
            ProgressionSlotKey slot,
            string slotLabel,
            string sourceModificationId,
            string sourceModificationName,
            ProgressionSlotKey sourceModificationSlot) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            SlotLabel = slotLabel ?? "";
            SourceModificationId = sourceModificationId ?? "";
            SourceModificationName = string.IsNullOrWhiteSpace(sourceModificationName) ? SourceModificationId : sourceModificationName;
            SourceModificationSlot = sourceModificationSlot ?? throw new ArgumentNullException(nameof(sourceModificationSlot));
            ReservedByText = $"Reserved by {SourceModificationName} ({SourceModificationSlot.Source} {SourceModificationSlot.Level})";
        }
    }

    public sealed class LevelModificationProjection {
        public int LevelIndex { get; }
        public HeaderModificationProjection Header { get; }
        public TopStripProjection TopStrip { get; }
        public IReadOnlyList<FeatureDisplayRow> Features { get; }
        public IReadOnlyList<ReservedFeatSlotRow> ReservedFeatSlots { get; }

        public LevelModificationProjection(
            int levelIndex,
            HeaderModificationProjection header,
            IEnumerable<FeatureDisplayRow>? features = null,
            TopStripProjection? topStrip = null,
            IEnumerable<ReservedFeatSlotRow>? reservedFeatSlots = null) {
            LevelIndex = levelIndex;
            Header = header ?? HeaderModificationProjection.Hidden;
            TopStrip = topStrip ?? TopStripProjection.Hidden;
            Features = (features ?? Array.Empty<FeatureDisplayRow>()).ToList().AsReadOnly();
            ReservedFeatSlots = (reservedFeatSlots ?? Array.Empty<ReservedFeatSlotRow>()).ToList().AsReadOnly();
        }
    }

    public sealed class LevelRowSummary {
        public int LevelNumber { get; }
        public string ClassName { get; }
        public int ClassLevel { get; }
        public string HitDieLabel { get; }
        public int RolledHp { get; }
        public bool IsAbilityIncrementEligible { get; }
        public string AbilityIncrement { get; }
        public int RemainingSkillPoints { get; }

        public LevelRowSummary(
            int levelNumber,
            string className,
            int classLevel,
            string hitDieLabel,
            int rolledHp,
            bool isAbilityIncrementEligible,
            string abilityIncrement,
            int remainingSkillPoints) {
            LevelNumber = levelNumber;
            ClassName = className;
            ClassLevel = classLevel;
            HitDieLabel = hitDieLabel;
            RolledHp = rolledHp;
            IsAbilityIncrementEligible = isAbilityIncrementEligible;
            AbilityIncrement = abilityIncrement;
            RemainingSkillPoints = remainingSkillPoints;
        }
    }

    public sealed class BuildTabCoordinator {
        private const string MODIFIER_FORMAT = "+#;–#;\"\"";
        private ICharacterSession? _session;

        public ICharacterSession? Session => _session;
        public RightPaneMode RightPaneMode { get; private set; } = RightPaneMode.Details;
        public int SelectedLevelIndex { get; private set; } = -1;

        public event Action<RefreshScope>? RefreshRequested;
        public event EventHandler? CharacterStateChanged;

        public BuildTabCoordinator() { }

        public BuildTabCoordinator(ICharacterSession session) {
            BindSession(session);
        }

        public void BindSession(ICharacterSession session) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            ClampSelectedLevelIndex();
            RefreshFromSession();
        }

        public void RefreshFromSession() {
            if (_session == null) {
                return;
            }
            ClampSelectedLevelIndex();
            RefreshRequested?.Invoke(RefreshScope.CharacterState);
        }

        public void SetRightPaneMode(RightPaneMode mode) {
            if (RightPaneMode == mode) {
                return;
            }
            RightPaneMode = mode;
            if (_session != null) {
                RefreshRequested?.Invoke(RefreshScope.CharacterState);
            }
        }

        public void SelectLevel(int levelIndex) {
            int count = CurrentLevelCount;
            int clamped = count == 0 ? -1 : Math.Max(0, Math.Min(levelIndex, count - 1));
            if (SelectedLevelIndex == clamped) {
                return;
            }
            SelectedLevelIndex = clamped;
            if (_session != null) {
                RefreshRequested?.Invoke(RefreshScope.CharacterState);
            }
        }

        private void ClampSelectedLevelIndex() {
            int count = CurrentLevelCount;
            if (count == 0) {
                SelectedLevelIndex = -1;
            } else if (SelectedLevelIndex < 0 || SelectedLevelIndex >= count) {
                SelectedLevelIndex = Math.Max(0, Math.Min(SelectedLevelIndex, count - 1));
            }
        }

        public void NotifySessionChanged(RefreshScope scope = RefreshScope.CharacterState) {
            if (_session == null) {
                return;
            }
            RefreshRequested?.Invoke(scope);
            if (scope == RefreshScope.CharacterState) {
                CharacterStateChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public string Name => _session?.Character.name ?? "";
        public string Alignment => _session?.Character.alignment ?? "";
        public string Gender => _session?.Character.gender ?? "";
        public string Race => _session?.Character.race ?? "";

        public IReadOnlyList<string> AvailableRaces =>
            _session?.Catalog.Races.Keys.OrderBy(r => r).ToList()
            ?? (IReadOnlyList<string>)Array.Empty<string>();

        public void SetName(string name) {
            var session = RequireSession();
            session.SetIdentity(name ?? "", Alignment, Gender, Race);
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public void SetAlignment(string alignment) {
            var session = RequireSession();
            session.SetIdentity(Name, alignment ?? "", Gender, Race);
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public void SetGender(string gender) {
            var session = RequireSession();
            session.SetIdentity(Name, Alignment, gender ?? "", Race);
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public void SetRace(string race) {
            var session = RequireSession();
            session.SetIdentity(Name, Alignment, Gender, race ?? "");
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public bool SetAssignedAbilityScore(string ability, string rawText) {
            var session = RequireSession();
            bool parsed = int.TryParse(rawText, out int scoreValue);
            session.SetAssignedAbilityScore(ability, parsed ? scoreValue : 0);
            NotifySessionChanged(RefreshScope.CharacterState);
            return parsed;
        }

        public int GetAssignedAbilityScore(string ability) {
            if (_session == null) {
                return 0;
            }
            return _session.Character.assignedAbilityScores.TryGetValue(ability, out int val) ? val : 0;
        }

        public int GetRacialAbilityModifier(string ability) {
            if (_session == null) {
                return 0;
            }
            Race race = _session.Catalog.GetRace(Race);
            return GetRacialModifier(race, ability);
        }

        public string GetRacialAbilityModifierText(string ability) {
            return GetRacialAbilityModifier(ability).ToString(MODIFIER_FORMAT);
        }

        public int GetTotalAbilityScore(string ability) {
            if (_session == null) {
                return 0;
            }
            return GetAssignedAbilityScore(ability)
                + GetRacialAbilityModifier(ability)
                + GetAbilityLevelIncrementCount(ability);
        }

        public int TotalExperience => _session?.Character.TotalExperience() ?? 0;
        public int ExperienceToNextLevel => _session?.ExperienceToNextLevel() ?? 0;
        public int CurrentLevelCount => _session?.Character.classLevels.Count ?? 0;

        public int TotalHp {
            get {
                if (_session == null) {
                    return 0;
                }
                int conMod = ConModifier;
                int hp = 0;
                foreach (int roll in _session.Character.rolledHitDice) {
                    if (roll <= 0) {
                        continue;
                    }
                    hp += Math.Max(1, roll + conMod);
                }
                return hp;
            }
        }

        public int ConModifier => GetAbilityModifier(CON);

        public int GetAbilityModifier(string ability) {
            if (_session == null) {
                return 0;
            }
            return (int)Math.Floor((GetTotalAbilityScore(ability) - 10) / 2.0);
        }

        public string GetAbilityModifierText(string ability) {
            int mod = GetAbilityModifier(ability);
            return mod >= 0 ? $"+{mod}" : mod.ToString();
        }

        public int GetAbilityLevelIncrementCount(string ability) {
            if (_session == null) {
                return 0;
            }
            int count = 0;
            int maxLevel = CurrentLevelCount;
            foreach (var kvp in _session.Character.abilityScoreIncrements) {
                if (kvp.Key <= maxLevel && string.Equals(kvp.Value, ability, StringComparison.OrdinalIgnoreCase)) {
                    count++;
                }
            }
            return count;
        }

        public IReadOnlyList<GrantedClassFeature> GetGrantedClassFeatures(int levelIndex) {
            if (_session == null) {
                return Array.Empty<GrantedClassFeature>();
            }
            return _session.GetGrantedClassFeatures(levelIndex);
        }

        public string GetClassFeatureSummary(int levelIndex) {
            var features = GetGrantedClassFeatures(levelIndex);
            if (features.Count == 0) {
                return "";
            }
            return string.Join(", ", features
                .Select(f => f.ClassFeature.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n)));
        }

        public string LatestXpSessionSummary {
            get {
                var sessions = XpSessions;
                if (sessions.Count == 0) {
                    return "";
                }
                var last = sessions[sessions.Count - 1];
                string desc = string.IsNullOrWhiteSpace(last.Description) ? "Session" : last.Description;
                return $"{desc} ({LedgerFormatters.FormatXpAmount(last.Xp)})";
            }
        }

        public IReadOnlyList<XpSessionEntry> XpSessions =>
            _session == null
                ? (IReadOnlyList<XpSessionEntry>)Array.Empty<XpSessionEntry>()
                : _session.Character.sessions
                    .OrderBy(s => s.GameRound)
                    .ThenBy(s => s.RealDate)
                    .ToList();

        public bool TryAddXpSession(string? xpText, string? description, DateTime? realDate = null) {
            var session = RequireSession();
            if (!int.TryParse(xpText, out int xpValue)) {
                return false;
            }
            DateTime resolvedDate = realDate ?? DateTime.Today;
            long gameRound = session.Timeline.CurrentRound;
            session.AddXpSession(new XpSessionEntry(xpValue, description ?? "", gameRound, resolvedDate));
            NotifySessionChanged(RefreshScope.XpOnly);
            return true;
        }

        public void RemoveXpSession(XpSessionEntry entry) {
            var session = RequireSession();
            if (entry == null) {
                throw new ArgumentNullException(nameof(entry));
            }
            session.RemoveXpSession(entry);
            NotifySessionChanged(RefreshScope.XpOnly);
        }

        public IReadOnlyList<string> AvailableClasses =>
            _session?.Catalog.Classes.Keys.OrderBy(c => c).ToList()
            ?? (IReadOnlyList<string>)Array.Empty<string>();

        public LevelRowSummary GetLevelRow(int levelIndex) {
            var session = RequireSession();
            string className = session.Character.classLevels[levelIndex];
            int classLevel = 0;
            for (int i = 0; i <= levelIndex; i++) {
                if (string.Equals(session.Character.classLevels[i], className, StringComparison.Ordinal)) {
                    classLevel++;
                }
            }
            var resolvedLevel = session.ClassProgression.GetLevel(levelIndex);
            string hitDieLabel = resolvedLevel.HitDie > 0
                ? $"d{resolvedLevel.HitDie}"
                : "";
            int rolledHp = levelIndex < session.Character.rolledHitDice.Count
                ? session.Character.rolledHitDice[levelIndex]
                : 0;
            int levelNumber = levelIndex + 1;
            bool isIncrementEligible = session.IsAbilityIncrementLevel(levelNumber);
            string increment = session.Character.abilityScoreIncrements.TryGetValue(levelNumber, out string? inc)
                ? inc
                : "";
            int remainingPoints = session.SkillPointsRemainingAtLevel(levelIndex);
            return new LevelRowSummary(
                levelNumber,
                className,
                classLevel,
                hitDieLabel,
                rolledHp,
                isIncrementEligible,
                increment,
                remainingPoints
            );
        }

        public void AddLevel() {
            var session = RequireSession();
            session.AddLevel();
            SelectedLevelIndex = CurrentLevelCount - 1;
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public void SetClassLevel(int levelIndex, string className) {
            var session = RequireSession();
            session.SetClassLevel(levelIndex, className ?? "");
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public LevelModificationProjection GetLevelModificationProjection(int levelIndex) {
            if (_session == null || levelIndex < 0 || levelIndex >= CurrentLevelCount) {
                return new LevelModificationProjection(levelIndex, HeaderModificationProjection.Hidden);
            }

            var opts = _session.GetLevelModificationOptions(levelIndex);
            if (string.IsNullOrWhiteSpace(opts.BaseClassName) || opts.ClassLevel <= 0) {
                return new LevelModificationProjection(levelIndex, HeaderModificationProjection.Hidden);
            }

            var features = BuildFeatureDisplayRows(_session, levelIndex, opts);
            var topStrip = BuildTopStripProjection(_session, levelIndex, opts);
            var reservedFeatSlots = BuildReservedFeatSlotRows(_session, levelIndex);

            if (opts.IsLockedToVariant) {
                return new LevelModificationProjection(
                    levelIndex,
                    new HeaderModificationProjection(
                        mode: HeaderModificationMode.LockedVariant,
                        activeKind: HeaderModificationKind.ClassVariant,
                        activeModificationId: opts.ActiveVariantId,
                        activeDisplayName: opts.ActiveVariantName,
                        baseClassName: opts.BaseClassName,
                        classLevel: opts.ClassLevel,
                        options: Array.Empty<HeaderModificationOption>()),
                    features,
                    topStrip,
                    reservedFeatSlots);
            }

            if (opts.EligibleVariants.Count == 0 && opts.EligibleSubstitutionLevels.Count == 0) {
                return new LevelModificationProjection(levelIndex, HeaderModificationProjection.Hidden, features, topStrip, reservedFeatSlots);
            }

            var options = new List<HeaderModificationOption> {
                new HeaderModificationOption(HeaderModificationKind.Standard, "", "Standard")
            };
            foreach (var variant in opts.EligibleVariants) {
                options.Add(new HeaderModificationOption(
                    HeaderModificationKind.ClassVariant,
                    variant.Id,
                    $"{variant.Name} (Variant)",
                    "Class Variants"));
            }
            foreach (var sub in opts.EligibleSubstitutionLevels) {
                options.Add(new HeaderModificationOption(
                    HeaderModificationKind.SubstitutionLevel,
                    sub.Id,
                    sub.Name,
                    "Substitution Levels"));
            }

            bool hasActiveVariant = !string.IsNullOrWhiteSpace(opts.ActiveVariantId);
            bool hasActiveSub = !hasActiveVariant && !string.IsNullOrWhiteSpace(opts.ActiveSubstitutionLevelId);
            HeaderModificationKind activeKind = hasActiveVariant
                ? HeaderModificationKind.ClassVariant
                : (hasActiveSub ? HeaderModificationKind.SubstitutionLevel : HeaderModificationKind.Standard);
            string? activeId = hasActiveVariant
                ? opts.ActiveVariantId
                : (hasActiveSub ? opts.ActiveSubstitutionLevelId : null);
            string? activeName = hasActiveVariant
                ? opts.ActiveVariantName
                : (hasActiveSub ? opts.ActiveSubstitutionLevelName : null);

            IReadOnlyList<ValidationWarning> activeWarnings = Array.Empty<ValidationWarning>();
            if (hasActiveSub) {
                activeWarnings = _session.ValidateProgressionChoice(new ProgressionChoiceContext(
                    ProgressionChoiceDomain.ClassModification,
                    opts.ActiveSubstitutionLevelId!,
                    acquisitionLevel: levelIndex + 1,
                    slot: ProgressionSlotKey.Class(opts.BaseClassName, opts.ClassLevel)));
            }

            return new LevelModificationProjection(
                levelIndex,
                new HeaderModificationProjection(
                    mode: HeaderModificationMode.Selector,
                    activeKind: activeKind,
                    activeModificationId: activeId,
                    activeDisplayName: activeName,
                    baseClassName: opts.BaseClassName,
                    classLevel: opts.ClassLevel,
                    options: options,
                    activeWarnings: activeWarnings),
                features,
                topStrip,
                reservedFeatSlots);
        }

        private static IReadOnlyList<ReservedFeatSlotRow> BuildReservedFeatSlotRows(
            ICharacterSession session,
            int levelIndex) {
            var resolvedLevel = session.ClassProgression.GetLevel(levelIndex);
            if (resolvedLevel.IsEmpty || resolvedLevel.Slot == null || resolvedLevel.ReservedBonusFeatSlots.Count == 0) {
                return Array.Empty<ReservedFeatSlotRow>();
            }
            var rows = new List<ReservedFeatSlotRow>(resolvedLevel.ReservedBonusFeatSlots.Count);
            string slotLabel = $"{resolvedLevel.Slot.Source} Feat";
            foreach (var res in resolvedLevel.ReservedBonusFeatSlots) {
                rows.Add(new ReservedFeatSlotRow(
                    slot: resolvedLevel.Slot,
                    slotLabel: slotLabel,
                    sourceModificationId: res.SourceModificationId,
                    sourceModificationName: res.SourceModificationName,
                    sourceModificationSlot: res.SourceSlot));
            }
            return rows.AsReadOnly();
        }

        private static TopStripProjection BuildTopStripProjection(
            ICharacterSession session,
            int levelIndex,
            LevelModificationOptions opts) {
            var resolvedLevel = session.ClassProgression.GetLevel(levelIndex);
            bool canOpenPicker = opts.TopStripEligible.Count > 0;
            if (resolvedLevel.IsEmpty || (resolvedLevel.AppliedTopStripModifications.Count == 0 && !canOpenPicker)) {
                return TopStripProjection.Hidden;
            }

            int levelNumber = levelIndex + 1;
            var appliedRows = new List<TopStripTradeRow>(resolvedLevel.AppliedTopStripModifications.Count);
            foreach (var applied in resolvedLevel.AppliedTopStripModifications) {
                var warnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                    ProgressionChoiceDomain.ClassModification,
                    applied.ModificationId,
                    acquisitionLevel: levelNumber,
                    slot: applied.Slot));
                appliedRows.Add(new TopStripTradeRow(
                    modificationId: applied.ModificationId,
                    modificationName: applied.ModificationName,
                    replacedTraitText: applied.ReplacedTraitSummary,
                    canRestore: applied.CanRestore,
                    warnings: warnings));
            }

            return new TopStripProjection(canOpenPicker, appliedRows);
        }

        private static IReadOnlyList<FeatureDisplayRow> BuildFeatureDisplayRows(
            ICharacterSession session,
            int levelIndex,
            LevelModificationOptions opts) {
            var resolvedLevel = session.ClassProgression.GetLevel(levelIndex);
            var grantedFeatures = session.GetGrantedClassFeatures(levelIndex);
            if (resolvedLevel.IsEmpty || grantedFeatures.Count == 0) {
                return Array.Empty<FeatureDisplayRow>();
            }

            int levelNumber = levelIndex + 1;
            var rows = new List<FeatureDisplayRow>(grantedFeatures.Count);
            var warningCache = new Dictionary<string, IReadOnlyList<ValidationWarning>>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < grantedFeatures.Count; i++) {
                var granted = grantedFeatures[i];
                var resolvedFeature = i < resolvedLevel.Features.Count
                    ? resolvedLevel.Features[i]
                    : null;

                var choiceNodes = ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, granted, levelNumber);
                bool canSwap = opts.PerFeatureEligible.TryGetValue(granted.ClassFeature.Id, out var eligibleMods) &&
                               eligibleMods.Count > 0;

                string? sourceModId = resolvedFeature?.SourceModificationId;
                bool isDeferred = resolvedFeature?.IsDeferred ?? false;
                IReadOnlyList<ValidationWarning> modWarnings = Array.Empty<ValidationWarning>();
                if (!string.IsNullOrWhiteSpace(sourceModId) && !isDeferred) {
                    if (!warningCache.TryGetValue(sourceModId!, out modWarnings)) {
                        modWarnings = session.ValidateProgressionChoice(new ProgressionChoiceContext(
                            ProgressionChoiceDomain.ClassModification,
                            sourceModId!,
                            acquisitionLevel: levelNumber,
                            slot: granted.Slot));
                        warningCache[sourceModId!] = modWarnings;
                    }
                }

                rows.Add(new FeatureDisplayRow(
                    grantedFeature: granted,
                    choiceNodes: choiceNodes,
                    canSwap: canSwap,
                    sourceModificationId: sourceModId,
                    sourceModificationName: resolvedFeature?.SourceModificationName,
                    isFeatureVariant: resolvedFeature?.IsFeatureVariant ?? false,
                    replacedFeatureNames: resolvedFeature?.ReplacedFeatureNames,
                    canRestore: resolvedFeature?.CanRestore ?? false,
                    warnings: modWarnings,
                    isDeferred: isDeferred,
                    sourceModificationSlot: resolvedFeature?.SourceModificationSlot));
            }

            return rows.AsReadOnly();
        }

        public void RemoveFeatureModification(int levelIndex, string modificationId) {
            var session = RequireSession();
            if (levelIndex < 0 || levelIndex >= CurrentLevelCount) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }
            if (string.IsNullOrWhiteSpace(modificationId)) {
                return;
            }

            var level = session.ClassProgression.GetLevel(levelIndex);
            if (level.IsEmpty || level.Slot == null) {
                return;
            }

            session.RemoveFeatureModification(level.Slot, modificationId);
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public void ApplyHeaderModification(int levelIndex, HeaderModificationKind kind, string? modificationId) {
            var session = RequireSession();
            if (levelIndex < 0 || levelIndex >= CurrentLevelCount) {
                throw new ArgumentOutOfRangeException(nameof(levelIndex), $"Level index {levelIndex} is out of range.");
            }

            var level = session.ClassProgression.GetLevel(levelIndex);
            if (level.IsEmpty || string.IsNullOrWhiteSpace(level.BaseClassName)) {
                return;
            }

            using (session.BeginBatch()) {
                switch (kind) {
                    case HeaderModificationKind.Standard:
                        if (level.ClassLevel == 1) {
                            session.SetClassVariant(level.BaseClassName, null);
                        }
                        if (level.Slot != null) {
                            session.SetSubstitutionLevel(level.Slot, null);
                        }
                        break;
                    case HeaderModificationKind.ClassVariant:
                        if (level.ClassLevel != 1) {
                            throw new InvalidOperationException(
                                $"Class variants can only be selected at class level 1 (got {level.BaseClassName} {level.ClassLevel}).");
                        }
                        session.SetClassVariant(level.BaseClassName, modificationId);
                        break;
                    case HeaderModificationKind.SubstitutionLevel:
                        if (level.ClassLevel == 1) {
                            session.SetClassVariant(level.BaseClassName, null);
                        }
                        if (level.Slot != null) {
                            session.SetSubstitutionLevel(level.Slot, modificationId);
                        }
                        break;
                }
            }

            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public bool SetRolledHp(int levelIndex, string rawText) {
            var session = RequireSession();
            bool parsed = int.TryParse(rawText, out int roll) && roll > 0;
            session.SetRolledHp(levelIndex, parsed ? roll : 0);
            NotifySessionChanged(RefreshScope.CharacterState);
            return parsed;
        }

        public void SetAbilityIncrement(int levelIndex, string ability) {
            var session = RequireSession();
            session.SetAbilityIncrement(levelIndex + 1, ability ?? "");
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public IReadOnlyList<string> ActiveSkills =>
            _session?.Character.skillRanks.Keys.ToList()
            ?? (IReadOnlyList<string>)Array.Empty<string>();

        public IReadOnlyList<string> AvailableSkillsToAdd =>
            _session == null
                ? (IReadOnlyList<string>)Array.Empty<string>()
                : SKILLS_LIST.Where(s => !_session.Character.skillRanks.ContainsKey(s)).ToList();

        public bool AddSkill(string skill) {
            var session = RequireSession();
            if (!SKILLS_LIST.Contains(skill) || session.Character.skillRanks.ContainsKey(skill)) {
                return false;
            }
            if (session.Character.classLevels.Count == 0) {
                return false;
            }
            session.SetSkillRanks(skill, 0, 0);
            NotifySessionChanged(RefreshScope.CharacterState);
            return true;
        }

        public int GetSkillRanks(string skill, int levelIndex) {
            if (_session == null) {
                return 0;
            }
            if (_session.Character.skillRanks.TryGetValue(skill, out var list) && levelIndex >= 0 && levelIndex < list.Count) {
                return list[levelIndex];
            }
            return 0;
        }

        public bool IsClassSkill(string skill, int levelIndex) {
            return _session != null && _session.IsClassSkill(skill, levelIndex);
        }

        public bool TooManySkillRanks(string skill, int levelIndex) {
            return _session != null && _session.TooManyRanks(skill, levelIndex);
        }

        public void SetSkillRanks(string skill, int levelIndex, int ranks) {
            var session = RequireSession();
            session.SetSkillRanks(skill, levelIndex, Math.Max(0, ranks));
            NotifySessionChanged(RefreshScope.CharacterState);
        }

        public bool SetSkillRanks(string skill, int levelIndex, string rawText) {
            bool parsed = int.TryParse(rawText, out int ranks) && ranks >= 0;
            SetSkillRanks(skill, levelIndex, parsed ? ranks : 0);
            return parsed;
        }

        public string XpPillText {
            get {
                int totalXp = TotalExperience;
                int xpNeeded = ExperienceToNextLevel;
                int nextLevel = CurrentLevelCount + 1;
                string nextPart = xpNeeded <= 0
                    ? "Level Up!"
                    : $"{xpNeeded:#,###} to Lv {nextLevel}";
                return $"{totalXp:#,##0} XP · {nextPart}";
            }
        }

        private static int GetRacialModifier(Race race, string ability) {
            if (ability == STR) return race.Str;
            if (ability == DEX) return race.Dex;
            if (ability == CON) return race.Con;
            if (ability == INT) return race.Int;
            if (ability == WIS) return race.Wis;
            if (ability == CHA) return race.Cha;
            throw new ArgumentException($"Unknown ability '{ability}'.", nameof(ability));
        }

        private ICharacterSession RequireSession() {
            if (_session == null) {
                throw new InvalidOperationException("No character session is bound.");
            }
            return _session;
        }
    }
}
