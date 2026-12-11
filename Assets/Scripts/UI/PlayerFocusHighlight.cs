// Outlines the UI box a controller or keyboard is on (pause menus, Survival tasks, lobbies, results...)
// in that player's color, with a small P1-P4 tag, so everyone can see where the selection is.
// It is created automatically in every scene and hides itself while the mouse is being used.

using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Multiplayer;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    [DefaultExecutionOrder(10000)]
    public sealed class PlayerFocusHighlight : MonoBehaviour
    {
        [SerializeField, Min(1f), Tooltip("Outline thickness at 1080p. Scales with the screen height.")]
        private float thickness = 5f;
        [SerializeField, Min(0f), Tooltip("Gap between the selected box and the outline, at 1080p.")]
        private float padding = 4f;
        [SerializeField, Min(0f)] private float pulseSpeed = 4f;
        [SerializeField, Range(0f, 1f)] private float pulseDepth = .3f;
        [SerializeField, Min(0f), Tooltip("Mouse movement in pixels that switches the highlight off until a controller or key is used again.")]
        private float mouseWakeDistance = 6f;

        private static PlayerFocusHighlight instance;
        // Fallback colors when the scene has no session or match to ask (same defaults as PlayerColorPalette).
        private static readonly Color[] DefaultColors =
        {
            new Color(.15f, .7f, 1f), new Color(1f, .35f, .3f), new Color(.3f, .85f, .4f), new Color(1f, .8f, .2f)
        };

        private RectTransform root;
        private readonly Image[] bars = new Image[4];
        private Image slotTag;
        private Text tagLabel;
        private Gamepad lastPad;
        private bool usingPointer = true;
        private LocalMultiplayerSession session;
        private bool searchedScene;
        private readonly Vector3[] corners = new Vector3[4];

        // The controller pressed most recently, or null when the keyboard was used after it. Tutorials use this
        // to show Xbox, PlayStation or keyboard button names for whatever the player is holding.
        public static Gamepad LastUsedPad => instance != null ? instance.lastPad : null;

        // The player slot (0-3) whose selection is highlighted, or -1 while the mouse is in use.
        public static int ActiveSlot => instance != null && !instance.usingPointer ? instance.CurrentSlot() : -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("Player Focus Highlight");
            DontDestroyOnLoad(go);
            go.AddComponent<PlayerFocusHighlight>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; }

        // The color every screen uses for this player slot.
        public static Color SlotColor(int slot)
        {
            if (slot < 0) return Color.white;
            var match = GameMode.Current as ArenaMatch;
            if (match != null) return match.GetPlayerColor(slot);
            var found = instance != null ? instance.FindSession() : Object.FindFirstObjectByType<LocalMultiplayerSession>();
            if (found != null) return found.GetPlayerColor(slot);
            return DefaultColors[Mathf.Clamp(slot, 0, DefaultColors.Length - 1)];
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            BuildOverlay();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            session = null;
            searchedScene = false;
        }

        private LocalMultiplayerSession FindSession()
        {
            if (session == null && !searchedScene)
            {
                session = FindFirstObjectByType<LocalMultiplayerSession>();
                searchedScene = true;
            }
            return session;
        }

        private void BuildOverlay()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            // No raycaster: the outline must never block clicks.
            root = (RectTransform)transform;
            for (int i = 0; i < bars.Length; i++) bars[i] = NewImage("Edge " + i, root);
            slotTag = NewImage("Player Tag", root);
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(slotTag.transform, false);
            tagLabel = labelGo.AddComponent<Text>();
            tagLabel.font = Escape4Now.Menus.ArcadeMenuKit.Bungee;
            tagLabel.alignment = TextAnchor.MiddleCenter;
            tagLabel.raycastTarget = false;
            var labelRect = tagLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            SetVisible(false);
        }

        // Unity empties the bars list when scripts reload during Play, but the outline objects stay.
        // Finds them again so the highlight keeps working instead of throwing an error every frame.
        private bool FindOverlay()
        {
            for (int i = 0; i < bars.Length; i++)
            {
                Transform edge = transform.Find("Edge " + i);
                bars[i] = edge != null ? edge.GetComponent<Image>() : null;
                if (bars[i] == null) return false;
            }
            if (instance == null) instance = this;
            return slotTag != null && tagLabel != null;
        }

        private static Image NewImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            return image;
        }

        // Remember which device moved last: a controller, the keyboard, or the mouse.
        private void Update()
        {
            foreach (var pad in Gamepad.all)
            {
                if (!pad.wasUpdatedThisFrame) continue;
                if (PadActive(pad)) { lastPad = pad; usingPointer = false; }
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) { lastPad = null; usingPointer = false; }
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > mouseWakeDistance * mouseWakeDistance
                || mouse.leftButton.wasPressedThisFrame)) usingPointer = true;
        }

        private static bool PadActive(Gamepad pad)
        {
            if (pad.leftStick.ReadValue().sqrMagnitude > .25f || pad.dpad.ReadValue().sqrMagnitude > .25f) return true;
            return pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                || pad.buttonNorth.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;
        }

        // The slot whose device is driving the UI: the controller's own slot, or the keyboard player's slot.
        private int CurrentSlot()
        {
            if (lastPad != null)
            {
                int slot = ControllerHandling.GetSlot(lastPad);
                if (slot >= 0) return slot;
            }
            // Keyboard: in a turn-based match it belongs to whoever's turn it is, otherwise to the first keyboard player.
            int active = LocalMultiplayerSession.ActiveInputSlot;
            if (active >= 0 && ControllerHandling.GetGamepad(active) == null) return active;
            for (int i = 0; i < ControllerHandling.MaxSlots; i++)
                if (ControllerHandling.GetGamepad(i) == null) return i;
            return 0;
        }

        private void LateUpdate()
        {
            if (bars[0] == null && !FindOverlay()) return;
            var system = EventSystem.current;
            GameObject selected = system != null ? system.currentSelectedGameObject : null;
            if (usingPointer || !IsShowable(selected, out Rect screen))
            {
                SetVisible(false);
                return;
            }

            int slot = CurrentSlot();
            Color color = SlotColor(slot);
            color.a = 1f - pulseDepth * (.5f + .5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
            float scale = Mathf.Max(.5f, Screen.height / 1080f);
            float t = Mathf.Max(2f, thickness * scale);
            float pad = padding * scale;
            screen.xMin -= pad + t; screen.yMin -= pad + t;
            screen.xMax += pad + t; screen.yMax += pad + t;

            Place(bars[0], new Rect(screen.xMin, screen.yMax - t, screen.width, t));
            Place(bars[1], new Rect(screen.xMin, screen.yMin, screen.width, t));
            Place(bars[2], new Rect(screen.xMin, screen.yMin, t, screen.height));
            Place(bars[3], new Rect(screen.xMax - t, screen.yMin, t, screen.height));
            foreach (var bar in bars) bar.color = color;

            float tagHeight = Mathf.Round(22f * scale), tagWidth = Mathf.Round(36f * scale);
            float tagY = screen.yMax - t * .5f;
            if (tagY + tagHeight > Screen.height) tagY = screen.yMin - tagHeight + t * .5f;
            Place(slotTag, new Rect(screen.xMin, tagY, tagWidth, tagHeight));
            slotTag.color = new Color(color.r, color.g, color.b, 1f);
            tagLabel.text = "P" + (slot + 1);
            tagLabel.fontSize = Mathf.Max(8, Mathf.RoundToInt(14f * scale));
            tagLabel.color = Escape4Now.Menus.ArcadeMenuKit.Ink;
            SetVisible(true);
        }

        // Only a visible, usable UI control gets an outline.
        private bool IsShowable(GameObject selected, out Rect screen)
        {
            screen = default;
            if (selected == null || !selected.activeInHierarchy || !(selected.transform is RectTransform rect)) return false;
            var selectable = selected.GetComponent<Selectable>();
            if (selectable != null && !selectable.IsInteractable()) return false;
            var canvas = selected.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled) return false;
            var group = selected.GetComponentInParent<CanvasGroup>();
            if (group != null && group.alpha <= .01f) return false;
            Camera camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            rect.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in corners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            if (max.x - min.x < 2f || max.y - min.y < 2f) return false;
            screen = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        // Screen-pixel rectangle (origin bottom-left) placed on this overlay canvas.
        private void Place(Image image, Rect screenRect)
        {
            float factor = root.lossyScale.x > 0f ? root.lossyScale.x : 1f;
            var rect = image.rectTransform;
            rect.anchoredPosition = new Vector2(screenRect.x, screenRect.y) / factor;
            rect.sizeDelta = new Vector2(screenRect.width, screenRect.height) / factor;
        }

        private void SetVisible(bool visible)
        {
            foreach (var bar in bars) if (bar.enabled != visible) bar.enabled = visible;
            if (slotTag.enabled != visible) { slotTag.enabled = visible; tagLabel.enabled = visible; }
        }
    }
}
