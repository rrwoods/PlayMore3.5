using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public sealed class AbilityScoreProjection {
        public string Ability { get; }
        public int AssignedScore { get; }
        public string AssignedScoreText { get; }
        public int RacialModifier { get; }
        public string RacialModifierText { get; }
        public int TotalScore { get; }
        public string TotalScoreText { get; }

        public AbilityScoreProjection(
            string ability,
            int assignedScore,
            int racialModifier,
            string racialModifierText,
            int totalScore
        ) {
            Ability = ability;
            AssignedScore = assignedScore;
            AssignedScoreText = assignedScore.ToString();
            RacialModifier = racialModifier;
            RacialModifierText = racialModifierText;
            TotalScore = totalScore;
            TotalScoreText = totalScore.ToString();
        }
    }

    public sealed class SkillCellProjection {
        public string Skill { get; }
        public int LevelIndex { get; }
        public int Ranks { get; }
        public bool IsClassSkill { get; }
        public bool HasTooManyRanks { get; }
        public string DisplayText { get; }

        public SkillCellProjection(
            string skill,
            int levelIndex,
            int ranks,
            bool isClassSkill,
            bool hasTooManyRanks
        ) {
            Skill = skill;
            LevelIndex = levelIndex;
            Ranks = ranks;
            IsClassSkill = isClassSkill;
            HasTooManyRanks = hasTooManyRanks;
            DisplayText = hasTooManyRanks
                ? $"  {ranks}  "
                : ranks.ToString("#;#;\"\"");
        }
    }

    public sealed class LevelRowProjection {
        public int LevelIndex { get; }
        public int LevelNumber { get; }
        public string ClassName { get; }
        public string HitDieLabel { get; }
        public int RolledHp { get; }
        public string RolledHpText { get; }
        public bool IsRolledHpPlaceholder { get; }
        public bool IsAbilityIncrementEligible { get; }
        public string AbilityIncrement { get; }

        public LevelRowProjection(
            int levelIndex,
            string className,
            string hitDieLabel,
            int rolledHp,
            bool isAbilityIncrementEligible,
            string abilityIncrement
        ) {
            LevelIndex = levelIndex;
            LevelNumber = levelIndex + 1;
            ClassName = className;
            HitDieLabel = hitDieLabel;
            RolledHp = rolledHp;
            IsRolledHpPlaceholder = rolledHp <= 0;
            RolledHpText = rolledHp > 0 ? rolledHp.ToString() : hitDieLabel;
            IsAbilityIncrementEligible = isAbilityIncrementEligible;
            AbilityIncrement = abilityIncrement;
        }
    }

    public sealed class FeatSlotProjection {
        public ProgressionSlotKey Slot { get; }
        public int LevelIndex { get; }
        public int LevelNumber { get; }
        public string PlaceholderText { get; }
        public string SelectedFeat { get; }
        public bool IsSelected { get; }
        public bool IsPlaceholder { get; }
        public string DisplayText { get; }

        public FeatSlotProjection(
            ProgressionSlotKey slot,
            int levelNumber,
            string placeholderText,
            string selectedFeat
        ) {
            Slot = slot;
            LevelNumber = levelNumber;
            LevelIndex = levelNumber - 1;
            PlaceholderText = placeholderText;
            SelectedFeat = selectedFeat ?? "";
            IsSelected = !string.IsNullOrEmpty(SelectedFeat);
            IsPlaceholder = !IsSelected;
            DisplayText = IsSelected ? SelectedFeat : PlaceholderText;
        }
    }

    public sealed class ProgressionSlotItemProjection {
        public int SlotIndex { get; }
        public bool IsSwapBonusSlot { get; }
        public string ElementName { get; }
        public SubsystemElement? Element { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }

        public ProgressionSlotItemProjection(
            int slotIndex,
            bool isSwapBonusSlot,
            string elementName,
            SubsystemElement? element,
            IReadOnlyList<ValidationWarning>? warnings = null
        ) {
            SlotIndex = slotIndex;
            IsSwapBonusSlot = isSwapBonusSlot;
            ElementName = elementName ?? "";
            Element = element;
            Warnings = warnings ?? Array.Empty<ValidationWarning>();
        }
    }

    public sealed class ProgressionSlotGroupProjection {
        public int LevelIndex { get; }
        public int LevelNumber { get; }
        public string SubsystemId { get; }
        public string SlotGroup { get; }
        public string Label { get; }
        public string Source { get; }
        public string ElementType { get; }
        public string? Filter { get; }
        public ProgressionSlotKey GrantKey { get; }
        public int BaseSlotCount { get; }
        public bool CanSwap { get; }
        public string SwappedOutElement { get; }
        public SubsystemElement? SwappedOutSubsystemElement { get; }
        public string SwappedInElement { get; }
        public bool HasSwappedOut { get; }
        public int EffectiveSlotCount { get; }
        public IReadOnlyList<ProgressionSlotItemProjection> Slots { get; }

        public ProgressionSlotGroupProjection(
            int levelIndex,
            SubsystemProgressionSlotDescriptor descriptor,
            bool hasSwappedOut,
            SubsystemElement? swappedOutSubsystemElement,
            IReadOnlyList<ProgressionSlotItemProjection> slots
        ) {
            LevelIndex = levelIndex;
            LevelNumber = levelIndex + 1;
            SubsystemId = descriptor.SubsystemId;
            SlotGroup = descriptor.SlotGroup;
            Label = descriptor.Label;
            Source = descriptor.Source;
            ElementType = descriptor.ElementType;
            Filter = descriptor.Filter;
            GrantKey = descriptor.GrantKey;
            BaseSlotCount = descriptor.SlotCount;
            CanSwap = descriptor.CanSwap;
            SwappedOutElement = descriptor.SwappedOutElement ?? "";
            SwappedOutSubsystemElement = swappedOutSubsystemElement;
            SwappedInElement = descriptor.SwappedInElement ?? "";
            HasSwappedOut = hasSwappedOut;
            EffectiveSlotCount = slots.Count;
            Slots = slots;
        }
    }

    public enum FeatChoiceKind {
        LegacyDropdown,
        LegacyFreeText,
        CharacterClass,
        SubsystemElement
    }

    public sealed class FeatChoiceProjection {
        public ProgressionSlotKey Slot { get; }
        public string ChoiceId { get; }
        public string Label { get; }
        public FeatChoiceKind Kind { get; }
        public ChoiceDescriptor? Descriptor { get; }
        public bool RequiresUserSelection { get; }
        public IReadOnlyList<string> Options { get; }
        public string SelectedValue { get; }
        public SubsystemElement? SelectedElement { get; }
        public string ElementType { get; }
        public string? Filter { get; }
        public string TargetSource { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }

        public FeatChoiceProjection(
            ProgressionSlotKey slot,
            string choiceId,
            string label,
            FeatChoiceKind kind,
            ChoiceDescriptor? descriptor,
            bool requiresUserSelection,
            IReadOnlyList<string> options,
            string selectedValue,
            SubsystemElement? selectedElement,
            string elementType,
            string? filter,
            string targetSource,
            IReadOnlyList<ValidationWarning> warnings
        ) {
            Slot = slot;
            ChoiceId = choiceId ?? "";
            Label = label ?? "";
            Kind = kind;
            Descriptor = descriptor;
            RequiresUserSelection = requiresUserSelection;
            Options = options ?? Array.Empty<string>();
            SelectedValue = selectedValue ?? "";
            SelectedElement = selectedElement;
            ElementType = elementType ?? "";
            Filter = filter;
            TargetSource = targetSource ?? "";
            Warnings = warnings ?? Array.Empty<ValidationWarning>();
        }
    }

    public sealed class MultiSlotPickerCoordinator {
        private readonly CharacterSheetPresenter presenter;
        private readonly int levelIndex;
        private ProgressionSlotGroupProjection group;
        private readonly List<ProgressionSlotItemProjection> slots;
        private int activeSlotIndex;
        private string? pendingSwappedOutElement;

        internal MultiSlotPickerCoordinator(CharacterSheetPresenter presenter, int levelIndex, ProgressionSlotGroupProjection group) {
            this.presenter = presenter;
            this.levelIndex = levelIndex;
            this.group = group;
            this.slots = group.Slots.ToList();
            this.activeSlotIndex = slots.Count > 0 ? 0 : -1;
        }

        public int SlotCount => slots.Count;
        public int ActiveSlotIndex {
            get => activeSlotIndex;
            set => activeSlotIndex = value;
        }
        public ProgressionSlotGroupProjection Group => group;
        public IReadOnlyList<ProgressionSlotItemProjection> Slots => slots;
        public IReadOnlyList<SubsystemElement> RemainingElements =>
            slots.Select(s => s.Element).Where(e => e != null).Cast<SubsystemElement>().ToList();

        public void RefreshGroup(ProgressionSlotGroupProjection updatedGroup) {
            group = updatedGroup ?? throw new ArgumentNullException(nameof(updatedGroup));
            slots.Clear();
            slots.AddRange(updatedGroup.Slots);
            if (group.HasSwappedOut) {
                pendingSwappedOutElement = null;
            } else if (!string.IsNullOrEmpty(pendingSwappedOutElement) && group.CanSwap && slots.Count == group.BaseSlotCount) {
                slots.Add(new ProgressionSlotItemProjection(group.BaseSlotCount, isSwapBonusSlot: true, "", null, Array.Empty<ValidationWarning>()));
            }
            if (activeSlotIndex >= slots.Count) {
                activeSlotIndex = slots.Count - 1;
            }
        }

        public void SetPendingSwapOut(string? oldElementName) {
            if (!group.CanSwap) {
                return;
            }
            if (string.IsNullOrWhiteSpace(oldElementName)) {
                ClearSwapOut();
                return;
            }
            string oldName = oldElementName!;
            if (slots.Count > group.BaseSlotCount && !string.IsNullOrEmpty(slots[group.BaseSlotCount].ElementName)) {
                pendingSwappedOutElement = null;
                presenter.SetProgressionSwap(levelIndex, group, oldName, slots[group.BaseSlotCount].ElementName);
                ReloadSlotsFromSession();
                return;
            }
            pendingSwappedOutElement = oldName;
            if (slots.Count == group.BaseSlotCount) {
                slots.Add(new ProgressionSlotItemProjection(group.BaseSlotCount, isSwapBonusSlot: true, "", null, Array.Empty<ValidationWarning>()));
            }
            activeSlotIndex = group.BaseSlotCount;
        }

        public void ClearSwapOut() {
            pendingSwappedOutElement = null;
            if (group.HasSwappedOut) {
                presenter.ClearProgressionSwap(levelIndex, group);
                ReloadSlotsFromSession();
            } else {
                slots.Clear();
                slots.AddRange(group.Slots);
                if (activeSlotIndex >= slots.Count) {
                    activeSlotIndex = slots.Count - 1;
                }
            }
        }

        public void HandleElementsDelivered(IReadOnlyList<SubsystemElement> elements) {
            for (int i = 0; i < slots.Count; i++) {
                var elem = i < elements.Count ? elements[i] : null;
                CommitSlotElement(i, elem);
            }
            ReloadSlotsFromSession();
        }

        public void HandleElementDelivered(SubsystemElement? elem, bool isSyncablePicker) {
            if (elem == null && isSyncablePicker) {
                return;
            }
            int targetIdx = activeSlotIndex;
            if (targetIdx < 0 || targetIdx >= slots.Count) {
                return;
            }
            CommitSlotElement(targetIdx, elem);
            ReloadSlotsFromSession();
            if (elem != null) {
                AdvanceActiveSlot();
            }
        }

        private void CommitSlotElement(int slotIndex, SubsystemElement? elem) {
            if (slotIndex >= group.BaseSlotCount && !string.IsNullOrEmpty(pendingSwappedOutElement)) {
                string oldElem = pendingSwappedOutElement!;
                pendingSwappedOutElement = null;
                if (elem != null && !string.IsNullOrEmpty(elem.Name)) {
                    presenter.SetProgressionSwap(levelIndex, group, oldElem, elem.Name);
                } else {
                    presenter.ClearProgressionSlot(levelIndex, group, slotIndex);
                }
                return;
            }

            if (elem != null && !string.IsNullOrEmpty(elem.Name)) {
                presenter.SetProgressionSlot(levelIndex, group, slotIndex, elem.Name);
            } else {
                presenter.ClearProgressionSlot(levelIndex, group, slotIndex);
            }
        }

        public void HandleElementDeselected(SubsystemElement deselectedElem) {
            if (deselectedElem == null) return;
            int foundIdx = -1;
            for (int i = 0; i < slots.Count; i++) {
                var existing = slots[i].Element;
                if (existing != null &&
                    (ReferenceEquals(existing, deselectedElem) ||
                     string.Equals(existing.Name, deselectedElem.Name, StringComparison.OrdinalIgnoreCase))) {
                    foundIdx = i;
                    break;
                }
            }
            if (foundIdx >= 0) {
                presenter.ClearProgressionSlot(levelIndex, group, foundIdx);
                ReloadSlotsFromSession();
                activeSlotIndex = foundIdx;
            }
        }

        public void ClearSlot(int slotIndex) {
            if (slotIndex < 0 || slotIndex >= slots.Count) return;
            if (slotIndex >= group.BaseSlotCount && !string.IsNullOrEmpty(pendingSwappedOutElement) && !group.HasSwappedOut) {
                ClearSwapOut();
                return;
            }
            if (slotIndex >= group.BaseSlotCount) {
                pendingSwappedOutElement = null;
            }
            presenter.ClearProgressionSlot(levelIndex, group, slotIndex);
            ReloadSlotsFromSession();
            activeSlotIndex = slotIndex >= slots.Count ? slots.Count - 1 : slotIndex;
        }

        public void BindPicker(ISubsystemElementPicker picker, Action onSynced) {
            if (picker == null) throw new ArgumentNullException(nameof(picker));
            if (picker.SupportsMultiSelect) {
                picker.ElementsDelivered += elements => {
                    HandleElementsDelivered(elements);
                    onSynced?.Invoke();
                };
            } else {
                bool isSyncable = picker is ISyncableMultiSelectPicker;
                if (picker is ISyncableMultiSelectPicker syncable) {
                    syncable.ElementDeselected += deselectedElem => {
                        HandleElementDeselected(deselectedElem);
                        syncable.SyncSelectedElements(RemainingElements);
                        onSynced?.Invoke();
                    };
                }
                picker.ElementDelivered += elem => {
                    HandleElementDelivered(elem, isSyncable);
                    if (picker is ISyncableMultiSelectPicker syncablePicker) {
                        syncablePicker.SyncSelectedElements(RemainingElements);
                    }
                    onSynced?.Invoke();
                };
            }
        }

        public void SyncToPicker(ISubsystemElementPicker? picker) {
            if (picker is ISyncableMultiSelectPicker syncable) {
                syncable.SyncSelectedElements(RemainingElements);
            }
        }

        private void AdvanceActiveSlot() {
            if (slots.Count <= 1 || activeSlotIndex < 0) return;
            for (int offset = 1; offset < slots.Count; offset++) {
                int candidate = (activeSlotIndex + offset) % slots.Count;
                if (string.IsNullOrEmpty(slots[candidate].ElementName)) {
                    activeSlotIndex = candidate;
                    return;
                }
            }
            activeSlotIndex = (activeSlotIndex + 1) % slots.Count;
        }

        private void ReloadSlotsFromSession() {
            var updated = presenter.GetProgressionSlots(levelIndex)
                .FirstOrDefault(g => string.Equals(g.SubsystemId, group.SubsystemId, StringComparison.OrdinalIgnoreCase) &&
                                     string.Equals(g.SlotGroup, group.SlotGroup, StringComparison.OrdinalIgnoreCase));
            if (updated != null) {
                RefreshGroup(updated);
            }
        }
    }

    public sealed class CharacterSheetPresenter {
        private const string MODIFIER_FORMAT = "+#;–#;\"\"";

        private readonly ICharacterSession session;

        public CharacterSheetPresenter(ICharacterSession session) {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public string Name => session.Character.name;
        public string Alignment => session.Character.alignment;
        public string Gender => session.Character.gender;
        public string Race => session.Character.race;

        public IReadOnlyList<string> AvailableRaces =>
            session.Catalog.Races.Keys.OrderBy(r => r).ToList();

        public void SetName(string name) {
            session.SetIdentity(name, Alignment, Gender, Race);
        }

        public void SetAlignment(string alignment) {
            session.SetIdentity(Name, alignment, Gender, Race);
        }

        public void SetGender(string gender) {
            session.SetIdentity(Name, Alignment, gender, Race);
        }

        public void SetRace(string race) {
            session.SetIdentity(Name, Alignment, Gender, race);
        }

        public AbilityScoreProjection GetAbilityScore(string ability) {
            int assigned = session.Character.assignedAbilityScores.TryGetValue(ability, out int val) ? val : 0;
            Race race = session.Catalog.GetRace(Race);
            int racialMod = GetRacialModifier(race, ability);
            int total = (int)session.GetStatistic(GetScoreStatName(ability)).Value;
            return new AbilityScoreProjection(
                ability,
                assigned,
                racialMod,
                racialMod.ToString(MODIFIER_FORMAT),
                total
            );
        }

        public IReadOnlyList<AbilityScoreProjection> GetAbilityScores() {
            return ABILITIES.Select(GetAbilityScore).ToList();
        }

        public bool SetAssignedAbilityScore(string ability, string rawText) {
            if (int.TryParse(rawText, out int scoreValue)) {
                session.SetAssignedAbilityScore(ability, scoreValue);
                return true;
            }
            session.SetAssignedAbilityScore(ability, 0);
            return false;
        }

        public string AutomaticLanguagesText =>
            string.Join(", ", session.Catalog.GetRace(Race).AutomaticLanguages);

        public IReadOnlyList<string> AvailableBonusLanguages =>
            session.Catalog.GetRace(Race).BonusLanguages;

        public int BonusLanguageCount => session.GetBonusLanguageCount();

        public IReadOnlyList<string> BonusLanguages {
            get {
                int count = BonusLanguageCount;
                var result = new List<string>(count);
                var existing = session.Character.bonusLanguages;
                for (int i = 0; i < count; i++) {
                    result.Add(i < existing.Count ? existing[i] : "");
                }
                return result;
            }
        }

        public void SetBonusLanguage(int index, string language) {
            session.SetBonusLanguage(index, language);
        }

        public IReadOnlyList<string> AvailableSkillsToAdd =>
            SKILLS_LIST.Where(s => !session.Character.skillRanks.ContainsKey(s)).ToList();

        public IReadOnlyList<string> ActiveSkills =>
            session.Character.skillRanks.Keys.ToList();

        public bool AddSkill(string skill) {
            if (!SKILLS_LIST.Contains(skill) || session.Character.skillRanks.ContainsKey(skill)) {
                return false;
            }
            if (session.Character.classLevels.Count == 0) {
                return false;
            }
            session.SetSkillRanks(skill, 0, 0);
            return true;
        }

        public SkillCellProjection GetSkillCell(string skill, int levelIndex) {
            int ranks = 0;
            if (session.Character.skillRanks.TryGetValue(skill, out var list) && levelIndex >= 0 && levelIndex < list.Count) {
                ranks = list[levelIndex];
            }
            return new SkillCellProjection(
                skill,
                levelIndex,
                ranks,
                session.IsClassSkill(skill, levelIndex),
                session.TooManyRanks(skill, levelIndex)
            );
        }

        public int GetTotalSkillRanks(string skill) => session.TotalSkillRanks(skill);

        public string GetSkillPointsRemainingText(int levelIndex) {
            int remaining = session.SkillPointsRemainingAtLevel(levelIndex);
            if (remaining > 1) {
                return $"{remaining} skill points remaining";
            }
            if (remaining == 1) {
                return "1 skill point remaining";
            }
            if (remaining == 0) {
                return "";
            }
            return $"{-remaining} too many skill points";
        }

        public bool SetSkillRanks(string skill, int levelIndex, string rawText) {
            if (int.TryParse(rawText, out int ranks) && ranks >= 0) {
                session.SetSkillRanks(skill, levelIndex, ranks);
                return true;
            }
            session.SetSkillRanks(skill, levelIndex, 0);
            return false;
        }

        public string XpToNextLevelText {
            get {
                int xpNeeded = session.ExperienceToNextLevel();
                int nextLevel = session.Character.classLevels.Count + 1;
                return xpNeeded <= 0
                    ? "Level Up!"
                    : $"{xpNeeded.ToString("#,###")} XP to level {nextLevel}";
            }
        }

        public IReadOnlyList<string> AvailableClasses =>
            session.Catalog.Classes.Keys.OrderBy(c => c).ToList();

        public int LevelCount => session.Character.classLevels.Count;

        public string TotalHpText => session.BaseHp().ToString();

        public LevelRowProjection GetLevelRow(int levelIndex) {
            string className = session.Character.classLevels[levelIndex];
            string hitDieLabel = session.Catalog.Classes.TryGetValue(className, out var cls)
                ? $"d{cls.HitDie}"
                : "";
            int rolledHp = levelIndex < session.Character.rolledHitDice.Count
                ? session.Character.rolledHitDice[levelIndex]
                : 0;
            int levelNumber = levelIndex + 1;
            bool isIncrementEligible = session.IsAbilityIncrementLevel(levelNumber);
            string increment = session.Character.abilityScoreIncrements.TryGetValue(levelNumber, out string inc)
                ? inc
                : "";
            return new LevelRowProjection(
                levelIndex,
                className,
                hitDieLabel,
                rolledHp,
                isIncrementEligible,
                increment
            );
        }

        public IReadOnlyList<LevelRowProjection> GetLevelRows() {
            int count = LevelCount;
            var rows = new List<LevelRowProjection>(count);
            for (int i = 0; i < count; i++) {
                rows.Add(GetLevelRow(i));
            }
            return rows;
        }

        public void AddLevel() {
            session.AddLevel();
        }

        public void SetClassLevel(int levelIndex, string className) {
            session.SetClassLevel(levelIndex, className);
        }

        public bool SetRolledHp(int levelIndex, string rawText) {
            if (int.TryParse(rawText, out int roll) && roll > 0) {
                session.SetRolledHp(levelIndex, roll);
                return true;
            }
            session.SetRolledHp(levelIndex, 0);
            return false;
        }

        public void SetAbilityIncrement(int levelIndex, string ability) {
            session.SetAbilityIncrement(levelIndex + 1, ability);
        }

        public IReadOnlyList<string> AvailableFeats =>
            session.Catalog.Feats.Keys.OrderBy(f => f).ToList();

        public FeatSlotProjection GetFeatSlot(ProgressionSlotKey slot, int? levelNumberOverride = null) {
            int levelNumber = levelNumberOverride ?? slot.Level;
            string placeholder = FormUtils.FormatSlotDisplayName(slot);
            string selected = session.GetFeat(slot) ?? "";
            return new FeatSlotProjection(slot, levelNumber, placeholder, selected);
        }

        public IReadOnlyList<FeatSlotProjection> GetFeatSlots() {
            var result = new List<FeatSlotProjection>();
            foreach (var levelGroup in session.GetFeatSlots()) {
                foreach (ProgressionSlotKey slot in levelGroup.Value) {
                    result.Add(GetFeatSlot(slot, levelGroup.Key));
                }
            }
            return result;
        }

        public bool SetFeat(ProgressionSlotKey slot, string rawText) {
            string placeholder = FormUtils.FormatSlotDisplayName(slot);
            if (string.IsNullOrWhiteSpace(rawText) || string.Equals(rawText.Trim(), placeholder, StringComparison.OrdinalIgnoreCase)) {
                session.ClearFeat(slot);
                return false;
            }
            session.SetFeat(slot, rawText);
            return true;
        }

        public void ClearFeat(ProgressionSlotKey slot) {
            session.ClearFeat(slot);
        }

        public IReadOnlyList<FeatChoiceProjection> GetFeatChoices(ProgressionSlotKey slot) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            string? featName = session.GetFeat(slot);
            if (string.IsNullOrEmpty(featName) || !session.Catalog.TryGetFeat(featName!, out var featDef)) {
                return Array.Empty<FeatChoiceProjection>();
            }

            if (featDef.Choices.Any()) {
                return BuildDeclarativeFeatChoices(slot, featDef);
            }

            string choiceDescription = featDef.GetProperty<string>("choice", "");
            if (string.IsNullOrEmpty(choiceDescription)) {
                return Array.Empty<FeatChoiceProjection>();
            }

            List<string> options = session.Catalog.ChoicesForKey(choiceDescription).ToList();
            string savedChoice = session.GetFeatChoice(slot, "") ?? "";
            return new[] {
                new FeatChoiceProjection(
                    slot: slot,
                    choiceId: "",
                    label: $"Choose {choiceDescription}",
                    kind: options.Count > 0 ? FeatChoiceKind.LegacyDropdown : FeatChoiceKind.LegacyFreeText,
                    descriptor: null,
                    requiresUserSelection: true,
                    options: options,
                    selectedValue: savedChoice,
                    selectedElement: null,
                    elementType: "",
                    filter: null,
                    targetSource: "",
                    warnings: Array.Empty<ValidationWarning>()
                )
            };
        }

        public void SetFeatChoice(ProgressionSlotKey slot, string choiceId, string? value) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            string normalized = value ?? "";
            session.SetFeatChoice(slot, choiceId ?? "", normalized);

            if (string.IsNullOrWhiteSpace(normalized)) {
                return;
            }

            string? featName = session.GetFeat(slot);
            if (string.IsNullOrEmpty(featName) || !session.Catalog.TryGetFeat(featName!, out var featDef)) {
                return;
            }

            var desc = featDef.Choices.FirstOrDefault(c => string.Equals(c.Id, choiceId, StringComparison.OrdinalIgnoreCase));
            if (desc != null && IsSubsystemElementChoice(desc)) {
                string? subsystemId = ResolveSubsystemId(desc, normalized);
                if (!string.IsNullOrEmpty(subsystemId)) {
                    int slotLevel = ResolveFeatSlotLevel(slot);
                    session.EjectLaterSubsystemChoices(subsystemId!, normalized, slotLevel);
                }
            }
        }

        public IReadOnlyList<ValidationWarning> ValidateFeatCandidate(ProgressionSlotKey slot, string featName) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            if (string.IsNullOrWhiteSpace(featName)) {
                return Array.Empty<ValidationWarning>();
            }
            int slotLevel = ResolveFeatSlotLevel(slot);
            var progContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                featName,
                acquisitionLevel: slotLevel,
                descriptor: null,
                slot: slot,
                overlayAssignments: GetOverlayFeatAssignments()
            );
            return session.ValidateProgressionChoice(progContext);
        }

        public IReadOnlyList<ValidationWarning> ValidateFeatChoiceCandidate(ProgressionSlotKey slot, ChoiceDescriptor desc, string elementName) {
            if (slot == null) throw new ArgumentNullException(nameof(slot));
            if (desc == null) throw new ArgumentNullException(nameof(desc));
            int slotLevel = ResolveFeatSlotLevel(slot);
            string target = ResolveFeatChoiceTargetSource(slot, desc);
            return ValidateFeatChoice(slot, elementName, slotLevel, target, desc);
        }

        private IReadOnlyList<ValidationWarning> ValidateFeatChoice(
            ProgressionSlotKey slot,
            string elementName,
            int slotLevel,
            string targetSource,
            ChoiceDescriptor? descriptor
        ) {
            if (string.IsNullOrWhiteSpace(elementName)) {
                return Array.Empty<ValidationWarning>();
            }
            var progContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                elementName,
                acquisitionLevel: slotLevel,
                targetSource: targetSource,
                descriptor: descriptor,
                slot: slot,
                overlayAssignments: GetOverlayFeatAssignments()
            );
            return session.ValidateProgressionChoice(progContext);
        }

        private IReadOnlyList<FeatChoiceProjection> BuildDeclarativeFeatChoices(ProgressionSlotKey slot, SubsystemElement featDef) {
            int slotLevel = ResolveFeatSlotLevel(slot);
            var resolvedValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var projections = new List<FeatChoiceProjection>();
            string? lastClassValue = null;

            foreach (var desc in featDef.Choices) {
                if (string.Equals(desc.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase)) {
                    var eligibleClasses = session.GetEligibleClassesAtLevel(slotLevel, desc.Filter)
                        .OrderBy(x => x)
                        .ToList();
                    bool requiresSelection = eligibleClasses.Count >= 2;
                    string selectedClass;
                    if (requiresSelection) {
                        string? saved = session.GetFeatChoice(slot, desc.Id);
                        selectedClass = !string.IsNullOrWhiteSpace(saved) && eligibleClasses.Contains(saved!)
                            ? saved!
                            : eligibleClasses[0];
                    } else if (eligibleClasses.Count == 1) {
                        selectedClass = eligibleClasses[0];
                    } else {
                        selectedClass = !string.IsNullOrEmpty(desc.Fallback) ? desc.Fallback : "Feats";
                    }

                    resolvedValues[desc.Id] = selectedClass;
                    lastClassValue = selectedClass;
                    projections.Add(new FeatChoiceProjection(
                        slot: slot,
                        choiceId: desc.Id,
                        label: FormatChoiceHeader(desc),
                        kind: FeatChoiceKind.CharacterClass,
                        descriptor: desc,
                        requiresUserSelection: requiresSelection,
                        options: requiresSelection ? eligibleClasses : Array.Empty<string>(),
                        selectedValue: selectedClass,
                        selectedElement: null,
                        elementType: "",
                        filter: desc.Filter,
                        targetSource: "",
                        warnings: Array.Empty<ValidationWarning>()
                    ));
                } else if (IsSubsystemElementChoice(desc)) {
                    string saved = session.GetFeatChoice(slot, desc.Id) ?? "";
                    string elementType = desc.Filter ?? desc.Id;
                    SubsystemElement? selectedElem = null;
                    if (!string.IsNullOrWhiteSpace(saved)) {
                        selectedElem = session.Subsystems.Select(sub => sub.GetElement(saved)).FirstOrDefault(e => e != null)
                            ?? new SubsystemElement { Name = saved, Type = elementType };
                    }

                    string target = "";
                    if (!string.IsNullOrEmpty(desc.DependsOn) && resolvedValues.TryGetValue(desc.DependsOn, out var depVal)) {
                        target = depVal;
                    }
                    if (string.IsNullOrWhiteSpace(target)) {
                        target = lastClassValue ?? "";
                    }
                    if (string.IsNullOrWhiteSpace(target)) {
                        target = session.ResolveFeatTargetSource(slot);
                    }

                    IReadOnlyList<ValidationWarning> warnings = ValidateFeatChoice(slot, saved, slotLevel, target, desc);

                    projections.Add(new FeatChoiceProjection(
                        slot: slot,
                        choiceId: desc.Id,
                        label: FormatChoiceHeader(desc),
                        kind: FeatChoiceKind.SubsystemElement,
                        descriptor: desc,
                        requiresUserSelection: true,
                        options: Array.Empty<string>(),
                        selectedValue: saved,
                        selectedElement: selectedElem,
                        elementType: elementType,
                        filter: desc.Filter,
                        targetSource: target,
                        warnings: warnings
                    ));
                }
            }

            return projections;
        }

        private string ResolveFeatChoiceTargetSource(ProgressionSlotKey slot, ChoiceDescriptor desc) {
            if (!string.IsNullOrEmpty(desc.DependsOn)) {
                string? depSaved = session.GetFeatChoice(slot, desc.DependsOn);
                if (!string.IsNullOrWhiteSpace(depSaved)) {
                    return depSaved!;
                }
            }
            string resolved = session.ResolveFeatTargetSource(slot);
            return !string.IsNullOrWhiteSpace(resolved) ? resolved : "Feats";
        }

        private int ResolveFeatSlotLevel(ProgressionSlotKey slot) {
            int level = session.GetFeatSlotLevel(slot);
            return level > 0 ? level : slot.Level;
        }

        private IReadOnlyList<FeatAssignment> GetOverlayFeatAssignments() =>
            session.Character.feats.ToList();

        private bool IsSubsystemElementChoice(ChoiceDescriptor desc) {
            if (string.Equals(desc.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            return !string.IsNullOrEmpty(desc.Domain) && session.GetSubsystem(desc.Domain) != null;
        }

        private string? ResolveSubsystemId(ChoiceDescriptor desc, string elementName) {
            if (!string.IsNullOrEmpty(desc.Domain) && session.GetSubsystem(desc.Domain) != null) {
                return desc.Domain;
            }
            foreach (var sub in session.Subsystems) {
                if (sub.GetElement(elementName) != null) {
                    return sub.Id;
                }
            }
            if (session.Catalog?.Subsystems != null) {
                foreach (var def in session.Catalog.Subsystems.Values) {
                    if (def.Elements.ContainsKey(elementName)) {
                        return def.Id;
                    }
                }
            }
            return null;
        }

        private static string FormatChoiceHeader(ChoiceDescriptor desc) {
            if (!string.IsNullOrWhiteSpace(desc?.Label)) {
                return desc.Label.StartsWith("Choose ", StringComparison.OrdinalIgnoreCase)
                    ? desc.Label
                    : $"Choose {desc.Label.ToLower()}";
            }
            return desc != null ? $"Choose {desc.Id}" : "";
        }

        public IReadOnlyList<ProgressionSlotGroupProjection> GetProgressionSlots(int levelIndex) {
            var descriptors = session.GetProgressionSlots(levelIndex);
            if (descriptors.Count == 0) {
                return Array.Empty<ProgressionSlotGroupProjection>();
            }

            var result = new List<ProgressionSlotGroupProjection>();
            foreach (var desc in descriptors) {
                if (desc.SlotCount <= 0 && !desc.CanSwap) {
                    continue;
                }

                var engine = session.GetSubsystem(desc.SubsystemId);
                bool hasSwappedOut = desc.CanSwap && !string.IsNullOrEmpty(desc.SwappedOutElement);
                int effectiveCount = hasSwappedOut ? desc.SlotCount + 1 : desc.SlotCount;
                var items = new List<ProgressionSlotItemProjection>(effectiveCount);

                for (int i = 0; i < desc.SlotCount; i++) {
                    string elemName = i < desc.SelectedElements.Count ? desc.SelectedElements[i] : "";
                    SubsystemElement? elem = ResolveSubsystemElement(engine, elemName, desc.ElementType);
                    var warnings = ValidateProgressionSlotElement(levelIndex, desc, i, elemName);
                    items.Add(new ProgressionSlotItemProjection(i, isSwapBonusSlot: false, elemName, elem, warnings));
                }

                SubsystemElement? swappedOutElem = hasSwappedOut
                    ? ResolveSubsystemElement(engine, desc.SwappedOutElement, desc.ElementType)
                    : null;

                if (hasSwappedOut) {
                    string swapIn = desc.SwappedInElement ?? "";
                    SubsystemElement? swapInElem = ResolveSubsystemElement(engine, swapIn, desc.ElementType);
                    var warnings = ValidateProgressionSlotElement(levelIndex, desc, desc.SlotCount, swapIn);
                    items.Add(new ProgressionSlotItemProjection(desc.SlotCount, isSwapBonusSlot: true, swapIn, swapInElem, warnings));
                }

                result.Add(new ProgressionSlotGroupProjection(levelIndex, desc, hasSwappedOut, swappedOutElem, items));
            }

            return result;
        }

        public void SetProgressionSlot(int levelIndex, ProgressionSlotGroupProjection group, int slotIndex, string? elementName) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (string.IsNullOrWhiteSpace(elementName)) {
                ClearProgressionSlot(levelIndex, group, slotIndex);
                return;
            }

            string name = elementName!;
            if (slotIndex < group.BaseSlotCount) {
                session.EjectLaterSubsystemChoices(group.SubsystemId, name, levelIndex + 1);
                session.SetProgressionSlot(group.SubsystemId, group.SlotGroup, group.GrantKey, slotIndex, name);
            } else if (group.CanSwap && !string.IsNullOrEmpty(group.SwappedOutElement)) {
                session.EjectLaterSubsystemChoices(group.SubsystemId, name, levelIndex + 1);
                session.SetProgressionSwap(group.SubsystemId, group.SlotGroup, group.Source, group.GrantKey.Level, group.SwappedOutElement, name);
            }
        }

        public void ClearProgressionSlot(int levelIndex, ProgressionSlotGroupProjection group, int slotIndex) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (slotIndex < group.BaseSlotCount) {
                session.ClearProgressionSlot(group.SubsystemId, group.SlotGroup, group.GrantKey, slotIndex);
            } else if (group.CanSwap) {
                session.ClearProgressionSwap(group.SubsystemId, group.SlotGroup, group.Source, group.GrantKey.Level);
            }
        }

        public IReadOnlyList<SubsystemElement> GetSwapOutCandidates(int levelIndex, ProgressionSlotGroupProjection group) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            return session.GetSwapOutCandidates(levelIndex, group.SubsystemId, group.SlotGroup, group.Source);
        }

        public void SetProgressionSwap(int levelIndex, ProgressionSlotGroupProjection group, string oldElementName, string newElementName) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (string.IsNullOrWhiteSpace(oldElementName) || string.IsNullOrWhiteSpace(newElementName)) {
                ClearProgressionSwap(levelIndex, group);
                return;
            }
            session.EjectLaterSubsystemChoices(group.SubsystemId, newElementName, levelIndex + 1);
            session.SetProgressionSwap(group.SubsystemId, group.SlotGroup, group.Source, group.GrantKey.Level, oldElementName, newElementName);
        }

        public void ClearProgressionSwap(int levelIndex, ProgressionSlotGroupProjection group) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            session.ClearProgressionSwap(group.SubsystemId, group.SlotGroup, group.Source, group.GrantKey.Level);
        }

        public MultiSlotPickerCoordinator CreateMultiSlotCoordinator(int levelIndex, ProgressionSlotGroupProjection group) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            return new MultiSlotPickerCoordinator(this, levelIndex, group);
        }

        public IReadOnlyDictionary<string, IReadOnlyList<ValidationWarning>> ValidateProgressionSlotCandidates(
            int levelIndex,
            ProgressionSlotGroupProjection group,
            int slotIndex,
            IEnumerable<string> elementNames
        ) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (elementNames == null) throw new ArgumentNullException(nameof(elementNames));

            var choiceDesc = new ChoiceDescriptor(
                id: group.SlotGroup,
                label: group.Label,
                domain: "SubsystemElements",
                filter: group.Filter,
                slotGroup: group.SlotGroup
            );
            var templateContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                choiceValue: "",
                acquisitionLevel: levelIndex + 1,
                targetSource: group.Source,
                descriptor: choiceDesc,
                slot: group.GrantKey,
                slotIndex: slotIndex >= 0 ? (int?)slotIndex : null
            );
            return session.ValidateProgressionChoices(templateContext, elementNames);
        }

        public IReadOnlyList<ValidationWarning> ValidateProgressionSlotCandidate(
            int levelIndex,
            ProgressionSlotGroupProjection group,
            int slotIndex,
            string? elementName
        ) {
            if (group == null) throw new ArgumentNullException(nameof(group));
            return ValidateProgressionSlotElement(
                levelIndex,
                group.SlotGroup,
                group.Label,
                group.Filter,
                group.Source,
                group.GrantKey,
                slotIndex,
                elementName
            );
        }

        private IReadOnlyList<ValidationWarning> ValidateProgressionSlotElement(
            int levelIndex,
            SubsystemProgressionSlotDescriptor desc,
            int slotIndex,
            string? elementName
        ) {
            return ValidateProgressionSlotElement(
                levelIndex,
                desc.SlotGroup,
                desc.Label,
                desc.Filter,
                desc.Source,
                desc.GrantKey,
                slotIndex,
                elementName
            );
        }

        private IReadOnlyList<ValidationWarning> ValidateProgressionSlotElement(
            int levelIndex,
            string slotGroup,
            string label,
            string? filter,
            string source,
            ProgressionSlotKey grantKey,
            int slotIndex,
            string? elementName
        ) {
            if (string.IsNullOrWhiteSpace(elementName)) {
                return Array.Empty<ValidationWarning>();
            }
            var choiceDesc = new ChoiceDescriptor(
                id: slotGroup,
                label: label,
                domain: "SubsystemElements",
                filter: filter,
                slotGroup: slotGroup
            );
            var progContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                elementName!,
                acquisitionLevel: levelIndex + 1,
                targetSource: source,
                descriptor: choiceDesc,
                slot: grantKey,
                slotIndex: slotIndex >= 0 ? (int?)slotIndex : null
            );
            return session.ValidateProgressionChoice(progContext);
        }

        private static SubsystemElement? ResolveSubsystemElement(SubsystemEngine? engine, string? elementName, string elementType) {
            if (string.IsNullOrWhiteSpace(elementName)) {
                return null;
            }
            return engine?.GetElement(elementName!) ?? new SubsystemElement { Name = elementName!, Type = elementType };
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

        private static string GetScoreStatName(string ability) {
            if (ability == STR) return STR_SCORE;
            if (ability == DEX) return DEX_SCORE;
            if (ability == CON) return CON_SCORE;
            if (ability == INT) return INT_SCORE;
            if (ability == WIS) return WIS_SCORE;
            if (ability == CHA) return CHA_SCORE;
            throw new ArgumentException($"Unknown ability '{ability}'.", nameof(ability));
        }
    }
}
