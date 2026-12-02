// What the AI monster can see and remember, so it only chases survivors it could fairly know about.

using System;
using Escape4Now.Map;
using Escape4Now.Player;
using UnityEngine;

namespace Escape4Now.Bots
{
    // Inspector settings for what the AI monster sees and its warnings. A player-controlled monster doesn't use these.
    [Serializable]
    public sealed class MonsterBotSettings
    {
        [Tooltip("A player controlling the monster can see the whole map, so the AI can too and always hunts the closest survivor. Turn off to only use Detection Tiles. Blackout still limits sight.")]
        public bool seeWholeMap = true;
        [Min(1), Tooltip("How far the AI monster can see survivors, in tiles, when See Whole Map is off.")] public int detectionTiles = 10;
        [Min(1), Tooltip("How far the AI monster can see during a Blackout, in tiles.")] public int blackoutDetectionTiles = 3;
        [Min(0), Tooltip("How many monster turns it keeps searching where it last saw a survivor.")] public int memoryTurns = 2;
        [Min(0), Tooltip("Keep chasing the same survivor unless another one is at least this many tiles closer.")]
        public int targetSwitchTiles = 3;
        [Min(.1f), Tooltip("Thinking time before each AI monster move.")] public float decisionSeconds = .4f;
        [Header("Hunting")]
        [Min(0), Tooltip("Once the exits open, how much a survivor's distance to their nearest exit counts when picking who to chase. "
            + "Higher means it goes after whoever is about to escape.")]
        public float escapingPriority = 1f;
        [Min(0), Tooltip("How much each heart a survivor has left counts when picking who to chase. Higher means it goes after hurt survivors.")]
        public float healthPriority = 1f;
        [Tooltip("Once the exits open, head to the exit the target is running for when the monster can get there first, instead of following behind.")]
        public bool cutOffAtExits = true;
        [Tooltip("Before the exits open, head to the task the target is going for when the monster can get there first. "
            + "Off by default: in testing, survivors just picked another task and the monster caught fewer of them.")]
        public bool cutOffAtTasks = false;
        [Min(.1f), Tooltip("How long the warning shows before an AI monster attack, so survivors can see it coming.")] public float abilityWarningSeconds = .65f;
        [Tooltip("Color of the attack warning.")] public Color warningColor = new Color(1f, .55f, .15f);
    }

    // The AI remembers a seen tile, not a hidden survivor's live position.
    public sealed class MonsterBotPerception
    {
        // The survivor the monster is chasing this decision, or null when it sees nobody.
        public PlayerCharacter VisibleTarget { get; private set; }
        // Every survivor in sight this decision, so the monster can attack whoever is in reach.
        public System.Collections.Generic.List<PlayerCharacter> Visible { get; } = new System.Collections.Generic.List<PlayerCharacter>();
        // Where a chased survivor was last seen, searched for a few turns after losing sight.
        public Vector2Int? LastKnownCell { get; private set; }
        private int lastSeenTurn;
        // The survivor being chased, kept between decisions so the target doesn't flip every step.
        private PlayerCharacter chasing;

        // Only consider living survivors within sight. Memory expires in monster turns, not seconds.
        public void Observe(SurvivalMap map, Vector2Int anchor, PlayerCharacter[] players, int turn, MonsterBotSettings settings, bool exitsOpen = false)
        {
            VisibleTarget = null;
            // Rebuild sight each decision so a survivor behind cover is no longer an attack target.
            Visible.Clear();
            // In a Blackout everyone sees less, the monster too. Otherwise it sees the whole map like a player would.
            bool blackout = map.Events != null && map.Events.BlackoutTurns > 0;
            bool wholeMap = settings.seeWholeMap && !blackout;
            int range = blackout ? Mathf.Min(settings.detectionTiles, settings.blackoutDetectionTiles) : settings.detectionTiles;
            // Pick who to chase by a score: distance, plus how close they are to escaping and how healthy they are.
            float best = float.MaxValue, chasingScore = -1f;
            int ties = 0;
            PlayerCharacter closest = null;
            // Go after survivors it can still hurt first. Only chase a safe one if nobody else is around.
            bool anyoneHurtable = false;
            foreach (var player in players)
                if (player != null && player.isActiveAndEnabled && player.Health > 0 && !player.HasReachedExit && !player.IsSafeFromMonster)
                    anyoneHurtable = true;
            foreach (var player in players)
            {
                if (player == null || !player.isActiveAndEnabled || player.Health <= 0 || player.HasReachedExit) continue;
                if (anyoneHurtable && player.IsSafeFromMonster) continue;
                var origin = new Vector2Int(Mathf.Clamp(player.GridPosition.x, anchor.x, anchor.x + 1),
                    Mathf.Clamp(player.GridPosition.y, anchor.y, anchor.y + 1));
                int distance = Mathf.Abs(origin.x - player.GridPosition.x) + Mathf.Abs(origin.y - player.GridPosition.y);
                if (!wholeMap && (distance > range || !ClearSight(map, origin, player.GridPosition))) continue;
                Visible.Add(player);
                float score = distance + settings.healthPriority * player.Health
                    + (exitsOpen ? settings.escapingPriority * ExitDistance(map, player.GridPosition) : 0f);
                if (player == chasing) chasingScore = score;
                if (score < best) { best = score; ties = 0; }
                // Equally good targets have equal chances, regardless of their player slot.
                if (score <= best && UnityEngine.Random.Range(0, ++ties) == 0) closest = player;
            }
            // Stay on the survivor already being chased while they are still in sight, unless someone
            // else is clearly closer. Otherwise the monster turns back and forth between survivors.
            bool keep = chasingScore >= 0 && chasingScore <= best + settings.targetSwitchTiles;
            VisibleTarget = keep ? chasing : closest;
            if (VisibleTarget != null) chasing = VisibleTarget;
            if (VisibleTarget != null)
            {
                LastKnownCell = VisibleTarget.GridPosition;
                lastSeenTurn = turn;
            }
            else if (turn - lastSeenTurn > settings.memoryTurns) LastKnownCell = null;
        }

        // Tiles from a cell to the closest exit, ignoring walls.
        public static int ExitDistance(SurvivalMap map, Vector2Int cell)
        {
            if (map == null || map.Objectives == null || map.Objectives.Exits.Count == 0) return 0;
            int best = int.MaxValue;
            foreach (var exit in map.Objectives.Exits)
                best = Mathf.Min(best, Mathf.Abs(exit.x - cell.x) + Mathf.Abs(exit.y - cell.y));
            return best;
        }

        // Sample the sight line so walls and blocked map tiles hide survivors.
        private static bool ClearSight(SurvivalMap map, Vector2Int from, Vector2Int to)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) * 2));
            for (int i = 1; i <= steps; i++)
                if (!map.IsWalkable(Vector2Int.RoundToInt(Vector2.Lerp(from, to, i / (float)steps)))) return false;
            return true;
        }

        // Stop searching an old location once the monster has reached it.
        public void ForgetLocation() => LastKnownCell = null;
    }
}
