// Plays Race and Survival sounds by watching what changes during a match: dice rolls, keys, hits,
// escapes, events, finished tasks, the Monster's turn and the final result.

using System.Collections.Generic;
using Escape4Now.GameModes;
using Escape4Now.Items;
using Escape4Now.Map;
using Escape4Now.Multiplayer;
using Escape4Now.Player;
using Escape4Now.TurnSystem;
using Escape4Now.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Escape4Now.Audio
{
    //Watching the match instead of the rules means the same sounds play in local, online and tutorial
    //matches: online guests receive the host's dice, health, keys and messages, and this sees them change.
    public sealed class MatchSoundCues : MonoBehaviour
    {
        //Nothing plays this soon after a scene loads, in seconds, so setting up the match is silent.
        private const float QuietStart = 0.5f;
        //How close a survivor must be, in tiles, for the Monster's "!" when its turn starts.
        private const int AlertDistance = 4;
        //One loss in this many plays the sad sax instead of the normal jingle.
        private const int SadSaxChance = 8;

        //What was last seen for one player, to notice changes.
        private sealed class Seen
        {
            //What a player had last frame, to tell what changed.
            public bool rolling, hasKey, escaped, dead;
            public int health;
            //Sixes in a row for the jackpot.
            public int sixes;
        }

        //The one copy kept between scenes.
        private static MatchSoundCues instance;
        //Last frame's state for each player in the match.
        private readonly Dictionary<PlayerCharacter, Seen> seen = new Dictionary<PlayerCharacter, Seen>();
        //The match being watched and when its scene loaded.
        private MatchUIContext context;
        private float sceneStart;
        //Last frame's match-wide state: over, the Monster's turn, exits open, tasks done and the event message.
        private bool finished, monsterTurn, exitsOpen;
        //Whether the Monster's die was spinning last frame.
        private bool monsterRolling;
        private int puzzles = -1;
        private string message;

        //Created once when the game starts and kept between scenes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var watcher = new GameObject("Match Sound Cues");
            DontDestroyOnLoad(watcher);
            instance = watcher.AddComponent<MatchSoundCues>();
        }

        //Starts over in every new scene.
        private void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;

        //Stops listening for scenes once this is gone.
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        //Forget the last match; the next one is found on the first frame it exists.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            context = null;
            seen.Clear();
            sceneStart = Time.unscaledTime;
            finished = monsterTurn = exitsOpen = monsterRolling = false;
            puzzles = -1;
            message = null;
        }

        //Each frame, compares the match with last frame and plays a sound for each change.
        private void LateUpdate()
        {
            if (context == null)
            {
                context = FindFirstObjectByType<MatchUIContext>();
                if (context == null) return;
            }
            bool quiet = Time.unscaledTime - sceneStart < QuietStart || !context.Playing;
            var survival = (context.Session != null ? context.Session.Mode : GameMode.Current) as SurvivalModeController;

            foreach (var player in Players())
                WatchPlayer(player, survival, quiet);
            WatchEvents(quiet);
            if (survival != null) WatchSurvival(survival, quiet);
            WatchResult(survival, quiet);
        }

        //The match's players: the session's list, or every player in a tutorial without a session.
        private IReadOnlyList<PlayerCharacter> Players()
        {
            if (context.Session != null && context.Session.Participants != null && context.Session.Participants.Count > 0)
                return context.Session.Participants;
            return FindObjectsByType<PlayerCharacter>(FindObjectsSortMode.None);
        }

        //Dice, keys, hits, deaths and escapes for one player.
        private void WatchPlayer(PlayerCharacter player, SurvivalModeController survival, bool quiet)
        {
            if (player == null) return;
            bool first = !seen.TryGetValue(player, out var was);
            if (first)
            {
                was = new Seen();
                seen.Add(player, was);
            }
            bool rolling = player.IsRollAnimating;
            bool hasKey = player.HasKey;
            int health = player.Health;
            var outcome = survival != null ? survival.OutcomeOf(player) : SurvivorOutcome.Active;
            bool escaped = survival != null ? outcome == SurvivorOutcome.Escaped : player.HasReachedExit;
            bool dead = survival != null && outcome == SurvivorOutcome.Dead;

            if (!first && !quiet)
            {
                //The rattle plays while the die spins on the HUD and the clack on the frame it shows the number.
                if (rolling && !was.rolling) DiceStart();
                if (!rolling && was.rolling)
                {
                    DiceLand();
                    CheckJackpot(player, was);
                }
                //The key has its own pickup sound from the item bar; this covers a key handed over online.
                if (hasKey && !was.hasKey) GameSfx.Play("Key Found");
                if (health < was.health && health > 0) GameSfx.Play("Hurt", pitchVariety: 0.06f);
                if (dead && !was.dead || health == 0 && was.health > 0 && survival != null) GameSfx.Play("Death");
                if (escaped && !was.escaped) GameSfx.Play("Escape");
            }
            was.rolling = rolling;
            was.hasKey = hasKey;
            was.health = health;
            was.escaped = escaped;
            was.dead = dead;
        }

        //The rattle while a die spins, for players, the Monster and the key battle.
        public static void DiceStart() => GameSfx.Play("Dice Shake", pitchVariety: 0.05f);

        //Stops the rattle and plays the clack as the die shows its number.
        public static void DiceLand()
        {
            GameSfx.Stop("Dice Shake");
            GameSfx.Play("Dice Land", pitchVariety: 0.05f);
        }

        //Easter egg: a double six on the Double Dice, or three sixes in a row, pays out like a slot machine.
        private static void CheckJackpot(PlayerCharacter player, Seen was)
        {
            bool doubleSix = player.FirstDie == 6 && player.SecondDie == 6;
            was.sixes = player.LastRoll == 6 ? was.sixes + 1 : 0;
            if (doubleSix || was.sixes >= 3)
            {
                was.sixes = 0;
                GameSfx.Play("Jackpot", delay: 0.1f);
            }
        }

        //Race events show a message such as "Sam: Warp: teleported." The event's name picks its sound.
        //Survival events have their own sounds, played where they happen.
        private void WatchEvents(bool quiet)
        {
            if (!(context.Events is MapEventController events)) return;
            string current = events.CurrentMessage;
            if (current == message) return;
            bool changed = message != null;
            message = current;
            if (!changed || quiet || string.IsNullOrEmpty(current)) return;
            GameSfx.Play(EventSound(current));
        }

        //The sound for one Race event message, or null for messages that are not events.
        private static string EventSound(string text)
        {
            if (text.Contains("Second Chance saved")) return "Shield Block";
            //Drop the player's name in front.
            int colon = text.IndexOf(": ", System.StringComparison.Ordinal);
            string body = colon >= 0 ? text.Substring(colon + 2) : text;
            bool Starts(string name) => body.StartsWith(name, System.StringComparison.Ordinal);
            if (Starts("Extra Step") || Starts("Second Chance") || Starts("Good Luck Day") || Starts("Lucky Roll")) return "Event Good";
            if (Starts("Stumble") || Starts("Bad Roll") || Starts("Freeze") || Starts("Frozen")) return "Event Bad";
            if (Starts("Location Switch") || Starts("Wrong Room") || Starts("Warp")) return "Event Teleport";
            if (Starts("Fire Drill")) return "Event Alarm";
            if (Starts("Blackout:")) return "Event Blackout";
            if (Starts("Random Event"))
            {
                if (body.Contains("higher")) return "Event Good";
                if (body.Contains("lower") || body.Contains("Freeze")) return "Event Bad";
                return "Event Teleport";
            }
            return null;
        }

        //The Monster's turn, finished tasks and the exits opening.
        private void WatchSurvival(SurvivalModeController survival, bool quiet)
        {
            var monster = context.Monster;
            bool monsterNow = monster != null && context.Turns != null && context.Turns.CurrentTurnOwner == TurnOwner.Enemy;
            if (monsterNow && !monsterTurn && !quiet)
            {
                GameSfx.Play("Monster Turn");
                AlertIfSurvivorNear(monster);
            }
            monsterTurn = monsterNow;

            //The Monster's own die, the same way as the players'.
            bool rolling = monster != null && monster.IsRolling;
            if (rolling && !monsterRolling && !quiet) DiceStart();
            if (!rolling && monsterRolling && !quiet) DiceLand();
            monsterRolling = rolling;

            int done = survival.CompletedPuzzles;
            //The player who solved it hears the puzzle's own sound first, so this comes just after.
            if (puzzles >= 0 && done > puzzles && !quiet) GameSfx.Play("Task Done", delay: 0.5f);
            puzzles = done;

            bool open = survival.ExitsUnlocked;
            if (open && !exitsOpen && !quiet) GameSfx.Play("Gates Open", delay: 0.9f);
            exitsOpen = open;
        }

        //Easter egg, a nod to stealth games: a "!" pops over the Monster when a survivor is close.
        private void AlertIfSurvivorNear(MonsterCharacter monster)
        {
            foreach (var player in Players())
            {
                if (player == null || !player.isActiveAndEnabled || player.Health <= 0) continue;
                var gap = player.GridPosition - monster.GridPosition;
                if (Mathf.Abs(gap.x) + Mathf.Abs(gap.y) > AlertDistance) continue;
                AlertMark.Show(monster.transform, context.WorldCamera);
                GameSfx.Play("Alert", delay: 0.35f);
                return;
            }
        }

        //A jingle when the match ends: the win one when one of this computer's players won.
        private void WatchResult(SurvivalModeController survival, bool quiet)
        {
            bool now = context.Finished;
            if (now && !finished && !quiet) GameSfx.Play(LocalPlayersWon(survival) ? "Win" : LoseJingle(), delay: 0.3f);
            finished = now;
        }

        //The normal lose jingle, or now and then the sad sax, as a nod to the sad trombone meme.
        public static string LoseJingle() => Random.Range(0, SadSaxChance) == 0 ? "Lose Sad" : "Lose";

        //Race: one of ours escaped. Survival: one of our survivors escaped, or, when we play the Monster
        //and nobody else here is a survivor, no survivor escaped.
        private bool LocalPlayersWon(SurvivalModeController survival)
        {
            var session = context.Session;
            var players = Players();
            var lan = LanMultiplayerSession.Instance;
            bool online = LanMultiplayerSession.Active && lan != null && lan.LocalPlayerIndex >= 0;
            int monsterSlot = -1;
            if (survival != null && session != null)
                for (int i = 0; i < 5; i++)
                    if (session.IsMonsterPlayer(i)) { monsterSlot = i; break; }

            var mine = new List<PlayerCharacter>();
            bool mineIsMonster = false;
            if (online)
            {
                int slot = lan.LocalPlayerIndex;
                if (survival != null && slot == monsterSlot) mineIsMonster = true;
                else
                {
                    //Online Survival lists survivors without the Monster's room slot.
                    int index = survival != null && monsterSlot >= 0 && slot > monsterSlot ? slot - 1 : slot;
                    if (index >= 0 && index < players.Count) mine.Add(players[index]);
                }
            }
            else
            {
                foreach (var player in players)
                    if (player != null && !player.IsBotControlled) mine.Add(player);
                if (survival != null && monsterSlot >= 0 && session != null && !session.IsBotPlayer(monsterSlot))
                    mineIsMonster = mine.Count == 0;
            }

            if (survival == null)
            {
                foreach (var player in mine) if (player.HasReachedExit) return true;
                return false;
            }
            bool anyEscaped = false;
            foreach (var player in players)
                if (player != null && survival.OutcomeOf(player) == SurvivorOutcome.Escaped) anyEscaped = true;
            if (mineIsMonster) return !anyEscaped;
            foreach (var player in mine)
                if (survival.OutcomeOf(player) == SurvivorOutcome.Escaped) return true;
            return false;
        }

        //The search sound for an obstacle: metal for lockers and cabinets, wood for desks and shelves.
        public static string SearchSound(string obstacle)
        {
            string name = (obstacle ?? "").ToLowerInvariant();
            foreach (var metal in new[] { "locker", "cabinet", "cart", "trash", "printer", "sink", "fountain", "bucket" })
                if (name.Contains(metal)) return "Search Metal";
            return "Search Wood";
        }

        //The sound for picking up an item.
        public static void ItemPicked(Item item)
        {
            if (item == null) return;
            GameSfx.Play(item is KeyItem ? "Key Found" : "Item Found");
        }

        //The sound for using an item. Each one has its own; the key is used by escaping, which has its own sound.
        public static void ItemUsed(Item item)
        {
            string sound = item switch
            {
                CustomDiceItem => "Custom Dice",
                DoubleDiceItem => "Double Dice",
                KeyStealerItem => "Key Stealer",
                EnergyDrinkItem => "Event Good",
                _ => null
            };
            GameSfx.Play(sound);
        }
    }
}
