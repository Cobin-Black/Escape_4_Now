using Escape4Now.Accounts;
using Escape4Now.GameModes;
using Escape4Now.Multiplayer;
using Escape4Now.Multiplayer.RelayTesting;
using Escape4Now.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Escape4Now.Menus.ArcadeMenuKit;

namespace Escape4Now.Menus
{
    //Arcade-style player select for Race and Survival, shown before the match starts.
    //It adds itself to any scene with a LocalMultiplayerSession and hides the old lobby panel while it is open.
    //It only uses the session's public setup methods, so the match starts exactly as it did from the old lobby.
    public sealed class ArcadeLobbyScreen : MonoBehaviour
    {
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private Color background = new Color(0.663f, 0.863f, 1f);
        [SerializeField] private Color accent = new Color(0.212f, 0.945f, 0.804f);

        public static readonly Color PanelNavy = Hex("#1d3a66");
        public static readonly Color BoxNavy = Hex("#16305a");
        public static readonly Color CardNavy = Hex("#0f2447");
        public static readonly Color DeepNavy = Hex("#0b1c38");
        public static readonly Color EdgeBlue = Hex("#2f5590");
        public static readonly Color DashBlue = Hex("#4a6fa8");
        public static readonly Color SoftBlue = Hex("#a9c4e6");
        public static readonly Color PaleBlue = Hex("#8fd0ff");
        public static readonly Color OffText = Hex("#8fa6c8");
        public static readonly Color Tape = Hex("#d4f0ff");
        private static readonly Color MonsterCard = Hex("#3a1024");
        // Use the same slot color as the character and HUD.
        private Color SlotColor(int slot) => session.GetPlayerColor(slot);

        private LocalMultiplayerSession session;
        private bool hidOldLobby;

        private bool optionsOpen;
        // The Custom page (Custom Race or Custom Survival), opened from the Custom card on the Options page.
        private bool customOpen;

        private Escape4Now.TurnSystem.GameTimer timer;

        private readonly string[] nameBuffers = new string[4];
        private GUIStyle modeName, smallWrap, tiny, tinyBold, chipBig, h2, bandLabel, field, monoField, startStyle, arrowStyle, logoShade, logoNow, hintStyle;

        //Account linking. Players 2-4 can link an account so their stats are saved; Player 1 is the logged in account.
        private const string LinkUserControl = "ArcadeLinkUser";
        private const string LinkPassControl = "ArcadeLinkPass";
        private static readonly Color ErrorText = Hex("#ff8a93");
        //Controller panel on the right of WHO'S PLAYING. The layout grows by its width plus the gap.
        private const float ControllerGap = 24f;
        private const float ControllerPanelWidth = 176f;
        private const float LayoutWidth = DesignWidth + ControllerGap + ControllerPanelWidth;
        private readonly bool[] linked = new bool[4];
        private bool signedIn;
        private int linkingSlot = -1;
        private string linkUser = "";
        private string linkPass = "";
        private string linkStatus = "";
        private bool focusLinkUser;
        private int linkOpenedFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var found = FindFirstObjectByType<LocalMultiplayerSession>();
            if (found == null || FindFirstObjectByType<ArcadeLobbyScreen>() != null) return;
            var online = FindFirstObjectByType<OnlineRaceSession>();
            if (online != null && online.gameObject.scene == found.gameObject.scene) return;
            var screen = new GameObject("Arcade Lobby").AddComponent<ArcadeLobbyScreen>();
            screen.session = found;
        }

        private bool IsSurvival => session != null && session.Mode is SurvivalModeController;
        private bool Showing => session != null && session.Mode != null && !session.MatchStarted && !LanMultiplayerSession.Active;
        private int MinPlayers => session.Mode.MinimumPlayers;
        private int MaxPlayers => Mathf.Min(4, session.Mode.MaximumPlayers);

        private void Start()
        {
            if (session == null) session = FindFirstObjectByType<LocalMultiplayerSession>();
            if (session == null) { enabled = false; return; }
            for (int i = 0; i < nameBuffers.Length; i++) nameBuffers[i] = session.GetPlayerName(i).ToUpperInvariant();
            if (session.Skins != null) session.Skins.FillMissing();
        }

