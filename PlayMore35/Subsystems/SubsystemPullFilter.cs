using System;
using Newtonsoft.Json.Linq;
using PlayMore35.Global;

namespace PlayMore35.Subsystems {
    public enum PullFilterScope {
        Source,
        Character
    }

    /// <summary>
    /// Declarative element-access pull filter evaluated against Choice Bindings
    /// in <see cref="SubsystemEngine"/>.
    /// </summary>
    public sealed class SubsystemPullFilter : IJsonable {
        public string Property { get; }
        public string Choice { get; }
        public PullFilterScope Scope { get; }

        public SubsystemPullFilter(string property, string choice, PullFilterScope scope) {
            if (string.IsNullOrWhiteSpace(property)) {
                throw new InvalidOperationException("SubsystemPullFilter requires a non-empty 'property'.");
            }
            if (string.IsNullOrWhiteSpace(choice)) {
                throw new InvalidOperationException("SubsystemPullFilter requires a non-empty 'choice'.");
            }
            Property = property.Trim();
            Choice = choice.Trim();
            Scope = scope;
        }

        public SubsystemPullFilter(JObject json)
            : this(
                RequireNonEmptyString(json, "property"),
                RequireNonEmptyString(json, "choice"),
                RequireScope(json)) {
        }

        private static string RequireNonEmptyString(JObject json, string key) {
            if (json == null) {
                throw new InvalidOperationException($"SubsystemPullFilter JSON cannot be null (missing '{key}').");
            }
            string? val = (string?)json[key];
            if (string.IsNullOrWhiteSpace(val)) {
                throw new InvalidOperationException($"SubsystemPullFilter requires a non-empty '{key}' string in JSON.");
            }
            return val!.Trim();
        }

        private static PullFilterScope RequireScope(JObject json) {
            if (json == null) {
                throw new InvalidOperationException("SubsystemPullFilter JSON cannot be null (missing 'scope').");
            }
            string? scopeStr = (string?)json["scope"];
            if (string.Equals(scopeStr, "source", StringComparison.OrdinalIgnoreCase)) {
                return PullFilterScope.Source;
            }
            if (string.Equals(scopeStr, "character", StringComparison.OrdinalIgnoreCase)) {
                return PullFilterScope.Character;
            }
            throw new InvalidOperationException(
                $"SubsystemPullFilter requires explicit 'scope' of 'source' or 'character' in JSON (got '{scopeStr ?? "<null>"}').");
        }

        public JToken ToJson() {
            return new JObject {
                ["property"] = Property,
                ["choice"] = Choice,
                ["scope"] = Scope == PullFilterScope.Source ? "source" : "character"
            };
        }
    }
}
