// Draws and hides an event's floor marker without removing the event's gameplay effect.

using UnityEngine;

namespace Escape4Now.Map
{
    //Draws the event tile's plate and icon. MapEventController applies the effect.
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class EventTileMarker : MonoBehaviour
    {
        [SerializeField] private MapEventType eventType;
        [SerializeField, Tooltip("The event's name. The tile shows it while the map pointer is over it.")] private TextMesh label;
        [Header("Look")]
        [SerializeField, Tooltip("Shared Race and Survival tile look (Assets/Settings/Event Tile Style). Its color follows the event's category.")]
        private EventTileStyle style;
        [SerializeField, Tooltip("Symbol drawn on this event's plate.")]
        private EventTileIcon icon = EventTileIcon.Question;
        [SerializeField, Tooltip("Drawing order of the plate. Lower draws under more of the map.")]
        private int sortingOrder = -900;
        [SerializeField, Min(0.1f)] private float tileWidth = 1.2f;
        [SerializeField, Min(0.1f)] private float tileHeight = 0.6f;

        private Mesh markerMesh;
        private Material markerMaterial;
        private bool needsRedraw;
        private bool isVisible = true;

        public MapEventType EventType => eventType;
        // The symbol picked on this event's prefab.
        public EventTileIcon Icon => icon;

        //Shows the event tile in the game and while editing its reusable template.
        private void OnEnable()
        {
            DrawMarker();
        }

        //Marks the drawing for an update when its settings change in Unity.
        private void OnValidate()
        {
            needsRedraw = true;
        }

        //Refreshes the drawing only when a setting changed.
        private void Update()
        {
            if (!needsRedraw) return;
            needsRedraw = false;
            DrawMarker();
        }

        //Checks the size is valid, then fits the event marker to a map tile.
        public void Configure(float width, float height)
        {
            if (float.IsNaN(width) || float.IsInfinity(width) || width <= 0f
                || float.IsNaN(height) || float.IsInfinity(height) || height <= 0f) return;
            tileWidth = width;
            tileHeight = height;
            DrawMarker();
        }

        // Show or hide the marker without removing the underlying gameplay event.
        public void SetVisible(bool visible)
        {
            isVisible = visible;
            MeshRenderer markerRenderer = GetComponent<MeshRenderer>();
            if (markerRenderer != null) markerRenderer.enabled = visible;
            if (label != null)
            {
                MeshRenderer labelRenderer = label.GetComponent<MeshRenderer>();
                if (labelRenderer != null) labelRenderer.enabled = visible;
            }
        }

        //Draws the shared event plate: colored by who the event affects, with this event's icon.
        //In a match the event's name appears above the tile while the map pointer is over it.
        private void DrawMarker()
        {
            var size = new Vector2(Mathf.Max(0.1f, tileWidth), Mathf.Max(0.1f, tileHeight));
            MapEventCategory category = MapEventController.Category(eventType);
            EventTileStyle look = style != null ? style : EventTileStyle.Fallback;
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            if (Application.isPlaying)
            {
                EventTilePad pad = GetComponent<EventTilePad>();
                if (pad == null) pad = gameObject.AddComponent<EventTilePad>();
                pad.Setup(look, size, category, icon, label != null ? label.text : eventType.ToString(), sortingOrder);
                renderer.enabled = isVisible;
                //The plate shows the name on hover, so the old flat label stays hidden.
                if (label != null) label.gameObject.SetActive(false);
                return;
            }

            if (markerMaterial == null)
            {
                markerMaterial = EventTileArt.NewMaterial();
                if (markerMaterial == null) return;
            }
            if (markerMesh == null)
                markerMesh = new Mesh { name = "Event plate", hideFlags = HideFlags.DontSave };
            EventTileArt.Build(markerMesh, look, size, category, icon, .5f, false);
            GetComponent<MeshFilter>().sharedMesh = markerMesh;
            renderer.sharedMaterial = markerMaterial;
            renderer.sortingOrder = sortingOrder;
            renderer.enabled = isVisible;

            if (label == null) return;
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MeshRenderer labelRenderer = label.GetComponent<MeshRenderer>();
            if (labelRenderer != null && label.font != null)
            {
                labelRenderer.sharedMaterial = label.font.material;
                labelRenderer.sortingOrder = sortingOrder + 1;
                labelRenderer.enabled = isVisible;
            }
        }

        //Removes the temporary shape and appearance data created by this tile.
        private void OnDestroy()
        {
            ReleaseDrawing(markerMesh);
            ReleaseDrawing(markerMaterial);
        }

        //Cleans up temporary drawing data in Play mode or edit mode.
        private void ReleaseDrawing(Object drawing)
        {
            if (drawing == null) return;
            if (Application.isPlaying) Destroy(drawing);
            else DestroyImmediate(drawing);
        }
    }
}
