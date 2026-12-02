// The Options page in online lobbies: the host picks difficulty and display options for the whole room.

using System.Collections.Generic;
using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Menus;
using Escape4Now.TurnSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Escape4Now.Multiplayer.RelayTesting
{
    // Difficulty presentation only. The room validates changes and the existing modes apply the rules.
    public sealed class OnlineModeOptionsView : MonoBehaviour
    {
        [SerializeField] private string[] difficultyNames = { "EASY", "NORMAL", "HARD" };
        [SerializeField] private string optionsTitle = "MATCH OPTIONS";
        [SerializeField] private string hostNote = "The host chooses the difficulty and display options. Changing them clears everyone's Ready choice.";
        [SerializeField] private string guestNote = "The host controls these options. They apply to everyone in the room.";
        private OnlineRaceSession session;
        private CanvasGroup controls;
        private GameObject modal;
        private Button options, close;
        private Text buttonLabel, note;
        private readonly Button[] choices = new Button[3];
        private readonly Image[] borders = new Image[3];
        private bool savedInteractable, savedRaycasts;
        // The room's display options. Like difficulty, the host picks them so everyone sees the same help.
        private readonly List<(string key, Button button, Image box, Text label)> displayRows = new List<(string, Button, Image, Text)>();
        // True while the Options page is showing.
        public bool IsOpen => modal != null && modal.activeSelf;
        // The lobby's OPTIONS button.
        public Button OptionsButton => options;

        // Connect the page to the room and build it next to the lobby's existing buttons.
        public void Bind(OnlineRaceSession room, Button menuTemplate, Button connectionButton, CanvasGroup mainControls)
        {
            session = room;
            controls = mainControls;
            options = Instantiate(menuTemplate, menuTemplate.transform.parent);
            options.name = "Match Options Button";
            options.onClick.RemoveAllListeners();
            options.onClick.AddListener(Open);
            var rect = (RectTransform)options.transform;
            var connectionRect = (RectTransform)connectionButton.transform;
            rect.anchoredPosition = connectionRect.anchoredPosition - new Vector2(rect.sizeDelta.x + 16, 0);
            buttonLabel = options.GetComponentInChildren<Text>(true);
            buttonLabel.font = ArcadeMenuKit.Bungee;
            buttonLabel.fontSize = 13;
            buttonLabel.resizeTextForBestFit = false;
            buttonLabel.alignment = TextAnchor.MiddleCenter;
            buttonLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            buttonLabel.verticalOverflow = VerticalWrapMode.Truncate;
            // The cloned menu label had its own fitted size. Keep this longer caption inside the button.
            buttonLabel.rectTransform.anchorMin = Vector2.zero;
            buttonLabel.rectTransform.anchorMax = Vector2.one;
            buttonLabel.rectTransform.offsetMin = new Vector2(6, 4);
            buttonLabel.rectTransform.offsetMax = new Vector2(-6, -4);
            BuildPage(menuTemplate.transform.parent);
        }

        // Create the Options page: difficulty cards, rules, display options and a back button.
        private void BuildPage(Transform parent)
        {
            var root = Rect(parent, "Match Options Overlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            modal = root.gameObject;
            modal.AddComponent<Image>().color = new Color(.663f, .863f, 1f);
            // The page remains clickable while the underlying lobby is disabled.
            modal.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            var frame = Rect(root, "Options Frame", new Vector2(.04f, .14f), new Vector2(.96f, .86f), Vector2.zero, Vector2.zero);
            frame.gameObject.AddComponent<Image>().color = Color.white;
            var panel = Rect(frame, "Panel", Vector2.zero, Vector2.one, Vector2.one * 4, Vector2.one * -4);
            panel.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.PanelNavy;
            Label(panel, "Heading", optionsTitle, 30, true, 26, 18, 650, 44);
            Label(panel, "Difficulty Heading", "DIFFICULTY", 20, true, 26, 76, 500, 30);
            note = Label(panel, "Authority Note", "", 13, false, 26, 110, 1100, 36);

            var cards = Rect(panel, "Difficulty Cards", new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -318), new Vector2(-26, -150));
            var layout = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            for (int i = 0; i < 3; i++)
            {
                int level = i;
                var card = Rect(cards, difficultyNames[i], Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                borders[i] = card.gameObject.AddComponent<Image>();
                var inside = Rect(card, "Fill", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
                inside.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
                Label(inside, "Name", difficultyNames[i], 24, true, 16, 14, 280, 34);
                Label(inside, "Rule Value", RuleValue(i), 13, true, 16, 60, 350, 36);
                Label(inside, "Description", Description(i), 13, false, 16, 100, 350, 56);
                choices[i] = card.gameObject.AddComponent<Button>();
                choices[i].targetGraphic = inside.GetComponent<Image>();
                var colors = choices[i].colors;
                colors.disabledColor = Color.white;
                choices[i].colors = colors;
                choices[i].onClick.AddListener(() => session.SetMatchDifficulty(level));
            }
            // RULES on the left and this computer's DISPLAY options on the right, the same boxes as the
            // local Options pages. The display options used to be in the pause menu.
            // King of the Hill and Hot Potato have no display options, so their rules use the full width.
            bool arena = FindFirstObjectByType<ArenaMatch>(FindObjectsInactive.Include) != null;
            var rules = Box(panel, "Rules Box", new Vector2(0, 1), new Vector2(arena ? 1 : .6f, 1), new Vector2(26, -432), new Vector2(arena ? -26 : -10, -334));
            Label(rules, "Rules Heading", "RULES", 16, true, 18, 8, 300, 22).color = ArcadeLobbyScreen.PaleBlue;
            var ruleText = Label(rules, "Rules", Rules(), 13, false, 18, 34, 100, 58);
            ruleText.rectTransform.anchorMax = new Vector2(1, 1);
            ruleText.rectTransform.offsetMax = new Vector2(-18, -34);
            if (!arena)
            {
                var display = Box(panel, "Display Box", new Vector2(.6f, 1), new Vector2(1, 1), new Vector2(10, -432), new Vector2(-26, -334));
                Label(display, "Display Heading", "DISPLAY", 16, true, 18, 8, 300, 22).color = ArcadeLobbyScreen.PaleBlue;
                DisplayRow(display, "Show Event Tiles", ModeOptions.ShowEventTiles, 18, 30);
                if (session.HasMonsterRole)
                    DisplayRow(display, "Show Task Names", ModeOptions.ShowTaskNames, 18, 49);
                else
                {
                    DisplayRow(display, "Show Item Obstacles", ModeOptions.ShowItemObstacles, 18, 49);
                    DisplayRow(display, "Show Key Location", ModeOptions.ShowKeyLocation, 18, 68);
                }
            }
            var back = Rect(panel, "Back", new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -494), new Vector2(216, -448));
            back.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
            close = back.gameObject.AddComponent<Button>();
            close.targetGraphic = back.GetComponent<Image>();
            close.onClick.AddListener(Close);
            var caption = Label(back, "Label", "BACK", 18, true, 0, 0, 190, 48);
            caption.alignment = TextAnchor.MiddleCenter;
            modal.SetActive(false);
        }

        // A dark box with a blue edge, like the RULES box on the local Options pages.
        private static RectTransform Box(RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
        {
            var edge = Rect(parent, name, min, max, insetMin, insetMax);
            edge.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.EdgeBlue;
            var fill = Rect(edge, "Fill", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
            fill.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.BoxNavy;
            return fill;
        }

        // A clickable row with a box that fills in when the option is on. Only the host can change it.
        private void DisplayRow(RectTransform panel, string text, string key, float x, float y)
        {
            var row = Rect(panel, text, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y - 19), new Vector2(x + 400, -y));
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            var box = Rect(row, "Box", new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -8), new Vector2(16, 8)).gameObject.AddComponent<Image>();
            box.raycastTarget = false;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = ArcadeLobbyScreen.EdgeBlue;
            outline.effectDistance = new Vector2(2, -2);
            var label = Label(row, "Label", text, 13, false, 26, 0, 370, 19);
            // Unity hides text that is even slightly taller than its box, so never clip the option name.
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.alignment = TextAnchor.MiddleLeft;
            // Send changes through the room so its host check and Ready reset still apply.
            button.onClick.AddListener(() => session.SetMatchDisplay(key, !ModeOptions.GetDisplay(key)));
            displayRows.Add((key, button, box, label));
        }

        // Show the page and lock the lobby controls behind it.
        public void Open()
        {
            if (IsOpen || session.Playing) return;
            savedInteractable = controls.interactable;
            savedRaycasts = controls.blocksRaycasts;
            controls.interactable = controls.blocksRaycasts = false;
            modal.SetActive(true);
            modal.transform.SetAsLastSibling();
            EventSystem.current?.SetSelectedGameObject(session.CanEditMatchOptions ? choices[session.MatchDifficulty].gameObject : close.gameObject);
        }

        // Hide the page and give the lobby controls back.
        public void Close()
        {
            if (!IsOpen) return;
            modal.SetActive(false);
            controls.interactable = savedInteractable;
            controls.blocksRaycasts = savedRaycasts;
            EventSystem.current?.SetSelectedGameObject(options.gameObject);
        }

        // Keep the cards, display rows and notes in step with the room, which may change at any time.
        private void Update()
        {
            if (session == null || options == null) return;
            options.gameObject.SetActive(!session.Playing);
            options.interactable = !session.Relay.Busy;
            buttonLabel.text = "OPTIONS / " + difficultyNames[session.MatchDifficulty];
            if (session.Playing) { Close(); return; }
            if (!IsOpen) return;
            note.text = !session.OptionsAvailable ? "Waiting for the host's settings..."
                : session.CanEditMatchOptions ? hostNote : guestNote;
            foreach (var row in displayRows)
            {
                // Read the accepted room value, not the guest's private saved preference.
                bool on = ModeOptions.GetDisplay(row.key);
                row.button.interactable = session.CanEditMatchOptions;
                row.box.color = on ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.DeepNavy;
                row.label.color = on ? Color.white : ArcadeLobbyScreen.OffText;
            }
            for (int i = 0; i < 3; i++)
            {
                choices[i].interactable = session.CanEditMatchOptions;
                borders[i].color = i == session.MatchDifficulty ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.EdgeBlue;
            }
        }

        // Never leave the lobby locked if the page is turned off while open.
        private void OnDisable() => Close();

        // Use the same difficulty values as the existing local modes, including Inspector values for Normal.
        private string RuleValue(int level)
        {
            var potato = FindFirstObjectByType<HotPotatoController>(FindObjectsInactive.Include);
            if (potato != null) return potato.RoundSecondsFor(level).ToString("0.#") + "s ROUNDS";
            var hill = FindFirstObjectByType<KingOfTheHillController>(FindObjectsInactive.Include);
            if (hill != null) return hill.ScoreToWinFor(level) + " POINTS / "
                + hill.RespawnSecondsFor(level).ToString("0.#") + "s RESPAWN";
            var timer = FindFirstObjectByType<GameTimer>(FindObjectsInactive.Include);
            int seconds = Mathf.RoundToInt(timer != null ? timer.LimitForDifficulty(level) : 300);
            return "MATCH TIMER " + seconds / 60 + ":" + (seconds % 60).ToString("00");
        }

        // Short explanation shown on a difficulty card.
        private string Description(int level)
        {
            if (FindFirstObjectByType<KingOfTheHillController>(FindObjectsInactive.Include) != null)
                return level == 0 ? "A lower score target and quicker respawns." : level == 2 ? "A higher score target and slower respawns." : "The standard hill score and respawn rules.";
            return level == 0 ? "More time to complete the objective. A good choice for learning."
                : level == 2 ? "Less time to complete the objective. Every decision counts." : "The standard rules and time limit.";
        }
        // The mode's rules, shown under the cards.
        private string Rules() => FindFirstObjectByType<KingOfTheHillController>(FindObjectsInactive.Include) != null
            ? "Control the hill and reach the selected target score. Eliminated players respawn after the selected delay."
            : FindFirstObjectByType<ArenaMatch>(FindObjectsInactive.Include)?.Objective
            ?? (session.HasMonsterRole ? "Solve puzzles together, unlock the exits, and escape before time runs out."
                : "Find the hidden key, battle for it, and carry it through the exit before time runs out.");

        // Add a UI rectangle stretched between anchors, with the given insets.
        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = insetMin; rect.offsetMax = insetMax;
            return rect;
        }
        // Add a text label in the lobby's fonts and colors.
        private static Text Label(Transform parent, string name, string value, int size, bool heading, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y - height), new Vector2(x + width, -y));
            var text = rect.gameObject.AddComponent<Text>();
            text.text = value; text.font = heading ? ArcadeMenuKit.Bungee : ArcadeMenuKit.MonoFont;
            text.fontSize = size; text.color = Color.white; text.raycastTarget = false;
            text.alignment = TextAnchor.UpperLeft; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }
    }
}
