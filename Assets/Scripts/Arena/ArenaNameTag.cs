// Shows a player's name above them in King of the Hill and Hot Potato, using the same name tag Race and
// Survival show above the current player (dark panel, the player's color on the left, white name).

using UnityEngine;
using UnityEngine.UI;

namespace Escape4Now.Arena
{
    [RequireComponent(typeof(ArenaParticipant))]
    public sealed class ArenaNameTag : MonoBehaviour
    {
        [Header("Name Tag")]
        [SerializeField, Tooltip("The Race and Survival name tag. Each arena player gets their own copy on the arena's screen.")]
        private RectTransform tagPrefab;
        [SerializeField, Tooltip("Screen offset above the top of the player's body.")]
        private Vector2 screenOffset = new Vector2(0f, 5f);
        [SerializeField] private Vector2 widthRange = new Vector2(48f, 180f);
        [SerializeField] private Vector2 textPadding = new Vector2(7f, 5f);
        [SerializeField, Min(0f)] private float screenMargin = 8f;

        private ArenaParticipant player;
        private SpriteRenderer body;
        private RectTransform nameTag, area;
        private Text label;
        private Image accent;
        private Camera view;

        private void Awake()
        {
            player = GetComponent<ArenaParticipant>();
        }

        // Make this player's copy of the tag on the arena's screen the first time it is needed.
        private bool Build()
        {
            if (nameTag != null) return true;
            var ui = FindFirstObjectByType<ArenaUI>();
            var canvas = ui != null ? ui.GetComponentInParent<Canvas>() : null;
            if (tagPrefab == null || canvas == null) return false;
            area = (RectTransform)canvas.transform;
            nameTag = Instantiate(tagPrefab, area, false);
            nameTag.name = name + " name nameTag";
            // Draw behind the menus and HUD that come later in the canvas.
            nameTag.SetSiblingIndex(0);
            label = nameTag.Find("Name")?.GetComponent<Text>();
            foreach (var image in nameTag.GetComponentsInChildren<Image>(true))
                if (image.name == "Player Color") accent = image;
            // The Race key icon is not used in the arenas.
            var key = nameTag.Find("Key");
            if (key != null) key.gameObject.SetActive(false);
            foreach (var graphic in nameTag.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            return label != null;
        }

        // Follow the player each frame, the same way the Race and Survival tag follows the current player.
        private void LateUpdate()
        {
            if (!Build()) return;
            if (view == null) view = FindFirstObjectByType<ArenaSharedCamera>()?.GetComponent<Camera>() ?? Camera.main;
            if (body == null) body = player.Character != null ? player.Character.GetComponent<SpriteRenderer>() : null;
            bool visible = player.Match != null && player.Match.Playing && player.Alive && body != null && view != null
                && !string.IsNullOrEmpty(player.LabelText);
            Vector3 screen = Vector3.zero;
            if (visible)
            {
                Bounds bounds = body.bounds;
                screen = view.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                visible = screen.z > 0f && view.pixelRect.Contains(screen);
            }
            nameTag.gameObject.SetActive(visible);
            if (!visible) return;

            label.text = player.LabelText;
            if (accent != null) accent.color = player.Character.IdentityColor;
            var textRect = label.rectTransform;
            textRect.offsetMin = new Vector2(textPadding.x, textRect.offsetMin.y);
            textRect.offsetMax = new Vector2(-textPadding.y, textRect.offsetMax.y);
            nameTag.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Clamp(label.preferredWidth + textPadding.x + textPadding.y, widthRange.x, widthRange.y));
            Camera canvasCamera = area.GetComponent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay ? null : view;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, canvasCamera, out Vector2 position);
            position += screenOffset;
            Rect rect = area.rect;
            Vector2 size = nameTag.rect.size;
            position.x = Mathf.Clamp(position.x, rect.xMin + screenMargin + size.x * .5f, rect.xMax - screenMargin - size.x * .5f);
            position.y = Mathf.Clamp(position.y, rect.yMin + screenMargin, rect.yMax - screenMargin - size.y);
            nameTag.anchoredPosition = position;
        }

        private void OnDisable()
        {
            if (nameTag != null) nameTag.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (nameTag != null) Destroy(nameTag.gameObject);
        }
    }
}
