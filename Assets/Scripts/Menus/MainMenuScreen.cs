using Escape4Now.Accounts;
using Escape4Now.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using static Escape4Now.Menus.ArcadeMenuKit;

namespace Escape4Now.Menus
{
    //The main menu keeps online rooms separate from the existing local game modes.
    //Use the mouse, or Up/Down to pick a section, Left/Right to pick a game mode, Enter to start and Esc to go back.
    public sealed class MainMenuScreen : MonoBehaviour
    {
        // Game Mode comes first with Online under it. Tutorials start from the TUTORIAL button beside START.
        private enum Section { GameMode, Online, Settings, Leaderboard, Account, Quit }
        // Sidebar icon for each section, in Section order.
        private static readonly int[] SectionIcons = { 0, 6, 2, 3, 4, 5 };
        private const int SectionCount = (int)Section.Quit + 1;

        [Header("Scenes")]
        [SerializeField] private string startScreenScene = "StartScreen";
        [Tooltip("Race tutorial.")]
        [SerializeField] private string tutorialScene = "Tutorial";
        [Tooltip("Survival tutorial as a survivor.")]
        [SerializeField] private string survivorTutorialScene = "Survival_Tutorial";
        [Tooltip("Survival tutorial as the Monster.")]
        [SerializeField] private string monsterTutorialScene = "Monster_Tutorial";
        [SerializeField] private string hillTutorialScene = "King_of_the_Hill_Tutorial";
        [SerializeField] private string potatoTutorialScene = "Hot_Potato_Tutorial";
        [SerializeField] private string onlineRaceScene = "OnlineRace";
        [SerializeField] private string onlineSurvivalScene = "OnlineSurvival";
        [SerializeField] private string onlineFreeForAllScene = "OnlineFreeForAll";
        [SerializeField] private string onlineHotPotatoScene = "OnlineHotPotato";
        [Tooltip("Scenes in order: Race, Survival, King of the Hill, Hot Potato.")]
        [SerializeField] private string[] modeScenes = { "Race_Gamemode", "SurvivalMode", "FreeForAll", "HotPotato" };

        [Header("Colors")]
        [SerializeField] private Color background = new Color(0.663f, 0.863f, 1f);
        [SerializeField] private Color tapeStripe = new Color(0.831f, 0.941f, 1f);
        [SerializeField] private Color accent = new Color(0.212f, 0.945f, 0.804f);
        [SerializeField] private Color headingColor = new Color(0.561f, 0.816f, 1f);

        [Header("Menu Navigation — Input System")]
        [SerializeField] private InputActionReference navigate;
        [SerializeField] private InputActionReference submit;
        [SerializeField] private InputActionReference cancel;
        [SerializeField, Range(.1f, .9f)] private float navigationThreshold = .5f;
        [Header("Sidebar Layout")]
        [SerializeField, Min(60f)] private float menuRowHeight = 66f;
        [SerializeField, Min(4f)] private float menuRowGap = 12f;
        [SerializeField] private string[] MenuTitles = { "GAME MODE", "ONLINE MODE", "SETTINGS", "LEADERBOARD", "ACCOUNT", "QUIT" };
        [SerializeField] private string[] MenuSubtitles = { "Pick how you want to play", "Play together over the internet", "Sound, screen, controls", "Wins and fastest times", "Match history and log out", "Close the game" };
        [Header("Online Mode Copy")]
        [SerializeField] private string onlineHeading = "ONLINE MODE";
        [Header("Game Mode Cards (same order as Scenes)")]
        [SerializeField] private string[] ModeNames = { "RACE", "SURVIVAL", "KING OF THE HILL", "HOT POTATO" };
        [SerializeField] private string[] ModePlayers = { "2–4 PLAYERS", "2–4 PLAYERS", "2–4 PLAYERS", "2–4 PLAYERS" };
        [SerializeField,TextArea] private string[] ModeText =
        {
            "One key is hidden in a locker. Find it, battle other players for it on the same tile, and carry it out.",
            "Something is loose in the school. Stay alive together until the clock runs out.",
            "Fight for control of a moving hill in the gym.",
            "Chase, tag and pass the potato before it explodes."
        };
        [SerializeField] private string[] ModeWin = { "Carry the key through the EXIT first", "Survive until time is up or complete the tasks to escape", "Reach the hill score target first", "Be the last player standing" };
        private static readonly Color AvatarColor = new Color(1f, 0.835f, 0f);

        private const string MusicKey = "E4N_Music";
        internal const string SfxKey = "E4N_Sfx";
        internal const int DefaultSfx = 6;

        private readonly LeaderboardPanel leaderboard = new LeaderboardPanel();
        private readonly MatchHistoryPanel history = new MatchHistoryPanel();
        private Section section = Section.GameMode;
        private int mode;
        private int onlineMode;

        private int infoMode = -1;

        private int music = 5;
        private int sfx = DefaultSfx;
        // True while a keyboard or controller is changing the Settings page. settingsRow is the row it is on:
        // 0 Music, 1 Sound effects, 2 Screen.
        private bool editingSettings;
        private int settingsRow;
        private const int SettingsRows = 3;
        private string toast = "";
        private float toastUntil;
        private GUIStyle h2, menuTitle, menuSub, body, small, smallBold, button, tagStyle, logoShade, logoNow, idStyle, passTitle, stamp, keyName;
        private InputAction navigateAction, submitAction, cancelAction;
        private Vector2 previousNavigation;

