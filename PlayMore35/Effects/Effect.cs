using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Effects {
    public class Effect : IJsonable {
        public Effect(string name) {
            Name = name;
        }

        public string Name { get; private set; }
        public string Parameter { get; set; } = "";
        public string ParameterName => string.IsNullOrEmpty(Parameter) ? "" : $"{Name} {Parameter}";
        public IToggle Toggle = AlwaysOn.Instance;
        public ChoiceBindingScope? OriginScope { get; private set; }
        public EffectProjection? Projection { get; set; }

        private readonly List<Alterer<ExtraAttack, Attack>> ExtraAttacks = new List<Alterer<ExtraAttack, Attack>>();
        private readonly List<Alterer<Modifier, Attack>> AttackModifiers = new List<Alterer<Modifier, Attack>>();
        private readonly List<Alterer<Modifier, Attack>> DamageModifiers = new List<Alterer<Modifier, Attack>>();
        private readonly List<Alterer<DiceGroup, Attack>> ExtraDice = new List<Alterer<DiceGroup, Attack>>();
        private readonly List<Alterer<Modifier, Attack>> ThreatModifiers = new List<Alterer<Modifier, Attack>>();
        private readonly List<Alterer<Multiplier, Attack>> RangeMultipliers = new List<Alterer<Multiplier, Attack>>();

        private readonly List<Alterer<Modifier, Statistic>> Modifiers = new List<Alterer<Modifier, Statistic>>();
        private readonly List<Alterer<Multiplier, Statistic>> Multipliers = new List<Alterer<Multiplier, Statistic>>();

        public readonly List<string> WeaponFamiliarity = new List<string>();
        private readonly List<AttackMatcher> WeaponProficiencies = new List<AttackMatcher>();

        // This could be done as an ArmorMatcher, but that feels too heavyweight right now.  If it turns out
        // armor proficiences get any more complicated than this, though, I will unjankify this and make an ArmorMatcher instead.
        private readonly List<Armor.WeightCategory> ArmorProficiencies = new List<Armor.WeightCategory>();
        private readonly List<string> ExoticArmorProficiencies = new List<string>();

        // See above not about armor proficiencies.
        private readonly List<bool> ShieldProficiencies = new List<bool>(); // false = shield prof, true = shield+tower prof
        private readonly List<string> ExoticShieldProficiencies = new List<string>();

        private readonly List<string> Flags = new List<string>();
        public readonly List<Text> Text = new List<Text>();
        public readonly List<SheetAction> associatedAction = new List<SheetAction>();
        public readonly List<SubsystemSlotGrant> Slots = new List<SubsystemSlotGrant>();
        public readonly List<ChoiceDescriptor> Choices = new List<ChoiceDescriptor>();

        public override string ToString() {
            return Name;
        }

        public JToken ToJson() {
            JObject json = new JObject(new JProperty("name", Name));
            if (!string.IsNullOrEmpty(Parameter)) {
                json.Add("parameter", Parameter);
            }
            if (Toggle != AlwaysOn.Instance) {
                json.Add("active", Toggle.ToJson());
            }
            json.AddList("extra attacks", ExtraAttacks);
            json.AddList("attack", AttackModifiers);
            json.AddList("damage", DamageModifiers);
            json.AddList("dice", ExtraDice);
            json.AddList("threat", ThreatModifiers);
            json.AddList("range", RangeMultipliers);
            json.AddList("modifiers", Modifiers);
            json.AddList("multipliers", Multipliers);
            json.AddList("weapon familiarity", WeaponFamiliarity);
            json.AddList("weapon proficiencies", WeaponProficiencies);
            if (ArmorProficiencies.Any()) {
                json.Add("armor proficiencies", new JArray(ArmorProficiencies));
            }
            if (ExoticArmorProficiencies.Any()) {
                json.Add("exotic armor proficiencies", new JArray(ExoticArmorProficiencies));
            }
            if (ShieldProficiencies.Any()) {
                json.Add("shield proficiencies", new JArray(ShieldProficiencies.Select(x => x ? "tower" : "normal")));
            }
            if (ExoticShieldProficiencies.Any()) {
                json.Add("exotic shield proficiencies", new JArray(ExoticShieldProficiencies));
            }
            json.AddList("flags", Flags);
            json.AddList("text", Text);
            json.AddList("actions", associatedAction);
            json.AddList("slots", Slots);
            json.AddList("choices", Choices);
            if (Projection != null) {
                json.Add("projection", Projection.ToJson());
            }
            return json;
        }

        public Effect(JObject json) {
            Name = (string?)json["name"] ?? "";
            if (json["parameter"] != null) {
                Parameter = (string?)json["parameter"] ?? "";
            }
            if (json["active"] != null) {
                Toggle = Effects.Toggle.FromJson(json["active"]) ?? AlwaysOn.Instance;
            }
            if (json["extra attacks"] != null) {
                ExtraAttacks.AddRange(json["extra attacks"]!.Select(x => new Alterer<ExtraAttack, Attack> {
                    affects = new AttackMatcher((JObject)x["affects"]!),
                    mod = new ExtraAttack((JObject)x["mod"]!),
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["attack"] != null) {
                AttackModifiers.AddRange(json["attack"]!.Select(x => new Alterer<Modifier, Attack> {
                    affects = new AttackMatcher((JObject)x["affects"]!),
                    mod = new Modifier((JObject)x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["damage"] != null) {
                DamageModifiers.AddRange(json["damage"]!.Select(x => new Alterer<Modifier, Attack> {
                    affects = new AttackMatcher((JObject)x["affects"]!),
                    mod = new Modifier((JObject)x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["dice"] != null) {
                ExtraDice.AddRange(json["dice"]!.Select(x => new Alterer<DiceGroup, Attack> {
                    affects = new AttackMatcher((JObject)x["affects"]!),
                    mod = new DiceGroup(x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["threat"] != null) {
                ThreatModifiers.AddRange(json["threat"]!.Select(x => new Alterer<Modifier, Attack> {
                    affects = new AttackMatcher((JObject)x["affects"]!),
                    mod = new Modifier((JObject)x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["range"] != null) {
                RangeMultipliers.AddRange(json["range"]!.Select(x => new Alterer<Multiplier, Attack> {
                    affects = new AttackMatcher((JObject)x["affects"]!),
                    mod = new Multiplier((decimal)x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["modifiers"] != null) {
                Modifiers.AddRange(json["modifiers"]!.Select(x => new Alterer<Modifier, Statistic> {
                    affects = new StatisticMatcher((string)x["affects"]!),
                    mod = new Modifier((JObject)x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["multipliers"] != null) {
                Multipliers.AddRange(json["multipliers"]!.Select(x => new Alterer<Multiplier, Statistic> {
                    affects = new StatisticMatcher((string)x["affects"]!),
                    mod = new Multiplier((decimal)x["mod"]!) {
                        Name = Name
                    },
                    Toggle = x["active"] != null ? (Effects.Toggle.FromJson(x["active"]) ?? AlwaysOn.Instance) : AlwaysOn.Instance
                }));
            }
            if (json["weapon familiarity"] != null) {
                WeaponFamiliarity.AddRange(json["weapon familiarity"]!.Select(x => (string)x!));
            }
            if (json["weapon proficiencies"] != null) {
                WeaponProficiencies.AddRange(json["weapon proficiencies"]!.Select(x => new AttackMatcher((JObject)x!)));
            }
            if (json["armor proficiencies"] != null) {
                ArmorProficiencies.AddRange(json["armor proficiencies"]!.Select(x =>
                    (Armor.WeightCategory) Enum.Parse(typeof(Armor.WeightCategory), (string)x!, false)
                ));
            }
            if (json["exotic armor proficiencies"] != null) {
                ExoticArmorProficiencies.AddRange(json["exotic armor proficiencies"]!.Select(x => (string)x!));
            }
            if (json["shield proficiencies"] != null) {
                ShieldProficiencies.AddRange(json["shield proficiencies"]!.Select(x => ((string)x!).Equals("tower")));
            }
            if (json["exotic shield proficiencies"] != null) {
                ExoticShieldProficiencies.AddRange(json["exotic shield proficiencies"]!.Select(x => (string)x!));
            }
            if (json["flags"] != null) {
                Flags.AddRange(json["flags"]!.Select(x => (string)x!));
            }
            if (json["text"] != null) {
                Text.AddRange(json["text"]!.Select(x => new Text((JObject)x!)));
            }
            if (json["actions"] != null) {
                associatedAction.AddRange(json["actions"]!.Select(x => SheetAction.FromJson((JObject)x!)!));
            }
            if (json["slots"] != null) {
                Slots.AddRange(json["slots"]!.Select(x => new SubsystemSlotGrant((JObject)x!)));
            }
            if (json["choices"] != null) {
                Choices.AddRange(json["choices"]!.Select(x => new ChoiceDescriptor((JObject)x!)));
            }
            if (json["projection"] is JObject projectionObj) {
                Projection = new EffectProjection(projectionObj);
            }
        }

        private static readonly Regex ChoicePlaceholderRegex = new Regex(@"\$\{class\}|\$(?:(\d+)|(?!\{))", RegexOptions.Compiled);

        /// <summary>
        /// Expands <c>$1</c>, <c>$2</c>, ... (1-indexed) and <c>$</c> (comma-space joined non-empty choices)
        /// in a single pass, preserving unrelated <c>${...}</c> subsystem placeholders.
        /// </summary>
        public static string ExpandChoices(string? template, string[] choices) {
            if (string.IsNullOrEmpty(template)) {
                return "";
            }
            string[] safeChoices = choices ?? Array.Empty<string>();
            string firstNonEmpty = safeChoices.FirstOrDefault(c => !string.IsNullOrEmpty(c)) ?? "";
            string joined = string.Join(", ", safeChoices.Where(c => !string.IsNullOrEmpty(c)));
            return ChoicePlaceholderRegex.Replace(template, match => {
                if (match.Groups[1].Success) {
                    if (int.TryParse(match.Groups[1].Value, out int oneBasedIndex) &&
                        oneBasedIndex >= 1 &&
                        oneBasedIndex <= safeChoices.Length) {
                        return safeChoices[oneBasedIndex - 1] ?? "";
                    }
                    return "";
                }
                if (match.Value == "${class}") {
                    return firstNonEmpty;
                }
                return joined;
            });
        }

        /// <summary>
        /// Returns a copy of this <see cref="Effect"/> with all template placeholders expanded from <paramref name="choices"/>.
        /// </summary>
        public Effect ApplyChoices(string[] choices) {
            string[] safeChoices = choices ?? Array.Empty<string>();
            Effect copy = new Effect(Name) {
                Parameter = ExpandChoices(Parameter, safeChoices),
                Toggle = Toggle.ApplyChoices(safeChoices),
                OriginScope = OriginScope,
                Projection = Projection
            };

            copy.ExtraAttacks.AddRange(ExtraAttacks.Select(x => x.ApplyChoices(safeChoices)));
            copy.AttackModifiers.AddRange(AttackModifiers.Select(x => x.ApplyChoices(safeChoices)));
            copy.DamageModifiers.AddRange(DamageModifiers.Select(x => x.ApplyChoices(safeChoices)));
            copy.ExtraDice.AddRange(ExtraDice.Select(x => x.ApplyChoices(safeChoices)));
            copy.ThreatModifiers.AddRange(ThreatModifiers.Select(x => x.ApplyChoices(safeChoices)));
            copy.RangeMultipliers.AddRange(RangeMultipliers.Select(x => x.ApplyChoices(safeChoices)));
            copy.Modifiers.AddRange(Modifiers.Select(x => x.ApplyChoices(safeChoices)));
            copy.Multipliers.AddRange(Multipliers.Select(x => x.ApplyChoices(safeChoices)));

            copy.WeaponFamiliarity.AddRange(WeaponFamiliarity.Select(x => ExpandChoices(x, safeChoices)));
            copy.WeaponProficiencies.AddRange(WeaponProficiencies.Select(x => (AttackMatcher)x.ApplyChoices(safeChoices)));

            copy.ArmorProficiencies.AddRange(ArmorProficiencies);
            copy.ExoticArmorProficiencies.AddRange(ExoticArmorProficiencies.Select(x => ExpandChoices(x, safeChoices)));

            copy.ShieldProficiencies.AddRange(ShieldProficiencies);
            copy.ExoticShieldProficiencies.AddRange(ExoticShieldProficiencies.Select(x => ExpandChoices(x, safeChoices)));

            copy.Flags.AddRange(Flags.Select(x => ExpandChoices(x, safeChoices)));
            copy.Text.AddRange(Text.Select(x => x.ApplyChoices(safeChoices)));
            copy.associatedAction.AddRange(associatedAction);
            copy.Slots.AddRange(Slots.Select(x => x.ApplyChoices(safeChoices)));
            copy.Choices.AddRange(Choices);

            return copy;
        }

        /// <summary>
        /// Returns a copy of this <see cref="Effect"/> with all <c>${choice:...}</c> expressions expanded
        /// and runtime toggles/amounts bound to <paramref name="originScope"/>.
        /// </summary>
        public Effect ApplyBindings(ChoiceBindingIndex? bindings, ChoiceBindingScope? originScope = null) {
            ChoiceBindingIndex safeBindings = bindings ?? ChoiceBindingIndex.Empty;
            ChoiceBindingScope? effectiveOrigin = originScope ?? OriginScope;

            Effect copy = new Effect(Name) {
                Parameter = safeBindings.ExpandTemplate(Parameter, effectiveOrigin),
                Toggle = Toggle.ApplyBindings(safeBindings, effectiveOrigin),
                OriginScope = effectiveOrigin,
                Projection = Projection
            };

            copy.ExtraAttacks.AddRange(ExtraAttacks.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.AttackModifiers.AddRange(AttackModifiers.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.DamageModifiers.AddRange(DamageModifiers.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.ExtraDice.AddRange(ExtraDice.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.ThreatModifiers.AddRange(ThreatModifiers.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.RangeMultipliers.AddRange(RangeMultipliers.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.Modifiers.AddRange(Modifiers.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.Multipliers.AddRange(Multipliers.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));

            copy.WeaponFamiliarity.AddRange(WeaponFamiliarity.SelectMany(x => safeBindings.ExpandMultiValue(x, effectiveOrigin)));
            copy.WeaponProficiencies.AddRange(WeaponProficiencies.Select(x => (AttackMatcher)x.ApplyBindings(safeBindings, effectiveOrigin)));

            copy.ArmorProficiencies.AddRange(ArmorProficiencies);
            copy.ExoticArmorProficiencies.AddRange(ExoticArmorProficiencies.SelectMany(x => safeBindings.ExpandMultiValue(x, effectiveOrigin)));

            copy.ShieldProficiencies.AddRange(ShieldProficiencies);
            copy.ExoticShieldProficiencies.AddRange(ExoticShieldProficiencies.SelectMany(x => safeBindings.ExpandMultiValue(x, effectiveOrigin)));

            copy.Flags.AddRange(Flags.SelectMany(x => safeBindings.ExpandMultiValue(x, effectiveOrigin)));
            copy.Text.AddRange(Text.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.associatedAction.AddRange(associatedAction);
            copy.Slots.AddRange(Slots.Select(x => x.ApplyBindings(safeBindings, effectiveOrigin)));
            copy.Choices.AddRange(Choices);

            return copy;
        }

        public Effect AddSlot(SubsystemSlotGrant grant) {
            Slots.Add(grant);
            return this;
        }

        public Effect SetParameter(string parameter) {
            Parameter = parameter;
            return this;
        }

        public Effect AddAction(SheetAction action) {
            associatedAction.Add(action);
            return this;
        }

        public Effect AddAttackModifier(AttackMatcher affects, Modifier mod) {
            mod.Name = Name;
            AttackModifiers.Add(new Alterer<Modifier, Attack> {
                affects = affects,
                mod = mod
            });
            return this;
        }

        public Effect AddModifier(string affects, Modifier mod) {
            mod.Name = Name;
            Modifiers.Add(new Alterer<Modifier, Statistic> {
                affects = new StatisticMatcher(affects),
                mod = mod
            });
            return this;
        }

        public Effect AddFamiliarity(string weapon) {
            WeaponFamiliarity.Add(weapon);
            return this;
        }

        public Effect AddProficiency(AttackMatcher proficiency) {
            WeaponProficiencies.Add(proficiency);
            return this;
        }

        public Effect AddProficiency(Armor.WeightCategory proficiency) {
            ArmorProficiencies.Add(proficiency);
            return this;
        }

        public Effect AddShieldProficiency(bool tower) {
            ShieldProficiencies.Add(tower);
            return this;
        }

        public Effect AddExoticShieldProficiency(string shield) {
            ExoticShieldProficiencies.Add(shield);
            return this;
        }

        public Effect AddText(string category, string text) {
            Text.Add(new Text { Category = category, Description = text });
            return this;
        }

        private IEnumerable<AlterType> GetAlterers<AlterType, SubjectType> (
            EffectPool pool,
            Equipped items,
            SubjectType affecting,
            List<Alterer<AlterType, SubjectType>> alterers
        ) where AlterType : IJsonable {
            if (alterers.Count == 0) {
                return Enumerable.Empty<AlterType>();
            }
            // In order to prevent infinite recursion, we have to check whether we care about what this effect
            // does before checking whether it applies.
            List<Alterer<AlterType, SubjectType>>? matching = null;
            for (int i = 0; i < alterers.Count; i++) {
                var alt = alterers[i];
                if (alt.affects.Matches(affecting)) {
                    if (matching == null) matching = new List<Alterer<AlterType, SubjectType>>();
                    matching.Add(alt);
                }
            }
            if (matching == null) {
                return Enumerable.Empty<AlterType>();
            }

            if (!Toggle.On(pool, items)) {
                return Enumerable.Empty<AlterType>();
            }

            return matching
                .Where(x => x.Toggle.On(pool, items))
                .Select(x => x.mod);
        }

        public IEnumerable<ExtraAttack> GetExtraAttacks(EffectPool pool, Equipped items, Attack affecting) {
            return GetAlterers(pool, items, affecting, ExtraAttacks);
        }

        public IEnumerable<Modifier> GetAttackModifiers(EffectPool pool, Equipped items, Attack affecting) {
            return GetAlterers(pool, items, affecting, AttackModifiers);
        }

        public IEnumerable<Modifier> GetDamageModifiers(EffectPool pool, Equipped items, Attack affecting) {
            return GetAlterers(pool, items, affecting, DamageModifiers);
        }

        public IEnumerable<DiceGroup> GetExtraDice(EffectPool pool, Equipped items, Attack affecting) {
            return GetAlterers(pool, items, affecting, ExtraDice);
        }

        public IEnumerable<Modifier> GetThreatModifiers(EffectPool pool, Equipped items, Attack affecting) {
            return GetAlterers(pool, items, affecting, ThreatModifiers);
        }

        public IEnumerable<Multiplier> GetRangeMultipliers(EffectPool pool, Equipped items, Attack affecting) {
            return GetAlterers(pool, items, affecting, RangeMultipliers);
        }

        public IEnumerable<Modifier> GetModifiers(EffectPool pool, Equipped items, Statistic affecting) {
            return GetAlterers(pool, items, affecting, Modifiers);
        }

        public IEnumerable<Multiplier> GetMultipliers(EffectPool pool, Equipped items, Statistic affecting) {
            return GetAlterers(pool, items, affecting, Multipliers);
        }

        public bool Proficient(EffectPool pool, Equipped items, Attack attack) {
            return Toggle.On(pool, items)
                ? WeaponProficiencies.Any(x => x.Matches(attack))
                : false;
        }

        public bool ProficientWithArmor(EffectPool pool, Equipped items) {
            if (items.DonnedArmor == null) {
                return true; // if you're not wearing any armor, don't take nonproficiency penalties
            }
            if (items.DonnedArmor.Exotic) {
                if (!ExoticArmorProficiencies.Contains(items.DonnedArmor.Name)) {
                    return false;
                }
            } else {
                if (!ArmorProficiencies.Contains(items.DonnedArmor.Type)) {
                    return false;
                }
            }
            return Toggle.On(pool, items);
        }

        public bool ProficientWithShield(EffectPool pool, Equipped items) {
            if (items.OffHandShield == null) {
                return true;
            }
            if (items.OffHandShield.Exotic) {
                if (!ExoticShieldProficiencies.Contains(items.OffHandShield.Name)) {
                    return false;
                }
            } else if (items.OffHandShield.Tower) {
                if (!ShieldProficiencies.Contains(true)) {
                    return false;
                }
            } else {
                if (!ShieldProficiencies.Any()) {
                    return false;
                }
            }
            return Toggle.On(pool, items);
        }

        public bool HasArmorProficiency(EffectPool pool, Equipped items, Armor.WeightCategory category) {
            return ArmorProficiencies.Contains(category) && Toggle.On(pool, items);
        }

        public bool HasExoticArmorProficiency(EffectPool pool, Equipped items, string armorName) {
            return ExoticArmorProficiencies.Any(n => string.Equals(n, armorName, StringComparison.OrdinalIgnoreCase))
                && Toggle.On(pool, items);
        }

        public bool HasShieldProficiency(EffectPool pool, Equipped items, bool tower) {
            bool matches = tower ? ShieldProficiencies.Contains(true) : ShieldProficiencies.Any();
            return matches && Toggle.On(pool, items);
        }

        public bool HasExoticShieldProficiency(EffectPool pool, Equipped items, string shieldName) {
            return ExoticShieldProficiencies.Any(n => string.Equals(n, shieldName, StringComparison.OrdinalIgnoreCase))
                && Toggle.On(pool, items);
        }

        public bool HasFlag(string flag) {
            return Flags.Contains(flag);
        }
    }
}
