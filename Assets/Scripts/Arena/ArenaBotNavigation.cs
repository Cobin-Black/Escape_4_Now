// Finds walkable routes across an arena for bots, remembering the last search so routes are cheap to reuse.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escape4Now.Arena
{
    // One footprint-aware search serves item choices, opponent choices and escape positions.
    // Rebuilding at decision time also picks up temporary event blocks.
    public sealed class ArenaBotNavigation
    {
        private readonly Dictionary<Vector2Int, int> distance = new Dictionary<Vector2Int, int>();
        private readonly Dictionary<Vector2Int, Vector2Int> previous = new Dictionary<Vector2Int, Vector2Int>();
        // Every floor tile the last search could reach.
        public IEnumerable<Vector2Int> Reachable => distance.Keys;
        private ArenaLayout layout;
        private Vector2Int start;
        private float radius;

        // Find reachable tiles once and remember the steps back to the bot's starting tile.
        // The optional avoid check excludes visible event hazards from this search.
        public void Rebuild(ArenaLayout map, Vector2 position, float clearance, Func<Vector2Int, bool> avoid = null)
        {
            layout = map;
            start = Vector2Int.RoundToInt(position);
            radius = clearance;
            distance.Clear();
            previous.Clear();
            if (layout == null || !layout.Fits(position, radius)) return;
            var queue = new Queue<Vector2Int>();
            distance[start] = 0;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var direction in ArenaLayout.Directions)
                {
                    var next = cell + direction;
                    if (distance.ContainsKey(next) || (avoid != null && avoid(next)) || !FitsStep(cell, next)) continue;
                    distance[next] = distance[cell] + 1;
                    previous[next] = cell;
                    queue.Enqueue(next);
                }
            }
        }

        // Check between centers too, so a wide player cannot clip a narrow corner.
        public bool FitsStep(Vector2 a, Vector2 b)
        {
            if (layout == null) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Mathf.Max(.05f, radius)));
            for (int i = 0; i <= steps; i++)
                if (!layout.Fits(Vector2.Lerp(a, b, i / (float)steps), radius)) return false;
            return true;
        }

        // An unreachable tile gets the largest distance so it cannot win a nearest-target choice.
        public int DistanceTo(Vector2Int cell) => distance.TryGetValue(cell, out int steps) ? steps : int.MaxValue;

        // Count ways out of a tile so escape choices can avoid dead ends.
        public int Exits(Vector2Int cell)
        {
            int count = 0;
            foreach (var direction in ArenaLayout.Directions)
                if (distance.ContainsKey(cell + direction) && FitsStep(cell, cell + direction)) count++;
            return count;
        }

        // Reuse the saved steps instead of running another full map search.
        public List<Vector2Int> PathTo(Vector2Int goal)
        {
            var path = new List<Vector2Int>();
            if (!distance.ContainsKey(goal)) return path;
            for (var cell = goal; cell != start; cell = previous[cell]) path.Add(cell);
            path.Reverse();
            return path;
        }
    }
}