        private void OnEnable()
        {
            // Own copies so leaving this menu cannot disable another screen's UI actions.
            navigateAction = navigate != null && navigate.action != null ? navigate.action.Clone() : null;
            submitAction = submit != null && submit.action != null ? submit.action.Clone() : null;
            cancelAction = cancel != null && cancel.action != null ? cancel.action.Clone() : null;
            navigateAction?.Enable();
            submitAction?.Enable();
            cancelAction?.Enable();
            previousNavigation = Vector2.zero;
        }

        // Release menu callbacks and input actions when this screen stops being active.
        private void OnDisable()
        {
            navigateAction?.Dispose();
            submitAction?.Dispose();
            cancelAction?.Dispose();
            navigateAction = submitAction = cancelAction = null;
        }

        private void Start()
        {
            music = PlayerPrefs.GetInt(MusicKey, music);
            sfx = PlayerPrefs.GetInt(SfxKey, sfx);
            GameVolume.ApplySoundEffects(sfx);
            MainScreenAudio.Prepare();
        }

        private void Update()
        {
            Vector2 navigation = navigateAction != null ? navigateAction.ReadValue<Vector2>() : Vector2.zero;
            Vector2 previous = previousNavigation;
            previousNavigation = navigation;
            if (tutorialChoice)
            {
                // The Survival tutorial choice: left / right picks a side, Submit starts it, Cancel goes back.
                if (cancelAction?.WasPressedThisFrame() == true) tutorialChoice = false;
                else if (Mathf.Abs(navigation.x) > navigationThreshold && Mathf.Abs(previous.x) <= navigationThreshold) tutorialChoiceIndex = 1 - tutorialChoiceIndex;
                else if (submitAction?.WasPressedThisFrame() == true) StartSurvivalTutorial(tutorialChoiceIndex);
                return;
            }
            if (editingSettings)
            {
                UpdateSettingsInput(navigation, previous);
                return;
            }
            if (section == Section.GameMode && infoMode < 0 && TutorialKeyPressed())
            {
                StartTutorial();
                return;
            }
            if (cancelAction?.WasPressedThisFrame() == true)
            {
                if (infoMode >= 0) infoMode = -1;
                else Back();
                return;
            }
            // One step per key/stick press, using the actual number of menu sections.
            if (navigation.y > navigationThreshold && previous.y <= navigationThreshold)
                SetSection((Section)(((int)section + SectionCount - 1) % SectionCount));
            if (navigation.y < -navigationThreshold && previous.y >= -navigationThreshold)
                SetSection((Section)(((int)section + 1) % SectionCount));
            if (section == Section.GameMode) NavigateMode(ref mode, navigation.x, previous.x);
            if (section == Section.Online) NavigateMode(ref onlineMode, navigation.x, previous.x);
            if (submitAction?.WasPressedThisFrame() == true)
            {
                if (infoMode >= 0) infoMode = -1;
                else Activate();
            }
        }

        private void SetSection(Section next)
        {
            if (section != next) tutorialChoice = false;
            if (section != next) editingSettings = false;
            if (section != next) infoMode = -1;
            section = next;
        }

        // Move the selection through the available modes without starting a match.
        private void NavigateMode(ref int selection, float current, float previous)
        {
            int count = ModeNames.Length;
            if (current < -navigationThreshold && previous >= -navigationThreshold) selection = (selection + count - 1) % count;
            if (current > navigationThreshold && previous <= navigationThreshold) selection = (selection + 1) % count;
        }

        //The big button of the open section.
        private void Activate()
        {
            switch (section)
            {
                case Section.Online: StartOnlineMode(); break;
                case Section.GameMode: StartMode(); break;
                case Section.Settings: editingSettings = true; settingsRow = 0; break;
                case Section.Quit: QuitGame(); break;
            }
        }

        private void Back()
        {
            if (!TryLoadScene(startScreenScene)) ShowToast("Add the " + startScreenScene + " scene to Build Settings.");
        }

        private void StartMode()
        {
            string scene = modeScenes != null && mode < modeScenes.Length ? modeScenes[mode] : "";
            if (string.IsNullOrEmpty(scene)) ShowToast(ModeNames[mode] + " is coming soon.");
            else if (OpenScene(scene, ModeNames[mode])) MainScreenAudio.PlayModeSelect(mode);
        }

        //Returns false when the scene could not be opened.
        private bool OpenScene(string scene, string what)
        {
            if (TryLoadScene(scene)) return true;
            ShowToast(what + " isn't built yet (add \"" + scene + "\" to Build Settings).");
            return false;
        }

