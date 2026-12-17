namespace PlayMore35.Items {
    public enum EquipmentSlot {
        PrimaryHand,
        OffHand,
        Armor,
        Shield,
        Head,
        Face,
        Neck,
        Torso,
        Body,
        Waist,
        Shoulders,
        Arms,
        Hands,
        Ring1,
        Ring2,
        Feet,
        Slotless
    }

    internal static class EquipmentSlotExtensions {
        public static Equipped.Slot? ToEquippedSlot(this EquipmentSlot slot) {
            switch (slot) {
                case EquipmentSlot.Head: return Equipped.Slot.HEAD;
                case EquipmentSlot.Face: return Equipped.Slot.FACE;
                case EquipmentSlot.Neck: return Equipped.Slot.NECK;
                case EquipmentSlot.Torso: return Equipped.Slot.TORSO;
                case EquipmentSlot.Body: return Equipped.Slot.BODY;
                case EquipmentSlot.Waist: return Equipped.Slot.WAIST;
                case EquipmentSlot.Shoulders: return Equipped.Slot.SHOULDERS;
                case EquipmentSlot.Arms: return Equipped.Slot.ARMS;
                case EquipmentSlot.Hands: return Equipped.Slot.HANDS;
                case EquipmentSlot.Ring1: return Equipped.Slot.RING1;
                case EquipmentSlot.Ring2: return Equipped.Slot.RING2;
                case EquipmentSlot.Feet: return Equipped.Slot.FEET;
                case EquipmentSlot.Slotless: return Equipped.Slot.SLOTLESS;
                default: return null;
            }
        }

        public static EquipmentSlot FromEquippedSlot(Equipped.Slot slot) {
            switch (slot) {
                case Equipped.Slot.HEAD: return EquipmentSlot.Head;
                case Equipped.Slot.FACE: return EquipmentSlot.Face;
                case Equipped.Slot.NECK: return EquipmentSlot.Neck;
                case Equipped.Slot.TORSO: return EquipmentSlot.Torso;
                case Equipped.Slot.BODY: return EquipmentSlot.Body;
                case Equipped.Slot.WAIST: return EquipmentSlot.Waist;
                case Equipped.Slot.SHOULDERS: return EquipmentSlot.Shoulders;
                case Equipped.Slot.ARMS: return EquipmentSlot.Arms;
                case Equipped.Slot.HANDS: return EquipmentSlot.Hands;
                case Equipped.Slot.RING1: return EquipmentSlot.Ring1;
                case Equipped.Slot.RING2: return EquipmentSlot.Ring2;
                case Equipped.Slot.FEET: return EquipmentSlot.Feet;
                case Equipped.Slot.SLOTLESS: return EquipmentSlot.Slotless;
                default: return EquipmentSlot.Slotless;
            }
        }
    }
}
