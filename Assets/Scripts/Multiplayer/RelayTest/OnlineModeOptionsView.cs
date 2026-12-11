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
        [SerializeField] private string optionsTitle = "OPTIONS";
        [SerializeField] private string hostNote = "You are the host. Changing the options clears everyone's Ready choice.";
        [SerializeField] private string guestNote = "The host chooses these options. They apply to everyone in the room.";
        private OnlineRaceSession session;
        private CanvasGroup controls;
        private GameObject modal;
        private Button options, close;
        private Text buttonLabel, note, ruleText;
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
        private Button hillDown, hillUp;
        private Text hillValue, hillNote;
        private sealed class ChoiceView { public Button button; public Image fill; public Text label; }
        // The event the player is pointing at on the Custom page, or -1. Its description replaces the note.
        private int pointedEvent = -1;
        private readonly List<(int type, CheckRowView row)> eventRows = new List<(int, CheckRowView)>();
        private readonly List<CheckRowView> itemRows = new List<CheckRowView>();
        // One on/off row on the Custom page.
        private sealed class CheckRowView { public Button button; public Image box; public Text label; }
        private bool savedInteractable, savedRaycasts;
        private float savedAlpha;
        // The room's display options. Like difficulty, the host picks them so everyone sees the same help.
        private readonly List<(string key, Button button, Image box, Text label)> displayRows = new List<(string, Button, Image, Text)>();
        // Where the page sits in the lobby's layout space: the same rectangle as the local Options pages,
        // where the lobby's three panels are. The bottom bar starts at BarTop.
        private const float PageLeft = 56, PageTop = 118, PageRight = 1424, PageBottom = 588, BarTop = 612;
        // The panel's top-left corner inside the frame's border, which other positions are measured from.
        private const float PageInnerLeft = PageLeft + 3, PageInnerTop = PageTop + 3;
        // Top and bottom of the Custom page boxes, measured from the panel's top, as on the local pages.
        private const float BoxTop = 104, BoxBottom = 446;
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
            // See-through, but it still catches clicks so nothing behind the page can be pressed.
            modal.AddComponent<Image>().color = Color.clear;
            // The page remains clickable while the underlying lobby is disabled.
            modal.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            // The lobby fades out while the page is up, so the page keeps its own copy of the logo.
            foreach (string logoPart in new[] { "Escape Wordmark", "Logo Die Shadow", "Logo Die", "Now Wordmark" })
            {
                Transform part = parent.Find(logoPart);
                if (part != null) Instantiate(part.gameObject, root, false).name = logoPart;
            }
            // The same place, size, border and shadow as the local Options pages: where the lobby's three panels are.
            var shadow = Rect(root, "Options Shadow", new Vector2(0, 1), new Vector2(0, 1), new Vector2(PageLeft + 6, -PageBottom - 6), new Vector2(PageRight + 6, -PageTop - 6));
            shadow.gameObject.AddComponent<Image>().color = ArcadeMenuKit.Ink;
            var frame = Rect(root, "Options Frame", new Vector2(0, 1), new Vector2(0, 1), new Vector2(PageLeft, -PageBottom), new Vector2(PageRight, -PageTop));
            frame.gameObject.AddComponent<Image>().color = Color.white;
            var panel = Rect(frame, "Panel", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
            panel.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.PanelNavy;
            optionsPanel = panel.gameObject;
            cardCount = session.SupportsCustom ? 4 : 3;
            FindMode();
            Heading(panel, "Heading", optionsTitle, 34, 18, 44);
            Heading(panel, "Difficulty Heading", "DIFFICULTY", 22, 84, 30);
            // The same line as the local Options pages. Who can change the options is said next to BACK.
            var intro = Label(panel, "Difficulty Intro", OptionsText.DifficultyIntro, 14, false, 28, 116, 1100, 26);
            intro.color = ArcadeLobbyScreen.OffText;
            intro.alignment = TextAnchor.MiddleLeft;

            var cards = Rect(panel, "Difficulty Cards", new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -330), new Vector2(-28, -160));
            var layout = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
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
                CardText(inside, RuleValue(i), OptionsText.DifficultyBlurb(TextMode, i));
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
            // The rules take 60% of the width and the display box the rest, the same split as the local pages.
            var rules = Box(panel, "Rules Box", new Vector2(0, 1), new Vector2(arena ? 1 : .6f, 1), new Vector2(28, -450), new Vector2(arena ? -28 : -5.6f, -350));
            Label(rules, "Rules Heading", "RULES", 16, true, 18, 10, 300, 24).color = ArcadeLobbyScreen.PaleBlue;
            ruleText = Label(rules, "Rules", Rules(), 13, false, 18, 38, 100, 56);
            ruleText.color = ArcadeMenuKit.Soft;
            ruleText.rectTransform.anchorMax = new Vector2(1, 1);
            ruleText.rectTransform.offsetMax = new Vector2(-18, -38);
            if (!arena)
            {
                var display = Box(panel, "Display Box", new Vector2(.6f, 1), new Vector2(1, 1), new Vector2(14.4f, -450), new Vector2(-28, -350));
                Label(display, "Display Heading", "DISPLAY", 16, true, 18, 8, 300, 22).color = ArcadeLobbyScreen.PaleBlue;
                DisplayRow(display, "Show Event Tiles", ModeOptions.ShowEventTiles, 18, 32);
                if (session.HasMonsterRole)
                    DisplayRow(display, "Show Task Names", ModeOptions.ShowTaskNames, 18, 52);
                else
                {
                    DisplayRow(display, "Show Item Obstacles", ModeOptions.ShowItemObstacles, 18, 52);
                    DisplayRow(display, "Show Key Location", ModeOptions.ShowKeyLocation, 18, 72);
                }
            }
            close = BarButton(panel, "Back", "BACK");
            close.onClick.AddListener(Close);
            note = AuthorityNote(panel);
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
            (customCardValue, customCardText) = CardText(inside, "", "");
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
            var panel = Rect(frame, "Custom Panel", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
            panel.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.PanelNavy;
            customPanel = panel.gameObject;
            Heading(panel, "Heading", OptionsText.CustomTitle(start), 34, 18, 44);
            var intro = Label(panel, "Intro", OptionsText.CustomIntro(start), 14, false, 28, 64, 1100, 26);
            intro.color = ArcadeLobbyScreen.OffText;
            intro.alignment = TextAnchor.MiddleLeft;

            // The same boxes as the local Custom pages: the first box is 300 wide (340 in King of the Hill and
            // Hot Potato, which have no third box), the third box 340, and the events fill the space between.
            float firstWidth = arena ? 340 : 300;
            var match = Box(panel, hill ? "Win Box" : potato ? "Potato Timer Box" : "Timer Box", new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -BoxBottom), new Vector2(28 + firstWidth, -BoxTop));
            if (hill) BuildWinBox(match);
            else if (potato) BuildRoundBox(match);
            else
            {
                Label(match, "Heading", "MATCH TIMER", 16, true, 18, 10, 260, 22).color = ArcadeLobbyScreen.PaleBlue;
                (timerDown, timerValue, timerUp) = Stepper(match, false, 220, 42, 40);
                timerDown.onClick.AddListener(() => EditCustom(r => r.timerSeconds -= CustomMatchRules.TimerStep));
                timerUp.onClick.AddListener(() => EditCustom(r => r.timerSeconds += CustomMatchRules.TimerStep));
                var timer = FindFirstObjectByType<GameTimer>(FindObjectsInactive.Include);
                var timerNote = Label(match, "Note", OptionsText.TimerNote(start, timer != null ? timer.LimitForDifficulty(1) : -1f), 12, false, 18, 96, 100, 200);
                Stretch(timerNote, 18);
                timerNote.color = ArcadeMenuKit.Soft;
            }

            var events = Box(panel, "Events Box", new Vector2(0, 1), new Vector2(1, 1), new Vector2(48 + firstWidth, -BoxBottom), new Vector2(arena ? -28 : -388, -BoxTop));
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
            else
            {
                var repeatNote = Label(events, "Repeat Note", start.DuplicatesLabel, 13, false, 18, 50, 100, 20);
                Stretch(repeatNote, 18);
                repeatNote.color = ArcadeMenuKit.Soft;
            }
            SubHeading(events, OptionsText.EventsHeading(start));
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
            // At the bottom of the box like the local pages, with room for two lines.
            eventNote = Label(events, "Note", "", 12, false, 18, 0, 100, 34);
            eventNote.rectTransform.anchorMin = Vector2.zero;
            eventNote.rectTransform.anchorMax = new Vector2(1, 0);
            eventNote.rectTransform.offsetMin = new Vector2(18, 6);
            eventNote.rectTransform.offsetMax = new Vector2(-18, 40);
            eventNote.alignment = TextAnchor.MiddleLeft;
            eventNote.verticalOverflow = VerticalWrapMode.Overflow;
            eventNote.color = ArcadeLobbyScreen.OffText;

            if (!arena)
            {
                var extra = Box(panel, survival ? "Tasks Box" : "Items Box", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-368, -BoxBottom), new Vector2(-28, -BoxTop));
                if (survival) BuildTasksBox(extra);
                else BuildItemsBox(extra);
            }

            customDone = BarButton(panel, "Done", "DONE");
            customDone.onClick.AddListener(() => ShowCustomPage(false));
            customNote = AuthorityNote(panel);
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
            SubHeading(items, "WHICH ITEMS CAN APPEAR");
            for (int i = 0; i < RaceCustomRules.ItemKinds; i++)
            {
                var kind = (RaceItemKind)i;
                var row = CheckRow(items, RaceCustomRules.ItemName(kind), 0, 1, 108 + i * 24);
                row.button.onClick.AddListener(() => EditRace(r => r.SetItem(kind, !r.AllowsItem(kind))));
                itemRows.Add(row);
            }
            var itemNote = Label(items, "Note", OptionsText.ItemsNote, 12, false, 18, 196, 100, 80);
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
            var taskNote = Label(tasks, "Note", OptionsText.TasksNote, 12, false, 18, 56, 100, 240);
            Stretch(taskNote, 18);
            taskNote.color = ArcadeMenuKit.Soft;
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
            // The note fills the space down to the hill section and shrinks its text if it would not fit,
            // so the two never overlap.
            winNote = Label(win, "Note", "", 12, false, 18, 138, 100, 88);
            Stretch(winNote, 18);
            winNote.color = ArcadeMenuKit.Soft;
            winNote.resizeTextForBestFit = true;
            winNote.resizeTextMinSize = 9;
            winNote.resizeTextMaxSize = 12;

            // How often the hill moves to a new spot.
            Label(win, "Hill Heading", "HILL MOVES EVERY", 14, true, 18, 236, 260, 20).color = ArcadeLobbyScreen.PaleBlue;
            (hillDown, hillValue, hillUp) = Stepper(win, false, 240, 260, 36);
            hillDown.onClick.AddListener(() => EditHill(r => r.hillSeconds -= HillCustomRules.HillStep));
            hillUp.onClick.AddListener(() => EditHill(r => r.hillSeconds += HillCustomRules.HillStep));
            hillNote = Label(win, "Hill Note", "", 11, false, 18, 302, 100, 20);
            Stretch(hillNote, 18);
            hillNote.color = ArcadeMenuKit.Soft;
        }

        // Hot Potato's first box: how many seconds the potato lasts each round before it explodes.
        private void BuildRoundBox(RectTransform box)
        {
            Label(box, "Heading", "POTATO TIMER", 16, true, 18, 10, 260, 22).color = ArcadeLobbyScreen.PaleBlue;
            (timerDown, timerValue, timerUp) = Stepper(box, false, 220, 42, 40);
            timerDown.onClick.AddListener(() => EditPotato(r => r.roundSeconds -= PotatoCustomRules.RoundStep));
            timerUp.onClick.AddListener(() => EditPotato(r => r.roundSeconds += PotatoCustomRules.RoundStep));
            var potato = FindFirstObjectByType<HotPotatoController>(FindObjectsInactive.Include);
            var roundNote = Label(box, "Note", OptionsText.RoundNote(potato != null ? potato.RoundSecondsFor(1) : -1f), 12, false, 18, 96, 100, 220);
            Stretch(roundNote, 18);
            roundNote.color = ArcadeMenuKit.Soft;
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
            // No grey tint when it can't be used. PaintStepper dims it the same way the local pages do.
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            return button;
        }

        // A stepper button that can't be used gets a darker fill, a blue edge and dim text, like the local pages.
        private static void PaintStepper(Button button, bool usable)
        {
            button.interactable = usable;
            var edge = button.GetComponent<Image>();
            var fill = button.transform.Find("Fill");
            edge.color = usable ? Color.white : ArcadeLobbyScreen.EdgeBlue;
            fill.GetComponent<Image>().color = usable ? ArcadeLobbyScreen.PanelNavy : ArcadeLobbyScreen.CardNavy;
            fill.GetComponentInChildren<Text>().color = usable ? Color.white : ArcadeLobbyScreen.OffText;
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
            // The heading font only has capital letters, so the badge uses the mono font like the local pages.
            letter.font = ArcadeMenuKit.MonoBoldFont;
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
            // The card and page wording is shared with the local Options pages.
            customCardValue.text = OptionsText.CustomHeading(rules);
            customCardText.text = OptionsText.CustomSummary(rules);
            if (!customPanel.activeSelf) return;
            customNote.text = !session.OptionsAvailable ? "Waiting for the host's settings..."
                : edit ? "You are the host. Changing the Custom match clears everyone's Ready choice."
                : "The host sets up the Custom match. It applies to everyone in the room.";
            if (hill != null && !hill.winByTime)
            {
                // First to a score: the stepper changes the target score.
                timerValue.text = OptionsText.WinValue(hill);
                PaintStepper(timerDown, edit && hill.scoreToWin > HillCustomRules.MinScore);
                PaintStepper(timerUp, edit && hill.scoreToWin < HillCustomRules.MaxScore);
            }
            else if (potato != null)
            {
                // Hot Potato's stepper changes how long the potato lasts each round.
                timerValue.text = OptionsText.RoundValue(potato);
                PaintStepper(timerDown, edit && potato.roundSeconds > PotatoCustomRules.MinRoundSeconds);
                PaintStepper(timerUp, edit && potato.roundSeconds < PotatoCustomRules.MaxRoundSeconds);
            }
            else
            {
                timerValue.text = OptionsText.Clock(rules.timerSeconds);
                PaintStepper(timerDown, edit && rules.timerSeconds > CustomMatchRules.MinTimerSeconds);
                PaintStepper(timerUp, edit && rules.timerSeconds < rules.MaxTimerSeconds);
            }
            if (hill != null && winNote != null)
            {
                PaintChoice(winPoints, !hill.winByTime, edit);
                PaintChoice(winTime, hill.winByTime, edit);
                winNote.text = OptionsText.WinNote(hill, hillController != null ? hillController.ScoreToWinFor(1) : -1);
                if (hillValue != null)
                {
                    hillValue.text = OptionsText.HillMoveValue(hill);
                    PaintStepper(hillDown, edit && hill.hillSeconds > HillCustomRules.MinHillSeconds);
                    PaintStepper(hillUp, edit && hill.hillSeconds < HillCustomRules.MaxHillSeconds);
                    hillNote.text = OptionsText.HillMoveNote(hillController != null ? hillController.NormalHillSeconds : -1f);
                }
            }
            eventValue.text = rules.EventTarget.ToString();
            PaintStepper(eventDown, edit && rules.EventTarget > 0);
            PaintStepper(eventUp, edit && rules.EventTarget < rules.EventLimit);
            eventsAll.interactable = eventsNone.interactable = edit;
            if (eventDuplicates != null) PaintRow(eventDuplicates, rules.eventDuplicates, edit);
            foreach (var (type, row) in eventRows) PaintRow(row, rules.AllowsEvent(type), edit);
            eventNote.text = OptionsText.EventNote(rules, pointedEvent);
            eventNote.color = pointedEvent >= 0 ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.OffText;
            if (race != null && itemValue != null)
            {
                itemValue.text = race.ItemTarget.ToString();
                PaintStepper(itemDown, edit && race.ItemTarget > 0);
                PaintStepper(itemUp, edit && race.ItemTarget < race.ItemLimit);
                PaintRow(itemDuplicates, race.itemDuplicates, edit);
                for (int i = 0; i < itemRows.Count; i++) PaintRow(itemRows[i], race.AllowsItem((RaceItemKind)i), edit);
            }
            if (survival != null && taskValue != null)
            {
                taskValue.text = "+" + survival.extraTasks;
                PaintStepper(taskDown, edit && survival.extraTasks > 0);
                PaintStepper(taskUp, edit && survival.extraTasks < SurvivalCustomRules.MaxExtraTasks);
            }
        }

        // Fill a row's box when it is on. Guests see the same rows but cannot click them.
        private static void PaintRow(CheckRowView row, bool on, bool edit)
        {
            row.button.interactable = edit;
            row.box.color = on ? ArcadeMenuKit.Teal : ArcadeLobbyScreen.DeepNavy;
            row.label.color = on ? Color.white : ArcadeLobbyScreen.OffText;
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
            // The lobby fades out so the page shows in its place, the same as the local Options pages.
            savedAlpha = controls.alpha;
            controls.alpha = 0;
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
            controls.alpha = savedAlpha;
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
            // King of the Hill's rules change when the host picks a Custom match won on time.
            ruleText.text = Rules();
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

        // Which mode's wording to use, found once when the page is built. The wording itself is shared
        // with the local Options pages.
        private OptionsText.Mode TextMode;
        private KingOfTheHillController hillController;

        private void FindMode()
        {
            hillController = FindFirstObjectByType<KingOfTheHillController>(FindObjectsInactive.Include);
            TextMode = hillController != null ? OptionsText.Mode.Hill
                : FindFirstObjectByType<HotPotatoController>(FindObjectsInactive.Include) != null ? OptionsText.Mode.Potato
                : session.HasMonsterRole ? OptionsText.Mode.Survival : OptionsText.Mode.Race;
        }

        // Use the same difficulty values as the existing local modes, including Inspector values for Normal.
        private string RuleValue(int level)
        {
            var potato = FindFirstObjectByType<HotPotatoController>(FindObjectsInactive.Include);
            if (potato != null) return OptionsText.PotatoHeading(potato.RoundSecondsFor(level));
            var hill = FindFirstObjectByType<KingOfTheHillController>(FindObjectsInactive.Include);
            if (hill != null) return OptionsText.HillHeading(hill.ScoreToWinFor(level), hill.RespawnSecondsFor(level));
            var timer = FindFirstObjectByType<GameTimer>(FindObjectsInactive.Include);
            return OptionsText.TimerHeading(timer != null ? timer.LimitForDifficulty(level) : 300f);
        }

        // The mode's rules, shown under the cards. King of the Hill's depend on the room's Custom choice.
        private string Rules()
            => OptionsText.Rules(TextMode, hillController != null ? hillController.HillSeconds : 0f, session.SupportsCustom ? session.MatchCustom : null);

        // A card's line under its name and its description, placed and styled like the local Options cards.
        private static (Text value, Text description) CardText(RectTransform inside, string value, string description)
        {
            var valueText = Label(inside, "Rule Value", value, 13, false, 16, 56, 350, 22);
            valueText.font = ArcadeMenuKit.MonoBoldFont;
            valueText.color = ArcadeLobbyScreen.SoftBlue;
            Stretch(valueText, 16);
            var descriptionText = Label(inside, "Description", description, 13, false, 16, 86, 350, 76);
            descriptionText.color = ArcadeMenuKit.Soft;
            Stretch(descriptionText, 16);
            return (valueText, descriptionText);
        }

        // A small heading inside a box, such as WHICH EVENTS CAN HAPPEN, in the same font as the local pages.
        private static void SubHeading(RectTransform box, string text)
        {
            var heading = Label(box, "Pick Heading", text, 12, false, 18, 80, 300, 20);
            heading.font = ArcadeMenuKit.MonoBoldFont;
            heading.color = ArcadeLobbyScreen.SoftBlue;
        }

        // Online only: who can change the options. It sits in the bottom bar where the local pages show their hint.
        private static Text AuthorityNote(RectTransform panel)
        {
            var text = Label(panel, "Authority Note", "", 14, false, PageLeft - PageInnerLeft, BarTop - PageInnerTop, PageRight - 190 - 24 - PageLeft, 72);
            text.font = ArcadeMenuKit.MonoBoldFont;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = ArcadeMenuKit.Navy;
            return text;
        }

        // A big page heading. Large text is hidden if it is even a little taller than its box, so it may overflow.
        private static void Heading(RectTransform panel, string name, string text, int size, float y, float height)
        {
            var heading = Label(panel, name, text, size, true, 28, y, 1000, height);
            heading.alignment = TextAnchor.MiddleLeft;
            heading.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // BACK or DONE in the bottom bar under the page, at its right edge, styled like the local pages' button.
        private static Button BarButton(RectTransform panel, string name, string text)
        {
            float x = PageRight - 190 - PageInnerLeft, y = BarTop + 8 - PageInnerTop;
            var shadow = Rect(panel, name + " Shadow", new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + 5, -y - 61), new Vector2(x + 195, -y - 5));
            shadow.gameObject.AddComponent<Image>().color = ArcadeMenuKit.Ink;
            var edge = Rect(panel, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y - 56), new Vector2(x + 190, -y));
            edge.gameObject.AddComponent<Image>().color = Color.white;
            var fill = Rect(edge, "Fill", Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
            fill.gameObject.AddComponent<Image>().color = ArcadeLobbyScreen.PanelNavy;
            var label = Label(fill, "Label", text, 20, true, 0, 0, 10, 10);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            var button = edge.gameObject.AddComponent<Button>();
            button.targetGraphic = fill.GetComponent<Image>();
            return button;
        }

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
