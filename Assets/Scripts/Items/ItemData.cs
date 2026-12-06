using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    public enum ItemType
    {
        Food,
        Weapon,
        Ammo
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
        [Tooltip("Resources path of the real sprite (e.g. Weapons/Sword). Loaded on demand whenever customIcon is empty.")]
        public string iconResourcePath;

        [System.NonSerialized] private bool _warnedMissingIcon;

        /// <summary>The real sprite, loading it from Resources if needed; null means the sample shape is used.</summary>
        public Sprite CustomIcon => ResolveSprite(ref customIcon, iconResourcePath, ref _warnedMissingIcon);
        public bool HasCustomIcon => CustomIcon != null;

        public abstract ItemType ItemType { get; }

        public bool IsStackable => maxStack > 1;

        /// <summary>Ring color for world pickups (food = green, weapons = gold).</summary>
        public virtual Color PickupRingColor => new Color(0.55f, 0.95f, 0.55f, 0.85f);

        public Sprite GetIcon()
        {
            Sprite icon = CustomIcon;
            return icon != null ? icon : SampleSpriteFactory.GetSprite(shapeType);
        }

        public Color GetIconColor()
        {
            if (HasCustomIcon)
            {
                return this is WeaponData weapon ? weapon.spriteTint : Color.white;
            }
            return tintColor;
        }

        /// <summary>
        /// Returns the cached sprite, or loads it from Resources (retrying on every call while missing, so a
        /// sprite imported after the item was created still shows up). Warns once if it can't be found.
        /// </summary>
        protected Sprite ResolveSprite(ref Sprite cached, string resourcePath, ref bool warned)
        {
            if (cached != null || string.IsNullOrEmpty(resourcePath))
            {
                return cached;
            }
            cached = Resources.Load<Sprite>(resourcePath);
            if (cached == null && !warned)
            {
                warned = true;
                Debug.LogWarning($"[Sukiboys] Sprite 'Resources/{resourcePath}' for '{displayName}' could not be loaded, so a placeholder shape is shown. " +
                                 "Check the PNG exists and is imported with Texture Type 'Sprite (2D and UI)'.");
            }
            return cached;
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
