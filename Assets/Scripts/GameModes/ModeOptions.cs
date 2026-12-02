using UnityEngine;

namespace Escape4Now.GameModes
{
    // Local choices are saved on this computer. Online rooms temporarily use the host's difficulty and
    // display options instead, so everyone in the room plays with the same rules and sees the same help.
    //A missing value means "use the Inspector value", so nothing changes until a player picks something.
    public static class ModeOptions
    {
        private static object roomOwner;
        private static int roomDifficulty;
        // The room's display options as bits (see DisplayBit). Only used while a room owns the rules.
        private static int roomDisplay;
        public const string RaceSolo = "E4N_Race_Solo";
        public const string RaceExitKey = "E4N_Race_ExitNeedsKey";
        public const string Difficulty = "E4N_Difficulty";
        // Display help chosen on the Options page. Shown event tiles, items and the key are information,
        // so online the host picks them for the whole room and bots get the same information.
        public const string ShowEventTiles = "E4N_Show_EventTiles";
        public const string ShowItemObstacles = "E4N_Show_ItemObstacles";
        public const string ShowKeyLocation = "E4N_Show_KeyLocation";
        public const string ShowTaskNames = "E4N_Show_TaskNames";

        // A display choice as the Options page shows it: the room's while in an online room, otherwise this
        // computer's. Unsaved choices use the scenes' defaults: Survival task names on, everything else off.
        public static bool GetDisplay(string key) => roomOwner != null ? (roomDisplay & DisplayBit(key)) != 0 : GetLocalDisplay(key);
        // This computer's saved display choice, ignoring any online room.
        public static bool GetLocalDisplay(string key) => GetBool(key, key == ShowTaskNames);

        private static readonly string[] DisplayKeys = { ShowEventTiles, ShowItemObstacles, ShowKeyLocation, ShowTaskNames };
        // Each option uses one bit. Keep this order stable so host and guests interpret the flags the same way.
        public static int DisplayBit(string key) => 1 << System.Array.IndexOf(DisplayKeys, key);
        // This computer's saved display choices, packed into bits for sending to a room.
        public static int LocalDisplayMask
        {
            get
            {
                int mask = 0;
                foreach (string key in DisplayKeys) if (GetLocalDisplay(key)) mask |= DisplayBit(key);
                return mask;
            }
        }
        // What is shown right now, room or local.
        public static int CurrentDisplayMask
        {
            get
            {
                int mask = 0;
                foreach (string key in DisplayKeys) if (GetDisplay(key)) mask |= DisplayBit(key);
                return mask;
            }
        }
        // Four supported flags: this mask excludes unrelated bits from room settings.
        public const int AllDisplayBits = 15;

        // Apply the room choice in memory; do not replace this computer's saved local choices.
        public static void SetRoomDisplay(object owner, int mask)
        {
            roomOwner = owner;
            roomDisplay = mask & AllDisplayBits;
        }

        // Like ApplyRoomDifficulty: a match snapshot carries the host's display options too.
        public static void ApplyRoomDisplay(int mask)
        {
            if (roomOwner != null) roomDisplay = mask & AllDisplayBits;
        }

        public static bool GetBool(string key, bool inspectorValue)
            => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) == 1 : inspectorValue;

        public static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        //0 = Easy, 1 = Normal (uses the Inspector values), 2 = Hard.
        public static int LocalDifficulty => Mathf.Clamp(PlayerPrefs.GetInt(Difficulty, 1), 0, 2);
        // The difficulty to play: the online room's while in a room, otherwise this computer's.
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

        // Leaving the room also stops using its display options.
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
        // Whole-number version of the pick above, for scores.
        public static int PickForDifficulty(int level, int easy, int normal, int hard)
            => level == 0 ? easy : level == 2 ? hard : normal;
    }
}
