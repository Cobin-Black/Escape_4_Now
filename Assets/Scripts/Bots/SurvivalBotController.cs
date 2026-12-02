
using System.Collections;
using System.Collections.Generic;
using Escape4Now.GameModes;
using Escape4Now.Map;
using Escape4Now.Player;
using Escape4Now.TurnSystem;
using Escape4Now.Puzzles;
using UnityEngine;

namespace Escape4Now.Bots
{
    public sealed class SurvivalBotController : MonoBehaviour
    {
        private PlayerCharacter player;
        private IPlayerGridMap map;
        private TurnSystemController turnSystem;
        private Coroutine turnRoutine;
        private SurvivalMap survivalMap;
        private SurvivalTaskController taskController;
        private MonsterCharacter monster;
        private bool monsterVisible;
        private TurnBotSettings timing = new TurnBotSettings();
        // Helpful event tiles already used this turn, so the bot doesn't keep walking back onto one.
        private readonly HashSet<Vector2Int> usedEventTiles = new HashSet<Vector2Int>();
        // Picks which wrong move a bot makes when it misses a task.
        private static readonly System.Random MistakeRandom = new System.Random();

        // Read bot timing from the session rather than giving online bots separate rules.
        public void Configure(TurnBotSettings settings) => timing = settings ?? new TurnBotSettings();

        // A new match must never resume an old puzzle-solving coroutine.
        private void OnDisable()
        {
            StopAllCoroutines();
            turnRoutine = null;
        }

        // Find the player's existing movement and turn systems.
        private void Awake()
        {
            player = GetComponent<PlayerCharacter>();
            turnSystem = FindFirstObjectByType<TurnSystemController>();
            survivalMap = FindFirstObjectByType<SurvivalMap>();
            taskController = FindFirstObjectByType<SurvivalTaskController>();
            monster = FindFirstObjectByType<MonsterCharacter>();
        }

        // Start a bot turn only when Survival Mode is active.
        private void Update()
        {
            if (Escape4Now.Multiplayer.LanMultiplayerSession.Active && !Escape4Now.Multiplayer.LanMultiplayerSession.RunsOnlineBots)
                return;

            if (player == null || !(player.Mode is SurvivalModeController))
                return;

            if (!player.IsBotControlled || !player.CanReadTurnInput)
                return;

            if (Escape4Now.Multiplayer.LocalMultiplayerSession.MatchHasEnded)
                return;

            if (turnRoutine != null || !player.IsCurrentTurn
                || player.HasReachedExit || player.Health <= 0)
                return;

            map = player.GridMap;

            if (map != null)
                turnRoutine = StartCoroutine(TakeTurn());
        }

