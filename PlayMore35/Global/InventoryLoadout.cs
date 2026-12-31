using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Global {
    /// <summary>
    /// Stateless helper encapsulating uniform inventory and equipment mutations on PhysicalState (Character).
    /// </summary>
    internal sealed class InventoryLoadout {
        public bool AddItem(
            Character character,
            IRulesCatalog catalog,
            string to,
            object item,
            int quantity,
            int sizeCategory) {
            if (string.IsNullOrEmpty(to) || item == null || quantity <= 0 || !character.inventory.ContainsKey(to)) {
                return false;
            }

            InventoryLocation location = character.inventory[to];

            if (item is WeaponChoice weapon) {
                for (int i = 0; i < quantity; i++) {
                    location.weapons.Add(i == 0 ? weapon : weapon.Clone());
                }
                return true;
            }

            if (item is ArmorChoice armor) {
                List<ArmorChoice> targetList = armor.IsShield ? location.shields : location.armor;
                for (int i = 0; i < quantity; i++) {
                    targetList.Add(i == 0 ? armor : armor.Clone());
                }
                return true;
            }

            if (item is string itemName) {
                if (string.IsNullOrEmpty(itemName)) {
                    return false;
                }

                if (catalog.TryGetWeapon(itemName, out _)) {
                    for (int i = 0; i < quantity; i++) {
                        location.weapons.Add(new WeaponChoice {
                            Name = itemName,
                            SizeCategory = sizeCategory,
                            MeleeProperties = new List<string>()
                        });
                    }
                    return true;
                }

                if (catalog.TryGetArmor(itemName, out _)) {
                    for (int i = 0; i < quantity; i++) {
                        location.armor.Add(new ArmorChoice {
                            Name = itemName,
                            SizeCategory = sizeCategory,
                            ArmorProperties = new List<string>()
                        });
                    }
                    return true;
                }

                if (catalog.TryGetShield(itemName, out _)) {
                    for (int i = 0; i < quantity; i++) {
                        location.shields.Add(new ArmorChoice {
                            Name = itemName,
                            SizeCategory = sizeCategory,
                            ArmorProperties = new List<string>(),
                            IsShield = true
                        });
                    }
                    return true;
                }

                IncrementItemCount(location.items, itemName, quantity);
                return true;
            }

            return false;
        }

        public int RemoveItem(Character character, string from, object item, int quantity) {
            if (string.IsNullOrEmpty(from) || item == null || quantity <= 0 || !character.inventory.ContainsKey(from)) {
                return 0;
            }

            InventoryLocation location = character.inventory[from];

            if (item is WeaponChoice weapon) {
                return location.weapons.Remove(weapon) ? 1 : 0;
            }

            if (item is ArmorChoice armor) {
                bool removed = armor.IsShield
                    ? location.shields.Remove(armor)
                    : location.armor.Remove(armor);
                return removed ? 1 : 0;
            }

            if (item is string itemName) {
                if (location.items.TryGetValue(itemName, out int available) && available > 0) {
                    int actual = Math.Min(quantity, available);
                    if (actual >= available) {
                        location.items.Remove(itemName);
                    } else {
                        location.items[itemName] = available - actual;
                    }
                    return actual;
                }

                int removedWeapons = RemoveMatchingByName(location.weapons, w => w.Name == itemName, quantity);
                if (removedWeapons > 0) return removedWeapons;

                int removedArmor = RemoveMatchingByName(location.armor, a => a.Name == itemName, quantity);
                if (removedArmor > 0) return removedArmor;

                int removedShields = RemoveMatchingByName(location.shields, s => s.Name == itemName, quantity);
                if (removedShields > 0) return removedShields;
            }

            return 0;
        }

        public bool MoveItem(Character character, string from, string to, object item, int quantity) {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to || item == null || quantity <= 0) {
                return false;
            }
            if (!character.inventory.ContainsKey(from) || !character.inventory.ContainsKey(to)) {
                return false;
            }

            InventoryLocation source = character.inventory[from];
            InventoryLocation target = character.inventory[to];

            if (item is WeaponChoice weapon) {
                if (!source.weapons.Remove(weapon)) return false;
                target.weapons.Add(weapon);
                return true;
            }

            if (item is ArmorChoice armor) {
                if (armor.IsShield) {
                    if (!source.shields.Remove(armor)) return false;
                    target.shields.Add(armor);
                    return true;
                }
                if (!source.armor.Remove(armor)) return false;
                target.armor.Add(armor);
                return true;
            }

            if (item is string itemName) {
                if (source.items.TryGetValue(itemName, out int available) && available > 0) {
                    int actual = Math.Min(quantity, available);
                    if (actual >= available) {
                        source.items.Remove(itemName);
                    } else {
                        source.items[itemName] = available - actual;
                    }
                    IncrementItemCount(target.items, itemName, actual);
                    return true;
                }

                if (MoveMatchingByName(source.weapons, target.weapons, w => w.Name == itemName, quantity)) {
                    return true;
                }
                if (MoveMatchingByName(source.armor, target.armor, a => a.Name == itemName, quantity)) {
                    return true;
                }
                if (MoveMatchingByName(source.shields, target.shields, s => s.Name == itemName, quantity)) {
                    return true;
                }
            }

            return false;
        }

        public bool Equip(Character character, IRulesCatalog catalog, string from, EquipmentSlot? slot, object item) {
            if (string.IsNullOrEmpty(from) || item == null || !character.inventory.ContainsKey(from)) {
                return false;
            }

            InventoryLocation location = character.inventory[from];

            if (item is WeaponChoice weapon) {
                EquipmentSlot targetSlot = slot ?? EquipmentSlot.PrimaryHand;
                if (targetSlot != EquipmentSlot.PrimaryHand && targetSlot != EquipmentSlot.OffHand) {
                    return false;
                }
                if (!location.weapons.Contains(weapon)) {
                    return false;
                }
                return EquipWeaponChoice(character, catalog, location, targetSlot == EquipmentSlot.PrimaryHand, weapon);
            }

            if (item is ArmorChoice armorChoice) {
                if (armorChoice.IsShield) {
                    EquipmentSlot targetSlot = slot ?? EquipmentSlot.Shield;
                    if (targetSlot != EquipmentSlot.Shield || !location.shields.Contains(armorChoice)) {
                        return false;
                    }
                    return EquipShieldChoice(character, catalog, location, armorChoice);
                } else {
                    EquipmentSlot targetSlot = slot ?? EquipmentSlot.Armor;
                    if (targetSlot != EquipmentSlot.Armor || !location.armor.Contains(armorChoice)) {
                        return false;
                    }
                    return EquipArmorChoice(character, location, armorChoice);
                }
            }

            if (item is string itemName) {
                if (string.IsNullOrEmpty(itemName)) {
                    return false;
                }

                if (location.items.TryGetValue(itemName, out int count) && count > 0) {
                    if (!catalog.TryGetItem(itemName, out Item? catalogItem)) {
                        return false;
                    }
                    IReadOnlyList<EquipmentSlot> validSlots = EquipmentSlotExtensions.SlotsFor(catalogItem.ItemSlot);
                    if (slot == null && validSlots.Count == 0) {
                        return false;
                    }
                    EquipmentSlot targetSlot = slot ?? validSlots[0];
                    Equipped.Slot? equippedSlot = targetSlot.ToEquippedSlot();
                    if (equippedSlot == null || targetSlot.GetSlotKind() != catalogItem.ItemSlot) {
                        return false;
                    }
                    return EquipCatalogItem(character, location, equippedSlot.Value, itemName);
                }

                if (slot == null || slot == EquipmentSlot.PrimaryHand || slot == EquipmentSlot.OffHand) {
                    WeaponChoice? foundWeapon = location.weapons.FirstOrDefault(w => w.Name == itemName);
                    if (foundWeapon != null) {
                        bool primary = slot != EquipmentSlot.OffHand;
                        return EquipWeaponChoice(character, catalog, location, primary, foundWeapon);
                    }
                }

                if (slot == null || slot == EquipmentSlot.Armor) {
                    ArmorChoice? foundArmor = location.armor.FirstOrDefault(a => a.Name == itemName);
                    if (foundArmor != null) {
                        return EquipArmorChoice(character, location, foundArmor);
                    }
                }

                if (slot == null || slot == EquipmentSlot.Shield) {
                    ArmorChoice? foundShield = location.shields.FirstOrDefault(s => s.Name == itemName);
                    if (foundShield != null) {
                        return EquipShieldChoice(character, catalog, location, foundShield);
                    }
                }
            }

            return false;
        }

        public bool Unequip(Character character, EquipmentSlot slot, string to) {
            if (string.IsNullOrEmpty(to) || !character.inventory.ContainsKey(to)) {
                return false;
            }

            InventoryLocation location = character.inventory[to];

            switch (slot) {
                case EquipmentSlot.PrimaryHand:
                    if (character.equipped.PrimaryHandWeapon == null) return false;
                    location.weapons.Add(character.equipped.PrimaryHandWeapon);
                    character.equipped.PrimaryHandWeapon = null;
                    return true;

                case EquipmentSlot.OffHand:
                    if (character.equipped.OffHandWeapon == null) return false;
                    location.weapons.Add(character.equipped.OffHandWeapon);
                    character.equipped.OffHandWeapon = null;
                    return true;

                case EquipmentSlot.Armor:
                    if (character.equipped.DonnedArmor == null) return false;
                    location.armor.Add(character.equipped.DonnedArmor);
                    character.equipped.DonnedArmor = null;
                    return true;

                case EquipmentSlot.Shield:
                    if (character.equipped.OffHandShield == null) return false;
                    location.shields.Add(character.equipped.OffHandShield);
                    character.equipped.OffHandShield = null;
                    return true;

                case EquipmentSlot.Slotless:
                    return false;

                default:
                    Equipped.Slot? eqSlot = slot.ToEquippedSlot();
                    if (eqSlot == null || !character.equipped.SlottedItems.TryGetValue(eqSlot.Value, out string itemName)) {
                        return false;
                    }
                    character.equipped.SlottedItems.Remove(eqSlot.Value);
                    IncrementItemCount(location.items, itemName, 1);
                    return true;
            }
        }

        public bool Unequip(Character character, object item, string to) {
            if (string.IsNullOrEmpty(to) || item == null || !character.inventory.ContainsKey(to)) {
                return false;
            }

            if (item is WeaponChoice weapon) {
                if (character.equipped.PrimaryHandWeapon == weapon) {
                    return Unequip(character, EquipmentSlot.PrimaryHand, to);
                }
                if (character.equipped.OffHandWeapon == weapon) {
                    return Unequip(character, EquipmentSlot.OffHand, to);
                }
                return false;
            }

            if (item is ArmorChoice armor) {
                if (armor.IsShield && character.equipped.OffHandShield == armor) {
                    return Unequip(character, EquipmentSlot.Shield, to);
                }
                if (!armor.IsShield && character.equipped.DonnedArmor == armor) {
                    return Unequip(character, EquipmentSlot.Armor, to);
                }
                return false;
            }

            if (item is string itemName) {
                if (string.IsNullOrEmpty(itemName)) {
                    return false;
                }

                if (character.equipped.SlotlessItems.Remove(itemName)) {
                    IncrementItemCount(character.inventory[to].items, itemName, 1);
                    return true;
                }

                foreach (var kvp in character.equipped.SlottedItems) {
                    if (kvp.Value == itemName) {
                        return Unequip(character, EquipmentSlotExtensions.FromEquippedSlot(kvp.Key), to);
                    }
                }

                if (character.equipped.PrimaryHandWeapon?.Name == itemName) {
                    return Unequip(character, EquipmentSlot.PrimaryHand, to);
                }
                if (character.equipped.OffHandWeapon?.Name == itemName) {
                    return Unequip(character, EquipmentSlot.OffHand, to);
                }
                if (character.equipped.DonnedArmor?.Name == itemName) {
                    return Unequip(character, EquipmentSlot.Armor, to);
                }
                if (character.equipped.OffHandShield?.Name == itemName) {
                    return Unequip(character, EquipmentSlot.Shield, to);
                }
            }

            return false;
        }

        public string? GetSlotBlockedReason(Character character, IRulesCatalog catalog, EquipmentSlot slot) {
            EquippedChoices eq = character.equipped;
            if (slot == EquipmentSlot.Body && eq.DonnedArmor != null) {
                return $"Occupied by {eq.DonnedArmor.FullName()} (Armor)";
            }
            if (slot == EquipmentSlot.Armor && eq.SlottedItems.TryGetValue(Equipped.Slot.BODY, out string bodyItem)) {
                return $"Occupied by {bodyItem} (Body)";
            }
            if ((slot == EquipmentSlot.OffHand || slot == EquipmentSlot.Shield)
                && eq.PrimaryHandWeapon != null
                && IsEffectivelyTwoHanded(character.race, catalog, eq.PrimaryHandWeapon)) {
                return $"No free hand ({eq.PrimaryHandWeapon.FullName()} is 2H)";
            }
            if (slot == EquipmentSlot.Shield && eq.OffHandWeapon != null) {
                return $"No free hand ({eq.OffHandWeapon.FullName()} in Off-Hand)";
            }
            if (slot == EquipmentSlot.OffHand
                && eq.OffHandShield != null
                && IsNonBucklerShield(eq.OffHandShield, catalog)) {
                return $"No free hand ({eq.OffHandShield.FullName()} equipped)";
            }
            return null;
        }

        internal static bool CanSwapWeapons(string raceName, EquippedChoices equipped, IRulesCatalog catalog) {
            if (equipped.PrimaryHandWeapon == equipped.OffHandWeapon) {
                return false;
            }
            if (equipped.PrimaryHandWeapon != null) {
                if (IsEffectivelyTwoHanded(raceName, catalog, equipped.PrimaryHandWeapon)) {
                    return false;
                }
                if (IsNonBucklerShield(equipped.OffHandShield, catalog)) {
                    return false;
                }
            }
            return true;
        }

        public bool SwapWeapons(Character character, IRulesCatalog catalog) {
            if (!CanSwapWeapons(character.race, character.equipped, catalog)) {
                return false;
            }
            WeaponChoice? swap = character.equipped.PrimaryHandWeapon;
            character.equipped.PrimaryHandWeapon = character.equipped.OffHandWeapon;
            character.equipped.OffHandWeapon = swap;
            return true;
        }

        private static bool EquipWeaponChoice(
            Character character,
            IRulesCatalog catalog,
            InventoryLocation location,
            bool primary,
            WeaponChoice weaponChoice) {
            if (!primary && IsEffectivelyTwoHanded(character.race, catalog, weaponChoice)) {
                return false;
            }
            location.weapons.Remove(weaponChoice);
            if (primary) {
                if (character.equipped.PrimaryHandWeapon != null) {
                    location.weapons.Add(character.equipped.PrimaryHandWeapon);
                }
                character.equipped.PrimaryHandWeapon = weaponChoice;
                if (IsEffectivelyTwoHanded(character.race, catalog, weaponChoice)) {
                    if (character.equipped.OffHandWeapon != null) {
                        location.weapons.Add(character.equipped.OffHandWeapon);
                        character.equipped.OffHandWeapon = null;
                    }
                    if (character.equipped.OffHandShield != null && IsNonBucklerShield(character.equipped.OffHandShield, catalog)) {
                        location.shields.Add(character.equipped.OffHandShield);
                        character.equipped.OffHandShield = null;
                    }
                }
            } else {
                if (character.equipped.OffHandWeapon != null) {
                    location.weapons.Add(character.equipped.OffHandWeapon);
                }
                character.equipped.OffHandWeapon = weaponChoice;
                if (character.equipped.PrimaryHandWeapon != null && IsEffectivelyTwoHanded(character.race, catalog, character.equipped.PrimaryHandWeapon)) {
                    location.weapons.Add(character.equipped.PrimaryHandWeapon);
                    character.equipped.PrimaryHandWeapon = null;
                }
                if (character.equipped.OffHandShield != null && IsNonBucklerShield(character.equipped.OffHandShield, catalog)) {
                    location.shields.Add(character.equipped.OffHandShield);
                    character.equipped.OffHandShield = null;
                }
            }
            return true;
        }

        internal static bool IsEffectivelyTwoHanded(string raceName, IRulesCatalog catalog, WeaponChoice? choice) {
            if (choice == null || !catalog.TryGetWeapon(choice.Name, out Weapon? baseWeapon)) {
                return false;
            }
            if (baseWeapon.SecondHead != null) {
                return false;
            }
            int playerSize = catalog.TryGetRace(raceName, out Race? race) ? race.SizeCategory : 0;
            Weapon.Effort effectiveEffort = baseWeapon.EffortCategory + (choice.SizeCategory - playerSize);
            return effectiveEffort >= Weapon.Effort.TWO_HANDED;
        }

        internal static bool IsNonBucklerShield(ArmorChoice? shieldChoice, IRulesCatalog catalog) {
            if (shieldChoice == null) {
                return false;
            }
            Shield? shield = DynamicState.ShieldFromChoice(shieldChoice, catalog);
            return shield != null && shield.AttackRollPenalty == null;
        }

        private static bool EquipArmorChoice(Character character, InventoryLocation location, ArmorChoice armorChoice) {
            location.armor.Remove(armorChoice);
            if (character.equipped.DonnedArmor != null) {
                location.armor.Add(character.equipped.DonnedArmor);
            }
            if (character.equipped.SlottedItems.TryGetValue(Equipped.Slot.BODY, out string bodyItem)) {
                character.equipped.SlottedItems.Remove(Equipped.Slot.BODY);
                IncrementItemCount(location.items, bodyItem, 1);
            }
            character.equipped.DonnedArmor = armorChoice;
            return true;
        }

        private static bool EquipShieldChoice(
            Character character,
            IRulesCatalog catalog,
            InventoryLocation location,
            ArmorChoice shieldChoice) {
            location.shields.Remove(shieldChoice);
            if (character.equipped.OffHandShield != null) {
                location.shields.Add(character.equipped.OffHandShield);
            }
            character.equipped.OffHandShield = shieldChoice;
            if (IsNonBucklerShield(shieldChoice, catalog)) {
                if (character.equipped.OffHandWeapon != null) {
                    location.weapons.Add(character.equipped.OffHandWeapon);
                    character.equipped.OffHandWeapon = null;
                }
                if (character.equipped.PrimaryHandWeapon != null && IsEffectivelyTwoHanded(character.race, catalog, character.equipped.PrimaryHandWeapon)) {
                    location.weapons.Add(character.equipped.PrimaryHandWeapon);
                    character.equipped.PrimaryHandWeapon = null;
                }
            }
            return true;
        }

        private static bool EquipCatalogItem(
            Character character,
            InventoryLocation location,
            Equipped.Slot slot,
            string itemName) {
            DecrementItemCount(location.items, itemName, 1);

            if (slot == Equipped.Slot.SLOTLESS) {
                character.equipped.SlotlessItems.Add(itemName);
            } else {
                if (character.equipped.SlottedItems.TryGetValue(slot, out string previouslyEquipped)) {
                    IncrementItemCount(location.items, previouslyEquipped, 1);
                }
                if (slot == Equipped.Slot.BODY && character.equipped.DonnedArmor != null) {
                    location.armor.Add(character.equipped.DonnedArmor);
                    character.equipped.DonnedArmor = null;
                }
                character.equipped.SlottedItems[slot] = itemName;
            }
            return true;
        }

        private static void IncrementItemCount(Dictionary<string, int> items, string itemName, int quantity) {
            if (items.ContainsKey(itemName)) {
                items[itemName] += quantity;
            } else {
                items[itemName] = quantity;
            }
        }

        private static void DecrementItemCount(Dictionary<string, int> items, string itemName, int quantity) {
            if (!items.TryGetValue(itemName, out int current)) return;
            if (current <= quantity) {
                items.Remove(itemName);
            } else {
                items[itemName] = current - quantity;
            }
        }

        private static int RemoveMatchingByName<T>(List<T> list, Func<T, bool> predicate, int quantity) {
            int removed = 0;
            for (int i = 0; i < list.Count && removed < quantity; ) {
                if (predicate(list[i])) {
                    list.RemoveAt(i);
                    removed++;
                } else {
                    i++;
                }
            }
            return removed;
        }

        private static bool MoveMatchingByName<T>(List<T> source, List<T> target, Func<T, bool> predicate, int quantity) {
            int moved = 0;
            for (int i = 0; i < source.Count && moved < quantity; ) {
                if (predicate(source[i])) {
                    T item = source[i];
                    source.RemoveAt(i);
                    target.Add(item);
                    moved++;
                } else {
                    i++;
                }
            }
            return moved > 0;
        }
    }
}
