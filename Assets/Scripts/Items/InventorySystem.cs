using System;
using Sukiboys.Combat;
using UnityEngine;

namespace Sukiboys.Items
{
    /// <summary>
    /// Fixed-size hotbar inventory shared by Player and Bots.
    /// Food stacks up to its maxStack, weapons take one slot each.
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        public const int DefaultSlotCount = 5;

        [SerializeField] private int slotCount = DefaultSlotCount;
        [Tooltip("Walk-over pickups go straight into the inventory when there is room.")]
        [SerializeField] private bool autoPickup = true;
        [SerializeField] private float dropIgnoreSeconds = 1.5f;

        private InventorySlot[] _slots;
        private int _selectedIndex;
        private HungerSystem _hunger;

        public event Action OnInventoryChanged;
        public event Action<int> OnSelectedSlotChanged;

        public int SlotCount => Slots.Length;

        /// <summary>Resizes the inventory (Utility Belt upgrade), keeping items in the slots that remain.</summary>
        public void SetSlotCount(int count)
        {
            count = Mathf.Max(1, count);
            if (count == SlotCount)
            {
                return;
            }
            InventorySlot[] old = Slots;
            slotCount = count;
            _slots = new InventorySlot[count];
            for (int i = 0; i < count; i++)
            {
                _slots[i] = i < old.Length ? old[i] : new InventorySlot();
            }
            _selectedIndex = Mathf.Min(_selectedIndex, count - 1);
            OnInventoryChanged?.Invoke();
        }
        public int SelectedIndex => _selectedIndex;
        public InventorySlot SelectedSlot => Slots[_selectedIndex];
        public ItemData SelectedItem => SelectedSlot.IsEmpty ? null : SelectedSlot.Item;
        public bool AutoPickup
        {
            get => autoPickup;
            set => autoPickup = value;
        }

        private InventorySlot[] Slots
        {
            get
            {
                if (_slots == null || _slots.Length != Mathf.Max(1, slotCount))
                {
                    _slots = new InventorySlot[Mathf.Max(1, slotCount)];
                    for (int i = 0; i < _slots.Length; i++)
                    {
                        _slots[i] = new InventorySlot();
                    }
                }
                return _slots;
            }
        }

        private HungerSystem Hunger => _hunger != null ? _hunger : (_hunger = GetComponent<HungerSystem>());

        public InventorySlot GetSlot(int index)
        {
            return index >= 0 && index < SlotCount ? Slots[index] : null;
        }

        public bool HasFreeSlot
        {
            get
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (Slots[i].IsEmpty)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool CanAccept(ItemData item)
        {
            if (item == null)
            {
                return false;
            }
            for (int i = 0; i < SlotCount; i++)
            {
                InventorySlot slot = Slots[i];
                if (slot.IsEmpty || (slot.Item == item && slot.SpaceLeft > 0))
                {
                    return true;
                }
            }
            return false;
        }

        public int CountOf(ItemData item)
        {
            int total = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                if (!Slots[i].IsEmpty && Slots[i].Item == item)
                {
                    total += Slots[i].Count;
                }
            }
            return total;
        }

        /// <summary>
        /// Adds as many of the item as fit (topping up existing stacks first). Returns the amount added.
        /// </summary>
        public int TryAddItem(ItemData item, int count = 1)
        {
            if (item == null || count <= 0)
            {
                return 0;
            }

            int remaining = count;

            // Top up existing stacks first.
            for (int i = 0; i < SlotCount && remaining > 0; i++)
            {
                InventorySlot slot = Slots[i];
                if (!slot.IsEmpty && slot.Item == item && slot.SpaceLeft > 0)
                {
                    int add = Mathf.Min(slot.SpaceLeft, remaining);
                    slot.Count += add;
                    remaining -= add;
                }
            }

            // Prefer the selected slot if it is empty, then the first free slots.
            if (remaining > 0 && SelectedSlot.IsEmpty)
            {
                int add = Mathf.Min(item.maxStack, remaining);
                SelectedSlot.Set(item, add);
                remaining -= add;
            }
            for (int i = 0; i < SlotCount && remaining > 0; i++)
            {
                InventorySlot slot = Slots[i];
                if (slot.IsEmpty)
                {
                    int add = Mathf.Min(item.maxStack, remaining);
                    slot.Set(item, add);
                    remaining -= add;
                }
            }

            int added = count - remaining;
            if (added > 0)
            {
                OnInventoryChanged?.Invoke();
            }
            return added;
        }

        public void SelectSlot(int index)
        {
            int clamped = Mathf.Clamp(index, 0, SlotCount - 1);
            if (clamped == _selectedIndex)
            {
                return;
            }
            _selectedIndex = clamped;
            OnSelectedSlotChanged?.Invoke(_selectedIndex);
        }

        public void CycleSelection(int direction)
        {
            if (direction == 0)
            {
                return;
            }
            int next = (_selectedIndex + (direction > 0 ? 1 : -1) + SlotCount) % SlotCount;
            SelectSlot(next);
        }