        // Public so the secret code can show its message here too.
        public void ShowToast(string text)
        {
            toast = text;
            toastUntil = Time.unscaledTime + 3.5f;
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CreateStyles()
        {
            if (h2 != null) return;
            h2 = Text(Bungee, 36);
            menuTitle = Text(Bungee, 22);
            menuSub = Text(MonoFont, 12);
            body = Text(MonoFont, 17, TextAnchor.UpperLeft, true);
            small = Text(MonoFont, 13, TextAnchor.UpperLeft, true);
            smallBold = Text(MonoBoldFont, 13);
            button = Text(Bungee, 26, TextAnchor.MiddleCenter);
            tagStyle = Text(MonoBoldFont, 11, TextAnchor.MiddleCenter);
            logoShade = Text(BungeeShade, 40);
            logoNow = Text(Bungee, 32);
            idStyle = Text(Bungee, 13, TextAnchor.MiddleCenter);
            passTitle = Text(Bungee, 20);
            stamp = Text(Bungee, 26, TextAnchor.MiddleCenter);
            keyName = Text(MonoBoldFont, 13, TextAnchor.MiddleCenter);
        }

        private void OnGUI()
        {
            CreateStyles();
            Matrix4x4 baseMatrix = BeginScaled();
            float t = Time.unscaledTime;
            float ox = OffsetX;

            //Light blue backdrop with a faint grid and the striped tape along the top.
            Fill(new Rect(0f, 0f, Width, DesignHeight), background);
            Color gridLine = WithAlpha(Navy, 0.12f);
            for (float x = 0f; x < Width; x += 40f) Fill(new Rect(x, 0f, 1f, DesignHeight), gridLine);
            for (float y = 0f; y < DesignHeight; y += 40f) Fill(new Rect(0f, y, Width, 1f), gridLine);
            Stripes(new Rect(0f, 0f, Width, 18f), tapeStripe, Navy, t * 36f, 22f);

            DrawHeader(ox);
            DrawMenu(ox, t);

            Rect panel = new Rect(ox + 496f, 118f, 728f, 554f);
            Block(panel, Panel, Color.white, 4f, accent, 10f);
            Rect inner = new Rect(panel.x + 32f, panel.y + 26f, panel.width - 64f, panel.height - 52f);
            switch (section)
            {
                case Section.Online: DrawModeSelection(inner, true); break;
                case Section.GameMode: DrawModeSelection(inner, false); break;
                case Section.Settings: DrawSettings(inner); break;
                case Section.Leaderboard: leaderboard.Draw(inner, h2, headingColor, accent); break;
                case Section.Account: DrawAccount(inner); break;
                case Section.Quit: DrawQuit(inner); break;
            }

            if (t < toastUntil && toast.Length > 0)
            {
                Rect box = new Rect(panel.x + 64f, 680f, panel.width - 128f, 32f);
                Block(box, Ink, accent, 3f, Color.clear, 0f);
                Label(box, toast, Text(MonoBoldFont, 13, TextAnchor.MiddleCenter), Color.white);
            }
            GUI.matrix = baseMatrix;
        }

        private void DrawHeader(float ox)
        {
            float x = ox + 56f;
            float w = logoShade.CalcSize(new GUIContent("ESCAPE")).x;
            Label(new Rect(x, 36f, w + 8f, 56f), "ESCAPE", logoShade, Color.white, Navy, 2f, ShadowBlue, 4f);
            Die(new Rect(x + w + 14f, 45f, 38f, 38f), 4, Color.white, Ink, Red, 3f);
            Label(new Rect(x + w + 64f, 36f, 120f, 56f), "NOW", logoNow, Navy);

            //Back button and the signed-in box, which opens the account section.
            GUIStyle esc = Text(MonoFont, 14, TextAnchor.MiddleCenter);
            Rect back = new Rect(ox + 1224f - 196f, 40f, 196f, 48f);
            Block(back, Ink, Hex("#44444f"), 2f, Color.clear, 0f);
            Label(back, "ESC · START SCREEN", esc, Hex("#bdbdbd"));
            if (Hit(back)) Back();

            Rect me = new Rect(back.x - 14f - 236f, 40f, 236f, 48f);
            Block(me, Ink, Line, 2f, Color.clear, 0f);
            DrawAvatar(new Rect(me.x + 10f, me.y + 7f, 34f, 34f), Text(Bungee, 15, TextAnchor.MiddleCenter), 2f);
            Label(new Rect(me.x + 54f, me.y + 6f, 170f, 14f), AccountService.IsSignedIn ? "SIGNED IN AS" : "PLAYING AS", menuSub, Muted);
            Label(new Rect(me.x + 54f, me.y + 20f, 176f, 22f), DisplayName, Text(Bungee, 16), Color.white);
            if (Hit(me)) section = Section.Account;
        }

        private void DrawMenu(float ox, float t)
        {
            for (int i = 0; i < SectionCount; i++)
            {
                bool on = (int)section == i;
                Rect r = new Rect(ox + 56f + (on ? 8f : 0f), 118f + i * (menuRowHeight + menuRowGap), 400f, menuRowHeight);
                if (on) Block(r, accent, Ink, 4f, Red, 6f);
                else Block(r, Ink, Hover(r) ? Hex("#55556a") : Hex("#2e2e38"), 4f, Color.clear, 0f);
                Color text = on ? Ink : Color.white;
                DrawIcon(SectionIcons[i], new Rect(r.x + 20f, r.y + 18f, 30f, 30f), text);
                Label(new Rect(r.x + 64f, r.y + 12f, 300f, 28f), MenuTitles[i], menuTitle, text);
                Label(new Rect(r.x + 64f, r.y + 42f, 300f, 16f), MenuSubtitles[i], menuSub, WithAlpha(text, 0.75f));
                if (on) TriangleRight(new Rect(r.xMax - 40f + Mathf.Sin(t * 7f) * 3f, r.center.y - 9f, 16f, 18f), Ink);
                if (Hit(r)) SetSection((Section)i);
            }
        }

        // Open the selected online scene, checking account access before leaving the menu.
        private void StartOnlineMode()
        {
            if (!AccountService.IsSignedIn)
            {
                AccountService.LoginRequested = true;
                Back();
                return;
            }
            string destination = onlineMode switch
            {
                0 => onlineRaceScene,
                1 => onlineSurvivalScene,
                2 => onlineFreeForAllScene,
                _ => onlineHotPotatoScene
            };
            if (OpenScene(destination, "Online Mode")) MainScreenAudio.PlayModeSelect(onlineMode);
        }

        private void DrawModeSelection(Rect inner, bool online)
        {
            if (infoMode >= 0)
            {
                DrawModeInfo(inner);
                return;
            }
            if (!online && tutorialChoice)
            {
                DrawTutorialChoice(inner);
                return;
            }

            ref int selected = ref (online ? ref onlineMode : ref mode);
            Label(new Rect(inner.x, inner.y, 480f, 44f), online ? onlineHeading : "CHOOSE GAME MODE", h2, headingColor);
            Label(new Rect(inner.xMax - 200f, inner.y + 10f, 200f, 24f), ModeNames[selected] + " SELECTED", Text(MonoFont, 13, TextAnchor.MiddleRight), Muted);

            int count = ModeNames.Length;
            float cw = (inner.width - 14f) / 2;
            for (int i = 0; i < count; i++)
            {
                bool on = selected == i;
                Rect c = new Rect(inner.x + (i % 2) * (cw + 14f), inner.y + 62f + (i / 2) * 172f, cw, 158f);
                if (on) Block(c, accent, Ink, 4f, Red, 6f);
                else Block(c, Ink, Hover(c) ? Hex("#55556a") : Hex("#2e2e38"), 4f, Color.clear, 0f);
                Color text = on ? Ink : Color.white;

                Rect iconBox = new Rect(c.x + 14f, c.y + 12f, 32f, 32f);
                if (on) Fill(iconBox, Ink);
                else Block(iconBox, Hex("#1e1e26"), Line, 2f, Color.clear, 0f);
                DrawModeIcon(i == 0 ? 0 : 1, new Rect(iconBox.x + 4f, iconBox.y + 4f, 24f, 24f), accent);

                Vector2 tagSize = tagStyle.CalcSize(new GUIContent(ModePlayers[i]));
                Rect tagRect = new Rect(c.xMax - 18f - tagSize.x - 12f, c.y + 18f, tagSize.x + 12f, 20f);
                if (on) Fill(tagRect, Ink);
                else Outline(tagRect, 2f, Hex("#44444f"));
                Label(tagRect, ModePlayers[i], tagStyle, on ? accent : Hex("#bdbdbd"));

                Label(new Rect(c.x + 55f, c.y + 14f, cw - 175f, 30f), ModeNames[i], Text(MonoFont, i == 2 ? 14 : 18, TextAnchor.MiddleLeft, true), text);
                Label(new Rect(c.x + 18f, c.y + 54f, cw - 36f, 55f), ModeText[i], small, text);
                Fill(new Rect(c.x + 18f, c.yMax - 42f, cw - 36f, 2f), on ? WithAlpha(Ink, 0.35f) : Hex("#2e2e38"));
                Label(new Rect(c.x + 18f, c.yMax - 34f, cw - 36f, 30f), "WIN: " + ModeWin[i], Text(MonoFont, 11, TextAnchor.UpperLeft, true), text);
        
                if (Hit(c)) selected = i;
            }

        
            string buttonLabel = online && !AccountService.IsSignedIn
                ? "LOG IN TO PLAY" : (online ? "PLAY " : "START ") + ModeNames[selected];
            // Offline: START, then TUTORIAL, then the i button. A long mode name shortens START to fit the row.
            const string tutorialLabel = "TUTORIAL";
            float tutorialWidth = online ? 0f : Text(Bungee, 20, TextAnchor.MiddleCenter).CalcSize(new GUIContent(tutorialLabel)).x + 72f;
            float room = inner.width - 64f - 18f - (online ? 0f : tutorialWidth + 18f);
            if (button.CalcSize(new GUIContent(buttonLabel)).x + 72f > room) buttonLabel = online ? "PLAY" : "START";
            float width = BigButton(new Rect(inner.x, inner.yMax - 64f, 0f, 64f), buttonLabel, true, out bool startClicked);
            if (startClicked)
            {
                if (online) StartOnlineMode();
                else StartMode();
            }
            if (!online)
            {
                Rect tutorial = new Rect(inner.x + width + 18f, inner.yMax - 64f, tutorialWidth, 64f);
                BigButton(tutorial, tutorialLabel, false, out bool tutorialClicked);
                // Small key tag in the corner: T on keyboard, Y / Triangle on a controller.
                string key = TutorialKeyLabel();
                Vector2 keySize = tagStyle.CalcSize(new GUIContent(key));
                Rect keyTag = new Rect(tutorial.xMax - keySize.x - 16f, tutorial.y - 10f, keySize.x + 12f, 18f);
                Block(keyTag, accent, Ink, 2f, Color.clear, 0f);
                Label(keyTag, key, tagStyle, Ink);
                if (tutorialClicked) StartTutorial();
                width += tutorialWidth + 18f;
            }
            Rect info = new Rect(inner.x + width + 18f, inner.yMax - 64f, 64f, 64f);
            Rect infoDrawn = info;
            if (Hover(info)) { infoDrawn.x -= 3f; infoDrawn.y -= 3f; }
            Block(infoDrawn, Ink, Color.white, 4f, Red, 6f);
            Label(infoDrawn, "i", Text(Bungee, 30, TextAnchor.MiddleCenter), Color.white);
            if (Hit(info)) infoMode = selected;
        }
        
          
           private static readonly string[] ModeDetails =
   {
       "GOAL\nBe the first player to carry the key through the EXIT.\n\nHOW IT WORKS\nOne key is hidden in a locker somewhere in the school. Find it, then carry it to the EXIT. If you are on the same tile as another player, you can battle them for the key.\n\nPLAYERS\nUp to 4 players.",
       "GOAL\nSurvive until time runs out, or complete the task to escape.\n\nHOW IT WORKS\nSomething is loose in the school. Work together as a team and solve puzzles to unlock the exits. Each survivor escapes on their own, so don't get caught.\n\nTHE MONSTER\nOne player can be the Monster. If nobody takes that role, the computer plays it.\n\nPLAYERS\nUp to 4 players.",
       "GOAL\nReach the score target first.\n\nHOW IT WORKS\nControl the moving hill to earn points. Collect items and return to the fight after getting knocked out.\n\nPLAYERS\nUp to 4 players.",
       "GOAL\nBe the last player standing.\n\nHOW IT WORKS\nOne player starts with the potato. Chase, tag and pass it to someone else before it explodes. Whoever is holding it when it explodes is out.\n\nPLAYERS\nUp to 4 players."
   };

   private void DrawModeInfo(Rect inner)
   {
       Label(new Rect(inner.x, inner.y, 480f, 44f), ModeNames[infoMode], h2, headingColor);
       Label(new Rect(inner.xMax - 200f, inner.y + 10f, 200f, 24f), "HOW TO PLAY", Text(MonoFont, 13, TextAnchor.MiddleRight), Muted);
       Label(new Rect(inner.x, inner.y + 64f, inner.width, 330f), ModeDetails[infoMode], body, Soft);
       if (BigButton(new Rect(inner.x, inner.yMax - 64f, 0f, 64f), "BACK", true)) infoMode = -1;
   }


        // ---- Tutorials ----
        // The TUTORIAL button beside START opens the selected mode's tutorial. Survival asks first:
        // learn as a survivor or as the Monster.
        private bool tutorialChoice;
        private int tutorialChoiceIndex;
        private static readonly string[] SurvivalTutorialNames = { "SURVIVOR", "MONSTER" };
        private static readonly string[] SurvivalTutorialText =
        {
            "Move, solve a task and reach the exit before the Monster catches you.",
            "Move up to four spaces, use Charge, Roar and Stomp, and catch a survivor before they escape."
        };

        private void StartTutorial()
        {
            if (mode == 1)
            {
                tutorialChoice = true;
                tutorialChoiceIndex = 0;
                return;
            }
            string scene = mode switch { 0 => tutorialScene, 2 => hillTutorialScene, _ => potatoTutorialScene };
            OpenScene(scene, ModeNames[mode] + " tutorial");
        }

        private void StartSurvivalTutorial(int choice)
        {
            tutorialChoice = false;
            OpenScene(choice == 0 ? survivorTutorialScene : monsterTutorialScene, "The " + SurvivalTutorialNames[choice].ToLowerInvariant() + " tutorial");
        }

        // The key or button that opens a tutorial without the mouse: T, or Y / Triangle on a controller.
        private static string TutorialKeyLabel()
        {
            Gamepad pad = Gamepad.current;
            return pad != null ? Escape4Now.Input.ControllerGlyphs.ControlName(Escape4Now.Input.ControllerGlyphs.FamilyOf(pad), "buttonNorth") : "T";
        }

        private static bool TutorialKeyPressed()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.tKey.wasPressedThisFrame) return true;
            foreach (Gamepad pad in Gamepad.all)
                if (pad.buttonNorth.wasPressedThisFrame) return true;
            return false;
        }

