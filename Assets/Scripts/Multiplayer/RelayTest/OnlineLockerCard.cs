using System.Collections.Generic;
using Escape4Now.Menus;
using Escape4Now.UI;
using UnityEngine;
using UnityEngine.UI;
using Style = Escape4Now.Menus.ArcadeLobbyScreen;

namespace Escape4Now.Multiplayer.RelayTesting
{
    // A local-style locker frame with room-specific empty and occupied states.
    // The extra parts (skin squares, chain icons, monster colors and the SURVIVOR / MONSTER switch) are built
    // when the game runs, so the saved online scenes match the offline Race and Survival lockers without re-authoring.
    public sealed class OnlineLockerCard : MonoBehaviour
    {
        [SerializeField] private GameObject occupied, empty;
        [SerializeField] private Text emptyLabel, skin;
        [SerializeField] private Button previous, next;

        // Same numbers the offline locker uses (ArcadeLobbyScreen).
        private static readonly Color MonsterCard = ArcadeMenuKit.Hex("#3a1024");
        private const float Left = 14, Inner = 162, FrameTop = 50, FullFrame = 150, SurvivalFrame = 118;
        private const float SquareSize = 14, SquareGap = 4;

        private sealed class SkinSquare
        {
            public RectTransform root;
            public Image fill, strike;
            public Image[] edges;
            public Button button;
        }

        private sealed class RoleHalf
        {
            public Image face;
            public Text label;
            public Button button;
        }

        private OnlineRaceSession session;
        private bool built, survival;
        private int slot = -1;
        private Image cardFill;
        private RectTransform squareRow;
        private readonly List<SkinSquare> squares = new List<SkinSquare>();
        private readonly List<Image> nameChain = new List<Image>();
        private RoleHalf survivorHalf, monsterHalf;
        private RectTransform portrait;
        private Vector2 portraitRest;

        // Connect this card's skin arrows to the local room profile.
        public void Bind(OnlineRaceSession session)
        {
            this.session = session;
            previous.onClick.AddListener(() => session.CycleProfileSkin(-1));
            next.onClick.AddListener(() => session.CycleProfileSkin(1));
        }

        // Show the correct occupied, open, bot or closed card and allow only local skin changes.
        public void Present(bool connected, bool available, bool bot, bool local, string skinLabel, Color color)
        {
            GetComponent<PlayerColorView>()?.SetColor(color);
            occupied.SetActive(connected);
            empty.SetActive(!connected);
            emptyLabel.text = !available ? "CLOSED" : bot ? "BOT SLOT" : "AWAITING PLAYER";
            previous.gameObject.SetActive(local);
            next.gameObject.SetActive(local);
            skin.text = skinLabel;
        }

        // Runs after Present every frame: paints the parts that match the offline locker.
        public void Refresh(int seat, bool connected)
        {
            if (session == null) return;
            slot = seat;
            if (!built) Build();
            RefreshShoulders(connected);
            if (!connected) return;

            Color color = session.SlotColor(slot);
            bool isMonster = survival && session.MonsterSlot == slot;
            if (cardFill != null) cardFill.color = isMonster ? MonsterCard : Style.CardNavy;
            foreach (var link in nameChain) link.color = color;
            RefreshSquares(color);
            if (survival) RefreshRoleSwitch(color, isMonster);
            BobPortrait();
        }

        private Text previousHint, nextHint;

        // This computer's own card: its controller (the first device slot, as in online play) changes the skin with
        // LB / RB (L1 / R1 on PlayStation), and those names sit under the < and > arrows. Keyboard players see none.
        private void RefreshShoulders(bool connected)
        {
            if (previousHint == null) previousHint = ShoulderHint(previous);
            if (nextHint == null) nextHint = ShoulderHint(next);
            bool local = connected && slot == session.LocalSlot && previous.gameObject.activeInHierarchy;
            var pad = local ? ControllerHandling.GetGamepad(0) : null;
            ShowHint(previousHint, pad != null ? Escape4Now.Input.ControllerGlyphs.LeftShoulder(pad) : null);
            ShowHint(nextHint, pad != null ? Escape4Now.Input.ControllerGlyphs.RightShoulder(pad) : null);
            if (pad == null || !session.CanEditProfile) return;
            if (pad.leftShoulder.wasPressedThisFrame) session.CycleProfileSkin(-1);
            if (pad.rightShoulder.wasPressedThisFrame) session.CycleProfileSkin(1);
        }