        /// <summary>Removes up to count items from a slot. Returns the amount removed.</summary>
        public int RemoveFromSlot(int index, int count)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty || count <= 0)
            {
                return 0;
            }

            int removed = Mathf.Min(count, slot.Count);
            slot.Count -= removed;
            if (slot.Count <= 0)
            {
                slot.Clear();
            }
            OnInventoryChanged?.Invoke();
            return removed;
        }

        public void Clear()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                Slots[i].Clear();
            }
            OnInventoryChanged?.Invoke();
        }

        // ---------- Food ----------

        public bool ConsumeSelectedFood()
        {
            return ConsumeFoodAt(_selectedIndex);
        }

        public bool ConsumeFoodAt(int index)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty || !(slot.Item is FoodData food) || Hunger == null)
            {
                return false;
            }

            if (!Hunger.Eat(food))
            {
                return false;
            }
            RemoveFromSlot(index, 1);
            return true;
        }

        /// <summary>
        /// Eats the selected food if one is selected, otherwise the food that best covers the current need.
        /// </summary>
        public bool ConsumeAnyFood()
        {
            if (SelectedItem is FoodData)
            {
                return ConsumeSelectedFood();
            }
            int best = FindBestFoodSlot();
            return best >= 0 && ConsumeFoodAt(best);
        }

        /// <summary>
        /// Picks the smallest food that fully covers the hunger deficit; if none does, the biggest one. -1 when no food.
        /// </summary>
        public int FindBestFoodSlot()
        {
            float deficit = Hunger != null ? Hunger.MaxHunger - Hunger.CurrentHunger : float.MaxValue;
            int bestCovering = -1;
            int biggest = -1;

            for (int i = 0; i < SlotCount; i++)
            {
                if (Slots[i].IsEmpty || !(Slots[i].Item is FoodData food))
                {
                    continue;
                }

                if (biggest < 0 || food.hungerRestore > ((FoodData)Slots[biggest].Item).hungerRestore)
                {
                    biggest = i;
                }
                if (food.hungerRestore >= deficit &&
                    (bestCovering < 0 || food.hungerRestore < ((FoodData)Slots[bestCovering].Item).hungerRestore))
                {
                    bestCovering = i;
                }
            }
            return bestCovering >= 0 ? bestCovering : biggest;
        }

        public bool HasFood => FindFirstSlot(ItemType.Food) >= 0;

        // ---------- Weapons ----------

        public WeaponData SelectedWeapon => SelectedItem as WeaponData;

        /// <summary>Index of the weapon with the highest damage per second, or -1 when unarmed.</summary>
        public int GetBestWeaponSlot()
        {
            int best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < SlotCount; i++)
            {
                if (Slots[i].IsEmpty || !(Slots[i].Item is WeaponData weapon) || !HasAmmoFor(weapon))
                {
                    continue;
                }
                if (weapon.DamagePerSecond > bestScore)
                {
                    bestScore = weapon.DamagePerSecond;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Melee weapons always work; ranged weapons need at least one arrow.</summary>
        public bool HasAmmoFor(WeaponData weapon)
        {
            return weapon != null && (!weapon.NeedsArrows || CountOf(ItemCatalog.Arrows) > 0);
        }

        /// <summary>Removes one arrow from the inventory. Returns false when there was none.</summary>
        public bool TryConsumeArrow()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (!Slots[i].IsEmpty && Slots[i].Item == ItemCatalog.Arrows)
                {
                    return RemoveFromSlot(i, 1) > 0;
                }
            }
            return false;
        }

        public int FindFirstSlot(ItemType type)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (!Slots[i].IsEmpty && Slots[i].Item.ItemType == type)
                {
                    return i;
                }
            }
            return -1;
        }

        // ---------- Dropping & swapping ----------

        /// <summary>Drops the whole stack in a slot as a world pickup the owner briefly ignores.</summary>
        public LootPickup DropSlot(int index, Vector2 worldPosition)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty)
            {
                return null;
            }

            ItemData item = slot.Item;
            int count = slot.Count;
            slot.Clear();
            OnInventoryChanged?.Invoke();
            return LootPickup.Spawn(item, count, worldPosition, gameObject, dropIgnoreSeconds);
        }

        /// <summary>Scatters every item around center (used on death).</summary>
        public void DropAllItems(Vector2 center)
        {
            int dropped = 0;
            int total = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                if (!Slots[i].IsEmpty)
                {
                    total++;
                }
            }

            for (int i = 0; i < SlotCount; i++)
            {
                if (Slots[i].IsEmpty)
                {
                    continue;
                }
                float angle = (dropped / (float)Mathf.Max(1, total)) * Mathf.PI * 2f + 0.4f;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (total > 1 ? 0.75f : 0f);
                DropSlot(i, center + offset);
                dropped++;
            }
        }

        /// <summary>
        /// Picks up a world item. If there is no room, the selected slot's contents are swapped onto the ground.
        /// </summary>
        public bool SwapSelectedWithPickup(LootPickup pickup)
        {
            if (pickup == null || pickup.Item == null || pickup.Count <= 0)
            {
                return false;
            }

            if (CanAccept(pickup.Item))
            {
                return pickup.TryCollect(this, true) > 0;
            }

            InventorySlot slot = SelectedSlot;
            ItemData oldItem = slot.Item;
            int oldCount = slot.Count;

            ItemData newItem = pickup.Item;
            int take = Mathf.Min(pickup.Count, newItem.maxStack);
            int leftOnGround = pickup.Count - take;
            slot.Set(newItem, take);

            if (leftOnGround > 0)
            {
                pickup.SetContents(newItem, leftOnGround);
                if (oldItem != null)
                {
                    LootPickup.Spawn(oldItem, oldCount, (Vector2)pickup.transform.position + Vector2.right * 0.6f, gameObject, dropIgnoreSeconds);
                }
            }
            else if (oldItem != null)
            {
                pickup.SetContents(oldItem, oldCount);
                pickup.IgnoreCollector(gameObject, dropIgnoreSeconds);
            }
            else
            {
                pickup.Despawn();
            }

            OnInventoryChanged?.Invoke();
            return true;
        }
    }
}