        private void DrawTutorialChoice(Rect inner)
        {
            Label(new Rect(inner.x, inner.y, 560f, 44f), "SURVIVAL TUTORIAL", h2, headingColor);
            Label(new Rect(inner.x, inner.y + 52f, inner.width, 24f), "Which side do you want to learn?", body, Soft);
            float cw = (inner.width - 14f) / 2;
            for (int i = 0; i < 2; i++)
            {
                bool on = tutorialChoiceIndex == i;
                Rect c = new Rect(inner.x + i * (cw + 14f), inner.y + 100f, cw, 260f);
                if (on) Block(c, accent, Ink, 4f, Red, 6f);
                else Block(c, Ink, Hover(c) ? Hex("#55556a") : Hex("#2e2e38"), 4f, Color.clear, 0f);
                Color text = on ? Ink : Color.white;
                Label(new Rect(c.x + 20f, c.y + 20f, cw - 40f, 40f), SurvivalTutorialNames[i], Text(Bungee, 28), text);
                Label(new Rect(c.x + 20f, c.y + 76f, cw - 40f, 150f), SurvivalTutorialText[i], body, text);
                if (Hover(c)) tutorialChoiceIndex = i;
                if (Hit(c)) { StartSurvivalTutorial(i); return; }
            }
            float width = BigButton(new Rect(inner.x, inner.yMax - 64f, 0f, 64f), "START " + SurvivalTutorialNames[tutorialChoiceIndex], true, out bool go);
            if (go) { StartSurvivalTutorial(tutorialChoiceIndex); return; }
            if (BigButton(new Rect(inner.x + width + 18f, inner.yMax - 64f, 0f, 64f), "BACK", false)) tutorialChoice = false;
        }

