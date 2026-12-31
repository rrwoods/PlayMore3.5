using PlayMore35.Effects;
using Newtonsoft.Json.Linq;

using static PlayMore35.Effects.Constants;

namespace PlayMore35.Items {
    public class WeaponProperty : IJsonable {
        public readonly string Name;

        // For effects that modify something other than the weapon, like the initiative bonus from the warning property
        public Effect? GlobalEffect = null;

        public ExtraAttack? ExtraAttack = null;
        public Modifier? AttackModifier = null;
        public Modifier? DamageModifier = null;
        public Modifier? ThreatModifier = null;
        public (int qty, int size) ExtraDamage = (0, 0);

        public JToken ToJson() {
            JObject json = new JObject(new JProperty("name", Name));
            if (GlobalEffect != null) {
                json["effect"] = GlobalEffect.ToJson();
            }
            if (ExtraAttack != null) {
                json["extra attack"] = ExtraAttack.ToJson();
            }
            if (AttackModifier != null) {
                json["attack modifier"] = AttackModifier.ToJson();
            }
            if (DamageModifier != null) {
                json["damage modifier"] = DamageModifier.ToJson();
            }
            if (ThreatModifier != null) {
                json["threat modifier"] = ThreatModifier.ToJson();
            }
            if (ExtraDamage.qty != 0) {
                json["extra damage"] = DiceGroup.ToDNotation(ExtraDamage);
            }
            return json;
        }

        public WeaponProperty(JObject json) {
            Name = json.GetRequiredString("name");
            if (json.GetOptionalObject("effect") is JObject effectObj) {
                GlobalEffect = new Effect(effectObj);
            }
            if (json.GetOptionalObject("extra attack") is JObject extraAttackObj) {
                ExtraAttack = new ExtraAttack(extraAttackObj);
            }
            if (json.GetOptionalObject("attack modifier") is JObject attackModObj) {
                AttackModifier = new Modifier(attackModObj);
            }
            if (json.GetOptionalObject("damage modifier") is JObject damageModObj) {
                DamageModifier = new Modifier(damageModObj);
            }
            if (json.GetOptionalObject("threat modifier") is JObject threatModObj) {
                ThreatModifier = new Modifier(threatModObj);
            }
            if (json.GetOptionalString("extra damage") is string extraDamage) {
                ExtraDamage = DiceGroup.FromDNotation(extraDamage);
            }
        }
    }
}
