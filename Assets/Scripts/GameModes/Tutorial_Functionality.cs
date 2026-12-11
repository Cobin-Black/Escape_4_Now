using Escape4Now.Items;
using Escape4Now.Map;
using Escape4Now.Obstacles;
using Escape4Now.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Escape4Now.GameModes
{
    //Lists the tutorial sections in the order they are played. Key Battle comes right before the final Exit section.
    public enum TutorialSection { Movement = 1, Items = 2, Obstacles = 3, EventTriggers = 4, KeyBattle = 5, Exit = 6 }

    //Runs the tutorial one section at a time. Each section reloads the scene so the player starts back on their default tile,
    //then turns the map's events, obstacles, and exit on or off for that lesson.
    public sealed class Tutorial_Functionality : MonoBehaviour
    {
        //Scene pieces the tutorial controls. Found in the scene when left empty.
        [SerializeField] private IsometricMapTemplate map;
        [SerializeField] private MapEventController mapEvents;
        [SerializeField] private ObstacleSpawner obstacleSpawner;
        [SerializeField] private ItemSpawner itemSpawner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField, Tooltip("The tutorial player uses the first skin.")]
        private Skin_Handler skinHandler;

        //Section used when Play mode starts, so a single section can be tested.
        [SerializeField] private TutorialSection startingSection = TutorialSection.Movement;

        //Item placed in the inventory for the Items section.
        [SerializeField] private DoubleDiceItem doubleDicePrefab;
        //Key that unlocks the exit door, like the one hidden in a locker in the real game.
        [SerializeField] private KeyItem keyItemPrefab;
        //Puts the key in the Obstacles section's locker, so the lesson teaches where keys come from.
        [SerializeField] private bool lockerHoldsKey;
        //Starts the Exit section with the key, since the exit door only opens for a player holding one.
        [SerializeField] private bool startWithKey;

        //Puts the Double Dice on the floor for the player to pick up, instead of straight into the inventory.
        [SerializeField] private bool itemOnFloor;
        //Where the floor item goes, counted from the player's starting tile.
        [SerializeField] private Vector2Int itemOffset = new Vector2Int(2, 0);

        //Where the forced obstacle and Warp tile go, counted from the player's starting tile.
        [SerializeField] private Vector2Int obstacleOffset = new Vector2Int(1, 0);
        [SerializeField] private Vector2Int warpOffset = new Vector2Int(0, 2);

        //Exit tile for the final section. The exit is hidden in earlier sections so it cannot end them early.
        [SerializeField] private Vector2Int exitPosition = new Vector2Int(9, 0);
        [SerializeField] private bool exitOnlyInFinalSection = true;

        //Keeps the random Double Dice and Custom Dice off the floor so they do not mix with the lessons.
        [SerializeField] private bool disableFloorItems = true;

        //Scene loaded when the tutorial is finished. Empty stays on the tutorial.
        [SerializeField] private string sceneAfterTutorial = "";

        //Multi-scene tutorial: the scene loaded when this scene's lesson is done. Empty moves to the next section in this scene.
        [SerializeField] private string nextTutorialScene = "";
        //Marks the last scene of a multi-scene tutorial, so finishing it ends the tutorial.
        [SerializeField] private bool isLastTutorialScene;
        //Places every event type in the Event Triggers section, and any of them ends the lesson, instead of only the Warp.
        [SerializeField] private bool showAllEventTypes;
        //The Obstacles section's locker. Uses the same blue hallway Lockers as Race mode.
        [SerializeField] private SchoolFurniture lessonLockerPrefab;
        //The new Race locker model (filled / empty looks) used in the Obstacles section, and the side it faces.
        //South and West face the camera, so the player can watch it change when the item is taken out.
        [SerializeField] private ObstacleGridControl lessonLockerModel;
        [SerializeField] private ObstacleFacing lessonLockerFacing = ObstacleFacing.South;

        //Key Battle section: a practice dummy holding the key stands this many tiles from the player.
        [SerializeField] private Vector2Int dummyOffset = new Vector2Int(2, 0);
        [SerializeField] private string dummyName = "Practice Dummy";
        [SerializeField, Tooltip("Skin the dummy wears, so it looks different from the player.")]
        private int dummySkinIndex = 1;

        //Section to load next. It survives the scene reload, and is cleared when Play mode starts.
        private static TutorialSection? pendingSection;

        private TutorialSection currentSection;
        private bool sectionComplete;
        private bool playerHadRolled;
        private bool tutorialItemUsed;
        private bool tutorialItemPickedUp;
        private Vector2Int startCell;
        private Item tutorialItem;
        private ObstacleStorage tutorialObstacle;
        private bool tutorialObstacleFilled;
        private int completedFrame;

        //Interact action from the project-wide Input System asset, used to move on once a section is complete.
        private InputAction interactAction;

        //Tells the tutorial UI what is happening.
        public event System.Action<TutorialSection> SectionStarted;
        public event System.Action<TutorialSection> SectionCompleted;
        public event System.Action TutorialCompleted;

        //Read-only tutorial state for the UI.
        public TutorialSection CurrentSection => currentSection;
        public bool IsSectionComplete => sectionComplete;
        public bool IsFinalSection => currentSection == TutorialSection.Exit || isLastTutorialScene;
        public bool ShowsAllEventTypes => showAllEventTypes;
        //The Items section's Double Dice, and whether the player has it yet, for the tutorial UI.
        public Item TutorialItem => tutorialItem;
        public bool TutorialItemPickedUp => tutorialItemPickedUp;
        //The Obstacles section's locker, so the tutorial UI points at the same one.
        public ObstacleStorage TutorialObstacle => tutorialObstacle;
        //True when each lesson is its own scene, false when every section plays in this one scene.
        public bool UsesSceneParts => !string.IsNullOrEmpty(nextTutorialScene) || isLastTutorialScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedState()
        {
            pendingSection = null;
        }

        //Sets the section's rules before the map, events, and obstacles run their own setup.
        private void Awake()
        {
            //Reaching the exit pauses the game, so undo that from any earlier section.
            Time.timeScale = 1f;
            currentSection = pendingSection ?? startingSection;
            // Reuse the configured Interact action so the lesson does not depend on a fixed keyboard key.
            interactAction = Escape4Now.Input.GameplayInputContext.Current != null
                ? Escape4Now.Input.GameplayInputContext.Current.Interact : null;
            if (interactAction == null) Debug.LogWarning($"{name}: Input action 'Player/Interact' was not found.");
            FindSceneReferences();
            ApplySectionRules();
        }

        //Listens for the Warp tile being used.
        private void OnEnable()
        {
            if (mapEvents != null) mapEvents.EventTriggered += OnEventTriggered;
        }

        private void OnDisable()
        {
            if (mapEvents != null) mapEvents.EventTriggered -= OnEventTriggered;
        }

        //Gives the section's starting item once the inventory is ready, then announces the section.
        private void Start()
        {
            if (skinHandler != null) skinHandler.ApplyTo(player, 0);
            //The tutorial has no gamemode script, so the exit is open and no key is needed to leave.
            if (currentSection == TutorialSection.Exit && startWithKey) GiveTutorialKey();
            if (currentSection == TutorialSection.Items)
            {
                if (itemOnFloor) PlaceTutorialItemOnFloor();
                else GiveTutorialItem();
            }
            if (currentSection == TutorialSection.KeyBattle) SetUpKeyBattle();
            Debug.Log($"[Tutorial] Section {(int)currentSection}: {currentSection}.");
            SectionStarted?.Invoke(currentSection);
        }

        //Checks whether the player has finished the current lesson.
        private void Update()
        {
            if (player == null) return;
            bool finishedMoving = FinishedMovingThisFrame();
            if (sectionComplete)
            {
                //Skip the frame the section ended, so the press that finished it (like opening the obstacle) does not also advance.
                if (Time.frameCount > completedFrame && interactAction != null && interactAction.WasPressedThisFrame())
                    AdvanceToNextSection();
                return;
            }

            switch (currentSection)
            {
                case TutorialSection.Movement:
                    if (finishedMoving) CompleteCurrentSection();
                    break;
                case TutorialSection.Items:
                    //The item counts as used once it has been in the inventory and is gone again.
                    if (tutorialItem != null && player.Inventory != null)
                    {
                        if (player.Inventory.HasItem(tutorialItem)) tutorialItemPickedUp = true;
                        else if (tutorialItemPickedUp) tutorialItemUsed = true;
                    }
                    if (tutorialItemUsed && finishedMoving) CompleteCurrentSection();
                    break;
                case TutorialSection.Obstacles:
                    if (tutorialObstacle == null) SetUpTutorialObstacle();
                    //Only ends once the item put in the locker has been taken out. The locker's look switches
                    //from full to empty at that moment, and the end card points that out.
                    if (tutorialObstacle != null && tutorialObstacleFilled && !tutorialObstacle.HasItem)
                    {
                        TutorialObstacleEmptied = true;
                        CompleteCurrentSection();
                    }
                    break;
                case TutorialSection.KeyBattle:
                    UpdateKeyBattle();
                    break;
                case TutorialSection.Exit:
                    if (player.HasReachedExit) CompleteCurrentSection();
                    break;
            }
        }

        //Ends the current section and locks the player until Interact is pressed. Called automatically when the lesson is done, or by the UI to skip it.
        public void CompleteCurrentSection()
        {
            if (sectionComplete) return;
            sectionComplete = true;
            completedFrame = Time.frameCount;
            //The menu lock stops rolling, moving, using items, and opening obstacles. The reload gives the next section a fresh player.
            if (player != null) player.SetInMenu(true);
            RemoveTutorialItem();
            Debug.Log($"[Tutorial] Section {(int)currentSection} complete.");
            SectionCompleted?.Invoke(currentSection);

            if (IsFinalSection)
            {
                Debug.Log("[Tutorial] Tutorial complete.");
                TutorialCompleted?.Invoke();
            }
        }

        //Loads the next section, or leaves the tutorial after the last one.
        public void AdvanceToNextSection()
        {
            if (IsFinalSection)
            {
                pendingSection = null;
                if (!string.IsNullOrEmpty(sceneAfterTutorial))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(sceneAfterTutorial);
                }
                return;
            }

            //Each lesson has its own scene, so go to the next scene instead of reloading this one.
            if (!string.IsNullOrEmpty(nextTutorialScene))
            {
                pendingSection = null;
                Time.timeScale = 1f;
                SceneManager.LoadScene(nextTutorialScene);
                return;
            }

            GoToSection(currentSection + 1);
        }

        //Starts a tutorial scene from its own first lesson, such as going back to part 1 to play again.
        public void LoadTutorialScene(string sceneName)
        {
            pendingSection = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        //Starts the current section over from the beginning.
        public void RestartCurrentSection()
        {
            GoToSection(currentSection);
        }

        //Reloads the scene on the chosen section, which puts the player back on their default tile.
        public void GoToSection(TutorialSection section)
        {
            pendingSection = section;
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        //Fills in any scene piece that was not assigned in the Inspector.
        private void FindSceneReferences()
        {
            if (map == null) map = FindFirstObjectByType<IsometricMapTemplate>();
            if (mapEvents == null && map != null) mapEvents = map.GetComponent<MapEventController>();
            if (obstacleSpawner == null) obstacleSpawner = FindFirstObjectByType<ObstacleSpawner>();
            if (itemSpawner == null) itemSpawner = FindFirstObjectByType<ItemSpawner>();
            if (player == null) player = FindFirstObjectByType<PlayerCharacter>();
        }

        //Turns events, obstacles, floor items, and the exit on or off for the current section.
        private void ApplySectionRules()
        {
            //The player has not moved yet, so this is their default tile.
            Vector2Int start = player != null ? player.GridPosition : Vector2Int.zero;
            startCell = start;

            bool useEvents = currentSection == TutorialSection.EventTriggers;
            if (mapEvents != null)
            {
                mapEvents.enabled = useEvents;
                if (useEvents)
                {
                    if (!showAllEventTypes) mapEvents.OnlyPlaceEvents(MapEventType.Warp);
                    mapEvents.ForceEventTile(MapEventType.Warp, start + warpOffset);
                }
            }

            bool useObstacles = currentSection == TutorialSection.Obstacles;
            if (obstacleSpawner != null)
            {
                obstacleSpawner.enabled = useObstacles;
                if (useObstacles)
                {
                    obstacleSpawner.SetObstacleCount(1);
                    obstacleSpawner.SetInteractableChance(1f);
                    obstacleSpawner.ForceObstacleTile(start + obstacleOffset);
                    if (lessonLockerModel != null) obstacleSpawner.ForceObstacleModel(lessonLockerModel, lessonLockerFacing);
                    else if (lessonLockerPrefab != null) obstacleSpawner.ForceObstaclePrefab(lessonLockerPrefab);
                }
            }

            if (itemSpawner != null && disableFloorItems) itemSpawner.enabled = false;

            if (map != null)
            {
                bool isExitSection = currentSection == TutorialSection.Exit;
                map.SetHasExit(isExitSection || !exitOnlyInFinalSection);
                if (isExitSection) map.SetExitPosition(exitPosition);
            }
        }

        //Puts a Double Dice straight into the player's inventory for the Items section.
        private void GiveTutorialItem()
        {
            if (doubleDicePrefab == null || player == null || player.Inventory == null)
            {
                Debug.LogWarning("[Tutorial] Assign the Double Dice prefab and a player with an inventory for the Items section.");
                return;
            }

            DoubleDiceItem item = Instantiate(doubleDicePrefab, transform);
            item.PickUp(player.Inventory);
            if (player.Inventory.HasItem(item))
            {
                tutorialItem = item;
            }
            else
            {
                Destroy(item.gameObject);
            }
        }

        //Gives the player the key that unlocks the exit door.
        private void GiveTutorialKey()
        {
            if (keyItemPrefab == null || player == null || player.Inventory == null)
            {
                Debug.LogWarning("[Tutorial] Assign the key prefab and a player with an inventory to start the Exit section with a key.");
                return;
            }

            KeyItem key = Instantiate(keyItemPrefab, transform);
            key.PickUp(player.Inventory);
            if (!player.Inventory.HasKey()) Destroy(key.gameObject);
        }

        //Places a Double Dice on a tile near the player, so the lesson starts with picking it up.
        private void PlaceTutorialItemOnFloor()
        {
            if (doubleDicePrefab == null || map == null)
            {
                Debug.LogWarning("[Tutorial] Assign the Double Dice prefab and a map for the Items section.");
                return;
            }

            Vector2Int cell = startCell + itemOffset;
            if (!map.IsWalkable(cell)) cell = startCell + Vector2Int.right;
            DoubleDiceItem item = Instantiate(doubleDicePrefab, map.GridToWorld(cell), Quaternion.identity, transform);
            item.SetSpawnPosition(map, cell);
            tutorialItem = item;
        }

        //Picks the locker the spawner placed for this lesson and puts an item inside, since floor items are off in the tutorial.
        //Furniture also has storage, so only the spawner's own obstacles are used.
        private void SetUpTutorialObstacle()
        {
            if (obstacleSpawner == null || !obstacleSpawner.HasSpawnedObstacles) return;

            Vector2Int forcedCell = startCell + obstacleOffset;
            ObstacleStorage closest = null;
            int closestDistance = int.MaxValue;
            foreach (ObstacleStorage storage in obstacleSpawner.GetComponentsInChildren<ObstacleStorage>())
            {
                if (!storage.CanInteract) continue;
                Vector2Int offset = storage.GridPosition - forcedCell;
                int distance = Mathf.Abs(offset.x) + Mathf.Abs(offset.y);
                if (distance < closestDistance)
                {
                    closest = storage;
                    closestDistance = distance;
                }
            }

            if (closest == null)
            {
                Debug.LogWarning("[Tutorial] No obstacle was placed for the Obstacles section.");
                return;
            }

            Item contents = lockerHoldsKey && keyItemPrefab != null ? keyItemPrefab
                : doubleDicePrefab != null ? doubleDicePrefab : (Item)keyItemPrefab;
            if (contents == null)
            {
                Debug.LogWarning("[Tutorial] Assign the key or Double Dice prefab so the Obstacles section's locker has something to take.");
                return;
            }

            tutorialObstacle = closest;
            tutorialObstacle.SetStoredItem(contents);
            tutorialObstacleFilled = tutorialObstacle.HasItem;
        }

        //Takes the tutorial's Double Dice back out of the inventory if it was not used.
        private void RemoveTutorialItem()
        {
            if (tutorialItem == null) return;
            if (player != null && player.Inventory != null) player.Inventory.RemoveItem(tutorialItem);
            Destroy(tutorialItem.gameObject);
            tutorialItem = null;
        }

        //A move ends when the player had a roll last frame and the roll has now been used up.
        private bool FinishedMovingThisFrame()
        {
            bool finished = playerHadRolled && !player.HasRolled;
            playerHadRolled = player.HasRolled;
            return finished;
        }

        // ---------- Key Battle section ----------
        //Steps of the Key Battle lesson, for the tutorial UI.
        public enum KeyBattleStep { Approach, Ready, Rolling, Done }

        //True once the Obstacles section's locker was emptied, so the end card can point out its new look.
        public bool TutorialObstacleEmptied { get; private set; }
        public PlayerCharacter KeyBattleDummy => keyDummy;
        public KeyBattleStep KeyBattleState { get; private set; }
        public int PlayerBattleRoll { get; private set; }
        public int DummyBattleRoll { get; private set; }
        public bool PlayerWonBattle { get; private set; }
        //Rolls that tied and were rolled again, so the result card can mention them.
        public int BattleRerolls { get; private set; }

        private PlayerCharacter keyDummy;
        private InputAction keyBattleAction;

        //Places a second student holding the key a couple of tiles away. It never takes a turn.
        private void SetUpKeyBattle()
        {
            if (player == null || map == null) return;
            keyBattleAction = Escape4Now.Input.GameplayInputContext.Current != null
                ? Escape4Now.Input.GameplayInputContext.Current.KeyBattle : null;
            if (keyBattleAction == null && InputSystem.actions != null) keyBattleAction = InputSystem.actions.FindAction("Player/Key Battle", false);

            Vector2Int cell = FindDummyCell();
            keyDummy = Instantiate(player, player.transform.parent);
            //Mark it as a bot straight away, so it never reads the player's keys.
            keyDummy.SetBotControlled(true);
            keyDummy.name = dummyName;
            if (skinHandler != null) skinHandler.ApplyTo(keyDummy, dummySkinIndex);
            keyDummy.SetGridPosition(cell);

            if (keyItemPrefab != null && keyDummy.Inventory != null)
            {
                KeyItem key = Instantiate(keyItemPrefab, transform);
                key.PickUp(keyDummy.Inventory);
                if (!keyDummy.Inventory.HasKey()) Destroy(key.gameObject);
            }
            KeyBattleState = KeyBattleStep.Approach;
        }

        //The tile dummyOffset away, or the nearest open tile two steps from the player.
        private Vector2Int FindDummyCell()
        {
            Vector2Int preferred = startCell + dummyOffset;
            if (map.IsWalkable(preferred)) return preferred;
            Vector2Int[] tries = { new Vector2Int(2, 0), new Vector2Int(0, 2), new Vector2Int(-2, 0), new Vector2Int(0, -2),
                new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
            foreach (Vector2Int offset in tries)
                if (map.IsWalkable(startCell + offset)) return startCell + offset;
            return startCell + Vector2Int.right;
        }

        private void UpdateKeyBattle()
        {
            if (keyDummy == null) return;
            switch (KeyBattleState)
            {
                case KeyBattleStep.Approach:
                    //Landing on the dummy's tile stops the move there, the same moment a real battle can start.
                    if (player.GridPosition == keyDummy.GridPosition)
                    {
                        player.SetInMenu(true);
                        KeyBattleState = KeyBattleStep.Ready;
                    }
                    //Running out of moves first is fine: the player just rolls again.
                    break;
                case KeyBattleStep.Ready:
                    if (keyBattleAction != null && keyBattleAction.WasPressedThisFrame()) RunKeyBattle();
                    break;
                case KeyBattleStep.Rolling:
                    //The battle dice tumble above both players, then the lesson explains the result.
                    if (keyBattle == null || !keyBattle.IsBattleActive || !keyBattle.IsRollingDice) FinishKeyBattle();
                    break;
            }
        }

        //Uses the real Race key battle, so the same dice roll above both players as in a match.
        private RaceKeyBattle keyBattle;

        private void RunKeyBattle()
        {
            if (keyBattle == null)
            {
                keyBattle = gameObject.AddComponent<RaceKeyBattle>();
                var battleUI = FindFirstObjectByType<Escape4Now.UI.RaceBattleUI>(FindObjectsInactive.Include);
                if (battleUI != null) battleUI.UseBattle(keyBattle);
            }
            //The battle checks the challenger isn't in a menu, so release the stop from reaching the dummy first.
            player.SetInMenu(false);
            if (keyBattle.TryNetworkBattle(player, keyDummy))
            {
                PlayerBattleRoll = keyBattle.ChallengerRoll;
                DummyBattleRoll = keyBattle.OpponentRoll;
                PlayerWonBattle = PlayerBattleRoll > DummyBattleRoll;
                BattleRerolls = 0;
                KeyBattleState = KeyBattleStep.Rolling;
            }
            else player.SetInMenu(true);
        }

        private void FinishKeyBattle()
        {
            if (keyBattle != null && keyBattle.IsBattleActive) keyBattle.CloseBattle();
            KeyBattleState = KeyBattleStep.Done;
            Debug.Log($"[Tutorial] Key battle: player {PlayerBattleRoll}, dummy {DummyBattleRoll}.");
            CompleteCurrentSection();
        }

        //Ends the Event Triggers section once the player lands on the Warp tile, or on any event tile when all types are shown.
        private void OnEventTriggered(PlayerCharacter triggeringPlayer, MapEventType type)
        {
            if (currentSection == TutorialSection.EventTriggers && (type == MapEventType.Warp || showAllEventTypes) && triggeringPlayer == player)
            {
                CompleteCurrentSection();
            }
        }
    }
}
