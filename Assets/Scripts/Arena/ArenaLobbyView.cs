using System.Collections.Generic;
using Escape4Now.Accounts;
using Escape4Now.Multiplayer;
using Escape4Now.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Escape4Now.Arena
{
    // Only setup presentation and UI choices live here. ArenaMatch still creates and validates the players.
    public sealed class ArenaLobbyView : MonoBehaviour
    {
        [SerializeField]
        private ArenaInterfaceStyle style;
        [SerializeField]
        private Text title, instructions, error;
        [SerializeField, Tooltip("Bottom help line. It hides while a setup error is showing.")]
        private Text hint;
        [SerializeField]
        private Button[] playerCounts;
        [SerializeField] private Button[] openSlots, previousSkins, nextSkins;
        [SerializeField] private Text[] skinLabels;
        [SerializeField] private Text playerSummary;
        [SerializeField] private Button back;
        [SerializeField, Tooltip("Saved controller panel built by the lobby editor script. Replaces the runtime panel when set.")]
        private LobbyControllerPanel controllerPanel;
        [SerializeField] private Color selectedCountColor = new Color(.212f, .945f, .804f);
        [SerializeField, Tooltip("PLAYER half of each card's PLAYER / BOT switch.")]
        private Button[] humanRoles;
        [SerializeField, Tooltip("BOT half of each card's PLAYER / BOT switch. Player 1 is always a person.")]
        private Button[] botRoles;
        [SerializeField, Tooltip("Badge at the top of each card. Reads PLAYER or BOT.")]
        private Text[] roleBadges;
        [SerializeField]
        private GameObject[] rows;
        [SerializeField]
        private InputField[] names;
        [SerializeField]
        private Dropdown[] controls, skins;
        [SerializeField]
        private Image[] portraits, identityStrips;
        [SerializeField]
        private Button start;
        [Header("Setup Defaults and Labels")]
        [SerializeField, Range(2, 4)]
        private int playerCount = 2;
        [SerializeField]
        private string defaultSkinLabel = "Default";
        [SerializeField]
        private string keyboardFormat = "Keyboard: {0}";
        [SerializeField]
        private string gamepadFormat = "Gamepad {0}";
        [SerializeField]
        private string[] movementHints =
        {
            "WASD",
            "Arrow keys",
            "IJKL",
            "Numpad 8456"
        };
        [SerializeField]
        private string[] tagHints =
        {
            "WASD + F",
            "Arrows + Right Ctrl",
            "IJKL + O",
            "Numpad 8456 + 0"
        };
        [Header("Controller Panel (built beside the setup panel at runtime)")]
        [SerializeField]
        private bool showControllerPanel = true;
        [SerializeField, Tooltip("Open controller options over the lobby so the arcade cards keep their normal size.")]
        private bool controllerPanelInOverlay = true;
        [SerializeField, Min(120)]
        private float controllerPanelWidth = 210;
        [SerializeField, Min(0)]
        private float controllerPanelGap = 16;
        private ArenaMatch match;
        // Which slots the computer plays. ArenaBotController drives these players during the match.
        private readonly bool[] botSlots = new bool[ControllerHandling.MaxSlots];
        private readonly GameObject[] padRows = new GameObject[ControllerHandling.MaxSlots];
        private readonly Text[] padNames = new Text[ControllerHandling.MaxSlots];
        private readonly Button[] padButtons = new Button[ControllerHandling.MaxSlots];
        private readonly Text[] padButtonLabels = new Text[ControllerHandling.MaxSlots];
        private readonly Button[] changeButtons = new Button[ControllerHandling.MaxSlots];
        private readonly Text[] changeLabels = new Text[ControllerHandling.MaxSlots];
        private Text padFooter;
        private RectTransform controllerOverlay;
        private Button controllerButton;
        private InputAction controllerCancel;
        // Race-style card parts (skin squares and the account row) and the login popup they open.
        private ArenaLockerCard[] lockerCards;
        private AccountLinkUI accountLinks;
        public int PlayerCount => playerCount;
        public ArenaInterfaceStyle Style => style;

        // Connect saved Unity widgets to the existing local setup options.
        public void Initialize(ArenaMatch owner, System.Action goBack)
        {
            match = owner;
            title.text = match.Title;
            instructions.text = match.Instructions;
            for (int i = 0; i < playerCounts.Length; i++)
            {
                int count = i + 2;
                playerCounts[i].onClick.AddListener(() => SetCount(count));
            }

            for (int i = 0; i < rows.Length; i++)
            {
                int slot = i;
                rows[i].GetComponent<PlayerColorView>()?.SetColor(match.GetPlayerColor(i));
                var skinOptions = new List<string>
                {
                    defaultSkinLabel
                };
                if (match.Skins != null)
                    for (int skin = 0; skin < match.Skins.Count; skin++)
                        skinOptions.Add(match.Skins.GetSkin(skin).skinName);
                skins[i].ClearOptions();
                skins[i].AddOptions(skinOptions);
                skins[i].onValueChanged.AddListener(value =>
                {
                    // A skin another player already has can't be picked; move on to the next free one.
                    if (SkinOwner(SkinOf(slot), slot) >= 0) StepSkin(slot, 1);
                    else RefreshPortrait(slot);
                });
                if (openSlots != null && i < openSlots.Length && openSlots[i] != null)
                    openSlots[i].onClick.AddListener(() => SetCount(slot + 1));
                if (previousSkins != null && i < previousSkins.Length)
                {
                    previousSkins[i].onClick.AddListener(() => StepSkin(slot, -1));
                    nextSkins[i].onClick.AddListener(() => StepSkin(slot, 1));
                }
                // Controls are no longer chosen here: ControllerHandling gives each slot its controller,
                // so the old dropdown just shows what this player will use.
                controls[i].interactable = false;
                if (humanRoles != null && i < humanRoles.Length && humanRoles[i] != null)
                {
                    humanRoles[i].onClick.AddListener(() => SetBot(slot, false));
                    botRoles[i].onClick.AddListener(() => SetBot(slot, true));
                }
                if (identityStrips[i] != null) identityStrips[i].color = match.GetPlayerColor(i);
                RefreshPortrait(i);
            }

            KeepSkinsUnique();
            start.onClick.AddListener(StartMatch);
            goBackToMenu = goBack;
            if (back != null) back.onClick.AddListener(() => goBack());
            // Bots never link an account.
            accountLinks = AccountLinkUI.Create(gameObject, names, slot => !IsBot(slot), match.GetPlayerColor);
            // Linking happens from each card's LINK ACCOUNT row, like the Race lobby, not a chain in the name box.
            accountLinks.NameChains = false;
            BuildLockerCards();
            ControllerHandling.AssignmentsChanged += Refresh;
            if (showControllerPanel)
                BuildControllerPanel();
            // The saved CONTROLLERS / VIBRATE panel beside WHO'S PLAYING, the same as Cobin's Race panel.
            if (controllerPanel != null)
                controllerPanel.BindLocal(slot => slot < playerCount, match.GetPlayerColor, IsBot);
            Refresh();
        }

        private void SetCount(int count)
        {
            playerCount = Mathf.Clamp(count, 2, rows.Length);
            // A player who just joined may start on a skin someone already has.
            KeepSkinsUnique();
            Refresh();
        }

        private bool IsBot(int slot) => slot > 0 && slot < botSlots.Length && botSlots[slot];

        // Lay every card out like the Race lobby's locker. The cards call back here for skins, bots and linking.
        private void BuildLockerCards()
        {
            var owner = new ArenaLockerCard.Owner
            {
                SkinCount = () => match.Skins != null ? match.Skins.Count : 0,
                SkinOf = SkinOf,
                SkinOwner = SkinOwner,
                SlotColor = match.GetPlayerColor,
                // A clicked square takes that skin when it is free; the dropdown change refreshes the portrait.
                PickSkin = (slot, skin) => { if (SkinUsable(skin) && SkinOwner(skin, slot) < 0) skins[slot].value = skin + 1; },
                IsBot = IsBot,
                ToggleLink = slot => accountLinks.ToggleLink(slot),
            };
            lockerCards = new ArenaLockerCard[rows.Length];
            for (int i = 0; i < rows.Length; i++)
                lockerCards[i] = new ArenaLockerCard((RectTransform)rows[i].transform, i, owner, AccountLinkUI.ChainSprite);
        }

        // Player 1 stays a person so there is always someone at the keyboard or controller.
        private void SetBot(int slot, bool bot)
        {
            if (slot <= 0 || slot >= botSlots.Length || botSlots[slot] == bot) return;
            // A linked player must be unlinked before their slot can become a bot, as in the Race lobby.
            if (bot && AccountService.IsLinked(slot)) return;
            botSlots[slot] = bot;
            names[slot].text = bot ? "BOT " + (slot + 1) : "Player " + (slot + 1);
            names[slot].interactable = !bot;
            Refresh();
        }

        // ---------- One skin per player, like the Race and Survival lobby ----------

        // The skin this player will wear. "Default" means the skin with the player's own number.
        private int SkinOf(int slot)
        {
            int chosen = skins[slot].value - 1;
            return chosen >= 0 ? chosen : slot;
        }

        // Another player in this match who already has the skin, or -1 when it is free.
        private int SkinOwner(int skin, int except)
        {
            for (int i = 0; i < playerCount && i < skins.Length; i++)
                if (i != except && SkinOf(i) == skin) return i;
            return -1;
        }

        private bool SkinUsable(int skin) => match.Skins != null && match.Skins.GetSkin(skin)?.IsValid == true;

        // The < and > arrows skip every skin another player is wearing.
        private void StepSkin(int slot, int direction)
        {
            if (match.Skins == null) return;
            int count = match.Skins.Count;
            int current = SkinOf(slot);
            for (int step = 1; step <= count; step++)
            {
                int candidate = ((current + direction * step) % count + count) % count;
                if (!SkinUsable(candidate) || SkinOwner(candidate, slot) >= 0) continue;
                if (skins[slot].value == candidate + 1) RefreshPortrait(slot);
                else skins[slot].value = candidate + 1;
                return;
            }
        }

        // Gives anyone sharing a skin with an earlier player the first skin nobody has.
        private void KeepSkinsUnique()
        {
            if (match.Skins == null) return;
            for (int i = 0; i < playerCount && i < skins.Length; i++)
            {
                int mine = SkinOf(i);
                bool shared = false;
                for (int j = 0; j < i; j++) shared |= SkinOf(j) == mine;
                if (!shared && SkinUsable(mine)) continue;
                for (int candidate = 0; candidate < match.Skins.Count; candidate++)
                {
                    bool taken = false;
                    for (int j = 0; j < i; j++) taken |= SkinOf(j) == candidate;
                    if (taken || !SkinUsable(candidate)) continue;
                    skins[i].value = candidate + 1;
                    break;
                }
            }
        }

        // ---------- Controller / Vibrate panel ----------

        // A side panel in the same style as the setup panel: each player's controller and a VIBRATE button.
        private void BuildControllerPanel()
        {
            var lobbyRect = (RectTransform)transform;
            Sprite sprite = GetComponent<Image>() != null ? GetComponent<Image>().sprite : null;
            float pad = style != null ? style.padding : 18;
            float gap = style != null ? style.gap : 10;

            if (controllerPanelInOverlay && back != null)
            {
                controllerOverlay = NewRect("Controller Overlay", lobbyRect);
                controllerOverlay.anchorMin = Vector2.zero;
                controllerOverlay.anchorMax = Vector2.one;
                controllerOverlay.offsetMin = controllerOverlay.offsetMax = Vector2.zero;
                AddImage(controllerOverlay, null, new Color(0, 0, 0, .7f));
                // Copy the project's Cancel action so keyboard and gamepad can both close the panel.
                controllerCancel = match.GamepadActions?.FindAction("UI/Cancel")?.Clone();
                controllerCancel?.Enable();
            }
            var panel = NewRect("Controller Panel", controllerOverlay != null ? controllerOverlay : lobbyRect);
            panel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            panel.anchorMin = panel.anchorMax = new Vector2(1, 1);
            panel.pivot = new Vector2(0, 1);
            panel.anchoredPosition = new Vector2(controllerPanelGap, 0);
            panel.sizeDelta = new Vector2(controllerPanelWidth, 0);
            if (controllerOverlay != null)
            {
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
                panel.anchoredPosition = Vector2.zero;
            }
            // Same look as the Race and Survival controller popup: navy panel, white border, dark block shadow.
            sprite = null;
            AddImage(panel, sprite, Escape4Now.Menus.ArcadeLobbyScreen.PanelNavy);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(4f, -4f);
            var shadow = panel.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Escape4Now.Menus.ArcadeLobbyScreen.CardNavy;
            shadow.effectDistance = new Vector2(10f, -10f);
            Color accent = Escape4Now.Menus.ArcadeLobbyScreen.EdgeBlue;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)pad, (int)pad, (int)pad, (int)pad);
            layout.spacing = gap;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            AddText(panel, "Title", "CONTROLLERS", style != null ? style.headingSize : 18, true, StyleColor(s => s.text, Color.white), 28);
            AddText(panel, "Subtitle", "Press VIBRATE to find which controller is yours.", style != null ? style.smallSize : 12, false, Escape4Now.Menus.ArcadeLobbyScreen.SoftBlue, 34);

            for (int i = 0; i < ControllerHandling.MaxSlots; i++)
            {
                int slot = i;
                var row = NewRect("Player " + (i + 1), panel);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
                AddImage(row, sprite, Escape4Now.Menus.ArcadeLobbyScreen.CardNavy);

                var strip = NewRect("Identity", row);
                strip.anchorMin = new Vector2(0, 0);
                strip.anchorMax = new Vector2(0, 1);
                strip.pivot = new Vector2(0, .5f);
                strip.sizeDelta = new Vector2(6, 0);
                AddImage(strip, null, match.GetPlayerColor(i));

                var label = AddText(row, "Player", "P" + (i + 1), style != null ? style.bodySize : 14, true, match.GetPlayerColor(i), 0);
                Place(label.rectTransform, new Vector2(14, -6), new Vector2(40, 24));
                padNames[i] = AddText(row, "Device", "", style != null ? style.smallSize : 12, false, Escape4Now.Menus.ArcadeLobbyScreen.SoftBlue, 0);
                Place(padNames[i].rectTransform, new Vector2(52, -6), new Vector2(controllerPanelWidth - pad * 2 - 58, 24));

                // Left: VIBRATE (USE KEYS while waiting). Right: CHANGE (CANCEL while waiting).
                padButtons[i] = RowButton(row, sprite, accent, new Vector2(0, .55f), new Vector2(14, -4), out padButtonLabels[i], () =>
                {
                    if (ControllerHandling.ListeningSlot == slot) ControllerHandling.ClearSlot(slot);
                    else ControllerHandling.Vibrate(slot);
                });
                changeButtons[i] = RowButton(row, sprite, Escape4Now.Menus.ArcadeLobbyScreen.DeepNavy, new Vector2(.55f, 1), new Vector2(4, -8), out changeLabels[i], () =>
                {
                    if (ControllerHandling.ListeningSlot == slot) ControllerHandling.CancelAssign();
                    else ControllerHandling.BeginAssign(slot);
                });
                padRows[i] = row.gameObject;
            }

            padFooter = AddText(panel, "Connected", "", style != null ? style.smallSize : 12, false, Escape4Now.Menus.ArcadeLobbyScreen.Tape, 22);

            if (controllerOverlay != null)
            {
                var close = AddText(panel, "Close", "CLOSE", style != null ? style.bodySize : 14, true, Color.white, 32);
                close.alignment = TextAnchor.MiddleCenter;
                close.raycastTarget = true;
                close.gameObject.AddComponent<Button>().onClick.AddListener(() => ShowControllerPanel(false));
                // Reuse the existing navigation button so its font, border and label padding match.
                controllerButton = Instantiate(back, lobbyRect);
                controllerButton.name = "Controller Settings";
                controllerButton.onClick = new Button.ButtonClickedEvent();
                var opener = (RectTransform)controllerButton.transform;
                var backRect = (RectTransform)back.transform;
                opener.anchorMin = backRect.anchorMin;
                opener.anchorMax = backRect.anchorMax;
                opener.pivot = backRect.pivot;
                opener.sizeDelta = backRect.sizeDelta;
                opener.anchoredPosition = backRect.anchoredPosition - Vector2.right * (backRect.rect.width + controllerPanelGap);
                controllerButton.GetComponentInChildren<Text>().text = "CONTROLLERS";
                controllerButton.onClick.AddListener(() => ShowControllerPanel(true));
                ShowControllerPanel(false);
            }

            // Keep both panels on screen: the setup panel shrinks a little when the window is narrow.
            var responsive = GetComponent<ResponsivePanel>();
            if (responsive != null && controllerOverlay == null)
                responsive.ReservedRightWidth = (controllerPanelWidth + controllerPanelGap) * 2;
        }

        // Open or close controller setup without leaving the player-selection screen.
        private void ShowControllerPanel(bool visible)
        {
            controllerOverlay.gameObject.SetActive(visible);
            if (visible) controllerOverlay.SetAsLastSibling();
            else ControllerHandling.CancelAssign();
            EventSystem.current?.SetSelectedGameObject(visible ? changeButtons[0].gameObject : controllerButton.gameObject);
        }

        // Where each skin portrait rests, so the bob always returns to the same spot.
        private Vector2[] portraitRest;

        // The same skin bob the Race and Survival lobby draws (ArcadeLobbyScreen.DrawSkinPreview):
        // 1.8 seconds per bob, up to 5 pixels high, each player 0.3 seconds behind the one before.
        private void BobPortraits()
        {
            if (portraits == null) return;
            if (portraitRest == null || portraitRest.Length != portraits.Length)
            {
                portraitRest = new Vector2[portraits.Length];
                for (int i = 0; i < portraits.Length; i++)
                {
                    if (portraits[i] == null) continue;
                    CenterPivot(portraits[i].rectTransform);
                    portraitRest[i] = portraits[i].rectTransform.anchoredPosition;
                }
            }
            float t = Time.unscaledTime;
            for (int i = 0; i < portraits.Length; i++)
            {
                if (portraits[i] == null) continue;
                float bob = Mathf.Sin((t + i * 0.3f) * Mathf.PI * 2f / 1.8f) * 2.5f - 2.5f;
                // The Race lobby measures down the screen; the Canvas measures up, so the sign flips.
                portraits[i].rectTransform.anchoredPosition = portraitRest[i] + new Vector2(0, -bob);
            }
        }

        // A kept-aspect Image lines its sprite up with the pivot, so a top-left pivot pushed the narrow skin
        // to the left of its box. A centered pivot (same box on screen) draws it in the middle, like the Race lobby.
        private static void CenterPivot(RectTransform rect)
        {
            Vector2 center = new Vector2(.5f, .5f);
            rect.anchoredPosition += Vector2.Scale(center - rect.pivot, rect.sizeDelta);
            rect.pivot = center;
        }

        // Refresh controller feedback and let Cancel close assignment or the controller panel.
        private void Update()
        {
            BobPortraits();
            StepSkinsWithShoulders();
            if (BackPressed()) return;
            if (lockerCards != null)
            {
                foreach (var card in lockerCards) card.Refresh();
                // Linking or unlinking can change whether BOT is allowed, so the switch is repainted too.
                RefreshRoles();
            }
            if (padFooter == null)
                return;
            for (int i = 0; i < padButtons.Length; i++)
                if (padButtonLabels[i] != null && padButtons[i].interactable && ControllerHandling.ListeningSlot != i)
                    padButtonLabels[i].text = ControllerHandling.IsVibrating(i) ? "BZZZ!" : "VIBRATE";
            if (controllerCancel?.WasPressedThisFrame() == true)
            {
                if (ControllerHandling.ListeningSlot >= 0) ControllerHandling.CancelAssign();
                else if (controllerOverlay != null && controllerOverlay.gameObject.activeSelf) ShowControllerPanel(false);
            }
        }

        private System.Action goBackToMenu;
        private ArenaOptionsOverlay options;
        private Text[] previousHints, nextHints;

        // Each player's own controller changes their skin with the shoulder buttons (LB / RB, or L1 / R1),
        // and the button names sit under that card's < and > arrows. Keyboard players and bots get no hint.
        private void StepSkinsWithShoulders()
        {
            if (previousSkins == null || nextSkins == null) return;
            if (previousHints == null) BuildShoulderHints();
            if (options == null) options = FindFirstObjectByType<ArenaOptionsOverlay>();
            bool blocked = options != null && options.BlocksBack
                || controllerOverlay != null && controllerOverlay.gameObject.activeSelf;
            for (int i = 0; i < previousHints.Length; i++)
            {
                var pad = i < playerCount && !IsBot(i) ? ControllerHandling.GetGamepad(i) : null;
                SetHint(previousHints[i], pad != null ? Escape4Now.Input.ControllerGlyphs.LeftShoulder(pad) : null);
                SetHint(nextHints[i], pad != null ? Escape4Now.Input.ControllerGlyphs.RightShoulder(pad) : null);
                if (pad == null || blocked) continue;
                if (pad.leftShoulder.wasPressedThisFrame) StepSkin(i, -1);
                if (pad.rightShoulder.wasPressedThisFrame) StepSkin(i, 1);
            }
        }

        private void BuildShoulderHints()
        {
            int count = Mathf.Min(previousSkins.Length, nextSkins.Length);
            previousHints = new Text[count];
            nextHints = new Text[count];
            for (int i = 0; i < count; i++)
            {
                previousHints[i] = ShoulderHint(previousSkins[i]);
                nextHints[i] = ShoulderHint(nextSkins[i]);
            }
        }

        // A small label hanging just under an arrow button.
        private Text ShoulderHint(Button arrow)
        {
            if (arrow == null) return null;
            var rect = NewRect("Shoulder Hint", arrow.transform);
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -2);
            rect.sizeDelta = new Vector2(16, 16);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Escape4Now.Menus.ArcadeMenuKit.MonoBoldFont;
            text.fontSize = 11;
            text.alignment = TextAnchor.UpperCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Escape4Now.Menus.ArcadeLobbyScreen.Tape;
            text.raycastTarget = false;
            return text;
        }

        private static void SetHint(Text hint, string label)
        {
            if (hint == null) return;
            bool show = !string.IsNullOrEmpty(label);
            if (hint.gameObject.activeSelf != show) hint.gameObject.SetActive(show);
            if (show) hint.text = label;
        }

        // Escape, a controller's Select (View / Share) or East (B / Circle) goes back to the main menu.
        // The controller panel and the account popup keep their own Escape/Cancel, and so does a name being typed.
        private bool BackPressed()
        {
            if (goBackToMenu == null) return false;
            var keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool padBack = false;
            foreach (var pad in Gamepad.all)
                padBack |= pad.selectButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
            if (!escape && !padBack) return false;
            if (ControllerHandling.ListeningSlot >= 0) return false;
            if (controllerOverlay != null && controllerOverlay.gameObject.activeSelf) return false;
            if (accountLinks != null && accountLinks.IsPopupOpen) return false;
            if (options == null) options = FindFirstObjectByType<ArenaOptionsOverlay>();
            if (options != null && options.BlocksBack) return false;
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            var field = selected != null ? selected.GetComponent<InputField>() : null;
            if (field != null && field.isFocused) return false;
            goBackToMenu();
            return true;
        }

        private void RefreshControllerPanel()
        {
            if (padFooter == null)
                return;
            int listening = ControllerHandling.ListeningSlot;
            int[] layouts = ControllerHandling.GetKeyboardLayouts(playerCount);
            for (int i = 0; i < padRows.Length; i++)
            {
                padRows[i].SetActive(i < playerCount);
                bool connected = ControllerHandling.GetGamepad(i) != null;
                bool waiting = listening == i;
                // Keyboard players see their keys here on the setup screen (they are not shown during the match).
                padNames[i].text = waiting ? "PRESS ANY BUTTON"
                    : !connected && i < layouts.Length && layouts[i] >= 0 ? KeyboardKeys(layouts[i]).ToUpperInvariant()
                    : ControllerHandling.DescribeSlot(i);
                padButtons[i].interactable = connected || waiting;
                padButtonLabels[i].text = waiting ? "USE KEYS" : connected ? "VIBRATE" : "NO PAD";
                changeLabels[i].text = waiting ? "CANCEL" : "CHANGE";
            }
            int count = ControllerHandling.ConnectedCount;
            padFooter.text = listening >= 0 ? "Press a button on the controller for P" + (listening + 1) + "."
                : count == 0 ? "No controllers connected."
                : count + (count == 1 ? " controller connected." : " controllers connected.") + " CHANGE moves one to that player.";
        }

        // A button laid out across part of a row's bottom (xRange is the 0-1 share of the row width).
        private Button RowButton(RectTransform row, Sprite sprite, Color color, Vector2 xRange, Vector2 inset, out Text label, UnityEngine.Events.UnityAction onClick)
        {
            var rect = NewRect("Button", row);
            rect.anchorMin = new Vector2(xRange.x, 0);
            rect.anchorMax = new Vector2(xRange.y, 0);
            rect.pivot = new Vector2(.5f, 0);
            rect.offsetMin = new Vector2(inset.x, 8);
            rect.offsetMax = new Vector2(inset.y, 40);
            var image = AddImage(rect, sprite, color);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            label = AddText(rect, "Label", "", style != null ? style.smallSize : 12, true, StyleColor(s => s.text, Color.white), 0);
            label.alignment = TextAnchor.MiddleCenter;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            return button;
        }

        private Color StyleColor(System.Func<ArenaInterfaceStyle, Color> pick, Color fallback) => style != null ? pick(style) : fallback;

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image AddImage(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text AddText(RectTransform parent, string name, string content, int size, bool bold, Color color, float height)
        {
            var rect = NewRect(name, parent);
            if (height > 0)
                rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var text = rect.gameObject.AddComponent<Text>();
            // Lobby fonts: Bungee for headings and buttons, Space Mono for everything else.
            text.font = bold ? Escape4Now.Menus.ArcadeMenuKit.Bungee : Escape4Now.Menus.ArcadeMenuKit.MonoFont;
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rect, Vector2 topLeft, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = size;
        }

        private void OnDestroy()
        {
            ControllerHandling.AssignmentsChanged -= Refresh;
            controllerCancel?.Dispose();
        }

        // Show "Controller 1" or the keyboard layout this slot will get with the current controllers.
        private void RefreshControls()
        {
            int[] layouts = ControllerHandling.GetKeyboardLayouts(playerCount);
            for (int i = 0; i < controls.Length; i++)
            {
                string label;
                if (i >= layouts.Length)
                    label = "";
                else if (IsBot(i))
                    label = "Computer";
                else if (layouts[i] < 0)
                    label = string.Format(gamepadFormat, i + 1);
                else
                    label = string.Format(keyboardFormat, KeyboardKeys(layouts[i]));
                controls[i].ClearOptions();
                controls[i].AddOptions(new List<string> { label });
                controls[i].SetValueWithoutNotify(0);
                controls[i].RefreshShownValue();
            }
        }

        // The keys a keyboard player uses: Player 1's come from the Input System bindings, Players 2-4 use the backup
        // layouts. The layout's action key is Pass in Hot Potato and Attack in King of the Hill.
        private string KeyboardKeys(int layout)
        {
            if (layout == 0)
                return PrimaryKeyboardHint();
            string[] hints = tagHints.Length > 0 ? tagHints : movementHints;
            return hints.Length > 0 ? hints[Mathf.Clamp(layout, 0, hints.Length - 1)] : "";
        }

        // Player 1's keyboard keys, read from the Input System bindings (e.g. "WASD + ENTER").
        private string PrimaryKeyboardHint()
        {
            var playerMap = match.GamepadActions != null ? match.GamepadActions.FindActionMap("Player") : null;
            if (playerMap == null)
                return movementHints.Length > 0 ? movementHints[0] : "";
            var labels = new List<string>();
            InputBindingHints.GetPrimaryLabels(playerMap.FindAction("Move"), "Keyboard&Mouse", labels);
            string move = labels.TrueForAll(l => l.Length == 1) ? string.Concat(labels) : string.Join("/", labels);
            InputBindingHints.GetPrimaryLabels(playerMap.FindAction(match is KingOfTheHillController ? "Attack" : "Potato Pass"), "Keyboard&Mouse", labels);
            return labels.Count > 0 ? move + " + " + labels[0] : move;
        }

        // A two-player lobby takes only two rows. Layout groups move the footer up automatically.
        private void Refresh()
        {
            if (match == null)
                return;
            RefreshControls();
            RefreshControllerPanel();
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].SetActive(i < playerCount);
                if (openSlots != null && i < openSlots.Length && openSlots[i] != null)
                    openSlots[i].gameObject.SetActive(i >= playerCount);
            }
            int bots = 0;
            for (int i = 0; i < playerCount; i++)
                if (IsBot(i)) bots++;
            if (playerSummary != null)
                playerSummary.text = (playerCount - bots) + (playerCount - bots == 1 ? " PLAYER" : " PLAYERS")
                    + (bots > 0 ? " · " + bots + (bots == 1 ? " BOT" : " BOTS") : "");
            RefreshRoles();
            for (int i = 0; i < playerCounts.Length; i++)
                ArcadeChip.Paint(playerCounts[i].transform, i + 2 == playerCount, selectedCountColor);
        }

        // Light the chosen half of each PLAYER / BOT switch in the player's color, like the Race lobby.
        private void RefreshRoles()
        {
            if (humanRoles == null || botRoles == null)
                return;
            for (int i = 0; i < humanRoles.Length && i < botRoles.Length; i++)
            {
                if (humanRoles[i] == null || botRoles[i] == null) continue;
                bool bot = IsBot(i);
                Color color = match.GetPlayerColor(i);
                PaintRole(humanRoles[i], !bot, color, true);
                bool canBot = i > 0 && (bot || !AccountService.IsLinked(i));
                PaintRole(botRoles[i], bot, color, canBot);
                botRoles[i].interactable = canBot;
                if (roleBadges != null && i < roleBadges.Length && roleBadges[i] != null)
                    roleBadges[i].text = bot ? "BOT" : "PLAYER";
            }
        }

        // Use the player color to show which role is selected, and dim unavailable choices.
        private static void PaintRole(Button half, bool selected, Color color, bool enabled)
        {
            var face = half.targetGraphic as Image;
            if (face != null) face.color = selected ? color : Escape4Now.Menus.ArcadeLobbyScreen.DeepNavy;
            var label = half.GetComponentInChildren<Text>();
            if (label == null) return;
            Color off = Escape4Now.Menus.ArcadeLobbyScreen.OffText;
            label.color = selected ? Escape4Now.Menus.ArcadeMenuKit.Ink : enabled ? off : new Color(off.r, off.g, off.b, .35f);
        }

        // Preview the selected existing skin without changing the match skin assignments.
        private void RefreshPortrait(int slot)
        {
            int chosen = skins[slot].value - 1;
            var skin = match.Skins != null ? match.Skins.GetSkin(chosen >= 0 ? chosen : slot) : null;
            portraits[slot].sprite = skin != null ? skin.front : null;
            portraits[slot].enabled = portraits[slot].sprite != null;
            // Always the skin's number, like the Race lobby. "Default" is just the skin with the player's own number.
            if (skinLabels != null && slot < skinLabels.Length)
                skinLabels[slot].text = match.Skins != null && match.Skins.Count > 0
                    ? "SKIN " + (SkinOf(slot) + 1) + " / " + match.Skins.Count
                    : "NO SKIN";
        }

        public void StartMatch()
        {
            KeepSkinsUnique();
            var labels = new string[playerCount];
            var looks = new int[playerCount];
            var bots = new bool[playerCount];
            for (int i = 0; i < playerCount; i++)
            {
                bots[i] = IsBot(i);
                labels[i] = names[i].text;
                looks[i] = SkinOf(i);
            }
            // Bots get a random name from Bot Names, never one a player is using.
            labels = Escape4Now.Player.BotNameList.Assign(bots, labels);

            match.StartMatch(playerCount, labels, looks, bots);
            bool failed = !string.IsNullOrEmpty(match.Error);
            error.text = match.Error;
            error.gameObject.SetActive(failed);
            if (hint != null) hint.gameObject.SetActive(!failed);
        }
    }
}
