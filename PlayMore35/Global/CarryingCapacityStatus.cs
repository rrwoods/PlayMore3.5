namespace PlayMore35.Global {
    /// <summary>
    /// Weight-based carrying load tiers comparing Total Load against Carrying Capacity thresholds.
    /// </summary>
    public enum LoadCategory {
        Light,
        Medium,
        Heavy,
        Overloaded
    }

    /// <summary>
    /// Snapshot of a character's carrying capacity thresholds, current weight load, and encumbrance state.
    /// </summary>
    public class CarryingCapacityStatus {
        public decimal TotalLoad { get; }
        public decimal EquippedWeight { get; }
        public int LightLoad { get; }
        public int MediumLoad { get; }
        public int HeavyLoad { get; }
        public LoadCategory Category { get; }
        public bool IsEncumberedByArmor { get; }

        public CarryingCapacityStatus(
            decimal totalLoad,
            decimal equippedWeight,
            int lightLoad,
            int mediumLoad,
            int heavyLoad,
            LoadCategory category,
            bool isEncumberedByArmor) {
            TotalLoad = totalLoad;
            EquippedWeight = equippedWeight;
            LightLoad = lightLoad;
            MediumLoad = mediumLoad;
            HeavyLoad = heavyLoad;
            Category = category;
            IsEncumberedByArmor = isEncumberedByArmor;
        }
    }
}
