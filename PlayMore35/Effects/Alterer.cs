using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class Alterer<AlterType, SubjectType> : IJsonable where AlterType : IJsonable {
        public AlterType mod = default!;
        public ISubjectMatcher<SubjectType> affects = default!;
        public IToggle Toggle = AlwaysOn.Instance;

        public JToken ToJson() {
            JObject json = new JObject(
                new JProperty("affects", affects.ToJson()),
                new JProperty("mod", mod.ToJson())
            );
            if (Toggle != AlwaysOn.Instance) {
                json.Add("active", Toggle.ToJson());
            }
            return json;
        }

        public Alterer<AlterType, SubjectType> ApplyChoices(string[] choices) {
            return new Alterer<AlterType, SubjectType> {
                mod = mod,
                affects = affects.ApplyChoices(choices),
                Toggle = Toggle.ApplyChoices(choices)
            };
        }

        public Alterer<AlterType, SubjectType> ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            AlterType boundMod = mod is Modifier modifier
                ? (AlterType)(object)modifier.BindScope(originScope)
                : mod;
            return new Alterer<AlterType, SubjectType> {
                mod = boundMod,
                affects = affects.ApplyBindings(bindings, originScope),
                Toggle = Toggle.ApplyBindings(bindings, originScope)
            };
        }
    }
}
