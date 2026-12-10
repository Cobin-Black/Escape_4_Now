using System;
using System.Collections.Generic;
using Escape4Now.Accounts;
using Escape4Now.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Style = Escape4Now.Menus.ArcadeLobbyScreen;

namespace Escape4Now.Arena
{
    // Lays out a King of the Hill / Hot Potato player card like the Race lobby's locker (ArcadeLobbyScreen.DrawPlayerCard):
    // skin window, one square per skin, name box, PLAYER / BOT switch and the LOGGED IN / LINK ACCOUNT row.
    // The saved scenes keep their cards; this moves those parts and adds the missing ones when the lobby opens.
    public sealed class ArenaLockerCard
    {
        // Top-left layout numbers inside the 190 x 374 card, the same ones the Race lobby uses.
        private const float Left = 14, Inner = 162, FrameBottom = 200;
        private const float SquareSize = 16, SquareGap = 4;
        private const float NameHeight = 42, RowHeight = 38;
        // The shared chain picture is square with the rings across its middle, so it needs a square box.
        private const float ChainBox = 26;

        // What the card needs from the lobby: skin owners, picking a skin, bots and account linking.
        public sealed class Owner
        {
            public Func<int> SkinCount;
            public Func<int, int> SkinOf;
            public Func<int, int, int> SkinOwner;
            public Func<int, Color> SlotColor;
            public Action<int, int> PickSkin;
            public Func<int, bool> IsBot;
            public Action<int> ToggleLink;
        }

        private sealed class SkinSquare
        {
            public Image fill, strike;
            public Image[] edges;
            public RectTransform rect;
        }

        private readonly int slot;
        private readonly Owner owner;
        private readonly RectTransform card, squareRow;
        private readonly List<SkinSquare> squares = new List<SkinSquare>();
        private readonly Image nameChain;
        private readonly RectTransform linkRow;
        private readonly Image linkBorder, linkFill, linkChain;
        private readonly Text linkLabel;
        private readonly Camera eventCamera;

        public ArenaLockerCard(RectTransform card, int slot, Owner owner, Sprite chainSprite)
        {
            this.card = card;
            this.slot = slot;
            this.owner = owner;
            var canvas = card.GetComponentInParent<Canvas>();
            eventCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;

            // Controllers are shown in the CONTROLLERS panel beside the cards, as in the Race lobby.
            SetActive("Controls Label", false);
            SetActive("Controls", false);

            float y = FrameBottom + 6;
            squareRow = Rect(card, "Skin Squares", Left, y, Inner, SquareSize);
            y += SquareSize + 8;

            var name = Find("PLAYER NAME");
            Place(name, y, NameHeight);
            // A linked player's name box shows the chain on its right, in their color.
            nameChain = Icon(name, "Linked Chain", Inner - 34, NameHeight * .5f - ChainBox * .5f, ChainBox, ChainBox, chainSprite);
            y += NameHeight + 8;

            ResizeRoleSwitch(Find("Role Switch"), y);
            y += RowHeight + 8;

            linkRow = Rect(card, "Account Link", Left, y, Inner, RowHeight);
            linkBorder = linkRow.gameObject.AddComponent<Image>();
            linkFill = Box(linkRow, "Fill", 2, 2, Inner - 4, RowHeight - 4, Style.DeepNavy);
            linkChain = Icon(linkRow, "Chain", 0, RowHeight * .5f - ChainBox * .5f, ChainBox, ChainBox, chainSprite);
            linkLabel = Label(linkRow, "Label", 0, 0, Inner, RowHeight);
            var button = linkRow.gameObject.AddComponent<Button>();
            button.targetGraphic = linkBorder;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { if (slot > 0 && !AccountService.IsBusy) owner.ToggleLink(slot); });
        }

        // Paint the squares, name chain and account row for this frame.
        public void Refresh()
        {
            if (!card.gameObject.activeInHierarchy) return;
            Color color = owner.SlotColor(slot);
            color.a = 1f;
            RefreshSquares(color);

            bool linked = AccountService.IsLinked(slot);
            nameChain.enabled = linked;
            nameChain.color = color;
            RefreshLinkRow(color, linked);
        }

