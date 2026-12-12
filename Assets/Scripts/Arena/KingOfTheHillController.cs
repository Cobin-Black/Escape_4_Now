
using Escape4Now.GameModes;
using UnityEngine;
using Escape4Now.Items;
using System.Collections.Generic;

namespace Escape4Now.Arena
{
    // King of the Hill manages scoring, hill control, and respawning.
    public sealed class KingOfTheHillController : ArenaMatch
    {
        [Header("King of the Hill Rules")]
        [SerializeField, TextArea]
        private string objective = "Control the moving hill and reach the score target first.";

        [SerializeField, Tooltip("Points to win on Normal.")] private int scoreToWin = 100;
        [SerializeField, Min(1f), Tooltip("Seconds before the hill moves (Normal and default Custom). Custom matches can change it on the Options page.")] private float hillDuration = 20f;
        [SerializeField, Tooltip("Respawn wait on Normal, in seconds.")] private float respawnDuration = 10f;

        [Header("Difficulty (Options page)")]
        [SerializeField, Min(1), Tooltip("Points to win on Easy.")] private int easyScoreToWin = 50;
        [SerializeField, Min(1), Tooltip("Points to win on Hard.")] private int hardScoreToWin = 150;
        [SerializeField, Min(0), Tooltip("Respawn wait on Easy, in seconds.")] private float easyRespawnSeconds = 5f;
        [SerializeField, Min(0), Tooltip("Respawn wait on Hard, in seconds.")] private float hardRespawnSeconds = 15f;

        [Header("Item Spawning")]
        [SerializeField] private FreeForAllItemSpawner itemSpawner;

        [Header("Hill")]
        [SerializeField] private KingOfTheHillZone hillPrefab;

        private KingOfTheHillZone activeHill;
        private float hillTimer;
        private readonly Dictionary<ArenaParticipant, int> scores = new();
        private readonly Dictionary<ArenaParticipant, float> scoringTimers = new();
        private readonly Dictionary<ArenaParticipant, float> respawnTimers = new();

        // Temporarily retain the existing enum value until we update GameModeType.
        public override GameModeType Type => GameModeType.FreeForAll;
        
        // The Options page shows these same values, so what players pick is what they get.
        public int ScoreToWinFor(int level) => ModeOptions.PickForDifficulty(level, easyScoreToWin, scoreToWin, hardScoreToWin);
        // Respawn wait for a difficulty. 0 = Easy, 1 = Normal, 2 = Hard.
        public float RespawnSecondsFor(int level) => ModeOptions.PickForDifficulty(level, easyRespawnSeconds, respawnDuration, hardRespawnSeconds);
        // How long the hill stays in one spot. The Options page shows this too.
        public float HillSeconds => TutorialHillSeconds > 0f ? TutorialHillSeconds : HillCustomRules.InPlay ? HillCustomRules.Current.hillSeconds : hillDuration;
        // The Inspector value, which Normal and the difficulty cards use.
        public float NormalHillSeconds => hillDuration;
        // Tutorials: score target and hill interval overrides (0 = use the normal rules).
        public int TutorialScoreToWin { get; set; }
        public float TutorialHillSeconds { get; set; }
        // Tutorials: when true the match starts without floor items, and the hill can be held back.
        public bool TutorialSkipItems { get; set; }
        public bool TutorialHideHill { get; set; }
        // Points to win: a Custom match's own target, otherwise the current difficulty's. Online this is the host's pick.
        public int ScoreToWin => TutorialScoreToWin > 0 ? TutorialScoreToWin : HillCustomRules.InPlay && !HillCustomRules.Current.winByTime
            ? HillCustomRules.Current.scoreToWin : ScoreToWinFor(ModeOptions.GetDifficulty());
        // Respawn wait for this match. A Custom match uses Normal's.
        public float RespawnSeconds => RespawnSecondsFor(HillCustomRules.InPlay ? 1 : ModeOptions.GetDifficulty());
        public override CustomMatchRules CustomRules => HillCustomRules.InPlay ? HillCustomRules.Current : null;

