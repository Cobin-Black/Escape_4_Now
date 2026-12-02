// Lets Race and Survival bots use helpful event tiles, like a person who can see them would.
// Winning stays the main goal: a bot only steps off its route when the event is worth more than the extra walking.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escape4Now.Bots
{
    public static class BotEventDetour
    {
        // Picks the helpful tile that gains the most, if any is worth it.
        // routeLength is the bot's normal route to goal. findPath returns null when there is no path.
        // worth says how many tiles an event is worth (Extra Step's moves, about 1 for Lucky Roll).
        // avoid marks tiles the bot doesn't want to walk over on the way, like harmful events.
        public static bool TryPick(Vector2Int start, Vector2Int goal, int routeLength, int moves, int maxExtraTiles,
            IEnumerable<Vector2Int> helpfulTiles, Func<Vector2Int, int> worth, Func<Vector2Int, Vector2Int, List<Vector2Int>> findPath,
            Func<Vector2Int, bool> avoid, ICollection<Vector2Int> usedThisTurn, out List<Vector2Int> route)
        {
            route = null;
            if (maxExtraTiles <= 0 || moves <= 0) return false;
            int bestGain = 0;
            foreach (var tile in helpfulTiles)
            {
                if (tile == start || usedThisTurn.Contains(tile)) continue;
                var toTile = findPath(start, tile);
                // It has to be reachable this turn, or the bot would just stop short of it.
                if (toTile == null || toTile.Count == 0 || toTile.Count > moves) continue;
                if (avoid != null && toTile.Exists(cell => cell != tile && avoid(cell))) continue;
                var onward = tile == goal ? new List<Vector2Int>() : findPath(tile, goal);
                if (onward == null) continue;
                int extra = Mathf.Max(0, toTile.Count + onward.Count - routeLength);
                // Only worth it if the event gives back more than the extra walking costs.
                int gain = worth(tile) - extra;
                if (extra > maxExtraTiles || gain <= 0 || gain <= bestGain) continue;
                bestGain = gain;
                route = toTile;
            }
            return route != null;
        }
    }
}
