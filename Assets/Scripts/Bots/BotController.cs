using System.Collections;
using System.Collections.Generic;
using Escape4Now.Map;
using Escape4Now.Player;
using Escape4Now.Items;
using Escape4Now.Obstacles;
using Escape4Now.GameModes;
using UnityEngine;
using Escape4Now.TurnSystem;

namespace Escape4Now.Bots
{
    public sealed class BotController : MonoBehaviour
    {
        private PlayerCharacter player;
        private IsometricMapTemplate map;
        private Coroutine turnRoutine;
        private TurnBotSettings timing = new TurnBotSettings();

        // The session supplies the same timing settings when starting a local or online match.
        public void Configure(TurnBotSettings settings) => timing = settings ?? new TurnBotSettings();

        // Stop an unfinished turn when a rematch or control change disables this bot.
        private void OnDisable()
        {
            StopAllCoroutines();
            turnRoutine = null;
        }
        // Key-steal battles live in the Race gamemode; null in other gamemodes.
        private Race_Gamemode battleController => Race_Gamemode.Current;
        // Helpful event tiles already used this turn, so the bot doesn't keep walking back onto one.
        private readonly HashSet<Vector2Int> usedEventTiles = new HashSet<Vector2Int>();

        private readonly HashSet<ObstacleStorage> searchedObjects =
            new HashSet<ObstacleStorage>();

        private void Awake()
        {
            player = GetComponent<PlayerCharacter>();
            map = FindFirstObjectByType<IsometricMapTemplate>();
        }

        public void ResetSearchMemory()
        {
            searchedObjects.Clear();
        }

        private void Update()
        {
            if (Escape4Now.Multiplayer.LanMultiplayerSession.Active && !Escape4Now.Multiplayer.LanMultiplayerSession.RunsOnlineBots)
                return;

            if (turnRoutine != null || player == null || map == null)
                return;
            // Stop this added integration path when the participant is inactive or the match no longer accepts turns.
            if (!player.IsBotControlled || !player.isActiveAndEnabled || !player.CanReadTurnInput
                || Escape4Now.Multiplayer.LocalMultiplayerSession.MatchHasEnded)
                return;

            if (battleController != null && battleController.IsBattleActive)
                return;

            if (!player.IsCurrentTurn || player.HasReachedExit)
                return;

            turnRoutine = StartCoroutine(TakeTurn());
        }

