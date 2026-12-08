using Escape4Now.GameModes;
using Escape4Now.Menus;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Kit = Escape4Now.Menus.ArcadeMenuKit;

namespace Escape4Now.Arena
{
    //Adds an OPTIONS button next to START on the Hot Potato and King of the Hill setup screen.
    //It draws over the saved lobby, so no scene file or editor script has to change.
    public sealed class ArenaOptionsOverlay : MonoBehaviour
    {
        private static readonly Color Background = new Color(0.663f, 0.863f, 1f);
        private static readonly Color Accent = new Color(0.212f, 0.945f, 0.804f);

        private ArenaLobbyView view;
        private ArenaMatch match;
        private CanvasGroup lobbyGroup;
        private bool open;
        // The Custom page, opened from the Custom card on the Options page.
        private bool customOpen;
        private bool savedInteractable;
        private bool savedBlocks;
        private readonly Vector3[] corners = new Vector3[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var found = FindFirstObjectByType<ArenaLobbyView>(FindObjectsInactive.Include);
            if (found == null || FindFirstObjectByType<ArenaOptionsOverlay>() != null) return;
            var overlay = new GameObject("Arena Options").AddComponent<ArenaOptionsOverlay>();
            overlay.view = found;
            overlay.match = FindFirstObjectByType<ArenaMatch>(FindObjectsInactive.Include);
        }

        private bool LobbyShowing => view != null && view.gameObject.activeInHierarchy;

        private void Update()
        {
            if (!LobbyShowing && open) SetOpen(false);
        }

        //While the Options page is up, the lobby underneath can't be clicked or started by keyboard.
        private void SetOpen(bool value)
        {
            open = value;
            customOpen = false;
            if (view == null) return;
            if (lobbyGroup == null && !view.TryGetComponent(out lobbyGroup))
                lobbyGroup = view.gameObject.AddComponent<CanvasGroup>();
            if (value)
            {
                savedInteractable = lobbyGroup.interactable;
                savedBlocks = lobbyGroup.blocksRaycasts;
                lobbyGroup.interactable = false;
                lobbyGroup.blocksRaycasts = false;
            }
            else
            {
                lobbyGroup.interactable = savedInteractable;
                lobbyGroup.blocksRaycasts = savedBlocks;
            }
        }

        private void OnGUI()
        {
            if (!LobbyShowing) return;
            GUI.depth = -200;
            float s = Screen.height / 720f;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (open && customOpen) DrawCustomPage(Screen.width / s);
            else if (open) DrawPage(Screen.width / s);
            else DrawButton(s);
            GUI.matrix = old;
        }

        private void DrawButton(float s)
        {
            Rect start = StartRect(s);
            Rect opt = new Rect(start.x - 14f - 150f, start.y, 150f, start.height);
            Rect drawn = opt;
            if (Kit.Hover(opt)) { drawn.x -= 2f; drawn.y -= 2f; }
            Kit.Block(drawn, ArcadeLobbyScreen.PanelNavy, Color.white, 3f, Kit.Ink, 4f);
            Kit.Label(drawn, "OPTIONS", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleCenter), Color.white);
            if (Kit.Hit(opt)) SetOpen(true);
        }

        //Finds the lobby's START button on screen and returns its rectangle in the 720-high drawing space.
        private Rect StartRect(float s)
        {
            Button start = null;
            foreach (Button b in view.GetComponentsInChildren<Button>(true))
            {
                Text t = b.GetComponentInChildren<Text>(true);
                if (t != null && t.text.ToUpperInvariant().StartsWith("START")) { start = b; break; }
            }
            if (start == null) return new Rect(Screen.width / s - 300f, 580f, 250f, 56f);
            Canvas canvas = start.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            ((RectTransform)start.transform).GetWorldCorners(corners);
            Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return new Rect(bl.x / s, (Screen.height - tr.y) / s, (tr.x - bl.x) / s, (tr.y - bl.y) / s);
        }