        // A Custom match can be won on time: the clock runs down and the most points wins.
        // If the top players are tied, play goes on until one of them scores again (overtime).
        public bool WinsOnTime => TutorialScoreToWin <= 0 && HillCustomRules.InPlay && HillCustomRules.Current.winByTime;
        public float TimeLeft => timeLeft;
        public bool Overtime => WinsOnTime && timeLeft <= 0f;
        private float timeLeft;

        // Guests show the host's clock.
        public void ApplyOnlineTime(float seconds) => timeLeft = Mathf.Max(0f, seconds);

        public override string Objective => objective;

        public Vector2? HillCenter => activeHill != null ? activeHill.Center : null;
        public FreeForAllItemSpawner Items => itemSpawner;
        // Used by ArenaBotController to find the hill and the items lying on the floor.
        public KingOfTheHillZone ActiveHill => activeHill;
        public FreeForAllItemSpawner ItemSpawner => itemSpawner;

        // Guests show host results with the same hill prefab and scoreboard.
        public void ApplyOnlineHill(bool active, Vector2 center)
        {
            if (!active || hillPrefab == null) return;
            if (activeHill == null)
            {
                activeHill = Instantiate(hillPrefab, transform);
                activeHill.Initialize(Map, center);
            }
            else if (activeHill.Center != center)
                activeHill.SetOnlineCenter(center);
        }

        // Copy the host's score and respawn countdown into the existing player display.
        public void ApplyOnlineScore(ArenaParticipant player, int score, int respawn)
        {
            scores[player] = score;
            player.UpdateScoreLabel(score);
            if (respawn > 0) respawnTimers[player] = respawn;
            else respawnTimers.Remove(player);
        }

        // Spawn the existing arena items.
        protected override void BeginRules()
        {
            scores.Clear();
            scoringTimers.Clear();
            respawnTimers.Clear();

            foreach (ArenaParticipant participant in Players)
            {
                scores[participant] = 0;
                scoringTimers[participant] = 0f;
            }
            timeLeft = WinsOnTime ? HillCustomRules.Current.timerSeconds : 0f;

            if (itemSpawner != null && !TutorialSkipItems)
                itemSpawner.SpawnItems(this);

            if (activeHill != null)
                Destroy(activeHill.gameObject);

            activeHill = null;

            if (hillPrefab != null)
            {
                activeHill = Instantiate(hillPrefab, transform);
                activeHill.Initialize(Map);
                hillTimer = HillSeconds;
            }
        }

        // Start the respawn countdown when a player is eliminated.
        protected override void ParticipantEliminated(ArenaParticipant player)
        {
            respawnTimers[player] = RespawnSeconds;
            scoringTimers[player] = 0f;

            var inventory = player.GetComponent<PlayerInventory>();

            if (inventory != null)
                inventory.ClearArenaInventory();
        }

        public int GetScore(ArenaParticipant player)
        {
            return scores.TryGetValue(player, out int score) ? score : 0;
        }

        // Places after the winner go by points, since knocked-out players come back here.
        protected override float StandingScore(ArenaParticipant player) => GetScore(player);

        // Each player's points next to their place on the result screen.
        public override string StandingDetail(ArenaParticipant player)
        {
            int score = GetScore(player);
            return score + (score == 1 ? " point" : " points");
        }

        // Get the remaining respawn time for a player.
        public int GetRespawnSeconds(ArenaParticipant player)
        {
            if (respawnTimers.TryGetValue(player, out float remaining))
                return Mathf.CeilToInt(remaining);

            return 0;
        }

