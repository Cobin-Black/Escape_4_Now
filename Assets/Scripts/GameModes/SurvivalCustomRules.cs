using System;
using System.Linq;
using Escape4Now.Map;
using UnityEngine;

namespace Escape4Now.GameModes
{
    // A Survival match the players set up themselves on the Options page: the match time, which events can
    // happen, how many different ones, whether they can repeat, and extra puzzles the team must solve.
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
        public override string DuplicatesLabel => "Allow repeats (an event can happen more than once)";
        public override string EventLabel(int type) => Spaced(((SurvivalEventType)type).ToString());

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