        private void DrawPage(float w)
{
    Kit.Fill(new Rect(0f, 0f, w, 720f), Background);
    Rect panel = new Rect(56f, 90f, w - 112f, 540f);
    Kit.Block(panel, ArcadeLobbyScreen.PanelNavy, Color.white, 4f, ArcadeLobbyScreen.CardNavy, 8f);
    Kit.Label(new Rect(panel.x + 28f, panel.y + 18f, 700f, 44f), "OPTIONS", Kit.Text(Kit.Bungee, 34, TextAnchor.MiddleLeft), Color.white);

    float x = panel.x + 28f;
    Kit.Label(new Rect(x, panel.y + 78f, 500f, 30f), "DIFFICULTY", Kit.Text(Kit.Bungee, 22, TextAnchor.MiddleLeft), Color.white);
    Kit.Label(new Rect(x, panel.y + 110f, 800f, 26f), "Pick how tough the match is. Normal keeps the standard rules.", Kit.Text(Kit.MonoFont, 14, TextAnchor.MiddleLeft), ArcadeLobbyScreen.OffText);

    bool potato = match is HotPotatoController;
    bool hill = match is KingOfTheHillController;
    string[] names = { "EASY", "NORMAL", "HARD" };
    // Read the numbers from the mode's Inspector values, the same ones the match uses.
    string[] heads = new string[3];
    for (int n = 0; n < 3; n++) heads[n] = CardHeading(n);
    string[] blurbs = potato
        ? new[] { "More time to pass the potato on before it explodes. A good pick for learning the arena.", "The standard rules. Keep the potato moving and don't be holding it when it goes off.", "The potato explodes fast. Every pass counts and there is almost no time to think." }
        : hill
        ? new[] { "A short race to the score and a quick respawn. Matches end fast and mistakes cost little.", "The standard rules. Hold the hill, score points, and win at the target score.", "A long fight to the score and a slow respawn. Holding the hill matters and mistakes hurt." }
        : new[] { "", "", "" };

    int level = ModeOptions.GetDifficulty();
    // A fourth card, Custom, opens this mode's own Custom page.
    CustomMatchRules custom = LocalCustom;
    bool customOn = custom != null && custom.enabled;
    int cards = custom != null ? 4 : 3;
    float gap = 20f;
    float cw = (panel.width - 56f - gap * (cards - 1)) / cards;
    for (int i = 0; i < cards; i++)
    {
        Rect card = new Rect(x + i * (cw + gap), panel.y + 150f, cw, 160f);
        Rect drawn = card;
        if (Kit.Hover(card)) { drawn.x -= 2f; drawn.y -= 2f; }
        bool isCustom = i == 3;
        bool selected = isCustom ? customOn : !customOn && i == level;
        string head = !isCustom ? heads[i] : custom is HillCustomRules hillRules ? hillRules.WinSummary : ((PotatoCustomRules)custom).RoundSummary;
        string blurb = isCustom
            ? custom.EventTarget + (custom.EventTarget == 1 ? " event" : " events")
                + (hill ? ". Pick it to choose your own events and how the match is won." : ". Pick it to choose your own events and how long the potato lasts.")
            : blurbs[i];
        Kit.Block(drawn, selected ? ArcadeLobbyScreen.DeepNavy : ArcadeLobbyScreen.CardNavy, selected ? Accent : ArcadeLobbyScreen.EdgeBlue, 4f, Color.clear, 0f);
        Kit.Label(new Rect(drawn.x + 18f, drawn.y + 14f, drawn.width - 36f, 30f), isCustom ? "CUSTOM" : names[i], Kit.Text(Kit.Bungee, 24, TextAnchor.MiddleLeft), selected ? Accent : Color.white);
        Kit.Label(new Rect(drawn.x + 18f, drawn.y + 50f, drawn.width - 36f, 20f), head, Kit.Text(Kit.MonoBoldFont, 13, TextAnchor.MiddleLeft), selected ? Accent : ArcadeLobbyScreen.SoftBlue);
        Kit.Label(new Rect(drawn.x + 18f, drawn.y + 80f, drawn.width - 36f, 70f), blurb, Kit.Text(Kit.MonoFont, 13, TextAnchor.UpperLeft, true), Kit.Soft);
        if (!Kit.Hit(card)) continue;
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
            if (customOn) { custom.enabled = false; SaveLocalCustom(); }
        }
    }

