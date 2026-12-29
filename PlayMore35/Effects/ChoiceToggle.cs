using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Items;

namespace PlayMore35.Effects {
    public enum ChoiceTogglePredicate {
        Presence,
        Equals,
        Contains
    }

    public class ChoiceToggle : IToggle {
        private readonly bool _isBindingQuery;
        private readonly string expected;
        private readonly string? actual;

        private readonly string _bindingKey;
        private readonly ChoiceScopeKind _scope;
        private readonly ChoiceTogglePredicate _predicate;
        private readonly string? _expectedValue;
        private readonly string? _explicitSource;
        private readonly ChoiceBindingScope? _originScope;

        public ChoiceToggle(string expected, string? actual = null) {
            _isBindingQuery = false;
            this.expected = expected ?? "";
            this.actual = actual;
            _bindingKey = "";
            _scope = ChoiceScopeKind.Character;
            _predicate = ChoiceTogglePredicate.Presence;
        }

        public ChoiceToggle(
            string key,
            ChoiceScopeKind scope,
            ChoiceTogglePredicate predicate = ChoiceTogglePredicate.Presence,
            string? expectedValue = null,
            string? explicitSource = null,
            ChoiceBindingScope? originScope = null) {
            _isBindingQuery = true;
            expected = "";
            _bindingKey = key ?? "";
            _scope = scope;
            _predicate = predicate;
            _expectedValue = expectedValue;
            _explicitSource = string.IsNullOrWhiteSpace(explicitSource) ? null : explicitSource;
            _originScope = originScope;
        }

        public ChoiceToggle(JObject json) {
            if (json == null) {
                throw new ArgumentNullException(nameof(json));
            }
            _isBindingQuery = true;
            expected = "";
            _bindingKey = (string?)json["key"] ?? "";
            _scope = ChoiceBindingIndex.ParseScopeKind((string?)json["scope"]);
            string? src = (string?)json["source"];
            _explicitSource = string.IsNullOrWhiteSpace(src) ? null : src;

            if (json["equals"] != null && json["equals"]!.Type != JTokenType.Null) {
                _predicate = ChoiceTogglePredicate.Equals;
                _expectedValue = (string?)json["equals"] ?? "";
            } else if (json["contains"] != null && json["contains"]!.Type != JTokenType.Null) {
                _predicate = ChoiceTogglePredicate.Contains;
                _expectedValue = (string?)json["contains"] ?? "";
            } else {
                _predicate = ChoiceTogglePredicate.Presence;
                _expectedValue = null;
            }
        }

        public JToken ToJson() {
            if (!_isBindingQuery) {
                return new JObject(new JProperty("choice", expected));
            }

            var obj = new JObject(new JProperty("key", _bindingKey));
            if (_scope != ChoiceScopeKind.Character) {
                obj["scope"] = _scope.ToString().ToLowerInvariant();
            }
            if (!string.IsNullOrEmpty(_explicitSource)) {
                obj["source"] = _explicitSource;
            }
            if (_predicate == ChoiceTogglePredicate.Equals) {
                obj["equals"] = _expectedValue ?? "";
            } else if (_predicate == ChoiceTogglePredicate.Contains) {
                obj["contains"] = _expectedValue ?? "";
            }
            return new JObject(new JProperty("choice", obj));
        }

        public bool On(EffectPool pool, Equipped items) {
            if (!_isBindingQuery) {
                return !string.IsNullOrEmpty(actual) &&
                       string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            }

            if (pool == null || string.IsNullOrWhiteSpace(_bindingKey)) {
                return false;
            }

            ChoiceBindingScope effectiveScope = ChoiceBindingIndex.ResolveEffectiveScope(_scope, _originScope, _explicitSource);
            var values = pool.ChoiceBindings.Resolve(_bindingKey, effectiveScope);
            if (values.Count == 0) {
                return false;
            }

            switch (_predicate) {
                case ChoiceTogglePredicate.Equals:
                    return values.Count == 1 &&
                           string.Equals(values[0], _expectedValue, StringComparison.OrdinalIgnoreCase);
                case ChoiceTogglePredicate.Contains:
                    return values.Any(v => string.Equals(v, _expectedValue, StringComparison.OrdinalIgnoreCase));
                case ChoiceTogglePredicate.Presence:
                default:
                    return true;
            }
        }

        public IToggle ApplyChoices(string[] choices) {
            if (_isBindingQuery) {
                return this;
            }
            if (string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)) {
                return this;
            }
            string? match = choices?.FirstOrDefault(c =>
                !string.IsNullOrEmpty(c) &&
                string.Equals(c, expected, StringComparison.OrdinalIgnoreCase));
            return new ChoiceToggle(expected, match ?? (choices != null && choices.Length > 0 ? choices[0] : null));
        }

        public IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            if (!_isBindingQuery) {
                return this;
            }
            return new ChoiceToggle(_bindingKey, _scope, _predicate, _expectedValue, _explicitSource, originScope);
        }
    }
}
