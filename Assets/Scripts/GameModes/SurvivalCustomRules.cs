using System;
using System.Linq;
using Escape4Now.Map;
using UnityEngine;

namespace Escape4Now.GameModes
{
    // A Survival match the players set up themselves on the Options page: the match time, which events can
    // happen, how many different ones, and extra puzzles the team must solve.
    // Saved on this computer. Online, the room uses the host's rules, the same way difficulty works.
    [Serializable]
    public sealed class SurvivalCustomRules : CustomMatchRules
    {
        public const int MaxExtraTasks = 3;
        // Open Gate has no effect yet, so it is never offered.
        private static readonly int[] Choices = ((SurvivalEventType[])Enum.GetValues(typeof(SurvivalEventType)))
            .Where(type => type != SurvivalEventType.OpenGate).Select(type => (int)type).ToArray();

        private const string SaveKey = "E4N_Survival_Custom";

        // Puzzles added on top of the usual number for this many survivors.
        public int extraTasks;

        public SurvivalCustomRules() { timerSeconds = 600; }

        public override int MaxTimerSeconds => 1800;
        public override int[] EventChoices => Choices;
        // The count is how many different events the match picks, so it can't be more than are ticked.
        public override int EventLimit => AllowedEventKinds;
        // Survival's events can happen more than once, as in a normal match, so there is no repeats choice.
        public override bool HasRepeatChoice => false;
        public override string DuplicatesLabel => "Events can happen more than once, as in a normal match.";
        public override string EventLabel(int type) => Spaced(((SurvivalEventType)type).ToString());
        public override string EventInfo(int type)
        {
            switch ((SurvivalEventType)type)
            {
                case SurvivalEventType.LuckyRoll: return "Keep the higher of two dice next turn.";
                case SurvivalEventType.AdrenalineRush: return "Gain 2 moves right away.";
                case SurvivalEventType.SecondChance: return "Blocks the next harmful event that hits only you.";
                case SurvivalEventType.TrackBoost: return "Gain 2 moves when you cross it on the running track.";
                case SurvivalEventType.EnergyDrink: return "A pickup that gives 2 extra moves next turn.";
                case SurvivalEventType.Trip: return "Lose all your remaining moves this turn.";
                case SurvivalEventType.Exhausted: return "Lose 2 moves next turn.";
                case SurvivalEventType.BadRoll: return "Keep the lower of two dice next turn.";
                case SurvivalEventType.Freeze: return "You miss your next turn.";
                case SurvivalEventType.PoolsideSlip: return "The wet pool deck can make you slip and lose 2 moves.";
                case SurvivalEventType.Mud: return "Muddy ground costs extra moves to cross.";
                case SurvivalEventType.Warp: return "Teleports you to a safe spot. You keep unused moves.";
                case SurvivalEventType.AreaSwitch: return "Teleports you to another part of the campus.";
                case SurvivalEventType.RandomEvent: return "Picks one of several effects at random.";
                case SurvivalEventType.LocationSwitch: return "Survivors swap positions.";
                case SurvivalEventType.FallenBranch: return "A branch blocks a spot for a while.";
                case SurvivalEventType.Blackout: return "Darkens the map for a few turns.";
                case SurvivalEventType.RainStorm: return "Rain lowers every roll by 1 while it lasts.";
                case SurvivalEventType.SchoolBell: return "Every survivor still playing gets +1 move next turn.";
                case SurvivalEventType.Sprinklers: return "Sprays water, and wet ground costs extra moves.";
                case SurvivalEventType.LocationShuffle: return "At a set time, survivors swap positions.";
                case SurvivalEventType.CarAlarm: return "Pulls a computer Monster toward a noisy car. A player Monster can ignore it.";
                default: return "";
            }
        }

        public static SurvivalCustomRules Local => CustomRulesStore<SurvivalCustomRules>.Local(SaveKey);
        public static SurvivalCustomRules Current => CustomRulesStore<SurvivalCustomRules>.Current(SaveKey);
        // True while a Survival match should use the Custom rules instead of the difficulty values.
        public static bool InPlay => Current.enabled && GameMode.Current is SurvivalModeController;

        public static void SaveLocal() => CustomRulesStore<SurvivalCustomRules>.Save(SaveKey);
        public static void SetRoom(object owner, SurvivalCustomRules rules) => CustomRulesStore<SurvivalCustomRules>.SetRoom(owner, rules, SaveKey);
        public static void ApplyRoom(SurvivalCustomRules rules) => CustomRulesStore<SurvivalCustomRules>.ApplyRoom(rules);
        public static void ClearRoom(object owner) => CustomRulesStore<SurvivalCustomRules>.ClearRoom(owner);

        public SurvivalCustomRules Copy() => (SurvivalCustomRules)CopyRules();

        public override void Clamp()
        {
            base.Clamp();
            extraTasks = Mathf.Clamp(extraTasks, 0, MaxExtraTasks);
        }
    }
}