    // King of the Hill and Hot Potato have no display options, so the rules use the full width.
    Rect rules = new Rect(x, panel.y + 330f, panel.width - 56f, 100f);
    Kit.Block(rules, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
    Kit.Label(new Rect(rules.x + 18f, rules.y + 8f, 300f, 22f), "RULES", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
    string ruleText = potato
        ? "Pass the potato before it explodes. Whoever is holding it when the timer ends is eliminated. Last player standing wins."
        : hill
        ? "Stay on the hill to score points. The hill moves every " + ((KingOfTheHillController)match).HillSeconds.ToString("0.#")
            + (customOn && custom is HillCustomRules { winByTime: true }
                ? " seconds. Whoever has the most points when the timer runs out wins. A tie goes to overtime, and eliminated players respawn after a short delay."
                : " seconds. The first player to the target score wins, and eliminated players respawn after a short delay.")
        : "";
    Kit.Label(new Rect(rules.x + 18f, rules.y + 32f, rules.width - 36f, 64f), ruleText, Kit.Text(Kit.MonoFont, 13, TextAnchor.UpperLeft, true), Kit.Soft);

    Rect back = new Rect(x, panel.yMax - 84f, 190f, 56f);
    Rect backDrawn = back;
    if (Kit.Hover(back)) { backDrawn.x -= 2f; backDrawn.y -= 2f; }
    Kit.Block(backDrawn, ArcadeLobbyScreen.DeepNavy, Color.white, 3f, Kit.Ink, 4f);
    Kit.Label(backDrawn, "BACK", Kit.Text(Kit.Bungee, 20, TextAnchor.MiddleCenter), Color.white);
    if (Kit.Hit(back)) SetOpen(false);
}

        // This mode's saved Custom rules: Custom King of the Hill or Custom Hot Potato. Null for any other mode.
        private CustomMatchRules LocalCustom => match is KingOfTheHillController ? HillCustomRules.Local
            : match is HotPotatoController ? PotatoCustomRules.Local : (CustomMatchRules)null;

        private void SaveLocalCustom()
        {
            if (match is KingOfTheHillController) HillCustomRules.SaveLocal();
            else if (match is HotPotatoController) PotatoCustomRules.SaveLocal();
        }

        // The Custom page: the mode's own box on the left (how to win, or the potato timer), the events on the right.
        // Every change is saved straight away, so the next match and the next time the game opens use it.
        private void DrawCustomPage(float w)
        {
            CustomMatchRules rules = LocalCustom;
            if (rules == null) { customOpen = false; return; }
            bool potato = rules is PotatoCustomRules;
            Kit.Fill(new Rect(0f, 0f, w, 720f), Background);
            Rect panel = new Rect(56f, 90f, w - 112f, 540f);
            Kit.Block(panel, ArcadeLobbyScreen.PanelNavy, Color.white, 4f, ArcadeLobbyScreen.CardNavy, 8f);
            Kit.Label(new Rect(panel.x + 28f, panel.y + 18f, 800f, 44f), potato ? "CUSTOM HOT POTATO" : "CUSTOM KING OF THE HILL", Kit.Text(Kit.Bungee, 34, TextAnchor.MiddleLeft), Color.white);
            Kit.Label(new Rect(panel.x + 28f, panel.y + 64f, 1000f, 26f),
                potato ? "Set up your own match: how long the potato lasts and which auditorium events can happen."
                    : "Set up your own match: how it is won and which gym events can happen.",
                Kit.Text(Kit.MonoFont, 14, TextAnchor.MiddleLeft), ArcadeLobbyScreen.OffText);

            float top = panel.y + 104f;
            float height = panel.height - 104f - 100f;
            Rect left = new Rect(panel.x + 28f, top, 320f, height);
            Rect events = new Rect(left.xMax + 20f, top, panel.xMax - 28f - left.xMax - 20f, height);

            bool changed = rules is HillCustomRules hillRules ? DrawWinBox(left, hillRules) : DrawRoundBox(left, (PotatoCustomRules)rules);
            changed |= CustomRulesGui.EventPicker(events, rules, Accent);
            if (changed) { rules.Clamp(); SaveLocalCustom(); }

            // DONE goes back to the Options page, where the Custom card shows the new choices.
            Rect back = new Rect(panel.x + 28f, panel.yMax - 84f, 190f, 56f);
            Rect backDrawn = back;
            if (Kit.Hover(back)) { backDrawn.x -= 2f; backDrawn.y -= 2f; }
            Kit.Block(backDrawn, ArcadeLobbyScreen.DeepNavy, Color.white, 3f, Kit.Ink, 4f);
            Kit.Label(backDrawn, "DONE", Kit.Text(Kit.Bungee, 20, TextAnchor.MiddleCenter), Color.white);
            if (Kit.Hit(back)) customOpen = false;
        }

        // King of the Hill's left box: first to a score, or the most points when the timer runs out.
        // Returns true when anything changed.
        private bool DrawWinBox(Rect win, HillCustomRules rules)
        {
            bool changed = false;
            Kit.Block(win, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
            Kit.Label(new Rect(win.x + 18f, win.y + 12f, 260f, 22f), "HOW TO WIN", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
            int mode = CustomRulesGui.Choice(new Rect(win.x + 18f, win.y + 44f, win.width - 36f, 36f), new[] { "POINTS", "TIME" }, rules.winByTime ? 1 : 0, Accent);
            if ((mode == 1) != rules.winByTime) { rules.winByTime = mode == 1; changed = true; }
            Rect stepRect = new Rect(win.x + 18f, win.y + 96f, win.width - 36f, 44f);
            string help;
            if (rules.winByTime)
            {
                int step = CustomRulesGui.Stepper(stepRect, HillCustomRules.Clock(rules.timerSeconds),
                    rules.timerSeconds > CustomMatchRules.MinTimerSeconds, rules.timerSeconds < rules.MaxTimerSeconds, Accent);
                if (step != 0) { rules.timerSeconds += step * CustomMatchRules.TimerStep; changed = true; }
                help = "Whoever has the most points when the timer runs out wins. If the top players are tied, overtime goes on until one of them scores.\n\n"
                    + "From " + HillCustomRules.Clock(CustomMatchRules.MinTimerSeconds) + " to " + HillCustomRules.Clock(rules.MaxTimerSeconds) + ", in " + CustomMatchRules.TimerStep + " second steps.";
            }
            else
            {
                int step = CustomRulesGui.Stepper(stepRect, rules.scoreToWin + " PTS",
                    rules.scoreToWin > HillCustomRules.MinScore, rules.scoreToWin < HillCustomRules.MaxScore, Accent);
                if (step != 0) { rules.scoreToWin += step * HillCustomRules.ScoreStep; changed = true; }
                help = "The first player to this score wins.\n\nFrom " + HillCustomRules.MinScore + " to " + HillCustomRules.MaxScore + ", in steps of " + HillCustomRules.ScoreStep + "."
                    + (match is KingOfTheHillController hill ? " Normal is " + hill.ScoreToWinFor(1) + "." : "");
            }
            Kit.Label(new Rect(win.x + 18f, win.y + 152f, win.width - 36f, win.height - 160f),
                help + "\n\nPlayers respawn as quickly as on Normal.", Kit.Text(Kit.MonoFont, 12, TextAnchor.UpperLeft, true), Kit.Soft);
            return changed;
        }

        // Hot Potato's left box: how many seconds the potato lasts each round. Returns true when it changed.
        private bool DrawRoundBox(Rect box, PotatoCustomRules rules)
        {
            Kit.Block(box, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
            Kit.Label(new Rect(box.x + 18f, box.y + 12f, 260f, 22f), "POTATO TIMER", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
            int step = CustomRulesGui.Stepper(new Rect(box.x + 18f, box.y + 44f, box.width - 36f, 44f), rules.roundSeconds + "s",
                rules.roundSeconds > PotatoCustomRules.MinRoundSeconds, rules.roundSeconds < PotatoCustomRules.MaxRoundSeconds, Accent);
            if (step != 0) rules.roundSeconds += step * PotatoCustomRules.RoundStep;
            Kit.Label(new Rect(box.x + 18f, box.y + 100f, box.width - 36f, box.height - 108f),
                "How long the potato lasts each round before it explodes. Whoever is holding it then is eliminated.\n\n"
                + "From " + PotatoCustomRules.MinRoundSeconds + " to " + PotatoCustomRules.MaxRoundSeconds + " seconds, in steps of " + PotatoCustomRules.RoundStep + "."
                + (match is HotPotatoController potato ? " Normal is " + potato.RoundSecondsFor(1).ToString("0.#") + "." : ""),
                Kit.Text(Kit.MonoFont, 12, TextAnchor.UpperLeft, true), Kit.Soft);
            return step != 0;
        }

        // The text at the top of a difficulty card, like "35s ROUNDS".
        public string CardHeading(int level)
        {
            if (match is HotPotatoController potato) return potato.RoundSecondsFor(level).ToString("0.#") + "s ROUNDS";
            if (match is KingOfTheHillController hill)
                return hill.ScoreToWinFor(level) + " POINTS · " + hill.RespawnSecondsFor(level).ToString("0.#") + "s RESPAWN";
            return "";
        }

        private int OptionChoice(Rect row, string label, string note, string[] names, int selected)
        {
            Kit.Label(new Rect(row.x, row.y, 420f, 26f), label, Kit.Text(Kit.Bungee, 18), Color.white);
            Kit.Label(new Rect(row.x, row.y + 28f, 560f, 20f), note, Kit.Text(Kit.MonoFont, 12), ArcadeLobbyScreen.SoftBlue);
            float bw = 120f;
            int picked = selected;
            for (int n = 0; n < names.Length; n++)
            {
                Rect b = new Rect(row.xMax - (names.Length - n) * (bw + 10f) + 10f, row.y + 4f, bw, 44f);
                bool on = n == selected;
                Kit.Block(b, on ? Accent : ArcadeLobbyScreen.DeepNavy, on ? Kit.Ink : ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
                Kit.Label(b, names[n], Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleCenter), on ? Kit.Ink : ArcadeLobbyScreen.OffText);
                if (Kit.Hit(b)) picked = n;
            }
            return picked;
        }
    }
}