using System;
using PlayMore35.Global;

namespace PlayMore35.UI {
    /// <summary>
    /// Coordinates timeline, combat, and turn state transitions for a bound character session.
    /// </summary>
    public sealed class TimelineCoordinator {
        private readonly Func<PickTimeMode, DateTime, DateTime, DateTime?> _promptTime;
        private ICharacterSession? _session;
        private Action? _onEffectsChanged;
        private Action? _onCampaignTimeChanged;
        private Action? _onTimelineChanged;

        public TimelineCoordinator(Func<PickTimeMode, DateTime, DateTime, DateTime?> promptTime) {
            _promptTime = promptTime ?? throw new ArgumentNullException(nameof(promptTime));
        }

        public void BindSession(
            ICharacterSession session,
            Action? onEffectsChanged = null,
            Action? onCampaignTimeChanged = null,
            Action? onTimelineChanged = null) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _onEffectsChanged = onEffectsChanged;
            _onCampaignTimeChanged = onCampaignTimeChanged;
            _onTimelineChanged = onTimelineChanged;
        }

        public void ToggleCombat() {
            if (_session == null) {
                return;
            }
            TimelineAdvanceResult result = _session.Timeline.Combat
                ? _session.EndCombat()
                : _session.StartCombat();
            NotifyTransition(result);
        }

        public void ToggleTurn() {
            if (_session == null) {
                return;
            }
            TimelineAdvanceResult result = _session.Timeline.IsInTurn
                ? _session.EndTurn()
                : _session.BeginTurn();
            NotifyTransition(result);
        }

        public void RequestAdvance() {
            if (_session == null) {
                return;
            }
            DateTime cur = _session.Timeline.CurrentTime;
            DateTime? chosen = _promptTime(PickTimeMode.AdvanceTimeline, cur, cur);
            if (!chosen.HasValue) {
                return;
            }
            TimelineAdvanceResult result = _session.AdvanceTo(chosen.Value);
            NotifyTransition(result);
        }

        public void AdvanceMinutes(int minutes) {
            if (_session == null || _session.Timeline.Combat || minutes <= 0) {
                return;
            }
            long rounds = minutes * (60L / Timeline.SecondsPerRound);
            TimelineAdvanceResult result = _session.AdvanceTimeline(rounds);
            NotifyTransition(result);
        }

        public void SetTrackActionCosts(bool enabled) {
            if (_session == null || _session.Timeline.TrackActionCosts == enabled) {
                return;
            }
            _session.Timeline.TrackActionCosts = enabled;
            _onEffectsChanged?.Invoke();
            _onTimelineChanged?.Invoke();
        }

        public void RequestCampaignTimeAdjust() {
            if (_session == null || _session.Timeline.Combat) {
                return;
            }
            DateTime cur = _session.Timeline.CurrentTime;
            DateTime? chosen = _promptTime(PickTimeMode.AdjustCampaignSetting, cur, _session.Timeline.MinCampaignTime);
            if (!chosen.HasValue) {
                return;
            }
            _session.SetCampaignTime(chosen.Value);
            _onCampaignTimeChanged?.Invoke();
            _onTimelineChanged?.Invoke();
        }

        private void NotifyTransition(TimelineAdvanceResult result) {
            if (result.RefreshRequirement != TimelineRefreshRequirement.None) {
                _onEffectsChanged?.Invoke();
            }
            _onTimelineChanged?.Invoke();
        }
    }
}
