using System.Collections.Generic;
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
        private static readonly Color Accent = new Color(0.212f, 0.945f, 0.804f);

        private ArenaLobbyView view;
        private ArenaMatch match;
        private bool open;
        // The Custom page, opened from the Custom card on the Options page.
        private bool customOpen;
        // The lobby's three panels, hidden while the Options page shows in their place.
        private readonly List<GameObject> hiddenPanels = new List<GameObject>();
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

        // True while the Options page is up, or on the frame it closed, so the lobby underneath
        // doesn't also use that same Escape / B press to go back to the main menu.
        public bool BlocksBack => open || closedFrame == Time.frameCount;
        private int closedFrame = -1;

        private void Update()
        {
            if (LobbyShowing) FitHint();
            if (!LobbyShowing && open) SetOpen(false);
            if (!open) return;
            // Escape, Select or East steps back: Custom page to Options, Options to the lobby.
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            bool back = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            foreach (var pad in UnityEngine.InputSystem.Gamepad.all)
                back |= pad.selectButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
            if (!back) return;
            if (customOpen) customOpen = false;
            else { SetOpen(false); closedFrame = Time.frameCount; }
        }

        // The page shows where the lobby's three panels were, the same as Race and Survival. The logo,
        // the hint and START stay, so the match can still be started from the Options page.
        private void SetOpen(bool value)
        {
            open = value;
            customOpen = false;
            ShowPanels();
            if (!value || view == null) return;
            Transform screen = view.transform.Find("Lobby Screen");
            if (screen == null) return;
            foreach (Transform child in screen)
            {
                // A piece whose bottom edge is inside the panel area belongs to a panel. The header ends
                // above it and the bottom bar below it, so those stay.
                if (!(child is RectTransform rect) || !child.gameObject.activeSelf) continue;
                float bottom = rect.offsetMin.y;
                if (bottom > -110f || bottom < -600f) continue;
                child.gameObject.SetActive(false);
                hiddenPanels.Add(child.gameObject);
            }
        }

        // Turns back on the panels this overlay hid while it was open.
        private void ShowPanels()
        {
            foreach (GameObject panel in hiddenPanels)
                if (panel != null) panel.SetActive(true);
            hiddenPanels.Clear();
        }

        // Never leave the lobby without its panels if this goes away while the page is up.
        private void OnDestroy() => ShowPanels();

        private void OnGUI()
        {
            if (!LobbyShowing) return;
            GUI.depth = -200;
            Matrix4x4 old = GUI.matrix;
            // Drawn in the lobby's own layout space, so the page covers its panels exactly.
            Rect area = ArcadeLobbyScreen.OptionsArea(ArcadeLobbyScreen.BeginLobbyLayout());
            if (open && customOpen) DrawCustomPage(area);
            else if (open) DrawPage(area);
            DrawButton(area);
            GUI.matrix = old;
        }

        // OPTIONS beside START. On the Options page it reads BACK, and on the Custom page DONE, like Race's.
        private void DrawButton(Rect area)
        {
            Rect start = StartRect(area);
            Rect opt = new Rect(start.x - 18f - 190f, start.y + 8f, 190f, 56f);
            Rect drawn = opt;
            if (Kit.Hover(opt)) { drawn.x -= 3f; drawn.y -= 3f; }
            Kit.Block(drawn, ArcadeLobbyScreen.PanelNavy, Color.white, 3f, Kit.Ink, 5f);
            Kit.Label(drawn, open && customOpen ? "DONE" : open ? "BACK" : "OPTIONS", Kit.Text(Kit.Bungee, 20, TextAnchor.MiddleCenter), Color.white);
            if (!Kit.Hit(opt)) return;
            if (open && customOpen) customOpen = false;
            else SetOpen(!open);
        }

        //The lobby's START button, found by its label.
        private Button FindStart()
        {
            foreach (Button b in view.GetComponentsInChildren<Button>(true))
            {
                Text t = b.GetComponentInChildren<Text>(true);
                if (t != null && t.text.ToUpperInvariant().StartsWith("START")) return b;
            }
            return null;
        }

        // The lobby's hint and error line end before OPTIONS, so long text wraps instead of running under the button.
        private void FitHint()
        {
            var screen = view.transform.Find("Lobby Screen") as RectTransform;
            Button start = FindStart();
            if (screen == null || start == null) return;
            ((RectTransform)start.transform).GetWorldCorners(corners);
            float right = screen.InverseTransformPoint(corners[0]).x - screen.rect.xMin - 18f - 190f - 24f;
            foreach (string line in new[] { "Setup Hint", "Setup Error" })
                if (screen.Find(line) is RectTransform hint && hint.offsetMax.x > right)
                    hint.offsetMax = new Vector2(right, hint.offsetMax.y);
        }

        //Finds the lobby's START button on screen and returns its rectangle in the lobby's layout space.
        private Rect StartRect(Rect area)
        {
            Button start = FindStart();
            if (start == null) return new Rect(area.xMax - 483f, 612f, 483f, 72f);
            Canvas canvas = start.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            ((RectTransform)start.transform).GetWorldCorners(corners);
            Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            Matrix4x4 toLayout = GUI.matrix.inverse;
            Vector3 min = toLayout.MultiplyPoint3x4(new Vector3(bl.x, Screen.height - tr.y));
            Vector3 max = toLayout.MultiplyPoint3x4(new Vector3(tr.x, Screen.height - bl.y));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The Options page, laid out like Race's: the difficulty cards, then the rules.
        private void DrawPage(Rect r)
        {
            Kit.Block(r, ArcadeLobbyScreen.PanelNavy, Color.white, 3f, Kit.Ink, 6f);
            Kit.Label(new Rect(r.x + 28f, r.y + 18f, 600f, 44f), "OPTIONS", Kit.Text(Kit.Bungee, 34, TextAnchor.MiddleLeft), Color.white);
            Kit.Label(new Rect(r.x + 28f, r.y + 84f, 500f, 30f), "DIFFICULTY", Kit.Text(Kit.Bungee, 22, TextAnchor.MiddleLeft), Color.white);
            Kit.Label(new Rect(r.x + 28f, r.y + 116f, 800f, 26f), OptionsText.DifficultyIntro, Kit.Text(Kit.MonoFont, 14, TextAnchor.MiddleLeft), ArcadeLobbyScreen.OffText);

            bool potato = match is HotPotatoController;
            bool hill = match is KingOfTheHillController;
            string[] names = { "EASY", "NORMAL", "HARD" };
            // Read the numbers from the mode's Inspector values, the same ones the match uses.
            string[] heads = new string[3];
            for (int n = 0; n < 3; n++) heads[n] = CardHeading(n);
            // The card and rules wording is shared with the online Options page.
            var textMode = potato ? OptionsText.Mode.Potato : OptionsText.Mode.Hill;

            int level = ModeOptions.GetDifficulty();
            // A fourth card, Custom, opens this mode's own Custom page.
            CustomMatchRules custom = LocalCustom;
            bool customOn = custom != null && custom.enabled;
            int cards = custom != null ? 4 : 3;
            float gap = 20f;
            float cw = (r.width - 56f - gap * (cards - 1)) / cards;
            for (int i = 0; i < cards; i++)
            {
                Rect card = new Rect(r.x + 28f + i * (cw + gap), r.y + 160f, cw, 170f);
                Rect drawn = card;
                if (Kit.Hover(card)) { drawn.x -= 2f; drawn.y -= 2f; }
                bool isCustom = i == 3;
                bool selected = isCustom ? customOn : !customOn && i == level;
                string head = isCustom ? OptionsText.CustomHeading(custom) : heads[i];
                string blurb = isCustom ? OptionsText.CustomSummary(custom) : OptionsText.DifficultyBlurb(textMode, i);
                Kit.Block(drawn, selected ? ArcadeLobbyScreen.DeepNavy : ArcadeLobbyScreen.CardNavy, selected ? Accent : ArcadeLobbyScreen.EdgeBlue, 4f, Color.clear, 0f);
                Kit.Label(new Rect(drawn.x + 18f, drawn.y + 14f, drawn.width - 36f, 30f), isCustom ? "CUSTOM" : names[i], Kit.Text(Kit.Bungee, 24, TextAnchor.MiddleLeft), selected ? Accent : Color.white);
                Kit.Label(new Rect(drawn.x + 18f, drawn.y + 50f, drawn.width - 36f, 20f), head, Kit.Text(Kit.MonoBoldFont, 13, TextAnchor.MiddleLeft), selected ? Accent : ArcadeLobbyScreen.SoftBlue);
                Kit.Label(new Rect(drawn.x + 18f, drawn.y + 80f, drawn.width - 36f, 80f), blurb, Kit.Text(Kit.MonoFont, 13, TextAnchor.UpperLeft, true), Kit.Soft);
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
            Rect rules = new Rect(r.x + 28f, r.y + 350f, r.width - 56f, 100f);
            Kit.Block(rules, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
            Kit.Label(new Rect(rules.x + 18f, rules.y + 10f, 300f, 24f), "RULES", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
            string ruleText = potato || hill
                ? OptionsText.Rules(textMode, hill ? ((KingOfTheHillController)match).HillSeconds : 0f, custom)
                : "";
            Kit.Label(new Rect(rules.x + 18f, rules.y + 38f, rules.width - 36f, 56f), ruleText, Kit.Text(Kit.MonoFont, 13, TextAnchor.UpperLeft, true), Kit.Soft);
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
        private void DrawCustomPage(Rect r)
        {
            CustomMatchRules rules = LocalCustom;
            if (rules == null) { customOpen = false; return; }
            Kit.Block(r, ArcadeLobbyScreen.PanelNavy, Color.white, 3f, Kit.Ink, 6f);
            Kit.Label(new Rect(r.x + 28f, r.y + 18f, 800f, 44f), OptionsText.CustomTitle(rules), Kit.Text(Kit.Bungee, 34, TextAnchor.MiddleLeft), Color.white);
            Kit.Label(new Rect(r.x + 28f, r.y + 64f, 1000f, 26f), OptionsText.CustomIntro(rules), Kit.Text(Kit.MonoFont, 14, TextAnchor.MiddleLeft), ArcadeLobbyScreen.OffText);

            // The same box heights as Race's Custom page. The left box is as wide as Race's third box.
            float top = r.y + 104f;
            float height = r.height - 104f - 24f;
            Rect left = new Rect(r.x + 28f, top, 340f, height);
            Rect events = new Rect(left.xMax + 20f, top, r.xMax - 28f - left.xMax - 20f, height);

            bool changed = rules is HillCustomRules hillRules ? DrawWinBox(left, hillRules) : DrawRoundBox(left, (PotatoCustomRules)rules);
            changed |= CustomRulesGui.EventPicker(events, rules, Accent);
            if (changed) { rules.Clamp(); SaveLocalCustom(); }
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
            // One stepper changes the timer or the target score, whichever way of winning is picked.
            Rect stepRect = new Rect(win.x + 18f, win.y + 96f, win.width - 36f, 44f);
            bool canDown = rules.winByTime ? rules.timerSeconds > CustomMatchRules.MinTimerSeconds : rules.scoreToWin > HillCustomRules.MinScore;
            bool canUp = rules.winByTime ? rules.timerSeconds < rules.MaxTimerSeconds : rules.scoreToWin < HillCustomRules.MaxScore;
            int step = CustomRulesGui.Stepper(stepRect, OptionsText.WinValue(rules), canDown, canUp, Accent);
            if (step != 0)
            {
                if (rules.winByTime) rules.timerSeconds += step * CustomMatchRules.TimerStep;
                else rules.scoreToWin += step * HillCustomRules.ScoreStep;
                changed = true;
            }
            int normalScore = match is KingOfTheHillController hill ? hill.ScoreToWinFor(1) : -1;
            float normalHill = match is KingOfTheHillController hillMatch ? hillMatch.NormalHillSeconds : -1f;
            // The note is measured so the HILL MOVES EVERY section always starts below it, never on top of it.
            GUIStyle noteStyle = Kit.Text(Kit.MonoFont, 11, TextAnchor.UpperLeft, true);
            string winNote = OptionsText.WinNote(rules, normalScore);
            float noteHeight = noteStyle.CalcHeight(new GUIContent(winNote), win.width - 36f);
            Kit.Label(new Rect(win.x + 18f, win.y + 148f, win.width - 36f, noteHeight), winNote, noteStyle, Kit.Soft);

            // How often the hill moves to a new spot.
            float hillTop = Mathf.Max(148f + noteHeight + 10f, 236f);
            Kit.Label(new Rect(win.x + 18f, win.y + hillTop, 260f, 20f), "HILL MOVES EVERY", Kit.Text(Kit.Bungee, 14, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
            int hillStep = CustomRulesGui.Stepper(new Rect(win.x + 18f, win.y + hillTop + 24f, win.width - 36f, 36f), OptionsText.HillMoveValue(rules),
                rules.hillSeconds > HillCustomRules.MinHillSeconds, rules.hillSeconds < HillCustomRules.MaxHillSeconds, Accent);
            if (hillStep != 0) { rules.hillSeconds += hillStep * HillCustomRules.HillStep; changed = true; }
            Kit.Label(new Rect(win.x + 18f, win.y + hillTop + 64f, win.width - 36f, Mathf.Max(20f, win.height - hillTop - 66f)),
                OptionsText.HillMoveNote(normalHill), Kit.Text(Kit.MonoFont, 11, TextAnchor.UpperLeft, true), Kit.Soft);
            return changed;
        }

        // Hot Potato's left box: how many seconds the potato lasts each round. Returns true when it changed.
        private bool DrawRoundBox(Rect box, PotatoCustomRules rules)
        {
            Kit.Block(box, ArcadeLobbyScreen.BoxNavy, ArcadeLobbyScreen.EdgeBlue, 3f, Color.clear, 0f);
            Kit.Label(new Rect(box.x + 18f, box.y + 12f, 260f, 22f), "POTATO TIMER", Kit.Text(Kit.Bungee, 16, TextAnchor.MiddleLeft), ArcadeLobbyScreen.PaleBlue);
            int step = CustomRulesGui.Stepper(new Rect(box.x + 18f, box.y + 44f, box.width - 36f, 44f), OptionsText.RoundValue(rules),
                rules.roundSeconds > PotatoCustomRules.MinRoundSeconds, rules.roundSeconds < PotatoCustomRules.MaxRoundSeconds, Accent);
            if (step != 0) rules.roundSeconds += step * PotatoCustomRules.RoundStep;
            float normal = match is HotPotatoController potato ? potato.RoundSecondsFor(1) : -1f;
            Kit.Label(new Rect(box.x + 18f, box.y + 100f, box.width - 36f, box.height - 108f),
                OptionsText.RoundNote(normal), Kit.Text(Kit.MonoFont, 12, TextAnchor.UpperLeft, true), Kit.Soft);
            return step != 0;
        }

        // The text at the top of a difficulty card, like "35s ROUNDS".
        public string CardHeading(int level)
        {
            if (match is HotPotatoController potato) return OptionsText.PotatoHeading(potato.RoundSecondsFor(level));
            if (match is KingOfTheHillController hill) return OptionsText.HillHeading(hill.ScoreToWinFor(level), hill.RespawnSecondsFor(level));
            return "";
        }
    }
}
