// The lesson card the mode tutorials (Survivor, Monster, King of the Hill, Hot Potato) show:
// STEP x OF y, a title, the lesson text and a footer line, plus an outline around whatever the lesson points at.
// Built in code with the same fonts and colors as the menus, so the tutorial scenes need no UI of their own.

using Escape4Now.Menus;
using UnityEngine;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    public sealed class ModeTutorialCard : MonoBehaviour
    {
        private static readonly Color CardColor = ArcadeLobbyScreen.PanelNavy;
        private static readonly Color Accent = ArcadeMenuKit.Teal;
        private static readonly Color Done = new Color(.3f, .82f, .48f);

        private RectTransform root, card;
        private Image border;
        private Text progress, title, body, footer;
        private readonly Image[] edges = new Image[4];
        private readonly Vector3[] corners = new Vector3[4];

        public static ModeTutorialCard Create(Transform parent)
        {
            var go = new GameObject("Tutorial Card", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var card = go.AddComponent<ModeTutorialCard>();
            card.Build();
            return card;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            root = (RectTransform)transform;

            MakeEdges(edges, "Highlight");

            // Card in the bottom-left corner, under the match HUD, so it keeps clear of the map.
            border = NewImage("Card", root, Accent);
            card = border.rectTransform;
            card.anchorMin = card.anchorMax = Vector2.zero;
            card.pivot = Vector2.zero;
            card.anchoredPosition = new Vector2(12, 12);
            card.sizeDelta = new Vector2(400, 150);
            var fill = NewImage("Fill", card, CardColor).rectTransform;
            Stretch(fill, 3);

            progress = NewText("Progress", fill, ArcadeMenuKit.MonoBoldFont, 12, Accent, TextAnchor.UpperLeft);
            Place(progress.rectTransform, 16, 10, 16, 18);
            title = NewText("Title", fill, ArcadeMenuKit.Bungee, 22, Color.white, TextAnchor.UpperLeft);
            Place(title.rectTransform, 16, 28, 16, 30);
            body = NewText("Body", fill, ArcadeMenuKit.MonoFont, 14, new Color(.85f, .9f, 1f), TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            footer = NewText("Footer", fill, ArcadeMenuKit.MonoBoldFont, 12, ArcadeLobbyScreen.Tape, TextAnchor.LowerRight);
            var footerRect = footer.rectTransform;
            footerRect.anchorMin = new Vector2(0, 0);
            footerRect.anchorMax = new Vector2(1, 0);
            footerRect.pivot = new Vector2(.5f, 0);
            footerRect.offsetMin = new Vector2(16, 8);
            footerRect.offsetMax = new Vector2(-16, 26);
        }

        // Fill in the card. done tints it green, for "section complete" and "tutorial complete" cards.
        public void Show(int step, int steps, string heading, string text, string foot, bool done = false)
        {
            gameObject.SetActive(true);
            progress.text = done && step >= steps ? "TUTORIAL DONE" : done ? "STEP " + step + " OF " + steps + " DONE" : "STEP " + step + " OF " + steps;
            progress.color = border.color = done ? Done : Accent;
            title.text = heading;
            body.text = text;
            footer.text = foot ?? "";
            // Grow the card to fit the lesson text.
            float width = card.sizeDelta.x - 32f;
            var settings = body.GetGenerationSettings(new Vector2(width, 0));
            float textHeight = body.cachedTextGeneratorForLayout.GetPreferredHeight(text ?? "", settings) / body.pixelsPerUnit;
            Place(body.rectTransform, 16, 62, 16, textHeight + 4);
            card.sizeDelta = new Vector2(card.sizeDelta.x, Mathf.Max(130f, 62f + textHeight + 38f));
        }

        public void Hide() => gameObject.SetActive(false);

        // Outline a UI element (such as the HUD's task count).
        public void Highlight(RectTransform target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) { ClearHighlight(); return; }
            var canvas = target.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            target.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in corners)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(camera, corner);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            HighlightScreen(Rect.MinMaxRect(min.x, min.y, max.x, max.y), edges);
        }

        // Outline something in the world (a player, item or the Monster).
        public void Highlight(Bounds bounds, Camera camera)
        {
            if (ScreenRect(bounds, camera, out Rect screen)) HighlightScreen(screen, edges); else ClearHighlight();
        }

        public void Highlight(GameObject target, Camera camera)
        {
            if (WorldBounds(target, out Bounds bounds)) Highlight(bounds, camera); else ClearHighlight();
        }

        // Extra outlines next to the main one, for several things at once (such as every task on the map).
        // Call it for index 0, 1, 2... each frame, then ClearExtras with the count used.
        public void HighlightAlso(int index, GameObject target, Camera camera)
        {
            while (extras.Count <= index)
            {
                var set = new Image[4];
                MakeEdges(set, "Extra Highlight " + extras.Count);
                extras.Add(set);
            }
            if (WorldBounds(target, out Bounds bounds) && ScreenRect(bounds, camera, out Rect screen)) HighlightScreen(screen, extras[index]);
            else foreach (var edge in extras[index]) edge.enabled = false;
        }

        public void ClearExtras(int from = 0)
        {
            for (int i = from; i < extras.Count; i++) foreach (var edge in extras[i]) edge.enabled = false;
        }

        private readonly System.Collections.Generic.List<Image[]> extras = new System.Collections.Generic.List<Image[]>();

        private void MakeEdges(Image[] set, string name)
        {
            for (int i = 0; i < set.Length; i++)
            {
                set[i] = NewImage(name + " " + i, root, Accent);
                var r = set[i].rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
                set[i].enabled = false;
            }
        }

        private static bool WorldBounds(GameObject target, out Bounds bounds)
        {
            bounds = default;
            if (target == null || !target.activeInHierarchy) return false;
            var renderers = target.GetComponentsInChildren<Renderer>();
            bool any = false;
            foreach (var r in renderers)
            {
                if (!r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            if (any) bounds.Expand(new Vector3(.3f, .3f, 0f));
            return any;
        }

        private static bool ScreenRect(Bounds bounds, Camera camera, out Rect screen)
        {
            screen = default;
            if (camera == null) return false;
            Vector3 a = camera.WorldToScreenPoint(bounds.min), b = camera.WorldToScreenPoint(bounds.max);
            if (a.z < 0f || b.z < 0f) return false;
            screen = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            return true;
        }

        // Screen pixels, origin bottom-left.
        private void HighlightScreen(Rect screen, Image[] set)
        {
            float scale = root.lossyScale.x > 0 ? root.lossyScale.x : 1f;
            float t = 4f * scale, pad = 6f * scale;
            screen.xMin -= pad; screen.yMin -= pad; screen.xMax += pad; screen.yMax += pad;
            Color color = Accent;
            color.a = .65f + .35f * Mathf.Sin(Time.unscaledTime * 5f);
            SetEdge(set, 0, new Rect(screen.xMin, screen.yMax - t, screen.width, t), scale, color);
            SetEdge(set, 1, new Rect(screen.xMin, screen.yMin, screen.width, t), scale, color);
            SetEdge(set, 2, new Rect(screen.xMin, screen.yMin, t, screen.height), scale, color);
            SetEdge(set, 3, new Rect(screen.xMax - t, screen.yMin, t, screen.height), scale, color);
        }

        private void SetEdge(Image[] set, int i, Rect screen, float scale, Color color)
        {
            var r = set[i].rectTransform;
            r.anchoredPosition = new Vector2(screen.x, screen.y) / scale;
            r.sizeDelta = new Vector2(screen.width, screen.height) / scale;
            set[i].color = color;
            set[i].enabled = true;
        }

        public void ClearHighlight()
        {
            foreach (var edge in edges) edge.enabled = false;
            ClearExtras();
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text NewText(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        // Top-left placement inside the card's fill.
        private static void Place(RectTransform rect, float left, float top, float right, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
