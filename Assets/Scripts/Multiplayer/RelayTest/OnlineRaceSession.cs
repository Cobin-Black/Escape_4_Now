using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Escape4Now.Accounts;
using Escape4Now.GameModes;
using Escape4Now.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Escape4Now.Multiplayer.RelayTesting
{
    // Runs private rooms for every mode. The original class name is kept for the saved scenes.
    public sealed class OnlineRaceSession : MonoBehaviour
    {
        [Header("Match References")]
        [SerializeField] private LocalMultiplayerSession local;
        [SerializeField] private OnlineModeMatch modeMatch;
        [SerializeField] private LanMultiplayerSession match;
        [Header("Internet Connection")]
        [SerializeField] private RelayRoomConnection relay;
        [Header("Lobby")]
        [SerializeField, Min(.1f), Tooltip("Seconds between room updates from the host.")]
        private float lobbyPublishInterval = .5f;
        [SerializeField, Min(.1f), Tooltip("Seconds before retrying a profile update that the host has not acknowledged.")]
        private float profileRetryInterval = .5f;
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string startScreenScene = "StartScreen";

        public RelayRoomConnection Relay => relay;
        public bool Playing => modeMatch != null ? modeMatch.Started : local.MatchStarted;
        public bool IsHost => relay.Hosting;
        public bool Ready { get; private set; }
        private int selectedDifficulty;
        private int optionsRevision;
        private bool optionsReceived;
        // This computer's difficulty from before joining someone's room. -1 when hosting or not in a room.
        // If that room drops, the guest's own choice comes back instead of the old host's.
        private int ownDifficulty = -1;
        // The room's display options stored as bits. The host picks these like difficulty, so everyone
        // sees the same things. ownDisplay works like ownDifficulty.
        private int selectedDisplay;
        private int ownDisplay = -1;
        // The room's display options as bits (see ModeOptions.DisplayBit).
        public int MatchDisplay => selectedDisplay;
        // The room's difficulty: 0 Easy, 1 Normal, 2 Hard.
        public int MatchDifficulty => ModeOptions.GetDifficulty();
        // The Options page can be shown: offline, hosting, or once the host's choices have arrived.
        public bool OptionsAvailable => !relay.Active || IsHost || optionsReceived;
        // Only the host can change options, and never during a match.
        public bool CanEditMatchOptions => !Playing && !relay.Busy && (!relay.Active || IsHost);

        // Only a room's host can change its rules. Everyone confirms Ready again after a change.
        // Picking a difficulty also turns Custom off, since the cards are one choice.
        public void SetMatchDifficulty(int level)
        {
            // Modes without a Custom card never touch the saved Custom rules.
            bool customOn = SupportsCustom && MatchCustom.enabled;
            if (!CanEditMatchOptions || level < 0 || level > 2 || (MatchDifficulty == level && !customOn)) return;
            selectedDifficulty = level;
            ModeOptions.SetRoomDifficulty(this, level);
            if (customOn)
            {
                var rules = MatchCustom.CopyRules();
                rules.enabled = false;
                StoreCustom(rules);
            }
            OptionsChanged();
        }

        // Every online mode has a Custom card: Race, Survival, King of the Hill and Hot Potato.
        public bool SupportsCustom => modeMatch == null || HasMonsterRole || modeMatch is OnlineKingOfTheHillMatch || modeMatch is OnlineHotPotatoMatch;
        // The room's Custom rules for this mode: the host's, or this computer's own while not in a room.
        public CustomMatchRules MatchCustom
        {
            get
            {
                if (HasMonsterRole) return SurvivalCustomRules.Current;
                if (modeMatch is OnlineKingOfTheHillMatch) return HillCustomRules.Current;
                if (modeMatch is OnlineHotPotatoMatch) return PotatoCustomRules.Current;
                return RaceCustomRules.Current;
            }
        }

        // The host changes the room's Custom rules. They are also saved as the host's own, so they are there next time.
        public void SetMatchCustom(CustomMatchRules rules)
        {
            if (!SupportsCustom || !CanEditMatchOptions || rules == null || rules.GetType() != MatchCustom.GetType()) return;
            rules = rules.CopyRules();
            rules.Clamp();
            if (rules.SameAs(MatchCustom)) return;
            StoreCustom(rules);
            OptionsChanged();
        }

        // Saves the choice on this computer and uses it for the room.
        private void StoreCustom(CustomMatchRules rules)
        {
            if (rules is SurvivalCustomRules survival)
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(survival), SurvivalCustomRules.Local);
                SurvivalCustomRules.SaveLocal();
                SurvivalCustomRules.SetRoom(this, survival);
            }
            else if (rules is PotatoCustomRules potato)
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(potato), PotatoCustomRules.Local);
                PotatoCustomRules.SaveLocal();
                PotatoCustomRules.SetRoom(this, potato);
            }
            else if (rules is HillCustomRules hill)
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(hill), HillCustomRules.Local);
                HillCustomRules.SaveLocal();
                HillCustomRules.SetRoom(this, hill);
            }
            else if (rules is RaceCustomRules race)
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(race), RaceCustomRules.Local);
                RaceCustomRules.SaveLocal();
                RaceCustomRules.SetRoom(this, race);
            }
        }

        // Use this computer's own saved Custom rules for the room, or let go of them when leaving.
        private void UseOwnCustom()
        {
            RaceCustomRules.SetRoom(this, RaceCustomRules.Local);
            SurvivalCustomRules.SetRoom(this, SurvivalCustomRules.Local);
            HillCustomRules.SetRoom(this, HillCustomRules.Local);
            PotatoCustomRules.SetRoom(this, PotatoCustomRules.Local);
        }

        private void ClearCustom()
        {
            RaceCustomRules.ClearRoom(this);
            SurvivalCustomRules.ClearRoom(this);
            HillCustomRules.ClearRoom(this);
            PotatoCustomRules.ClearRoom(this);
        }

        // The host turns one display option on or off for the whole room.
        public void SetMatchDisplay(string key, bool on)
        {
            // Change just this option and keep the other room display choices as they are.
            int mask = on ? selectedDisplay | ModeOptions.DisplayBit(key) : selectedDisplay & ~ModeOptions.DisplayBit(key);
            if (!CanEditMatchOptions || mask == selectedDisplay) return;
            selectedDisplay = mask;
            ModeOptions.SetRoomDisplay(this, mask);
            OptionsChanged();
        }

        // A rules change means everyone confirms Ready again for the new choice.
        private void OptionsChanged()
        {
            optionsRevision++;
            ready.Clear();
            Ready = false;
            nextLobby = 0;
        }
        public bool ProfileUpdating => profilePending || profileRevision == 0;
        public string Status { get; private set; } = "Host a private room or join with a room code.";
        // Counts occupied seats, so a guest's summary agrees with the rows it shows.
        public int PlayerCount => Enumerable.Range(0, Capacity).Count(IsSlotOccupied);
        public int Capacity => match.Capacity;
        public int LocalSlot => match.LocalPlayerIndex;
        public bool HasMonsterRole => modeMatch is OnlineSurvivalMatch;
        public bool CanFillWithBots => modeMatch != null && modeMatch.SupportsBots || local != null && local.Mode != null && local.Mode.SupportsBots;
        // Seats the next match will use: with Fill Bots on, bots join until the configured total (4 by default).
        public int MatchSeats => FillWithBots && CanFillWithBots ? Mathf.Max(Capacity, match.BotFillSeats) : Capacity;
        public bool FillWithBots { get; private set; }
        // Let the host change bot filling before play and publish the updated choice.
        public void ToggleFillWithBots()
        {
            if (!IsHost || Playing || !CanFillWithBots) return;
            FillWithBots = !FillWithBots;
            nextLobby = 0;
        }
        public int MonsterSlot => modeMatch is OnlineSurvivalMatch survival ? survival.MonsterSlot : -1;
        // Let the host cycle between an AI monster and the available player slots.
        public void CycleMonsterRole()
        {
            if (!IsHost || Playing || !(modeMatch is OnlineSurvivalMatch survival)) return;
            survival.MonsterSlot = (survival.MonsterSlot + 2) % (Capacity + 1) - 1;
            nextLobby = 0;
        }
        // Let the host hand the monster to one seat from its locker card, or back to the AI with -1.
        public void SetMonsterRole(int slot)
        {
            if (!IsHost || Playing || !(modeMatch is OnlineSurvivalMatch survival)) return;
            if (slot < -1 || slot >= Capacity || survival.MonsterSlot == slot) return;
            survival.MonsterSlot = slot;
            nextLobby = 0;
        }
        private Skin_Handler Skins => modeMatch != null ? modeMatch.ProfileSkins : local.Skins;
        public bool CanEditProfile => LocalSlot >= 0 && (IsHost || LocalSlot > 0) && Skins != null;
        public int ProfileSkinCount => CanEditProfile ? Skins.Count : 0;
        public string ProfileSkinName(int skin) => Skins.GetSkin(skin)?.skinName ?? "Skin " + (skin + 1);
        // Find the next valid skin not held by another connected player, keeping pending name edits.
        public void CycleProfileSkin(int direction)
        {
            if (!CanEditProfile) return;
            int current = profilePending ? pendingSkin : ProfileSkinIndex(LocalSlot);
            for (int step = 1; step < ProfileSkinCount; step++)
            {
                int candidate = (current + direction * step + ProfileSkinCount) % ProfileSkinCount;
                if (Skins.GetSkin(candidate)?.IsValid != true || SkinHeldByOtherPlayer(candidate, LocalSlot)) continue;
                EditProfile(profilePending ? pendingName : SlotName(LocalSlot), candidate);
                return;
            }
        }
        // Every player sees the full skin row on the locker cards, so this does not depend on editing rights.
        public int SkinCount => Skins != null ? Skins.Count : 0;
        // The connected seat holding a skin, or -1 when nobody in the room has it.
        public int SkinHolder(int skin)
        {
            int owner = Skins != null ? Skins.GetOwner(skin) : -1;
            return owner >= 0 && IsSlotOccupied(owner) ? owner : -1;
        }
        // Take one skin straight from the skin row, if no other player holds it.
        public void SelectProfileSkin(int skin)
        {
            if (!CanEditProfile || skin < 0 || skin >= Skins.Count) return;
            if (Skins.GetSkin(skin)?.IsValid != true || SkinHeldByOtherPlayer(skin, LocalSlot)) return;
            if (skin == (profilePending ? pendingSkin : ProfileSkinIndex(LocalSlot))) return;
            EditProfile(profilePending ? pendingName : SlotName(LocalSlot), skin);
        }
        // Only a connected player's skin blocks another player. Open seats keep a placeholder skin for bots.
        private bool SkinHeldByOtherPlayer(int skin, int slot)
        {
            int owner = Skins != null ? Skins.GetOwner(skin) : -1;
            return owner >= 0 && owner != slot && IsSlotOccupied(owner);
        }
        // The host knows its connections. Guests use the occupied seats the host last published.
        public bool IsSlotOccupied(int slot)
        {
            if (slot < 0 || slot >= Capacity || !match.IsActive) return false;
            if (match.IsHost) return match.IsSlotConnected(slot);
            if (LocalSlot < 0) return false;
            return slot == 0 || slot == LocalSlot || slot < guestOccupied.Length && guestOccupied[slot];
        }
        public int ProfileSkinIndex(int slot) => Skins != null ? Skins.GetSkinIndex(slot) : -1;
        public bool IsSlotReady(int slot) => ready.Contains(slot);
        public Color SlotColor(int slot) => modeMatch != null ? modeMatch.SlotColor(slot) : local.GetPlayerColor(slot);
        public string SlotName(int slot) => modeMatch != null ? modeMatch.SlotName(slot) : local.GetPlayerName(slot);
        public Sprite SlotPortrait(int slot) => modeMatch != null ? modeMatch.SlotPortrait(slot) : Skins != null ? Skins.GetPlayerSkin(slot)?.front : null;
        public bool CanStart => IsHost && relay.Active && !Playing && !ProfileUpdating && (FillWithBots || match.ConnectedPlayers == match.Capacity)
            && ready.Count == match.ConnectedPlayers && ready.All(slot => slot >= 0 && slot < match.Capacity && match.IsSlotConnected(slot));
        public string PlayerList => string.Join("\n", Enumerable.Range(0, match.Capacity).Select(slot =>
            "Player " + (slot + 1) + (slot == 0 ? " (Host)" : "") + ": " + (ready.Contains(slot) ? "Ready" : "Not ready / waiting")));

        private const string LobbyName = "e4n.race.lobby.v1";
        // Largest lobby message accepted. The host's message carries all four Custom rule sets, which is more than one packet.
        // It stays under the transport's Max Payload Size (6144 in the online scenes), the most one message can be.
        private const int MaxLobbyBytes = 6000;
        private readonly Dictionary<ulong, RelayMessageChannel> channels = new Dictionary<ulong, RelayMessageChannel>();
        private readonly HashSet<int> ready = new HashSet<int>();
        private bool listening;
        private string lastAccountName, pendingName;
        private int pendingSkin, profileRevision;
        private bool profilePending;
        private float nextProfile;
        // Each revision belongs to a connection's assigned slot. Repeated requests are safe to accept again.
        private readonly int[] acceptedProfiles = new int[4];
        private readonly RelayMessageChannel[] profileConnections = new RelayMessageChannel[4];
        private float nextLobby;
        // Host: the connection last seen in each guest seat. A change means the previous player left.
        private readonly IMatchMessageConnection[] seatOwners = new IMatchMessageConnection[4];
        // Guest: seats the host reported as occupied. A middle seat can be empty while later seats are not.
        private readonly bool[] guestOccupied = new bool[4];
        // The skin this computer's player last chose. It is requested again in the next room after a retry.
        private int preferredSkin = Skin_Handler.NoSkin;

        [Serializable]
        private sealed class LobbyMessage
        {
            public bool request, ready, profile, fillWithBots;
            // Ready requests include the rules revision they were made for.
            public bool hasOptions;
            // display holds the four reveal choices. revision is which rules players pressed Ready for.
            public int difficulty, optionsRevision, display;
            // The host's Custom Race, Survival, King of the Hill and Hot Potato. Each is only used when its enabled flag is on.
            public RaceCustomRules custom;
            public SurvivalCustomRules survivalCustom;
            public HillCustomRules hillCustom;
            public PotatoCustomRules potatoCustom;
            public string name;
            public int skin, monsterSlot = -1;
            public int profileRevision;
            public int[] readySlots, skins;
            public int[] profileRevisions;
            public int[] occupiedSlots;
            // Private reply to one player's profile request: which part the host refused, if any.
            public bool profileResult, nameRejected, skinRejected;
            public string[] names;
        }

        private void Awake()
        {
            selectedDifficulty = ModeOptions.LocalDifficulty;
            ModeOptions.SetRoomDifficulty(this, selectedDifficulty);
            selectedDisplay = ModeOptions.LocalDisplayMask;
            ModeOptions.SetRoomDisplay(this, selectedDisplay);
            UseOwnCustom();
            relay.ModeId = gameObject.scene.name;
            relay.RequiresAccount = true;
            if (modeMatch != null) match.InitializeOnlineMode(modeMatch, local);
            relay.PeerConnected += AddPeer;
            relay.PeerDisconnected += RemovePeer;
            // Race and Survival's "Back to Lobby" result button returns everyone to this room.
            if (local != null) local.OnlineReturnToRoom = ReturnToRoom;
        }

        // What the room looked like when a player left the results screen. The reloaded scene restores it.
        private sealed class CarriedRoom
        {
            public string scene;
            public readonly Dictionary<ulong, int> seats = new Dictionary<ulong, int>();
            public string[] names;
            public int[] skins;
            public bool fillWithBots;
            public int difficulty, optionsRevision, display;
            public RaceCustomRules custom;
            public SurvivalCustomRules survivalCustom;
            public HillCustomRules hillCustom;
            public PotatoCustomRules potatoCustom;
            public int monsterSlot = -1, preferredSkin = Skin_Handler.NoSkin;
        }
        private static CarriedRoom carried;

        // After a finished match, go back to the same room instead of hosting or entering a code again.
        // The scene reloads for a fresh match while the Relay room stays connected.
        public void ReturnToRoom()
        {
            // A room that lost a player or the host can't continue; leave as before.
            if (!relay.Active || relay.Busy || match.Failed || !match.IsActive) { Leave(); return; }
            var room = new CarriedRoom
            {
                scene = gameObject.scene.name, fillWithBots = FillWithBots, monsterSlot = MonsterSlot, preferredSkin = preferredSkin,
                difficulty = MatchDifficulty, optionsRevision = optionsRevision, display = selectedDisplay,
                custom = RaceCustomRules.Current.Copy(), survivalCustom = SurvivalCustomRules.Current.Copy(),
                hillCustom = HillCustomRules.Current.Copy(), potatoCustom = PotatoCustomRules.Current.Copy(),
                names = Enumerable.Range(0, Skin_Handler.MaxPlayers).Select(SlotName).ToArray(),
                skins = Enumerable.Range(0, Skin_Handler.MaxPlayers).Select(ProfileSkinIndex).ToArray()
            };
            if (IsHost)
                foreach (var entry in channels)
                {
                    int slot = match.GetRelayedSlot(entry.Value);
                    if (slot >= 1 && !entry.Value.Closed) room.seats[entry.Key] = slot;
                }
            if (!relay.HandOff()) { Leave(); return; }
            carried = room;
            // Detach first: closing a channel normally would disconnect that player.
            foreach (var channel in channels.Values) channel.Detach();
            channels.Clear();
            if (listening && relay.Network.CustomMessagingManager != null)
            {
                relay.Network.CustomMessagingManager.UnregisterNamedMessageHandler(RelayMessageChannel.MessageName);
                relay.Network.CustomMessagingManager.UnregisterNamedMessageHandler(LobbyName);
            }
            listening = false;
            match.Disconnect();
            Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }

        // The reloaded scene picks the room back up once its connection has adopted the running room.
        // Component start order is not guaranteed, so the room waits here until the connection is active.
        private CarriedRoom resumeRoom;
        private void Start()
        {
            // Only the scene whose connection adopted the handed-off room may take it.
            if (carried == null || carried.scene != gameObject.scene.name || !relay.ResumedRoom) return;
            resumeRoom = carried;
            carried = null;
        }

        // Ready starts empty for the next match.
        private void ResumeRoom()
        {
            var room = resumeRoom;
            resumeRoom = null;
            preferredSkin = room.preferredSkin;
            selectedDifficulty = room.difficulty;
            selectedDisplay = room.display;
            optionsRevision = room.optionsRevision;
            ModeOptions.SetRoomDifficulty(this, selectedDifficulty);
            ModeOptions.SetRoomDisplay(this, selectedDisplay);
            RaceCustomRules.SetRoom(this, room.custom);
            SurvivalCustomRules.SetRoom(this, room.survivalCustom);
            HillCustomRules.SetRoom(this, room.hillCustom);
            PotatoCustomRules.SetRoom(this, room.potatoCustom);
            FillWithBots = room.fillWithBots && CanFillWithBots;
            if (!IsHost)
            {
                // A rematch reloads the scene, so the guest's own choice is their saved local preference.
                ownDifficulty = ModeOptions.LocalDifficulty;
                ownDisplay = ModeOptions.LocalDisplayMask;
                // The host channel is added in Update; the guest keeps asking for its seat until the host is back.
                Listen();
                Status = "Back in the room. Waiting for the host.";
                return;
            }
            if (!match.StartRelayedHost(relay.Capacity, relay.RoomCode)) { relay.Leave(); Status = "The room could not be reopened."; return; }
            Listen();
            if (modeMatch is OnlineSurvivalMatch survival && room.monsterSlot < Capacity) survival.MonsterSlot = room.monsterSlot;
            foreach (ulong client in relay.Network.ConnectedClientsIds)
            {
                if (client == relay.Network.LocalClientId || channels.ContainsKey(client)) continue;
                var channel = new RelayMessageChannel(relay.Network, client, relay.Settings.latestUpdateLimitBytes);
                bool returning = room.seats.TryGetValue(client, out int slot);
                if (!(returning ? match.AcceptReturningGuest(channel, slot) : match.AcceptRelayedGuest(channel))) { channel.Dispose(); continue; }
                channels.Add(client, channel);
                // Show returning players with their names and skins until they send their profiles again.
                if (returning && match.GetRelayedSlot(channel) == slot)
                {
                    SetSlotName(slot, room.names[slot]);
                    Skins?.TryAssign(slot, room.skins[slot]);
                }
            }
            Skins?.FillMissing();
            SyncSeats();
            Status = "Back in the same room. Everyone selects Ready for the next match.";
        }

        // Clear the old room state, create the Relay room, then start the shared gameplay lobby.
        public async Task HostAsync(int players)
        {
            if (!relay.CanStart || Playing) return;
            ResetLobby();
            await relay.HostAsync(players);
            if (this == null || !relay.Active) return;
            if (!match.StartRelayedHost(players, relay.RoomCode)) { relay.Leave(); Status = "The online lobby could not start."; return; }
            Listen();
            Status = "Share the room code. All players must mark Ready before the host starts.";
        }

        // Clear the previous attempt and register room messages after Relay starts joining.
        public async Task JoinAsync(string code)
        {
            if (!relay.CanStart || Playing) return;
            ResetLobby();
            await relay.JoinAsync(code);
            if (this != null && relay.Active) Listen();
        }

        // Open the existing account screen instead of creating another login system.
        public void OpenSignIn()
        {
            AccountService.LoginRequested = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(startScreenScene);
        }

        // Register the gameplay and lobby message handlers for this connection.
        private void Listen()
        {
            relay.Network.CustomMessagingManager.RegisterNamedMessageHandler(RelayMessageChannel.MessageName, ReceiveMatch);
            relay.Network.CustomMessagingManager.RegisterNamedMessageHandler(LobbyName, ReceiveLobby);
            listening = true;
        }

        // Wrap an accepted Relay peer in the common match-message connection.
        private void AddPeer(ulong peer)
        {
            if (!listening || channels.ContainsKey(peer)) return;
            var channel = new RelayMessageChannel(relay.Network, peer, relay.Settings.latestUpdateLimitBytes);
            channels.Add(peer, channel);
            bool accepted = IsHost ? match.AcceptRelayedGuest(channel) : match.JoinRelayedHost(channel, relay.RoomCode);
            if (!accepted) { channel.Dispose(); channels.Remove(peer); }
        }

        private void RemovePeer(ulong peer)
        {
            if (channels.TryGetValue(peer, out var channel)) channel.Dispose();
            channels.Remove(peer);
            // Free the departed player's seat now, before a replacement can be given it.
            if (IsHost && !Playing) SyncSeats();
            // Any change to the room asks everyone to confirm Ready again.
            ready.Clear();
            Ready = false;
        }

        // Host: compare each guest seat's connection with the one seen before. A departure, or a new
        // player taking a freed seat (possibly in the same frame), clears the previous player's identity.
        private void SyncSeats()
        {
            for (int slot = 1; slot < seatOwners.Length; slot++)
            {
                var owner = match.GetSlotConnection(slot);
                if (ReferenceEquals(seatOwners[slot], owner)) continue;
                if (seatOwners[slot] != null) ReleaseSeat(slot);
                seatOwners[slot] = owner;
                nextLobby = 0;
            }
        }

        // The seat returns to its default name and a free placeholder skin (used by a bot if filled).
        private void ReleaseSeat(int slot)
        {
            SetSlotName(slot, null);
            Skins?.Release(slot);
            Skins?.FillMissing();
            ready.Remove(slot);
            acceptedProfiles[slot] = 0;
            profileConnections[slot] = null;
            profileResults[slot] = null;
        }

        // Find or create the sender's connection before passing its match message to the shared session.
        private void ReceiveMatch(ulong sender, FastBufferReader reader)
        {
            if (!channels.ContainsKey(sender)) AddPeer(sender);
            if (channels.TryGetValue(sender, out var channel)) channel.Receive(reader);
        }

        // The host assigns a slot to each connection and shares the accepted profiles and readiness.
        private void ReceiveLobby(ulong sender, FastBufferReader reader)
        {
            if (!relay.Active || Playing || reader.Length > MaxLobbyBytes) return;
            LobbyMessage message;
            try
            {
                reader.ReadValueSafe(out string json);
                message = JsonUtility.FromJson<LobbyMessage>(json);
            }
            catch (Exception error) when (error is ArgumentException || error is OverflowException) { return; }
            if (message == null) return;
            if (IsHost && message.request && channels.TryGetValue(sender, out var channel))
            {
                // Release a departed player's seat first, so it cannot erase the replacement's new profile later.
                SyncSeats();
                // Ownership comes from the authenticated connection, never a supplied player index.
                int slot = match.GetRelayedSlot(channel);
                if (slot < 1) return;
                if (message.profile)
                {
                    // A replacement connection starts its own revision count, even if it reuses an old seat.
                    if (profileConnections[slot] != channel)
                    {
                        profileConnections[slot] = channel;
                        acceptedProfiles[slot] = 0;
                        profileResults[slot] = null;
                    }
                    // The result goes only to the player who asked; everyone else just sees the accepted profile.
                    var result = AcceptProfile(slot, message);
                    if (result != null) SendLobby(sender, result);
                }
                else if (message.ready && message.optionsRevision == optionsRevision) ready.Add(slot);
                else ready.Remove(slot);
                nextLobby = 0;
            }
            else if (!IsHost && sender == NetworkManager.ServerClientId && !message.request && message.profileResult)
            {
                ApplyProfileResult(message);
            }
            else if (!IsHost && sender == NetworkManager.ServerClientId && !message.request && message.readySlots != null)
            {
                ApplyLobbyState(message);
            }
        }

        // Queue the local player's latest name and skin while preserving their preferred appearance.
        public void EditProfile(string name, int skin)
        {
            if (!CanEditProfile || !relay.Active || Playing) return;
            lastAccountName = AccountService.DisplayName;
            if (Skins?.GetSkin(skin)?.IsValid == true) preferredSkin = skin;
            QueueProfile(name, skin);
        }

        // The remembered skin, if it is still available in this room; otherwise the seat's current skin.
        private int RequestedSkin()
        {
            bool usable = preferredSkin >= 0 && Skins?.GetSkin(preferredSkin)?.IsValid == true && !SkinHeldByOtherPlayer(preferredSkin, LocalSlot);
            return usable ? preferredSkin : ProfileSkinIndex(LocalSlot);
        }

        private void QueueProfile(string name, int skin)
        {
            pendingName = name;
            pendingSkin = skin;
            profileRevision++;
            profilePending = true;
            nextProfile = 0;
            // A new attempt replaces the previous answer.
            NameRejected = SkinRejected = false;
            RejectedName = null;
            // An edited profile must be checked again before the match can start.
            Ready = false;
        }

        // This player's last profile request was refused in part. The host's name/skin stays in use.
        public bool NameRejected { get; private set; }
        public bool SkinRejected { get; private set; }
        public string RejectedName { get; private set; }

        // Only the answer to this player's newest request counts; an older answer cannot replace it.
        private void ApplyProfileResult(LobbyMessage result)
        {
            if (result == null || result.profileRevision != profileRevision) return;
            profilePending = false;
            NameRejected = result.nameRejected;
            SkinRejected = result.skinRejected;
            RejectedName = result.nameRejected ? result.name : null;
        }

        private LobbyMessage ProfileRequest() => new LobbyMessage
        {
            request = true, profile = true, name = pendingName, skin = pendingSkin, profileRevision = profileRevision
        };

        // Applies a newer revision once and returns the private result for the requester. A retry of the
        // same revision gets the stored result again without clearing Ready; an older request gets nothing.
        private LobbyMessage AcceptProfile(int slot, LobbyMessage message)
        {
            if (message.profileRevision > acceptedProfiles[slot])
            {
                profileResults[slot] = SaveProfile(slot, message.name, message.skin);
                profileResults[slot].profileRevision = message.profileRevision;
                acceptedProfiles[slot] = message.profileRevision;
            }
            nextLobby = 0;
            return message.profileRevision == acceptedProfiles[slot] ? profileResults[slot] : null;
        }
        private readonly LobbyMessage[] profileResults = new LobbyMessage[4];

        // Copy accepted seats, names, skins and Ready states, then acknowledge the local profile revision.
        private void ApplyLobbyState(LobbyMessage message)
        {
            if (message.hasOptions)
            {
                if (message.difficulty < 0 || message.difficulty > 2 || message.optionsRevision < 0
                    || message.display < 0 || message.display > ModeOptions.AllDisplayBits) return;
                // Ignore an old lobby update after a newer difficulty choice.
                if (optionsReceived && message.optionsRevision < optionsRevision) return;
                if (ownDifficulty < 0) ownDifficulty = selectedDifficulty;
                // Remember the guest's original choice only once, before applying the host's updates.
                if (ownDisplay < 0) ownDisplay = selectedDisplay;
                selectedDifficulty = message.difficulty;
                selectedDisplay = message.display;
                ModeOptions.SetRoomDisplay(this, selectedDisplay);
                optionsRevision = message.optionsRevision;
                optionsReceived = true;
                ModeOptions.SetRoomDifficulty(this, selectedDifficulty);
                // Guests use the host's Custom rules without changing their own saved ones.
                if (message.custom != null) RaceCustomRules.SetRoom(this, message.custom);
                if (message.survivalCustom != null) SurvivalCustomRules.SetRoom(this, message.survivalCustom);
                if (message.hillCustom != null) HillCustomRules.SetRoom(this, message.hillCustom);
                if (message.potatoCustom != null) PotatoCustomRules.SetRoom(this, message.potatoCustom);
            }
            ready.Clear();
            foreach (int slot in message.readySlots) if (slot >= 0 && slot < Capacity) ready.Add(slot);
            Ready = ready.Contains(LocalSlot);
            FillWithBots = message.fillWithBots;
            if (message.occupiedSlots != null)
            {
                Array.Clear(guestOccupied, 0, guestOccupied.Length);
                foreach (int slot in message.occupiedSlots)
                    if (slot >= 0 && slot < Capacity && slot < guestOccupied.Length) guestOccupied[slot] = true;
            }
            if (modeMatch is OnlineSurvivalMatch survival) survival.MonsterSlot = message.monsterSlot;
            if (message.names?.Length == Capacity)
                for (int i = 0; i < Capacity; i++) SetSlotName(i, message.names[i]);
            if (message.skins?.Length == Capacity)
            {
                Skins?.ClearAll();
                for (int i = 0; i < Capacity; i++) Skins?.TryAssign(i, message.skins[i]);
                Skins?.FillMissing();
            }
            if (LocalSlot >= 0 && message.profileRevisions?.Length == Capacity
                && message.profileRevisions[LocalSlot] == profileRevision)
                profilePending = false;
            if (profilePending) Ready = false;
        }

        // Build one host-approved lobby update for all connected guests.
        private LobbyMessage CaptureLobby() => new LobbyMessage
        {
            readySlots = ready.ToArray(), monsterSlot = MonsterSlot, fillWithBots = FillWithBots,
            hasOptions = true, difficulty = MatchDifficulty, optionsRevision = optionsRevision, display = selectedDisplay,
            custom = RaceCustomRules.Current.Copy(), survivalCustom = SurvivalCustomRules.Current.Copy(),
                hillCustom = HillCustomRules.Current.Copy(), potatoCustom = PotatoCustomRules.Current.Copy(),
            names = Enumerable.Range(0, Capacity).Select(SlotName).ToArray(),
            skins = Enumerable.Range(0, Capacity).Select(ProfileSkinIndex).ToArray(),
            profileRevisions = acceptedProfiles.Take(Capacity).ToArray(),
            occupiedSlots = Enumerable.Range(0, Capacity).Where(IsSlotOccupied).ToArray()
        };

        // Store the room name in the active mode's existing player-name source.
        private void SetSlotName(int slot, string name)
        {
            if (modeMatch != null) modeMatch.SetSlotName(slot, name);
            else local.SetPlayerName(slot, name);
        }

        // The host keeps the previous name or skin when the request conflicts with a connected player,
        // and reports which part was refused. Ready is only cleared when the profile actually changed.
        private LobbyMessage SaveProfile(int slot, string name, int skin)
        {
            string previous = SlotName(slot);
            int previousSkin = ProfileSkinIndex(slot);
            SetSlotName(slot, name);
            string requested = SlotName(slot);
            // Only connected players' names count. An open seat's leftover or default name never blocks a profile.
            bool nameTaken = Enumerable.Range(0, Capacity).Any(i => i != slot && IsSlotOccupied(i) &&
                string.Equals(SlotName(i), requested, StringComparison.OrdinalIgnoreCase));
            if (nameTaken) SetSlotName(slot, previous);
            bool skinTaken = false;
            if (Skins != null)
            {
                // An open seat's placeholder skin moves aside for a connected player who chose it.
                int owner = Skins.GetOwner(skin);
                if (owner >= 0 && owner != slot && !IsSlotOccupied(owner)) Skins.Release(owner);
                // A request without a skin (NoSkin) keeps the current one and is not a conflict.
                skinTaken = skin != Skin_Handler.NoSkin && !Skins.TryAssign(slot, skin);
                // Every seat keeps a unique skin, even if the requested one could not be assigned.
                Skins.FillMissing();
            }
            if (SlotName(slot) != previous || ProfileSkinIndex(slot) != previousSkin)
            {
                ready.Remove(slot);
                if (slot == 0) Ready = false;
            }
            nextLobby = 0;
            return new LobbyMessage { profileResult = true, name = requested, skin = ProfileSkinIndex(slot),
                nameRejected = nameTaken, skinRejected = skinTaken };
        }

        // Send the Ready choice only after the local profile has finished updating.
        public void ToggleReady()
        {
            if (!relay.Active || Playing || match.LocalPlayerIndex < 0 || ProfileUpdating || !OptionsAvailable) return;
            Ready = !Ready;
            if (IsHost) { if (Ready) ready.Add(0); else ready.Remove(0); nextLobby = 0; }
            else SendLobby(NetworkManager.ServerClientId, new LobbyMessage { request = true, ready = Ready, optionsRevision = optionsRevision });
        }

        // Send lobby data reliably through the existing Relay messaging manager.
        private void SendLobby(ulong peer, LobbyMessage message)
        {
            string json = JsonUtility.ToJson(message);
            // Strings are written two bytes a character after a length, so size the buffer to fit this message.
            int size = sizeof(int) + json.Length * 2;
            if (size > MaxLobbyBytes) { Debug.LogWarning("Online lobby message is too large to send."); return; }
            using var writer = new FastBufferWriter(size, Allocator.Temp);
            writer.WriteValueSafe(json);
            // The fragmented channel splits messages bigger than one packet and still keeps them in order.
            relay.Network.CustomMessagingManager.SendNamedMessage(LobbyName, peer, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        // Only the host starts the match once the required players are ready.
        public void StartMatch()
        {
            if (!CanStart) return;
            relay.AcceptingConnections = false;
            if (!match.StartHostedMatch(FillWithBots)) { relay.AcceptingConnections = true; Status = match.Status; }
        }

        // Each online player saves their own result once per match, to the same leaderboards and history as local play.
        // It is marked online so the match history can show how it was played.
        private bool resultSaved;

        // Save this computer's confirmed result once, using the same account statistics as local play.
        private void SaveOnlineResult()
        {
            if (!Playing)
            {
                resultSaved = false;
                return;
            }
            if (resultSaved || !relay.Active || LocalSlot < 0 || !match.HasMatchFinished) return;
            MatchStat stat;
            bool hasResult = modeMatch != null ? modeMatch.TryGetSlotResult(LocalSlot, out stat) : TryGetRaceResult(out stat);
            if (!hasResult) return;
            resultSaved = true;
            AccountStats.Report(new[] { stat });
        }

        // Race is run by the shared network session, so the result comes from the host's latest update.
        private bool TryGetRaceResult(out MatchStat stat)
        {
            stat = default;
            var state = match.LatestState;
            if (state?.players == null || LocalSlot >= state.players.Length) return false;
            bool won = state.players[LocalSlot].won;
            // A Custom Race's win counts, but its time is not a record (see LocalMultiplayerSession.ReportMatchStats).
            float seconds = won && !RaceCustomRules.InPlay && local != null && local.Mode != null && local.Mode.Timer != null
                ? local.Mode.Timer.Elapsed : 0f;
            stat = new MatchStat(0, AccountStats.Race, won, state.players.Length, seconds, true);
            return true;
        }

        private void Update()
        {
            if (resumeRoom != null)
            {
                if (relay.Active && !relay.Busy) ResumeRoom();
                // The room ended during the reload: start from host/join as usual.
                else if (!relay.Busy) resumeRoom = null;
            }
            SaveOnlineResult();
            // Match the host's input delay to the guests' measured ping.
            if (modeMatch != null) modeMatch.HostInputDelay = IsHost && relay.Active ? relay.AverageGuestInputDelay : 0;
            if (modeMatch != null && Playing && relay.Active) modeMatch.SendLocalInput(match);
            if (!relay.Active)
            {
                if (relay.Busy || !listening) return;
                if (Playing) match.ReportRelayFailure("Online connection ended. " + relay.Error);
                else ResetLobby();
                Status = relay.Error;
                return;
            }
            if (!listening) return;
            if (relay.Active && !Playing && CanEditProfile && (IsHost || channels.ContainsKey(NetworkManager.ServerClientId)))
            {
                // Login restoration can briefly switch account profiles. Publish the completed login only.
                if (!AccountService.IsBusy && AccountService.IsSignedIn)
                    TrackAccountName(AccountService.DisplayName);
                if (profilePending && Time.realtimeSinceStartup >= nextProfile)
                {
                    nextProfile = Time.realtimeSinceStartup + profileRetryInterval;
                    if (IsHost)
                    {
                        // The host checks its own profile directly and shows the result the same way.
                        ApplyProfileResult(AcceptProfile(LocalSlot, ProfileRequest()));
                        profilePending = false;
                    }
                    else SendLobby(NetworkManager.ServerClientId, ProfileRequest());
                }
            }
            if (!IsHost && relay.Network.IsConnectedClient && !channels.ContainsKey(NetworkManager.ServerClientId))
                AddPeer(NetworkManager.ServerClientId);
            // Catches seats freed by the gameplay layer's own timeouts as well as Relay disconnects.
            if (IsHost && !Playing) SyncSeats();
            if (Playing || !IsHost || Time.realtimeSinceStartup < nextLobby) return;
            nextLobby = Time.realtimeSinceStartup + lobbyPublishInterval;
            var lobby = CaptureLobby();
            foreach (var entry in channels)
                if (match.GetRelayedSlot(entry.Value) >= 1)
                    SendLobby(entry.Key, lobby);
        }

        // Queue a new profile only when the completed account name has actually changed.
        private void TrackAccountName(string name)
        {
            if (string.Equals(lastAccountName, name, StringComparison.Ordinal)) return;
            lastAccountName = name;
            QueueProfile(name, profilePending ? pendingSkin : RequestedSkin());
        }

        // A failed join or timed-out lobby is finished. Clear both networking layers before trying again.
        private void ResetLobby()
        {
            if (listening && relay.Network != null && relay.Network.CustomMessagingManager != null)
            {
                relay.Network.CustomMessagingManager.UnregisterNamedMessageHandler(RelayMessageChannel.MessageName);
                relay.Network.CustomMessagingManager.UnregisterNamedMessageHandler(LobbyName);
            }
            listening = false;
            foreach (var channel in channels.Values) channel.Dispose();
            channels.Clear();
            match.Disconnect();
            ready.Clear();
            Ready = FillWithBots = profilePending = false;
            optionsReceived = false;
            optionsRevision = 0;
            // A guest goes back to its difficulty from before joining. A host keeps its own.
            if (ownDifficulty >= 0) selectedDifficulty = ownDifficulty;
            ownDifficulty = -1;
            // A dropped room restores the guest's own display help, rather than keeping the old host's.
            if (ownDisplay >= 0) selectedDisplay = ownDisplay;
            ownDisplay = -1;
            ModeOptions.SetRoomDifficulty(this, selectedDifficulty);
            ModeOptions.SetRoomDisplay(this, selectedDisplay);
            // A guest's own saved Custom rules come back too.
            UseOwnCustom();
            Array.Clear(acceptedProfiles, 0, acceptedProfiles.Length);
            Array.Clear(profileConnections, 0, profileConnections.Length);
            Array.Clear(seatOwners, 0, seatOwners.Length);
            Array.Clear(profileResults, 0, profileResults.Length);
            NameRejected = SkinRejected = false;
            RejectedName = null;
            Array.Clear(guestOccupied, 0, guestOccupied.Length);
            profileRevision = 0;
            lastAccountName = pendingName = null;
            nextLobby = nextProfile = 0;
            // Names and skins from the previous room belong to players who are not in the next one.
            // This player's own name and remembered skin are sent again once the new room assigns a seat.
            for (int slot = 0; slot < Skin_Handler.MaxPlayers; slot++) SetSlotName(slot, null);
            Skins?.ResetToDefaults();
        }

        // Close the room connection and return this mode to its setup screen.
        public void Leave()
        {
            ModeOptions.ClearRoomDifficulty(this);
            ClearCustom();
            relay.Leave();
            match.Disconnect();
            if (local != null) local.ReturnToSetup();
            else UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }

        // Close networking and restore normal time before loading the main menu.
        public void MainMenu()
        {
            ModeOptions.ClearRoomDifficulty(this);
            ClearCustom();
            relay.Leave();
            match.Disconnect();
            Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuScene);
        }

        // Remove Relay callbacks and message handlers, then dispose the scene's peer channels.
        private void OnDestroy()
        {
            // An old scene cannot clear the settings owned by its replacement after a rematch.
            ModeOptions.ClearRoomDifficulty(this);
            ClearCustom();
            relay.PeerConnected -= AddPeer;
            relay.PeerDisconnected -= RemovePeer;
            if (listening && relay.Network != null && relay.Network.CustomMessagingManager != null)
            {
                relay.Network.CustomMessagingManager.UnregisterNamedMessageHandler(RelayMessageChannel.MessageName);
                relay.Network.CustomMessagingManager.UnregisterNamedMessageHandler(LobbyName);
            }
            foreach (var channel in channels.Values) channel.Dispose();
            channels.Clear();
        }
    }
}
