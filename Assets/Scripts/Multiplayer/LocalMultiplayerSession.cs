// Manages shared-device player setup, starts the chosen mode and coordinates Pause and match results.

using System.Collections.Generic;
using Escape4Now.Accounts;
using Escape4Now.Map;
using Escape4Now.Player;
using Escape4Now.TurnSystem;
using Escape4Now.Bots;
using Escape4Now.GameModes;
using Escape4Now.Input;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Escape4Now.Multiplayer
{
    //Owns participant setup, match lifecycle, and the shared pause state.
    [DefaultExecutionOrder(-10000)]
    public sealed class LocalMultiplayerSession : MonoBehaviour
    {
        [SerializeField] private bool showTemporaryUI = true;
        [Header("Game Mode")]
        [SerializeField] private string setupTitle = "Escape 4 Now";
        [SerializeField] private GameModeController gameMode;
        [SerializeField] private bool showDisplayOptions = true;
        [Header("Player Colors")]
        [SerializeField]
        private PlayerColorPalette playerPalette;
        [SerializeField, HideInInspector] private Color[] playerColors =
        {
            new Color(0.15f, 0.7f, 1f), new Color(1f, 0.35f, 0.3f),
            new Color(0.3f, 0.85f, 0.4f), new Color(1f, 0.8f, 0.2f)
        };
        [Header("Player Skins")]
        [SerializeField, Tooltip("Gives each player a different skin when the match starts.")]
        private Skin_Handler skinHandler;
        private static LocalMultiplayerSession instance;
        private readonly List<MonoBehaviour> heldScripts = new List<MonoBehaviour>();
        private IsometricMapTemplate map;
        private IPlayerGridMap ActiveMap => gameMode != null ? gameMode.GridMap : null;
        public GameModeController Mode => gameMode;
        public Skin_Handler Skins => skinHandler;
        public static GameplayInputBindings InputBindings => instance != null && instance.gameMode != null
            ? instance.gameMode.InputBindings : null;
        private TurnSystemController turns;
        private GameTimer matchTimer;
        private PlayerCharacter sourcePlayer;
        private PlayerCharacter[] participants;
        [Header("Lobby Defaults")]
        [SerializeField, Range(1, 4)] private int playerCount = 2;
        [SerializeField] private string[] playerNames = { "Player 1", "Player 2", "Player 3", "Player 4" };
        [Header("Local Player Controllers")]
        [SerializeField, Tooltip("Default Human/Bot choices for the four lobby slots in Race and Survival.")]
        private bool[] playerIsBot = new bool[4];
        [Header("Bot Thinking and Puzzle Timing")]
        // Shared pacing settings for the Race and Survival bots created by this session.
        [SerializeField] private TurnBotSettings botTiming = new TurnBotSettings();
        [Header("Optional Network Component")]
        [SerializeField] private LanMultiplayerSession lan;

        [Header("Monster Mode")]
        [SerializeField] private MonsterCharacter monster;
        [SerializeField, Tooltip("Use the existing AI monster when no lobby slot selects Monster. Turn off for survivor-only map and puzzle tests.")]
        private bool spawnAIMonsterWhenUnassigned = true;
        public IReadOnlyList<PlayerCharacter> Participants => participants;
        private string status = "";
        private bool pauseMenuOpen;
        private InputAction pauseAction;
        private bool showEventTiles;
        private bool showItemObstacles;
        private bool showKeyLocation;
        public bool MatchStarted { get; private set; }
        public string Status => status;
        public bool ShowTemporaryUI => showTemporaryUI;
        public static bool MatchIsRunning => instance != null && instance.MatchStarted;
        public static bool MatchHasEnded => instance != null && instance.MatchStarted && instance.HasMatchFinished();
        public static bool GameplayPaused => instance != null && instance.pauseMenuOpen;
        // Locker reveals go dark during Blackout like the rest of the map, for people and bots alike.
        public static bool ShowItemObstacles => instance != null && instance.showItemObstacles && !instance.InBlackout;
        public static bool ShowKeyLocation => instance != null && instance.showKeyLocation && !instance.InBlackout;
        private MapEventController mapEvents;
        // True while a Blackout event is running. Guests get the count from the host's match updates.
        private bool InBlackout
        {
            get
            {
                if (gameMode is SurvivalModeController survival) return survival.Events != null && survival.Events.BlackoutTurns > 0;
                if (mapEvents == null && map != null) mapEvents = map.GetComponent<MapEventController>();
                return mapEvents != null && mapEvents.BlackoutTurns > 0;
            }
        }

        // The local device slot (0-3) allowed to drive the shared actions, or -1 for any device.
        // Online always uses this computer's first slot; local play follows the turn's lobby slot.
        public static int ActiveInputSlot
        {
            get
            {
                if (instance == null || !instance.MatchStarted
                    || instance.turns == null || instance.participants == null) return -1;
                // Online, this computer controls one human through its first local device slot.
                // The room checks whose turn it is; remote lobby slots never select our controller.
                if (LanMultiplayerSession.Active) return 0;
                if (instance.turns.CurrentTurnOwner == TurnOwner.Enemy)
                    return instance.monsterPlayerIndex >= 0 && !instance.IsBotPlayer(instance.monsterPlayerIndex)
                        ? instance.monsterPlayerIndex : -1;
                for (int i = 0; i < instance.participants.Length; i++)
                {
                    PlayerCharacter player = instance.participants[i];
                    if (player == null || !instance.turns.IsPlayersTurn(player)) continue;
                    // Participants skip the Monster's lobby slot, the same way CreateParticipants does.
                    int slot = instance.monsterPlayerIndex >= 0 && i >= instance.monsterPlayerIndex ? i + 1 : i;
                    return instance.IsBotPlayer(slot) ? -1 : slot;
                }
                return -1;
            }
        }

        // The shared action maps a turn-based match reads from (Player and Monster).
        public static IEnumerable<InputActionMap> TurnInputMaps()
        {
            var maps = new List<InputActionMap>();
            GameplayInputBindings bindings = InputBindings;
            if (bindings != null)
                foreach (InputAction action in bindings.Actions)
                    if (action != null && action.actionMap != null && !maps.Contains(action.actionMap)) maps.Add(action.actionMap);
            InputActionMap monsterMap = InputSystem.actions != null ? InputSystem.actions.FindActionMap("Monster") : null;
            if (monsterMap != null && !maps.Contains(monsterMap)) maps.Add(monsterMap);
            return maps;
        }
        private int monsterPlayerIndex = -1;
        private bool statsReported;

        // Keep the saved player arrays large enough for all lobby slots.
        private void OnValidate()
        {
            if (playerIsBot == null || playerIsBot.Length != 4) System.Array.Resize(ref playerIsBot, 4);
            if (playerColors == null || playerColors.Length != 4)
                System.Array.Resize(ref playerColors, 4);
            if (playerNames == null || playerNames.Length != 4)
                System.Array.Resize(ref playerNames, 4);
            playerCount = Mathf.Clamp(playerCount, gameMode != null ? gameMode.MinimumPlayers : 2, 4);
        }

        public Color GetPlayerColor(int index)
        {
            // Older scenes can keep their saved colors until a shared palette is assigned.
            if (playerPalette != null) return playerPalette.GetColor(index);
            return playerColors != null && index >= 0 && index < playerColors.Length
                ? playerColors[index] : Color.white;
        }

        //Turn controls are available once the shared-device match has started.
        public static bool AllowTurnButtons => (instance == null || instance.MatchStarted)
            && (!LanMultiplayerSession.Active || LanMultiplayerSession.Instance.IsMyTurn);

        //Clears the scene reference when another Play Mode run begins.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { instance = null; }

        //Applies the host's pause state to every local copy of a network match.
        internal void ApplyNetworkPause(bool paused, bool matchFinished)
        {
            pauseMenuOpen = paused;
            Time.timeScale = paused || matchFinished ? 0f : 1f;
        }

        //Waits for a player count without disabling a teammate's menu canvas.
        private void Awake()
        {
            instance = this;
            string configurationError = "";
            if (gameMode == null || !gameMode.ValidateConfiguration(out configurationError))
            {
                status = gameMode == null ? "Assign a game mode component in the Inspector." : configurationError;
                Debug.LogError(status, this);
                enabled = false;
                return;
            }
            map = ActiveMap as IsometricMapTemplate;
            turns = gameMode.Turns;
            matchTimer = gameMode.Timer;
            sourcePlayer = gameMode.PlayerTemplate;
            foreach (MonoBehaviour script in gameMode.GameplayComponents)
            {
                if (script == null || !script.enabled || heldScripts.Contains(script)) continue;
                heldScripts.Add(script);
                script.enabled = false;
            }
            if (sourcePlayer != null)
                foreach (Renderer renderer in sourcePlayer.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            if (gameMode.SupportsLan && map != null && lan != null)
            {
                lan.Initialize(this);
            }
            // A stand-alone copy of Pause that is not part of the Player map, so ControllerHandling's
            // turn restriction never applies to it: every player can pause, even outside their turn.
            InputAction sharedPause = gameMode.InputBindings.Pause;
            if (sharedPause != null)
            {
                pauseAction = sharedPause.Clone();
                pauseAction.Enable();
            }
        }

        //The shared Pause action is supplied by the project's Input Actions asset.
        private void Update()
        {
            if (!MatchStarted)
                return;

            if (HasMatchFinished())
            {
                ReportMatchStats();
                Time.timeScale = 0f;
                return;
            }

            if (pauseAction == null || !pauseAction.WasPressedThisFrame())
                return;

            if (pauseMenuOpen)
                ResumeMatch();
            else
                OpenPauseMenu();
        }

        private void OpenPauseMenu() { PauseGame(); }
        private void ResumeMatch() { ResumeGame(); }

        //A replacement UI can connect its player-count selector to this method.
        //Updates the lobby player count and clears invalid Monster selections.
        public void SetPlayerCount(int count)
        {
            playerCount = Mathf.Clamp(count, gameMode != null ? gameMode.MinimumPlayers : 2, gameMode != null ? gameMode.MaximumPlayers : 4);

            if (monsterPlayerIndex >= playerCount)
            {
                if (gameMode is SurvivalModeController survival) survival.SetSetupRole(monsterPlayerIndex, SurvivalRole.Survivor);
                monsterPlayerIndex = -1;
            }
        }

        //A replacement UI can turn off the placeholder panel without changing gameplay.
        public void SetTemporaryUIVisible(bool visible) { showTemporaryUI = visible; }

        //A replacement UI can connect its Start button to this method.
        public void StartLocalMatch() { TryStartLocalMatch(playerCount); }

        //Places separate players on valid room floors before any other spawners start.
        public bool TryStartLocalMatch(int count)
        {
            if (LanMultiplayerSession.Active) return false;
            return CreateParticipants(count);
        }

        //The network session calls this after the lobby is ready.
        internal bool StartOnlineSurvival(int count, int? hostSeed)
        {
            if (!(gameMode is SurvivalModeController)) return false;
            return CreateParticipants(count, hostSeed);
        }

        internal bool StartNetworkMatch(int count) => gameMode != null && gameMode.SupportsLan && CreateParticipants(count);


        // Bots get a random name from Bot Names for this match. Only the computer running the match marks
        // bots, so online guests keep the names the host sends instead of picking their own.
        private void NameBots(int count)
        {
            var bots = new bool[count];
            var current = new string[count];
            for (int i = 0; i < count; i++)
            {
                bots[i] = IsBotPlayer(i);
                current[i] = GetPlayerName(i);
            }
            string[] named = Escape4Now.Player.BotNameList.Assign(bots, current);
            for (int i = 0; i < count && i < playerNames.Length; i++)
                if (bots[i]) playerNames[i] = named[i];
        }

        // Creates the players and Monster for the selected game mode.
        // Check setup and prepare the chosen mode before cloning players or starting the timer.
        private bool CreateParticipants(int count, int? hostSeed = null)
        {
            if (MatchStarted) return false;
            if (gameMode == null || count < gameMode.MinimumPlayers || count > gameMode.MaximumPlayers)
            {
                status = "Choose a supported player count for this mode.";
                return false;
            }

            NameBots(count);
            var usedNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (skinHandler != null && !skinHandler.AllAssigned(count))
            { status = "Each player needs to pick a skin."; return false; }
            for (int i = 0; i < count; i++)
            {
                if (!usedNames.Add(GetPlayerName(i)))
                {
                    status = "Each player needs a different name.";
                    return false;
                }
            }

            if (gameMode == null)
            {
                status = "Assign a game mode component in the Inspector.";
                return false;
            }
            if (!gameMode.ValidateConfiguration(out string configurationError))
            {
                status = configurationError;
                return false;
            }
            if (ActiveMap == null || turns == null || sourcePlayer == null)
            {
                status = "The scene needs a map, player, turn system, and input actions.";
                return false;
            }

            if (gameMode is SurvivalModeController)
            {
                if (sourcePlayer.GetComponent<SurvivalBotController>() == null)
                {
                    status = "Assign a Survival Bot Controller on the player template.";
                    return false;
                }
            }
            else if (gameMode.SupportsBots && sourcePlayer.GetComponent<BotController>() == null)
            {
                status = "Assign a Bot Controller on the Race player template.";
                return false;
            }

            var survival = gameMode as SurvivalModeController;

            int monsterSlot = survival != null ? monsterPlayerIndex : -1;

            bool monsterIsBot = monsterSlot >= 0 && IsBotPlayer(monsterSlot);
            bool monsterIsPlayer = monsterSlot >= 0 && !monsterIsBot;

            bool monsterMode = monsterSlot >= 0 || survival != null
                && spawnAIMonsterWhenUnassigned
                && monster != null
                && !survival.HasExternalMonsterConfiguration;

            if (monsterSlot >= 0 && (monsterSlot >= count || count < 2 || monster == null))
            {
                status = "Assign a Monster and at least one survivor for the selected role.";
                return false;
            }

            try
            {
                if (hostSeed.HasValue && ActiveMap is SurvivalMap replicated)
                {
                    if (!replicated.GenerateWithSeed(hostSeed.Value)) throw new System.InvalidOperationException(replicated.LastGenerationError);
                }
                else ActiveMap.PrepareLayout();
            }
            catch (System.InvalidOperationException error)
            {
                status = error.Message;
                return false;
            }

            if (survival != null) survival.ConfigureMonster(monsterMode ? monster : null);
            if (!gameMode.PrepareMatch(count, out status)) return false;

            // Removes the hidden template from its previous tile.
            ActiveMap.RemoveOccupant(sourcePlayer.GridPosition);

            var cells = new List<Vector2Int>();

            for (int i = 0; i < count; i++)
            {
                if (ActiveMap.TryGetPlayerSpawn(i, out Vector2Int cell))
                    cells.Add(cell);
            }

            if (cells.Count < count)
            {
                status = "There are not enough open spaces for the players.";
                return false;
            }

            MonsterCharacter matchMonster = null;
            SurvivalMap survivalMap = null;
            Vector2Int monsterSpawn = default;

            if (monsterMode)
            {
                matchMonster = monster;
                survivalMap = ActiveMap as SurvivalMap;

                if (matchMonster == null || survivalMap == null)
                {
                    status = "Assign a Monster and Survival Map.";
                    return false;
                }


                monsterSpawn = survival.Objectives.MonsterSpawn;
            }

            int survivorCount = monsterSlot >= 0 ? count - 1 : count;
            participants = new PlayerCharacter[survivorCount];

            sourcePlayer.gameObject.SetActive(false);

            for (int i = 0; i < survivorCount; i++)
            {
                int lobbyIndex = i;

                // Skips the lobby slot selected to become the Monster.
                if (monsterSlot >= 0 && lobbyIndex >= monsterSlot)
                    lobbyIndex++;

                PlayerCharacter player = lobbyIndex == 0
                    ? sourcePlayer
                    : Instantiate(sourcePlayer);

                participants[i] = player;

                player.ConfigureParticipant(
                    ActiveMap,
                    turns,
                    cells[i],
                    lobbyIndex + 1,
                    GetPlayerColor(lobbyIndex),
                    GetPlayerName(lobbyIndex),
                    gameMode);

                //Uses the lobby slot so skins stay correct when a slot is skipped for the Monster.
                if (skinHandler != null)
                    skinHandler.ApplyTo(player, lobbyIndex);

                bool isBot = gameMode.SupportsBots
                    && (!LanMultiplayerSession.Active || LanMultiplayerSession.RunsOnlineBots)
                    && IsBotPlayer(lobbyIndex);

                player.SetBotControlled(isBot);

                if (gameMode is SurvivalModeController)
                {
                    SurvivalBotController survivalBot = player.GetComponent<SurvivalBotController>();

                    if (survivalBot != null)
                    {
                        survivalBot.Configure(botTiming);
                        survivalBot.enabled = isBot;
                    }
                }
                else
                {
                    BotController bot = player.GetComponent<BotController>();

                    if (isBot)
                    {
                        bot.Configure(botTiming);
                        bot.enabled = true;
                        bot.ResetSearchMemory();
                    }
                    else if (bot != null)
                    {
                        bot.enabled = false;
                    }
                }

                player.enabled = true;

                if (player.Inventory != null)
                    player.Inventory.enabled = true;

                foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = true;
            }

            gameMode.BeginMatch(participants);

            ApplyDisplayOptions();

            turns.ConfigureEnemyTurn(
                matchMonster != null,
                matchMonster != null && monsterSlot >= 0
                ? GetPlayerName(monsterSlot)
                : "Monster",
                ActiveMap.LayoutSeed);

            turns.SetPlayers(gameMode.BuildTurnParticipants(participants), ActiveMap.LayoutSeed);

            // Initializes the Monster with the surviving players.
            if (matchMonster != null)
            {
                matchMonster.Initialize(
                    survivalMap,
                    turns,
                    participants,
                    monsterSpawn);
                matchMonster.SetAIControlled(monsterIsBot || !monsterIsPlayer);

                matchMonster.gameObject.SetActive(true);
                matchMonster.enabled = true;
            }

            gameMode.EnableMatchInputs();

            foreach (PlayerCharacter player in participants)
                player.gameObject.SetActive(true);

            foreach (MonoBehaviour script in heldScripts)
            {
                if (script == null) continue;

                if (LanMultiplayerSession.IsClient
                    && (script is Escape4Now.Items.ItemSpawner
                    || script is Escape4Now.Obstacles.ObstacleSpawner))
                    continue;

                script.enabled = true;
            }

            if (LanMultiplayerSession.IsClient && map != null)
                map.GenerateBlankMap();

            MatchStarted = true;
            status = "";
            Time.timeScale = 1f;

            return true;
        }

        // Selects or deselects a player as the Monster in Survival Mode.
        public void SetMonsterPlayer(int index)
        {
            if (MatchStarted || !(gameMode is SurvivalModeController)
                || index < 0 || index >= playerCount)
                return;

            monsterPlayerIndex = monsterPlayerIndex == index ? -1 : index;
            var survival = (SurvivalModeController)gameMode;
            for (int slot = 0; slot < gameMode.MaximumPlayers; slot++)
                survival.SetSetupRole(slot, slot == monsterPlayerIndex ? SurvivalRole.Monster : SurvivalRole.Survivor);
        }

        // Returns whether the specified player is selected as the Monster.
        public bool IsMonsterPlayer(int index)
        {
            return monsterPlayerIndex == index;
        }

        //Returns whether the selected player slot is a bot.
        public bool IsBotPlayer(int index)
        {
            return gameMode != null && gameMode.SupportsBots && index >= 0
                && playerIsBot != null && index < playerIsBot.Length && playerIsBot[index];
        }

        // Set a lobby slot's bot choice before participants are created.
        public void SetBotPlayer(int index, bool value)
        {
            if (MatchStarted || index < 0 || index >= playerIsBot.Length) return;
            playerIsBot[index] = gameMode != null && gameMode.SupportsBots && value;
        }

        //Keeps match controls in one menu instead of covering the map.
        public void PauseGame()
        {
            if (!MatchStarted || HasMatchFinished()) return;
            pauseMenuOpen = true;
            Time.timeScale = 0f;
            if (LanMultiplayerSession.Active) lan.Submit("pause");
        }

        // Return from the pause menu through the same shared pause handling.
        public void ResumeGame()
        {
            if (LanMultiplayerSession.Active) lan.Submit("resume");
            else ApplyNetworkPause(false, HasMatchFinished());
        }

        public int PlayerCount => playerCount;
        public string SetupTitle => setupTitle;
        public bool ShowDisplayOptions => showDisplayOptions;
        public GameTimer Timer => matchTimer;
        public bool ShowEventTiles => showEventTiles;
        // Ask the active game mode for its result only after a match has started.
        public bool TryGetResult(out MatchResult result)
        {
            result = default;
            return MatchStarted && gameMode != null && gameMode.TryGetResult(participants, out result);
        }

        public void SetPlayerName(int index, string value)
        {
            if (!MatchStarted && index >= 0 && index < playerNames.Length) playerNames[index] = value;
        }

        // Forward the reveal choice to the current mode's event source without changing event placement.
        public void SetEventTilesVisible(bool value)
        {
            showEventTiles = value;
            map?.GetComponent<MapEventController>()?.SetEventLocationsVisible(value);
            if (gameMode is SurvivalModeController survival) survival.Events.SetEventLocationsVisible(value);
        }

        public void SetItemObstaclesVisible(bool value) { showItemObstacles = value; }
        public void SetKeyLocationVisible(bool value) { showKeyLocation = value; }

        // Use the display choices from the Options page, exactly as the page shows them (including its
        // defaults when nothing is saved yet), so the match always matches the page.
        public void ApplyDisplayOptions()
        {
            SetEventTilesVisible(ModeOptions.GetDisplay(ModeOptions.ShowEventTiles));
            SetItemObstaclesVisible(ModeOptions.GetDisplay(ModeOptions.ShowItemObstacles));
            SetKeyLocationVisible(ModeOptions.GetDisplay(ModeOptions.ShowKeyLocation));
            if (gameMode is SurvivalModeController survival)
                survival.Tasks.SetTaskNamesVisible(ModeOptions.GetDisplay(ModeOptions.ShowTaskNames));
        }

        //Keeps a finished match stopped if the pause menu is opened after the result.
        private bool HasMatchFinished()
        {
            return gameMode != null && gameMode.TryGetResult(participants, out _);
        }

        //Survivors win by escaping and the monster wins if none did, so a timeout counts for the monster.
        //Bots and an AI monster record nothing. Only the local game reports, once per match.
        private void ReportMatchStats()
        {
            if (statsReported || LanMultiplayerSession.Active) return;
            statsReported = true;
            var survival = gameMode as SurvivalModeController;
            gameMode.TryGetWinner(participants, out PlayerCharacter winner);
            string mode = survival != null ? AccountStats.Survivor : AccountStats.Race;
            var stats = new List<MatchStat>();
            bool anyoneEscaped = false;
            //Bots count as players here, but an AI monster does not.
            int players = participants.Length + (monsterPlayerIndex >= 0 ? 1 : 0);
            for (int i = 0; i < participants.Length; i++)
            {
                //Participants skip the Monster's lobby slot, the same way CreateParticipants does.
                int slot = monsterPlayerIndex >= 0 && i >= monsterPlayerIndex ? i + 1 : i;
                bool won = survival != null ? survival.OutcomeOf(participants[i]) == SurvivorOutcome.Escaped : participants[i] == winner;
                anyoneEscaped |= won;
                // A Custom match can have any timer and no events, so its wins count but its times are not records.
                bool custom = RaceCustomRules.InPlay || SurvivalCustomRules.InPlay;
                float seconds = !won || custom ? 0f
                    : survival != null ? survival.EscapeTimeOf(participants[i]) : matchTimer.Elapsed;
                if (!IsBotPlayer(slot)) stats.Add(new MatchStat(slot, mode, won, players, seconds));
            }
            if (monsterPlayerIndex >= 0 && !IsBotPlayer(monsterPlayerIndex))
                stats.Add(new MatchStat(monsterPlayerIndex, AccountStats.MonsterRole, !anyoneEscaped, players,
                    anyoneEscaped || SurvivalCustomRules.InPlay ? 0f : matchTimer.Elapsed));
            AccountStats.Report(stats);
        }

        // Return a trimmed, bounded name and fall back to the slot's default when it is empty.
        public string GetPlayerName(int index)
        {
            string value = index >= 0 && index < playerNames.Length ? playerNames[index] : null;
            value = string.IsNullOrWhiteSpace(value) ? "Player " + (index + 1) : value.Trim();
            value = value.Replace("<", "").Replace(">", "").Trim();
            if (value.Length == 0) value = "Player " + (index + 1);
            return value.Length > 16 ? value.Substring(0, 16) : value;
        }

        //A new match reloads the scene and gets a new school floor plan.
        // Reload setup instead of carrying a finished match's objects and progress into the next match.
        public void ReturnToSetup()
        {
            if (lan != null) lan.Disconnect();
            Time.timeScale = 1f;
            // Tutorials leave to the main menu instead of reloading the mode's setup screen.
            if (!string.IsNullOrEmpty(ReturnSceneOverride)) { SceneManager.LoadScene(ReturnSceneOverride); return; }
            SceneManager.LoadScene(gameObject.scene.name);
        }

        // Set by a tutorial: leaving or finishing loads this scene instead of the setup screen.
        public string ReturnSceneOverride { get; set; }

        // Set by an online room: after a finished match, return to that same room instead of setup.
        public System.Action OnlineReturnToRoom { get; set; }

        // The results screen's "Back to Lobby". Local play returns to setup; online play keeps its room.
        public void ReturnAfterMatch()
        {
            if (OnlineReturnToRoom != null) OnlineReturnToRoom();
            else ReturnToSetup();
        }

        //Clears only this session's static reference when the scene closes.
        private void OnDestroy()
        {
            pauseAction?.Dispose();
            pauseAction = null;
            if (instance == this) instance = null;
        }
    }
}
