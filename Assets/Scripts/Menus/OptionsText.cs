using Escape4Now.GameModes;
using UnityEngine;

namespace Escape4Now.Menus
{
    // Every piece of wording on the Options and Custom pages, kept in one place.
    // The local pages (drawn with IMGUI) and the online page (built from uGUI) both read from here,
    // so the same mode says exactly the same thing whether it is played locally or online.
    public static class OptionsText
    {
        public enum Mode { Race, Survival, Hill, Potato }

        public const string DifficultyIntro = "Pick how tough the match is. Normal keeps the standard rules.";

        // Shown under the event list on a Custom page when no event is being pointed at.
        public const string NoEvents = "No events are picked, so the match has none.";

        public const string ItemsNote = "The key is never duplicated and is not counted here. Special-room rewards are part of this number.";
        public const string TasksNote = "Puzzles the team must solve on top of the usual number before the exits unlock.\n\n"
            + "The usual number depends on how many survivors are playing.\n\n"
            + "Each puzzle type only counts once, so the extra tasks stop where the game runs out of different puzzles.";

        // "5:00" for 300 seconds.
        public static string Clock(float seconds)
        {
            int t = Mathf.RoundToInt(seconds);
            return t / 60 + ":" + (t % 60).ToString("00");
        }

        public static Mode ModeOf(CustomMatchRules rules)
            => rules is SurvivalCustomRules ? Mode.Survival : rules is HillCustomRules ? Mode.Hill : rules is PotatoCustomRules ? Mode.Potato : Mode.Race;

        // ---- Difficulty cards ----

        // The line under a difficulty card's name.
        public static string TimerHeading(float seconds) => "MATCH TIMER " + Clock(seconds);
        public static string HillHeading(int score, float respawnSeconds) => score + " POINTS · " + respawnSeconds.ToString("0.#") + "s RESPAWN";
        public static string PotatoHeading(float roundSeconds) => roundSeconds.ToString("0.#") + "s ROUNDS";

        // The short description on a difficulty card. level is 0 Easy, 1 Normal, 2 Hard.
        public static string DifficultyBlurb(Mode mode, int level)
        {
            switch (mode)
            {
                case Mode.Survival:
                    return level == 0 ? "Extra time to solve the puzzles and reach an exit. A good pick for learning the map."
                        : level == 2 ? "Much less time. Rush the puzzles and run for the exit before the clock hits zero."
                        : "The standard rules. Solve the puzzles, unlock the exits, and escape before time runs out.";
                case Mode.Hill:
                    return level == 0 ? "A short race to the score and a quick respawn. Matches end fast and mistakes cost little."
                        : level == 2 ? "A long fight to the score and a slow respawn. Holding the hill matters and mistakes hurt."
                        : "The standard rules. Hold the hill, score points, and win at the target score.";
                case Mode.Potato:
                    return level == 0 ? "More time to pass the potato on before it explodes. A good pick for learning the arena."
                        : level == 2 ? "The potato explodes fast. Every pass counts and there is almost no time to think."
                        : "The standard rules. Keep the potato moving and don't be holding it when it goes off.";
                default:
                    return level == 0 ? "Extra time to find the hidden key and reach the exit. A good pick for learning the map."
                        : level == 2 ? "Much less time to search. Grab the key fast and get out before the clock hits zero."
                        : "The standard rules. Find the key, battle for it, and carry it to the exit first.";
            }
        }

        // The RULES box under the cards. hillSeconds is how long the hill stays in one spot. custom is the
        // mode's Custom rules when Custom is picked, so a King of the Hill match won on time says so.
        public static string Rules(Mode mode, float hillSeconds = 0f, CustomMatchRules custom = null)
        {
            switch (mode)
            {
                case Mode.Survival:
                    return "Solve puzzles as a team to unlock the exits. Each survivor escapes on their own. If time runs out before you escape, you lose. Don't get caught.";
                case Mode.Hill:
                    return "Stay on the hill to score points. The hill moves every " + hillSeconds.ToString("0.#") + " seconds. "
                        + (custom is HillCustomRules { enabled: true, winByTime: true }
                            ? "Whoever has the most points when the timer runs out wins. A tie goes to overtime, and eliminated players respawn after a short delay."
                            : "The first player to the target score wins, and eliminated players respawn after a short delay.");
                case Mode.Potato:
                    return "Pass the potato before it explodes. Whoever is holding it when the timer ends is eliminated. Last player standing wins.";
                default:
                    return "One key is hidden in a locker. Find it, battle for it, and carry it through the EXIT first. Beat the clock.";
            }
        }

        // ---- Custom card ----

        // The line under CUSTOM, in the same place as a difficulty card's timer or score.
        public static string CustomHeading(CustomMatchRules rules)
            => rules is HillCustomRules hill ? hill.WinSummary
            : rules is PotatoCustomRules potato ? potato.RoundSummary
            : TimerHeading(rules.timerSeconds);