        private IEnumerator TakeTurn()
        {
            yield return new WaitForSeconds(Mathf.Max(.05f, timing.turnThinkSeconds));
            if (!CanContinueTurn()) { turnRoutine = null; yield break; }
            usedEventTiles.Clear();

            if (!player.HasRolled)
            {
                TryUseKeyStealer();
                TryUseMovementItem();

                if (!player.HasRolled)
                    player.RollDice();
            }

            while (player.IsCurrentTurn
                && !player.HasReachedExit
                && player.MovesRemaining > 0)
            {
                if (player.IsMoving)
                {
                    yield return null;
                    continue;
                }

                if (player.Inventory != null && player.Inventory.HasKey())
                {
                    Vector2Int exit = FindExit();

                    if (exit.x >= 0)
                    {
                        MoveToward(exit);
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    PlayerCharacter carrier = FindKeyCarrier();

                    if (carrier != null)
                    {
                        if (carrier.GridPosition == player.GridPosition)
                        {
                            if (battleController != null)
                                battleController.TryBotBattle(player, carrier);

                            break;
                        }

                        MoveToward(carrier.GridPosition);
                    }
                    else
                    {
                        ObstacleStorage storage = FindUnsearchedObject();

                        if (storage == null)
                            break;

                        if (IsNextTo(storage.GridPosition))
                        {
                            // Searching takes time, but still uses the normal storage checks.
                            yield return new WaitForSeconds(Mathf.Max(.05f, timing.searchSeconds));
                            if (!CanContinueTurn()) break;
                            if (storage.SearchForBot(player))
                            {
                                searchedObjects.Add(storage);
                            }
                            else if (storage.HasItem
                                && !(storage.StoredItemPrefab is KeyItem)
                                && player.Inventory.IsFull)
                            {
                                searchedObjects.Add(storage);
                            }
                            else
                            {
                                break;
                            }
                        }
                        else
                        {
                            Vector2Int destination =
                                FindAdjacentDestination(storage.GridPosition);

                            if (destination.x < 0)
                                break;

                            MoveToward(destination);
                        }
                    }
                }

                while (player.IsMoving)
                    yield return null;

                yield return null;
            }

            if (player.IsCurrentTurn
            && !player.HasReachedExit
            && !player.IsMoving
            && !player.IsUsingItem()
            && !player.IsInMenu()
            && (battleController == null || !battleController.IsBattleActive))
            {
                TurnSystemController turnSystem =
                    FindFirstObjectByType<TurnSystemController>();

                if (turnSystem != null)
                    turnSystem.AdvanceTurn();
            }

            turnRoutine = null;
        }


        // A delayed search must not collect an item after this bot's turn or match has ended.
        private bool CanContinueTurn() => player != null && player.IsBotControlled
            && player.IsCurrentTurn && !player.HasReachedExit && player.Health > 0
            && !Escape4Now.Multiplayer.LocalMultiplayerSession.MatchHasEnded;

        // Uses Key Stealer only when another player has a key.
        private void TryUseKeyStealer()
        {
            if (player.Inventory == null
                || player.Inventory.HasKey()
                || !player.CanUseItem())
            {
                return;
            }

            if (FindKeyCarrier() == null)
                return;

            foreach (Item item in player.Inventory.Items)
            {
                if (item is KeyStealerItem keyStealer)
                {
                    keyStealer.Use(player.Inventory);
                    return;
                }
            }
        }

        // Uses one movement item before rolling the normal dice.
        private void TryUseMovementItem()
        {
            if (player.Inventory == null || !player.CanUseItem())
                return;

            // Prefer Double Dice because it can provide up to 12 moves.
            foreach (Item item in player.Inventory.Items)
            {
                if (item is DoubleDiceItem doubleDice)
                {
                    doubleDice.Use(player.Inventory);

                    if (player.HasRolled)
                        return;
                }
            }

            // Use Custom Dice if Double Dice was not used.
            foreach (Item item in player.Inventory.Items)
            {
                if (item is CustomDiceItem customDice)
                {
                    if (customDice.UseForBot(player.Inventory))
                        return;
                }
            }
        }


        private void MoveToward(Vector2Int destination)
        {
            if (!map.TryFindPath(
                player.GridPosition,
                destination,
                out List<Vector2Int> path))
                return;

            if (path.Count == 0)
                return;

            // With event tiles shown, grab a helpful one that's nearly on the way.
            if (TryDetourToHelpfulEvent(destination, path, out Vector2Int helpful))
            {
                usedEventTiles.Add(helpful);
                player.MoveToGridPosition(helpful);
                return;
            }

            // With event tiles shown, step around the harmful ones one tile at a time, like a person would.
            if (TryStepAroundHarmfulEvents(destination, path, out Vector2Int step))
            {
                player.MoveToGridPosition(step);
                return;
            }

            int moves = player.MovesRemaining;

            if (path.Count <= moves)
            {
                player.MoveToGridPosition(destination);
            }
            else
            {
                Vector2Int nextDestination = path[moves - 1];
                player.MoveToGridPosition(nextDestination);
            }
        }

        // Only while the Options page shows event tiles: if this turn's route crosses a harmful event,
        // find a route around it and return its first step. Short detours only.
        private bool TryStepAroundHarmfulEvents(Vector2Int destination, List<Vector2Int> path, out Vector2Int step)
        {
            step = default;
            var events = map.GetComponent<MapEventController>();
            if (events == null || !events.EventLocationsVisible)
                return false;
            bool crossesHarm = false;
            for (int i = 0; i < path.Count && i < player.MovesRemaining; i++)
                crossesHarm |= path[i] != destination && IsHarmful(events, path[i]);
            if (!crossesHarm)
                return false;

            // Remember visited tiles and the steps back, so the detour search cannot loop.
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(player.GridPosition);
            previous[player.GridPosition] = player.GridPosition;
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (cell == destination)
                    break;
                foreach (var direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var next = cell + direction;
                    if (previous.ContainsKey(next) || !map.IsWalkable(next)
                        || (next != destination && (map.IsOccupied(next) || IsHarmful(events, next))))
                        continue;
                    previous[next] = cell;
                    queue.Enqueue(next);
                }
            }
            if (!previous.ContainsKey(destination))
                return false;
            var route = new List<Vector2Int>();
            for (var cell = destination; cell != player.GridPosition; cell = previous[cell])
                route.Insert(0, cell);
            // A long way round costs more than the event, so only take short detours.
            if (route.Count == 0 || route.Count > path.Count + 4)
                return false;
            step = route[0];
            return true;
        }

