using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using System.Collections.Generic;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Effects {
    public class Text : IJsonable {
        // not serialized; only populated when shipping effects over to the UI.
        public string Name = "";
        public string ParameterName = "";
        public string ParameterLabel = "";
        public List<SheetAction> associatedAction = new List<SheetAction>();

        public string Category = "";
        public string Description = "";
        public string? ActionType { get; set; }

        // Any given effect should only have one Text component that has this, or undefined behavior may result
        public ActionResource? Resource = null;

        public JToken ToJson() {
            JObject json = new JObject(
                new JProperty("category", Category),
                new JProperty("text", Description)
            );
            if (!string.IsNullOrEmpty(ActionType)) {
                json["actionType"] = ActionType;
            }
            if (Resource != null) {
                json["resource"] = Resource.ToJson();
            }
            return json;
        }

        public Text(JObject json) {
            Category = (string?)json["category"] ?? "";
            Description = (string?)json["text"] ?? "";
            ActionType = (string?)json["actionType"];
            if (json["resource"] != null) {
                Resource = new ActionResource((JObject)json["resource"]!);
            }
        }

        public Text() {

        }

        public Text(Text copy) {
            Name = copy.Name;
            ParameterName = copy.ParameterName;
            ParameterLabel = copy.ParameterLabel;
            associatedAction = new List<SheetAction>(copy.associatedAction);
            Category = copy.Category;
            Description = copy.Description;
            ActionType = copy.ActionType;
            Resource = copy.Resource;
        }

        public Text SetName(string name) {
            Name = name;
            return this;
        }

        public Text SetDescription(string newDescription) {
            Description = newDescription;
            return this;
        }

        public Text ApplyChoices(string[] choices) {
            return new Text(this).SetDescription(Effect.ExpandChoices(Description, choices));
        }

        public Text ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            if (bindings == null) return this;
            return new Text(this).SetDescription(bindings.ExpandTemplate(Description, originScope));
        }

        public Text FillStatValues(EffectPool effects, Equipped items, string name) {
            return new Text(this).SetName(name).SetDescription(Description.FillStatValues(effects, items)).ComputeUses(effects, items);
        }

        public Text ComputeUses(EffectPool effects, Equipped items) {
            if (Resource != null) {
                Resource.ComputeUses(Name, effects, items);
            }
            return this;
        }
    }
}