        private void DrawSettings(Rect inner)
        {
            Label(new Rect(inner.x, inner.y, 480f, 44f), "SETTINGS", h2, headingColor);
            DrawSlider(new Rect(inner.x, inner.y + 70f, inner.width, 44f), "Music", ref music, MusicKey);
            DrawSlider(new Rect(inner.x, inner.y + 128f, inner.width, 44f), "Sound effects", ref sfx, SfxKey);
            GameVolume.ApplySoundEffects(sfx);
            DrawScreenToggle(new Rect(inner.x, inner.y + 186f, inner.width, 44f));
            // Outline the row a keyboard or controller is changing, and say how to start or stop.
            if (editingSettings) Outline(new Rect(inner.x - 10f, inner.y + 64f + settingsRow * 58f, inner.width + 20f, 56f), 3f, accent);
            string hint = editingSettings
                ? "Up / down picks a setting, left / right changes it. " + CancelLabel() + " when you're done."
                : "Press " + SubmitLabel() + " to change these with a keyboard or controller.";
            Label(new Rect(inner.x, inner.y + 252f, inner.width, 30f), hint, small, Muted);

            
        }

        private void DrawSlider(Rect row, string label, ref int value, string key)
        {
            Label(new Rect(row.x, row.y, 150f, row.height), label, Text(MonoFont, 16), Color.white);
            Rect minus = new Rect(row.x + 164f, row.y, 44f, 44f);
            Rect plus = new Rect(minus.xMax + 14f + 8f * 25f, row.y, 44f, 44f);
            Block(minus, Ink, Hex("#44444f"), 2f, Color.clear, 0f);
            Block(plus, Ink, Hex("#44444f"), 2f, Color.clear, 0f);
            Label(minus, "-", Text(Bungee, 22, TextAnchor.MiddleCenter), Color.white);
            Label(plus, "+", Text(Bungee, 22, TextAnchor.MiddleCenter), Color.white);
            for (int n = 1; n <= 8; n++)
            {
                float h = 10f + n * 3f;
                Fill(new Rect(minus.xMax + 14f + (n - 1) * 25f, row.yMax - 6f - h, 20f, h), n <= value ? accent : Hex("#2a2a33"));
            }
            Label(new Rect(plus.xMax + 14f, row.y, 80f, row.height), value + " / 8", Text(MonoFont, 14), Muted);
            int old = value;
            if (Hit(minus)) value = Mathf.Max(0, value - 1);
            if (Hit(plus)) value = Mathf.Min(8, value + 1);
            if (value != old)
            {
                PlayerPrefs.SetInt(key, value);
                PlayerPrefs.Save();
            }
        }

