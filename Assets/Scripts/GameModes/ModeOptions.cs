using UnityEngine;

namespace Escape4Now.GameModes
{
    // Local choices are saved on this computer. Online rooms temporarily use the host's difficulty instead.
    //A missing value means "use the Inspector value", so nothing changes until a player picks something.
    public static class ModeOptions
    {
        private static object roomOwner;
        private static int roomDifficulty;
        public const string RaceSolo = "E4N_Race_Solo";
        public const string RaceExitKey = "E4N_Race_ExitNeedsKey";
        public const string Difficulty = "E4N_Difficulty";
        // Display help chosen on the Options page. Each computer keeps its own, even in online rooms,
        // because they only change what this screen shows, not the rules.
        public const string ShowEventTiles = "E4N_Show_EventTiles";
        public const string ShowItemObstacles = "E4N_Show_ItemObstacles";
        public const string ShowKeyLocation = "E4N_Show_KeyLocation";
        public const string ShowTaskNames = "E4N_Show_TaskNames";

        // A display choice as the Options page shows it. Unsaved choices use the scenes' defaults:
        // Survival task names on, everything else off.
        public static bool GetDisplay(string key) => GetBool(key, key == ShowTaskNames);

        public static bool GetBool(string key, bool inspectorValue)
            => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) == 1 : inspectorValue;

        public static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        //0 = Easy, 1 = Normal (uses the Inspector values), 2 = Hard.
        public static int LocalDifficulty => Mathf.Clamp(PlayerPrefs.GetInt(Difficulty, 1), 0, 2);
        public static int GetDifficulty() => roomOwner != null ? roomDifficulty : LocalDifficulty;

        // Online rules belong to this room, not to the guest's saved same-device settings.
        public static void SetRoomDifficulty(object owner, int level)
        {
            roomOwner = owner;
            roomDifficulty = Mathf.Clamp(level, 0, 2);
        }

        // A first match snapshot may arrive before the lobby update. Apply its settings before building the match.
        public static void ApplyRoomDifficulty(int level)
        {
            if (roomOwner != null) roomDifficulty = Mathf.Clamp(level, 0, 2);
        }

        public static void ClearRoomDifficulty(object owner)
        {
            if (ReferenceEquals(roomOwner, owner)) roomOwner = null;
        }

        public static void SetDifficulty(int level)
        {
            PlayerPrefs.SetInt(Difficulty, Mathf.Clamp(level, 0, 2));
            PlayerPrefs.Save();
        }

        //Picks the value for the current difficulty. Normal returns the Inspector value.
        public static float Pick(float easy, float inspectorValue, float hard)
        {
            return PickForDifficulty(GetDifficulty(), easy, inspectorValue, hard);
        }

        public static int Pick(int easy, int inspectorValue, int hard)
        {
            return PickForDifficulty(GetDifficulty(), easy, inspectorValue, hard);
        }

        // Option cards preview the exact values used by gameplay without changing the selected difficulty.
        public static float PickForDifficulty(int level, float easy, float normal, float hard)
            => level == 0 ? easy : level == 2 ? hard : normal;
        public static int PickForDifficulty(int level, int easy, int normal, int hard)
            => level == 0 ? easy : level == 2 ? hard : normal;
    }
}
