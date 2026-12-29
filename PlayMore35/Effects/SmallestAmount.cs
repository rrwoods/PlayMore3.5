using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class SmallestAmount : IAmount {
        private List<IAmount> Amounts = new List<IAmount>();

        public JToken ToJson() {
            return new JObject(new JProperty("smallest", new JArray(Amounts.Select(x => x.ToJson()))));
        }

        public SmallestAmount(JArray array) {
            Amounts.AddRange(array.Select(x => Amount.FromJson(x)!));
        }

        public SmallestAmount(IEnumerable<IAmount> amounts) {
            Amounts.AddRange(amounts);
        }

        public SmallestAmount BindScope(ChoiceBindingScope? originScope) {
            var bound = Amounts.Select(a => Amount.BindScope(a, originScope)).ToList();
            return new SmallestAmount(bound);
        }

        public int Get(EffectPool pool, Items.Equipped items) {
            return Amounts.Select(x => x.Get(pool, items)).Min();
        }
    }
}
