using System.Collections;
using Escape4Now.Bots;
using System.Collections.Generic;
using Escape4Now.Map;
using Escape4Now.TurnSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Escape4Now.Player
{
    public sealed class MonsterCharacter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SurvivalMap map;
        [SerializeField] private TurnSystemController turnSystem;
        [SerializeField] private PlayerCharacter[] players;

        [Header("Movement")]
        [SerializeField] private Vector2Int gridPosition;
        [SerializeField, Min(1)] private int maximumMoves = 6;
        [SerializeField, Min(0.01f)] private float moveDuration = 0.15f;

        [Header("Control")]
        [SerializeField, Tooltip("Set by the lobby: on when no player picked to be the Monster.")]
        private bool aiControlled;

        [Header("AI Detection and Reaction")]
        [SerializeField] private MonsterBotSettings aiSettings = new MonsterBotSettings();
        private MonsterBotPerception aiPerception = new MonsterBotPerception();
        private float aiDecisionTimer;
        // Warning states: 0 = none, 1 = Charge, 2 = Roar, 3 = Stomp.
        private int aiWarning;
        private Vector2Int aiChargeDirection;
        private Vector2Int? aiPatrolCell;
        // Task stations and exits already searched since the monster last saw anyone.
        private readonly HashSet<Vector2Int> aiSearchedSpots = new HashSet<Vector2Int>();
        // The attack the AI monster is about to make, so online guests see the same warning.
        public int AIWarning => aiWarning;
        // Which way a warned charge will go.
        public Vector2Int AIChargeDirection => aiChargeDirection;

        // Guests show the host's warning without making any AI decisions.
        public void ApplyOnlineAIWarning(int warning, Vector2Int direction)
        {
            aiWarning = Mathf.Clamp(warning, 0, 3);
            aiChargeDirection = direction;
            if (aiWarning == 1 && map != null)
                FaceToward(map.GridToWorld(gridPosition + direction) - map.GridToWorld(gridPosition));
        }

        [Header("Player Controls (Input System)")]
        [SerializeField, Tooltip("Actions asset holding the Monster action map. Empty uses the project-wide actions.")]
        private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Monster";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string rollDiceActionName = "Roll Dice";
        [SerializeField] private string chargeActionName = "Charge";
        [SerializeField] private string roarActionName = "Roar";
        [SerializeField] private string stompActionName = "Stomp";

        [Header("Charge")]
        [SerializeField, Min(2)] private int chargeDistance = 6;
        [SerializeField, Min(0)] private int chargeCooldown = 2;

        [Header("Roar")]
        [SerializeField, Min(1)] private int roarRange = 3;
        [SerializeField, Min(0)] private int roarCooldown = 3;

        [Header("Stomp")]
        [SerializeField, Min(1)] private int stompRange = 1;
        [SerializeField, Min(0)] private int stompCooldown = 2;

        [Header("Events")]
        [SerializeField, Tooltip("Car Alarm: the computer-controlled Monster heads for the sounding car until it reaches it or the alarm stops.")]
        private bool followCarAlarms = true;

        [Header("Appearance")]
        [SerializeField, Tooltip("Monster drawing facing the camera (down and to the left).")]
        private Sprite frontSprite;
        [SerializeField, Tooltip("Monster drawing facing away from the camera (up and to the right).")]
        private Sprite backSprite;
        [SerializeField, Min(0.1f), Tooltip("Uniform scale of the Monster drawing.")]
        private float spriteScale = 1.5f;

        // Roar and Stomp reach this many tiles past each side of the 2x2 footprint.
        private const int AbilityAreaPadding = 2;

        private SpriteRenderer body;
        private bool facingBack;
        private bool facingRight;
        private MonsterAbilityEffects effects;
        private bool hasOnlinePose;

        // The alarm the Monster already reached, so it goes back to hunting instead of staying at the car.
        private SurvivalEnvironmentalArea reachedAlarm;
        private int movesUsed;
        private int chargeReadyTurn;
        private int roarReadyTurn;
        private int stompReadyTurn;
        private int monsterTurn;
        private bool isMoving;
        private bool turnStarted;
        private Coroutine movementRoutine;
        private int rolledMoves;
        private bool hasRolled;
        private bool isRolling;

        // Returns whether the Monster's dice are currently animating.
        public bool IsRolling => isRolling;

        // Returns the Monster's actual dice result.
        public int LastRoll => rolledMoves;

        // Tracks whether the player is choosing a Charge direction.
        private bool isChoosingChargeDirection;

        // Tracks whether the Monster must skip its next turn.
        private bool mustSkipNextTurn;

        // Tracks whether the current movement is a Charge.
        private bool isCharging;

        // Tracks whether Charge hit a wall or obstacle.
        private bool chargeCrashed;

        public Vector2Int GridPosition => gridPosition;
        public bool IsMoving => isMoving;

        // Returns whether the Monster has rolled for its current turn.
        public bool HasRolled => hasRolled;

        // Returns the Monster's remaining movement allowance.
        public int MovesRemaining => Mathf.Max(0, rolledMoves - movesUsed);

        // Returns the number of turns until each ability is ready.
        public int ChargeCooldownRemaining => Mathf.Max(0, chargeReadyTurn - monsterTurn);
        public int RoarCooldownRemaining => Mathf.Max(0, roarReadyTurn - monsterTurn);
        public int StompCooldownRemaining => Mathf.Max(0, stompReadyTurn - monsterTurn);

        private InputAction moveAction;
        private InputAction rollDiceAction;
        private InputAction chargeAction;
        private InputAction roarAction;
        private InputAction stompAction;
        private readonly List<InputAction> enabledActions = new List<InputAction>();
        private Vector2Int heldDirection;

        public bool IsAIControlled => aiControlled;
        public InputAction RollDiceAction => rollDiceAction;
        public InputAction ChargeAction => chargeAction;
        public InputAction RoarAction => roarAction;
        public InputAction StompAction => stompAction;

        // Chooses between AI and player control. Player control reads the Monster action map.
        public void SetAIControlled(bool value)
        {
            aiControlled = value;
            aiWarning = 0;
            aiPerception = new MonsterBotPerception();
            if (!aiControlled)
                SetupInputActions();
        }

        // Finds and enables the Monster action map's actions.
        private void SetupInputActions()
        {
            if (moveAction != null)
                return;

            InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
            InputActionMap actionMap = asset != null ? asset.FindActionMap(actionMapName) : null;

            if (actionMap == null)
            {
                Debug.LogError($"MonsterCharacter could not find the '{actionMapName}' action map.", this);
                return;
            }

            moveAction = FindAction(actionMap, moveActionName);
            rollDiceAction = FindAction(actionMap, rollDiceActionName);
            chargeAction = FindAction(actionMap, chargeActionName);
            roarAction = FindAction(actionMap, roarActionName);
            stompAction = FindAction(actionMap, stompActionName);
        }

        private InputAction FindAction(InputActionMap actionMap, string actionName)
        {
            InputAction action = actionMap.FindAction(actionName);

            if (action == null)
            {
                Debug.LogError($"MonsterCharacter could not find '{actionMapName}/{actionName}'.", this);
                return null;
            }

            // Only disable actions this script turned on.
            if (!action.enabled)
            {
                action.Enable();
                enabledActions.Add(action);
            }

            return action;
        }

        private void OnDestroy()
        {
            foreach (InputAction action in enabledActions)
                action.Disable();
        }

        // Turns the Move action into one grid step, once per press.
        private Vector2Int ReadMoveDirection()
        {
            Vector2 value = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector2Int direction = Vector2Int.zero;

            if (value.sqrMagnitude > 0.25f)
            {
                direction = Mathf.Abs(value.x) >= Mathf.Abs(value.y)
                    ? new Vector2Int(value.x > 0f ? 1 : -1, 0)
                    : new Vector2Int(0, value.y > 0f ? 1 : -1);
            }

            bool newPress = direction != Vector2Int.zero && direction != heldDirection;
            heldDirection = direction;
            return newPress ? direction : Vector2Int.zero;
        }

        private static bool Pressed(InputAction action) => action != null && action.WasPressedThisFrame();

        // The Monster can be initialized while still inactive (before Awake), so both are created on first use.
        private MonsterAbilityEffects Effects
        {
            get
            {
                if (effects == null)
                    effects = GetComponent<MonsterAbilityEffects>();
                if (effects == null)
                    effects = gameObject.AddComponent<MonsterAbilityEffects>();
                return effects;
            }
        }

        private void Awake()
        {
            SetupBody();
        }

        // Swaps the placeholder footprint diamond for the Monster drawing, starting forward (down and to the left).
        private void SetupBody()
        {
            if (body != null || frontSprite == null || backSprite == null)
                return;

            var drawing = new GameObject("Monster Body");
            drawing.transform.SetParent(transform, false);
            drawing.transform.localScale = new Vector3(spriteScale, spriteScale, 1f);
            body = drawing.AddComponent<SpriteRenderer>();

            MeshRenderer placeholder = GetComponent<MeshRenderer>();
            if (placeholder != null)
                placeholder.enabled = false;

            facingBack = false;
            facingRight = false;
            RefreshFacing();
        }

        // Turns the drawing toward the on-screen direction the Monster just moved.
        // Down-left: front. Down-right: front flipped. Up-right: back. Up-left: back flipped.
        private void FaceToward(Vector3 screenDirection)
        {
            if (body == null)
                return;

            const float threshold = 0.0001f;
            if (Mathf.Abs(screenDirection.y) > threshold) facingBack = screenDirection.y > 0f;
            if (Mathf.Abs(screenDirection.x) > threshold) facingRight = screenDirection.x > 0f;
            RefreshFacing();
        }

        private void RefreshFacing()
        {
            Sprite sprite = facingBack ? backSprite : frontSprite;
            body.sprite = sprite;
            body.flipX = facingBack ? !facingRight : facingRight;

            // Stand the drawing's feet on the middle of the 2x2 footprint.
            body.transform.localPosition = new Vector3(0f, -sprite.bounds.min.y * spriteScale, 0f);
        }

        // Draws the Monster in front of or behind players the same way players sort against each other.
        private void LateUpdate()
        {
            if (body == null || map == null)
                return;

            // The transform sits at the footprint's center; its front tile is one row closer to the camera.
            float row = map.transform.InverseTransformPoint(transform.position).y / (map.TileHeight * 0.5f) - 1f;
            body.sortingOrder = 505 - Mathf.RoundToInt(row * 10f) + 1;
            Effects.SetDashSortingOrder(body.sortingOrder - 1);
            // A visible wind-up gives local players and online guests the same warning.
            body.color = aiWarning > 0 ? Color.Lerp(Color.white, aiSettings.warningColor,
                .65f + .2f * Mathf.Sin(Time.time * 12f)) : Color.white;
        }

        private void Start()
        {
            if (map == null)
                map = FindFirstObjectByType<SurvivalMap>();

            if (turnSystem == null)
                turnSystem = FindFirstObjectByType<TurnSystemController>();

            if (players == null || players.Length == 0)
                players = FindObjectsByType<PlayerCharacter>(
                    FindObjectsSortMode.None);

            if (map == null || turnSystem == null)
            {
                Debug.LogError("MonsterCharacter needs a SurvivalMap and TurnSystemController.");
                enabled = false;
                return;
            }

            transform.position = GetFootprintWorldPosition(gridPosition);

            if (!aiControlled)
                SetupInputActions();
        }

        // Initializes the Monster for a new Survival Mode match.
        public void Initialize(SurvivalMap survivalMap, TurnSystemController turns,
            PlayerCharacter[] participants, Vector2Int spawnPosition)
        {
            map = survivalMap;
            turnSystem = turns;
            players = participants;
            gridPosition = spawnPosition;
            aiPerception = new MonsterBotPerception();
            aiWarning = 0;
            aiPatrolCell = null;
            aiSearchedSpots.Clear();
            aiDecisionTimer = aiSettings.decisionSeconds;
            movesUsed = 0;
            turnStarted = false;
            isMoving = false;

            transform.position = GetFootprintWorldPosition(gridPosition);
            Effects.StopDash(true);
            SetupBody();
            if (body != null)
            {
                facingBack = false;
                facingRight = false;
                RefreshFacing();
            }
            Debug.Log("Monster initialized. Grid: " + gridPosition
    + ", World: " + transform.position);
        }

        // Copy the host's monster pose and movement state for guest presentation.
        public void ApplyOnlinePose(Vector2Int cell, Vector3 position, int roll, int moves, bool rolled, bool rolling,
            int chargeCooldown, int roarCooldown, int stompCooldown)
        {
            // A cooldown that just went up means the host used that ability, so play its visual here too.
            bool usedCharge = hasOnlinePose && chargeCooldown > ChargeCooldownRemaining;
            bool usedRoar = hasOnlinePose && roarCooldown > RoarCooldownRemaining;
            bool usedStomp = hasOnlinePose && stompCooldown > StompCooldownRemaining;

            if (hasOnlinePose)
                FaceToward(position - transform.position);
            hasOnlinePose = true;

            gridPosition = cell;
            transform.position = position;
            rolledMoves = roll;
            movesUsed = Mathf.Max(0, roll - moves);
            hasRolled = rolled;
            isRolling = rolling;
            chargeReadyTurn = monsterTurn + chargeCooldown;
            roarReadyTurn = monsterTurn + roarCooldown;
            stompReadyTurn = monsterTurn + stompCooldown;

            if (usedCharge)
                Effects.DashFor(this.chargeDistance * moveDuration + 0.1f);
            if (usedRoar)
                PlayRoarEffect();
            if (usedStomp)
                PlayStompEffect();
        }

        public bool OnlinePlayerControlled { get; set; }

        // The slot owner reads the same action map used in local Survival.
        public void SendOnlineInput(System.Action<string, Vector2Int> send)
        {
            SetupInputActions();
            var direction = ReadMoveDirection();
            if (Pressed(rollDiceAction)) send("roll", default);
            if (Pressed(chargeAction)) send("charge", default);
            if (direction != Vector2Int.zero) send("move", direction);
            if (Pressed(roarAction)) send("roar", default);
            if (Pressed(stompAction)) send("stomp", default);
        }

        // Accept the remote monster's current movement and actions through its existing input handling.
        public void ReceiveOnlineInput(string action, Vector2Int direction)
        {
            if (!OnlinePlayerControlled || !turnStarted || isMoving || turnSystem.CurrentTurnOwner != TurnOwner.Enemy) return;
            if (action == "roll" && !hasRolled && !isRolling) { StartCoroutine(RollDice()); return; }
            if (isChoosingChargeDirection)
            {
                if (action == "move" && Mathf.Abs(direction.x) + Mathf.Abs(direction.y) == 1) TryCharge(direction);
                return;
            }
            switch (action)
            {
                case "charge" when monsterTurn >= chargeReadyTurn: isChoosingChargeDirection = true; break;
                case "move" when Mathf.Abs(direction.x) + Mathf.Abs(direction.y) == 1: TryMove(direction); break;
                case "roar": TryRoar(); break;
                case "stomp": TryStomp(); break;
            }
        }

        private void Update()
        {
            if (Escape4Now.Multiplayer.LanMultiplayerSession.IsClient) return;
            if (map == null || turnSystem == null || isMoving)
                return;

            if (Time.timeScale <= 0f)
                return;

            if (Escape4Now.Multiplayer.LocalMultiplayerSession.GameplayPaused)
                return;

            if (turnSystem.CurrentTurnOwner != TurnOwner.Enemy)
            {
                turnStarted = false;
                return;
            }

            if (!turnStarted)
                BeginMonsterTurn();

            if (!turnStarted || turnSystem.CurrentTurnOwner != TurnOwner.Enemy)
                return;

            if (aiControlled)
                TakeAITurn();
            else if (!OnlinePlayerControlled)
                ReadMonsterInput();
        }


        // Checks whether all four tiles of the Monster's footprint are walkable.
        private bool IsFootprintWalkable(Vector2Int anchor)
        {
            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    Vector2Int cell = anchor + new Vector2Int(x, y);

                    if (!map.IsWalkable(cell))
                        return false;
                }
            }

            return true;
        }

        // Returns the world position at the center of the Monster's footprint.
        private Vector3 GetFootprintWorldPosition(Vector2Int anchor)
        {
            return map.GridToWorld(new Vector2(anchor.x + 0.5f, anchor.y + 0.5f));
        }

        // Checks whether a tile is inside the square affected by Roar and Stomp.
        private bool IsInsideAbilityArea(Vector2Int cell)
        {
            bool insideArea = cell.x >= gridPosition.x - AbilityAreaPadding
                && cell.x <= gridPosition.x + 1 + AbilityAreaPadding
                && cell.y >= gridPosition.y - AbilityAreaPadding
                && cell.y <= gridPosition.y + 1 + AbilityAreaPadding;

            return insideArea && HasClearAbilityPath(cell);
        }

        // Grid point at the middle of the Monster's 2x2 footprint.
        private Vector2 FootprintCenter => new Vector2(gridPosition.x + 0.5f, gridPosition.y + 0.5f);

        // Red burst that grows from the Monster's body out to the edge of the Roar area and no further.
        private void PlayRoarEffect()
        {
            if (map != null)
                Effects.PlayRoar(map, FootprintCenter, 1f, AbilityAreaPadding + 1f);
        }

        // Lights up every tile Stomp reaches for the moment of the cast.
        private void PlayStompEffect()
        {
            if (map == null)
                return;

            var cells = new List<Vector2Int>();
            for (int x = gridPosition.x - AbilityAreaPadding; x <= gridPosition.x + 1 + AbilityAreaPadding; x++)
            {
                for (int y = gridPosition.y - AbilityAreaPadding; y <= gridPosition.y + 1 + AbilityAreaPadding; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (map.IsWalkable(cell) && IsInsideAbilityArea(cell))
                        cells.Add(cell);
                }
            }

            Effects.PlayStomp(map, FootprintCenter, cells);
        }

        // Checks whether the ability has a clear path from the Monster.
        private bool HasClearAbilityPath(Vector2Int cell)
        {
            Vector2Int start = new Vector2Int(
                Mathf.Clamp(cell.x, gridPosition.x, gridPosition.x + 1),
                Mathf.Clamp(cell.y, gridPosition.y, gridPosition.y + 1)
            );

            int steps = Mathf.Max(
                Mathf.Abs(cell.x - start.x),
                Mathf.Abs(cell.y - start.y)
            );

            for (int i = 1; i <= steps; i++)
            {
                Vector2 position = Vector2.Lerp(
                    start, cell, (float)i / steps
                );

                Vector2Int tile = Vector2Int.RoundToInt(position);

                if (!map.IsWalkable(tile))
                    return false;
            }

            return true;
        }

        // Measures the Manhattan distance from a tile to the nearest tile in the Monster's footprint.
        private int GetDistanceToFootprint(Vector2Int cell)
        {
            int distanceX = 0;
            int distanceY = 0;

            if (cell.x < gridPosition.x)
                distanceX = gridPosition.x - cell.x;
            else if (cell.x > gridPosition.x + 1)
                distanceX = cell.x - (gridPosition.x + 1);

            if (cell.y < gridPosition.y)
                distanceY = gridPosition.y - cell.y;
            else if (cell.y > gridPosition.y + 1)
                distanceY = cell.y - (gridPosition.y + 1);

            return distanceX + distanceY;
        }

        // Damages players on tiles newly entered by the Monster, without repeating damage on overlapping tiles.
        private bool DamagePlayersOnNewTiles(Vector2Int previousAnchor, Vector2Int newAnchor)
        {
            bool hitPlayer = false;

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    Vector2Int cell = newAnchor + new Vector2Int(x, y);

                    if (cell.x >= previousAnchor.x && cell.x <= previousAnchor.x + 1
                        && cell.y >= previousAnchor.y && cell.y <= previousAnchor.y + 1)
                        continue;

                    if (DamagePlayersAt(cell, newAnchor - previousAnchor))
                        hitPlayer = true;
                }
            }

            return hitPlayer;
        }

        // Damages and knocks back a player hit by the Monster's movement.
        private bool DamagePlayersAt(Vector2Int position, Vector2Int monsterDirection)
        {
            bool hitPlayer = false;

            foreach (PlayerCharacter player in players)
            {
                if (player == null || !player.isActiveAndEnabled || player.Health <= 0)
                    continue;

                if (player.GridPosition != position)
                    continue;

                player.TakeMonsterCollision(monsterDirection);
                hitPlayer = true;
            }

            return hitPlayer;
        }


        // Resets movement and requires a dice roll at the start of each turn.
        private void BeginMonsterTurn()
        {
            // Skips the Monster's next turn after a Charge crash.
            if (mustSkipNextTurn)
            {
                mustSkipNextTurn = false;
                turnStarted = false;
                turnSystem.AdvanceTurn();
                return;
            }

            turnStarted = true;
            movesUsed = 0;
            rolledMoves = 0;
            hasRolled = false;
            monsterTurn++;
            aiWarning = 0;
            aiDecisionTimer = aiSettings.decisionSeconds;
        }

        // Sets the Monster's movement allowance from its dice roll.
        public void SetMovementFromRoll(int roll)
        {
            if (!turnStarted ||
                turnSystem.CurrentTurnOwner != TurnOwner.Enemy ||
                hasRolled)
                return;

            rolledMoves = Mathf.Clamp(roll, 1, maximumMoves);
            hasRolled = true;
        }

        // Reads the Monster action map: Move, Roll Dice, Charge, Roar and Stomp.
        private void ReadMonsterInput()
        {
            if (moveAction == null)
                SetupInputActions();

            if (moveAction == null)
                return;

            Vector2Int direction = ReadMoveDirection();

            // Rolls once per Monster turn, from 1 to 4.
            if (!hasRolled && !isRolling && Pressed(rollDiceAction))
            {
                StartCoroutine(RollDice());
                return;
            }

            // After Charge is pressed, the next Move press picks the Charge direction.
            if (isChoosingChargeDirection)
            {
                if (direction != Vector2Int.zero)
                    TryCharge(direction);

                return;
            }

            if (Pressed(chargeAction) && monsterTurn >= chargeReadyTurn && !isMoving)
            {
                isChoosingChargeDirection = true;
                return;
            }

            if (direction != Vector2Int.zero)
                TryMove(direction);

            if (Pressed(roarAction))
                TryRoar();

            if (Pressed(stompAction))
                TryStomp();
        }

        // Moves the Monster one tile if its entire footprint can fit, then damages players on newly entered tiles.
        private void TryMove(Vector2Int direction)
        {
            if (!hasRolled || movesUsed >= rolledMoves || isMoving)
                return;

            Vector2Int destination = gridPosition + direction;

            if (!IsFootprintWalkable(destination))
                return;

            StartMovement(new List<Vector2Int> { destination });
        }

        // Charges in the selected direction without using normal movement.
        private void TryCharge(Vector2Int direction)
        {
            isChoosingChargeDirection = false;

            if (monsterTurn < chargeReadyTurn || isMoving)
                return;

            var path = new List<Vector2Int>();
            Vector2Int destination = gridPosition;
            bool hitObstacle = false;

            for (int i = 0; i < chargeDistance; i++)
            {
                destination += direction;

                if (!IsFootprintWalkable(destination))
                {
                    hitObstacle = true;
                    break;
                }

                path.Add(destination);
            }

            chargeReadyTurn = monsterTurn + chargeCooldown + 1;

            if (hitObstacle)
                chargeCrashed = true;

            if (path.Count == 0)
            {
                if (chargeCrashed)
                {
                    chargeCrashed = false;
                    mustSkipNextTurn = true;
                    EndMonsterTurn();
                }

                return;
            }

            isCharging = true;
            Effects.StartDash();
            StartMovement(path);
        }

        // Slows living players inside the Monster's two-tile Roar area.
        private void TryRoar()
        {
            if (monsterTurn < roarReadyTurn || isMoving)
                return;

            bool affectedPlayer = false;

            foreach (PlayerCharacter player in players)
            {
                if (player == null || !player.isActiveAndEnabled
                    || player.Health <= 0)
                    continue;

                if (IsInsideAbilityArea(player.GridPosition))
                {
                    player.ApplyMonsterSlow();
                    affectedPlayer = true;
                    Debug.Log("Roar affected player: " + player.name);
                }
            }
            roarReadyTurn = monsterTurn + roarCooldown + 1;
            PlayRoarEffect();
        }

        // Damages every living player inside the Monster's two-tile Stomp area.
        private void TryStomp()
        {
            if (monsterTurn < stompReadyTurn || isMoving)
            {
                Debug.Log("Stomp is on cooldown or the Monster is moving.");
                return;
            }

            bool hitPlayer = false;

            foreach (PlayerCharacter player in players)
            {
                if (player == null || !player.isActiveAndEnabled
                    || player.Health <= 0)
                    continue;

                Debug.Log("Stomp check: Monster " + gridPosition
                    + ", Player " + player.name + " " + player.GridPosition);

                if (IsInsideAbilityArea(player.GridPosition))
                {
                    Debug.Log("Stomp hit player: " + player.name);

                    // Stomp uses the same push as running into someone, so a cornered survivor gets thrown clear.
                    player.TakeMonsterCollision(AwayFromMonster(player.GridPosition));
                    hitPlayer = true;
                }
            }

            stompReadyTurn = monsterTurn + stompCooldown + 1;
            PlayStompEffect();
        }

        // Starts moving through the selected path one tile at a time.
        private void StartMovement(List<Vector2Int> path)
        {
            if (movementRoutine != null)
                StopCoroutine(movementRoutine);

            movementRoutine = StartCoroutine(MoveAlongPath(path));
        }

        // Animates movement and checks for player collisions after each tile.
        private IEnumerator MoveAlongPath(List<Vector2Int> path)
        {
            isMoving = true;

            foreach (Vector2Int destination in path)
            {
                Vector2Int previousAnchor = gridPosition;

                Vector3 start = transform.position;
                Vector3 end = GetFootprintWorldPosition(destination);
                FaceToward(end - start);
                float elapsed = 0f;

                while (elapsed < moveDuration)
                {
                    elapsed += Time.deltaTime;
                    transform.position = Vector3.Lerp(
                        start, end, elapsed / moveDuration);
                    yield return null;
                }

                transform.position = end;
                gridPosition = destination;

                // Charge movement does not use the dice-roll allowance.
                if (!isCharging)
                    movesUsed++;

                bool hitPlayer = DamagePlayersOnNewTiles(
                    previousAnchor, gridPosition);

                if (hitPlayer && !isCharging)
                    break;

                // Ends a normal movement turn when the roll is used up.
                if (!isCharging && hasRolled && movesUsed >= rolledMoves)
                    break;
            }

            isMoving = false;
            movementRoutine = null;
            Effects.StopDash(false);

            // A Charge crash ends the current turn and schedules a skipped turn.
            if (isCharging && chargeCrashed)
            {
                isCharging = false;
                chargeCrashed = false;
                mustSkipNextTurn = true;
                EndMonsterTurn();
                yield break;
            }

            // Save whether this was a Charge before resetting its state.
            bool wasCharging = isCharging;
            isCharging = false;

            // Only normal movement can end the turn because the dice roll is used up.
            if (!wasCharging && hasRolled && movesUsed >= rolledMoves)
            {
                EndMonsterTurn();
            }
        }

        // Damages every living player occupying the specified tile.
        private bool DamagePlayersAt(Vector2Int position)
        {
            bool hitPlayer = false;

            foreach (PlayerCharacter player in players)
            {
                if (player == null || !player.isActiveAndEnabled
                    || player.Health <= 0 || player.GridPosition != position)
                    continue;

                Debug.Log("Monster hit " + player.name + " at " + position);
                player.TakeDamage();
                hitPlayer = true;
            }

            return hitPlayer;
        }

        // Gets the direction toward the closest player relative to the Monster's footprint.
        private Vector2Int GetMovementDirection()
        {
            PlayerCharacter target = FindClosestPlayer();

            if (target == null)
                return Vector2Int.zero;

            Vector2Int targetPosition = target.GridPosition;

            int nearestX = Mathf.Clamp(
                targetPosition.x, gridPosition.x, gridPosition.x + 1);

            int nearestY = Mathf.Clamp(
                targetPosition.y, gridPosition.y, gridPosition.y + 1);

            int differenceX = targetPosition.x - nearestX;
            int differenceY = targetPosition.y - nearestY;

            if (differenceX == 0 && differenceY == 0)
                return Vector2Int.zero;

            if (Mathf.Abs(differenceX) >= Mathf.Abs(differenceY)
                && differenceX != 0)
            {
                return new Vector2Int(
                    differenceX > 0 ? 1 : -1, 0);
            }

            return new Vector2Int(
                0, differenceY > 0 ? 1 : -1);
        }

        // Finds the living player closest to the Monster's footprint.
        private PlayerCharacter FindClosestPlayer()
        {
            PlayerCharacter closest = null;
            int shortestDistance = int.MaxValue;

            foreach (PlayerCharacter player in players)
            {
                if (player == null || !player.isActiveAndEnabled
                    || player.Health <= 0)
                    continue;

                int distance = GetDistanceToFootprint(player.GridPosition);

                if (distance < shortestDistance)
                {
                    shortestDistance = distance;
                    closest = player;
                }
            }

            return closest;
        }

        // Rolls the Monster's dice and displays the result after a short animation.
        private IEnumerator RollDice()
        {
            isRolling = true;
            yield return new WaitForSecondsRealtime(0.6f);

            // The die goes from 1 to Maximum Moves, which is set on this component in the scene.
            SetMovementFromRoll(Random.Range(1, maximumMoves + 1));
            isRolling = false;

            Debug.Log("Monster rolled " + rolledMoves);
        }

        // Car Alarm: returns the sounding car while the Monster is still on its way to it.
        // Reaching the car (next to its footprint) ends the lure for that alarm.
        public bool FollowingCarAlarm(out Vector2Int car)
        {
            car = default;
            var alarm = followCarAlarms && map != null && map.Events != null && map.Events.Environment != null
                ? map.Events.Environment.CarAlarm : null;
            if (alarm == null || alarm == reachedAlarm)
                return false;
            car = alarm.CarCell;
            if (GetDistanceToFootprint(car) > 1)
                return true;
            reachedAlarm = alarm;
            return false;
        }

        private List<Vector2Int> FindPathToSurvivor()
        {
            List<Vector2Int> targets = new List<Vector2Int>();

            foreach (PlayerCharacter survivor in players)
            {
                if (survivor == null || !survivor.isActiveAndEnabled
                    || survivor.Health <= 0)
                    continue;

                targets.Add(survivor.GridPosition);
            }

            return FindPathToCells(targets);
        }

        // Finds the shortest path that brings the Monster's footprint closest to any target cell.
        private List<Vector2Int> FindPathToCells(List<Vector2Int> targets)
        {
            Vector2Int start = gridPosition;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> previous =
                new Dictionary<Vector2Int, Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

            Vector2Int[] directions =
            {
                Vector2Int.up,
                Vector2Int.down,
                Vector2Int.left,
                Vector2Int.right
            };

            queue.Enqueue(start);
            visited.Add(start);

            Vector2Int closestPosition = start;
            int closestDistance = int.MaxValue;

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                // Find the closest target to this position.
                foreach (Vector2Int position in targets)
                {
                    // Distance from the target to the 2x2 footprint.
                    int distanceX = Mathf.Max(0,
                        Mathf.Max(current.x - position.x,
                            position.x - (current.x + 1)));

                    int distanceY = Mathf.Max(0,
                        Mathf.Max(current.y - position.y,
                            position.y - (current.y + 1)));

                    int distance = distanceX + distanceY;

                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestPosition = current;
                    }

                    // A target is inside the Monster's footprint.
                    if (distance == 0)
                    {
                        closestPosition = current;
                        break;
                    }
                }

                if (closestDistance == 0)
                    break;

                // Search all positions the Monster can reach.
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;

                    if (visited.Contains(next) || !IsFootprintWalkable(next))
                        continue;

                    visited.Add(next);
                    previous[next] = current;
                    queue.Enqueue(next);
                }
            }
            // Reconstruct the path to the closest reachable position.
            List<Vector2Int> path = new List<Vector2Int>();
            Vector2Int step = closestPosition;

            while (step != start)
            {
                path.Add(step);
                step = previous[step];
            }

            path.Reverse();
            return path;
        }

        // Choose a direction from a visible target, then commit during the warning.
        // Do not inspect the whole charge route to guarantee avoiding the crash penalty.
        private Vector2Int GetAIChargeDirection(PlayerCharacter target)
        {
            if (target == null || monsterTurn < chargeReadyTurn || GetDistanceToFootprint(target.GridPosition) > chargeDistance)
                return Vector2Int.zero;
            Vector2Int cell = target.GridPosition, direction = Vector2Int.zero;
            if (cell.y >= gridPosition.y && cell.y <= gridPosition.y + 1)
                direction = cell.x < gridPosition.x ? Vector2Int.left : cell.x > gridPosition.x + 1 ? Vector2Int.right : Vector2Int.zero;
            else if (cell.x >= gridPosition.x && cell.x <= gridPosition.x + 1)
                direction = cell.y < gridPosition.y ? Vector2Int.down : Vector2Int.up;
            return direction != Vector2Int.zero && IsFootprintWalkable(gridPosition + direction) ? direction : Vector2Int.zero;
        }

        // Queue one action. Its warning shows before the ability runs.
        private void PrepareAIAbility(int ability, Vector2Int direction)
        {
            aiWarning = ability;
            aiChargeDirection = direction;
            aiDecisionTimer = Mathf.Max(.1f, aiSettings.abilityWarningSeconds);
            if (ability == 1) FaceToward(map.GridToWorld(gridPosition + direction) - map.GridToWorld(gridPosition));
        }

        // Chase the target. If nobody can be seen (See Whole Map off, or a Blackout), search where survivors go.
        private List<Vector2Int> FindAISearchPath()
        {
            if (aiPerception.LastKnownCell.HasValue)
            {
                var path = FindPathToCells(new List<Vector2Int> { aiPerception.LastKnownCell.Value });
                if (path.Count > 0) return path;
                // Already as close as it can get to a survivor it can see, so stay put and end the turn
                // instead of walking away. Only forget the spot once nobody is there.
                if (aiPerception.VisibleTarget != null) return path;
                aiPerception.ForgetLocation();
            }
            if (aiPatrolCell.HasValue)
            {
                var path = FindPathToCells(new List<Vector2Int> { aiPatrolCell.Value });
                if (path.Count > 0) return path;
                aiPatrolCell = null;
            }
            // Nobody in sight: check the places survivors have to go, the unfinished task stations and the
            // exits, nearest first. Everyone can see these on the map, so this uses no hidden positions.
            aiPatrolCell = NextSearchSpot();
            if (aiPatrolCell.HasValue)
            {
                var path = FindPathToCells(new List<Vector2Int> { aiPatrolCell.Value });
                if (path.Count > 0) return path;
                aiPatrolCell = null;
            }
            // No reachable station or exit: wander. A bounded search also handles maps where the 2x2 monster has few open routes.
            var choices = new List<Vector2Int>();
            foreach (var direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                for (int step = 1; step <= aiSettings.detectionTiles; step++)
                {
                    var cell = gridPosition + direction * step;
                    if (!IsFootprintWalkable(cell)) break;
                    choices.Add(cell);
                }
            if (choices.Count == 0) return new List<Vector2Int>();
            aiPatrolCell = choices[Random.Range(0, choices.Count)];
            return FindPathToCells(new List<Vector2Int> { aiPatrolCell.Value });
        }

        // True once the survivors have unlocked the exits.
        private bool ExitsOpen => surviving != null ? surviving.ExitsUnlocked
            : (surviving = FindFirstObjectByType<Escape4Now.GameModes.SurvivalModeController>()) != null && surviving.ExitsUnlocked;
        private Escape4Now.GameModes.SurvivalModeController surviving;

        // Go to the place the target is heading for if the monster can get there first, instead of following
        // behind them: the nearest exit once they're open, or the nearest unfinished task before that.
        // Returns an empty path when it is already waiting there.
        private bool TryCutOff(PlayerCharacter target, out List<Vector2Int> path)
        {
            path = null;
            if (map == null || map.Objectives == null) return false;
            // Right next to the target, just chase them.
            if (GetDistanceToFootprint(target.GridPosition) <= 2) return false;
            var goals = new List<Vector2Int>();
            if (ExitsOpen)
            {
                if (!aiSettings.cutOffAtExits) return false;
                goals.AddRange(map.Objectives.Exits);
            }
            else
            {
                if (!aiSettings.cutOffAtTasks) return false;
                foreach (var task in map.Objectives.Tasks)
                    if (!task.Completed) goals.Add(task.Cell);
            }
            Vector2Int? goal = null;
            foreach (var cell in goals)
                if (!goal.HasValue || SurvivalObjectiveLayout.Distance(target.GridPosition, cell) < SurvivalObjectiveLayout.Distance(target.GridPosition, goal.Value)) goal = cell;
            if (!goal.HasValue || GetDistanceToFootprint(goal.Value) > SurvivalObjectiveLayout.Distance(target.GridPosition, goal.Value)) return false;
            path = FindPathToCells(new List<Vector2Int> { goal.Value });
            return true;
        }

        // The straight direction from the monster's body to a tile, for pushing a survivor away from it.
        private Vector2Int AwayFromMonster(Vector2Int cell)
        {
            var nearest = new Vector2Int(Mathf.Clamp(cell.x, gridPosition.x, gridPosition.x + 1),
                Mathf.Clamp(cell.y, gridPosition.y, gridPosition.y + 1));
            Vector2Int away = cell - nearest;
            if (away == Vector2Int.zero) away = cell - gridPosition;
            return Mathf.Abs(away.x) >= Mathf.Abs(away.y) ? new Vector2Int(away.x >= 0 ? 1 : -1, 0) : new Vector2Int(0, away.y >= 0 ? 1 : -1);
        }

        // The nearest unfinished task station or exit not searched yet. Once all have been checked, start over.
        private Vector2Int? NextSearchSpot()
        {
            if (map == null || map.Objectives == null) return null;
            var spots = new List<Vector2Int>();
            foreach (var task in map.Objectives.Tasks)
                if (!task.Completed) spots.Add(task.Cell);
            spots.AddRange(map.Objectives.Exits);
            // Spots right next to the monster count as searched.
            foreach (var spot in spots)
                if (GetDistanceToFootprint(spot) <= 2) aiSearchedSpots.Add(spot);
            spots.RemoveAll(spot => aiSearchedSpots.Contains(spot));
            if (spots.Count == 0)
            {
                aiSearchedSpots.Clear();
                return null;
            }
            Vector2Int best = spots[0];
            foreach (var spot in spots)
                if (GetDistanceToFootprint(spot) < GetDistanceToFootprint(best)) best = spot;
            // Mark the choice now so an unreachable station is not selected again on every decision.
            aiSearchedSpots.Add(best);
            return best;
        }

        private void TakeAITurn()
        {
            if (isMoving) return;
            aiDecisionTimer -= Time.deltaTime;
            if (aiDecisionTimer > 0) return;
            aiDecisionTimer = Mathf.Max(.1f, aiSettings.decisionSeconds);

            if (aiWarning > 0)
            {
                // The warning has finished. Use the committed action through the normal ability checks.
                int ability = aiWarning;
                aiWarning = 0;
                if (ability == 1) TryCharge(aiChargeDirection);
                else if (ability == 2) TryRoar();
                else { TryStomp(); EndMonsterTurn(); }
                return;
            }
            if (!hasRolled)
            {
                if (!isRolling) StartCoroutine(RollDice());
                return;
            }
            aiPerception.Observe(map, gridPosition, players, monsterTurn, aiSettings, ExitsOpen);
            PlayerCharacter target = aiPerception.VisibleTarget;
            // Seeing someone stops the search. After losing them it starts a new one.
            if (target != null) { aiSearchedSpots.Clear(); aiPatrolCell = null; }
            bool lured = FollowingCarAlarm(out Vector2Int car);
            if (!lured && target != null)
            {
                // Walk toward the chosen survivor, but attack any survivor in sight that is in reach,
                // trying the chosen one first.
                var inSight = new List<PlayerCharacter>(aiPerception.Visible);
                inSight.Remove(target);
                inSight.Insert(0, target);
                foreach (var survivor in inSight)
                {
                    Vector2Int direction = GetAIChargeDirection(survivor);
                    if (direction != Vector2Int.zero) { PrepareAIAbility(1, direction); return; }
                }
                bool inArea = inSight.Exists(survivor => IsInsideAbilityArea(survivor.GridPosition));
                if (monsterTurn >= roarReadyTurn && inArea) { PrepareAIAbility(2, Vector2Int.zero); return; }
                if (monsterTurn >= stompReadyTurn && inArea) { PrepareAIAbility(3, Vector2Int.zero); return; }
            }
            if (movesUsed >= rolledMoves) { EndMonsterTurn(); return; }
            var pathToMove = lured ? FindPathToCells(new List<Vector2Int> { car })
                : target != null && TryCutOff(target, out var guard) ? guard : FindAISearchPath();
            if (lured && pathToMove.Count == 0)
            {
                reachedAlarm = map.Events.Environment.CarAlarm;
                pathToMove = FindAISearchPath();
            }
            if (pathToMove.Count == 0) { EndMonsterTurn(); return; }
            TryMove(pathToMove[0] - gridPosition);
        }

        // Finishes the Monster turn and returns control to the player turn cycle.
        private void EndMonsterTurn()
        {
            if (isMoving)
                return;

            turnStarted = false;
            aiWarning = 0;
            turnSystem.AdvanceTurn();
        }
    }
}
