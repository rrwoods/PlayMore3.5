using System;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Effects {
    /// <summary>
    /// Declarative projection directive on an <see cref="Effect"/> that projects a named aspect of a
    /// catalog <see cref="Subsystems.SubsystemElement"/> referenced by a Choice Binding (or a derived
    /// catalog element referenced by property).
    /// </summary>
    public sealed class EffectProjection : IJsonable {
        public string From { get; }
        public string Aspect { get; }
        public string? Catalog { get; }

        public EffectProjection(string from, string aspect, string? catalog = null) {
            From = from ?? "";
            Aspect = aspect ?? "";
            Catalog = string.IsNullOrWhiteSpace(catalog) ? null : catalog!.Trim();
        }

        public EffectProjection(JObject json) {
            if (json == null) {
                throw new ArgumentNullException(nameof(json));
            }
            From = (string?)json["from"] ?? "";
            Aspect = (string?)json["aspect"] ?? "";
            string? catalog = (string?)json["catalog"];
            Catalog = string.IsNullOrWhiteSpace(catalog) ? null : catalog!.Trim();
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("from", From),
                new JProperty("aspect", Aspect)
            );
            if (!string.IsNullOrEmpty(Catalog)) {
                json.Add(new JProperty("catalog", Catalog));
            }
            return json;
        }
    }
}