        private void Update()
        {
            if (session == null) return;
            //Hide the old lobby only while this screen is up, and give the temporary UI back once the match starts.
            if (Showing)
            {
                if (session.ShowTemporaryUI)
                {
                    session.SetTemporaryUIVisible(false);
                    hidOldLobby = true;
                }
            }
            else if (hidOldLobby)
            {
                session.SetTemporaryUIVisible(true);
                hidOldLobby = false;
            }
            if (!Showing) return;
            SyncAccounts();

            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (linkingSlot >= 0)
            {
                //The link popup takes Escape, so it never sends the players back to the menu.
                if (k.escapeKey.wasPressedThisFrame && !AccountService.IsBusy) CloseLink();
                return;
            }
            if (k.escapeKey.wasPressedThisFrame)
            {
                //Escape first stops a controller reassignment that is waiting for a button press.
                if (customOpen) { customOpen = false; return; }
                if (optionsOpen) { optionsOpen = false; return; }
                if (ControllerHandling.ListeningSlot >= 0) ControllerHandling.CancelAssign();
                else if (GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0;
                else BackToMenu();
            }
            else if (GUIUtility.keyboardControl == 0 && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
                StartMatch();
        }

        private void OnDisable()
        {
            if (hidOldLobby && session != null) session.SetTemporaryUIVisible(true);
            hidOldLobby = false;
        }

        private void BackToMenu()
        {
            TryLoadScene(mainMenuScene);
        }

        private void StartMatch()
        {
            if (linkingSlot >= 0 || AccountService.IsBusy) return;
            GUIUtility.keyboardControl = 0;
            for (int i = 0; i < session.PlayerCount && i < nameBuffers.Length; i++) session.SetPlayerName(i, NameFor(i));
            session.StartLocalMatch();
        }

        //A linked player always plays under their account name.
        private string NameFor(int i)
        {
            return linked[i] && !session.IsBotPlayer(i) ? AccountService.LinkedName(i) : nameBuffers[i];
        }

        //Player 1 is briefly signed out while another account links, so the last state is kept until that finishes.
        //Linking swaps the slot to the account name, and unlinking puts the typed name back.
        private void SyncAccounts()
        {
            if (AccountService.IsBusy) return;
            signedIn = AccountService.IsSignedIn;
            for (int i = 0; i < linked.Length; i++)
            {
                bool now = AccountService.IsLinked(i);
                if (now && !session.IsBotPlayer(i))
                {
                    string accountName = AccountService.LinkedName(i);
                    if (session.GetPlayerName(i) != accountName) session.SetPlayerName(i, accountName);
                }
                else if (!now && linked[i]) session.SetPlayerName(i, nameBuffers[i]);
                linked[i] = now;
            }
            if (linkingSlot >= 0 && (!signedIn || session.IsBotPlayer(linkingSlot))) CloseLink();
        }

        private void CreateStyles()
        {
            if (h2 != null) return;
            logoShade = Text(BungeeShade, 40);
            logoNow = Text(Bungee, 32);
            modeName = Text(Bungee, 30);
            h2 = Text(Bungee, 32);
            smallWrap = Text(MonoFont, 13, TextAnchor.UpperLeft, true);
            tiny = Text(MonoFont, 11);
            tinyBold = Text(MonoBoldFont, 11, TextAnchor.MiddleCenter);
            chipBig = Text(Bungee, 24, TextAnchor.MiddleCenter);
            bandLabel = Text(Bungee, 20);
            startStyle = Text(Bungee, 30, TextAnchor.MiddleCenter);
            arrowStyle = Text(Bungee, 16, TextAnchor.MiddleCenter);
            hintStyle = Text(MonoBoldFont, 14, TextAnchor.MiddleLeft, true);
            field = new GUIStyle(GUI.skin.textField)
            {
                font = Bungee,
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 0, 0),
                border = new RectOffset(0, 0, 0, 0)
            };
            foreach (GUIStyleState s in new[] { field.normal, field.hover, field.focused, field.active, field.onNormal, field.onFocused })
            {
                s.background = null;
                s.textColor = Color.white;
            }
            //Usernames and passwords keep their real case, so the link popup uses the mono font.
            monoField = new GUIStyle(field) { font = MonoFont, fontSize = 16, padding = new RectOffset(12, 12, 0, 0) };
        }

        private void OnGUI()
        {
            if (!Showing) return;
            CreateStyles();
            //Draw over the game's own UI.
            GUI.depth = -100;
            Matrix4x4 baseMatrix = GUI.matrix;
            float t = Time.unscaledTime;

            //Background and grid fill the whole window at the normal menu scale.
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            float fullHeight = Screen.height / Scale;
            Fill(new Rect(0f, 0f, Width, fullHeight), background);
            Color gridLine = WithAlpha(Navy, 0.12f);
            for (float x = 0f; x < Width; x += 40f) Fill(new Rect(x, 0f, 1f, fullHeight), gridLine);
            for (float y = 0f; y < fullHeight; y += 40f) Fill(new Rect(0f, y, Width, 1f), gridLine);
            Stripes(new Rect(0f, 0f, Width, 18f), Tape, Navy, t * 36f, 22f);

            //The layout is wider than the other menus because of the controller panel, so on narrow
            //screens it shrinks a little to keep everything visible, centered top to bottom.
            float fit = Mathf.Min(Scale, Screen.width / LayoutWidth);
            float top = (Screen.height - DesignHeight * fit) * 0.5f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(0f, Mathf.Max(0f, top), 0f), Quaternion.identity, new Vector3(fit, fit, 1f));
            float ox = (Screen.width / fit - LayoutWidth) * 0.5f;

            //Everything behind the link popup stops taking clicks while it is open.
            bool linking = linkingSlot >= 0;
            GUI.enabled = !linking;
            DrawHeader(ox);
            if (optionsOpen && customOpen)
    DrawCustomPage(new Rect(ox + 56f, 118f, 1168f + ControllerGap + ControllerPanelWidth, 470f));
    else if (optionsOpen)
    DrawOptions(new Rect(ox + 56f, 118f, 1168f + ControllerGap + ControllerPanelWidth, 470f));
    else
    {
        DrawModePanel(new Rect(ox + 56f, 118f, 290f, 470f));
        DrawPlayers(new Rect(ox + 378f, 118f, 846f, 470f), t);
        DrawControllerPanel(new Rect(ox + 1224f + ControllerGap, 118f, ControllerPanelWidth, 470f), t);
    }
            DrawBottomBar(new Rect(ox + 56f, 612f, 1168f + ControllerGap + ControllerPanelWidth, 72f));
            GUI.enabled = true;
            if (linking) DrawLinkPopup(ox);

            GUI.matrix = baseMatrix;
        }

    
private void DrawOptions(Rect r)
{
    Block(r, PanelNavy, Color.white, 3f, Ink, 6f);
    Label(new Rect(r.x + 28f, r.y + 18f, 600f, 44f), "OPTIONS", Text(Bungee, 34, TextAnchor.MiddleLeft), Color.white);
    Label(new Rect(r.x + 28f, r.y + 84f, 500f, 30f), "DIFFICULTY", Text(Bungee, 22, TextAnchor.MiddleLeft), Color.white);
    Label(new Rect(r.x + 28f, r.y + 116f, 800f, 26f), "Pick how tough the match is. Normal keeps the standard rules.", Text(MonoFont, 14, TextAnchor.MiddleLeft), OffText);

    if (timer == null) timer = FindFirstObjectByType<Escape4Now.TurnSystem.GameTimer>(FindObjectsInactive.Include);
    // Get each level's time from the timer so it matches the game. Set on the scene's Game Timer.
    string[] names = { "EASY", "NORMAL", "HARD" };
    string[] times = new string[3];
    for (int n = 0; n < 3; n++) times[n] = Clock(timer != null ? timer.LimitForDifficulty(n) : 300f);
    string[] blurbs = IsSurvival
        ? new[] { "Extra time to solve the puzzles and reach an exit. A good pick for learning the map.", "The standard rules. Solve the puzzles, unlock the exits, and escape before time runs out.", "Much less time. Rush the puzzles and run for the exit before the clock hits zero." }
        : new[] { "Extra time to find the hidden key and reach the exit. A good pick for learning the map.", "The standard rules. Find the key, battle for it, and carry it to the exit first.", "Much less time to search. Grab the key fast and get out before the clock hits zero." };

    int current = ModeOptions.GetDifficulty();
    // A fourth card, Custom, opens its own page for this mode.
    CustomMatchRules custom = LocalCustom;
    bool customOn = custom.enabled;
    int cards = 4;
    float gap = 20f;
    float cw = (r.width - 56f - gap * (cards - 1)) / cards;
    for (int i = 0; i < cards; i++)
    {
        Rect card = new Rect(r.x + 28f + i * (cw + gap), r.y + 160f, cw, 170f);
        Rect drawn = card;
        if (Hover(card)) { drawn.x -= 2f; drawn.y -= 2f; }
        bool isCustom = i == 3;
        bool selected = isCustom ? customOn : !customOn && i == current;
        Block(drawn, selected ? DeepNavy : CardNavy, selected ? accent : EdgeBlue, 4f, Color.clear, 0f);
        Label(new Rect(drawn.x + 18f, drawn.y + 14f, drawn.width - 36f, 30f), isCustom ? "CUSTOM" : names[i], Text(Bungee, 24, TextAnchor.MiddleLeft), selected ? accent : Color.white);
        Label(new Rect(drawn.x + 18f, drawn.y + 50f, drawn.width - 36f, 20f), "MATCH TIMER " + (isCustom ? Clock(custom.timerSeconds) : times[i]), Text(MonoBoldFont, 13, TextAnchor.MiddleLeft), selected ? accent : SoftBlue);
        Label(new Rect(drawn.x + 18f, drawn.y + 80f, drawn.width - 36f, 80f), isCustom ? CustomSummary(custom) : blurbs[i], Text(MonoFont, 13, TextAnchor.UpperLeft, true), Soft);
        if (!Hit(card)) continue;
        if (isCustom)
        {
            // Picking Custom turns it on and opens its page, so players see what they are choosing.
            custom.enabled = true;
            SaveLocalCustom();
            customOpen = true;
        }
        else
        {
            ModeOptions.SetDifficulty(i);
            if (custom.enabled) { custom.enabled = false; SaveLocalCustom(); }
        }
    }

    // Rules on the left, display options on the right. These used to be in the pause menu.
    float rulesWidth = (r.width - 56f) * .6f;
    Rect rules = new Rect(r.x + 28f, r.y + 350f, rulesWidth, 100f);
    Rect display = new Rect(rules.xMax + 20f, rules.y, r.width - 56f - rulesWidth - 20f, 100f);
    Block(display, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
    Label(new Rect(display.x + 18f, display.y + 8f, 300f, 22f), "DISPLAY", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
    float rowY = display.y + 32f;
    DisplayToggle(new Rect(display.x + 18f, rowY, display.width - 36f, 20f), "Show Event Tiles", ModeOptions.ShowEventTiles);
    if (IsSurvival)
        DisplayToggle(new Rect(display.x + 18f, rowY + 20f, display.width - 36f, 20f), "Show Task Names", ModeOptions.ShowTaskNames);
    else
    {
        DisplayToggle(new Rect(display.x + 18f, rowY + 20f, display.width - 36f, 20f), "Show Item Obstacles", ModeOptions.ShowItemObstacles);
        DisplayToggle(new Rect(display.x + 18f, rowY + 40f, display.width - 36f, 20f), "Show Key Location", ModeOptions.ShowKeyLocation);
    }
    Block(rules, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
    Label(new Rect(rules.x + 18f, rules.y + 10f, 300f, 24f), "RULES", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
    string ruleText = IsSurvival
        ? "Solve puzzles as a team to unlock the exits. Each survivor escapes on their own. If time runs out before you escape, you lose. Don't get caught."
        : "One key is hidden in a locker. Find it, battle for it, and carry it through the EXIT first. Beat the clock.";
    Label(new Rect(rules.x + 18f, rules.y + 38f, rules.width - 36f, 56f), ruleText, Text(MonoFont, 13, TextAnchor.UpperLeft, true), Soft);
}
       



// This mode's saved Custom rules: Custom Survival in Survival, Custom Race in Race.
private CustomMatchRules LocalCustom => IsSurvival ? SurvivalCustomRules.Local : (CustomMatchRules)RaceCustomRules.Local;

private void SaveLocalCustom()
{
    if (IsSurvival) SurvivalCustomRules.SaveLocal();
    else RaceCustomRules.SaveLocal();
}

// What the Custom card says about the saved Custom rules.
private static string CustomSummary(CustomMatchRules rules)
{
    string events = rules.EventTarget + (rules.EventTarget == 1 ? " event" : " events");
    if (rules is SurvivalCustomRules survival)
        return events + (survival.extraTasks > 0 ? " and " + survival.extraTasks + (survival.extraTasks == 1 ? " extra task" : " extra tasks") : ", no extra tasks")
            + ". Pick it to choose your own events, tasks and timer.";
    var race = (RaceCustomRules)rules;
    return events + ", " + race.ItemTarget + (race.ItemTarget == 1 ? " item" : " items")
        + " and one key. Pick it to choose your own events, items and timer.";
}

// The Custom page: the match timer and events, which every mode shares, then items for Race or tasks for Survival.
// Every change is saved straight away, so the next match and the next time the game opens use it.
private void DrawCustomPage(Rect r)
{
    CustomMatchRules rules = LocalCustom;
    bool changed = false;
    Block(r, PanelNavy, Color.white, 3f, Ink, 6f);
    Label(new Rect(r.x + 28f, r.y + 18f, 600f, 44f), IsSurvival ? "CUSTOM SURVIVAL" : "CUSTOM RACE", Text(Bungee, 34, TextAnchor.MiddleLeft), Color.white);
    Label(new Rect(r.x + 28f, r.y + 64f, 1000f, 26f), IsSurvival ? "Set up your own match: the timer, which events can happen, and extra puzzles to solve."
        : "Set up your own match. There is always exactly one key to find.", Text(MonoFont, 14, TextAnchor.MiddleLeft), OffText);

    float top = r.y + 104f;
    float height = r.height - 104f - 24f;
    Rect match = new Rect(r.x + 28f, top, 300f, height);
    Rect extra = new Rect(r.xMax - 28f - 340f, top, 340f, height);
    Rect events = new Rect(match.xMax + 20f, top, extra.x - 20f - match.xMax - 20f, height);

    // Match timer.
    Block(match, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
    Label(new Rect(match.x + 18f, match.y + 12f, 260f, 22f), "MATCH TIMER", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
    int step = Stepper(new Rect(match.x + 18f, match.y + 44f, match.width - 36f, 44f), Clock(rules.timerSeconds),
        rules.timerSeconds > CustomMatchRules.MinTimerSeconds, rules.timerSeconds < rules.MaxTimerSeconds);
    if (step != 0) { rules.timerSeconds += step * CustomMatchRules.TimerStep; changed = true; }
    Label(new Rect(match.x + 18f, match.y + 100f, match.width - 36f, 120f),
        "From " + Clock(CustomMatchRules.MinTimerSeconds) + " to " + Clock(rules.MaxTimerSeconds) + ", in " + CustomMatchRules.TimerStep + " second steps."
        + (timer != null ? " Normal is " + Clock(timer.LimitForDifficulty(1)) + "." : "")
        + "\n\nWins in a Custom match still count, but their times are not saved as fastest times.",
        Text(MonoFont, 13, TextAnchor.UpperLeft, true), Soft);

    changed |= DrawEventPicker(events, rules);
    if (rules is RaceCustomRules race) changed |= DrawRaceItems(extra, race);
    else if (rules is SurvivalCustomRules survival) changed |= DrawSurvivalTasks(extra, survival);

    if (changed) SaveLocalCustom();
}

// The events box: how many, whether they can repeat, and which ones. Returns true when anything changed.
private bool DrawEventPicker(Rect events, CustomMatchRules rules)
{
    bool changed = false;
    Block(events, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
    Label(new Rect(events.x + 18f, events.y + 12f, 260f, 22f), "EVENTS", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
    int step = Stepper(new Rect(events.xMax - 18f - 220f, events.y + 6f, 220f, 36f), rules.EventTarget.ToString(),
        rules.EventTarget > 0, rules.EventTarget < rules.EventLimit);
    if (step != 0) { rules.StepEvents(step); changed = true; }
    bool dup = CheckRow(new Rect(events.x + 18f, events.y + 52f, events.width - 36f, 20f), rules.DuplicatesLabel, rules.eventDuplicates);
    if (dup != rules.eventDuplicates) { rules.eventDuplicates = dup; changed = true; }
    Label(new Rect(events.x + 18f, events.y + 84f, 300f, 20f), rules is SurvivalCustomRules ? "WHICH EVENTS CAN HAPPEN" : "WHICH EVENTS CAN APPEAR", Text(MonoBoldFont, 12, TextAnchor.MiddleLeft), SoftBlue);
    int mask = AllOrNone(new Rect(events.xMax - 18f - 150f, events.y + 80f, 150f, 26f), rules.eventMask, rules.ChoiceMask);
    if (mask != rules.eventMask) { rules.SetAllEvents(mask != 0); changed = true; }
    int[] choices = rules.EventChoices;
    // Survival offers more events, so its rows sit a little closer together.
    float rowHeight = choices.Length > 15 ? 23f : 26f;
    float colWidth = (events.width - 36f) / 3f;
    int pointed = -1;
    for (int i = 0; i < choices.Length; i++)
    {
        int type = choices[i];
        Rect cell = new Rect(events.x + 18f + (i % 3) * colWidth, events.y + 116f + (i / 3) * rowHeight, colWidth - 10f, 22f);
        // The row toggles the event; the i beside it only explains it, so clicking it changes nothing.
        Rect row = new Rect(cell.x, cell.y, cell.width - 24f, cell.height);
        Rect info = new Rect(row.xMax + 4f, cell.center.y - 9f, 18f, 18f);
        if (InfoIcon(info) || Hover(row)) pointed = type;
        bool on = CheckRow(row, rules.EventLabel(type), rules.AllowsEvent(type));
        if (on != rules.AllowsEvent(type)) { rules.SetEvent(type, on); changed = true; }
    }
    // The line under the list explains the event being pointed at, otherwise how events are placed.
    Rect noteRect = new Rect(events.x + 18f, events.yMax - 40f, events.width - 36f, 34f);
    if (pointed >= 0)
        Label(noteRect, rules.EventLabel(pointed).ToUpperInvariant() + ": " + rules.EventInfo(pointed), Text(MonoBoldFont, 12, TextAnchor.MiddleLeft, true), accent);
    else
    {
        string note = rules.AllowedEventKinds == 0 ? "No events are picked, so the match has none."
            : rules is SurvivalCustomRules ? "Events are picked at random from the ticked ones. Point at an i to see what an event does."
            : "Events need free, safe tiles, so a crowded map may fit fewer. Point at an i to see what an event does.";
        Label(noteRect, note, Text(MonoFont, 12, TextAnchor.MiddleLeft, true), OffText);
    }
    return changed;
}

// Race's items box. Returns true when anything changed.
private bool DrawRaceItems(Rect items, RaceCustomRules rules)
{
    bool changed = false;
    Block(items, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
    Label(new Rect(items.x + 18f, items.y + 12f, 120f, 22f), "ITEMS", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
    int step = Stepper(new Rect(items.xMax - 18f - 180f, items.y + 6f, 180f, 36f), rules.ItemTarget.ToString(),
        rules.ItemTarget > 0, rules.ItemTarget < rules.ItemLimit);
    if (step != 0) { rules.itemCount = rules.ItemTarget + step; changed = true; }
    bool dup = CheckRow(new Rect(items.x + 18f, items.y + 52f, items.width - 36f, 20f), "Allow duplicates", rules.itemDuplicates);
    if (dup != rules.itemDuplicates) { rules.itemDuplicates = dup; changed = true; }
    Label(new Rect(items.x + 18f, items.y + 84f, 300f, 20f), "WHICH ITEMS CAN APPEAR", Text(MonoBoldFont, 12, TextAnchor.MiddleLeft), SoftBlue);
    for (int i = 0; i < RaceCustomRules.ItemKinds; i++)
    {
        var kind = (RaceItemKind)i;
        bool on = CheckRow(new Rect(items.x + 18f, items.y + 116f + i * 26f, items.width - 36f, 22f), RaceCustomRules.ItemName(kind), rules.AllowsItem(kind));
        if (on != rules.AllowsItem(kind)) { rules.SetItem(kind, on); changed = true; }
    }
    Label(new Rect(items.x + 18f, items.y + 210f, items.width - 36f, 100f),
        "The key is never duplicated and is not counted here. Special-room rewards are part of this number.",
        Text(MonoFont, 12, TextAnchor.UpperLeft, true), OffText);
    return changed;
}

// Survival's tasks box: extra puzzles on top of the usual number. Returns true when anything changed.
private bool DrawSurvivalTasks(Rect tasks, SurvivalCustomRules rules)
{
    bool changed = false;
    Block(tasks, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
    Label(new Rect(tasks.x + 18f, tasks.y + 12f, 160f, 22f), "EXTRA TASKS", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
    int step = Stepper(new Rect(tasks.xMax - 18f - 140f, tasks.y + 6f, 140f, 36f), "+" + rules.extraTasks,
        rules.extraTasks > 0, rules.extraTasks < SurvivalCustomRules.MaxExtraTasks);
    if (step != 0) { rules.extraTasks += step; changed = true; }
    Label(new Rect(tasks.x + 18f, tasks.y + 58f, tasks.width - 36f, 240f),
        "Puzzles the team must solve on top of the usual number before the exits unlock.\n\n"
        + "The usual number depends on how many survivors are playing.\n\n"
        + "Each puzzle type only counts once, so the extra tasks stop where the game runs out of different puzzles.",
        Text(MonoFont, 12, TextAnchor.UpperLeft, true), Soft);
    return changed;
}

// A [-] value [+] control. Returns -1 or +1 when a button is clicked, otherwise 0.
private int Stepper(Rect r, string value, bool canDown, bool canUp)
{
    float size = r.height;
    Rect down = new Rect(r.x, r.y, size, size);
    Rect up = new Rect(r.xMax - size, r.y, size, size);
    Rect middle = new Rect(down.xMax + 6f, r.y, up.x - down.xMax - 12f, size);
    Block(middle, DeepNavy, EdgeBlue, 2f, Color.clear, 0f);
    Label(middle, value, Text(Bungee, Mathf.RoundToInt(size * 0.5f), TextAnchor.MiddleCenter), Color.white);
    int result = 0;
    if (StepButton(down, "-", canDown)) result = -1;
    if (StepButton(up, "+", canUp)) result = 1;
    return result;
}

// One stepper button. A button that can't be used is dimmed and ignores clicks.
private bool StepButton(Rect r, string text, bool usable)
{
    bool hover = usable && Hover(r);
    Block(r, usable ? (hover ? accent : PanelNavy) : CardNavy, usable ? Color.white : EdgeBlue, 2f, Color.clear, 0f);
    Label(r, text, Text(Bungee, Mathf.RoundToInt(r.height * 0.55f), TextAnchor.MiddleCenter), usable ? (hover ? Ink : Color.white) : OffText);
    return Hit(r) && usable;
}

// ALL and NONE buttons for a list of on/off choices. Returns the new mask.
private int AllOrNone(Rect r, int mask, int all)
{
    float w = (r.width - 8f) * 0.5f;
    Rect allRect = new Rect(r.x, r.y, w, r.height);
    Rect noneRect = new Rect(r.x + w + 8f, r.y, w, r.height);
    foreach (var (button, text) in new[] { (allRect, "ALL"), (noneRect, "NONE") })
    {
        bool hover = Hover(button);
        Block(button, hover ? accent : DeepNavy, hover ? Ink : EdgeBlue, 2f, Color.clear, 0f);
        Label(button, text, Text(MonoBoldFont, 12, TextAnchor.MiddleCenter), hover ? Ink : Color.white);
    }
    if (Hit(allRect)) return all;
    if (Hit(noneRect)) return 0;
    return mask;
}

// A small "i" badge. Returns true while the mouse is over it, and swallows clicks so they don't toggle the row.
private bool InfoIcon(Rect r)
{
    bool hover = Hover(r);
    Block(r, hover ? accent : DeepNavy, hover ? Ink : SoftBlue, 2f, Color.clear, 0f);
    Label(r, "i", Text(MonoBoldFont, 12, TextAnchor.MiddleCenter), hover ? Ink : SoftBlue);
    Hit(r);
    return hover;
}

// An on/off row that looks like the Display options. Returns the value after this frame's click.
private bool CheckRow(Rect row, string label, bool on)
{
    bool hover = Hover(row);
    Rect box = new Rect(row.x, row.center.y - 8f, 16f, 16f);
    Block(box, on ? accent : DeepNavy, hover ? Color.white : on ? accent : EdgeBlue, 2f, Color.clear, 0f);
    Label(new Rect(row.x + 26f, row.y, row.width - 26f, row.height), label, Text(MonoFont, 13, TextAnchor.MiddleLeft), on ? Color.white : OffText);
    return Hit(row) ? !on : on;
}

// One display option: a box that fills in when it's on, and its name. Saved on this computer and used
// when the match starts.
private void DisplayToggle(Rect row, string label, string key)
{
    bool on = ModeOptions.GetDisplay(key);
    bool hover = Hover(row);
    Rect box = new Rect(row.x, row.center.y - 8f, 16f, 16f);
    Block(box, on ? accent : DeepNavy, hover ? Color.white : on ? accent : EdgeBlue, 2f, Color.clear, 0f);
    Label(new Rect(row.x + 26f, row.y, row.width - 26f, row.height), label, Text(MonoFont, 13, TextAnchor.MiddleLeft), on ? Color.white : OffText);
    if (Hit(row)) ModeOptions.SetBool(key, !on);
}

private static string Clock(float seconds)
        {
            int t = Mathf.RoundToInt(seconds);
            return (t / 60) + ":" + (t % 60).ToString("00");
        }



private int OptionChoice(Rect row, string label, string note, string[] names, int selected)
{
    Label(new Rect(row.x, row.y, 420f, 26f), label, Text(Bungee, 18), Color.white);
    Label(new Rect(row.x, row.y + 28f, 560f, 20f), note, Text(MonoFont, 12), SoftBlue);
    float bw = 120f;
    int picked = selected;
    for (int n = 0; n < names.Length; n++)
    {
        Rect b = new Rect(row.xMax - (names.Length - n) * (bw + 10f) + 10f, row.y + 4f, bw, 44f);
        bool on = n == selected;
        Block(b, on ? accent : DeepNavy, on ? Ink : EdgeBlue, 3f, Color.clear, 0f);
        Label(b, names[n], Text(Bungee, 16, TextAnchor.MiddleCenter), on ? Ink : OffText);
        if (Hit(b)) picked = n;
    }
    return picked;
}






        private void DrawHeader(float ox)
        {
            float x = ox + 56f;
            float w = logoShade.CalcSize(new GUIContent("ESCAPE")).x;
            Label(new Rect(x, 36f, w + 8f, 56f), "ESCAPE", logoShade, Color.white, Navy, 2f, ShadowBlue, 4f);
            Die(new Rect(x + w + 14f, 45f, 38f, 38f), 4, Color.white, Ink, Red, 3f);
            Label(new Rect(x + w + 64f, 36f, 120f, 56f), "NOW", logoNow, Navy);

            Rect back = new Rect(ox + LayoutWidth - 56f - 190f, 40f, 190f, 48f);
            Block(back, PanelNavy, Color.white, 2f, Color.clear, 0f);
            Label(back, "ESC · MAIN MENU", Text(MonoFont, 14, TextAnchor.MiddleCenter), Tape);
            if (Hit(back)) BackToMenu();
        }

        private void DrawModePanel(Rect r)
        {
            Block(r, PanelNavy, Color.white, 4f, CardNavy, 8f);
            float x = r.x + 22f;
            float w = r.width - 44f;
            float y = r.y + 22f;

            Rect icon = new Rect(x, y, 52f, 52f);
            Fill(icon, accent);
            if (IsSurvival) DrawStopwatch(new Rect(icon.x + 11f, icon.y + 11f, 30f, 30f), Ink);
            else DrawFlag(new Rect(icon.x + 11f, icon.y + 11f, 30f, 30f), Ink);
            Label(new Rect(x + 64f, y + 4f, w - 64f, 16f), "GAME MODE", tiny, SoftBlue);
            Label(new Rect(x + 64f, y + 18f, w - 64f, 34f), IsSurvival ? "SURVIVAL" : "RACE", modeName, Color.white);
            y += 66f;

            string rule = IsSurvival
                ? "Solve puzzles as a team to unlock the exits. Each survivor escapes on their own. Don't get caught."
                : "One key is hidden in a locker. Find it, battle for it, and carry it through the EXIT first.";
            Label(new Rect(x, y, w, 84f), rule, smallWrap, Soft);
            y += 90f;
            Fill(new Rect(x, y, w, 2f), EdgeBlue);
            y += 14f;
            Label(new Rect(x, y, w, 16f), "HOW MANY PLAYERS?", Text(MonoFont, 12), SoftBlue);
            y += 24f;

            float cw = (w - 10f) * 0.5f;
            for (int n = 1; n <= 4; n++)
            {
                int col = (n - 1) % 2;
                int row = (n - 1) / 2;
                Rect chip = new Rect(x + col * (cw + 10f), y + row * 74f, cw, 64f);
                bool allowed = n >= MinPlayers && n <= MaxPlayers;
                bool on = session.PlayerCount == n;
                if (on) Block(chip, accent, accent, 4f, Red, 4f);
                else Block(chip, allowed ? CardNavy : WithAlpha(CardNavy, 0.4f), allowed ? EdgeBlue : WithAlpha(EdgeBlue, 0.4f), 4f, Color.clear, 0f);
                Color text = on ? Ink : allowed ? Color.white : WithAlpha(Color.white, 0.3f);
                Label(new Rect(chip.x, chip.y + 8f, chip.width, 28f), n == 1 ? "SOLO" : n.ToString(), chipBig, text);
                string sub = n == 1 ? (IsSurvival ? "you vs the AI" : "just you") : "players";
                Label(new Rect(chip.x, chip.y + 38f, chip.width, 16f), sub, Text(MonoFont, 11, TextAnchor.MiddleCenter), text);
                if (allowed && Hit(chip)) session.SetPlayerCount(n);
            }

            Rect foot = new Rect(x, r.yMax - 22f - 66f, w, 66f);
            if (IsSurvival)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI);
                Fill(new Rect(foot.x - 4f, foot.y - 4f, foot.width + 8f, foot.height + 8f), WithAlpha(Red, 0.25f * pulse));
                Block(foot, Hex("#1c0b0f"), Red, 3f, Color.clear, 0f);
                Rect m = new Rect(foot.x + 12f, foot.y + 13f, 40f, 40f);
                Fill(m, Red);
                DrawMonsterIcon(new Rect(m.x + 7f, m.y + 7f, 26f, 26f), Ink);
                Label(new Rect(m.xMax + 12f, foot.y + 14f, foot.width - 70f, 16f), "THE MONSTER", tiny, Hex("#ff8a93"));
                int monster = MonsterIndex();
                Label(new Rect(m.xMax + 12f, foot.y + 30f, foot.width - 70f, 22f), monster >= 0 ? "PLAYED BY P" + (monster + 1) : "CONTROLLED BY THE AI", Text(Bungee, 12), Color.white);
            }
            else if (session.Mode.SupportsBots)
            {
                Label(new Rect(foot.x, foot.y + 10f, foot.width, 56f), "Not enough people? Switch any slot to BOT and the computer plays it.", Text(MonoFont, 12, TextAnchor.UpperLeft, true), Tape);
            }
        }

        private void DrawPlayers(Rect r, float t)
        {
            Block(r, BoxNavy, Color.white, 4f, accent, 8f);
            Label(new Rect(r.x + 22f, r.y + 18f, 400f, 40f), "WHO'S PLAYING?", h2, PaleBlue);
            Label(new Rect(r.xMax - 22f - 380f, r.y + 26f, 380f, 20f), Summary(), Text(MonoFont, 13, TextAnchor.MiddleRight), SoftBlue);

            float top = r.y + 74f;
            float h = r.yMax - 20f - top;
            float cw = (r.width - 44f - 42f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                Rect card = new Rect(r.x + 22f + i * (cw + 14f), top, cw, h);
                if (i >= MaxPlayers) continue;
                Matrix4x4 m = BeginRotate(i % 2 == 0 ? -0.8f : 0.8f, card.center);
                if (i < session.PlayerCount) DrawSlot(card, i, t);
                else DrawOpenSlot(card, i);
                EndRotate(m);
            }
        }

        //Lists which controller belongs to each player slot, with a VIBRATE button to find it in your hands.
        private void DrawControllerPanel(Rect r, float t)
        {
            Block(r, PanelNavy, Color.white, 4f, CardNavy, 8f);
            float x = r.x + 18f;
            float w = r.width - 36f;
            float y = r.y + 20f;

            Rect icon = new Rect(x, y, 40f, 40f);
            Fill(icon, accent);
            DrawGamepadIcon(new Rect(icon.x + 6f, icon.y + 10f, 28f, 20f), Ink);
            Label(new Rect(icon.xMax + 10f, y + 2f, w - 50f, 14f), "CONTROLLERS", tiny, SoftBlue);
            Label(new Rect(icon.xMax + 10f, y + 14f, w - 50f, 26f), "VIBRATE", Text(Bungee, 18), Color.white);
            y += 54f;
            Fill(new Rect(x, y, w, 2f), EdgeBlue);
            y += 12f;

            const float rowHeight = 78f;
            for (int i = 0; i < ControllerHandling.MaxSlots; i++)
            {
                bool playing = i < session.PlayerCount;
                bool bot = playing && session.IsBotPlayer(i);
                Color c = playing ? OwnerColor(i) : WithAlpha(SoftBlue, 0.35f);
                bool connected = ControllerHandling.GetGamepad(i) != null;

                bool listening = ControllerHandling.ListeningSlot == i;

                Rect chip = new Rect(x, y, 34f, 22f);
                Fill(chip, c);
                Label(chip, "P" + (i + 1), Text(Bungee, 12, TextAnchor.MiddleCenter), Ink);
                string device = listening ? "PRESS ANY BUTTON"
                    : bot && !connected ? "BOT" : ControllerHandling.DescribeSlot(i);
                Color deviceColor = listening ? Color.Lerp(Color.white, accent, 0.5f + 0.5f * Mathf.Sin(t * 8f))
                    : connected ? Color.white : OffText;
                Label(new Rect(chip.xMax + 8f, y + 2f, w - 42f, 18f), device, tiny, deviceColor);

                //Left: VIBRATE (or USE KEYS while waiting). Right: CHANGE, which waits for the controller to press a button.
                Rect left = new Rect(x, y + 30f, 78f, 34f);
                Rect right = new Rect(left.xMax + 6f, y + 30f, w - 84f, 34f);
                if (listening)
                {
                    if (RowButton(left, "USE KEYS", CardNavy, c, Color.white)) ControllerHandling.ClearSlot(i);
                    if (RowButton(right, "CANCEL", accent, Ink, Ink)) ControllerHandling.CancelAssign();
                }
                else
                {
                    if (connected)
                    {
                        bool buzzing = ControllerHandling.IsVibrating(i);
                        Rect shaken = left;
                        if (buzzing) shaken.x += Mathf.Sin(t * 70f) * 2f;
                        if (RowButton(shaken, buzzing ? "BZZZ!" : "VIBRATE", buzzing ? (playing ? c : accent) : CardNavy,
                            playing ? c : DashBlue, buzzing ? Ink : Color.white)) ControllerHandling.Vibrate(i);
                    }
                    else
                    {
                        Fill(left, WithAlpha(DeepNavy, 0.6f));
                        DashedOutline(left, 2f, WithAlpha(DashBlue, 0.6f));
                        Label(left, "NO PAD", Text(Bungee, 11, TextAnchor.MiddleCenter), WithAlpha(OffText, 0.6f));
                    }
                    if (RowButton(right, "CHANGE", CardNavy, playing ? c : DashBlue, Color.white)) ControllerHandling.BeginAssign(i);
                }
                y += rowHeight;
            }

            int count = ControllerHandling.ConnectedCount;
            string help = ControllerHandling.ListeningSlot >= 0 ? "Press a button on the controller for P" + (ControllerHandling.ListeningSlot + 1) + "."
                : count == 0 ? "Plug in a controller to give each player their own."
                : count + " connected. CHANGE moves a controller to that player.";
            Label(new Rect(x, r.yMax - 46f, w, 32f), help, Text(MonoFont, 10, TextAnchor.UpperLeft, true), Tape);
        }

        //Small panel button in the lobby's style: lifts on hover, returns true when clicked.
        private static bool RowButton(Rect r, string text, Color fill, Color edge, Color textColor)
        {
            Rect drawn = r;
            if (GUI.enabled && Hover(r)) { drawn.x -= 2f; drawn.y -= 2f; }
            Block(drawn, fill, edge, 2f, DeepNavy, 4f);
            Label(drawn, text, Text(Bungee, 11, TextAnchor.MiddleCenter), textColor);
            return Hit(r);
        }

        private static void DrawGamepadIcon(Rect r, Color c)
        {
            float u = r.width / 28f;
            Fill(new Rect(r.x + 3f * u, r.y + 2f * u, 22f * u, 12f * u), c);
            Circle(new Rect(r.x, r.y + 4f * u, 12f * u, 14f * u), c);
            Circle(new Rect(r.x + 16f * u, r.y + 4f * u, 12f * u, 14f * u), c);
            Color hole = Hex("#36f1cd");
            Fill(new Rect(r.x + 5f * u, r.y + 7f * u, 6f * u, 2f * u), hole);
            Fill(new Rect(r.x + 7f * u, r.y + 5f * u, 2f * u, 6f * u), hole);
            Fill(new Rect(r.x + 18f * u, r.y + 5f * u, 2.5f * u, 2.5f * u), hole);
            Fill(new Rect(r.x + 21f * u, r.y + 8f * u, 2.5f * u, 2.5f * u), hole);
        }

        private void DrawOpenSlot(Rect card, int i)
        {
            Fill(card, WithAlpha(CardNavy, 0.55f));
            DashedOutline(card, 4f, DashBlue);
            Rect plus = new Rect(card.center.x - 28f, card.center.y - 44f, 56f, 56f);
            DashedOutline(plus, 3f, Hex("#55556a"));
            Label(plus, "+", Text(Bungee, 28, TextAnchor.MiddleCenter), SoftBlue);
            Label(new Rect(card.x, plus.yMax + 10f, card.width, 22f), "ADD P" + (i + 1), Text(Bungee, 16, TextAnchor.MiddleCenter), SoftBlue);
            if (Hit(card)) session.SetPlayerCount(i + 1);
        }

        private void DrawSlot(Rect card, int i, float t)
        {
            bool survival = IsSurvival;
            bool isMonster = survival && session.IsMonsterPlayer(i);
            bool bot = session.IsBotPlayer(i);
            //A linked player must be unlinked before their slot can become a bot.
            bool canBot = session.Mode.SupportsBots && !(session.PlayerCount == 1 && i == 0) && !(i > 0 && linked[i] && !bot);
            Color c = SlotColor(i);

            Fill(new Rect(card.x + 5f, card.y + 5f, card.width, card.height), DeepNavy);
            Block(card, isMonster ? MonsterCard : CardNavy, c, 4f, Color.clear, 0f);

            //Colored top strip with locker vents and the role tag.
            Rect band = new Rect(card.x + 4f, card.y + 4f, card.width - 8f, 36f);
            Fill(band, c);
            Label(new Rect(band.x + 10f, band.y, 40f, band.height), "P" + (i + 1), bandLabel, Ink);
            for (int v = 0; v < 3; v++) Fill(new Rect(band.x + 50f, band.y + 11f + v * 6f, 20f, 3f), WithAlpha(Ink, 0.35f));
            string role = survival ? (isMonster ? "MONSTER" : "SURVIVOR") : (bot ? "BOT" : "PLAYER");
            float tw = tinyBold.CalcSize(new GUIContent(role)).x + 12f;
            Rect tag = new Rect(band.xMax - 8f - tw, band.y + 8f, tw, 20f);
            Fill(tag, Ink);
            Label(tag, role, tinyBold, c);

            float x = card.x + 14f;
            float w = card.width - 28f;
            float y = band.yMax + 10f;

            //Skin preview with arrows.
            float frameH = survival ? 118f : 150f;
            Rect frame = new Rect(x, y, w, frameH);
            Fill(frame, DeepNavy);
            DashedOutline(frame, 2f, DashBlue);
            DrawSkinPreview(new Rect(frame.x + 36f, frame.y + 8f, frame.width - 72f, frameH - 34f), i, c, bot, t);
            var skins = session.Skins;
            string skinText = skins != null && skins.Count > 0 && skins.GetSkinIndex(i) >= 0
                ? "SKIN " + (skins.GetSkinIndex(i) + 1) + " / " + skins.Count
                : "NO SKIN";
            Label(new Rect(frame.x, frame.yMax - 22f, frame.width, 16f), skinText, Text(MonoFont, 11, TextAnchor.MiddleCenter), SoftBlue);
            if (skins != null && skins.Count > 1)
            {
                Rect prev = new Rect(frame.x + 4f, frame.center.y - 18f, 30f, 36f);
                Rect next = new Rect(frame.xMax - 34f, frame.center.y - 18f, 30f, 36f);
                Fill(prev, BoxNavy);
                Fill(next, BoxNavy);
                Label(prev, "<", arrowStyle, Color.white);
                Label(next, ">", arrowStyle, Color.white);
                if (Hit(prev)) CycleSkin(i, -1);
                if (Hit(next)) CycleSkin(i, 1);
            }
            y = frame.yMax + 6f;

            //One square per skin: yours is filled in your color, another player's is crossed out in theirs,
            //and an open square can be clicked to take that skin. No two players can hold the same skin.
            if (skins != null && skins.Count > 0)
            {
                int count = skins.Count;
                float size = Mathf.Min(16f, (w - (count - 1) * 4f) / count);
                float rowX = x + (w - (count * size + (count - 1) * 4f)) * 0.5f;
                for (int s = 0; s < count; s++)
                {
                    Rect sq = new Rect(rowX + s * (size + 4f), y, size, size);
                    int owner = ActiveOwner(s);
                    if (owner == i) Block(sq, c, Color.white, 2f, Color.clear, 0f);
                    else if (owner >= 0)
                    {
                        Fill(sq, WithAlpha(OwnerColor(owner), 0.4f));
                        Fill(new Rect(sq.x, sq.center.y - 1f, sq.width, 2f), DeepNavy);
                    }
                    else
                    {
                        if (Hover(sq)) Fill(sq, WithAlpha(Color.white, 0.25f));
                        Outline(sq, 2f, DashBlue);
                        if (Hit(sq)) AssignSkin(i, s);
                    }
                }
                y += size + 8f;
            }

            //Name box. Bots get a fixed name.
            float fieldH = survival ? 38f : 42f;
            Rect nameRect = new Rect(x, y, w, fieldH);
            if (bot)
            {
                Block(nameRect, Hex("#12284d"), EdgeBlue, 2f, Color.clear, 0f);
                Label(new Rect(nameRect.x + 10f, nameRect.y, nameRect.width - 20f, nameRect.height), "BOT " + (i + 1), Text(Bungee, 15), OffText);
            }
            else if (linked[i])
            {
                //Linked names come from the account and can't be typed over.
                Block(nameRect, Hex("#12284d"), c, 2f, Color.clear, 0f);
                Label(new Rect(nameRect.x + 10f, nameRect.y, nameRect.width - 44f, nameRect.height), AccountService.LinkedName(i), Text(Bungee, 15), Color.white);
                DrawChainIcon(new Rect(nameRect.xMax - 30f, nameRect.center.y - 6f, 20f, 12f), c);
            }
            else
            {
                string control = "ArcadeLobbyName" + i;
                bool focused = GUI.GetNameOfFocusedControl() == control;
                Block(nameRect, DeepNavy, focused ? c : DashBlue, 2f, Color.clear, 0f);
                GUI.SetNextControlName(control);
                string typed = GUI.TextField(new Rect(nameRect.x + 2f, nameRect.y + 2f, nameRect.width - 4f, nameRect.height - 4f), nameBuffers[i] ?? "", 12, field);
                if (typed != nameBuffers[i])
                {
                    nameBuffers[i] = typed.ToUpperInvariant();
                    session.SetPlayerName(i, nameBuffers[i]);
                }
            }
            y = nameRect.yMax + 8f;

            float segH = survival ? 34f : 38f;
            if (session.Mode.SupportsBots)
            {
                int pickBot = Segmented(new Rect(x, y, w, segH), "PLAYER", "BOT", bot ? 1 : 0, c, c, canBot);
                if (pickBot == 0 && bot) session.SetBotPlayer(i, false);
                if (pickBot == 1 && !bot && canBot) session.SetBotPlayer(i, true);
                y += segH + 8f;
            }
            if (survival)
            {
                int pickRole = Segmented(new Rect(x, y, w, segH), "SURVIVOR", "MONSTER", isMonster ? 1 : 0, SlotColor(i), Red, true);
                //SetMonsterPlayer switches the Monster on and off for that slot.
                if ((pickRole == 1 && !isMonster) || (pickRole == 0 && isMonster)) session.SetMonsterPlayer(i);
                y += segH + 8f;
            }
            //Account link sits at the bottom of the card. It only shows when Player 1 is logged in, and never for bots.
            if (signedIn && !bot) DrawLinkRow(new Rect(x, y, w, segH), i, c);
        }

        //Player 1 shows they are logged in. Players 2-4 click to link an account, or click again to unlink it.
        private void DrawLinkRow(Rect r, int i, Color c)
        {
            bool on = linked[i];
            bool playerOne = i == 0;
            bool hover = !playerOne && GUI.enabled && Hover(r);
            if (on) Block(r, hover ? Red : c, hover ? Red : c, 2f, Color.clear, 0f);
            else Block(r, DeepNavy, hover ? c : DashBlue, 2f, Color.clear, 0f);

            Color ink = on ? Ink : hover ? c : OffText;
            string text = playerOne ? "LOGGED IN" : on ? (hover ? "UNLINK" : "LINKED") : "LINK ACCOUNT";
            GUIStyle style = Text(Bungee, 12);
            float tw = style.CalcSize(new GUIContent(text)).x;
            float sx = r.center.x - (24f + 8f + tw) * 0.5f;
            DrawChainIcon(new Rect(sx, r.center.y - 7f, 24f, 14f), ink);
            Label(new Rect(sx + 32f, r.y, tw + 4f, r.height), text, style, ink);

            if (playerOne || !Hit(r) || AccountService.IsBusy) return;
            if (on) AccountService.UnlinkPlayer(i);
            else OpenLink(i);
        }

        //Two overlapping rings, the same chain shape the old lobby used.
        private static void DrawChainIcon(Rect r, Color c)
        {
            float d = r.height;
            RingShape(new Rect(r.x, r.y, d, d), c);
            RingShape(new Rect(r.xMax - d, r.y, d, d), c);
        }

        private void OpenLink(int slot)
        {
            linkingSlot = slot;
            linkUser = "";
            linkPass = "";
            linkStatus = "";
            //A focused box keeps showing its old text, so focus is dropped before moving to the username box.
            GUIUtility.keyboardControl = 0;
            focusLinkUser = true;
            linkOpenedFrame = Time.frameCount;
        }

        private void CloseLink()
        {
            linkingSlot = -1;
            linkPass = "";
            GUIUtility.keyboardControl = 0;
        }

        //Login popup for linking a player. Tab moves between the boxes, Enter links and Escape cancels.
        private void DrawLinkPopup(float ox)
        {
            int slot = linkingSlot;
            Color c = SlotColor(slot);
            bool busy = AccountService.IsBusy;

            //Dim the whole window, including any space above and below the fitted layout.
            Matrix4x4 fitted = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), WithAlpha(Ink, 0.7f));
            GUI.matrix = fitted;
            Rect box = new Rect(ox + LayoutWidth * 0.5f - 240f, 160f, 480f, 400f);
            Block(box, PanelNavy, Color.white, 4f, accent, 8f);

            Rect band = new Rect(box.x + 4f, box.y + 4f, box.width - 8f, 40f);
            Fill(band, c);
            Label(new Rect(band.x + 14f, band.y, 40f, band.height), "P" + (slot + 1), bandLabel, Ink);
            for (int v = 0; v < 3; v++) Fill(new Rect(band.x + 54f, band.y + 13f + v * 6f, 20f, 3f), WithAlpha(Ink, 0.35f));
            const string tagText = "ACCOUNT";
            float tagW = tinyBold.CalcSize(new GUIContent(tagText)).x + 12f;
            Rect tag = new Rect(band.xMax - 12f - tagW, band.y + 10f, tagW, 20f);
            Fill(tag, Ink);
            Label(tag, tagText, tinyBold, c);

            float x = box.x + 28f;
            float w = box.width - 56f;
            float y = band.yMax + 14f;
            Label(new Rect(x, y, w, 36f), "LINK PLAYER " + (slot + 1), Text(Bungee, 26), PaleBlue);
            y += 38f;
            Label(new Rect(x, y, w, 20f), "Log in so this player's stats are saved.", Text(MonoFont, 12), Soft);
            y += 28f;

            bool ready = Time.frameCount > linkOpenedFrame;
            Event e = Event.current;
            bool submit = ready && !busy && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (submit) e.Use();

            GUI.enabled = !busy;
            linkUser = LinkBox(new Rect(x, y + 20f, w, 42f), "USERNAME", LinkUserControl, linkUser, AccountService.UsernameLimit, false, c);
            y += 76f;
            linkPass = LinkBox(new Rect(x, y + 20f, w, 42f), "PASSWORD", LinkPassControl, linkPass, AccountService.PasswordLimit, true, c);
            y += 76f;
            if (focusLinkUser && ready)
            {
                GUI.FocusControl(LinkUserControl);
                focusLinkUser = false;
            }

            string status = busy ? "LINKING..." : linkStatus;
            Label(new Rect(x, y, w, 32f), status, Text(MonoFont, 12, TextAnchor.MiddleCenter, true), busy ? Tape : ErrorText);

            float bw = (w - 14f) * 0.5f;
            float by = box.yMax - 24f - 52f;
            if (LinkButton(new Rect(x, by, bw, 52f), "CANCEL", false)) CloseLink();
            if (LinkButton(new Rect(x + bw + 14f, by, bw, 52f), "LINK", true)) submit = true;
            GUI.enabled = true;
            if (submit) SubmitLink();
        }

        private string LinkBox(Rect box, string title, string control, string value, int limit, bool hidden, Color focusColor)
        {
            Label(new Rect(box.x, box.y - 20f, box.width, 16f), title, Text(MonoFont, 12), SoftBlue);
            Block(box, DeepNavy, GUI.GetNameOfFocusedControl() == control ? focusColor : DashBlue, 2f, Color.clear, 0f);
            Rect text = new Rect(box.x + 2f, box.y + 2f, box.width - 4f, box.height - 4f);
            GUI.SetNextControlName(control);
            return hidden ? GUI.PasswordField(text, value ?? "", '*', limit, monoField) : GUI.TextField(text, value ?? "", limit, monoField);
        }

        private bool LinkButton(Rect r, string text, bool primary)
        {
            Rect drawn = r;
            if (GUI.enabled && Hover(r)) { drawn.x -= 3f; drawn.y -= 3f; }
            if (primary) Block(drawn, accent, Ink, 4f, Red, 6f);
            else Block(drawn, CardNavy, Color.white, 3f, DeepNavy, 6f);
            Label(drawn, text, Text(Bungee, 18, TextAnchor.MiddleCenter), primary ? Ink : Color.white);
            return Hit(r);
        }

        private async void SubmitLink()
        {
            if (AccountService.IsBusy || linkingSlot < 0) return;
            int slot = linkingSlot;
            string username = linkUser.Trim();
            if (username.Length == 0 || linkPass.Length == 0)
            {
                linkStatus = "Enter your username and password.";
                return;
            }
            linkStatus = "";
            string error = await AccountService.LinkPlayerAsync(slot, username, linkPass);
            if (this == null) return;
            if (error == null)
            {
                if (linkingSlot == slot) CloseLink();
                return;
            }
            //Drop focus so the cleared password box shows empty.
            GUIUtility.keyboardControl = 0;
            linkPass = "";
            linkStatus = error;
        }

        //Two-option switch. Returns the clicked option, or -1.
        private static int Segmented(Rect r, string left, string right, int selected, Color leftOn, Color rightOn, bool rightEnabled)
        {
            Fill(r, DashBlue);
            Rect inner = new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f);
            Rect a = new Rect(inner.x, inner.y, inner.width * 0.5f, inner.height);
            Rect b = new Rect(a.xMax, inner.y, inner.width - a.width, inner.height);
            GUIStyle s = Text(Bungee, 12, TextAnchor.MiddleCenter);
            Fill(a, selected == 0 ? leftOn : DeepNavy);
            Fill(b, selected == 1 ? rightOn : DeepNavy);
            Label(a, left, s, selected == 0 ? Ink : OffText);
            Label(b, right, s, selected == 1 ? Ink : rightEnabled ? OffText : WithAlpha(OffText, 0.35f));
            if (Hit(a)) return 0;
            if (rightEnabled && Hit(b)) return 1;
            return -1;
        }

        //Shows the player's skin sprite, or a colored tile with their first letter when there is none.
        private void DrawSkinPreview(Rect box, int i, Color c, bool bot, float t)
        {
            float bob = Mathf.Sin((t + i * 0.3f) * Mathf.PI * 2f / 1.8f) * 2.5f - 2.5f;
            PlayerSkin skin = session.Skins != null ? session.Skins.GetPlayerSkin(i) : null;
            Sprite sprite = skin != null ? skin.front : null;
            if (sprite != null && sprite.texture != null)
            {
                Texture2D tex = sprite.texture;
                Rect tr = sprite.textureRect;
                float aspect = tr.width / Mathf.Max(1f, tr.height);
                float hgt = box.height;
                float wid = hgt * aspect;
                if (wid > box.width) { wid = box.width; hgt = wid / aspect; }
                Rect dest = new Rect(box.center.x - wid * 0.5f, box.center.y - hgt * 0.5f + bob, wid, hgt);
                GUI.DrawTextureWithTexCoords(dest, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
                return;
            }
            float size = Mathf.Min(64f, box.height - 6f);
            Rect tile = new Rect(box.center.x - size * 0.5f, box.center.y - size * 0.5f + bob, size, size);
            Block(tile, c, Color.white, 3f, Color.clear, 0f);
            string initial = bot ? "B" : (string.IsNullOrEmpty(nameBuffers[i]) ? "?" : nameBuffers[i].Substring(0, 1));
            Label(tile, initial, Text(Bungee, 30, TextAnchor.MiddleCenter), Ink);
        }

        //Moves to the next skin nobody else is using.
        private void CycleSkin(int player, int step)
        {
            var skins = session.Skins;
            if (skins == null || skins.Count == 0) return;
            int start = skins.GetSkinIndex(player);
            if (start < 0) start = step > 0 ? -1 : 0;
            for (int n = 1; n <= skins.Count; n++)
            {
                int candidate = ((start + step * n) % skins.Count + skins.Count) % skins.Count;
                int owner = ActiveOwner(candidate);
                if (owner >= 0 && owner != player) continue;
                if (AssignSkin(player, candidate)) return;
            }
        }

        //The player in the match who holds this skin, or -1. Slots not playing don't count.
        private int ActiveOwner(int skin)
        {
            int owner = session.Skins.GetOwner(skin);
            return owner >= 0 && owner < session.PlayerCount ? owner : -1;
        }

        private Color OwnerColor(int player)
        {
            return SlotColor(player);
        }

        //Gives the player a skin only when no one in the match has it. A slot that is not playing
        //is moved to another free skin first, so it never blocks a real player.
        private bool AssignSkin(int player, int skin)
        {
            var skins = session.Skins;
            int owner = skins.GetOwner(skin);
            if (owner >= 0 && owner != player)
            {
                if (owner < session.PlayerCount) return false;
                bool moved = false;
                for (int s = 0; s < skins.Count && !moved; s++)
                    if (s != skin && skins.GetOwner(s) < 0) moved = skins.TryAssign(owner, s);
                if (!moved) return false;
            }
            return skins.TryAssign(player, skin);
        }

        private void DrawBottomBar(Rect r)
        {
            string label = "START " + (IsSurvival ? "SURVIVAL" : "RACE");
            float bw = startStyle.CalcSize(new GUIContent(label)).x + 80f;
            Rect start = new Rect(r.xMax - bw, r.y, bw, 72f);
            Rect drawn = start;
            if (Hover(start)) { drawn.x -= 3f; drawn.y -= 3f; }
            Block(drawn, accent, Ink, 4f, Red, 6f);
            Label(drawn, label, startStyle, Ink);
            if (Hit(start)) StartMatch();

           
            Rect opt = new Rect(start.x - 18f - 190f, r.y + 8f, 190f, 56f);
            Rect optDrawn = opt;
            if (Hover(opt)) { optDrawn.x -= 3f; optDrawn.y -= 3f; }
            Block(optDrawn, PanelNavy, Color.white, 3f, Ink, 5f);
            Label(optDrawn, optionsOpen && customOpen ? "DONE" : optionsOpen ? "BACK" : "OPTIONS", Text(Bungee, 20, TextAnchor.MiddleCenter), Color.white);
            // From the Custom page this goes back to Options, the same as Escape.
            if (Hit(opt))
            {
                if (optionsOpen && customOpen) customOpen = false;
                else { optionsOpen = !optionsOpen; customOpen = false; }
            }



            string hint = !string.IsNullOrWhiteSpace(session.Status) ? session.Status
                : IsSurvival ? "Only one player can be the Monster. Leave everyone as SURVIVOR and the computer plays it."
                : "Use < and > on each card to pick a skin. Press Enter to start.";
            Label( new Rect(r.x, r.y, opt.x - r.x - 24f, r.height), hint, hintStyle, !string.IsNullOrWhiteSpace(session.Status) ? Red : Navy);
        }

        private string Summary()
        {
            int people = 0;
            int bots = 0;
            for (int i = 0; i < session.PlayerCount; i++)
            {
                if (session.IsBotPlayer(i)) bots++;
                else people++;
            }
            if (IsSurvival)
            {
                int monster = MonsterIndex();
                int survivors = session.PlayerCount - (monster >= 0 ? 1 : 0);
                return survivors + (survivors == 1 ? " SURVIVOR" : " SURVIVORS") + " · MONSTER: " + (monster >= 0 ? "P" + (monster + 1) : "AI");
            }
            return people + (people == 1 ? " PLAYER" : " PLAYERS") + (bots > 0 ? " · " + bots + (bots == 1 ? " BOT" : " BOTS") : "");
        }

        private int MonsterIndex()
        {
            for (int i = 0; i < session.PlayerCount; i++)
                if (session.IsMonsterPlayer(i)) return i;
            return -1;
        }

        private static void DashedOutline(Rect r, float t, Color c)
        {
            for (float d = 0f; d < r.width; d += 12f)
            {
                float len = Mathf.Min(7f, r.width - d);
                Fill(new Rect(r.x + d, r.y, len, t), c);
                Fill(new Rect(r.x + d, r.yMax - t, len, t), c);
            }
            for (float d = 0f; d < r.height; d += 12f)
            {
                float len = Mathf.Min(7f, r.height - d);
                Fill(new Rect(r.x, r.y + d, t, len), c);
                Fill(new Rect(r.xMax - t, r.y + d, t, len), c);
            }
        }

        private static void DrawFlag(Rect r, Color c)
        {
            float u = r.width / 30f;
            Fill(new Rect(r.x + 5f * u, r.y + 2f * u, 3f * u, 26f * u), c);
            TriangleRight(new Rect(r.x + 8f * u, r.y + 3f * u, 18f * u, 13f * u), c);
        }

        private static void DrawStopwatch(Rect r, Color c)
        {
            float u = r.width / 30f;
            RingShape(new Rect(r.x + 4f * u, r.y + 7f * u, 22f * u, 22f * u), c);
            Fill(new Rect(r.x + 11f * u, r.y + 1f * u, 8f * u, 3f * u), c);
            Fill(new Rect(r.x + 13.5f * u, r.y + 3f * u, 3f * u, 5f * u), c);
            Fill(new Rect(r.x + 14f * u, r.y + 12f * u, 2.4f * u, 7f * u), c);
        }

        private static void DrawMonsterIcon(Rect r, Color c)
        {
            float u = r.width / 26f;
            Circle(new Rect(r.x + 3f * u, r.y + 1f * u, 20f * u, 20f * u), c);
            Fill(new Rect(r.x + 3f * u, r.y + 11f * u, 20f * u, 10f * u), c);
            for (int i = 0; i < 4; i++) Fill(new Rect(r.x + (3f + i * 5f) * u, r.y + 21f * u, 3f * u, 4f * u), c);
            Fill(new Rect(r.x + 8f * u, r.y + 9f * u, 3f * u, 3f * u), Red);
            Fill(new Rect(r.x + 15f * u, r.y + 9f * u, 3f * u, 3f * u), Red);
        }
    }
}
