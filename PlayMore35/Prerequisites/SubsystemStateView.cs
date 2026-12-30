using System;
using System.Collections.Generic;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.Prerequisites {
    internal sealed class SubsystemStateView : IPrerequisiteStateView {
        private readonly SubsystemEnvironment _env;
        private readonly SubsystemDefinition _definition;
        private readonly SubsystemState? _state;
        private ResolvedClassProgression? _resolvedProgression;
        private bool _progressionResolved;

        public SubsystemStateView(
            SubsystemEnvironment environment,
            SubsystemDefinition definition,
            SubsystemState? state) {
            _env = environment;
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _state = state;
        }

        public int GetStatValue(string statName) =>
            PrerequisiteStateViewHelpers.GetStatValue(_env.Effects, _env.EquippedItems, statName);

        public bool HasFeat(string featName, string? choice = null) =>
            PrerequisiteStateViewHelpers.HasFeat(_env.Character, featName, choice);

        public IReadOnlyList<string> GetFeatChoices(string featName) =>
            PrerequisiteStateViewHelpers.GetFeatChoices(_env.Character, featName);

        public bool HasFeature(string featureName) {
            if (string.IsNullOrWhiteSpace(featureName)) {
                return false;
            }
            if (!_progressionResolved) {
                _progressionResolved = true;
                if (_env.Character != null && _env.Catalog != null) {
                    _resolvedProgression = ClassModificationResolver.Resolve(_env.Character, _env.Catalog);
                }
            }
            return _resolvedProgression?.HasFeature(featureName) ?? false;
        }

        public bool HasWeaponProficiency(string target) =>
            PrerequisiteStateViewHelpers.HasWeaponProficiency(_env.Effects, _env.EquippedItems, _env.Catalog, target);

        public bool HasArmorProficiency(string target) =>
            PrerequisiteStateViewHelpers.HasArmorProficiency(_env.Effects, _env.EquippedItems, _env.Catalog, target);

        public bool HasShieldProficiency(string target) =>
            PrerequisiteStateViewHelpers.HasShieldProficiency(_env.Effects, _env.EquippedItems, _env.Catalog, target);

        public IReadOnlyList<string> GetProficiencyCandidates(string category) =>
            PrerequisiteStateViewHelpers.GetProficiencyCandidates(_env.Catalog, category);

        public string Race => (_env.Character?.race ?? string.Empty).Trim();

        public IReadOnlyList<string> Subtypes => _env.Effects?.SubTypes ?? (IReadOnlyList<string>)Array.Empty<string>();

        public string Alignment => (_env.Character?.alignment ?? string.Empty).Trim();

        public int CountSubsystemElements(string subsystemId, string? propertyName, string? propertyValue, CandidateContext candidate) {
            if (string.IsNullOrWhiteSpace(subsystemId)) {
                return 0;
            }

            if (string.Equals(subsystemId, _definition.Id, StringComparison.OrdinalIgnoreCase)) {
                return PrerequisiteStateViewHelpers.CountBuildableSubsystemElements(
                    _definition,
                    _state,
                    _env,
                    propertyName,
                    propertyValue,
                    candidate);
            }

            if (_env.Catalog != null &&
                _env.Character != null &&
                _env.Catalog.Subsystems.TryGetValue(subsystemId, out var otherDef) &&
                _env.Character.Subsystems.TryGetValue(subsystemId, out var otherState)) {
                return PrerequisiteStateViewHelpers.CountBuildableSubsystemElements(
                    otherDef,
                    otherState,
                    _env,
                    propertyName,
                    propertyValue,
                    candidate);
            }

            return 0;
        }

        public bool TryGetSubsystemFloorSpec(
            CandidateContext candidate,
            out string subsystemId,
            out string? propertyName,
            out string? propertyValue,
            out string? unit) {
            subsystemId = string.Empty;
            propertyName = null;
            propertyValue = null;
            unit = null;

            if (candidate.MinimumPrerequisiteCount <= 0) {
                return false;
            }

            subsystemId = _definition.Id;
            unit = _definition.PrerequisiteUnit;
            propertyName = string.IsNullOrWhiteSpace(_definition.PrerequisiteProperty)
                ? null
                : _definition.PrerequisiteProperty;

            if (propertyName != null) {
                var elem = PrerequisiteStateViewHelpers.FindElement(_definition, candidate.CandidateElement);
                propertyValue = elem?.GetProperty<string>(propertyName);
                if (string.IsNullOrWhiteSpace(propertyValue)) {
                    return false;
                }
            }

            return true;
        }
    }
}