        private static Text ShoulderHint(Button arrow)
        {
            var go = new GameObject("Shoulder Hint", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(arrow.transform, false);
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -2);
            rect.sizeDelta = new Vector2(16, 16);
            var text = go.AddComponent<Text>();
            text.font = ArcadeMenuKit.MonoBoldFont;
            text.fontSize = 11;
            text.alignment = TextAnchor.UpperCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Style.Tape;
            text.raycastTarget = false;
            go.SetActive(false);
            return text;
        }

        private static void ShowHint(Text hint, string label)
        {
            bool show = !string.IsNullOrEmpty(label);
            if (hint.gameObject.activeSelf != show) hint.gameObject.SetActive(show);
            if (show) hint.text = label;
        }

        // The same skin bob the Race and Survival lobby draws (ArcadeLobbyScreen.DrawSkinPreview):
        // 1.8 seconds per bob, up to 5 pixels high, each player 0.3 seconds behind the one before.
        private void BobPortrait()
        {
            if (portrait == null) return;
            float bob = Mathf.Sin((Time.unscaledTime + slot * 0.3f) * Mathf.PI * 2f / 1.8f) * 2.5f - 2.5f;
            // The Race lobby measures down the screen; the Canvas measures up, so the sign flips.
            portrait.anchoredPosition = portraitRest + new Vector2(0, -bob);
        }

        // ---- Skin squares: yours is filled in your color, another player's is crossed out in theirs,
        // and an open square can be clicked to take that skin.
        private void RefreshSquares(Color color)
        {
            int count = session.SkinCount;
            if (count != squares.Count) BuildSquares(count);
            bool canPick = session.CanEditProfile && slot == session.LocalSlot;
            for (int s = 0; s < squares.Count; s++)
            {
                var square = squares[s];
                int owner = session.SkinHolder(s);
                bool mine = owner == slot || owner < 0 && session.ProfileSkinIndex(slot) == s;
                bool taken = !mine && owner >= 0;
                square.fill.color = mine ? color : taken ? ArcadeMenuKit.WithAlpha(session.SlotColor(owner), .4f) : Color.clear;
                square.strike.enabled = taken;
                foreach (var edge in square.edges)
                {
                    edge.enabled = !taken;
                    edge.color = mine ? Color.white : Style.DashBlue;
                }
                square.button.interactable = canPick && !mine && !taken;
            }
        }

        private void BuildSquares(int count)
        {
            foreach (var square in squares) Destroy(square.root.gameObject);
            squares.Clear();
            if (count <= 0) return;
            float size = Mathf.Min(SquareSize, (Inner - (count - 1) * SquareGap) / count);
            float startX = (Inner - (count * size + (count - 1) * SquareGap)) * .5f;
            for (int s = 0; s < count; s++)
            {
                var root = Rect(squareRow, "Skin " + (s + 1), startX + s * (size + SquareGap), 0, size, size);
                var fill = Box(root, "Fill", 0, 0, size, size, Color.clear);
                fill.raycastTarget = true;
                var edges = new[]
                {
                    Box(root, "Top", 0, 0, size, 2, Style.DashBlue),
                    Box(root, "Bottom", 0, size - 2, size, 2, Style.DashBlue),
                    Box(root, "Left", 0, 0, 2, size, Style.DashBlue),
                    Box(root, "Right", size - 2, 0, 2, size, Style.DashBlue),
                };
                var strike = Box(root, "Taken Line", 0, size * .5f - 1, size, 2, Style.DeepNavy);
                var button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = fill;
                button.transition = Selectable.Transition.None;
                int pick = s;
                button.onClick.AddListener(() => session.SelectProfileSkin(pick));
                squares.Add(new SkinSquare { root = root, fill = fill, strike = strike, edges = edges, button = button });
            }
        }