        // Roll, move to a reachable tile, and finish the turn.
        private IEnumerator TakeTurn()
        {
            yield return new WaitForSeconds(Mathf.Max(.05f, timing.turnThinkSeconds));
            if (!player.IsCurrentTurn || LocalMatchEnded()) { turnRoutine = null; yield break; }
            usedEventTiles.Clear();
            // The AI monster is spawned when the match starts, which can be after this bot was created.
            // Look it up again so the bot always knows where it is and can run from it.
            if (monster == null || !monster.isActiveAndEnabled) monster = FindFirstObjectByType<MonsterCharacter>();

            // Solve a nearby puzzle before rolling the dice.
            if (taskController != null && taskController.CanInteract(player))
            {
                yield return StartCoroutine(SolvePuzzle());
                turnRoutine = null;
                yield break;
            }

            if (!player.HasRolled)
                player.RollDice();

            while (player.IsRollAnimating)
                yield return null;

            while (player.IsCurrentTurn && player.MovesRemaining > 0)
            {
                if (player.IsMoving)
                {
                    yield return null;
                    continue;
                }

                monsterVisible = CanNoticeMonster();
                // Head toward an exit once enough puzzles are completed.
                SurvivalModeController mode = player.Mode as SurvivalModeController;

                List<Vector2Int> path = mode != null && mode.ExitsUnlocked
                    ? FindExit()
                    : FindDestination();

                // With event tiles shown and no monster close by, grab a helpful one that's nearly on the way.
                if (!IsMonsterNearby() && path != null && path.Count > 0 && TryDetourToHelpfulEvent(path, out var detour))
                {
                    usedEventTiles.Add(detour[detour.Count - 1]);
                    path = detour;
                }

                // Check whether that route moves closer to the Monster.
                if (IsMonsterNearby() && path != null && path.Count > 0)
                {
                    int currentDistance = DistanceToMonster(player.GridPosition);
                    int nextDistance = DistanceToMonster(path[0]);

                    // Only escape if the puzzle route approaches the Monster.
                    if (nextDistance <= currentDistance && nextDistance <= 3)
                    {
                        List<Vector2Int> escapePath = FindEscapePath(path[path.Count - 1]);

                        if (escapePath != null)
                            path = escapePath;
                    }
                }
                else if (path == null || path.Count == 0)
                {
                    // No route right now, often because the monster is standing in the way. Run from it and
                    // drift toward the nearest open exit or task, instead of standing still next to it.
                    path = FindEscapePath(NearestObjective());
                }

                if (path == null || path.Count == 0)
                    break;

                // Never move directly into the Monster's footprint.
                if (DistanceToMonster(path[0]) == 0)
                {
                    List<Vector2Int> escapePath = FindEscapePath(path[path.Count - 1]);

                    if (escapePath == null || escapePath.Count == 0)
                        break;

                    path = escapePath;
                }

                if (!player.MoveAlongBotPath(path))
                    break;

                while (player.IsMoving)
                    yield return null;

                // Stop moving when a puzzle station is reached.
                if (taskController != null && taskController.CanInteract(player))
                {
                    yield return StartCoroutine(SolvePuzzle());
                    turnRoutine = null;
                    yield break;
                }

                yield return null;
            }

            // Finish the turn if the movement system hasn't done so.
            if (player.IsCurrentTurn && !player.IsMoving
                && !player.IsInMenu() && !player.IsUsingItem())
            {
                if (turnSystem != null)
                    turnSystem.AdvanceTurn();
            }

            turnRoutine = null;
        }

        // Calculate distance from a tile to the Monster's 2x2 footprint.
        private int DistanceToMonster(Vector2Int cell)
        {
            if (monster == null)
                return int.MaxValue;

            Vector2Int position = monster.GridPosition;

            int nearestX = Mathf.Clamp(cell.x, position.x, position.x + 1);
            int nearestY = Mathf.Clamp(cell.y, position.y, position.y + 1);

            return Mathf.Abs(cell.x - nearestX)
                 + Mathf.Abs(cell.y - nearestY);
        }

        // Check whether the Monster is within three tiles of the bot.
        private bool IsMonsterNearby()
        {
            return monsterVisible && DistanceToMonster(player.GridPosition) <= 3;
        }

