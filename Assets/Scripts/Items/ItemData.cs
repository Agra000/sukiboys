using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    public enum ItemType
    {
        Food,
        Weapon
    }

    /// <summary>
    /// Base data for every loot item. Visuals default to a procedural sample shape;
    /// assign <see cref="customIcon"/> later to swap in real art without code changes.
    /// </summary>
    public abstract class ItemData : ScriptableObject
    {
        [Header("Identity")]
        public string itemId = "item";
        public string displayName = "Item";
        public string shortName = "Item";

        [Header("Stacking")]
        [Min(1)] public int maxStack = 1;

        [Header("Sample Visual")]
        public SampleShapeType shapeType = SampleShapeType.Circle;
        public Color tintColor = Color.white;
        public Vector2 iconScale = new Vector2(0.55f, 0.55f);

        [Tooltip("Optional real sprite. When set it replaces the sample geometric shape everywhere (HUD, pickups, held weapon).")]
        public Sprite customIcon;

        public abstract ItemType ItemType { get; }

        public bool IsStackable => maxStack > 1;

        /// <summary>Ring color for world pickups (food = green, weapons = gold).</summary>
        public virtual Color PickupRingColor => new Color(0.55f, 0.95f, 0.55f, 0.85f);

        public Sprite GetIcon()
        {
            return customIcon != null ? customIcon : SampleSpriteFactory.GetSprite(shapeType);
        }

        public Color GetIconColor()
        {
            return customIcon != null ? Color.white : tintColor;
        }

        protected void SetBase(string id, string display, string shortLabel, int stack, SampleShapeType shape, Color tint, Vector2 scale)
        {
            itemId = id;
            displayName = display;
            shortName = shortLabel;
            maxStack = Mathf.Max(1, stack);
            shapeType = shape;
            tintColor = tint;
            iconScale = scale;
            name = display;
        }
    }
}
