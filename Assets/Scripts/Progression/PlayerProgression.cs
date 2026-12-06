using System;
using Sukiboys.Items;
using UnityEngine;

namespace Sukiboys.Progression
{
    /// <summary>The upgradeable stats. Names double as icon names under Resources/Progression/.</summary>
    public enum UpgradeSkill
    {
        Saturation,
        MaxHealth,
        LadyLuck,
        UtilityBelt,
        SwiftFeet,
        Brawler
    }

    /// <summary>
    /// Skill points earned from matches (kills + placement) and spent one per level, up to level 5, on
    /// permanent player upgrades. Saved in PlayerPrefs.
    /// </summary>
    public static class PlayerProgression
    {
        public const int MaxLevel = 5;
        public static readonly int SkillCount = Enum.GetValues(typeof(UpgradeSkill)).Length;
        private const string KeyPrefix = "progression.";

        private static int[] _levels;
        private static int _points;
        private static bool _loaded;
        private static bool _testProfile;

        public static event Action OnChanged;

        /// <summary>Points the last finished match paid out (for the Game Over screen).</summary>
        public static int LastMatchPoints { get; private set; }

        // EditMode code (tests, editor tools) sees a blank profile and never touches PlayerPrefs,
        // so a saved profile can't change existing tests.
        private static bool Live => _testProfile || Application.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
            _testProfile = false;
            LastMatchPoints = 0;
            OnChanged = null;
        }

        public static void UseInMemoryProfileForTests(int points = 0)
        {
            _testProfile = true;
            _loaded = true;
            _levels = new int[SkillCount];
            _points = points;
            LastMatchPoints = 0;
        }

        public static void ClearTestProfile()
        {
            _testProfile = false;
            _loaded = false;
            LastMatchPoints = 0;
        }

        public static int Points
        {
            get
            {
                EnsureLoaded();
                return Live ? _points : 0;
            }
        }

        public static int GetLevel(UpgradeSkill skill)
        {
            EnsureLoaded();
            return Live ? _levels[(int)skill] : 0;
        }

        public static bool CanUpgrade(UpgradeSkill skill) => Points > 0 && GetLevel(skill) < MaxLevel;

        public static bool TryUpgrade(UpgradeSkill skill)
        {
            if (!Live || !CanUpgrade(skill))
            {
                return false;
            }
            _levels[(int)skill]++;
            _points--;
            Save();
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>1 point per kill, plus 3 for a win, 2 for top 3, 1 for the top half.</summary>
        public static int PointsForMatch(int kills, int placement, int combatants)
        {
            int bonus = 0;
            if (placement == 1)
            {
                bonus = 3;
            }
            else if (placement >= 1 && placement <= 3)
            {
                bonus = 2;
            }
            else if (placement >= 1 && placement <= (combatants + 1) / 2)
            {
                bonus = 1;
            }
            return Mathf.Max(0, kills) + bonus;
        }

        public static int AwardMatch(int kills, int placement, int combatants)
        {
            int earned = PointsForMatch(kills, placement, combatants);
            LastMatchPoints = earned;
            EnsureLoaded();
            if (Live && earned > 0)
            {
                _points += earned;
                Save();
                OnChanged?.Invoke();
            }
            return earned;
        }

        // --- Effects -------------------------------------------------------------------------
        public static float HungerDrainMultiplier => 1f - 0.08f * GetLevel(UpgradeSkill.Saturation);
        public static float BonusMaxHealth => 10f * GetLevel(UpgradeSkill.MaxHealth);
        public static int BonusSlots => GetLevel(UpgradeSkill.UtilityBelt);
        public static float MoveSpeedMultiplier => 1f + 0.04f * GetLevel(UpgradeSkill.SwiftFeet);
        public static float MeleeDamageMultiplier => 1f + 0.05f * GetLevel(UpgradeSkill.Brawler);
        public static double ForestWeaponChance => 0.3 + 0.05 * GetLevel(UpgradeSkill.LadyLuck);
        public static double LegendaryChestChance => ItemCatalog.LegendaryChestChance + 0.02 * GetLevel(UpgradeSkill.LadyLuck);
        /// <summary>Forest food roll cut-offs: below berry → berry, below apple → apple, else meat.</summary>
        public static double ForestBerryCutoff => 0.55 - 0.05 * GetLevel(UpgradeSkill.LadyLuck);
        public static double ForestAppleCutoff => 0.85 - 0.03 * GetLevel(UpgradeSkill.LadyLuck);

        public static string DisplayName(UpgradeSkill skill)
        {
            switch (skill)
            {
                case UpgradeSkill.Saturation: return "Saturation";
                case UpgradeSkill.MaxHealth: return "Max Health";
                case UpgradeSkill.LadyLuck: return "Lady Luck";
                case UpgradeSkill.UtilityBelt: return "Utility Belt";
                case UpgradeSkill.SwiftFeet: return "Swift Feet";
                default: return "Brawler";
            }
        }

        public static string Describe(UpgradeSkill skill)
        {
            switch (skill)
            {
                case UpgradeSkill.Saturation: return "Hunger drains 8% slower per level";
                case UpgradeSkill.MaxHealth: return "+10 max health per level";
                case UpgradeSkill.LadyLuck: return "Chests hold weapons, legendaries and meat more often";
                case UpgradeSkill.UtilityBelt: return "+1 inventory slot per level";
                case UpgradeSkill.SwiftFeet: return "+4% move speed per level";
                default: return "+5% melee damage per level";
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }
            _loaded = true;
            _levels = new int[SkillCount];
            _points = 0;
            if (!Application.isPlaying)
            {
                return;
            }
            _points = Mathf.Max(0, PlayerPrefs.GetInt(KeyPrefix + "points", 0));
            for (int i = 0; i < SkillCount; i++)
            {
                _levels[i] = Mathf.Clamp(PlayerPrefs.GetInt(KeyPrefix + (UpgradeSkill)i, 0), 0, MaxLevel);
            }
        }

        private static void Save()
        {
            if (_testProfile)
            {
                return;
            }
            PlayerPrefs.SetInt(KeyPrefix + "points", _points);
            for (int i = 0; i < SkillCount; i++)
            {
                PlayerPrefs.SetInt(KeyPrefix + (UpgradeSkill)i, _levels[i]);
            }
            PlayerPrefs.Save();
        }
    }
}
