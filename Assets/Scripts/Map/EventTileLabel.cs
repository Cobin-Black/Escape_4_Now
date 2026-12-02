// The event name shown above a tile while the map pointer is over it: a dark rounded label with white text.

using UnityEngine;

namespace Escape4Now.Map
{
    // Created by EventTilePad the first time its tile is hovered, then shown and hidden as needed.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class EventTileLabel : MonoBehaviour
    {
        private EventTileStyle style;
        private MapEventCategory category;
        private float tileHeight;
        private TextMesh text;
        private Mesh mesh;

        // Builds the label above a tile: background mesh plus bold white text, drawn over everything.
        public static EventTileLabel Create(Transform tile, EventTileStyle style, float tileHeight, MapEventCategory category, string name, Material material)
        {
            var root = new GameObject("Event name");
            root.transform.SetParent(tile, false);
            root.transform.localPosition = new Vector3(0, tileHeight * style.labelHeight, 0);
            var label = root.AddComponent<EventTileLabel>();
            label.style = style;
            label.category = category;
            label.tileHeight = tileHeight;
            label.mesh = new Mesh { name = "Event name label", hideFlags = HideFlags.DontSave };
            root.GetComponent<MeshFilter>().sharedMesh = label.mesh;
            var back = root.GetComponent<MeshRenderer>();
            back.sharedMaterial = material;
            back.sortingOrder = style.labelSortingOrder;

            var words = new GameObject("Text");
            words.transform.SetParent(root.transform, false);
            label.text = words.AddComponent<TextMesh>();
            label.text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text.fontSize = 48;
            label.text.fontStyle = FontStyle.Bold;
            label.text.characterSize = tileHeight * style.labelTextSize;
            label.text.anchor = TextAnchor.MiddleCenter;
            label.text.alignment = TextAlignment.Center;
            label.text.color = style.labelText;
            label.text.text = name;
            var textRenderer = words.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = label.text.font.material;
            textRenderer.sortingOrder = style.labelSortingOrder + 1;
            label.Fit();
            return label;
        }

        // Fit the background to the text each frame it is shown, as text bounds can update a frame late.
        private void LateUpdate() => Fit();

        // Resize the background around the text.
        private void Fit()
        {
            if (text == null || mesh == null) return;
            Bounds bounds = text.GetComponent<MeshRenderer>().localBounds;
            EventTileArt.BuildLabel(mesh, style, bounds.size, tileHeight, category);
        }

        // Free the label's mesh with the label.
        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
