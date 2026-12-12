// Plays King of the Hill and Hot Potato sounds by watching the arena match: hits, knockouts,
// Eraser shields, item pickups, potato passes and the final result.

using System.Collections.Generic;
using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Items;
using Escape4Now.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Escape4Now.Audio
{
    //Online guests receive health, shields, items and the potato holder from the host,
    //so watching for changes plays the same sounds in local, online and tutorial matches.
    public sealed class ArenaSoundCues : MonoBehaviour
    {
        //Nothing plays this soon after a scene loads or a round starts, in seconds.
        private const float QuietStart = 0.5f;
        //Online, the winner arrives just after the end of the match, so the result waits this long.
        private const float ResultWait = 0.3f;

        //What was last seen for one player, to notice changes.
        private sealed class Seen
        {
            //What a player had last frame, to tell what changed.
            public int health, shields, item;
            public bool alive;
            //Dashes so far, to hear each new one.
            public int dashes;
        }

        //The one copy kept between scenes.
        private static ArenaSoundCues instance;
        //Last frame's state for each player in the match.
        private readonly Dictionary<ArenaParticipant, Seen> seen = new Dictionary<ArenaParticipant, Seen>();
        //The match being watched, and the time before which nothing plays while it sets up.
        private ArenaMatch match;
        private float quietUntil;
        //Whether the round was running last frame, and who held the potato.
        private bool playing;
        private ArenaParticipant holder;
        //When to play the win or lose jingle, or -1 when none is waiting.
        private float resultAt = -1f;

        //Created once when the game starts and kept between scenes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var watcher = new GameObject("Arena Sound Cues");
            DontDestroyOnLoad(watcher);
            instance = watcher.AddComponent<ArenaSoundCues>();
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
            match = null;
            seen.Clear();
            holder = null;
            playing = false;
            resultAt = -1f;
            quietUntil = Time.unscaledTime + QuietStart;
        }

        //Each frame, compares the match with last frame and plays a sound for each change.
        private void LateUpdate()
        {
            if (match == null)
            {
                match = GameMode.Current as ArenaMatch;
                if (match == null) return;
            }

            //A new round starts quietly, so players appearing with full health make no sound.
            if (match.Playing && !playing)
            {
                seen.Clear();
                holder = null;
                quietUntil = Time.unscaledTime + QuietStart;
            }
            if (!match.Playing && playing && !string.IsNullOrEmpty(match.Result))
                resultAt = Time.unscaledTime + ResultWait;
            playing = match.Playing;

            bool quiet = Time.unscaledTime < quietUntil || !match.Playing || match.Paused;
            foreach (var player in match.Players)
                WatchPlayer(player, quiet);
            WatchPotato(quiet);

            if (resultAt >= 0f && Time.unscaledTime >= resultAt)
            {
                resultAt = -1f;
                GameSfx.Play(LocalPlayerWon() ? "Win" : MatchSoundCues.LoseJingle());
            }
        }

        //Hits, blocked hits, knockouts, shields, pickups and dashes for one player.
        private void WatchPlayer(ArenaParticipant player, bool quiet)
        {
            if (player == null || player.Character == null) return;
            bool first = !seen.TryGetValue(player, out var was);
            if (first)
            {
                was = new Seen();
                seen.Add(player, was);
            }
            int health = player.Character.Health;
            int shields = player.EraserBlocksRemaining;
            int item = ItemType(player);
            bool alive = player.Alive;
            int dashes = player.DashCount;

            if (!first && !quiet)
            {
                if (alive && health < was.health) GameSfx.Play("Hurt", pitchVariety: 0.06f);
                else if (alive && shields < was.shields) GameSfx.Play("Shield Block");
                if (!alive && was.alive) GameSfx.Play("Knocked Out");
                if (shields > was.shields) GameSfx.Play("Eraser Shield");
                if (item >= 0 && item != was.item) GameSfx.Play("Item Found");
                //A whoosh for each Hot Potato dash. It only counts dashes that happen, not presses during the cooldown.
                if (dashes > was.dashes) GameSfx.Play("Dash", pitchVariety: 0.08f);
            }
            was.health = health;
            was.shields = shields;
            was.item = item;
            was.alive = alive;
            was.dashes = dashes;
        }

        //The King of the Hill item a player carries, the same way the health rows read it, or -1.
        private static int ItemType(ArenaParticipant player)
        {
            if (player.Match.Replica) return player.OnlineItemType;
            var inventory = player.GetComponent<PlayerInventory>();
            return inventory != null && inventory.Items.Count > 0 && inventory.Items[0] is FreeForAllItem item
                ? (int)item.ItemType : -1;
        }

        //A boing each time the potato changes hands. The explosion plays where it is shown.
        private void WatchPotato(bool quiet)
        {
            if (!(match is HotPotatoController potato)) return;
            var now = potato.Holder;
            if (now != null && holder != null && now != holder && !quiet) GameSfx.Play("Potato Pass", pitchVariety: 0.08f);
            holder = now;
        }

        //Online: this computer's player won. Local: a person, not a bot, won.
        private bool LocalPlayerWon()
        {
            int winner = match.WinnerSlot;
            if (winner < 0) return false;
            var lan = LanMultiplayerSession.Instance;
            if (match.Online && lan != null && lan.LocalPlayerIndex >= 0) return winner == lan.LocalPlayerIndex;
            foreach (var player in match.Players)
                if (player != null && player.Slot == winner) return !player.IsBot;
            return false;
        }
    }
}
