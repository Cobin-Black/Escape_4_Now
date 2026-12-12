using System;
using Escape4Now.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Escape4Now.Arena
{
    // One shared player adapter, not a second identity or health system.
    [RequireComponent(typeof(PlayerCharacter), typeof(ArenaLocalInput))]
    public sealed class ArenaParticipant : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(.1f)]
        private float speed = 4;
        [SerializeField, Min(.01f)]
        private float collisionStep = .08f;
        [SerializeField, Min(0), Tooltip("Visible units per second squared. Zero gives instant response; releasing input always stops ordinary movement.")]
        private float acceleration = 48;
        [SerializeField, Range(0, .4f)]
        private float inputDeadzone = .12f;
        [Header("Wall and Corner Sliding")]
        [SerializeField, Range(1, 5)]
        private int slideContacts = 3;
        [SerializeField, Range(3, 10)]
        private int contactSearchSteps = 7;
        [SerializeField, Range(.0001f, .01f)]
        private float contactSkin = .001f;
        [Header("Player Feedback")]
        [SerializeField]
        private UnityEvent onEliminated;
        [SerializeField]
        private UnityEvent onDamaged;
        [Header("Identity Labels")]
        [SerializeField, Tooltip("Show each player's name above their character, like the name shown in Race and Survival.")]
        private bool showNameLabels = true;
        [SerializeField, Tooltip("King of the Hill label with names on. {0} is the name and {1} is the score.")]
        private string nameAndScoreFormat = "{0}  {1}";
        [SerializeField]
        private TextMesh nameLabel;
        [SerializeField]
        private TextMesh nameShadow;
        [Header("King of the Hill Invincibility")]
        [SerializeField] private float invincibilityDuration = 1f;
        [SerializeField, Min(.02f), Tooltip("Seconds between each on/off blink while invincible.")]
        private float invincibilityFlashInterval = .1f;
        [SerializeField, Range(0, 1), Tooltip("Sprite opacity during the off part of each blink.")]
        private float invincibilityFlashAlpha = .2f;
        private float invincibilityTimer;
        private SpriteRenderer[] flashRenderers;
        private float[] flashBaseAlphas;
        private bool flashing, facingBack, facingRight;
        public PlayerCharacter Character { get; private set; }
        public ArenaLocalInput Input { get; private set; }
        public ArenaMatch Match { get; private set; }
        public Vector2 Position { get; private set; }
        public bool Alive { get; private set; }
        public bool IsBot { get; private set; }
        public int Slot { get; private set; }
        public int InitialHealth { get; private set; }
        public float SpeedMultiplier { get; set; } = 1;
        public float EffectRemaining { get; set; }
        public bool Shield { get; set; }
        public int EraserBlocksRemaining { get; private set; }
        public bool HasEraserShield => EraserBlocksRemaining > 0;
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public Vector2 ScreenVelocity { get; private set; }
        public bool IsInvincible => invincibilityTimer > 0;
        public float InvincibilityRemaining => invincibilityTimer;
        // Attack along the same floor axis as the character's visible diagonal facing.
        public Vector2 AttackDirection => facingBack
            ? (facingRight ? Vector2.right : Vector2.up)
            : (facingRight ? Vector2.down : Vector2.left);

        // Guests copy the host's dash count, so the dash sound plays on every screen.
        public void ApplyOnlineDashCount(int count) => DashCount = Mathf.Max(0, count);

        // The host owns protection; guests only copy its timer and show the same blinking.
        public void ApplyOnlineInvincibility(float seconds)
        {
            invincibilityTimer = Mathf.Max(0, seconds);
            if (invincibilityTimer <= 0) StopInvincibilityFlash();
        }

        // Keep the sprite and attack direction facing the same way when movement changes.
        private void Face(Vector2 velocity)
        {
            if (velocity.sqrMagnitude <= .0001f) return;
            FacingDirection = velocity.normalized;
            if (Mathf.Abs(velocity.y) > .0001f) facingBack = velocity.y > 0;
            if (Mathf.Abs(velocity.x) > .0001f) facingRight = velocity.x > 0;
            Character.Appearance?.FaceToward(velocity);
        }

        private Vector2 screenVelocity, eventVelocity;
        private Vector2 remoteMove;
        private bool remoteTag, remoteUseItem;
        private float lastInput;
        public int MovementRevision { get; private set; }

        // The guest keeps the same movement state as the host when correcting a prediction.
        public struct MovementState
        {
            public Vector2 position, motorVelocity, eventVelocity;
        }

        public MovementState CaptureMovement() => new MovementState
        {
            position = Position, motorVelocity = screenVelocity, eventVelocity = eventVelocity
        };

        // Restore the motor state before replaying unconfirmed guest movement.
        public void RestoreMovement(MovementState state)
        {
            SetPosition(state.position);
            screenVelocity = state.motorVelocity;
            eventVelocity = state.eventVelocity;
        }

        public void SetPresentationOffset(Vector3 offset) => transform.position = Match.Map.World(Position) + Vector3.back + offset;
        // Local Potato Pass and a pass request from the network use the same check.
        public bool TagPressed
        {
            get
            {
                if (!Match.Online || IsBot) return Input.PassPressed;
                bool pressed = remoteTag && Time.unscaledTime - lastInput < .5f;
                remoteTag = false;
                return pressed;
            }
        }

        // King of the Hill uses Attack for the held item, with the same action online.
        public bool UseItemPressed
        {
            get
            {
                if (!Match.Online || IsBot) return Input.AttackPressed;
                bool pressed = remoteUseItem && Time.unscaledTime - lastInput < .5f;
                remoteUseItem = false;
                return pressed;
            }
        }

        // Keep the latest remote movement and button presses until the host consumes them.
        public void SetOnlineInput(Vector2 move, bool tag, bool useItem = false, bool dash = false)
        {
            remoteMove = Vector2.ClampMagnitude(move, 1);
            remoteTag |= tag;
            remoteUseItem |= useItem;
            remoteDash |= dash;
            lastInput = Time.unscaledTime;
        }

        // Show the host's position, facing, health and alive state on this copy.
        public void ApplyOnlineState(Vector2 position, Vector2 velocity, int health, bool alive)
        {
            Place(position);
            ScreenVelocity = velocity;
            Face(velocity);
            Character.ApplyReplicatedHealth(health);
            Alive = alive;
            gameObject.SetActive(alive);
        }
        public event Action<ArenaParticipant> Eliminated;
        public int OnlineItemType { get; set; } = -1;
        public int OnlineItemUses { get; set; }
        public int OnlineItemMaxUses { get; set; }
        public int OnlineSwingCount { get; private set; }
        public Vector3 OnlineSwingPosition { get; private set; }
        public Vector2 OnlineSwingDirection { get; private set; }
        // Record one attack cue so guests can show its effect without repeating damage.
        public void RecordOnlineSwing()
        {
            OnlineSwingCount++;
            OnlineSwingPosition = transform.position;
            OnlineSwingDirection = Match.Map.ScreenDirection(AttackDirection).normalized;
        }
        // Reuse the existing character identity, skin and health instead of creating a second player system.
        // A bot is driven by ArenaBotController through this player's input, locally and on the online host.
        public void Initialize(ArenaMatch match, int slot, string displayName, Color color, Vector2 position, bool isBot = false)
        {
            Match = match;
            Slot = slot;
            Alive = true;
            IsBot = isBot;
            invincibilityTimer = 0;
            StopInvincibilityFlash();
            Character = GetComponent<PlayerCharacter>();
            Input = GetComponent<ArenaLocalInput>();
            if (isBot) Input.ConfigureBot();
            InitialHealth = Character.Health;
            Character.ConfigureArenaIdentity(slot + 1, displayName, color);
            Place(position);
            showScore = Match is KingOfTheHillController;

            // The name tag (ArenaNameTag) draws the label now, in the Race and Survival style, so the old
            // 3D text above the player stays hidden.
            if (nameLabel != null)
                nameLabel.gameObject.SetActive(false);
            if (nameShadow != null)
                nameShadow.gameObject.SetActive(false);
            SetLabel(0);
        }

        // What the name tag above this player says. Empty hides the tag.
        public string LabelText { get; private set; }

        // King of the Hill puts the score in the label, so it remembers which mode this player is in.
        private bool showScore;

        // The label: the player's name, their King of the Hill score, or both.
        private void SetLabel(int score)
        {
            LabelText = !showScore ? (showNameLabels ? name : "")
                : showNameLabels ? string.Format(nameAndScoreFormat, name, score) : score.ToString();
        }

        // Use this player's own controller, or their shared-keyboard layout when they have none.
        // Player 1 on keyboard uses the Input System's keyboard bindings; Players 2-4 use the backup layouts.
        public void ConfigureInput(UnityEngine.InputSystem.Gamepad pad, int keyboardLayout, System.Collections.Generic.ICollection<string> reservedKeys = null)
        {
            if (Input == null)
                Input = GetComponent<ArenaLocalInput>();
            // Bots never take a keyboard layout or controller.
            if (IsBot)
                Input.ConfigureBot();
            else if (pad != null)
                Input.ConfigureGamepad(Match.GamepadActions, pad);
            else if (keyboardLayout <= 0)
                Input.ConfigurePrimaryKeyboard(Match.GamepadActions, reservedKeys);
            else
                Input.ConfigureKeyboard(Match.InputActions, keyboardLayout);
            // Keyboard controls are shown on the setup screen (ArenaLobbyView), not during the match.
        }

        private void Update()
        {
            if (!Alive || Match == null || !Match.Playing)
            {
                StopInvincibilityFlash();
                return;
            }
            if (Match.Paused)
                return;

            // Count down invincibility after taking damage in FFA.
            if (invincibilityTimer > 0)
                invincibilityTimer = Mathf.Max(0, invincibilityTimer - Time.deltaTime);
            if (invincibilityTimer > 0) UpdateInvincibilityFlash();
            else StopInvincibilityFlash();

            // Guests animate the host's protection timer without running damage or movement rules.
            if (Match.Replica) return;

            TickEraserShield(Time.deltaTime);
            TickDash(Time.deltaTime);

            if (EffectRemaining > 0)
            {
                EffectRemaining -= Time.deltaTime;
                if (EffectRemaining <= 0)
                {
                    SpeedMultiplier = 1;
                    Shield = false;
                }
            }

            Vector2 direction = Input.Move;
            // Online people move from the input their computer sent; bots keep reading their own input on the host.
            if (Match.Online && !IsBot) direction = Time.unscaledTime - lastInput < .5f ? remoteMove : Vector2.zero;
            if (DashPressed) TryDash(direction);
            SimulateMovement(direction, Time.deltaTime);
        }

        // ---------- Dash (Hot Potato) ----------
        private Vector2 dashDirection;
        private float dashRemaining, dashSpeed;
        private bool remoteDash;

        // Seconds until this player can dash again.
        public float DashCooldownRemaining { get; private set; }
        public bool IsDashing => dashRemaining > 0f;
        // How many times this player has dashed this match (the tutorial watches it).
        public int DashCount { get; private set; }

        // The Dash button, locally or from this player's computer online.
        public bool DashPressed
        {
            get
            {
                if (!Match.Online || IsBot) return Input.DashPressed;
                bool pressed = remoteDash && Time.unscaledTime - lastInput < .5f;
                remoteDash = false;
                return pressed;
            }
        }

        // A short burst in the exact direction the player is moving (any angle, not just the four directions).
        // Standing still dashes the way the player is facing. The mode sets the distance and cooldown.
        public bool TryDash(Vector2 moveInput)
        {
            if (!(Match is HotPotatoController potato) || !potato.DashEnabled || DashCooldownRemaining > 0f || IsDashing) return false;
            Vector2 direction = moveInput.magnitude >= inputDeadzone ? moveInput.normalized : FacingDirection.normalized;
            if (direction.sqrMagnitude < .01f) return false;
            dashDirection = direction;
            dashRemaining = Mathf.Max(.01f, potato.DashSeconds);
            dashSpeed = potato.DashDistance / dashRemaining;
            DashCooldownRemaining = potato.DashCooldown;
            DashCount++;
            MovementRevision++;
            return true;
        }

        private void TickDash(float seconds)
        {
            if (DashCooldownRemaining > 0f) DashCooldownRemaining = Mathf.Max(0f, DashCooldownRemaining - seconds);
        }

        // Local players, the host, and guest predictions share acceleration, event effects and collision.
        public void SimulateMovement(Vector2 direction, float seconds)
        {
            if (!Alive || Match == null || !Match.Playing || Match.Paused || seconds <= 0) return;
            direction = Vector2.ClampMagnitude(direction, 1);
            if (direction.magnitude < inputDeadzone)
                direction = Vector2.zero;
            Vector2 target = direction * speed * SpeedMultiplier;
            // A short ramp smooths direction changes. No ordinary inertia survives input release.
            screenVelocity = direction == Vector2.zero || acceleration <= 0 ? target : Vector2.MoveTowards(screenVelocity, target, acceleration * seconds);
            // A dash overrides normal steering for its short burst; walls still stop it.
            if (dashRemaining > 0f)
            {
                screenVelocity = dashDirection * dashSpeed;
                dashRemaining = Mathf.Max(0f, dashRemaining - seconds);
            }
            Vector2 desired = Match.Map.GridDirection(screenVelocity);
            eventVelocity = Match.Events != null ? Match.Events.FilterMovement(this, desired, eventVelocity, seconds) : desired;
            Move(eventVelocity * seconds, seconds);
            Face(ScreenVelocity);
        }

        // Blink every sprite on the player (body, outline, etc.) on and off while invincible.
        private void UpdateInvincibilityFlash()
        {
            if (!flashing)
            {
                flashRenderers = GetComponentsInChildren<SpriteRenderer>(true);
                flashBaseAlphas = new float[flashRenderers.Length];
                for (int i = 0; i < flashRenderers.Length; i++)
                    flashBaseAlphas[i] = flashRenderers[i].color.a;
                flashing = true;
            }

            float elapsed = invincibilityDuration - invincibilityTimer;
            bool dim = Mathf.FloorToInt(elapsed / invincibilityFlashInterval) % 2 == 0;
            SetFlashAlpha(dim ? invincibilityFlashAlpha : 1f);
        }

        private void StopInvincibilityFlash()
        {
            if (!flashing)
                return;
            SetFlashAlpha(1f);
            flashing = false;
        }

        private void OnDisable() => StopInvincibilityFlash();

        private void SetFlashAlpha(float multiplier)
        {
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                if (flashRenderers[i] == null)
                    continue;
                Color color = flashRenderers[i].color;
                color.a = flashBaseAlphas[i] * multiplier;
                flashRenderers[i].color = color;
            }
        }

        // Small swept steps prevent tunneling; contact normals make wall sliding stable and predictable.
        public void Move(Vector2 delta) => Move(delta, Time.deltaTime);

        public void Move(Vector2 delta, float seconds)
        {
            // Visual smoothing on a guest must not change the distance moved by the motor.
            Vector3 before = Match.Map.World(Position) + Vector3.back;
            float safeStep = Mathf.Min(collisionStep, Match.Map.Settings.playerRadius);
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / Mathf.Max(.01f, safeStep)));
            delta /= steps;
            for (int i = 0; i < steps; i++)
                Position = ArenaMovementCollision.Step(this, Position, delta, slideContacts, contactSearchSteps, contactSkin);
            SetPosition(Position);
            ScreenVelocity = (Vector2)(transform.position - before) / Mathf.Max(.0001f, seconds);
        }

        public void Place(Vector2 point)
        {
            // A spawn, swap or teleport starts a new movement history on guests.
            MovementRevision++;
            SetPosition(point);
        }

        // Update the logical floor position and its matching world position together.
        private void SetPosition(Vector2 point)
        {
            ScreenVelocity = Vector2.zero;
            Position = point;
            transform.position = Match.Map.World(point) + Vector3.back;
            GetComponent<SpriteRenderer>().sortingOrder = Match.Map.Order(point) + (Match.Map.Settings.roomVisuals != null ? Match.Map.Settings.roomVisuals.playerSortingOffset : 5);
        }

        // Activate the Eraser shield with two blocks. seconds above zero makes it wear off after that long even if
        // nothing hit it; zero keeps it until it is used up (online guests copy the host's blocks this way).
        public void ActivateEraserShield(int blocks, float seconds = 0f)
        {
            EraserBlocksRemaining = blocks;
            EraserShieldRemaining = blocks > 0 ? Mathf.Max(0f, seconds) : 0f;
        }

        // Seconds until the Eraser shield wears off, or 0 when it has no time limit or is not up.
        public float EraserShieldRemaining { get; private set; }

        // Count the Eraser shield down on the game that runs the rules.
        private void TickEraserShield(float seconds)
        {
            if (EraserBlocksRemaining <= 0 || EraserShieldRemaining <= 0f) return;
            EraserShieldRemaining = Mathf.Max(0f, EraserShieldRemaining - seconds);
            if (EraserShieldRemaining <= 0f) EraserBlocksRemaining = 0;
        }

        // Forward damage to the existing health system, then notify the match if this player is eliminated.
        public void Damage(int amount)
        {
            if (!Alive || amount <= 0)
                return;

            // Ignore damage while invincible in King of the Hill.
            if (Match is KingOfTheHillController && IsInvincible)
                return;

            // Block incoming damage while the Eraser shield is active.
            if (EraserBlocksRemaining > 0)
            {
                EraserBlocksRemaining--;
                return;
            }

            for (int i = 0; i < amount && Character.Health > 0; i++)
                Character.TakeDamage();

            onDamaged?.Invoke();

            // Start invincibility after taking damage in King of the Hill.
            if (Match is KingOfTheHillController && Character.Health > 0)
            {
                invincibilityTimer = invincibilityDuration;
                UpdateInvincibilityFlash();
            }

            if (Character.Health <= 0)
                Eliminate();
        }

        // Move the player from the impact and mark the correction for online guests.
        public void Knockback(Vector2 impulse)
        {
            if (Alive)
            {
                MovementRevision++;
                Move(impulse);
            }
        }

        [ContextMenu("Testing / Eliminate Player")]
        // Remove this player from gameplay and let the mode decide whether the match is over.
        public void Eliminate()
        {
            if (!Alive)
                return;
            Alive = false;
            invincibilityTimer = 0;
            StopInvincibilityFlash();
            onEliminated?.Invoke();
            Eliminated?.Invoke(this);
            gameObject.SetActive(false);
        }

        // Bring an eliminated player back into King of the Hill.
        public void Respawn(Vector2 position)
        {
            if (Alive)
                return;

            Character.RestoreArenaHealth(InitialHealth);

            ClearRoundEffects();

            Alive = true;
            gameObject.SetActive(true);
            Place(position);
        }

        // Update the score displayed above this player's head.
        public void UpdateScoreLabel(int score)
        {
            // With name labels on, the score sits next to the player's name.
            SetLabel(score);
        }

        // Remove temporary movement, shield and flashing effects before the next round or respawn.
        public void ClearRoundEffects()
        {
            SpeedMultiplier = 1;
            EffectRemaining = 0;
            Shield = false;
            EraserBlocksRemaining = 0;
            EraserShieldRemaining = 0f;
            DashCooldownRemaining = 0f;
            dashRemaining = 0f;
            eventVelocity = screenVelocity = Vector2.zero;
            ScreenVelocity = Vector2.zero;
            invincibilityTimer = 0;
            StopInvincibilityFlash();
        }
    }
}