        // ---- Skin squares: yours is filled in your color, another player's is crossed out in theirs,
        // and an open square can be clicked to take that skin.
        private void RefreshSquares(Color color)
        {
            int count = owner.SkinCount();
            if (count != squares.Count) BuildSquares(count);
            int mine = owner.SkinOf(slot);
            for (int s = 0; s < squares.Count; s++)
            {
                var square = squares[s];
                int holder = s == mine ? -1 : owner.SkinOwner(s, slot);
                bool taken = holder >= 0;
                bool hover = !taken && s != mine && Pointing(square.rect);
                square.fill.color = s == mine ? color
                    : taken ? ArcadeMenuKit.WithAlpha(owner.SlotColor(holder), .4f)
                    : hover ? ArcadeMenuKit.WithAlpha(Color.white, .25f) : Color.clear;
                square.strike.enabled = taken;
                foreach (var edge in square.edges)
                {
                    edge.enabled = !taken;
                    edge.color = s == mine ? Color.white : Style.DashBlue;
                }
            }
        }

        private void BuildSquares(int count)
        {
            foreach (var square in squares) UnityEngine.Object.Destroy(square.rect.gameObject);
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
                button.onClick.AddListener(() => owner.PickSkin(slot, pick));
                squares.Add(new SkinSquare { rect = root, fill = fill, strike = strike, edges = edges });
            }
        }

        // ---- Account row. Player 1 shows they are logged in. Players 2-4 click to link an account,
        // or click again to unlink it. It only shows while Player 1 is logged in, and never for bots.
        private void RefreshLinkRow(Color color, bool linked)
        {
            bool show = AccountService.IsSignedIn && !owner.IsBot(slot);
            linkRow.gameObject.SetActive(show);
            if (!show) return;

            bool playerOne = slot == 0;
            bool hover = !playerOne && !AccountService.IsBusy && Pointing(linkRow);
            Color edge = linked ? (hover ? ArcadeMenuKit.Red : color) : hover ? color : Style.DashBlue;
            linkBorder.color = edge;
            linkFill.color = linked ? edge : Style.DeepNavy;
            Color ink = linked ? ArcadeMenuKit.Ink : hover ? color : Style.OffText;
            linkLabel.text = playerOne ? "LOGGED IN" : linked ? (hover ? "UNLINK" : "LINKED") : "LINK ACCOUNT";
            linkLabel.color = ink;
            linkChain.color = ink;

            // Centre the chain and the text together, like the Race lobby.
            float textWidth = linkLabel.preferredWidth;
            float x = (Inner - (ChainBox + 6 + textWidth)) * .5f;
            linkChain.rectTransform.anchoredPosition = new Vector2(x, linkChain.rectTransform.anchoredPosition.y);
            linkLabel.rectTransform.anchoredPosition = new Vector2(x + ChainBox + 6, 0);
            linkLabel.rectTransform.sizeDelta = new Vector2(textWidth + 4, RowHeight);
        }

        // ---- Layout helpers, measured from the card's top-left like the Race lobby.

        // The PLAYER / BOT switch grows to the Race lobby's row height.
        private static void ResizeRoleSwitch(RectTransform roleSwitch, float y)
        {
            if (roleSwitch == null) return;
            Place(roleSwitch, y, RowHeight);
            foreach (RectTransform half in roleSwitch)
            {
                Place(half, 2, RowHeight - 4);
                foreach (RectTransform label in half) Place(label, 0, RowHeight - 4);
            }
        }

        private bool Pointing(RectTransform rect)
        {
            var mouse = Mouse.current;
            return mouse != null && RectTransformUtility.RectangleContainsScreenPoint(rect, mouse.position.ReadValue(), eventCamera);
        }

        private RectTransform Find(string name) => card.Find(name) as RectTransform;

        private void SetActive(string name, bool active)
        {
            var child = card.Find(name);
            if (child != null) child.gameObject.SetActive(active);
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
            rect.gameObject.layer = parent.gameObject.layer;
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

        private static Image Icon(Transform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            var image = Box(parent, name, x, y, w, h, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            return image;
        }

        private static Text Label(Transform parent, string name, float x, float y, float w, float h)
        {
            var text = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = ArcadeMenuKit.Bungee;
            text.fontSize = 12;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
