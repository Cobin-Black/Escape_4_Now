// Shows one event tile: the shared plate, a gentle pulse and the event's name while the map pointer is over it.
// Race and Survival both use this component, so their tiles look and behave the same, locally and online.
// Each computer checks only its own pointer, through the project's Map Pointer action.

using UnityEngine;

namespace Escape4Now.Map
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class EventTilePad : MonoBehaviour
    {
        private EventTileStyle style;
        private Vector2 tileSize = new Vector2(1.2f, .6f);
        private MapEventCategory category;
        private EventTileIcon icon;
        private string hoverName;
        private Mesh mesh;
        private Material material;
        private MeshRenderer padRenderer;
        private EventTileLabel label;
        private float phase;

        public bool Hovered { get; private set; }
        public MapEventCategory Category => category;
        public EventTileIcon Icon => icon;
        public string HoverName => hoverName;
        public EventTileStyle Style => style;
        public GameObject Caption => label != null ? label.gameObject : null;

        // Adds a plate as a child, for markers that do not draw one themselves.
        public static EventTilePad Create(Transform parent, EventTileStyle style, Vector2 tileSize, MapEventCategory category,
            EventTileIcon icon, string hoverName, int sortingOrder)
        {
            var plate = new GameObject("Event plate");
            plate.transform.SetParent(parent, false);
            var pad = plate.AddComponent<EventTilePad>();
            pad.Setup(style, tileSize, category, icon, hoverName, sortingOrder);
            return pad;
        }

        public void Setup(EventTileStyle tileStyle, Vector2 size, MapEventCategory eventCategory, EventTileIcon eventIcon, string name, int sortingOrder)
        {
            style = tileStyle != null ? tileStyle : EventTileStyle.Fallback;
            tileSize = size;
            category = eventCategory;
            icon = eventIcon;
            hoverName = name;
            if (material == null) material = EventTileArt.NewMaterial();
            if (mesh == null) mesh = new Mesh { name = "Event plate", hideFlags = HideFlags.DontSave };
            GetComponent<MeshFilter>().sharedMesh = mesh;
            padRenderer = GetComponent<MeshRenderer>();
            padRenderer.sharedMaterial = material;
            padRenderer.sortingOrder = sortingOrder;
            // Tiles pulse out of step with each other, so the map does not blink all at once.
            Vector3 position = transform.position;
            phase = position.x * 1.7f + position.y * 3.1f;
            EventTileArt.Build(mesh, style, tileSize, category, icon, .5f, false);
        }

        private void Update()
        {
            if (padRenderer == null) return;
            bool shown = padRenderer.enabled;
            Hovered = shown && EventTilePointer.IsOver(transform.position, tileSize);
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * style.pulseSpeed + phase);
            if (shown) EventTileArt.Build(mesh, style, tileSize, category, icon, pulse, Hovered);
            ShowLabel(Hovered && style.showNameOnHover && !string.IsNullOrEmpty(hoverName));
        }

        // When hidden, the whole label object is switched off, so visibility checks only see the plate.
        private void ShowLabel(bool show)
        {
            if (!show)
            {
                if (label != null && label.gameObject.activeSelf) label.gameObject.SetActive(false);
                return;
            }
            if (label == null) label = EventTileLabel.Create(transform, style, tileSize.y, category, hoverName, material);
            if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            Release(mesh);
            Release(material);
        }

        private static void Release(Object drawing)
        {
            if (drawing == null) return;
            if (Application.isPlaying) Destroy(drawing);
            else DestroyImmediate(drawing);
        }
    }
}
