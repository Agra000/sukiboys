using System;

namespace Sukiboys.Items
{
    [Serializable]
    public class InventorySlot
    {
        public ItemData Item;
        public int Count;

        public bool IsEmpty => Item == null || Count <= 0;
        public int SpaceLeft => IsEmpty ? 0 : Item.maxStack - Count;

        public void Set(ItemData item, int count)
        {
            Item = count > 0 ? item : null;
            Count = item != null ? Math.Max(0, count) : 0;
        }

        public void Clear()
        {
            Item = null;
            Count = 0;
        }
    }
}
