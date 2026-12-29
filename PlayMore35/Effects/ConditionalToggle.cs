using System;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class ConditionalToggle : IToggle {
        private IAmount Left;
        private readonly Relation Relationship;
        private IAmount Right;

        public JToken ToJson() {
            return new JObject(new JProperty("conditional", new JObject(
                new JProperty("left", Left.ToJson()),
                new JProperty("relation", Relationship.ToString()),
                new JProperty("right", Right.ToJson())
            )));
        }

        public ConditionalToggle(JObject obj) {
            Left = Amount.FromJson(obj["left"]!)!;
            Relationship = (Relation) Enum.Parse(typeof(Relation), (string)obj["relation"]!, false);
            Right = Amount.FromJson(obj["right"]!)!;
        }

        private ConditionalToggle(IAmount left, Relation relationship, IAmount right) {
            Left = left;
            Relationship = relationship;
            Right = right;
        }


        public bool On(EffectPool pool, Items.Equipped items) {
            int left = Left.Get(pool, items);
            int right = Right.Get(pool, items);

            switch (Relationship) {
                case Relation.LESS_THAN:
                    return left < right;
                case Relation.LESS_THAN_OR_EQUAL:
                    return left <= right;
                case Relation.EQUAL:
                    return left == right;
                case Relation.GREATER_THAN_OR_EQUAL:
                    return left >= right;
                case Relation.GREATER_THAN:
                    return left > right;
            }

            return false; // we should never get here...
        }

        public IToggle ApplyChoices(string[] choices) {
            return this;
        }

        public IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            var boundLeft = Amount.BindScope(Left, originScope);
            var boundRight = Amount.BindScope(Right, originScope);
            return ReferenceEquals(boundLeft, Left) && ReferenceEquals(boundRight, Right)
                ? this
                : new ConditionalToggle(boundLeft, Relationship, boundRight);
        }
    }
}
