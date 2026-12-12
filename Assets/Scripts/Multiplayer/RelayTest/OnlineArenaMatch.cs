using System;
using System.Collections.Generic;
using System.Linq;
using Escape4Now.Arena;
using Escape4Now.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Escape4Now.Multiplayer.RelayTesting
{
    // Shares the online movement, map and event code used by both arena modes.
    [DefaultExecutionOrder(-100)]
    public abstract class OnlineArenaMatch : OnlineModeMatch
    {
        [Header("Scene References")]
        [SerializeField, Tooltip("The local game mode controller used to run the online match.")]
        private ArenaMatch arena;
        [SerializeField] private ArenaUI arenaUI;
        [SerializeField] private OnlineRaceSession room;
        [SerializeField] private LanMultiplayerSession transport;
        [SerializeField] private OnlineArenaPresentation presentation;
        [Header("Online Input")]
        [SerializeField, Range(5, 25), Tooltip("How often to send held movement. Button presses are sent right away.")]
        private float inputUpdatesPerSecond = 20;
        [SerializeField, Tooltip("When enabled, use the first connected gamepad on this computer. Otherwise use keyboard.")]
        private bool preferGamepad = true;
        [SerializeField, Range(.001f, .25f), Tooltip("Send changed stick movement immediately when it differs by this amount.")]
        private float inputChangeThreshold = .03f;
        [SerializeField, Range(0, .3f), Tooltip("Longest wait added to the host's own input to match the guests' ping. Keeps a very slow guest from making the host's controls feel sluggish.")]
        private float maxHostInputDelay = .15f;
        // The host's own input packets, held until the guests' input would have arrived.
        private readonly Queue<(float time, InputPacket packet)> delayedHostInput = new Queue<(float time, InputPacket packet)>();

        private ArenaLocalInput input;
        private float nextInput;
        private Vector2 lastSentMovement;
        private readonly int[] appliedInput = new int[4];
        // Host only: seconds each player has moved since their latest input arrived. Guests skip this much
        // of their replay, because the host has already moved them that far.
        private readonly float[] inputAge = new float[4];
        // When each slot's latest input arrived. Negative until the first one. Players stop using an input
        // after half a second without a new one (ArenaParticipant), so the age stops counting then too.
        private readonly float[] inputArrived = { -1, -1, -1, -1 };
        private const float InputTimeout = .5f;
        protected float EstimatedTransitSeconds => room != null && room.Relay != null
            ? Mathf.Clamp((float)room.Relay.LastRoundTripMilliseconds / 2000f, 0, .25f) : 0;
        public override bool Started => started;
        private bool started;
        public override bool Finished => started && !arena.Playing;
        public override string Error => arena.Error;
        public override string Title => arena.Title;
        public override string Objective => arena.Objective;
        public override Skin_Handler ProfileSkins => arena.Skins;
        private readonly string[] names = new string[4];
        // Slots the host fills with bots. Only the host runs them; guests just show the host's snapshot.
        private bool[] botSlots;
        public override bool SupportsBots => true;
        public override void SetBotSlots(bool[] bots) => botSlots = bots != null ? (bool[])bots.Clone() : null;
        public override string SlotName(int slot) => string.IsNullOrEmpty(names[slot]) ? base.SlotName(slot) : names[slot];
        // Keep room names short and remove markup before using them in gameplay labels.
        public override void SetSlotName(int slot, string name)
        {
            name = name?.Replace("<", "").Replace(">", "").Trim();
            names[slot] = string.IsNullOrEmpty(name) ? null : name.Substring(0, Math.Min(16, name.Length));
        }
        public override Sprite SlotPortrait(int slot) => arena.Skins?.GetPlayerSkin(slot)?.front;
        public override Color SlotColor(int slot) => arena.GetPlayerColor(slot);
        protected ArenaMatch Arena => arena;

        [Serializable]
        private sealed class InputPacket
        {
            public Vector2 move;
            // These saved packet names carry Potato Pass and Attack, respectively.
            public bool tag, useItem;
            public bool dash;
            public int pause;
            public int sequence;
        }

        [Serializable]
        protected sealed class Actor
        {
            public Vector2 position, velocity;
            public int health;
            public Vector2 motorVelocity, eventVelocity;
            public int inputSequence, movementRevision;
            public float inputAge;
            public float speedMultiplier = 1;
            public float invincibility;
            // King of the Hill also sends score, respawn, and held item details.
            public int score, respawn, itemType = -1, itemUses, itemMaxUses, shieldBlocks;
            public int swing;
            public Vector3 swingPosition;
            public Vector2 swingDirection;
            public bool alive;
            //How many times this player has dashed in Hot Potato; a rise means a new dash.
            public int dashes;
        }

        [Serializable]
        protected class Snapshot
        {
            public int seed;
            public bool hasOptions;
            public int difficulty;
            public bool playing, paused;
            public string notice, result;
            //Lobby slot of the winner, so each guest can save their own win or loss.
            public int winner = -1;
            //Everyone's finishing place, in player order, for the result screen and sounds.
            public int[] places;
            public string[] names;
            public int[] skins;
            // Guests keep the same bot identities, but only the host runs their decisions.
            public bool[] bots;
            public Vector2Int[] equipmentCells;
            public int[] blockedCells;
            public Actor[] actors;
            public ArenaEventDirector.OnlineEvent[] events;
        }

        // Each mode supplies its own extra state using the same common snapshot.
        protected abstract Snapshot CaptureMode();
        protected abstract Snapshot ReadSnapshot(string payload, int count);
        protected abstract void ApplyMode(Snapshot snapshot);
        protected virtual void CapturePlayer(ArenaParticipant player, Actor actor) { }
        protected virtual void ApplyPlayer(ArenaParticipant player, Actor actor) { }
        protected virtual void ListenToMode() { }
        protected virtual void StopListeningToMode() { }
        protected virtual void AdvanceGuestView(float seconds) { }

        // Connect the shared arena to room input, pause requests and mode-specific network hooks.
        protected virtual void Awake()
        {
            arena.ConfigureOnline(false);
            arenaUI.OnlineLeave = room.Leave;
            arenaUI.OnlineReturnToRoom = room.ReturnToRoom;
            arena.OnlinePauseRequested += RequestPause;
            ControllerHandling.AssignmentsChanged += ConfigureLocalInput;
            ListenToMode();
        }

        // Remove the room and controller callbacks so another scene does not receive old input.
        protected virtual void OnDestroy()
        {
            arena.OnlinePauseRequested -= RequestPause;
            ControllerHandling.AssignmentsChanged -= ConfigureLocalInput;
            StopListeningToMode();
        }

        // A guest builds the same map using the seed sent by the host.
        private bool StartBoard(int count, int? seed, int[] skinIndices = null, bool[] replicatedBots = null)
        {
            arena.ConfigureOnline(seed.HasValue);
            var slots = Enumerable.Range(0, count).ToArray();
            var defaults = slots.Select(_ => -1).ToArray();
            skinIndices ??= slots.Select(slot => ProfileSkins != null ? ProfileSkins.GetSkinIndex(slot) : -1).ToArray();
            bool[] bots = seed.HasValue ? replicatedBots : slots.Select(slot => botSlots != null && slot < botSlots.Length && botSlots[slot]).ToArray();
            // The host picks its bots' random names and sends them in its updates; guests keep those names.
            if (bots != null && !seed.HasValue)
            {
                string[] named = Escape4Now.Player.BotNameList.Assign(bots, slots.Select(SlotName).ToArray());
                foreach (int slot in slots)
                    if (bots[slot]) names[slot] = named[slot];
            }
            started = arena.StartMatch(count, slots.Select(SlotName).ToArray(), defaults, skinIndices, seed, bots);
            if (!started) return false;
            disconnected = false;
            Array.Clear(appliedInput, 0, appliedInput.Length);
            Array.Clear(inputAge, 0, inputAge.Length);
            for (int i = 0; i < inputArrived.Length; i++) inputArrived[i] = -1;
            delayedHostInput.Clear();
            input = gameObject.AddComponent<ArenaLocalInput>();
            ConfigureLocalInput();
            if (arena.Replica)
            {
                if (presentation == null) presentation = GetComponent<OnlineArenaPresentation>();
                if (presentation == null) presentation = gameObject.AddComponent<OnlineArenaPresentation>();
                presentation.Configure(arena, transport.LocalPlayerIndex);
            }
            return true;
        }

        private void ConfigureLocalInput()
        {
            if (input == null) return;
            // Each computer reads the same Player actions used by the local mode.
            var pad = preferGamepad ? ControllerHandling.GetGamepad(0) : null;
            if (pad != null) input.ConfigureGamepad(arena.GamepadActions, pad);
            else input.ConfigurePrimaryKeyboard(arena.GamepadActions, null);
        }

        public override bool StartHost(int count) => StartBoard(count, null);

        // Package the host's map, players and events into one authoritative arena update.
        public override string Capture()
        {
            var state = CaptureMode();
            state.seed = arena.Map.Seed;
            state.hasOptions = true;
            state.difficulty = Escape4Now.GameModes.ModeOptions.GetDifficulty();
            state.names = arena.Players.Select(p => SlotName(p.Slot)).ToArray();
            state.skins = arena.Players.Select(p => ProfileSkins != null ? ProfileSkins.GetSkinIndex(p.Slot) : -1).ToArray();
            state.bots = arena.Players.Select(p => p.IsBot).ToArray();
            state.equipmentCells = arena.Map.EquipmentViews.Select(prop => prop.Cell).ToArray();
            var layout = arena.Map.Layout;
            state.blockedCells = Enumerable.Range(0, layout.Width * layout.Height)
                .Where(cell => layout.blocked[cell % layout.Width, cell / layout.Width]).ToArray();
            state.playing = arena.Playing;
            state.paused = arena.Paused;
            state.result = arena.Result;
            state.winner = arena.WinnerSlot;
            //Places are sent with the winner so guests can show the same list.
            state.places = arena.Places;
            state.notice = arena.Notice;
            state.actors = arena.Players.Select(CaptureActor).ToArray();
            state.events = arena.Events.CaptureOnlineEvents();
            return JsonUtility.ToJson(state);
        }

        // Include movement acknowledgements and protection state so guests can correct and animate this player.
        private Actor CaptureActor(ArenaParticipant player)
        {
            var movement = player.CaptureMovement();
            var actor = new Actor
            {
                position = player.Position, velocity = player.ScreenVelocity, health = player.Character.Health, alive = player.Alive,
                motorVelocity = movement.motorVelocity, eventVelocity = movement.eventVelocity,
                inputSequence = appliedInput[player.Slot], inputAge = inputAge[player.Slot], movementRevision = player.MovementRevision,
                speedMultiplier = player.SpeedMultiplier, invincibility = player.InvincibilityRemaining,
                dashes = player.DashCount
            };
            CapturePlayer(player, actor);
            return actor;
        }

        // Guests show the host's results. They do not run a second match simulation.
        public override bool Apply(int count, string payload)
        {
            var state = ReadSnapshot(payload, count);
            if (state?.actors == null || state.actors.Length != count
                || (state.bots != null && state.bots.Length != count)
                || state.actors.Any(p => p == null || !Finite(p.position) || !Finite(p.velocity)
                    || !Finite(p.motorVelocity) || !Finite(p.eventVelocity) || p.inputSequence < 0
                    || float.IsNaN(p.inputAge) || p.inputAge < 0
                    || float.IsNaN(p.speedMultiplier) || float.IsInfinity(p.speedMultiplier) || p.speedMultiplier < 0
                    || float.IsNaN(p.invincibility) || float.IsInfinity(p.invincibility) || p.invincibility < 0)) return false;
            if (state.hasOptions && (state.difficulty < 0 || state.difficulty > 2)) return false;
            if (state.hasOptions) Escape4Now.GameModes.ModeOptions.ApplyRoomDifficulty(state.difficulty);
            if (!started)
            {
                if (state.names?.Length != count || state.skins?.Length != count) return false;
                for (int i = 0; i < count; i++) SetSlotName(i, state.names[i]);
                if (!StartBoard(count, state.seed, state.skins, state.bots)) return false;
            }
            if (arena.Map.Seed != state.seed || count != arena.Players.Count) return false;
            var layout = arena.Map.Layout;
            if (state.blockedCells != null && (state.blockedCells.Length > layout.Width * layout.Height
                || state.blockedCells.Any(cell => cell < 0 || cell >= layout.Width * layout.Height))) return false;
            bool resetView = state.paused != arena.Paused || !state.playing;
            presentation?.BeginSnapshot();
            for (int i = 0; i < count; i++)
            {
                Actor actor = state.actors[i];
                var player = arena.Players[i];
                player.ApplyOnlineState(actor.position, actor.velocity, actor.health, actor.alive);
                player.ApplyOnlineInvincibility(actor.invincibility);
                player.ApplyOnlineDashCount(actor.dashes);
                player.SpeedMultiplier = actor.speedMultiplier;
                ApplyPlayer(player, actor);
            }
            ApplyMode(state);
            arena.Events.ApplyOnlineEvents(state.events);
            if (state.equipmentCells?.Length == arena.Map.EquipmentViews.Count)
                for (int i = 0; i < state.equipmentCells.Length; i++)
                {
                    var prop = arena.Map.EquipmentViews[i];
                    if (prop.Cell == state.equipmentCells[i]) continue;
                    prop.Cell = state.equipmentCells[i];
                    prop.Visual.position = arena.Map.World(prop.Cell);
                }
            // Prediction uses the host's current blockers, including fallen props and moved equipment.
            if (state.blockedCells != null)
            {
                Array.Clear(layout.blocked, 0, layout.blocked.Length);
                foreach (int cell in state.blockedCells) layout.blocked[cell % layout.Width, cell / layout.Width] = true;
            }
            arena.ApplyOnlineState(state.playing, state.paused, state.result, state.notice);
            arena.ApplyOnlineWinner(state.winner >= 0 && state.winner < count ? state.winner : -1);
            //Only a full list fits the players on this screen.
            arena.ApplyOnlinePlaces(state.places != null && state.places.Length == count ? state.places : null);
            if (presentation != null)
                for (int i = 0; i < count; i++)
                {
                    var actor = state.actors[i];
                    presentation.AcceptSnapshot(i, new ArenaParticipant.MovementState
                    {
                        position = actor.position, motorVelocity = actor.motorVelocity, eventVelocity = actor.eventVelocity
                    }, actor.velocity, actor.inputSequence, actor.inputAge, actor.movementRevision,
                        resetView || state.paused, EstimatedTransitSeconds);
                }
            return true;
        }

        // The room has already matched the sender to this player slot.
        public override void ReceiveInput(int slot, string payload)
        {
            if (!arena.Playing || slot < 0 || slot >= arena.Players.Count || string.IsNullOrEmpty(payload)) return;
            InputPacket packet;
            try { packet = JsonUtility.FromJson<InputPacket>(payload); }
            catch (ArgumentException) { return; }
            if (packet == null || !Finite(packet.move) || packet.sequence < 0) return;
            if (packet.pause == 1 || packet.pause == -1)
            {
                delayedHostInput.Clear();
                arena.ApplyOnlineState(true, packet.pause == 1, arena.Result, arena.Notice);
                return;
            }
            // Slot 0 is the host. Its input arrives instantly, while a guest's has to cross the internet first,
            // so the host's moves wait the same amount before they count. Pause stays instant.
            float delay = Mathf.Min(HostInputDelay, maxHostInputDelay);
            if (slot == 0 && delay > 0)
            {
                delayedHostInput.Enqueue((Time.unscaledTime + delay, packet));
                return;
            }
            ApplyInput(slot, packet);
        }

        // Apply one checked player input and remember how much movement the host has already simulated.
        private void ApplyInput(int slot, InputPacket packet)
        {
            if (arena.Playing && !arena.Paused && slot < arena.Players.Count && arena.Players[slot].Alive)
            {
                arena.Players[slot].SetOnlineInput(packet.move, packet.tag, packet.useItem, packet.dash);
                appliedInput[slot] = packet.sequence;
                inputAge[slot] = 0;
                inputArrived[slot] = Time.unscaledTime;
            }
        }

        private void Update()
        {
            while (delayedHostInput.Count > 0 && delayedHostInput.Peek().time <= Time.unscaledTime)
                ApplyInput(0, delayedHostInput.Dequeue().packet);
            if (!arena.Playing) delayedHostInput.Clear();
            // Runs before the players move this frame (this script's order is earlier), so the age matches
            // the movement the snapshot will contain.
            if (!arena.Replica && started && arena.Playing && !arena.Paused)
                for (int i = 0; i < arena.Players.Count && i < inputAge.Length; i++)
                    if (arena.Players[i].Alive && inputArrived[i] >= 0 && Time.unscaledTime - inputArrived[i] < InputTimeout)
                        inputAge[i] += Time.deltaTime;
            if (arena.Replica && started)
            {
                presentation?.Advance(input != null ? input.Move : Vector2.zero, Time.deltaTime);
                if (arena.Playing && !arena.Paused) AdvanceGuestView(Time.deltaTime);
            }
        }

        // Use the arena's Input Actions on this computer and send requests for the local slot.
        public override void SendLocalInput(LanMultiplayerSession session)
        {
            if (!arena.Playing || input == null) return;
            bool tag = input.PassPressed;
            bool useItem = input.AttackPressed;
            bool dash = input.DashPressed;
            Vector2 movement = input.Move;
            bool changed = (movement - lastSentMovement).sqrMagnitude >= inputChangeThreshold * inputChangeThreshold;
            if (!tag && !useItem && !dash && !changed && Time.unscaledTime < nextInput) return;
            nextInput = Time.unscaledTime + 1f / inputUpdatesPerSecond;
            lastSentMovement = movement;
            session.SubmitModeInput(JsonUtility.ToJson(new InputPacket
            {
                move = movement, tag = tag, useItem = useItem, dash = dash, sequence = presentation != null ? presentation.InputSequence : 0
            }));
        }

        private void RequestPause(bool pause) =>
            transport.SubmitModeInput(JsonUtility.ToJson(new InputPacket { pause = pause ? 1 : -1 }));

        // Stop the online arena and show the connection error without declaring a gameplay winner.
        public override void ConnectionLost(string reason)
        {
            if (!started || Finished) return;
            disconnected = true;
            presentation?.Stop();
            arena.Events.Stop();
            arena.ApplyOnlineState(false, false, reason, "");
        }

        // A match that ended because the connection dropped has no winner to save.
        private bool disconnected;

        // Convert the host's confirmed match outcome into this player's saved account result.
        public override bool TryGetSlotResult(int slot, out Escape4Now.Accounts.MatchStat stat)
        {
            stat = default;
            if (!Finished || disconnected || slot < 0 || slot >= arena.Players.Count || string.IsNullOrEmpty(arena.Result)) return false;
            stat = new Escape4Now.Accounts.MatchStat(0, arena.StatMode, arena.WinnerSlot == slot, arena.Players.Count, 0f, true);
            return true;
        }

        private static bool Finite(Vector2 vector) =>
            !float.IsNaN(vector.x) && !float.IsNaN(vector.y) && !float.IsInfinity(vector.x) && !float.IsInfinity(vector.y);
    }
}
