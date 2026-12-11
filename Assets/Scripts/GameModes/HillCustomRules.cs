using System;
using Escape4Now.Arena;
using UnityEngine;

namespace Escape4Now.GameModes
{
    // A King of the Hill match the players set up themselves on the Options page: which gym events can happen,
    // how many different ones, and how the match is won. Either the first player to
    // the target score wins, or the timer runs and whoever has the most points when it hits zero wins.
    // Saved on this computer. Online, the room uses the host's rules, the same way difficulty works.
    [Serializable]
    public sealed class HillCustomRules : CustomMatchRules
    {
        public const int MinScore = 25, MaxScore = 500, ScoreStep = 25;
        // How long the hill stays in one spot before it moves, in seconds.
        public const int MinHillSeconds = 5, MaxHillSeconds = 60, HillStep = 5;
        private static readonly int[] Choices =
        {
            (int)ArenaEventKind.SlipperyFloor, (int)ArenaEventKind.BallBarrage, (int)ArenaEventKind.BleachersMove,
            (int)ArenaEventKind.LightsOut, (int)ArenaEventKind.HazardZone, (int)ArenaEventKind.FallingEquipment,
            (int)ArenaEventKind.PlayerSwap, (int)ArenaEventKind.KnockbackWave, (int)ArenaEventKind.CourtShuffle
        };

        private const string SaveKey = "E4N_Hill_Custom";

        // False: first to scoreToWin. True: most points when timerSeconds runs out.
        public bool winByTime;
        public int scoreToWin = 100;
        public int hillSeconds = 20;

        public HillCustomRules() { timerSeconds = 180; }

        public override int MaxTimerSeconds => 900;
        public override int[] EventChoices => Choices;
        // The count is how many different events the match picks, so it can't be more than are ticked.
        public override int EventLimit => AllowedEventKinds;
        // Gym events happen all through the match, so there is no repeats choice.
        public override bool HasRepeatChoice => false;
        public override string DuplicatesLabel => "Events keep happening all match, each one again after a short break.";
        public override string EventLabel(int type) => Spaced(((ArenaEventKind)type).ToString());
        public override string EventInfo(int type)
        {
            switch ((ArenaEventKind)type)
            {
                case ArenaEventKind.SlipperyFloor: return "Players slide and turn more slowly.";
                case ArenaEventKind.BallBarrage: return "Basketballs fly across an area and knock players back.";
                case ArenaEventKind.BleachersMove: return "The bleachers pull out and block nearby space for a while.";
                case ArenaEventKind.LightsOut: return "Darkens the gym for a while.";
                case ArenaEventKind.HazardZone: return "Hurts and pushes players inside the marked area.";
                case ArenaEventKind.FallingEquipment: return "Equipment drops and blocks a spot for a while.";
                case ArenaEventKind.PlayerSwap: return "Two players swap positions.";
                case ArenaEventKind.KnockbackWave: return "Pushes nearby players away.";
                case ArenaEventKind.CourtShuffle: return "Moves gym equipment to another safe spot.";
                default: return "";
            }
        }

        public static HillCustomRules Local => CustomRulesStore<HillCustomRules>.Local(SaveKey);
        public static HillCustomRules Current => CustomRulesStore<HillCustomRules>.Current(SaveKey);
        // True while a King of the Hill match should use the Custom rules instead of the difficulty values.
        public static bool InPlay => Current.enabled && GameMode.Current is KingOfTheHillController;

        public static void SaveLocal() => CustomRulesStore<HillCustomRules>.Save(SaveKey);
        public static void SetRoom(object owner, HillCustomRules rules) => CustomRulesStore<HillCustomRules>.SetRoom(owner, rules, SaveKey);
        public static void ApplyRoom(HillCustomRules rules) => CustomRulesStore<HillCustomRules>.ApplyRoom(rules);
        public static void ClearRoom(object owner) => CustomRulesStore<HillCustomRules>.ClearRoom(owner);

        public HillCustomRules Copy() => (HillCustomRules)CopyRules();

        public override void Clamp()
        {
            base.Clamp();
            scoreToWin = Mathf.Clamp(Mathf.RoundToInt(scoreToWin / (float)ScoreStep) * ScoreStep, MinScore, MaxScore);
            // Rules saved before this setting existed load as 0, which becomes the default.
            if (hillSeconds <= 0) hillSeconds = 20;
            hillSeconds = Mathf.Clamp(Mathf.RoundToInt(hillSeconds / (float)HillStep) * HillStep, MinHillSeconds, MaxHillSeconds);
        }

        // How the Options page and HUD describe the win rule, such as "FIRST TO 100" or "MOST POINTS IN 3:00".
        public string WinSummary => winByTime ? "MOST POINTS IN " + Clock(timerSeconds) : "FIRST TO " + scoreToWin;

        public static string Clock(float seconds)
        {
            int t = Mathf.CeilToInt(seconds);
            return t / 60 + ":" + (t % 60).ToString("00");
        }
    }
}