        // Count down eliminated players and respawn them.
        private void UpdateRespawns(float dt)
        {
            foreach (ArenaParticipant player in Players)
            {
                if (!respawnTimers.TryGetValue(player, out float remaining))
                    continue;

                remaining -= dt;

                if (remaining > 0f)
                {
                    respawnTimers[player] = remaining;
                    continue;
                }

                if (!TryFindRespawnPosition(player, out Vector2 spawnPosition))
                {
                    respawnTimers[player] = 1f;
                    continue;
                }

                player.Respawn(spawnPosition);
                respawnTimers.Remove(player);
            }
        }

        // Find a random valid respawn location.
        private bool TryFindRespawnPosition(ArenaParticipant player, out Vector2 position)
        {
            List<Vector2Int> validPositions = new List<Vector2Int>();

            for (int x = 0; x < Map.Layout.Width; x++)
            {
                for (int y = 0; y < Map.Layout.Height; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);

                    if (!Map.Layout.Walkable(cell))
                        continue;

                    if (!CanOccupy(player, cell))
                        continue;

                    validPositions.Add(cell);
                }
            }

            if (validPositions.Count == 0)
            {
                position = Vector2.zero;
                return false;
            }

            position = validPositions[Map.Random.Next(validPositions.Count)];
            return true;
        }

        // Time is up: the single highest score wins. A tie keeps the match going until the tie breaks.
        private bool TryEndOnTime()
        {
            ArenaParticipant leader = null;
            int best = -1;
            bool tied = false;
            foreach (ArenaParticipant participant in Players)
            {
                int score = GetScore(participant);
                if (score > best) { best = score; leader = participant; tied = false; }
                else if (score == best) tied = true;
            }
            if (leader == null || tied) return false;
            EndMatch(leader.name + " wins King of the Hill with " + best + (best == 1 ? " point!" : " points!"), leader);
            return true;
        }

        // Allow players to continue using their existing items.
        protected override void Tick(float dt)
        {
            UpdateRespawns(dt);
            if (WinsOnTime)
            {
                timeLeft = Mathf.Max(0f, timeLeft - dt);
                if (timeLeft <= 0f && TryEndOnTime()) return;
            }

            // The Input System's Attack action uses the held item (ruler swing, spit ball, ...).
            foreach (ArenaParticipant participant in Players)
            {
                if (!participant.Alive || !participant.UseItemPressed)
                    continue;

                var inventory = participant.GetComponent<PlayerInventory>();

                if (inventory != null)
                    inventory.UseFirstItem();
            }

            // Tutorials keep the hill hidden (and not scoring) until its lesson.
            if (activeHill != null && activeHill.gameObject.activeSelf == TutorialHideHill)
                activeHill.gameObject.SetActive(!TutorialHideHill);
            if (TutorialHideHill)
                return;

            if (activeHill == null)
                return;

            // Award one point for every full second inside the hill.
            foreach (ArenaParticipant participant in Players)
            {
                if (!activeHill.Contains(participant))
                {
                    scoringTimers[participant] = 0f;
                    continue;
                }

                scoringTimers[participant] += dt;

                while (scoringTimers[participant] >= 1f)
                {
                    scoringTimers[participant] -= 1f;
                    scores[participant]++;

                    participant.UpdateScoreLabel(scores[participant]);

                    Debug.Log(participant.name + " Score: " + scores[participant]);

                    // Use the difficulty's target, the same number the HUD shows, not the Inspector value.
                    // A match won on time has no target; the clock decides it instead.
                    if (!WinsOnTime && scores[participant] >= ScoreToWin)
                    {
                        EndMatch(participant.name + " wins King of the Hill!", participant);
                        return;
                    }
                }
            }

            // Relocate the hill every HillSeconds.
            hillTimer -= dt;

            if (hillTimer <= 0)
            {
                activeHill.Relocate();
                hillTimer = HillSeconds;

                // Reset partial scoring progress after relocation.
                foreach (ArenaParticipant participant in Players)
                    scoringTimers[participant] = 0f;
            }
        }
    }
}
