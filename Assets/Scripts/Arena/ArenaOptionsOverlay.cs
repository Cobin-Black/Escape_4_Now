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
            if (open) DrawPage(Screen.width / s);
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
    string[] heads = potato ? new[] { "35s ROUNDS", "25s ROUNDS", "15s ROUNDS" }
        : hill ? new[] { "50 POINTS · 5s RESPAWN", "100 POINTS · 10s RESPAWN", "150 POINTS · 15s RESPAWN" }
        : new[] { "", "", "" };
    string[] blurbs = potato
        ? new[] { "More time to pass the potato on before it explodes. A good pick for learning the arena.", "The standard rules. Keep the potato moving and don't be holding it when it goes off.", "The potato explodes fast. Every pass counts and there is almost no time to think." }
        : hill
        ? new[] { "A short race to the score and a quick respawn. Matches end fast and mistakes cost little.", "The standard rules. Hold the hill, score points, and win at the target score.", "A long fight to the score and a slow respawn. Holding the hill matters and mistakes hurt." }
        : new[] { "", "", "" };

    int level = ModeOptions.GetDifficulty();
    float gap = 20f;
    float cw = (panel.width - 56f - gap * 2f) / 3f;
    for (int i = 0; i < 3; i++)
    {
        Rect card = new Rect(x + i * (cw + gap), panel.y + 150f, cw, 160f);
        Rect drawn = card;
        if (Kit.Hover(card)) { drawn.x -= 2f; drawn.y -= 2f; }
        bool selected = i == level;
        Kit.Block(drawn, selected ? ArcadeLobbyScreen.DeepNavy : ArcadeLobbyScreen.CardNavy, selected ? Accent : ArcadeLobbyScreen.EdgeBlue, 4f, Color.clear, 0f);
        Kit.Label(new Rect(drawn.x + 18f, drawn.y + 14f, drawn.width - 36f, 30f), names[i], Kit.Text(Kit.Bungee, 24, TextAnchor.MiddleLeft), selected ? Accent : Color.white);
        Kit.Label(new Rect(drawn.x + 18f, drawn.y + 50f, drawn.width - 36f, 20f), heads[i], Kit.Text(Kit.MonoBoldFont, 13, TextAnchor.MiddleLeft), selected ? Accent : ArcadeLobbyScreen.SoftBlue);
        Kit.Label(new Rect(drawn.x + 18f, drawn.y + 80f, drawn.width - 36f, 70f), blurbs[i], Kit.Text(Kit.MonoFont, 13, TextAnchor.UpperLeft, true), Kit.Soft);
        if (Kit.Hit(card)) ModeOptions.SetDifficulty(i);
    }

    // Rules on the left, this computer's display options on the right (they used to be in the pause menu).
    float rulesWidth = (panel.width - 56f) * .6f;
    Rect rules = new Rect(x, panel.y + 330f, rulesWidth, 100f);
    Rect display = new Rect(rules.xMax + 20f, rules.y, panel.width - 56f - rulesWidth - 20f, 100f);
    Kit.Block(display, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
    Kit.Label(new Rect(display.x + 18f, display.y + 8f, 300f, 22f), "DISPLAY", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
    DisplayToggle(new Rect(display.x + 18f, display.y + 34f, display.width - 36f, 20f), "Show Event Tiles", ModeOptions.ShowEventTiles);
    Kit.Block(rules, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
    Kit.Label(new Rect(rules.x + 18f, rules.y + 10f, 300f, 24f), "RULES", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
    string ruleText = potato
        ? "Pass the potato before it explodes. Whoever is holding it when the timer ends is eliminated. Last player standing wins."
        : hill
        ? "Stay on the hill to score points. The hill moves every 30 seconds. The first player to the target score wins, and eliminated players respawn after a short delay."
        : "";
    Kit.Label(new Rect(rules.x + 18f, rules.y + 38f, rules.width - 36f, 56f), ruleText, Kit.Text(Kit.MonoFont, 13, TextAnchor.UpperLeft, true), Kit.Soft);

    Rect back = new Rect(x, panel.yMax - 84f, 190f, 56f);
    Rect backDrawn = back;
    if (Kit.Hover(back)) { backDrawn.x -= 2f; backDrawn.y -= 2f; }
    Kit.Block(backDrawn, ArcadeLobbyScreen.DeepNavy, Color.white, 3f, Kit.Ink, 4f);
    Kit.Label(backDrawn, "BACK", Kit.Text(Kit.Bungee, 20, TextAnchor.MiddleCenter), Color.white);
    if (Kit.Hit(back)) SetOpen(false);
}

        // One display option: a box that fills in when it's on, and its name. Saved on this computer.
        private static void DisplayToggle(Rect row, string label, string key)
        {
            bool on = ModeOptions.GetDisplay(key);
            Rect box = new Rect(row.x, row.center.y - 8f, 16f, 16f);
            Kit.Block(box, on ? Accent : ArcadeLobbyScreen.DeepNavy, Kit.Hover(row) ? Color.white : on ? Accent : ArcadeLobbyScreen.EdgeBlue, 2f, Color.clear, 0f);
            Kit.Label(new Rect(row.x + 26f, row.y, row.width - 26f, row.height), label, Kit.Text(Kit.MonoFont, 13, TextAnchor.MiddleLeft), on ? Color.white : ArcadeLobbyScreen.OffText);
            if (Kit.Hit(row)) ModeOptions.SetBool(key, !on);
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