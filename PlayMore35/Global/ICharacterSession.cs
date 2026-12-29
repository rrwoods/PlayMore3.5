using System;
using System.Collections.Generic;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Global {
    public interface ICharacterSession {
        IReadOnlyCharacter Character { get; }
        Timeline Timeline { get; }
        IRulesCatalog Catalog { get; }
        ResolvedClassProgression ClassProgression { get; }
        ChoiceBindingIndex ChoiceBindings { get; }
        IEnumerable<SubsystemEngine> Subsystems { get; }
        SubsystemEngine? GetSubsystem(string? id);

        string CreatureType { get; }
        IReadOnlyList<string> SubTypes { get; }
        decimal TotalWeight { get; }
        decimal EquippedWeight { get; }
        CarryingCapacityStatus GetCarryingCapacityStatus();

        bool HasFlag(string flag);
        bool CanPayActionCost(string? actionType);
        bool ConsumeAction(string? actionType);
        TimelineRefreshRequirement PerformAction(SheetAction action);

        void Recalculate();
        bool DeferRecalculation { get; set; }
        void FlushRecalculation();
        IDisposable BeginBatch();

        void SetIdentity(string name, string alignment, string gender, string race);
        void SetAssignedAbilityScore(string ability, int score);
        void SetBonusLanguage(int index, string language);
        void SetClassLevel(int levelIndex, string className);
        void SetClassVariant(string baseClassName, string? variantId);
        void SetSubstitutionLevel(ProgressionSlotKey slot, string? substitutionLevelId);
        void AddFeatureModification(ProgressionSlotKey slot, string modificationId);
        void RemoveFeatureModification(ProgressionSlotKey slot, string modificationId);
        LevelModificationOptions GetLevelModificationOptions(int levelIndex);
        void SetAbilityIncrement(int level, string ability);
        void SetRolledHp(int levelIndex, int roll);
        void SetSkillRanks(string skill, int levelIndex, int ranks);
        void AddXpSession(XpSessionEntry entry);
        void RemoveXpSession(XpSessionEntry entry);
        void AddGpTransaction(GpTransaction transaction);
        void RemoveGpTransaction(GpTransaction transaction);
        void RenameInventoryLocation(string oldName, string newName);

        void Equip(string from, EquipmentSlot slot, object item);
        void Equip(string from, object item);
        void Unequip(EquipmentSlot slot, string to);
        void Unequip(object item, string to);
        void SwapWeapons();
        string? GetSlotBlockedReason(EquipmentSlot slot);
        void MoveItem(string from, string to, object item, int quantity = 1);
        void AddItem(string to, string itemName, int quantity = 1);
        void AddItem(string to, object item, int quantity = 1);
        int RemoveItem(string from, object item, int quantity = 1);

        void AddLocation(string location);
        void RemoveLocation(string location);
        void CountWeight(string locationName, bool weighs);
        decimal WeightAtLocation(string location);
        ItemSlotKind SlotForItem(string itemName);

        void SetFlag(string flagName, bool value);
        void SetParameter(string parameterName, int value);
        void SetRuntimeChoice(string choiceName, int slotIndex, string value);
        bool AdjustParameter(string parameterName, int delta);
        bool ResetParametersForUnit(string unit);
        string FormatDurationFormula(string durationString);
        void ForceHiddenFlagsOff();

        StatView GetStatistic(string name);
        bool IsStatRelevant(string name);
        IEnumerable<StatView> GetRelevantStats(string tag);
        IEnumerable<ToggleView> GetControllableFlags();
        IEnumerable<ParamView> GetControllableParameters();
        IEnumerable<RuntimeChoiceView> GetControllableChoices();
        IReadOnlyList<AttackRoutine> GetVisibleRoutines();
        Dictionary<string, List<Text>> GetTextEffects();

        TimelineAdvanceResult AdvanceTimeline(LengthOfTime duration);
        TimelineAdvanceResult AdvanceTimeline(long rounds);
        TimelineAdvanceResult AdvanceTo(DateTime targetTime);
        void SetCampaignTime(DateTime currentCampaignTime);
        TimelineAdvanceResult StartCombat();
        TimelineAdvanceResult BeginTurn();
        TimelineAdvanceResult EndTurn();
        TimelineAdvanceResult EndCombat();

        int GetStartingIntelligence();
        int GetBonusLanguageCount();
        bool IsAbilityIncrementLevel(int level);
        int ExperienceToNextLevel();
        int BaseHp();
        bool TooManyRanks(string skill, int levelIndex);
        bool IsClassSkill(string skill, int levelIndex);
        int SkillPointsRemainingAtLevel(int levelIndex);
        int TotalSkillRanks(string skill);
        SortedDictionary<int, List<ProgressionSlotKey>> GetFeatSlots();
        int GetFeatSlotLevel(ProgressionSlotKey slot);
        string? GetFeat(ProgressionSlotKey slot);
        void SetFeat(ProgressionSlotKey slot, string feat);
        string? GetFeatChoice(ProgressionSlotKey slot, string choiceId);
        void SetFeatChoice(ProgressionSlotKey slot, string choiceId, string value);
        void ClearFeat(ProgressionSlotKey slot);
        IReadOnlyList<GrantedClassFeature> GetGrantedClassFeatures(int levelIndex);
        string? GetClassFeatureChoice(ProgressionSlotKey slot, string featureId, string choiceId);
        void SetClassFeatureChoice(ProgressionSlotKey slot, string featureId, string choiceId, string value);
        void ClearClassFeatureChoice(ProgressionSlotKey slot, string featureId, string? choiceId = null);
        string ResolveFeatTargetSource(ProgressionSlotKey? slot);
        IReadOnlyList<string> GetEligibleClassesAtLevel(int level, string? filter = null);
        IReadOnlyList<ValidationWarning> ValidateProgressionChoice(ProgressionChoiceContext context);
        IReadOnlyDictionary<string, IReadOnlyList<ValidationWarning>> ValidateProgressionChoices(ProgressionChoiceContext templateContext, IEnumerable<string> choiceValues);
        ICharacterSession GetSessionAtLevel(int level, ProgressionSlotKey? validatingSlot = null);
        IReadOnlyList<SubsystemProgressionSlotDescriptor> GetProgressionSlots(int levelIndex);
        void SetProgressionSlot(string subsystemId, string slotGroup, ProgressionSlotKey grantKey, int ordinal, string elementName);
        void ClearProgressionSlot(string subsystemId, string slotGroup, ProgressionSlotKey grantKey, int ordinal);
        void SetProgressionSwap(string subsystemId, string slotGroup, string source, int classLevel, string oldElement, string newElement);
        void ClearProgressionSwap(string subsystemId, string slotGroup, string source, int classLevel);
        bool EjectLaterSubsystemChoices(string subsystemId, string elementName, int acquisitionLevel);
        IReadOnlyList<SubsystemElement> GetSwapOutCandidates(int levelIndex, string subsystemId, string slotGroup, string source);
        bool IsSubsystemActive(string subsystemId);
        IReadOnlyList<string> GetSubsystemActiveSources(string subsystemId);
        IReadOnlyList<SubsystemSlot> GetSubsystemSlots(string subsystemId, string groupName, string? source = null, int? level = null);
        SubsystemSlot? GetSubsystemSlot(string subsystemId, string groupName, int index, string? source = null, int? level = null);
        int GetSubsystemSlotCapacity(string subsystemId, string groupName, string? source = null, int? level = null);
        int GetSubsystemPoolValue(string subsystemId, string poolId, string? source = null, int? level = null);
        int GetSubsystemPoolCapacity(string subsystemId, string poolId, string? source = null, int? level = null);
        TimelineRefreshRequirement ExecuteSubsystemVerb(string subsystemId, string verbName, SubsystemTarget? target = null);
        TimelineRefreshRequirement ExecuteSubsystemStep(string subsystemId, SubsystemStep step, SubsystemTarget? target = null);
        TimelineRefreshRequirement DispatchSubsystemLifecycle(string eventName);
        void AddLevel();
        void RemoveLastLevel();
    }
}