        // Do not plan around a hidden monster's exact live position during Blackout or behind walls.
        private bool CanNoticeMonster()
        {
            if (monster == null) return false;
            int range = survivalMap.Events != null && survivalMap.Events.BlackoutTurns > 0
                ? Mathf.Min(3, timing.monsterAwarenessTiles) : timing.monsterAwarenessTiles;
            if (DistanceToMonster(player.GridPosition) > range) return false;
            var target = new Vector2Int(Mathf.Clamp(player.GridPosition.x, monster.GridPosition.x, monster.GridPosition.x + 1),
                Mathf.Clamp(player.GridPosition.y, monster.GridPosition.y, monster.GridPosition.y + 1));
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(player.GridPosition, target) * 2));
            for (int i = 1; i <= steps; i++)
                if (!map.IsWalkable(Vector2Int.RoundToInt(Vector2.Lerp(player.GridPosition, target, i / (float)steps)))) return false;
            return true;
        }

        // True once the match is over, so a bot stops whatever it was doing.
        private bool LocalMatchEnded() => Escape4Now.Multiplayer.LocalMultiplayerSession.MatchHasEnded;

        // Stop working as soon as the real attempt closes, fails, or belongs to someone else.
        private bool OwnsAttempt(PuzzleSession puzzle) => isActiveAndEnabled && player.IsBotControlled
            && player.IsCurrentTurn && player.Health > 0 && !LocalMatchEnded()
            && puzzle != null && taskController.Puzzle == puzzle && taskController.Actor == player;

        // The bot still owns this attempt and the puzzle is neither solved nor failed.
        private bool CanSolve(PuzzleSession puzzle) => OwnsAttempt(puzzle) && !puzzle.Solved && !puzzle.Failed;

        // Bots read the same visible clues, but take time for every physical action.
        private IEnumerator SolvePuzzle()
        {
            if (taskController == null || !taskController.TryInteract(player)) yield break;
            PuzzleSession puzzle = taskController.Puzzle;
            yield return new WaitForSeconds(Mathf.Max(.05f, timing.puzzleReadSeconds));
            if (!CanSolve(puzzle))
            {
                if (OwnsAttempt(puzzle)) taskController.ClosePuzzle();
                yield break;
            }

            // Like a person, a bot does not always manage a task. Decide before starting whether this attempt
            // goes wrong, and after how many correct actions. Online, only the host runs bots, so it rolls once.
            bool missesTask = Random.value >= timing.taskSuccessChance;
            int mistakeStep = missesTask ? SurvivalBotPuzzleMistakes.MistakeStep(puzzle, MistakeRandom) : -1;
            int step = 0;
            foreach (var action in SurvivalBotPuzzlePlan.Actions(puzzle))
            {
                while (CanSolve(puzzle) && puzzle.Definition.type == SurvivalPuzzleType.ButtonSequence && !puzzle.SequenceReady)
                    yield return null;
                // Codes take time per digit. Other puzzles wait between each action.
                float delay = puzzle.Definition.type == SurvivalPuzzleType.EnterCode
                    ? timing.codeDigitSeconds * puzzle.Code.Length : timing.puzzleActionSeconds;
                yield return new WaitForSeconds(Mathf.Max(.05f, delay));
                if (!CanSolve(puzzle)) break;
                if (step++ == mistakeStep)
                {
                    // A wrong move fails the puzzle normally. If there is no wrong move, the bot gives up.
                    SurvivalBotPuzzleMistakes.Mistake(puzzle, MistakeRandom)?.Invoke();
                    // Leave the result on screen briefly, as a person would see it, before closing.
                    yield return new WaitForSeconds(Mathf.Max(.05f, timing.puzzleActionSeconds));
                    break;
                }
                action();
            }

            // The online host records completion through its normal task update, just like a human attempt.
            if (!OwnsAttempt(puzzle)) yield break;
            if (puzzle.Solved) taskController.FinishSolvedPuzzle();
            else taskController.ClosePuzzle();
        }

        // Find a path that avoids the Monster's danger area.
        private bool TryFindSafePath(
            Vector2Int start,
            Vector2Int target,
            out List<Vector2Int> path)
        {
            path = new List<Vector2Int>();

            if (monsterVisible && DistanceToMonster(target) <= 3)
                return false;

            var costs = new Dictionary<Vector2Int, int>();
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var open = new List<Vector2Int> { start };
            var visited = new HashSet<Vector2Int>();

            costs[start] = 0;

            while (open.Count > 0)
            {
                Vector2Int current = open[0];

                foreach (Vector2Int cell in open)
                {
                    if (costs[cell] < costs[current])
                        current = cell;
                }

                open.Remove(current);

                if (!visited.Add(current))
                    continue;

                if (current == target)
                {
                    while (current != start)
                    {
                        path.Insert(0, current);
                        current = previous[current];
                    }

                    return true;
                }

                Vector2Int[] directions =
                {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;

                    if (!map.IsWalkable(next) ||
                        DistanceToMonster(next) == 0 ||
                        visited.Contains(next))
                        continue;

                    int distance = monsterVisible ? DistanceToMonster(next) : int.MaxValue;
                    int dangerPenalty = 0;

                    if (distance <= 1)
                        dangerPenalty = 20;
                    else if (distance == 2)
                        dangerPenalty = 10;
                    else if (distance == 3)
                        dangerPenalty = 5;

                    int newCost = costs[current]
                        + player.Mode.MovementCost(next)
                        + dangerPenalty
                        + RevealedEventPenalty(next);

                    if (!costs.ContainsKey(next) || newCost < costs[next])
                    {
                        costs[next] = newCost;
                        previous[next] = current;

                        if (!open.Contains(next))
                            open.Add(next);
                    }
                }
            }

            return false;
        }

        // Only while event tiles are shown: a helpful event this bot can reach this turn with a short detour.
        private bool TryDetourToHelpfulEvent(List<Vector2Int> path, out List<Vector2Int> detour)
        {
            detour = null;
            var events = survivalMap != null ? survivalMap.Events : null;
            if (events == null || !events.EventLocationsVisible) return false;
            var helpful = new List<Vector2Int>();
            foreach (var pair in events.Tiles)
                if (Helps(pair.Value)) helpful.Add(pair.Key);
            return BotEventDetour.TryPick(player.GridPosition, path[path.Count - 1], path.Count, player.MovesRemaining,
                timing.helpfulEventDetourTiles, helpful, cell => events.Tiles.TryGetValue(cell, out var rule) ? Worth(rule) : 0,
                (from, to) => TryFindSafePath(from, to, out List<Vector2Int> route) ? route : null,
                cell => RevealedEventPenalty(cell) > 0, usedEventTiles, out detour);
        }

        // How many tiles an event is worth. Move boosts like Adrenaline Rush are worth their moves.
        private int Worth(SurvivalEventRule rule)
            => rule.type == SurvivalEventType.LuckyRoll ? timing.luckyRollWorth
                : rule.type == SurvivalEventType.SecondChance ? timing.secondChanceWorth : rule.amount;

        // A helpful event is only worth it if the bot doesn't already have that effect.
        private bool Helps(SurvivalEventRule rule)
        {
            if (rule == null || rule.category != MapEventCategory.Positive) return false;
            if (rule.type == SurvivalEventType.LuckyRoll) return !player.EventState.HasLuckyEffect;
            if (rule.type == SurvivalEventType.SecondChance) return !player.EventState.HasSecondChance;
            return true;
        }

        // While the Options page shows event tiles, harmful ones cost extra so the route goes around them,
        // the same way a person who can see them would. Hidden events cost nothing extra.
        private int RevealedEventPenalty(Vector2Int cell)
        {
            var events = survivalMap != null ? survivalMap.Events : null;
            if (events == null || !events.EventLocationsVisible) return 0;
            return events.Tiles.TryGetValue(cell, out var rule) && rule.category == MapEventCategory.Negative ? 8 : 0;
        }

        // Run from the monster. Looks at every tile this turn's roll can reach, not just the next step, and goes
        // to the one farthest from the monster. If none is farther, it slips to one just as far that's closer to
        // where it was heading, so it never freezes next to the monster. An open exit in reach always wins.
        private List<Vector2Int> FindEscapePath(Vector2Int? goal = null)
        {
            // The bot knows where the monster's body is when it blocks a route, so it can run within its noticing range.
            if (monster == null || DistanceToMonster(player.GridPosition) > timing.monsterAwarenessTiles)
                return null;

            Vector2Int start = player.GridPosition;
            bool exitsOpen = player.Mode is SurvivalModeController survival && survival.ExitsUnlocked;
            var cost = new Dictionary<Vector2Int, int> { [start] = 0 };
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var open = new List<Vector2Int> { start };
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (open.Count > 0)
            {
                Vector2Int current = open[0];
                foreach (var cell in open)
                    if (cost[cell] < cost[current]) current = cell;
                open.Remove(current);
                foreach (var direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (!map.IsWalkable(next) || DistanceToMonster(next) == 0 || (map.IsExit(next) && !exitsOpen))
                        continue;
                    int total = cost[current] + player.Mode.MovementCost(next);
                    if (total > player.MovesRemaining || (cost.ContainsKey(next) && cost[next] <= total))
                        continue;
                    cost[next] = total;
                    previous[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }

            Vector2Int best = start;
            int bestDistance = DistanceToMonster(start);
            int bestGoal = goal.HasValue ? Steps(start, goal.Value) : 0;
            foreach (var cell in cost.Keys)
            {
                if (exitsOpen && map.IsExit(cell)) { best = cell; break; }
                int distance = DistanceToMonster(cell);
                int toGoal = goal.HasValue ? Steps(cell, goal.Value) : 0;
                if (distance > bestDistance || (distance == bestDistance && toGoal < bestGoal))
                {
                    best = cell;
                    bestDistance = distance;
                    bestGoal = toGoal;
                }
            }
            if (best == start)
                return null;

            var path = new List<Vector2Int>();
            for (var cell = best; cell != start; cell = previous[cell])
                path.Insert(0, cell);
            return path;
        }

        // The closest open exit, or the closest unfinished task while the exits are locked.
        private Vector2Int? NearestObjective()
        {
            if (survivalMap == null || survivalMap.Objectives == null) return null;
            var targets = new List<Vector2Int>();
            if (player.Mode is SurvivalModeController survival && survival.ExitsUnlocked)
                targets.AddRange(survivalMap.Objectives.Exits);
            else
                foreach (var task in survivalMap.Objectives.Tasks)
                    if (!task.Completed) targets.AddRange(task.InteractionCells);
            Vector2Int? best = null;
            foreach (var cell in targets)
                if (!best.HasValue || Steps(player.GridPosition, cell) < Steps(player.GridPosition, best.Value)) best = cell;
            return best;
        }

        // Tiles between two cells, ignoring walls. Only used to break ties when running away.
        private static int Steps(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        // Find the safest reachable exit once enough puzzles are completed.
        private List<Vector2Int> FindExit()
        {
            if (survivalMap == null || survivalMap.Objectives == null)
                return null;

            List<Vector2Int> bestPath = null;
            int shortestCost = int.MaxValue;

            foreach (Vector2Int exit in survivalMap.Objectives.Exits)
            {
                if (!map.IsWalkable(exit))
                    continue;

                if (!TryFindSafePath(player.GridPosition, exit,
                    out List<Vector2Int> path))
                    continue;

                int cost = 0;

                foreach (Vector2Int step in path)
                {
                    cost += player.Mode.MovementCost(step);

                    int distance = monsterVisible ? DistanceToMonster(step) : int.MaxValue;

                    if (distance <= 1)
                        cost += 20;
                    else if (distance == 2)
                        cost += 10;
                    else if (distance == 3)
                        cost += 5;
                }

                if (cost < shortestCost)
                {
                    shortestCost = cost;
                    bestPath = path;
                }
            }

            if (bestPath == null || bestPath.Count == 0)
                return null;

            int remaining = player.MovesRemaining;
            List<Vector2Int> affordablePath = new List<Vector2Int>();

            foreach (Vector2Int step in bestPath)
            {
                int cost = player.Mode.MovementCost(step);

                if (cost > remaining || DistanceToMonster(step) == 0)
                    break;

                remaining -= cost;
                affordablePath.Add(step);
            }

            return affordablePath.Count > 0 ? affordablePath : null;
        }

        // Finds the closest unfinished puzzle and moves toward its interaction tile.
        // Find a safe route to the closest unfinished puzzle.
        private List<Vector2Int> FindDestination()
        {
            if (survivalMap == null || survivalMap.Objectives == null)
                return null;

            foreach (var task in survivalMap.Objectives.Tasks)
            {
                if (task.Completed)
                    continue;

                foreach (Vector2Int cell in task.InteractionCells)
                {
                    if (player.GridPosition == cell)
                        return null;
                }
            }

            List<Vector2Int> bestPath = null;
            int shortestCost = int.MaxValue;

            foreach (var task in survivalMap.Objectives.Tasks)
            {
                if (task.Completed)
                    continue;

                foreach (Vector2Int cell in task.InteractionCells)
                {
                    if (!map.IsWalkable(cell))
                        continue;

                    if (!TryFindSafePath(player.GridPosition, cell,
                        out List<Vector2Int> path))
                        continue;

                    int cost = 0;

                    foreach (Vector2Int step in path)
                        cost += player.Mode.MovementCost(step);

                    if (cost < shortestCost)
                    {
                        shortestCost = cost;
                        bestPath = path;
                    }
                }
            }

            if (bestPath == null || bestPath.Count == 0)
                return null;

            // Keep only the steps the bot can afford this turn.
            int remaining = player.MovesRemaining;
            List<Vector2Int> affordablePath = new List<Vector2Int>();

            foreach (Vector2Int step in bestPath)
            {
                int cost = player.Mode.MovementCost(step);

                if (cost > remaining || DistanceToMonster(step) == 0)
                    break;

                remaining -= cost;
                affordablePath.Add(step);
            }

            return affordablePath.Count > 0 ? affordablePath : null;
        }

    }
}