        // What the Custom card says about the current Custom rules.
        public static string CustomSummary(CustomMatchRules rules)
        {
            string events = Count(rules.EventTarget, "event", "events");
            switch (rules)
            {
                case SurvivalCustomRules survival:
                    return events + (survival.extraTasks > 0 ? " and " + Count(survival.extraTasks, "extra task", "extra tasks") : ", no extra tasks")
                        + ". Pick it to choose your own events, tasks and timer.";
                case HillCustomRules _:
                    return events + ". Pick it to choose your own events and how the match is won.";
                case PotatoCustomRules _:
                    return events + ". Pick it to choose your own events and how long the potato lasts.";
                case RaceCustomRules race:
                    return events + ", " + Count(race.ItemTarget, "item", "items") + " and one key. Pick it to choose your own events, items and timer.";
                default:
                    return events + ".";
            }
        }

        // ---- Custom page ----

        public static string CustomTitle(CustomMatchRules rules)
        {
            switch (ModeOf(rules))
            {
                case Mode.Survival: return "CUSTOM SURVIVAL";
                case Mode.Hill: return "CUSTOM KING OF THE HILL";
                case Mode.Potato: return "CUSTOM HOT POTATO";
                default: return "CUSTOM RACE";
            }
        }

        // The line under the Custom page's title.
        public static string CustomIntro(CustomMatchRules rules)
        {
            switch (ModeOf(rules))
            {
                case Mode.Survival: return "Set up your own match: the timer, which events can happen, and extra puzzles to solve.";
                case Mode.Hill: return "Set up your own match: how it is won and which gym events can happen.";
                case Mode.Potato: return "Set up your own match: how long the potato lasts and which auditorium events can happen.";
                default: return "Set up your own match: the timer, the events and the items. There is always exactly one key to find.";
            }
        }

        // Race and Survival's MATCH TIMER box. normalSeconds is Normal's time, or a negative number if unknown.
        public static string TimerNote(CustomMatchRules rules, float normalSeconds)
            => "From " + Clock(CustomMatchRules.MinTimerSeconds) + " to " + Clock(rules.MaxTimerSeconds) + ", in " + CustomMatchRules.TimerStep + " second steps."
            + (normalSeconds > 0f ? " Normal is " + Clock(normalSeconds) + "." : "")
            + "\n\nWins in a Custom match still count, but their times are not saved as fastest times.";

        // King of the Hill's HOW TO WIN box, for whichever way of winning is picked. normalScore is Normal's
        // target, or a negative number if unknown.
        public static string WinNote(HillCustomRules rules, int normalScore)
            => (rules.winByTime
                ? "Whoever has the most points when the timer runs out wins. If the top players are tied, overtime goes on until one of them scores.\n\n"
                    + "From " + Clock(CustomMatchRules.MinTimerSeconds) + " to " + Clock(rules.MaxTimerSeconds) + ", in " + CustomMatchRules.TimerStep + " second steps."
                : "The first player to this score wins.\n\nFrom " + HillCustomRules.MinScore + " to " + HillCustomRules.MaxScore + ", in steps of " + HillCustomRules.ScoreStep + "."
                    + (normalScore > 0 ? " Normal is " + normalScore + "." : ""))
            + "\n\nPlayers respawn as quickly as on Normal.";

        // King of the Hill's HILL MOVES EVERY stepper value and note.
        public static string HillMoveValue(HillCustomRules rules) => rules.hillSeconds + " SEC";
        public static string HillMoveNote(float normalSeconds)
            => "From " + HillCustomRules.MinHillSeconds + " to " + HillCustomRules.MaxHillSeconds
            + " seconds." + (normalSeconds > 0f ? " Normal is " + normalSeconds.ToString("0.#") + "s." : "");

        // The value in King of the Hill's stepper: the target score, or the match timer.
        public static string WinValue(HillCustomRules rules) => rules.winByTime ? Clock(rules.timerSeconds) : rules.scoreToWin + " PTS";

        // Hot Potato's POTATO TIMER box. normalSeconds is Normal's round length, or a negative number if unknown.
        public static string RoundNote(float normalSeconds)
            => "How long the potato lasts each round before it explodes. Whoever is holding it then is eliminated.\n\n"
            + "From " + PotatoCustomRules.MinRoundSeconds + " to " + PotatoCustomRules.MaxRoundSeconds + " seconds, in steps of " + PotatoCustomRules.RoundStep + "."
            + (normalSeconds > 0f ? " Normal is " + normalSeconds.ToString("0.#") + "s." : "");

        public static string RoundValue(PotatoCustomRules rules) => rules.roundSeconds + "s";

        // Race events sit on the map's tiles; the other modes' events happen during the match.
        public static string EventsHeading(CustomMatchRules rules) => rules is RaceCustomRules ? "WHICH EVENTS CAN APPEAR" : "WHICH EVENTS CAN HAPPEN";

        // The line under the event list: what the pointed-at event does, or how events are chosen.
        public static string EventNote(CustomMatchRules rules, int pointed)
        {
            if (pointed >= 0) return rules.EventLabel(pointed).ToUpperInvariant() + ": " + rules.EventInfo(pointed);
            if (rules.AllowedEventKinds == 0) return NoEvents;
            return rules is RaceCustomRules
                ? "Events need free, safe tiles, so a crowded map may fit fewer. Point at an i to see what an event does."
                : "Events are picked at random from the ticked ones. Point at an i to see what an event does.";
        }

        private static string Count(int count, string one, string many) => count + " " + (count == 1 ? one : many);
    }
}
