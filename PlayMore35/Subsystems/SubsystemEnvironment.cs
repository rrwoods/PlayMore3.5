using System;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Subsystems {
    /// <summary>
    /// Immutable read-only inputs passed to stateless <see cref="SubsystemEngine"/> operations.
    /// </summary>
    public readonly struct SubsystemEnvironment {
        public static readonly SubsystemEnvironment Empty = default;

        public EffectPool? Effects { get; }
        public Equipped? EquippedItems { get; }
        public Character? Character { get; }
        public IRulesCatalog? Catalog { get; }
        public Func<ProgressionSlotKey?, int>? GrantMinimumPrerequisiteResolver { get; }
        public ICharacterSession? Session { get; }

        public SubsystemEnvironment(
            EffectPool? effects = null,
            Equipped? equippedItems = null,
            Character? character = null,
            IRulesCatalog? catalog = null,
            Func<ProgressionSlotKey?, int>? grantMinimumPrerequisiteResolver = null,
            ICharacterSession? session = null) {
            Effects = effects;
            EquippedItems = equippedItems;
            Character = character;
            Catalog = catalog;
            GrantMinimumPrerequisiteResolver = grantMinimumPrerequisiteResolver;
            Session = session;
        }

        public StatView GetStatistic(string name) {
            if (string.IsNullOrEmpty(name) || Effects == null) {
                return new StatView(name ?? "", 0);
            }
            return Effects.GetStatistic(name, EquippedItems);
        }

        public int GetStatValue(string name, int defaultValue = 0) {
            if (string.IsNullOrEmpty(name) || Effects == null) {
                return defaultValue;
            }
            return Effects.GetStatValue(name, EquippedItems, defaultValue);
        }

        public int GetGrantMinimumPrerequisite(ProgressionSlotKey? grantSlot) {
            if (GrantMinimumPrerequisiteResolver != null) {
                return GrantMinimumPrerequisiteResolver(grantSlot);
            }
            if (grantSlot == null || Character == null || Catalog == null) {
                return 0;
            }
            var assignment = Character.feats.FirstOrDefault(fa => fa.Slot.Equals(grantSlot));
            if (assignment == null || string.IsNullOrWhiteSpace(assignment.Feat)) {
                return 0;
            }
            var featDef = Catalog.GetFeat(assignment.Feat);
            if (featDef?.Choices == null || featDef.Choices.Count == 0) {
                return 0;
            }
            return featDef.Choices.Where(c => c != null).Select(c => c.MinimumPrerequisiteCount).DefaultIfEmpty(0).Max();
        }
    }
}
