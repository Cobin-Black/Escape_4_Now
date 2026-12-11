using System;
using Escape4Now.Arena;
using UnityEngine;

namespace Escape4Now.GameModes
{
    // A Hot Potato match the players set up themselves on the Options page: which auditorium events can happen,
    // how many different ones, and how long the potato lasts each round before it explodes.
    // Saved on this computer. Online, the room uses the host's rules, the same way difficulty works.
    // Hot Potato has no match timer, so the shared timerSeconds is not used; roundSeconds is its timer.
    [Serializable]
    public sealed class PotatoCustomRules : CustomMatchRules
    {
        public const int MinRoundSeconds = 10, MaxRoundSeconds = 60, RoundStep = 5;
        private static readonly int[] Choices =
        {
            (int)ArenaEventKind.Spotlight, (int)ArenaEventKind.CurtainDrop, (int)ArenaEventKind.Blackout,
            (int)ArenaEventKind.SeatBlock, (int)ArenaEventKind.SoundBlast, (int)ArenaEventKind.PlayerSwap,
            (int)ArenaEventKind.PotatoShuffle, (int)ArenaEventKind.ExtraTime, (int)ArenaEventKind.TimeCut,
            (int)ArenaEventKind.FallingProp, (int)ArenaEventKind.MovingStageLights
        };

        private const string SaveKey = "E4N_Potato_Custom";

        // Seconds the potato lasts each round, the same as the difficulty cards' "25s ROUNDS".
        public int roundSeconds = 25;
        public PotatoCustomRules() { eventDuplicates = true; }

        public override int MaxTimerSeconds => 300;
        public override int[] EventChoices => Choices;
        // The count is how many different events the match picks, so it can't be more than are ticked.
        public override int EventLimit => AllowedEventKinds;
        // Ticked, each chosen event can happen again later in the match; unticked, each happens once.
        public override string DuplicatesLabel => "Allow duplicates (the same event can appear more than once)";
        public override string EventLabel(int type) => Spaced(((ArenaEventKind)type).ToString());
        public override string EventInfo(int type)
        {
            switch ((ArenaEventKind)type)
            {
                case ArenaEventKind.Spotlight: return "Follows the potato holder and makes them move 20% faster.";
                case ArenaEventKind.CurtainDrop: return "A curtain blocks a stage route for a while.";
                case ArenaEventKind.Blackout: return "Darkens the auditorium for a while.";
                case ArenaEventKind.SeatBlock: return "Adds a seat obstacle beside the seating for a while.";
                case ArenaEventKind.SoundBlast: return "Pushes nearby players away.";
                case ArenaEventKind.PlayerSwap: return "Two players swap positions.";
                case ArenaEventKind.PotatoShuffle: return "Gives the potato to another random living player.";
                case ArenaEventKind.ExtraTime: return "Adds 3 seconds to the potato timer.";
                case ArenaEventKind.TimeCut: return "Takes up to 2 seconds off the potato timer, leaving at least 3.";
                case ArenaEventKind.FallingProp: return "A prop drops and blocks a spot for a while.";
                case ArenaEventKind.MovingStageLights: return "Moving circles of light slow down players inside them.";
                default: return "";
            }
        }

        public static PotatoCustomRules Local => CustomRulesStore<PotatoCustomRules>.Local(SaveKey);
        public static PotatoCustomRules Current => CustomRulesStore<PotatoCustomRules>.Current(SaveKey);
        // True while a Hot Potato match should use the Custom rules instead of the difficulty values.
        public static bool InPlay => Current.enabled && GameMode.Current is HotPotatoController;

        public static void SaveLocal() => CustomRulesStore<PotatoCustomRules>.Save(SaveKey);
        public static void SetRoom(object owner, PotatoCustomRules rules) => CustomRulesStore<PotatoCustomRules>.SetRoom(owner, rules, SaveKey);
        public static void ApplyRoom(PotatoCustomRules rules) => CustomRulesStore<PotatoCustomRules>.ApplyRoom(rules);
        public static void ClearRoom(object owner) => CustomRulesStore<PotatoCustomRules>.ClearRoom(owner);

        public PotatoCustomRules Copy() => (PotatoCustomRules)CopyRules();

        public override void Clamp()
        {
            base.Clamp();
            roundSeconds = Mathf.Clamp(Mathf.RoundToInt(roundSeconds / (float)RoundStep) * RoundStep, MinRoundSeconds, MaxRoundSeconds);
        }

        // How the Options page describes the timer, such as "25s ROUNDS".
        public string RoundSummary => roundSeconds + "s ROUNDS";
    }
}
