using System;
using System.Collections.Generic;
using System.Linq;

using PlayMore35.Effects;
using static PlayMore35.Effects.Constants;
using static PlayMore35.Effects.StackingRules;

namespace PlayMore35.Items {
    public class Attack {
        public readonly string WeaponName;
        public readonly List<string> WeaponTags;
        public readonly int WeaponSizeCategory;
        public Weapon.Proficiency Proficiency { get; private set; }
        public Weapon.Effort Effort { get; private set; }
        public Weapon.Hand Hand { get; private set; }
        public Weapon.Range Range { get; private set; }
        public (int bonus, List<string> explanation) AttackBonus; // XXX : {get private set} is missing because i modify the bonus directly.
        public DiceGroup? BaseDamage { get; private set; }
        public IReadOnlyList<DiceGroup> BonusDice { get; private set; } = new List<DiceGroup>();
        public IReadOnlyList<DiceGroup> CriticalBonusDice { get; private set; } = new List<DiceGroup>();
        public int CriticalMultiplier { get; private set; } = 2;
        public List<string> DamageExplanation { get; private set; } = new List<string>();
        public List<string> CriticalDamageExplanation { get; private set; } = new List<string>();

        public DiceGroup TotalDamage {
            get {
                DiceGroup total = new DiceGroup(WeaponName + " damage");
                if (BaseDamage != null) {
                    total.AddDice(BaseDamage);
                }
                if (BonusDice != null) {
                    foreach (var die in BonusDice) {
                        total.AddDice(die);
                    }
                }
                return total;
            }
        }

        public DiceGroup CriticalBaseDamage {
            get {
                DiceGroup critBase = new DiceGroup(WeaponName + " critical base damage");
                if (BaseDamage != null) {
                    critBase.AddDice(BaseDamage);
                }
                critBase.Multiply(CriticalMultiplier);
                return critBase;
            }
        }

        public DiceGroup CriticalTotalDamage {
            get {
                DiceGroup critTotal = new DiceGroup(WeaponName + " critical total damage");
                critTotal.AddDice(CriticalBaseDamage);
                if (CriticalBonusDice != null) {
                    foreach (var die in CriticalBonusDice) {
                        critTotal.AddDice(die);
                    }
                }
                return critTotal;
            }
        }

        public (DiceGroup dice, List<string> explanation) Damage => (TotalDamage, DamageExplanation);
        public (DiceGroup dice, List<string> explanation) CriticalDamage => (CriticalTotalDamage, CriticalDamageExplanation);
        public int ThreatRange { get; private set; }
        public int RangeIncrement { get; private set; }
        public int StrengthRating { get; private set; } = -1; // only relevant for ranged weapons (composite bows); -1 = noncomposite

