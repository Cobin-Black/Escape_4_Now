using System;
using Escape4Now.Map;
using Escape4Now.Player;
using UnityEngine;

namespace Escape4Now.Bots
{
    // Inspector settings for AI awareness and warnings; human monster controls do not use these.
    [Serializable]
    public sealed class MonsterBotSettings
    {
        [Min(1)] public int detectionTiles = 10;
        [Min(1)] public int blackoutDetectionTiles = 3;
        [Min(0)] public int memoryTurns = 2;
        [Min(.1f)] public float decisionSeconds = .4f;
        [Min(.1f)] public float abilityWarningSeconds = .65f;
        public Color warningColor = new Color(1f, .55f, .15f);
    }

    // The AI remembers a seen tile, not a hidden survivor's live position.
    public sealed class MonsterBotPerception
    {
        public PlayerCharacter VisibleTarget { get; private set; }
        public Vector2Int? LastKnownCell { get; private set; }
        private int lastSeenTurn;

        // Only consider living survivors within sight. Memory expires in monster turns, not seconds.
        public void Observe(SurvivalMap map, Vector2Int anchor, PlayerCharacter[] players, int turn, MonsterBotSettings settings)
        {
            VisibleTarget = null;
            int range = map.Events != null && map.Events.BlackoutTurns > 0
                ? Mathf.Min(settings.detectionTiles, settings.blackoutDetectionTiles) : settings.detectionTiles;
            int nearest = int.MaxValue, ties = 0;
            foreach (var player in players)
            {
                if (player == null || !player.isActiveAndEnabled || player.Health <= 0 || player.HasReachedExit) continue;
                var origin = new Vector2Int(Mathf.Clamp(player.GridPosition.x, anchor.x, anchor.x + 1),
                    Mathf.Clamp(player.GridPosition.y, anchor.y, anchor.y + 1));
                int distance = Mathf.Abs(origin.x - player.GridPosition.x) + Mathf.Abs(origin.y - player.GridPosition.y);
                if (distance > range || !ClearSight(map, origin, player.GridPosition)) continue;
                if (distance < nearest) { nearest = distance; ties = 0; }
                // Equally close survivors have equal chances, regardless of their player slot.
                if (distance == nearest && UnityEngine.Random.Range(0, ++ties) == 0) VisibleTarget = player;
            }
            if (VisibleTarget != null)
            {
                LastKnownCell = VisibleTarget.GridPosition;
                lastSeenTurn = turn;
            }
            else if (turn - lastSeenTurn > settings.memoryTurns) LastKnownCell = null;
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
