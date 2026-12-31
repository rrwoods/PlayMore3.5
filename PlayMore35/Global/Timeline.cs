using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PlayMore35.Global {
    public class Timeline : IJsonable {
        public const int SecondsPerRound = 6;
        public const long TicksPerRound = SecondsPerRound * TimeSpan.TicksPerSecond;
        public static readonly DateTime MaxQuantizedDateTime = new DateTime(9999, 12, 31, 23, 59, 54);

        public DateTime RoundZero { get; private set; }
        public DateTime EncounterStartTime => GetTimeAtRound(EncounterStartRound);
        public long EncounterStartRound { get; private set; }
        public long CurrentRound { get; private set; } = 0;
        public bool Combat { get; private set; } = false;
        public bool IsInTurn { get; private set; } = false;
        public bool HasStartedFirstTurn { get; private set; } = false;
        public bool TrackActionCosts { get; set; } = true;
        public int StandardActions { get; private set; } = 0;
        public int MoveActions { get; private set; } = 0;
        public int SwiftActions { get; private set; } = 0;

        private Dictionary<long, List<SheetAction>> scheduledActions = new Dictionary<long, List<SheetAction>>();
        private List<SheetAction> encounterActions = new List<SheetAction>();
        private long outOfCombatRounds = 0;

        public IEnumerable<SheetAction> ActiveActions {
            get {
                foreach (var list in scheduledActions.Values) {
                    foreach (var action in list) {
                        yield return action;
                    }
                }
                foreach (var action in encounterActions) {
                    yield return action;
                }
            }
        }

        public int ScheduledActionCount => scheduledActions.Values.Sum(v => v.Count);

        public IReadOnlyList<SheetAction> GetScheduledActions(long round) {
            if (scheduledActions.TryGetValue(round, out var actions)) {
                return actions.AsReadOnly();
            }
            return Array.Empty<SheetAction>();
        }

        public IReadOnlyList<SheetAction> EncounterActions => encounterActions.AsReadOnly();

        public JToken ToJson() {
            return new JObject(
                new JProperty("round zero", RoundZero.ToString("O")),
                new JProperty("encounter start round", EncounterStartRound),
                new JProperty("current round", CurrentRound),
                new JProperty("combat", Combat),
                new JProperty("in turn", IsInTurn),
                new JProperty("has started first turn", HasStartedFirstTurn),
                new JProperty("track action costs", TrackActionCosts),
                new JProperty("standard actions", StandardActions),
                new JProperty("move actions", MoveActions),
                new JProperty("swift actions", SwiftActions),
                new JProperty("scheduled actions", new JObject(scheduledActions.Select(sched => new JProperty(
                    sched.Key.ToString(),
                    new JArray(sched.Value.Select(action => action.ToJson()))
                )))),
                new JProperty("encounter actions", new JArray(encounterActions.Select(action => action.ToJson())))
            );
        }

        public Timeline(JObject? json) {
            if (json == null) {
                DefaultInitialize();
            } else {
                RoundZero = DateTime.Parse(json.GetRequiredString("round zero"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                EncounterStartRound = (long)json["encounter start round"]!;
                CurrentRound = (long)json["current round"]!;
                Combat = (bool)json["combat"]!;
                if (json["in turn"] != null) {
                    IsInTurn = (bool)json["in turn"]!;
                }
                if (json["has started first turn"] != null) {
                    HasStartedFirstTurn = (bool)json["has started first turn"]!;
                }
                if (json["track action costs"] != null) {
                    TrackActionCosts = (bool)json["track action costs"]!;
                }
                if (json["standard actions"] != null) {
                    StandardActions = (int)json["standard actions"]!;
                }
                if (json["move actions"] != null) {
                    MoveActions = (int)json["move actions"]!;
                }
                if (json["swift actions"] != null) {
                    SwiftActions = (int)json["swift actions"]!;
                }
                if (json.GetOptionalObject("scheduled actions") is JObject schedObj) {
                    foreach (JProperty sched in schedObj.Properties()) {
                        if (sched.Value is JArray schedArr) {
                            scheduledActions[long.Parse(sched.Name)] =
                                schedArr.OfType<JObject>().Select(x => new SheetAction(x)).ToList();
                        }
                    }
                }
                if (json.GetOptionalArray("encounter actions") is JArray encArr) {
                    encounterActions.AddRange(encArr.OfType<JObject>().Select(x => new SheetAction(x)));
                }
            }
        }

        public Timeline() {
            DefaultInitialize();
        }

        private void DefaultInitialize() {
            RoundZero = QuantizeToRound(DateTime.Now);
        }

        public static DateTime QuantizeToRound(DateTime time) {
            return new DateTime((time.Ticks / TicksPerRound) * TicksPerRound, time.Kind);
        }

        public DateTime GetTimeAtRound(long round) => RoundZero.AddTicks(round * TicksPerRound);

        public DateTime CurrentTime => GetTimeAtRound(CurrentRound);

        public DateTime MinCampaignTime => new DateTime(CurrentRound * TicksPerRound, RoundZero.Kind);

        public TimelineAdvanceResult Advance(long rounds = 1) {
            return Advance(rounds, null);
        }

        public TimelineAdvanceResult Advance(long rounds, ICharacterSession? session) {
            DateTime lastTime = CurrentTime;
            CurrentRound += rounds;
            DateTime time = CurrentTime;

            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.None
            };

            if (session != null) {
                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["week"]) ||
                    (time.DayOfWeek < lastTime.DayOfWeek) ||
                    (time.DayOfWeek == lastTime.DayOfWeek && time.TimeOfDay < lastTime.TimeOfDay)
                ) {
                    if (session.ResetParametersForUnit("week")) {
                        result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                    }
                }

                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["day"]) ||
                    (time.TimeOfDay < lastTime.TimeOfDay)
                ) {
                    if (session.ResetParametersForUnit("day")) {
                        result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                    }
                }

                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["hour"]) ||
                    (time.Minute < lastTime.Minute)
                ) {
                    if (session.ResetParametersForUnit("hour")) {
                        result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                    }
                }

                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["minute"]) ||
                    (time.Second < lastTime.Second)
                ) {
                    if (session.ResetParametersForUnit("minute")) {
                        result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                    }
                }

                if (rounds > 0) {
                    if (session.ResetParametersForUnit("round")) {
                        result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                    }
                }
            }

            foreach (long round in scheduledActions.Keys.ToList()) {
                if (round <= CurrentRound) {
                    var actions = scheduledActions[round];
                    scheduledActions.Remove(round);
                    foreach (var action in actions) {
                        result.ExpiredActions.Add(action);
                        if (session != null) {
                            var req = action.Perform(session);
                            if (req == TimelineRefreshRequirement.FullReload) {
                                result.RefreshRequirement = TimelineRefreshRequirement.FullReload;
                            } else if (req == TimelineRefreshRequirement.RecomputeDerived &&
                                       result.RefreshRequirement != TimelineRefreshRequirement.FullReload) {
                                result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                            }
                        }
                    }
                }
            }

            if (Combat) {
                for (long i = 0; i < rounds; i++) {
                    DispatchSubsystemLifecycle(session, "on_combat_round", result);
                }
            } else if (rounds > 0) {
                outOfCombatRounds += rounds;
                if (outOfCombatRounds >= 10) {
                    outOfCombatRounds = 0;
                    DispatchSubsystemLifecycle(session, "on_combat_end", result);
                }
            }

            return result;
        }

        public TimelineAdvanceResult AdvanceTo(DateTime targetTime, ICharacterSession? session = null) {
            if (targetTime < CurrentTime) {
                throw new ArgumentOutOfRangeException(nameof(targetTime), "Target time cannot be earlier than CurrentTime.");
            }
            long targetRound = (targetTime.Ticks - RoundZero.Ticks) / TicksPerRound;
            return Advance(targetRound - CurrentRound, session);
        }

        public void SetCampaignTime(DateTime currentCampaignTime) {
            if (currentCampaignTime > MaxQuantizedDateTime) {
                throw new ArgumentOutOfRangeException(nameof(currentCampaignTime), "Campaign time cannot exceed 9999-12-31 23:59:54.");
            }
            DateTime quantized = QuantizeToRound(currentCampaignTime);
            long offsetTicks = CurrentRound * TicksPerRound;
            long newRoundZeroTicks = quantized.Ticks - offsetTicks;
            if (newRoundZeroTicks < 0 || newRoundZeroTicks > MaxQuantizedDateTime.Ticks) {
                throw new ArgumentOutOfRangeException(nameof(currentCampaignTime), "Campaign time would place Round Zero outside 0001-01-01..9999-12-31.");
            }
            RoundZero = new DateTime(newRoundZeroTicks, currentCampaignTime.Kind);
        }

        public TimelineAdvanceResult StartCombat(ICharacterSession? session = null) {
            if (this.Combat) {
                return new TimelineAdvanceResult {
                    RefreshRequirement = TimelineRefreshRequirement.None
                };
            }

            this.Combat = true;
            this.IsInTurn = false;
            this.HasStartedFirstTurn = false;
            EncounterStartRound = CurrentRound;
            outOfCombatRounds = 0;

            if (session != null) {
                session.SetFlag(Constants.FLAT_FOOTED, true);
                Schedule(new SheetAction().ClearFlag(Constants.FLAT_FOOTED), "1 round", session);
            }
            RefreshActionAllowances(session);

            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived
            };
            DispatchSubsystemLifecycle(session, "on_combat_start", result);
            return result;
        }

        public TimelineAdvanceResult BeginTurn(ICharacterSession? session = null) {
            if (!this.Combat || this.IsInTurn) {
                return new TimelineAdvanceResult {
                    RefreshRequirement = TimelineRefreshRequirement.None
                };
            }

            bool isFirstTurn = !this.HasStartedFirstTurn;
            this.HasStartedFirstTurn = true;
            this.IsInTurn = true;
            var result = Advance(1, session);
            if (isFirstTurn) {
                DispatchSubsystemLifecycle(session, "on_first_turn_start", result);
            }
            return result;
        }

        public TimelineAdvanceResult EndTurn(ICharacterSession? session = null) {
            if (!this.Combat || !this.IsInTurn) {
                return new TimelineAdvanceResult {
                    RefreshRequirement = TimelineRefreshRequirement.None
                };
            }

            this.IsInTurn = false;
            RefreshActionAllowances(session);
            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.None
            };
            DispatchSubsystemLifecycle(session, "on_turn_end", result);
            return result;
        }

        public TimelineAdvanceResult EndCombat(ICharacterSession? session = null) {
            if (!this.Combat) {
                return new TimelineAdvanceResult {
                    RefreshRequirement = TimelineRefreshRequirement.None
                };
            }

            this.Combat = false;
            this.IsInTurn = false;
            this.HasStartedFirstTurn = false;
            StandardActions = 0;
            MoveActions = 0;
            SwiftActions = 0;
            outOfCombatRounds = 0;
            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived
            };

            if (session != null) {
                session.SetFlag(Constants.FLAT_FOOTED, false);
                session.ResetParametersForUnit("encounter");

                foreach (var action in encounterActions) {
                    result.ExpiredActions.Add(action);
                    var req = action.Perform(session);
                    if (req == TimelineRefreshRequirement.FullReload) {
                        result.RefreshRequirement = TimelineRefreshRequirement.FullReload;
                    }
                }
            }
            encounterActions.Clear();

            DispatchSubsystemLifecycle(session, "on_combat_end", result);

            return result;
        }

        private void RefreshActionAllowances(ICharacterSession? session) {
            if (session != null) {
                StandardActions = Math.Max(0, session.GetStatistic(Constants.STANDARD_ACTIONS)?.Value ?? 1);
                MoveActions = Math.Max(0, session.GetStatistic(Constants.MOVE_ACTIONS)?.Value ?? 1);
                SwiftActions = Math.Max(0, session.GetStatistic(Constants.SWIFT_ACTIONS)?.Value ?? 1);
            } else {
                StandardActions = 1;
                MoveActions = 1;
                SwiftActions = 1;
            }
        }

        private enum ActionCostType {
            None,
            Standard,
            Move,
            FullRound,
            Swift,
            Immediate,
            Free
        }

        public bool CanPayActionCost(string? actionType, ICharacterSession? session = null) {
            ActionCostType cost = NormalizeActionType(actionType);
            if (cost == ActionCostType.None || !Combat || !TrackActionCosts) {
                return true;
            }

            switch (cost) {
                case ActionCostType.Standard:
                    return IsInTurn && StandardActions >= 1;
                case ActionCostType.Move:
                    return IsInTurn && (MoveActions >= 1 || StandardActions >= 1);
                case ActionCostType.FullRound:
                    return IsInTurn && StandardActions >= 1 && MoveActions >= 1;
                case ActionCostType.Swift:
                    return IsInTurn && SwiftActions >= 1;
                case ActionCostType.Immediate:
                    return SwiftActions >= 1 && (session == null || !session.HasFlag(Constants.FLAT_FOOTED));
                case ActionCostType.Free:
                    return IsInTurn;
                default:
                    return true;
            }
        }

        public bool ConsumeAction(string? actionType, ICharacterSession? session = null) {
            if (!Combat || !TrackActionCosts) {
                return false;
            }

            switch (NormalizeActionType(actionType)) {
                case ActionCostType.Standard:
                    if (StandardActions > 0) {
                        StandardActions--;
                        return true;
                    }
                    return false;
                case ActionCostType.Move:
                    if (MoveActions > 0) {
                        MoveActions--;
                        return true;
                    }
                    if (StandardActions > 0) {
                        StandardActions--;
                        return true;
                    }
                    return false;
                case ActionCostType.FullRound: {
                    bool consumed = false;
                    if (StandardActions > 0) {
                        StandardActions--;
                        consumed = true;
                    }
                    if (MoveActions > 0) {
                        MoveActions--;
                        consumed = true;
                    }
                    return consumed;
                }
                case ActionCostType.Swift:
                case ActionCostType.Immediate:
                    if (SwiftActions > 0) {
                        SwiftActions--;
                        return true;
                    }
                    return false;
                default:
                    return false;
            }
        }

        private static ActionCostType NormalizeActionType(string? actionType) {
            if (string.IsNullOrWhiteSpace(actionType)) {
                return ActionCostType.None;
            }

            switch (actionType!.Trim().ToLowerInvariant()) {
                case "std":
                case "standard":
                case "attack":
                    return ActionCostType.Standard;
                case "move":
                    return ActionCostType.Move;
                case "full-round":
                    return ActionCostType.FullRound;
                case "swift":
                    return ActionCostType.Swift;
                case "imm":
                case "immediate":
                    return ActionCostType.Immediate;
                case "free":
                case "variable":
                    return ActionCostType.Free;
                case "auto":
                case "not-an-action":
                default:
                    return ActionCostType.None;
            }
        }

        private static void DispatchSubsystemLifecycle(ICharacterSession? session, string eventName, TimelineAdvanceResult result) {
            if (session == null) return;
            var req = session.DispatchSubsystemLifecycle(eventName);
            if (req > result.RefreshRequirement) {
                result.RefreshRequirement = req;
            }
        }

        public void Schedule(SheetAction action, string durationString, ICharacterSession? session = null) {
            LengthOfTime duration = new LengthOfTime(
                session != null
                    ? session.FormatDurationFormula(durationString)
                    : durationString
            );
            if (duration.unit == "encounter") {
                encounterActions.Add(action);
                return;
            }

            long absoluteRound = CurrentRound + duration.InRounds();
            if (!scheduledActions.ContainsKey(absoluteRound)) {
                scheduledActions[absoluteRound] = new List<SheetAction>();
            }
            scheduledActions[absoluteRound].Add(action);
        }
    }
}

