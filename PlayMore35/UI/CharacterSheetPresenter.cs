using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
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
