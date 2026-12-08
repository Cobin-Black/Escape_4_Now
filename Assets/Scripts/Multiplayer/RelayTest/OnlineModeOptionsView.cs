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
        // Easy, Normal, Hard, and Custom in Online Race, Survival and King of the Hill.
        private readonly Button[] choices = new Button[4];
        private readonly Image[] borders = new Image[4];
        private int cardCount = 3;
        private Text customCardValue, customCardText;
        // The Custom page, shown in place of the Options panel. Race fills the third box with items,
        // Survival with extra tasks, so only one of those sets of controls exists. King of the Hill has
        // no third box; its first box picks how the match is won instead of only the timer.
        private GameObject optionsPanel, customPanel;
        private Text customNote, timerValue, eventValue, itemValue, taskValue, eventNote;
        private Button timerDown, timerUp, eventDown, eventUp, itemDown, itemUp, taskDown, taskUp, eventsAll, eventsNone, customDone;
        private CheckRowView eventDuplicates, itemDuplicates;
        // King of the Hill's POINTS and TIME buttons, and the note under its stepper.
        private ChoiceView winPoints, winTime;
        private Text winNote;
        private sealed class ChoiceView { public Button button; public Image fill; public Text label; }
        // The event the player is pointing at on the Custom page, or -1. Its description replaces the note.
        private int pointedEvent = -1;
        private readonly List<(int type, CheckRowView row)> eventRows = new List<(int, CheckRowView)>();
        private readonly List<CheckRowView> itemRows = new List<CheckRowView>();
        // One on/off row on the Custom page.
        private sealed class CheckRowView { public Button button; public Image box; public Text label; }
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
            optionsPanel = panel.gameObject;
            cardCount = session.SupportsCustom ? 4 : 3;
            Label(panel, "Heading", optionsTitle, 30, true, 26, 18, 650, 44);
            Label(panel, "Difficulty Heading", "DIFFICULTY", 20, true, 26, 76, 500, 30);
            note = Label(panel, "Authority Note", "", 13, false, 26, 110, 1100, 36);

            var cards = Rect(panel, "Difficulty Cards", new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -318), new Vector2(-26, -150));
            var layout = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            for (int i = 0; i < cardCount; i++)
            {
                int level = i;
                if (i == 3) { BuildCustomCard(cards); continue; }
                var card = Rect(cards, difficultyNames[i], Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                borders[i] = card.gameObject.AddComponent<Image>();
                var inside = Rect(card, "Fill", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
                inside.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
                // Card text wraps inside the card, which is narrower now that there can be four cards.
                Stretch(Label(inside, "Name", difficultyNames[i], 24, true, 16, 14, 280, 34), 16);
                Stretch(Label(inside, "Rule Value", RuleValue(i), 13, true, 16, 60, 350, 36), 16);
                Stretch(Label(inside, "Description", Description(i), 13, false, 16, 96, 350, 60), 16);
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
            if (session.SupportsCustom) BuildCustomPage(frame);
            modal.SetActive(false);
        }

        // The fourth card. The host's click turns Custom on and opens its page; a guest's click only shows the page.
        private void BuildCustomCard(RectTransform cards)
        {
            var card = Rect(cards, "CUSTOM", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            borders[3] = card.gameObject.AddComponent<Image>();
            var inside = Rect(card, "Fill", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
            inside.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
            Stretch(Label(inside, "Name", "CUSTOM", 24, true, 16, 14, 280, 34), 16);
            customCardValue = Label(inside, "Rule Value", "", 13, true, 16, 60, 350, 36);
            Stretch(customCardValue, 16);
            customCardText = Label(inside, "Description", "", 13, false, 16, 96, 350, 60);
            Stretch(customCardText, 16);
            choices[3] = card.gameObject.AddComponent<Button>();
            choices[3].targetGraphic = inside.GetComponent<Image>();
            choices[3].onClick.AddListener(() =>
            {
                if (session.CanEditMatchOptions && !session.MatchCustom.enabled) EditCustom(r => r.enabled = true);
                ShowCustomPage(true);
            });
        }

        // The Custom page: match timer, events, then items for Race or extra tasks for Survival.
        // Only the host's controls can be used; guests see the same page to read the host's setup.
        private void BuildCustomPage(RectTransform frame)
        {
            CustomMatchRules start = session.MatchCustom;
            bool survival = start is SurvivalCustomRules;
            bool hill = start is HillCustomRules;
            bool potato = start is PotatoCustomRules;
            bool arena = hill || potato;
            var panel = Rect(frame, "Custom Panel", Vector2.zero, Vector2.one, Vector2.one * 4, Vector2.one * -4);
            panel.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.PanelNavy;
            customPanel = panel.gameObject;
            Label(panel, "Heading", survival ? "CUSTOM SURVIVAL" : hill ? "CUSTOM KING OF THE HILL" : potato ? "CUSTOM HOT POTATO" : "CUSTOM RACE", 30, true, 26, 18, 800, 44);
            customNote = Label(panel, "Note", "", 13, false, 26, 68, 1100, 24);
            customNote.color = ArcadeLobbyScreen.OffText;

            // King of the Hill and Hot Potato have no third box, so their first box is a little wider and the events fill the rest.
            float firstEnd = arena ? .28f : .24f;
            var match = Box(panel, hill ? "Win Box" : potato ? "Potato Timer Box" : "Timer Box", new Vector2(0, 1), new Vector2(firstEnd, 1), new Vector2(26, -432), new Vector2(-8, -100));
            if (hill) BuildWinBox(match);
            else if (potato) BuildRoundBox(match);
            else
            {
                Label(match, "Heading", "MATCH TIMER", 16, true, 18, 10, 260, 22).color = ArcadeLobbyScreen.PaleBlue;
                (timerDown, timerValue, timerUp) = Stepper(match, false, 220, 42, 40);
                timerDown.onClick.AddListener(() => EditCustom(r => r.timerSeconds -= CustomMatchRules.TimerStep));
                timerUp.onClick.AddListener(() => EditCustom(r => r.timerSeconds += CustomMatchRules.TimerStep));
                var timerNote = Label(match, "Note", "From " + Clock(CustomMatchRules.MinTimerSeconds) + " to " + Clock(start.MaxTimerSeconds)
                    + ", in " + CustomMatchRules.TimerStep + " second steps.\n\nWins in a Custom match still count, but their times are not saved as fastest times.", 12, false, 18, 96, 100, 200);
                Stretch(timerNote, 18);
            }

            var events = Box(panel, "Events Box", new Vector2(firstEnd, 1), new Vector2(arena ? 1 : .72f, 1), new Vector2(8, -432), new Vector2(arena ? -26 : -8, -100));
            Label(events, "Heading", "EVENTS", 16, true, 18, 10, 200, 22).color = ArcadeLobbyScreen.PaleBlue;
            (eventDown, eventValue, eventUp) = Stepper(events, true, 200, 6, 32);
            eventDown.onClick.AddListener(() => EditCustom(r => r.StepEvents(-1)));
            eventUp.onClick.AddListener(() => EditCustom(r => r.StepEvents(1)));
            if (start.HasRepeatChoice)
            {
                eventDuplicates = CheckRow(events, start.DuplicatesLabel, 0, 1, 50);
                eventDuplicates.button.onClick.AddListener(() => EditCustom(r => r.eventDuplicates = !r.eventDuplicates));
            }
            // Modes without the choice say how their events repeat in the same spot.
            else Stretch(Label(events, "Repeat Note", start.DuplicatesLabel, 13, false, 18, 50, 100, 20), 18);
            Label(events, "Pick Heading", start is RaceCustomRules ? "WHICH EVENTS CAN APPEAR" : "WHICH EVENTS CAN HAPPEN", 12, true, 18, 80, 300, 20).color = ArcadeLobbyScreen.SoftBlue;
            eventsAll = SmallButton(events, "ALL", 160, 78);
            eventsAll.onClick.AddListener(() => EditCustom(r => r.SetAllEvents(true)));
            eventsNone = SmallButton(events, "NONE", 84, 78);
            eventsNone.onClick.AddListener(() => EditCustom(r => r.SetAllEvents(false)));
            int[] kinds = start.EventChoices;
            // Survival offers more events, so its rows sit a little closer together.
            int rowStep = kinds.Length > 15 ? 22 : 24;
            for (int i = 0; i < kinds.Length; i++)
            {
                int type = kinds[i];
                var row = CheckRow(events, start.EventLabel(type), (i % 3) / 3f, (i % 3 + 1) / 3f, 108 + (i / 3) * rowStep);
                row.button.onClick.AddListener(() => EditCustom(r => r.SetEvent(type, !r.AllowsEvent(type))));
                AddInfo(row, type);
                eventRows.Add((type, row));
            }
            eventNote = Label(events, "Note", "", 12, false, 18, 108 + ((kinds.Length + 2) / 3) * rowStep + 6, 100, 32);
            Stretch(eventNote, 18);
            eventNote.color = ArcadeLobbyScreen.OffText;

            if (!arena)
            {
                var extra = Box(panel, survival ? "Tasks Box" : "Items Box", new Vector2(.72f, 1), new Vector2(1, 1), new Vector2(8, -432), new Vector2(-26, -100));
                if (survival) BuildTasksBox(extra);
                else BuildItemsBox(extra);
            }

            var done = Rect(panel, "Done", new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -494), new Vector2(216, -448));
            done.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
            customDone = done.gameObject.AddComponent<Button>();
            customDone.targetGraphic = done.GetComponent<Image>();
            customDone.onClick.AddListener(() => ShowCustomPage(false));
            Label(done, "Label", "DONE", 18, true, 0, 0, 190, 48).alignment = TextAnchor.MiddleCenter;
            customPanel.SetActive(false);
        }

        // Race's third box: how many items, duplicates, and which items can appear.
        private void BuildItemsBox(RectTransform items)
        {
            Label(items, "Heading", "ITEMS", 16, true, 18, 10, 120, 22).color = ArcadeLobbyScreen.PaleBlue;
            (itemDown, itemValue, itemUp) = Stepper(items, true, 160, 6, 32);
            itemDown.onClick.AddListener(() => EditRace(r => r.itemCount = r.ItemTarget - 1));
            itemUp.onClick.AddListener(() => EditRace(r => r.itemCount = r.ItemTarget + 1));
            itemDuplicates = CheckRow(items, "Allow duplicates", 0, 1, 50);
            itemDuplicates.button.onClick.AddListener(() => EditRace(r => r.itemDuplicates = !r.itemDuplicates));
            Label(items, "Pick Heading", "WHICH ITEMS CAN APPEAR", 12, true, 18, 80, 300, 20).color = ArcadeLobbyScreen.SoftBlue;
            for (int i = 0; i < RaceCustomRules.ItemKinds; i++)
            {
                var kind = (RaceItemKind)i;
                var row = CheckRow(items, RaceCustomRules.ItemName(kind), 0, 1, 108 + i * 24);
                row.button.onClick.AddListener(() => EditRace(r => r.SetItem(kind, !r.AllowsItem(kind))));
                itemRows.Add(row);
            }
            var itemNote = Label(items, "Note", "The key is never duplicated and is not counted here. Special-room rewards are part of this number.", 12, false, 18, 196, 100, 80);
            Stretch(itemNote, 18);
            itemNote.color = ArcadeLobbyScreen.OffText;
        }

        // Survival's third box: extra puzzles the team must solve on top of the usual number.
        private void BuildTasksBox(RectTransform tasks)
        {
            Label(tasks, "Heading", "EXTRA TASKS", 16, true, 18, 10, 160, 22).color = ArcadeLobbyScreen.PaleBlue;
            (taskDown, taskValue, taskUp) = Stepper(tasks, true, 130, 6, 32);
            taskDown.onClick.AddListener(() => EditSurvival(r => r.extraTasks--));
            taskUp.onClick.AddListener(() => EditSurvival(r => r.extraTasks++));
            var taskNote = Label(tasks, "Note", "Puzzles the team must solve on top of the usual number before the exits unlock.\n\n"
                + "The usual number depends on how many survivors are playing.\n\n"
                + "Each puzzle type only counts once, so the extra tasks stop where the game runs out of different puzzles.", 12, false, 18, 56, 100, 240);
            Stretch(taskNote, 18);
        }

        // King of the Hill's first box: win at a target score, or by having the most points when the timer runs out.
        // One stepper changes the score or the timer, whichever way of winning is picked.
        private void BuildWinBox(RectTransform win)
        {
            Label(win, "Heading", "HOW TO WIN", 16, true, 18, 10, 260, 22).color = ArcadeLobbyScreen.PaleBlue;
            winPoints = ChoiceButton(win, "POINTS", 0, .5f, 40);
            winPoints.button.onClick.AddListener(() => EditHill(r => r.winByTime = false));
            winTime = ChoiceButton(win, "TIME", .5f, 1, 40);
            winTime.button.onClick.AddListener(() => EditHill(r => r.winByTime = true));
            (timerDown, timerValue, timerUp) = Stepper(win, false, 240, 86, 40);
            timerDown.onClick.AddListener(() => EditHill(r => { if (r.winByTime) r.timerSeconds -= CustomMatchRules.TimerStep; else r.scoreToWin -= HillCustomRules.ScoreStep; }));
            timerUp.onClick.AddListener(() => EditHill(r => { if (r.winByTime) r.timerSeconds += CustomMatchRules.TimerStep; else r.scoreToWin += HillCustomRules.ScoreStep; }));
            winNote = Label(win, "Note", "", 12, false, 18, 138, 100, 190);
            Stretch(winNote, 18);
        }

        // Hot Potato's first box: how many seconds the potato lasts each round before it explodes.
        private void BuildRoundBox(RectTransform box)
        {
            Label(box, "Heading", "POTATO TIMER", 16, true, 18, 10, 260, 22).color = ArcadeLobbyScreen.PaleBlue;
            (timerDown, timerValue, timerUp) = Stepper(box, false, 220, 42, 40);
            timerDown.onClick.AddListener(() => EditPotato(r => r.roundSeconds -= PotatoCustomRules.RoundStep));
            timerUp.onClick.AddListener(() => EditPotato(r => r.roundSeconds += PotatoCustomRules.RoundStep));
            var potato = FindFirstObjectByType<HotPotatoController>(FindObjectsInactive.Include);
            var roundNote = Label(box, "Note", "How long the potato lasts each round before it explodes. Whoever is holding it then is eliminated.\n\n"
                + "From " + PotatoCustomRules.MinRoundSeconds + " to " + PotatoCustomRules.MaxRoundSeconds + " seconds, in steps of " + PotatoCustomRules.RoundStep + "."
                + (potato != null ? " Normal is " + potato.RoundSecondsFor(1).ToString("0.#") + "." : ""), 12, false, 18, 96, 100, 220);
            Stretch(roundNote, 18);
        }

        // One of two side-by-side choices in a box, between two fractions of its width.
        private static ChoiceView ChoiceButton(RectTransform parent, string text, float from, float to, float y)
        {
            var rect = Rect(parent, text, new Vector2(from, 1), new Vector2(to, 1), new Vector2(from == 0 ? 18 : 4, -y - 34), new Vector2(to == 1 ? -18 : -4, -y));
            rect.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.EdgeBlue;
            var fill = Rect(rect, "Fill", Vector2.zero, Vector2.one, Vector2.one * 2, Vector2.one * -2);
            var image = fill.gameObject.AddComponent<Image>();
            var label = Label(fill, "Label", text, 15, true, 0, 0, 10, 10);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return new ChoiceView { button = button, fill = image, label = label };
        }

        // The picked choice is filled in. Guests see which one the host picked but cannot click.
        private static void PaintChoice(ChoiceView choice, bool on, bool edit)
        {
            choice.button.interactable = edit;
            choice.fill.color = on ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.DeepNavy;
            choice.label.color = on ? ArcadeMenuKit.Ink : Color.white;
        }

        // Changes a copy of the room's Custom rules and sends it through the room, which checks it is the host.
        private void EditCustom(System.Action<CustomMatchRules> change)
        {
            var rules = session.MatchCustom.CopyRules();
            change(rules);
            session.SetMatchCustom(rules);
        }

        private void EditRace(System.Action<RaceCustomRules> change) => EditCustom(r => { if (r is RaceCustomRules race) change(race); });
        private void EditSurvival(System.Action<SurvivalCustomRules> change) => EditCustom(r => { if (r is SurvivalCustomRules survival) change(survival); });
        private void EditHill(System.Action<HillCustomRules> change) => EditCustom(r => { if (r is HillCustomRules hill) change(hill); });
        private void EditPotato(System.Action<PotatoCustomRules> change) => EditCustom(r => { if (r is PotatoCustomRules potato) change(potato); });

        // Swap between the Options panel and the Custom page.
        private void ShowCustomPage(bool show)
        {
            if (customPanel == null) return;
            customPanel.SetActive(show);
            optionsPanel.SetActive(!show);
            EventSystem.current?.SetSelectedGameObject(show ? customDone.gameObject
                : session.CanEditMatchOptions ? choices[SelectedCard].gameObject : close.gameObject);
        }

        // The card that shows as picked: Custom when it is on, otherwise the room's difficulty.
        private int SelectedCard => cardCount > 3 && session.MatchCustom.enabled ? 3 : session.MatchDifficulty;

        // A [-] value [+] control inside a box, against its left or right padding.
        private static (Button down, Text value, Button up) Stepper(RectTransform parent, bool fromRight, float width, float y, float size)
        {
            Vector2 anchor = fromRight ? new Vector2(1, 1) : new Vector2(0, 1);
            float left = fromRight ? -18 - width : 18;
            var root = Rect(parent, "Stepper", anchor, anchor, new Vector2(left, -y - size), new Vector2(left + width, -y));
            var down = SquareButton(root, "-", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(size, 0));
            var up = SquareButton(root, "+", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-size, 0), new Vector2(0, 0));
            var middle = Rect(root, "Value Box", Vector2.zero, Vector2.one, new Vector2(size + 6, 0), new Vector2(-size - 6, 0));
            middle.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
            var value = Label(middle, "Value", "", Mathf.RoundToInt(size * .5f), true, 0, 0, 10, 10);
            value.rectTransform.anchorMin = Vector2.zero; value.rectTransform.anchorMax = Vector2.one;
            value.rectTransform.offsetMin = value.rectTransform.offsetMax = Vector2.zero;
            value.alignment = TextAnchor.MiddleCenter;
            return (down, value, up);
        }

        // A small square button with a single character, used for the steppers.
        private static Button SquareButton(RectTransform parent, string text, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
        {
            var rect = Rect(parent, text == "-" ? "Down" : "Up", min, max, insetMin, insetMax);
            rect.gameObject.AddComponent<Image>().color = Color.white;
            var fill = Rect(rect, "Fill", Vector2.zero, Vector2.one, Vector2.one * 2, Vector2.one * -2);
            fill.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.PanelNavy;
            var label = Label(fill, "Label", text, 20, true, 0, 0, 10, 10);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill.GetComponent<Image>();
            return button;
        }

        // A small labelled button placed from the box's right edge, used for ALL and NONE.
        private static Button SmallButton(RectTransform parent, string text, float right, float y)
        {
            var rect = Rect(parent, text, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-right, -y - 24), new Vector2(-right + 70, -y));
            rect.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.DeepNavy;
            var label = Label(rect, "Label", text, 12, true, 0, 0, 70, 24);
            label.alignment = TextAnchor.MiddleCenter;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        // An on/off row that spans part of a box's width, between two fractions of it.
        private static CheckRowView CheckRow(RectTransform parent, string text, float from, float to, float y)
        {
            var row = Rect(parent, text, new Vector2(from, 1), new Vector2(to, 1), new Vector2(from == 0 ? 18 : 6, -y - 20), new Vector2(-6, -y));
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            var box = Rect(row, "Box", new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -8), new Vector2(16, 8)).gameObject.AddComponent<Image>();
            box.raycastTarget = false;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = ArcadeLobbyScreen.EdgeBlue;
            outline.effectDistance = new Vector2(2, -2);
            var label = Label(row, "Label", text, 13, false, 24, 0, 10, 20);
            label.rectTransform.anchorMax = new Vector2(1, 1);
            label.rectTransform.offsetMax = new Vector2(0, 0);
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.alignment = TextAnchor.MiddleLeft;
            return new CheckRowView { button = button, box = box, label = label };
        }

        // Adds an "i" badge to an event row. Pointing at the row or the badge, or moving to it with a controller,
        // shows what the event does in the line under the list. The badge has its own button so clicking it
        // explains the event without ticking or unticking it.
        private void AddInfo(CheckRowView row, int type)
        {
            var rowRect = (RectTransform)row.button.transform;
            row.label.rectTransform.offsetMax = new Vector2(-24, 0);
            var badge = Rect(rowRect, "Info", new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-20, -9), new Vector2(-2, 9));
            var image = badge.gameObject.AddComponent<Image>();
            image.color = ArcadeLobbyScreen.DeepNavy;
            var outline = badge.gameObject.AddComponent<Outline>();
            outline.effectColor = ArcadeLobbyScreen.SoftBlue;
            outline.effectDistance = new Vector2(1, -1);
            var letter = Label(badge, "Label", "i", 12, true, 0, 0, 18, 18);
            letter.alignment = TextAnchor.MiddleCenter;
            letter.color = ArcadeLobbyScreen.SoftBlue;
            var button = badge.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => pointedEvent = type);
            System.Action<bool> changed = over => { if (over) pointedEvent = type; else if (pointedEvent == type) pointedEvent = -1; };
            // Pointing at the badge also counts as pointing at its row, so only the row listens for the pointer.
            rowRect.gameObject.AddComponent<EventInfoPointer>().Changed = changed;
            var badgePointer = badge.gameObject.AddComponent<EventInfoPointer>();
            badgePointer.Changed = changed;
            badgePointer.SelectionOnly = true;
        }

        // Let a label use the box's full width, keeping the same padding on both sides.
        private static void Stretch(Text label, float padding)
        {
            label.rectTransform.anchorMax = new Vector2(1, 1);
            label.rectTransform.offsetMax = new Vector2(-padding, label.rectTransform.offsetMax.y);
        }

        // Keep the Custom page in step with the room's rules.
        private void RefreshCustom()
        {
            CustomMatchRules rules = session.MatchCustom;
            bool edit = session.CanEditMatchOptions;
            var race = rules as RaceCustomRules;
            var survival = rules as SurvivalCustomRules;
            var hill = rules as HillCustomRules;
            var potato = rules as PotatoCustomRules;
            customCardValue.text = hill != null ? hill.WinSummary : potato != null ? potato.RoundSummary : "MATCH TIMER " + Clock(rules.timerSeconds);
            string events = rules.EventTarget + (rules.EventTarget == 1 ? " event" : " events");
            customCardText.text = race != null
                ? events + ", " + race.ItemTarget + (race.ItemTarget == 1 ? " item" : " items") + " and one key."
                : survival != null
                ? events + (survival.extraTasks > 0 ? " and " + survival.extraTasks + (survival.extraTasks == 1 ? " extra task." : " extra tasks.") : ", no extra tasks.")
                : hill != null ? events + ". Choose your own events and how the match is won."
                : events + ". Choose your own events and how long the potato lasts.";
            if (!customPanel.activeSelf) return;
            customNote.text = !session.OptionsAvailable ? "Waiting for the host's settings..."
                : edit ? "Set up your own match. Changing it clears everyone's Ready choice."
                : "The host sets up the Custom match. It applies to everyone in the room.";
            if (hill != null && !hill.winByTime)
            {
                // First to a score: the stepper changes the target score.
                timerValue.text = hill.scoreToWin + " PTS";
                timerDown.interactable = edit && hill.scoreToWin > HillCustomRules.MinScore;
                timerUp.interactable = edit && hill.scoreToWin < HillCustomRules.MaxScore;
            }
            else if (potato != null)
            {
                // Hot Potato's stepper changes how long the potato lasts each round.
                timerValue.text = potato.roundSeconds + "s";
                timerDown.interactable = edit && potato.roundSeconds > PotatoCustomRules.MinRoundSeconds;
                timerUp.interactable = edit && potato.roundSeconds < PotatoCustomRules.MaxRoundSeconds;
            }
            else
            {
                timerValue.text = Clock(rules.timerSeconds);
                timerDown.interactable = edit && rules.timerSeconds > CustomMatchRules.MinTimerSeconds;
                timerUp.interactable = edit && rules.timerSeconds < rules.MaxTimerSeconds;
            }
            if (hill != null && winNote != null)
            {
                PaintChoice(winPoints, !hill.winByTime, edit);
                PaintChoice(winTime, hill.winByTime, edit);
                winNote.text = (hill.winByTime
                    ? "Whoever has the most points when the timer runs out wins. If the top players are tied, overtime goes on until one of them scores.\n\nFrom "
                        + Clock(CustomMatchRules.MinTimerSeconds) + " to " + Clock(hill.MaxTimerSeconds) + ", in " + CustomMatchRules.TimerStep + " second steps."
                    : "The first player to this score wins.\n\nFrom " + HillCustomRules.MinScore + " to " + HillCustomRules.MaxScore + ", in steps of " + HillCustomRules.ScoreStep + ".")
                    + "\n\nPlayers respawn as quickly as on Normal.";
            }
            eventValue.text = rules.EventTarget.ToString();
            eventDown.interactable = edit && rules.EventTarget > 0;
            eventUp.interactable = edit && rules.EventTarget < rules.EventLimit;
            eventsAll.interactable = eventsNone.interactable = edit;
            if (eventDuplicates != null) PaintRow(eventDuplicates, rules.eventDuplicates, edit);
            foreach (var (type, row) in eventRows) PaintRow(row, rules.AllowsEvent(type), edit);
            if (pointedEvent >= 0)
            {
                eventNote.text = rules.EventLabel(pointedEvent).ToUpperInvariant() + ": " + rules.EventInfo(pointedEvent);
                eventNote.color = ArcadeMenuKit.Teal;
            }
            else
            {
                eventNote.text = rules.AllowedEventKinds == 0 ? "No events are picked, so the match has none."
                    : race == null ? "Events are picked at random from the ticked ones. Point at an i to see what an event does."
                    : "Events need free, safe tiles, so a crowded map may fit fewer. Point at an i to see what an event does.";
                eventNote.color = ArcadeLobbyScreen.OffText;
            }
            if (race != null && itemValue != null)
            {
                itemValue.text = race.ItemTarget.ToString();
                itemDown.interactable = edit && race.ItemTarget > 0;
                itemUp.interactable = edit && race.ItemTarget < race.ItemLimit;
                PaintRow(itemDuplicates, race.itemDuplicates, edit);
                for (int i = 0; i < itemRows.Count; i++) PaintRow(itemRows[i], race.AllowsItem((RaceItemKind)i), edit);
            }
            if (survival != null && taskValue != null)
            {
                taskValue.text = "+" + survival.extraTasks;
                taskDown.interactable = edit && survival.extraTasks > 0;
                taskUp.interactable = edit && survival.extraTasks < SurvivalCustomRules.MaxExtraTasks;
            }
        }

        // Fill a row's box when it is on. Guests see the same rows but cannot click them.
        private static void PaintRow(CheckRowView row, bool on, bool edit)
        {
            row.button.interactable = edit;
            row.box.color = on ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.DeepNavy;
            row.label.color = on ? Color.white : ArcadeLobbyScreen.OffText;
        }

        private static string Clock(int seconds) => seconds / 60 + ":" + (seconds % 60).ToString("00");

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
            if (customPanel != null) { customPanel.SetActive(false); optionsPanel.SetActive(true); }
            EventSystem.current?.SetSelectedGameObject(session.CanEditMatchOptions ? choices[SelectedCard].gameObject : close.gameObject);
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
            buttonLabel.text = "OPTIONS / " + (SelectedCard == 3 ? "CUSTOM" : difficultyNames[session.MatchDifficulty]);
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
            for (int i = 0; i < cardCount; i++)
            {
                // Guests can still open the Custom card to read the host's setup.
                choices[i].interactable = session.CanEditMatchOptions || i == 3;
                borders[i].color = i == SelectedCard ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.EdgeBlue;
            }
            if (customPanel != null) RefreshCustom();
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
            // Checked before Race's text below, since Hot Potato has a Custom card too now.
            if (FindFirstObjectByType<HotPotatoController>(FindObjectsInactive.Include) != null)
                return level == 0 ? "More time to pass the potato on." : level == 2 ? "The potato explodes fast. Every pass counts." : "The standard potato timer.";
            if (session.HasMonsterRole)
                return level == 0 ? "Extra time to solve the puzzles and escape." : level == 2 ? "Less time. Rush the puzzles and run." : "The standard rules and time limit.";
            if (session.SupportsCustom)
                return level == 0 ? "Extra time to find the key and reach the exit." : level == 2 ? "Less time. Grab the key fast and get out." : "The standard rules and time limit.";
            return level == 0 ? "More time to complete the objective." : level == 2 ? "Less time. Every decision counts." : "The standard rules and time limit.";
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

    // Tells the Options page when the pointer or a controller's selection is on an event row or its "i" badge.
    internal sealed class EventInfoPointer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public System.Action<bool> Changed;
        // Set on the badge, whose parent row already reports the pointer.
        public bool SelectionOnly;
        public void OnPointerEnter(PointerEventData eventData) { if (!SelectionOnly) Changed?.Invoke(true); }
        public void OnPointerExit(PointerEventData eventData) { if (!SelectionOnly) Changed?.Invoke(false); }
        public void OnSelect(BaseEventData eventData) => Changed?.Invoke(true);
        public void OnDeselect(BaseEventData eventData) => Changed?.Invoke(false);
    }
}