        // ---- SURVIVOR / MONSTER switch. Everyone sees who the monster is; only the host can change it.
        private void RefreshRoleSwitch(Color color, bool isMonster)
        {
            bool canChange = session.IsHost && !session.Playing;
            Paint(survivorHalf, !isMonster, color, canChange);
            Paint(monsterHalf, isMonster, ArcadeMenuKit.Red, canChange);
        }

        private static void Paint(RoleHalf half, bool on, Color onColor, bool canChange)
        {
            half.face.color = on ? onColor : Style.DeepNavy;
            half.label.color = on ? ArcadeMenuKit.Ink : Style.OffText;
            half.button.interactable = canChange && !on;
        }

        // ---- One-time layout: moves the saved parts and adds the new ones.
        private void Build()
        {
            built = true;
            survival = session.HasMonsterRole;
            var card = occupied.transform;
            cardFill = Find<Image>(card, "Locker Frame Fill");

            float frameH = survival ? SurvivalFrame : FullFrame;
            if (survival) ShrinkPortraitFrame(card, frameH);
            float y = FrameTop + frameH + 6;

            squareRow = Rect(card, "Skin Squares", Left, y, Inner, SquareSize);
            y += SquareSize + 6;

            // Name box with the account chain on the right, like a linked offline player.
            float nameH = survival ? 38 : 40;
            Place(Find<RectTransform>(card, "Account Name Border"), y, nameH);
            Place(Find<RectTransform>(card, "Account Name Fill"), y + 2, nameH - 4);
            var name = Find<RectTransform>(card, "Player Name");
            if (name != null)
            {
                Place(name, y, nameH);
                name.sizeDelta = new Vector2(Inner - 50, nameH);
            }
            nameChain.AddRange(Chain(card, Left + Inner - 30, y + nameH * .5f - 6, 20, 12, Color.white));
            y += nameH + 8;

            float rowH = 34;
            if (survival)
            {
                BuildRoleSwitch(card, y, rowH);
                y += rowH + 8;
            }

            var badge = Find<RectTransform>(card, "Ready Badge");
            Place(badge, y, rowH);
            Place(Find<RectTransform>(badge, "Ready Text"), 0, rowH);
            y += rowH + 8;

            var account = Find<RectTransform>(card, "Signed In Badge");
            Place(account, y, rowH);
            BuildLoggedInRow(account, rowH);

            portrait = Find<RectTransform>(card, "Skin Portrait");
            if (portrait != null)
            {
                CenterPivot(portrait);
                portraitRest = portrait.anchoredPosition;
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

        // Survival lockers use the shorter offline skin window so the role switch fits underneath.
        private void ShrinkPortraitFrame(Transform card, float frameH)
        {
            var dashes = new List<GameObject>();
            foreach (Transform child in card)
                if (child.name.EndsWith(" Dash")) dashes.Add(child.gameObject);
            foreach (var dash in dashes) Destroy(dash);
            Place(Find<RectTransform>(card, "Portrait Frame"), FrameTop, frameH);
            DashedBorder(card, Left, FrameTop, Inner, frameH, 2, Style.DashBlue);
            Place(Find<RectTransform>(card, "Skin Portrait"), FrameTop + 8, frameH - 34);
            float arrowY = FrameTop + frameH * .5f - 18;
            Place(previous.transform as RectTransform, arrowY, 36);
            Place(next.transform as RectTransform, arrowY, 36);
            Place(skin.rectTransform, FrameTop + frameH - 22, 16);
            // Keep the arrows and skin number above the new dashes.
            previous.transform.SetAsLastSibling();
            next.transform.SetAsLastSibling();
            skin.transform.SetAsLastSibling();
        }

        private void BuildRoleSwitch(Transform card, float y, float h)
        {
            var frame = Box(card, "Role Switch", Left, y, Inner, h, Style.DashBlue).rectTransform;
            float half = (Inner - 4) * .5f;
            survivorHalf = Half(frame, "SURVIVOR", 2, half, h - 4);
            monsterHalf = Half(frame, "MONSTER", 2 + half, half, h - 4);
            survivorHalf.button.onClick.AddListener(() => { if (session.MonsterSlot == slot) session.SetMonsterRole(-1); });
            monsterHalf.button.onClick.AddListener(() => session.SetMonsterRole(slot));
        }

        private static RoleHalf Half(RectTransform parent, string label, float x, float w, float h)
        {
            var face = Box(parent, label, x, 2, w, h, Style.DeepNavy);
            face.raycastTarget = true;
            var text = Label(face.rectTransform, label, 12, 0, 0, w, h);
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            return new RoleHalf { face = face, label = text, button = button };
        }

        // The LOGGED IN row gets the chain icon in front of its text, like the offline lobby.
        private static void BuildLoggedInRow(RectTransform account, float h)
        {
            if (account == null) return;
            var label = Find<Text>(account, "Account Label");
            if (label == null) return;
            float textW = label.preferredWidth;
            float total = 24 + 8 + textW;
            float x = (Inner - total) * .5f;
            Chain(account, x, h * .5f - 7, 24, 14, ArcadeMenuKit.Ink);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x + 32, 0);
            rect.sizeDelta = new Vector2(textW + 4, h);
            label.alignment = TextAnchor.MiddleLeft;
        }

        // ---- Small UI helpers using the same top-left layout numbers as OnlineLobbyAuthoring.
        private static T Find<T>(Transform parent, string name) where T : Component
        {
            var child = parent != null ? parent.Find(name) : null;
            return child != null ? child.GetComponent<T>() : null;
        }

        private static void Place(RectTransform rect, float y, float h)
        {
            if (rect == null) return;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, h);
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(Transform parent, string value, int size, float x, float y, float w, float h)
        {
            var text = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            text.font = ArcadeMenuKit.Bungee;
            text.fontSize = size;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        private static void DashedBorder(Transform parent, float x, float y, float width, float height, float stroke, Color color)
        {
            const float step = 12f, dash = 7f;
            for (float i = 0; i < width; i += step)
            {
                float length = Mathf.Min(dash, width - i);
                Box(parent, "Top Dash", x + i, y, length, stroke, color);
                Box(parent, "Bottom Dash", x + i, y + height - stroke, length, stroke, color);
            }
            for (float i = 0; i < height; i += step)
            {
                float length = Mathf.Min(dash, height - i);
                Box(parent, "Left Dash", x, y + i, stroke, length, color);
                Box(parent, "Right Dash", x + width - stroke, y + i, stroke, length, color);
            }
        }

        // Two overlapping rings, the same chain shape the offline lobby draws.
        private static List<Image> Chain(Transform parent, float x, float y, float w, float h, Color color)
        {
            var root = Rect(parent, "Chain Icon", x, y, w, h);
            var links = new List<Image>();
            float radius = h * .5f;
            Ring(root, radius, radius, radius, color, links);
            Ring(root, w - radius, radius, radius, color, links);
            return links;
        }

        private static void Ring(Transform parent, float cx, float cy, float radius, Color color, List<Image> links)
        {
            const int segments = 14;
            float length = 2 * Mathf.PI * radius / segments + .8f;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                var image = Box(parent, "Link", 0, 0, length, 2, color);
                var rect = image.rectTransform;
                rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(cx + (radius - 1) * Mathf.Cos(angle), -(cy + (radius - 1) * Mathf.Sin(angle)));
                rect.localRotation = Quaternion.Euler(0, 0, 90 - angle * Mathf.Rad2Deg);
                links.Add(image);
            }
        }
    }
}