        // Keyboard and controller control of the Settings page. Cancel goes back to the menu on the left.
        private void UpdateSettingsInput(Vector2 navigation, Vector2 previous)
        {
            if (cancelAction?.WasPressedThisFrame() == true) { editingSettings = false; return; }
            if (navigation.y > navigationThreshold && previous.y <= navigationThreshold) settingsRow = (settingsRow + SettingsRows - 1) % SettingsRows;
            if (navigation.y < -navigationThreshold && previous.y >= -navigationThreshold) settingsRow = (settingsRow + 1) % SettingsRows;
            int step = 0;
            if (navigation.x > navigationThreshold && previous.x <= navigationThreshold) step = 1;
            if (navigation.x < -navigationThreshold && previous.x >= -navigationThreshold) step = -1;
            bool submit = submitAction?.WasPressedThisFrame() == true;
            switch (settingsRow)
            {
                case 0: ChangeSetting(ref music, step, MusicKey); break;
                case 1: ChangeSetting(ref sfx, step, SfxKey); GameVolume.ApplySoundEffects(sfx); break;
                case 2: if (step != 0 || submit) ToggleFullscreen(); break;
            }
        }

        // Moves a volume slider one step and saves it, the same as clicking its - or + button.
        private static void ChangeSetting(ref int value, int step, string key)
        {
            int next = Mathf.Clamp(value + step, 0, GameVolume.Steps);
            if (next == value) return;
            value = next;
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }

