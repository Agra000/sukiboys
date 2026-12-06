using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    /// <summary>Stackable ammo. Ranged weapons use up one per shot.</summary>
    [CreateAssetMenu(menuName = "Sukiboys/Ammo Item", fileName = "AmmoData")]
    public class AmmoData : ItemData
    {
        public override ItemType ItemType => ItemType.Ammo;

        public static AmmoData CreateArrows()
        {
            AmmoData ammo = CreateInstance<AmmoData>();
            ammo.SetBase("ammo_arrows", "Arrows", "Arrows", 30, SampleShapeType.Diamond, new Color(0.62f, 0.4f, 0.2f, 1f), new Vector2(0.6f, 0.6f));
            ammo.iconResourcePath = WeaponData.ArrowSpritePath;
            return ammo;
        }
    }
}
