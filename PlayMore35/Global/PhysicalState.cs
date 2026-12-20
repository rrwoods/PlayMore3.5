using System;
using System.Collections.Generic;
using PlayMore35.CharacterChoices;
using PlayMore35.Subsystems;

namespace PlayMore35.Global {
    /// <summary>
    /// Holds everything derived directly from player choices with zero derived statistics,
    /// EffectPools, or hydrated weight/modifier caches.
    /// </summary>
    internal sealed class PhysicalState {
        public Character Character { get; }
        public Dictionary<ProgressionSlotKey, FeatAssignment> RememberedFeats { get; }
        public Dictionary<ProgressionSlotKey, Dictionary<string, ClassFeatureAssignment>> RememberedClassFeatureChoices { get; }
        public Dictionary<string, SubsystemState> SubsystemStates => Character.Subsystems;
        public Timeline Timeline => Character.Timeline;

        public PhysicalState(Character character) {
            Character = character ?? throw new ArgumentNullException(nameof(character));
            RememberedFeats = new Dictionary<ProgressionSlotKey, FeatAssignment>();
            RememberedClassFeatureChoices = new Dictionary<ProgressionSlotKey, Dictionary<string, ClassFeatureAssignment>>();
        }
    }
}