        public Attack WithIterativePenalty(int penalty, string? explanation = null) {
            var copy = (Attack)this.MemberwiseClone();
            var expl = new List<string>(this.AttackBonus.explanation);
            if (explanation is string explText && explText.Length > 0) {
                expl.Add(explText);
            } else if (penalty != 0) {
                expl.Add($"{penalty.ToString("+#;–#;0")} iterative attack");
            }
            copy.AttackBonus = (this.AttackBonus.bonus + penalty, expl);
            return copy;
        }

        // keys are the Medium damage dice
        // values are lists of damage dice ordered from Fine to Colossal
        private static readonly Dictionary<(int, int), List<(int, int)>> damageSteps =
            new Dictionary<(int, int), List<(int, int)>> {
                // the first row is for zero-damage weapons, like the net.
                [(0, 1)] = new List<(int, int)> { (0, 1), (0, 1), (0, 1), (0, 1), (0, 1), (0, 1), (0, 1), (0, 1), (0, 1) },
                [(1, 2)] = new List<(int, int)> { (0, 1), (0, 1), (0, 1), (1, 1), (1, 2), (1, 3), (1, 4), (1, 6), (1, 8) },
                [(1, 3)] = new List<(int, int)> { (0, 1), (0, 1), (1, 1), (1, 2), (1, 3), (1, 4), (1, 6), (1, 8), (2, 6) },
                [(1, 4)] = new List<(int, int)> { (0, 1), (1, 1), (1, 2), (1, 3), (1, 4), (1, 6), (1, 8), (2, 6), (3, 6) },
                [(1, 6)] = new List<(int, int)> { (1, 1), (1, 2), (1, 3), (1, 4), (1, 6), (1, 8), (2, 6), (3, 6), (4, 6) },
                [(2, 4)] = new List<(int, int)> { (1, 2), (1, 3), (1, 4), (1, 6), (2, 4), (2, 6), (3, 6), (4, 6), (6, 6) },
                [(1, 8)] = new List<(int, int)> { (1, 2), (1, 3), (1, 4), (1, 6), (1, 8), (2, 6), (3, 6), (4, 6), (6, 6) },
                [(1, 10)] = new List<(int, int)> { (1, 3), (1, 4), (1, 6), (1, 8), (1, 10), (2, 8), (3, 8), (4, 8), (6, 8) },
                [(1, 12)] = new List<(int, int)> { (1, 4), (1, 6), (1, 8), (1, 10), (1, 12), (3, 6), (4, 6), (6, 6), (8, 6) },
                [(2, 6)] = new List<(int, int)> { (1, 4), (1, 6), (1, 8), (1, 10), (2, 6), (3, 6), (4, 6), (6, 6), (8, 6) },
            };

        public Attack(
            string weaponName,
            (int bonus, List<string>? explanation) attackBonus,
            DiceGroup? baseDamage = null,
            IEnumerable<DiceGroup>? bonusDice = null,
            IEnumerable<DiceGroup>? criticalBonusDice = null,
            int criticalMultiplier = 2,
            int threatRange = 20,
            int rangeIncrement = 0,
            IEnumerable<string>? damageExplanation = null,
            IEnumerable<string>? criticalDamageExplanation = null,
            IEnumerable<string>? weaponTags = null,
            int weaponSizeCategory = 0,
            Weapon.Proficiency proficiency = Weapon.Proficiency.MARTIAL,
            Weapon.Effort effort = Weapon.Effort.LIGHT,
            Weapon.Hand hand = Weapon.Hand.ONE_HANDED,
            Weapon.Range range = Weapon.Range.MELEE,
            int strengthRating = -1) {
            WeaponName = weaponName ?? "";
            WeaponTags = weaponTags != null ? new List<string>(weaponTags) : new List<string>();
            WeaponSizeCategory = weaponSizeCategory;
            Proficiency = proficiency;
            Effort = effort;
            Hand = hand;
            Range = range;
            AttackBonus = (attackBonus.bonus, attackBonus.explanation != null ? new List<string>(attackBonus.explanation) : new List<string> { $"+{attackBonus.bonus} attack" });
            BaseDamage = baseDamage;
            var bDice = (bonusDice ?? Enumerable.Empty<DiceGroup>()).ToList();
            BonusDice = bDice.AsReadOnly();
            var cbDice = criticalBonusDice != null ? criticalBonusDice.ToList() : new List<DiceGroup>(bDice);
            CriticalBonusDice = cbDice.AsReadOnly();
            CriticalMultiplier = criticalMultiplier;
            ThreatRange = threatRange;
            RangeIncrement = rangeIncrement;
            StrengthRating = strengthRating;
            DamageExplanation = damageExplanation != null
                ? new List<string>(damageExplanation)
                : new List<string> { baseDamage?.ToString() ?? "" };
            CriticalDamageExplanation = criticalDamageExplanation != null
                ? new List<string>(criticalDamageExplanation)
                : new List<string> { $"{baseDamage?.ToString()} ×{criticalMultiplier}" };
        }

        public Attack(
            string weaponName,
            int attackBonus,
            DiceGroup? baseDamage = null,
            IEnumerable<DiceGroup>? bonusDice = null,
            IEnumerable<DiceGroup>? criticalBonusDice = null,
            int criticalMultiplier = 2,
            int threatRange = 20,
            int rangeIncrement = 0,
            IEnumerable<string>? damageExplanation = null,
            IEnumerable<string>? criticalDamageExplanation = null,
            IEnumerable<string>? weaponTags = null,
            int weaponSizeCategory = 0,
            Weapon.Proficiency proficiency = Weapon.Proficiency.MARTIAL,
            Weapon.Effort effort = Weapon.Effort.LIGHT,
            Weapon.Hand hand = Weapon.Hand.ONE_HANDED,
            Weapon.Range range = Weapon.Range.MELEE,
            int strengthRating = -1)
            : this(
                weaponName,
                (attackBonus, new List<string> { $"+{attackBonus} base attack" }),
                baseDamage,
                bonusDice,
                criticalBonusDice,
                criticalMultiplier,
                threatRange,
                rangeIncrement,
                damageExplanation,
                criticalDamageExplanation,
                weaponTags,
                weaponSizeCategory,
                proficiency,
                effort,
                hand,
                range,
                strengthRating) {
        }

        private static bool IsTwoHanded(Weapon.Hand hand) =>
            hand == Weapon.Hand.TWO_HANDED || hand == Weapon.Hand.TWO_HANDED_TWF;

        private static Weapon.Effort DetermineEffort(Weapon.Hand hand, Weapon weapon, int sizeDiscrepancy) {
            Weapon.Effort adjusted = weapon.EffortCategory + sizeDiscrepancy;
            return (IsTwoHanded(hand) && adjusted >= Weapon.Effort.ONE_HANDED)
                ? Weapon.Effort.TWO_HANDED
                : adjusted;
        }

        private static Weapon.Proficiency DetermineProficiency(Weapon.Hand hand, AttackMode atk, bool familiar) {
            if (familiar) {
                return Weapon.Proficiency.MARTIAL;
            }
            if (atk.ProficencyCategory == Weapon.Proficiency.ONE_HANDED_EXOTIC) {
                return IsTwoHanded(hand) ? Weapon.Proficiency.MARTIAL : Weapon.Proficiency.EXOTIC;
            }
            return atk.ProficencyCategory;
        }

        private Attack(Weapon weapon, int wpnSizeCategory, int sizeDiscrepancy, AttackMode atk, Weapon.Hand hand, bool familiar)
            : this(
                weapon.Name,
                0,
                null,
                threatRange: atk.ThreatRange,
                weaponTags: weapon.Tags,
                weaponSizeCategory: wpnSizeCategory,
                proficiency: DetermineProficiency(hand, atk, familiar),
                effort: DetermineEffort(hand, weapon, sizeDiscrepancy),
                hand: hand) {
        }

        private Attack(AttackMode spikes, int wpnSizeCategory, Weapon.Hand hand, bool familiar)
            : this(
                "armor spikes",
                0,
                null,
                threatRange: spikes.ThreatRange,
                weaponSizeCategory: wpnSizeCategory,
                proficiency: familiar ? Weapon.Proficiency.MARTIAL : spikes.ProficencyCategory,
                effort: Weapon.Effort.LIGHT,
                hand: hand,
                range: Weapon.Range.MELEE,
                rangeIncrement: 0) {
        }

        private Attack(AttackMode shieldBash, Weapon.Effort bashEffort, int wpnSizeCategory, int sizeDiscrepancy, Weapon.Hand hand, bool familiar)
            : this(
                "shield bash",
                0,
                null,
                threatRange: shieldBash.ThreatRange,
                weaponSizeCategory: wpnSizeCategory,
                proficiency: familiar ? Weapon.Proficiency.MARTIAL : shieldBash.ProficencyCategory,
                effort: bashEffort + sizeDiscrepancy,
                hand: hand,
                range: Weapon.Range.MELEE,
                rangeIncrement: 0) {
        }

        public static (int qty, int size) ScaleDamageDie(int sizeCategory, (int qty, int size) damageDieMedium) {
            if (!damageSteps.TryGetValue(damageDieMedium, out var steps)) {
                return damageDieMedium;
            }
            int idx = Math.Max(0, Math.Min(steps.Count - 1, sizeCategory + 4));
            return steps[idx];
        }

        private DiceGroup BaseDamageDice(int sizeCategory, (int, int) damageDieMedium) {
            DiceGroup dice = new DiceGroup(ScaleDamageDie(sizeCategory, damageDieMedium)) {
                Name = "Base damage"
            };
            return dice;
        }

        private void ComputeAttackBonusAndDamage(
            EffectPool rules,
            Equipped items,
            (int qty, int type) damageDieMedium,
            int sizeCategory,
            int criticalMultiplier,
            List<WeaponProperty> properties,
            int sizeDiscrepancy,
            int twfPenalty
        ) {
            IEnumerable<Modifier> atkModsFromProps = properties
                .Select(x => x.AttackModifier)
                .OfType<Modifier>();
            IEnumerable<Modifier> attackModifiers = rules.GetAttackModifiers(items, this)
                .Concat(atkModsFromProps);

            AttackBonus = StackModifiers(attackModifiers, rules, items);
            if (!rules.Proficient(items, this)) {
                AttackBonus.bonus -= 4;
                AttackBonus.explanation.Add("–4 not proficient");
            }

            // XXX : This is crappy but composite bows are crappy.  Oh well.
            int compositeStrToDamage = 0;
            if (Range == Weapon.Range.BOW && StrengthRating >= 0) {
                int strModifier = rules.GetStat(STR_MODIFIER).GetValue(rules, items).value;
                if (strModifier >= StrengthRating) {
                    compositeStrToDamage = StrengthRating;
                } else {
                    AttackBonus.bonus -= 2;
                    AttackBonus.explanation.Add($"–2 insufficient STR for +{StrengthRating} composite bow");
                    compositeStrToDamage = Math.Max(strModifier, 0); // penalty would already be applied by game rules.
                }
            }
            if (sizeDiscrepancy != 0) {
                int attackPenalty = -2 * Math.Abs(sizeDiscrepancy);
                AttackBonus.bonus += attackPenalty;
                AttackBonus.explanation.Add($"{attackPenalty.ToString("+#;–#;–0")} inappropriately-sized weapon");
            }

            if (twfPenalty != 0) {
                AttackBonus.bonus += twfPenalty;
                AttackBonus.explanation.Add($"{twfPenalty.ToString("+#;–#;0")} two-weapon fighting penalty");
            }

            DiceGroup baseDamage = BaseDamageDice(sizeCategory, damageDieMedium);
            string baseExpl = baseDamage.ToString() + " " + baseDamage.Name;
            List<string> explanation = new List<string>() {
                baseExpl
            };

            IEnumerable<Modifier> dmgModsFromProps = properties
                .Select(x => x.DamageModifier)
                .OfType<Modifier>();
            IEnumerable<Modifier> damageModifiers = rules.GetDamageModifiers(items, this)
                .Concat(dmgModsFromProps);

            (int mod, List<string> modExpl) = StackModifiers(damageModifiers, rules, items);
            baseDamage.AddDice(mod + compositeStrToDamage, 1);
            explanation.AddRange(modExpl);
            if (compositeStrToDamage > 0) {
                explanation.Add($"+{compositeStrToDamage} STR to composite bow damage");
            }

            BaseDamage = baseDamage;
            CriticalMultiplier = criticalMultiplier;

            List<string> critExplanation = new List<string>();
            critExplanation.AddRange(explanation);
            critExplanation.Add($"Critical hit ×{criticalMultiplier}");

            List<DiceGroup> bonusDiceList = new List<DiceGroup>();
            List<DiceGroup> critBonusDiceList = new List<DiceGroup>();

            IEnumerable<DiceGroup> extraDiceFromProps = properties
                .Where(x => x.ExtraDamage.qty != 0)
                .Select(x => new DiceGroup(x.Name).AddDice(x.ExtraDamage.qty, x.ExtraDamage.size));
            IEnumerable<DiceGroup> extraDice = rules.GetExtraDice(items, this)
                .Concat(extraDiceFromProps);
            foreach (DiceGroup extra in extraDice) {
                bonusDiceList.Add(extra);
                critBonusDiceList.Add(extra);
                explanation.Add(extra.ToString() + " " + extra.Name);
                critExplanation.Add(extra.ToString() + " " + extra.Name);
            }

            BonusDice = bonusDiceList.AsReadOnly();
            CriticalBonusDice = critBonusDiceList.AsReadOnly();
            DamageExplanation = explanation;
            CriticalDamageExplanation = critExplanation;

            IEnumerable<Modifier> threatModsFromProps = properties
                .Select(x => x.ThreatModifier)
                .OfType<Modifier>();
            IEnumerable<Modifier> threatModifiers = rules.GetThreatModifiers(items, this)
                .Concat(threatModsFromProps);
            (int threatIncrease, List<string> _) = StackModifiers(threatModifiers, rules, items);
            if (threatIncrease > 0) {
                int threatMultiplier = threatIncrease + 1;
                int threatCount = 21 - ThreatRange;
                int newThreatCount = threatCount * threatMultiplier;
                ThreatRange = 21 - newThreatCount;
            }

            IEnumerable<Multiplier> rangeMultipliers = rules.GetRangeMultipliers(items, this);
            if (rangeMultipliers.Any()) {
                decimal rangeIncrement = RangeIncrement;
                foreach (Multiplier m in rangeMultipliers) {
                    rangeIncrement *= m.Factor;
                }
                RangeIncrement = (int)(Math.Floor(rangeIncrement / 5) * 5);
            }
        }

        public static Attack? Melee(
            EffectPool rules,
            Equipped items,
            Weapon weapon,
            Weapon.Hand hand,
            int wpnSizeCategory,
            int sizeDiscrepancy,
            int twfPenalty = 0,
            bool firstHead = true,
            Weapon.Effort? effort = null // override the weapon's effort when using a double weapon to twf
        ) {
            var melee = firstHead ? weapon.Melee : weapon.SecondHead;
            if (melee == null) {
                return null;
            }

            (AttackMode atk, bool reach) = ((AttackMode, bool))melee;
            Attack attack = new Attack(weapon, wpnSizeCategory, sizeDiscrepancy, atk, hand, rules.Familiar(items, weapon.Name)) {
                Range = reach ? Weapon.Range.REACH_MELEE : Weapon.Range.MELEE,
                RangeIncrement = 0,
            };
            attack.Effort = (effort + sizeDiscrepancy) ?? attack.Effort;
            attack.ComputeAttackBonusAndDamage(
                rules,
                items,
                atk.DamageDieMedium,
                attack.WeaponSizeCategory,
                atk.CriticalMultiplier,
                atk.Properties,
                sizeDiscrepancy,
                twfPenalty
            );
            return attack;
        }

        public static Attack? Projectile(
            EffectPool rules,
            Equipped items,
            Weapon weapon,
            Weapon.Hand hand,
            int wpnSizeCategory,
            int sizeDiscrepancy,
            int twfPenalty = 0
        ) {
            if (weapon.Projectile == null) {
                return null;
            }

            (AttackMode atk, bool bow, int strengthRating) = ((AttackMode, bool, int))weapon.Projectile;
            Attack attack = new Attack(weapon, wpnSizeCategory, sizeDiscrepancy, atk, hand, rules.Familiar(items, weapon.Name)) {
                Range = bow ? Weapon.Range.BOW : Weapon.Range.OTHER_PROJECTILE,
                RangeIncrement = atk.RangeIncrement,
                StrengthRating = strengthRating
            };
            attack.ComputeAttackBonusAndDamage(
                rules,
                items,
                atk.DamageDieMedium,
                attack.WeaponSizeCategory,
                atk.CriticalMultiplier,
                atk.Properties,
                sizeDiscrepancy,
                twfPenalty
            );
            return attack;
        }

        public static Attack? Thrown(
            EffectPool rules,
            Equipped items,
            Weapon weapon,
            Weapon.Hand hand,
            int wpnSizeCategory,
            int sizeDiscrepancy,
            int twfPenalty = 0
        ) {
            if (!weapon.CanBeThrown()) {
                return null;
            }

            AttackMode atk;
            if (weapon.Thrown != null) {
                atk = weapon.Thrown;
            } else if (weapon.Melee != null) {
                atk = (((AttackMode atk, bool reach))weapon.Melee).atk;
            } else {
                return null; // not dealing with throwing the second head of a double weapon.  for now.
            }

            Attack attack = new Attack(weapon, wpnSizeCategory, sizeDiscrepancy, atk, hand, rules.Familiar(items, weapon.Name)) {
                Range = Weapon.Range.THROWN,
                RangeIncrement = atk.RangeIncrement
            };
            attack.ComputeAttackBonusAndDamage(
                rules,
                items,
                atk.DamageDieMedium,
                attack.WeaponSizeCategory,
                atk.CriticalMultiplier,
                atk.Properties,
                sizeDiscrepancy,
                twfPenalty
            );
            return attack;
        }

        public static Attack? ArmorSpikes(
            EffectPool rules,
            Equipped items,
            Weapon.Hand hand,
            int armSizeCategory,
            int twfPenalty = 0
        ) {
            AttackMode? armorSpikes = items.DonnedArmor?.ArmorSpikes;
            if (armorSpikes == null) {
                return null;
            }
            Attack spikes = new Attack(armorSpikes, armSizeCategory, hand, false);
            spikes.ComputeAttackBonusAndDamage(
                rules,
                items,
                armorSpikes.DamageDieMedium,
                armSizeCategory,
                armorSpikes.CriticalMultiplier,
                armorSpikes.Properties,
                0,
                twfPenalty
            );
            return spikes;
        }

        public static Attack? ShieldBash(
            EffectPool rules,
            Equipped items,
            Weapon.Hand hand,
            int shSizeCategory,
            int sizeDiscrepancy,
            int twfPenalty = 0
        ) {
            Shield? shield = items.OffHandShield;
            if (shield?.ShieldBash == null || shield.ShieldBashEffort == null) {
                return null;
            }
            Attack shieldBash = new Attack(shield.ShieldBash, shield.ShieldBashEffort.Value, shSizeCategory, sizeDiscrepancy, hand, false);
            shieldBash.ComputeAttackBonusAndDamage(
                rules,
                items,
                shield.ShieldBash.DamageDieMedium,
                shield.SizeCategory + (shield.Spiked ? 1 : 0),
                shield.ShieldBash.CriticalMultiplier,
                shield.ShieldBash.Properties,
                sizeDiscrepancy,
                twfPenalty
            );
            return shieldBash;
        }
    }
}
