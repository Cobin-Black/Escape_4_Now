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
            Kit.Label(new Rect(panel.x + 28f, panel.y + 24f, 700f, 44f), "OPTIONS", Kit.Text(Kit.Bungee, 32), Color.white);

            float x = panel.x + 28f;
            float rowW = panel.width - 56f;
            float y = panel.y + 100f;
            int level = ModeOptions.GetDifficulty();
            int picked = OptionChoice(new Rect(x, y, rowW, 52f), "DIFFICULTY", "Easier or harder matches. Normal keeps the standard rules.", new[] { "EASY", "NORMAL", "HARD" }, level);
            if (picked != level) ModeOptions.SetDifficulty(picked);

            string note = match is HotPotatoController ? "Hot Potato: round timer 35s on Easy, 15s on Hard."
                : match is KingOfTheHillController ? "Free For All: points to win 50 on Easy, 150 on Hard. Respawn 5s on Easy, 15s on Hard."
                : "";
            Kit.Label(new Rect(x, y + 90f, rowW, 80f), note, Kit.Text(Kit.MonoFont, 14, TextAnchor.UpperLeft, true), ArcadeLobbyScreen.SoftBlue);

            Rect back = new Rect(x, panel.yMax - 84f, 190f, 56f);
            Rect drawn = back;
            if (Kit.Hover(back)) { drawn.x -= 2f; drawn.y -= 2f; }
            Kit.Block(drawn, ArcadeLobbyScreen.DeepNavy, Color.white, 3f, Kit.Ink, 4f);
            Kit.Label(drawn, "BACK", Kit.Text(Kit.Bungee, 20, TextAnchor.MiddleCenter), Color.white);
            if (Kit.Hit(back)) SetOpen(false);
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