using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Single source of truth for playable and bot character skins.
    /// Boy is reserved for the Player; all other skins are used by bots.
    /// </summary>
    public static class CharacterSkinCatalog
    {
        public const string PlayerSkinName = "Boy";

        public static readonly string[] BotSkinNames =
        {
            "Cavegirl2",
            "Caveman",
            "EggBoy",
            "Eskimo",
            "FighterRed",
            "Hunter",
            "Knight",
            "Master",
            "NinjaEskimo",
            "RobotGreen",
            "Flam",
            "GladiatorBlue",
            "GreenPig",
            "Inspector",
            "KnightGold",
            "Lion",
            "LionBoy",
            "MaskRacoon",
            "Monk",
            "Monkey",
            "MonkeyBoxerBlue",
            "NinjaBlue",
            "NinjaBomb",
            "NinjaMageBlack",
            "NinjaMasked",
            "NinjaRed"
        };

        public static int BotCount => BotSkinNames.Length;

        public static string GetBotSkin(int index)
        {
            if (BotSkinNames.Length == 0)
            {
                return PlayerSkinName;
            }
            int wrapped = ((index % BotSkinNames.Length) + BotSkinNames.Length) % BotSkinNames.Length;
            return BotSkinNames[wrapped];
        }

        public static string GetControllerResourcesPath(string skinName)
        {
            string safeName = string.IsNullOrEmpty(skinName) ? PlayerSkinName : skinName;
            return $"Characters/{safeName}/{safeName}AnimatorController";
        }

        public static RuntimeAnimatorController LoadController(string skinName)
        {
            return Resources.Load<RuntimeAnimatorController>(GetControllerResourcesPath(skinName));
        }
    }
}
