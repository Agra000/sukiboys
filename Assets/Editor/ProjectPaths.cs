using System.IO;
using UnityEditor;

namespace Sukiboys.Editor
{
    /// <summary>
    /// Single source of truth for Unity project asset paths and folder creation helpers (DRY).
    /// </summary>
    public static class ProjectPaths
    {
        public const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        public const string ArtRoot = "Assets/Art";
        public const string CharactersArtRoot = ArtRoot + "/Characters";
        public const string MapArtRoot = ArtRoot + "/Map";
        public const string PropsArtRoot = ArtRoot + "/Props";
        public const string AnimationsRoot = ArtRoot + "/Animations";
        public const string CharacterAnimationsRoot = AnimationsRoot + "/Characters";
        public const string PropAnimationsRoot = AnimationsRoot + "/Props";

        public const string ResourcesRoot = "Assets/Resources";
        public const string AudioResourcesRoot = ResourcesRoot + "/Audio";
        public const string CharacterResourcesRoot = ResourcesRoot + "/Characters";
        public const string PropResourcesRoot = ResourcesRoot + "/Props";
        public const string WeaponResourcesRoot = ResourcesRoot + "/Weapons";
        public const string FoodResourcesRoot = ResourcesRoot + "/Food";
        public const string ZoneResourcesRoot = ResourcesRoot + "/Zone";

        public const string CuteFantasyMapRoot = MapArtRoot + "/CuteFantasy";
        public const string ChibiForestMapRoot = MapArtRoot + "/ChibiForest";
        public const string ChestsAndCoinsPropsRoot = PropsArtRoot + "/ChestsAndCoins";

        /// <summary>
        /// Ensures an Assets-relative folder path exists, creating any missing parent folders recursively.
        /// </summary>
        public static void EnsureFolder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return;
            }

            string normalized = assetPath.Replace("\\", "/").TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
            {
                return;
            }

            string parent = Path.GetDirectoryName(normalized)?.Replace("\\", "/");
            string name = Path.GetFileName(normalized);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
            {
                return;
            }

            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
