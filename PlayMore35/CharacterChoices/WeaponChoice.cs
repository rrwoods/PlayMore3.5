using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PlayMore35.CharacterChoices {
    public class WeaponChoice : IJsonable {
        public string Name;
        public int SizeCategory;
        public List<string> MeleeProperties;
        public List<string> SecondHeadProperties;
        public List<string> ProjectileProperties;
        public List<string> ThrownProperties;

        public JToken ToJson() {
            return new JObject(
                new JProperty("name", Name),
                new JProperty("size", SizeCategory),
                new JProperty("melee properties", new JArray(MeleeProperties)),
                new JProperty("second head properties", new JArray(SecondHeadProperties)),
                new JProperty("projectile properties", new JArray(ProjectileProperties)),
                new JProperty("thrown properties", new JArray(ThrownProperties))
            );
        }

        public WeaponChoice(JObject json) {
            Name = json.GetRequiredString("name");
            SizeCategory = (int)json["size"]!;
            MeleeProperties = json.GetRequiredArray("melee properties").Select(x => x.GetRequiredStringValue("melee properties")).ToList();
            SecondHeadProperties = json.GetRequiredArray("second head properties").Select(x => x.GetRequiredStringValue("second head properties")).ToList();
            ProjectileProperties = json.GetRequiredArray("projectile properties").Select(x => x.GetRequiredStringValue("projectile properties")).ToList();
            ThrownProperties = json.GetRequiredArray("thrown properties").Select(x => x.GetRequiredStringValue("thrown properties")).ToList();
        }

        public WeaponChoice() {
            Name = "";
            SizeCategory = 0;
            MeleeProperties = new List<string>();
            SecondHeadProperties = new List<string>();
            ProjectileProperties = new List<string>();
            ThrownProperties = new List<string>();
        }

        public WeaponChoice Clone() {
            return new WeaponChoice {
                Name = Name,
                SizeCategory = SizeCategory,
                MeleeProperties = new List<string>(MeleeProperties ?? Enumerable.Empty<string>()),
                SecondHeadProperties = new List<string>(SecondHeadProperties ?? Enumerable.Empty<string>()),
                ProjectileProperties = new List<string>(ProjectileProperties ?? Enumerable.Empty<string>()),
                ThrownProperties = new List<string>(ThrownProperties ?? Enumerable.Empty<string>())
            };
        }

        public string FullName() {
            return
                string.Join("", MeleeProperties.Select(x => x + " ")) +
                string.Join("", SecondHeadProperties.Select(x => x + " ")) +
                string.Join("", ProjectileProperties.Select(x => x + " ")) +
                string.Join("", ThrownProperties.Select(x => x + " ")) +
                Name;
        }

        public override string ToString() {
            return FullName();
        }
    }
}