        // The Screen row: shows fullscreen or windowed, and switches when clicked.
        private void DrawScreenToggle(Rect row)
        {
            Label(new Rect(row.x, row.y, 150f, row.height), "Screen", Text(MonoFont, 16), Color.white);
            Rect choice = new Rect(row.x + 164f, row.y, 44f + 14f + 8f * 25f + 44f, 44f);
            Block(choice, Ink, Hex("#44444f"), 2f, Color.clear, 0f);
            Label(choice, Screen.fullScreenMode == FullScreenMode.Windowed ? "WINDOWED" : "FULLSCREEN", Text(Bungee, 18, TextAnchor.MiddleCenter), Color.white);
            if (Hit(choice)) ToggleFullscreen();
        }

        // Switches between fullscreen and a 1280x720 window. Unity remembers the choice for the next launch.
        private static void ToggleFullscreen()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(Mathf.Min(1280, Display.main.systemWidth), Mathf.Min(720, Display.main.systemHeight), FullScreenMode.Windowed);
        }

        // Button names for the Settings hint: the keyboard keys, or the controller's A / Cross and B / Circle.
        private static string SubmitLabel() => PadButtonLabel("buttonSouth", "ENTER");
        private static string CancelLabel() => PadButtonLabel("buttonEast", "ESC");
        // The connected controller's name for that button, or the keyboard key when no controller is connected.
        private static string PadButtonLabel(string control, string key)
        {
            Gamepad pad = Gamepad.current;
            return pad != null ? Escape4Now.Input.ControllerGlyphs.ControlName(Escape4Now.Input.ControllerGlyphs.FamilyOf(pad), control) : key;
        }

        private void DrawAccount(Rect inner)
        {
            Label(new Rect(inner.x, inner.y, 480f, 44f), "ACCOUNT", h2, headingColor);
            history.Draw(new Rect(inner.x, inner.y + 50f, inner.width, inner.height - 50f), accent);

            string text = AccountService.IsSignedIn ? "LOG OUT" : "LOG IN";
            float width = Text(Bungee, 20, TextAnchor.MiddleCenter).CalcSize(new GUIContent(text)).x + 72f;
            if (BigButton(new Rect(inner.xMax - width, inner.yMax - 64f, width, 64f), text, false)) LogOut();
        }

        private void DrawQuit(Rect inner)
        {
            Label(new Rect(inner.x, inner.y, 480f, 44f), "QUIT?", h2, headingColor);
            Label(new Rect(inner.x, inner.y + 56f, 560f, 40f), "Leaving already? The doors are still locked.", body, Soft);
            float bw = BigButton(new Rect(inner.x, inner.yMax - 64f, 0f, 64f), "QUIT GAME", false, out bool quit);
            if (quit) QuitGame();
            if (BigButton(new Rect(inner.x + bw + 18f, inner.yMax - 64f, 0f, 64f), "KEEP PLAYING", true)) section = Section.GameMode;
        }

        //A big arcade button sized to its text. Width 0 means "fit the text".
        private bool BigButton(Rect r, string text, bool primary)
        {
            BigButton(r, text, primary, out bool clicked);
            return clicked;
        }

        private float BigButton(Rect r, string text, bool primary, out bool clicked)
        {
            GUIStyle style = primary ? button : Text(Bungee, 20, TextAnchor.MiddleCenter);
            if (r.width <= 0f) r.width = style.CalcSize(new GUIContent(text)).x + 72f;
            Rect drawn = r;
            if (Hover(r)) { drawn.x -= 3f; drawn.y -= 3f; }
            if (primary) Block(drawn, accent, Ink, 4f, Red, 6f);
            else Block(drawn, Ink, Color.white, 4f, Red, 6f);
            Label(drawn, text, style, primary ? Ink : Color.white);
            clicked = Hit(r);
            return r.width;
        }

        private bool Chip(Rect r, string text, bool on)
        {
            Block(r, on ? accent : Ink, on ? accent : Hex("#44444f"), 3f, Color.clear, 0f);
            Label(r, text, Text(Bungee, 15, TextAnchor.MiddleCenter), on ? Ink : Color.white);
            return Hit(r);
        }

        //The player's badge in the header: a color with their first letter.
        private void DrawAvatar(Rect r, GUIStyle letter, float border)
        {
            Fill(r, Color.white);
            Rect inside = new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f);
            Fill(inside, AvatarColor);
            string initial = DisplayName.Length > 0 ? DisplayName.Substring(0, 1) : "?";
            Label(inside, initial, letter, Ink);
        }

        private static string DisplayName => AccountService.DisplayName;

        //Returns to the start screen, which opens the login panel.
        private void LogOut()
        {
            AccountService.LogOut();
            Back();
        }

        //Simple shape icons; the online entry uses a small connected-computers symbol.
        private static void DrawIcon(int kind, Rect r, Color c)
        {
            float u = r.width / 30f;
            switch (kind)
            {
                case 6:
                    Outline(new Rect(r.x + 1f * u, r.y + 2f * u, 15f * u, 11f * u), 2f * u, c);
                    Outline(new Rect(r.x + 15f * u, r.y + 18f * u, 14f * u, 10f * u), 2f * u, c);
                    Fill(new Rect(r.x + 7f * u, r.y + 13f * u, 2f * u, 10f * u), c);
                    Fill(new Rect(r.x + 7f * u, r.y + 22f * u, 8f * u, 2f * u), c);
                    break;
                case 0:
                    TriangleRight(new Rect(r.x + 6f * u, r.y + 3f * u, 20f * u, 24f * u), c);
                    break;
                case 1:
                    Matrix4x4 m = BeginRotate(45f, new Vector2(r.center.x, r.y + 10f * u));
                    Fill(new Rect(r.center.x - 8f * u, r.y + 2f * u, 16f * u, 16f * u), c);
                    EndRotate(m);
                    Fill(new Rect(r.x + 8f * u, r.y + 14f * u, 14f * u, 7f * u), c);
                    Fill(new Rect(r.x + 25f * u, r.y + 9f * u, 2f * u, 10f * u), c);
                    break;
                case 2:
                    for (int i = 0; i < 3; i++)
                    {
                        float y = r.y + (6f + i * 9f) * u;
                        Fill(new Rect(r.x + 3f * u, y - 1.2f * u, 24f * u, 2.4f * u), c);
                        float kx = r.x + (i == 1 ? 9f : i == 0 ? 19f : 21f) * u;
                        Circle(new Rect(kx - 4f * u, y - 4f * u, 8f * u, 8f * u), c);
                    }
                    break;
                case 3:
                    Fill(new Rect(r.x + 8f * u, r.y + 3f * u, 14f * u, 9f * u), c);
                    Circle(new Rect(r.x + 8f * u, r.y + 5f * u, 14f * u, 14f * u), c);
                    Outline(new Rect(r.x + 3f * u, r.y + 5f * u, 6f * u, 8f * u), 2f * u, c);
                    Outline(new Rect(r.x + 21f * u, r.y + 5f * u, 6f * u, 8f * u), 2f * u, c);
                    Fill(new Rect(r.x + 13.5f * u, r.y + 18f * u, 3f * u, 6f * u), c);
                    Fill(new Rect(r.x + 8f * u, r.y + 24f * u, 14f * u, 3f * u), c);
                    break;
                case 4:
                    Circle(new Rect(r.x + 9f * u, r.y + 2f * u, 12f * u, 12f * u), c);
                    GUI.BeginGroup(new Rect(r.x, r.y + 16f * u, r.width, 12f * u));
                    Circle(new Rect(4f * u, 0f, 22f * u, 22f * u), c);
                    GUI.EndGroup();
                    break;
                case 5:
                    Outline(new Rect(r.x + 15f * u, r.y + 3f * u, 12f * u, 24f * u), 2.4f * u, c);
                    Fill(new Rect(r.x + 2f * u, r.y + 13.8f * u, 12f * u, 2.4f * u), c);
                    TriangleRight(new Rect(r.x + 11f * u, r.y + 10f * u, 7f * u, 10f * u), c);
                    break;
            }
        }

        //Game mode icons: 0 flag, 1 stopwatch, 2 padlock, 3 star.
        private static void DrawModeIcon(int kind, Rect r, Color c)
        {
            float u = r.width / 34f;
            switch (kind)
            {
                case 0:
                    Fill(new Rect(r.x + 6f * u, r.y + 3f * u, 3f * u, 28f * u), c);
                    TriangleRight(new Rect(r.x + 9f * u, r.y + 4f * u, 20f * u, 14f * u), c);
                    break;
                case 1:
                    RingShape(new Rect(r.x + 5f * u, r.y + 8f * u, 24f * u, 24f * u), c);
                    Fill(new Rect(r.x + 13f * u, r.y + 2f * u, 8f * u, 3f * u), c);
                    Fill(new Rect(r.x + 15.5f * u, r.y + 4f * u, 3f * u, 5f * u), c);
                    Matrix4x4 m = BeginRotate(45f, new Vector2(r.x + 17f * u, r.y + 20f * u));
                    Fill(new Rect(r.x + 15.8f * u, r.y + 13f * u, 2.4f * u, 7f * u), c);
                    EndRotate(m);
                    break;
                case 2:
                    GUI.BeginGroup(new Rect(r.x, r.y + 2f * u, r.width, 12f * u));
                    RingShape(new Rect(9f * u, 0f, 16f * u, 16f * u), c);
                    GUI.EndGroup();
                    Fill(new Rect(r.x + 9f * u, r.y + 8f * u, 3f * u, 6f * u), c);
                    Fill(new Rect(r.x + 22f * u, r.y + 8f * u, 3f * u, 6f * u), c);
                    Fill(new Rect(r.x + 6f * u, r.y + 14f * u, 22f * u, 17f * u), c);
                    break;
                case 3:
                    Rect s = new Rect(r.x + 8f * u, r.y + 8f * u, 18f * u, 18f * u);
                    Fill(s, c);
                    Matrix4x4 sm = BeginRotate(45f, s.center);
                    Fill(s, c);
                    EndRotate(sm);
                    break;
            }
        }
    }
}
