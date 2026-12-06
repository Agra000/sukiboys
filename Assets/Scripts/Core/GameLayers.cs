namespace Sukiboys.Core
{
    public static class GameLayers
    {
        public const int Obstacle = 6;
        public const int TreeOccluder = 7;
        public const int Combatant = 8;
        public const int Loot = 9;
        public const int Projectile = 10;

        public const int ObstacleMask = 1 << Obstacle;
        public const int TreeOccluderMask = 1 << TreeOccluder;
        public const int CombatantMask = 1 << Combatant;
        public const int LootMask = 1 << Loot;
        public const int ProjectileMask = 1 << Projectile;
    }

    public static class SortingOrders
    {
        public const int Ground = -100;
        public const int GroundDetail = -90;
        public const int Cornucopia = -80;
        public const int Border = -50;
        public const int TreeTrunk = -10;
        public const int LootRing = 5;
        public const int LootItem = 8;
        public const int TreeShadow = 15;
        public const int CharacterShadow = 18;
        public const int Character = 20;
        public const int CharacterFacing = 22;
        public const int Weapon = 25;
        public const int AttackEffect = 28;
        public const int Projectile = 30;
        public const int CanopyBase = 50;
        public const int CanopyHighlight = 52;
        public const int WorldUIBg = 6000;
        public const int WorldUIFill = 6002;
    }
}
