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

        public ICharacterContext Context { get; set; }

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
                new JProperty("scheduled actions", new JObject(scheduledActions.Select(sched => new JProperty(
                    sched.Key.ToString(),
                    new JArray(sched.Value.Select(action => action.ToJson()))
                )))),
                new JProperty("encounter actions", new JArray(encounterActions.Select(action => action.ToJson())))
            );
        }

        public Timeline(JObject json) {
            if (json == null) {
                DefaultInitialize();
            } else {
                RoundZero = DateTime.Parse((string)json["round zero"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                EncounterStartRound = (long)json["encounter start round"];
                CurrentRound = (long)json["current round"];
                Combat = (bool)json["combat"];
                if (json["scheduled actions"] != null) {
                    foreach (JProperty sched in json["scheduled actions"]) {
                        scheduledActions[long.Parse(sched.Name)] =
                            ((JArray)sched.Value).Select(x => SheetAction.FromJson((JObject)x)).ToList();
                    }
                }
                if (json["encounter actions"] != null) {
                    encounterActions.AddRange(json["encounter actions"].Select(x => SheetAction.FromJson((JObject)x)));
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
            return Advance(rounds, Context);
        }

        public TimelineAdvanceResult Advance(long rounds, ICharacterContext context) {
            DateTime lastTime = CurrentTime;
            CurrentRound += rounds;
            DateTime time = CurrentTime;

            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.None
            };

            var ctx = context ?? Context;
            var resettableParams = ctx?.Effects?.resettableParameters;

            if (resettableParams != null) {
                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["week"]) ||
                    (time.DayOfWeek < lastTime.DayOfWeek) ||
                    (time.DayOfWeek == lastTime.DayOfWeek && time.TimeOfDay < lastTime.TimeOfDay)
                ) {
                    if (resettableParams.ContainsKey("week")) {
                        var list = resettableParams["week"];
                        if (list.Any(x => x.Value != 0)) {
                            list.ForEach(x => x.Value = 0);
                            result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                        } else {
                            list.ForEach(x => x.Value = 0);
                        }
                    }
                }

                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["day"]) ||
                    (time.TimeOfDay < lastTime.TimeOfDay)
                ) {
                    if (resettableParams.ContainsKey("day")) {
                        var list = resettableParams["day"];
                        if (list.Any(x => x.Value != 0)) {
                            list.ForEach(x => x.Value = 0);
                            result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                        } else {
                            list.ForEach(x => x.Value = 0);
                        }
                    }
                }

                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["hour"]) ||
                    (time.Minute < lastTime.Minute)
                ) {
                    if (resettableParams.ContainsKey("hour")) {
                        var list = resettableParams["hour"];
                        if (list.Any(x => x.Value != 0)) {
                            list.ForEach(x => x.Value = 0);
                            result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                        } else {
                            list.ForEach(x => x.Value = 0);
                        }
                    }
                }

                if (
                    (rounds >= LengthOfTime.UNIT_ROUNDS["minute"]) ||
                    (time.Second < lastTime.Second)
                ) {
                    if (resettableParams.ContainsKey("minute")) {
                        var list = resettableParams["minute"];
                        if (list.Any(x => x.Value != 0)) {
                            list.ForEach(x => x.Value = 0);
                            result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                        } else {
                            list.ForEach(x => x.Value = 0);
                        }
                    }
                }

                if (rounds > 0 && resettableParams.ContainsKey("round")) {
                    var list = resettableParams["round"];
                    if (list.Any(x => x.Value != 0)) {
                        list.ForEach(x => x.Value = 0);
                        result.RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived;
                    } else {
                        list.ForEach(x => x.Value = 0);
                    }
                }
            }

            foreach (long round in scheduledActions.Keys.ToList()) {
                if (round <= CurrentRound) {
                    var actions = scheduledActions[round];
                    scheduledActions.Remove(round);
                    foreach (var action in actions) {
                        result.ExpiredActions.Add(action);
                        if (ctx != null) {
                            var req = action.Perform(ctx);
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
                    DispatchSubsystemLifecycle(ctx, "on_combat_round", result);
                }
            } else if (rounds > 0) {
                outOfCombatRounds += rounds;
                if (outOfCombatRounds >= 10) {
                    outOfCombatRounds = 0;
                    DispatchSubsystemLifecycle(ctx, "on_combat_end", result);
                }
            }

            return result;
        }

        public TimelineAdvanceResult AdvanceTo(DateTime targetTime, ICharacterContext context = null) {
            if (targetTime < CurrentTime) {
                throw new ArgumentOutOfRangeException(nameof(targetTime), "Target time cannot be earlier than CurrentTime.");
            }
            long targetRound = (targetTime.Ticks - RoundZero.Ticks) / TicksPerRound;
            return Advance(targetRound - CurrentRound, context ?? Context);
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

        public TimelineAdvanceResult StartCombat(ICharacterContext context = null) {
            if (this.Combat) {
                return new TimelineAdvanceResult {
                    RefreshRequirement = TimelineRefreshRequirement.None
                };
            }

            this.Combat = true;
            EncounterStartRound = CurrentRound;
            outOfCombatRounds = 0;

            var ctx = context ?? Context;
            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived
            };
            DispatchSubsystemLifecycle(ctx, "on_combat_start", result);
            return result;
        }

        public TimelineAdvanceResult EndCombat(ICharacterContext context = null) {
            if (!this.Combat) {
                return new TimelineAdvanceResult {
                    RefreshRequirement = TimelineRefreshRequirement.None
                };
            }

            this.Combat = false;
            outOfCombatRounds = 0;
            var ctx = context ?? Context;
            var result = new TimelineAdvanceResult {
                RefreshRequirement = TimelineRefreshRequirement.RecomputeDerived
            };

            if (ctx?.Effects?.resettableParameters != null && ctx.Effects.resettableParameters.ContainsKey("encounter")) {
                var list = ctx.Effects.resettableParameters["encounter"];
                list.ForEach(x => x.Value = 0);
            }

            if (ctx != null) {
                foreach (var action in encounterActions) {
                    result.ExpiredActions.Add(action);
                    var req = action.Perform(ctx);
                    if (req == TimelineRefreshRequirement.FullReload) {
                        result.RefreshRequirement = TimelineRefreshRequirement.FullReload;
                    }
                }
            }
            encounterActions.Clear();

            DispatchSubsystemLifecycle(ctx, "on_combat_end", result);

            return result;
        }

        private static void DispatchSubsystemLifecycle(ICharacterContext? ctx, string eventName, TimelineAdvanceResult result) {
            if (ctx?.Subsystems == null) return;
            foreach (var subsystem in ctx.Subsystems) {
                if (subsystem == null || !subsystem.IsActive) continue;
                var req = subsystem.DispatchLifecycle(eventName);
                if (req > result.RefreshRequirement) {
                    result.RefreshRequirement = req;
                }
            }
        }

        public void Schedule(SheetAction action, string durationString, ICharacterContext context = null) {
            var ctx = context ?? Context;
            var effects = ctx?.Effects;
            var items = ctx?.EquippedItems;
            LengthOfTime duration = new LengthOfTime(
                effects != null && items != null
                    ? durationString.FillStatValues(effects, items)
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

