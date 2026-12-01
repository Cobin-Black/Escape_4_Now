using UnityEngine;

namespace Escape4Now.GameModes
{
    //Options a player picks in the lobby, saved on this computer.
    //A missing value means "use the Inspector value", so nothing changes until a player picks something.
    public static class ModeOptions
    {
        public const string RaceSolo = "E4N_Race_Solo";
        public const string RaceExitKey = "E4N_Race_ExitNeedsKey";
        public const string Difficulty = "E4N_Difficulty";

        public static bool GetBool(string key, bool inspectorValue)
            => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) == 1 : inspectorValue;

        public static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        //0 = Easy, 1 = Normal (uses the Inspector values), 2 = Hard.
        public static int GetDifficulty() => Mathf.Clamp(PlayerPrefs.GetInt(Difficulty, 1), 0, 2);

        public static void SetDifficulty(int level)
        {
            PlayerPrefs.SetInt(Difficulty, Mathf.Clamp(level, 0, 2));
            PlayerPrefs.Save();
        }

        //Picks the value for the current difficulty. Normal returns the Inspector value.
        public static float Pick(float easy, float inspectorValue, float hard)
        {
            int d = GetDifficulty();
            return d == 0 ? easy : d == 2 ? hard : inspectorValue;
        }

        public static int Pick(int easy, int inspectorValue, int hard)
        {
            int d = GetDifficulty();
            return d == 0 ? easy : d == 2 ? hard : inspectorValue;
        }
    }
}