        // Only while event tiles are shown: a helpful event this bot can reach this turn with a short detour.
        private bool TryDetourToHelpfulEvent(Vector2Int destination, List<Vector2Int> path, out Vector2Int tile)
        {
            tile = default;
            var events = map.GetComponent<MapEventController>();
            if (events == null || !events.EventLocationsVisible) return false;
            var helpful = new List<Vector2Int>();
            foreach (var pair in events.PlacedEvents)
                if (Helps(pair.Value)) helpful.Add(pair.Key);
            if (!BotEventDetour.TryPick(player.GridPosition, destination, path.Count, player.MovesRemaining, timing.helpfulEventDetourTiles,
                helpful, cell => events.TryGetEvent(cell, out MapEventType type) ? Worth(type) : 0,
                (from, to) => map.TryFindPath(from, to, out List<Vector2Int> route) ? route : null,
                cell => IsHarmful(events, cell), usedEventTiles, out List<Vector2Int> way))
                return false;
            tile = way[way.Count - 1];
            return true;
        }

        // How many tiles an event is worth. Extra Step gives up to two moves right away.
        private int Worth(MapEventType type)
            => type == MapEventType.ExtraStep ? 2 : type == MapEventType.LuckyRoll ? timing.luckyRollWorth
                : type == MapEventType.SecondChance ? timing.secondChanceWorth : 0;

        // A helpful event is only worth it if the bot doesn't already have that effect.
        private bool Helps(MapEventType type)
        {
            if (MapEventController.Category(type) != MapEventCategory.Positive) return false;
            if (type == MapEventType.LuckyRoll) return !player.EventState.HasLuckyEffect;
            if (type == MapEventType.SecondChance) return !player.EventState.HasSecondChance;
            return true;
        }

        // Only events marked negative count as hazards for this detour decision.
        private static bool IsHarmful(MapEventController events, Vector2Int cell)
            => events.TryGetEvent(cell, out MapEventType type) && MapEventController.Category(type) == MapEventCategory.Negative;

        private PlayerCharacter FindKeyCarrier()
        {
            PlayerCharacter[] players =
                FindObjectsByType<PlayerCharacter>(FindObjectsSortMode.None);

            foreach (PlayerCharacter other in players)
            {
                if (other == null || other == player
                    || !other.isActiveAndEnabled
                    || other.HasReachedExit
                    || other.Inventory == null)
                    continue;

                if (other.Inventory.HasKey())
                    return other;
            }

            return null;
        }

        private Vector2Int FindExit()
        {
            for (int x = 0; x < map.Width; x++)
            {
                for (int y = 0; y < map.Height; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);

                    if (map.IsExit(cell))
                        return cell;
                }
            }

            return new Vector2Int(-1, -1);
        }

        private ObstacleStorage FindUnsearchedObject()
        {
            ObstacleStorage[] objects =
                map.GetComponentsInChildren<ObstacleStorage>();

            ObstacleStorage closest = null;
            int shortestDistance = int.MaxValue;
            // Bots get the same reveals people see from the Options page: the key's locker and which lockers hold items.
            bool keyShown = Escape4Now.Multiplayer.LocalMultiplayerSession.ShowKeyLocation;
            bool itemsShown = Escape4Now.Multiplayer.LocalMultiplayerSession.ShowItemObstacles;

            foreach (ObstacleStorage storage in objects)
            {
                if (storage == null || searchedObjects.Contains(storage)
                || storage.HasBeenSearched || !storage.CanInteract)
                    continue;

                // If the key is shown, go for it first. If items are shown, skip empty lockers.
                if (keyShown && storage.ContainsKey && FindAdjacentDestination(storage.GridPosition).x >= 0)
                    return storage;
                if (itemsShown && !storage.HasItem)
                    continue;

                Vector2Int position = storage.GridPosition;

                if (FindAdjacentDestination(position).x < 0)
                    continue;

                int distance =
                    Mathf.Abs(position.x - player.GridPosition.x)
                    + Mathf.Abs(position.y - player.GridPosition.y);

                if (distance < shortestDistance)
                {
                    shortestDistance = distance;
                    closest = storage;
                }
            }

            return closest;
        }


        private Vector2Int FindAdjacentDestination(Vector2Int position)
        {
            Vector2Int[] directions =
            {
                Vector2Int.up,
                Vector2Int.down,
                Vector2Int.left,
                Vector2Int.right
            };

            Vector2Int best = new Vector2Int(-1, -1);
            int shortestPath = int.MaxValue;

            foreach (Vector2Int direction in directions)
            {
                Vector2Int cell = position + direction;

                if (!map.IsWalkable(cell))
                    continue;

                if (!map.TryFindPath(
                    player.GridPosition,
                    cell,
                    out List<Vector2Int> path))
                    continue;

                if (path.Count == 0 || path.Count >= shortestPath)
                    continue;

                shortestPath = path.Count;
                best = cell;
            }

            return best;
        }


        private bool IsNextTo(Vector2Int position)
        {
            Vector2Int current = player.GridPosition;

            return Mathf.Abs(current.x - position.x)
                + Mathf.Abs(current.y - position.y) == 1;
        }
    }
}
