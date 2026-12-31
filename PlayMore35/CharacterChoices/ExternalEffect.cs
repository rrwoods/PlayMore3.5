using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;

namespace PlayMore35.CharacterChoices {
    public class ExternalEffect : IJsonable {
        public List<FlagDefinition> Flags = new List<FlagDefinition>();
        public List<ParameterDefinition> Params = new List<ParameterDefinition>();
        public Effect Effect;

        public JToken ToJson() {
            JObject json = new JObject(new JProperty("effect", Effect.ToJson()));
            json.AddList("flags", Flags);
            json.AddList("params", Params);
            return json;
        }

        public ExternalEffect(JObject json) {
            Effect = new Effect(json.GetRequiredObject("effect"));
            if (json.GetOptionalArray("flags") is JArray flagsArr) {
                Flags.AddRange(flagsArr.Select(x => new FlagDefinition((JObject)x)));
            }
            if (json.GetOptionalArray("params") is JArray paramsArr) {
                Params.AddRange(paramsArr.Select(x => new ParameterDefinition((JObject)x)));
            }
        }
    }
}
