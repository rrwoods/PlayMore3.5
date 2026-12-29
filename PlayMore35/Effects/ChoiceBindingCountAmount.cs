using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    /// <summary>
    /// Counts distinct non-empty values resolved from a Choice Binding query at runtime.
    /// </summary>
    public class ChoiceBindingCountAmount : IAmount {
        public string Key { get; }
        public ChoiceScopeKind Scope { get; }
        public string? ExplicitSource { get; }
        private readonly ChoiceBindingScope? _originScope;

        public ChoiceBindingCountAmount(
            string key,
            ChoiceScopeKind scope = ChoiceScopeKind.Character,
            string? explicitSource = null,
            ChoiceBindingScope? originScope = null) {
            Key = key ?? "";
            Scope = scope;
            ExplicitSource = string.IsNullOrWhiteSpace(explicitSource) ? null : explicitSource;
            _originScope = originScope;
        }

        public ChoiceBindingCountAmount(JObject json)
            : this(
                (string?)json?["key"] ?? "",
                ChoiceBindingIndex.ParseScopeKind((string?)json?["scope"]),
                (string?)json?["source"]) {
        }

        public ChoiceBindingCountAmount BindScope(ChoiceBindingScope? originScope) {
            return new ChoiceBindingCountAmount(Key, Scope, ExplicitSource, originScope);
        }

        public int Get(EffectPool pool, Items.Equipped items) {
            if (pool == null || string.IsNullOrWhiteSpace(Key)) {
                return 0;
            }

            ChoiceBindingScope effectiveScope = ChoiceBindingIndex.ResolveEffectiveScope(Scope, _originScope, ExplicitSource);
            var values = pool.ChoiceBindings.Resolve(Key, effectiveScope);
            if (values.Count == 0) {
                return 0;
            }

            var distinct = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < values.Count; i++) {
                if (!string.IsNullOrWhiteSpace(values[i])) {
                    distinct.Add(values[i]);
                }
            }
            return distinct.Count;
        }

        public JToken ToJson() {
            var obj = new JObject(new JProperty("key", Key));
            if (Scope != ChoiceScopeKind.Character) {
                obj["scope"] = Scope.ToString().ToLowerInvariant();
            }
            if (!string.IsNullOrEmpty(ExplicitSource)) {
                obj["source"] = ExplicitSource;
            }
            return new JObject(new JProperty("choice binding count", obj));
        }
    }
}
