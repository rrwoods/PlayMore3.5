using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public enum RefreshScope {
        CharacterState,
        XpOnly
    }

    public sealed class CharacterTabCoordinator {
        private const string MODIFIER_FORMAT = "+#;–#;\"\"";
        private ICharacterSession? _session;

        public ICharacterSession? Session => _session;

        public event Action<RefreshScope>? RefreshRequested;
        public event EventHandler? CharacterStateChanged;

        public CharacterTabCoordinator() { }

        public CharacterTabCoordinator(ICharacterSession session) {
            BindSession(session);
        }

        public void BindSession(ICharacterSession session) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            RefreshFromSession();
        }

        public void RefreshFromSession() {
            if (_session == null) {
                return;
            }
            RefreshRequested?.Invoke(RefreshScope.CharacterState);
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

        public void SetAssignedAbilityScore(string ability, int score) {
            var session = RequireSession();
            session.SetAssignedAbilityScore(ability, score);
            NotifySessionChanged(RefreshScope.CharacterState);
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
            return (int)_session.GetStatistic(GetScoreStatName(ability)).Value;
        }

        public int TotalExperience => _session?.Character.TotalExperience() ?? 0;
        public int ExperienceToNextLevel => _session?.ExperienceToNextLevel() ?? 0;
        public int CurrentLevelCount => _session?.Character.classLevels.Count ?? 0;

        public IReadOnlyList<XpSessionEntry> XpSessions =>
            _session == null
                ? (IReadOnlyList<XpSessionEntry>)Array.Empty<XpSessionEntry>()
                : _session.Character.sessions
                    .OrderBy(s => s.GameRound)
                    .ThenBy(s => s.RealDate)
                    .ToList();

        public DateTime CurrentGameTime =>
            _session != null
                ? _session.Timeline.GetTimeAtRound(_session.Timeline.CurrentRound)
                : DateTime.Today;

        public DateTime GetGameTimeAtRound(long round) =>
            _session != null
                ? _session.Timeline.GetTimeAtRound(round)
                : DateTime.Today;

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

        private static string GetScoreStatName(string ability) {
            if (ability == STR) return STR_SCORE;
            if (ability == DEX) return DEX_SCORE;
            if (ability == CON) return CON_SCORE;
            if (ability == INT) return INT_SCORE;
            if (ability == WIS) return WIS_SCORE;
            if (ability == CHA) return CHA_SCORE;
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
