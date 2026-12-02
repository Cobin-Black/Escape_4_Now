// Draws an event tile as a raised floor plate with a symbol. The color says who the event affects:
// green helps you, red hurts you, blue is a surprise and gold affects everyone. Race and Survival share
// this look. Every computer in an online match builds it from the same event data, so it looks the same.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Escape4Now.Map
{
    public enum EventTileIcon { Plus, Exclamation, Question, Ring, Snowflake, Die, MoreMoves, FewerMoves, Heart, Moon, Swap, Flame, Star, Door }

    // Pulses gently and shows the event's name above it while the mouse is over the tile.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class EventTilePad : MonoBehaviour
    {
        private const int CaptionSorting = 32000;
        private Vector2 tileSize = new Vector2(1.2f, .6f);
        private MapEventCategory category;
        private EventTileIcon icon;
        private string hoverName;
        private Mesh mesh;
        private Material material;
        private MeshRenderer padRenderer;
        private GameObject caption;
        private TextMesh captionText;
        private Mesh captionMesh;
        private float phase;

        public bool Hovered { get; private set; }
        public MapEventCategory Category => category;
        public EventTileIcon Icon => icon;
        public string HoverName => hoverName;
        public GameObject Caption => caption;

        // Adds a plate as a child, for markers that do not draw one themselves.
        public static EventTilePad Create(Transform parent, Vector2 tileSize, MapEventCategory category, EventTileIcon icon,
            string hoverName, int sortingOrder)
        {
            var plate = new GameObject("Event plate");
            plate.transform.SetParent(parent, false);
            var pad = plate.AddComponent<EventTilePad>();
            pad.Setup(tileSize, category, icon, hoverName, sortingOrder);
            return pad;
        }

        public void Setup(Vector2 size, MapEventCategory eventCategory, EventTileIcon eventIcon, string name, int sortingOrder)
        {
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
            EventTileArt.Build(mesh, tileSize, category, icon, .5f, false);
        }

        private void Update()
        {
            if (padRenderer == null) return;
            bool shown = padRenderer.enabled;
            Hovered = shown && EventTileArt.PointerOver(transform.position, tileSize);
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 2.4f + phase);
            if (shown) EventTileArt.Build(mesh, tileSize, category, icon, pulse, Hovered);
            ShowCaption(Hovered && !string.IsNullOrEmpty(hoverName));
        }

        // The name sits in a dark label above the plate, drawn over furniture and players.
        // When hidden, the whole label object is switched off, so visibility checks only see the plate.
        private void ShowCaption(bool show)
        {
            if (!show)
            {
                if (caption != null && caption.activeSelf) caption.SetActive(false);
                return;
            }
            if (caption == null) BuildCaption();
            if (!caption.activeSelf) caption.SetActive(true);
            Bounds text = captionText.GetComponent<MeshRenderer>().localBounds;
            EventTileArt.BuildCaption(captionMesh, text.size, tileSize.y, category);
        }

        private void BuildCaption()
        {
            caption = new GameObject("Event name");
            caption.transform.SetParent(transform, false);
            caption.transform.localPosition = new Vector3(0, tileSize.y * 1.02f, 0);
            captionMesh = new Mesh { name = "Event name label", hideFlags = HideFlags.DontSave };
            caption.AddComponent<MeshFilter>().sharedMesh = captionMesh;
            var back = caption.AddComponent<MeshRenderer>();
            back.sharedMaterial = material;
            back.sortingOrder = CaptionSorting;

            var label = new GameObject("Text");
            label.transform.SetParent(caption.transform, false);
            captionText = label.AddComponent<TextMesh>();
            captionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            captionText.fontSize = 48;
            captionText.fontStyle = FontStyle.Bold;
            captionText.characterSize = tileSize.y * .12f;
            captionText.anchor = TextAnchor.MiddleCenter;
            captionText.alignment = TextAlignment.Center;
            captionText.color = Color.white;
            captionText.text = hoverName;
            var textRenderer = label.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = captionText.font.material;
            textRenderer.sortingOrder = CaptionSorting + 1;
        }

        private void OnDestroy()
        {
            Release(mesh);
            Release(captionMesh);
            Release(material);
        }

        private static void Release(Object drawing)
        {
            if (drawing == null) return;
            if (Application.isPlaying) Destroy(drawing);
            else DestroyImmediate(drawing);
        }
    }

    // Builds the plate, its icon and the name label as colored triangles, so they stay sharp at any size.
    public static class EventTileArt
    {
        private static readonly Color Ink = new Color(.07f, .08f, .12f, 1);
        private static readonly MeshBuilder Shared = new MeshBuilder();

        public static Color CategoryColor(MapEventCategory category)
        {
            switch (category)
            {
                case MapEventCategory.Positive: return new Color(.24f, .82f, .44f, 1);
                case MapEventCategory.Negative: return new Color(.95f, .33f, .31f, 1);
                case MapEventCategory.Neutral: return new Color(.27f, .66f, 1f, 1);
                default: return new Color(1f, .74f, .2f, 1);
            }
        }

        public static EventTileIcon IconFor(MapEventType type)
        {
            switch (type)
            {
                case MapEventType.Warp: return EventTileIcon.Ring;
                case MapEventType.RandomEvent: return EventTileIcon.Question;
                case MapEventType.Freeze: return EventTileIcon.Snowflake;
                case MapEventType.Blackout: return EventTileIcon.Moon;
                case MapEventType.LuckyRoll:
                case MapEventType.BadRoll: return EventTileIcon.Die;
                case MapEventType.LocationSwitch: return EventTileIcon.Swap;
                case MapEventType.ExtraStep: return EventTileIcon.MoreMoves;
                case MapEventType.Stumble: return EventTileIcon.FewerMoves;
                case MapEventType.SecondChance: return EventTileIcon.Heart;
                case MapEventType.WrongRoom: return EventTileIcon.Door;
                case MapEventType.FireDrill: return EventTileIcon.Flame;
                default: return EventTileIcon.Star;
            }
        }

        // Survival keeps which event it is secret, so its tiles only show whether it helps or hurts.
        public static EventTileIcon CategoryIcon(MapEventCategory category)
            => category == MapEventCategory.Positive ? EventTileIcon.Plus
                : category == MapEventCategory.Negative ? EventTileIcon.Exclamation : EventTileIcon.Question;

        public static string CategoryName(MapEventCategory category)
            => category == MapEventCategory.Positive ? "Good event"
                : category == MapEventCategory.Negative ? "Bad event"
                : category == MapEventCategory.Global ? "Affects everyone" : "Surprise event";

        public static Material NewMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            return shader == null ? null : new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        // True when the mouse is over this map tile. Each computer checks its own mouse only.
        public static bool PointerOver(Vector3 center, Vector2 tile)
        {
            Mouse mouse = Mouse.current;
            Camera camera = Camera.main;
            if (mouse == null || camera == null) return false;
            Vector2 screen = mouse.position.ReadValue();
            if (screen.x <= 0 || screen.y <= 0 || screen.x >= Screen.width || screen.y >= Screen.height) return false;
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(camera.transform.position.z - center.z)));
            return Mathf.Abs(world.x - center.x) / (tile.x * .5f) + Mathf.Abs(world.y - center.y) / (tile.y * .5f) <= 1f;
        }

        // pulse runs from 0 to 1 and grows the glow; lifted raises the plate while the mouse is over it.
        public static void Build(Mesh mesh, Vector2 tile, MapEventCategory category, EventTileIcon icon, float pulse, bool lifted)
        {
            MeshBuilder b = Shared;
            b.Clear();
            Color main = CategoryColor(category);
            float hw = tile.x * .45f, hh = tile.y * .45f;
            var up = new Vector2(0, tile.y * (lifted ? .17f : .09f));

            // A soft glow on the floor around the plate.
            Color glow = main, clear = main;
            glow.a = .18f + .3f * pulse;
            clear.a = 0;
            float grow = 1.06f + .16f * pulse;
            b.DiamondRing(Vector2.zero, hw * .96f, hh * .96f, hw * grow, hh * grow, glow, clear);

            // The two front faces show the plate's thickness.
            Vector2 left = new Vector2(-hw, 0), right = new Vector2(hw, 0), bottom = new Vector2(0, -hh);
            b.Quad(left + up, bottom + up, bottom, left, Shade(main, .62f));
            b.Quad(bottom + up, right + up, right, bottom, Shade(main, .45f));

            // Dark rim, then a top face that is lighter at the back, like light from above.
            b.Diamond(up, hw, hh, Shade(main, .32f));
            const float inset = .84f;
            Color top = Color.Lerp(main, Color.white, .4f), low = Shade(main, .86f);
            b.DiamondGradient(up, hw * inset, hh * inset, top, low);
            b.DiamondRing(up, hw * .7f, hh * .7f, hw * .74f, hh * .74f, new Color(1, 1, 1, .3f), new Color(1, 1, 1, .3f));

            // Cut-outs in the icon use the exact top-face color at that height.
            float faceBottom = up.y - hh * inset, faceHeight = 2 * hh * inset;
            System.Func<Vector2, Color> face = p => Color.Lerp(low, top, Mathf.Clamp01((p.y - faceBottom) / faceHeight));
            DrawIcon(b, icon, up + new Vector2(0, tile.y * .01f), tile.y * .56f, face);
            b.Apply(mesh);
        }

        // A dark rounded label with a small pointer down to the tile. textSize is the name's size.
        public static void BuildCaption(Mesh mesh, Vector2 textSize, float tileHeight, MapEventCategory category)
        {
            MeshBuilder b = Shared;
            b.Clear();
            float halfWidth = textSize.x * .5f + tileHeight * .2f, halfHeight = textSize.y * .5f + tileHeight * .06f;
            float corner = Mathf.Min(halfHeight * .6f, tileHeight * .12f);
            var panel = new Color(.06f, .07f, .1f, .92f);
            b.RoundedRect(Vector2.zero, halfWidth, halfHeight, corner, panel);
            float pointer = tileHeight * .14f;
            b.Tri(new Vector2(-pointer, -halfHeight + .001f), new Vector2(pointer, -halfHeight + .001f), new Vector2(0, -halfHeight - pointer), panel);
            // A thin stripe in the event's color ties the label to its tile.
            Color stripe = CategoryColor(category);
            float stripeHeight = tileHeight * .045f;
            b.RoundedRect(new Vector2(0, -halfHeight + stripeHeight), halfWidth - corner, stripeHeight * .5f, 0, stripe);
            b.Apply(mesh);
        }

        private static Color Shade(Color color, float amount) => new Color(color.r * amount, color.g * amount, color.b * amount, color.a);

        private static void DrawIcon(MeshBuilder b, EventTileIcon icon, Vector2 origin, float s, System.Func<Vector2, Color> face)
        {
            Vector2 P(float x, float y) => origin + new Vector2(x * s, y * s);
            switch (icon)
            {
                case EventTileIcon.Plus:
                    b.Rect(P(-.1f, -.34f), P(.1f, .34f), Ink);
                    b.Rect(P(-.34f, -.1f), P(.34f, .1f), Ink);
                    break;
                case EventTileIcon.Exclamation:
                    b.Quad(P(-.12f, .36f), P(.12f, .36f), P(.07f, -.1f), P(-.07f, -.1f), Ink);
                    b.Circle(P(0, -.27f), .1f * s, Ink);
                    break;
                case EventTileIcon.Question:
                    b.Arc(P(0, .13f), .19f * s, .12f * s, 165, -90, Ink);
                    b.Line(P(0, -.06f), P(0, -.13f), .12f * s, Ink);
                    b.Circle(P(0, -.31f), .085f * s, Ink);
                    break;
                case EventTileIcon.Ring:
                    b.Arc(origin, .27f * s, .12f * s, 0, 360, Ink);
                    b.Circle(origin, .07f * s, Ink);
                    break;
                case EventTileIcon.Snowflake:
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = (90 + i * 60) * Mathf.Deg2Rad;
                        var arm = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .36f * s;
                        b.Line(origin - arm, origin + arm, .085f * s, Ink);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = (90 + i * 60) * Mathf.Deg2Rad;
                        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        Vector2 joint = origin + direction * .2f * s;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float branch = angle + side * 45 * Mathf.Deg2Rad;
                            b.Line(joint, joint + new Vector2(Mathf.Cos(branch), Mathf.Sin(branch)) * .12f * s, .07f * s, Ink);
                        }
                    }
                    break;
                case EventTileIcon.Die:
                    b.RoundedRect(origin, .3f * s, .3f * s, .08f * s, Ink);
                    foreach (var pip in new[] { P(-.15f, .15f), origin, P(.15f, -.15f) })
                        b.Circle(pip, .065f * s, face(pip));
                    break;
                case EventTileIcon.MoreMoves:
                case EventTileIcon.FewerMoves:
                    float flip = icon == EventTileIcon.MoreMoves ? 1 : -1;
                    for (int i = 0; i < 2; i++)
                    {
                        float y = (.2f - i * .26f) * flip;
                        b.Line(P(-.28f, y - .26f * flip), P(0, y), .13f * s, Ink);
                        b.Line(P(0, y), P(.28f, y - .26f * flip), .13f * s, Ink);
                        b.Circle(P(0, y), .065f * s, Ink);
                    }
                    break;
                case EventTileIcon.Heart:
                    b.Circle(P(-.14f, .1f), .17f * s, Ink);
                    b.Circle(P(.14f, .1f), .17f * s, Ink);
                    b.Tri(P(-.305f, .03f), P(.305f, .03f), P(0, -.33f), Ink);
                    break;
                case EventTileIcon.Moon:
                    b.Circle(origin, .3f * s, Ink);
                    b.Circle(P(.15f, .11f), .26f * s, face, 28);
                    break;
                case EventTileIcon.Swap:
                    b.Line(P(-.3f, .13f), P(.14f, .13f), .11f * s, Ink);
                    b.Tri(P(.1f, .28f), P(.36f, .13f), P(.1f, -.02f), Ink);
                    b.Line(P(.3f, -.15f), P(-.14f, -.15f), .11f * s, Ink);
                    b.Tri(P(-.1f, 0), P(-.36f, -.15f), P(-.1f, -.3f), Ink);
                    break;
                case EventTileIcon.Flame:
                    b.Circle(P(0, -.12f), .21f * s, Ink);
                    b.Tri(P(-.205f, -.07f), P(.205f, -.07f), P(.03f, .38f), Ink);
                    b.Circle(P(0, -.16f), .095f * s, face);
                    b.Tri(P(-.085f, -.13f), P(.085f, -.13f), P(.02f, .1f), face(P(0, -.05f)));
                    break;
                case EventTileIcon.Star:
                    var points = new Vector2[10];
                    for (int i = 0; i < 10; i++)
                    {
                        float angle = (90 + i * 36) * Mathf.Deg2Rad;
                        points[i] = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? .37f : .16f) * s;
                    }
                    b.Fan(P(0, -.01f), points, Ink);
                    break;
                case EventTileIcon.Door:
                    b.RoundedRect(origin, .2f * s, .34f * s, .04f * s, Ink);
                    b.Circle(P(.09f, -.02f), .05f * s, face(P(.09f, -.02f)));
                    break;
            }
        }

        // Collects colored triangles. Triangles draw in the order they are added.
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();

            public void Clear()
            {
                vertices.Clear();
                colors.Clear();
                triangles.Clear();
            }

            public void Apply(Mesh mesh)
            {
                // Sprite colors are converted for linear rendering, mesh colors are not. Convert them here
                // so the plates match the sprite colors used elsewhere instead of looking washed out.
                if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                    for (int i = 0; i < colors.Count; i++)
                    {
                        Color linear = colors[i].linear;
                        linear.a = colors[i].a;
                        colors[i] = linear;
                    }
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
            }

            private void Add(Vector2 point, Color color)
            {
                triangles.Add(vertices.Count);
                vertices.Add(point);
                colors.Add(color);
            }

            public void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
            {
                Add(a, ca);
                Add(b, cb);
                Add(c, cc);
            }

            public void Tri(Vector2 a, Vector2 b, Vector2 c, Color color) => Tri(a, b, c, color, color, color);

            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
            {
                Tri(a, b, c, color);
                Tri(a, c, d, color);
            }

            public void Rect(Vector2 min, Vector2 max, Color color)
                => Quad(min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y), color);

            public void Diamond(Vector2 center, float hw, float hh, Color color)
                => Quad(center + new Vector2(0, hh), center + new Vector2(hw, 0), center + new Vector2(0, -hh), center + new Vector2(-hw, 0), color);

            // Top to bottom gradient. The side corners use the middle color, so the shading is even.
            public void DiamondGradient(Vector2 center, float hw, float hh, Color top, Color bottom)
            {
                Color middle = Color.Lerp(top, bottom, .5f);
                Vector2 t = center + new Vector2(0, hh), r = center + new Vector2(hw, 0), d = center + new Vector2(0, -hh), l = center + new Vector2(-hw, 0);
                Tri(t, r, d, top, middle, bottom);
                Tri(t, d, l, top, bottom, middle);
            }

            public void DiamondRing(Vector2 center, float innerHw, float innerHh, float outerHw, float outerHh, Color inner, Color outer)
            {
                var a = new[] { new Vector2(0, innerHh), new Vector2(innerHw, 0), new Vector2(0, -innerHh), new Vector2(-innerHw, 0) };
                var b = new[] { new Vector2(0, outerHh), new Vector2(outerHw, 0), new Vector2(0, -outerHh), new Vector2(-outerHw, 0) };
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Tri(center + a[i], center + b[i], center + b[j], inner, outer, outer);
                    Tri(center + a[i], center + b[j], center + a[j], inner, outer, inner);
                }
            }

            public void Fan(Vector2 center, IList<Vector2> ring, Color color)
            {
                for (int i = 0; i < ring.Count; i++) Tri(center, ring[i], ring[(i + 1) % ring.Count], color);
            }

            public void Circle(Vector2 center, float radius, Color color, int segments = 18)
                => Circle(center, radius, _ => color, segments);

            public void Circle(Vector2 center, float radius, System.Func<Vector2, Color> color, int segments = 18)
            {
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2 / segments, a1 = (i + 1) * Mathf.PI * 2 / segments;
                    Vector2 p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                    Vector2 p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                    Tri(center, p0, p1, color(center), color(p0), color(p1));
                }
            }

            public void Line(Vector2 a, Vector2 b, float width, Color color)
            {
                Vector2 side = (b - a).normalized;
                side = new Vector2(-side.y, side.x) * width * .5f;
                Quad(a + side, b + side, b - side, a - side, color);
            }

            // Arc from one angle to another in degrees, with rounded ends.
            public void Arc(Vector2 center, float radius, float width, float fromDegrees, float toDegrees, Color color)
            {
                int segments = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(toDegrees - fromDegrees) / 12));
                float inner = radius - width * .5f, outer = radius + width * .5f;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = Mathf.Lerp(fromDegrees, toDegrees, (float)i / segments) * Mathf.Deg2Rad;
                    float a1 = Mathf.Lerp(fromDegrees, toDegrees, (float)(i + 1) / segments) * Mathf.Deg2Rad;
                    var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                    var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                    Quad(center + d0 * inner, center + d0 * outer, center + d1 * outer, center + d1 * inner, color);
                }
                if (Mathf.Abs(toDegrees - fromDegrees) < 360)
                {
                    float start = fromDegrees * Mathf.Deg2Rad, end = toDegrees * Mathf.Deg2Rad;
                    Circle(center + new Vector2(Mathf.Cos(start), Mathf.Sin(start)) * radius, width * .5f, color, 10);
                    Circle(center + new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * radius, width * .5f, color, 10);
                }
            }

            public void RoundedRect(Vector2 center, float halfWidth, float halfHeight, float corner, Color color)
            {
                corner = Mathf.Clamp(corner, 0, Mathf.Min(halfWidth, halfHeight));
                Rect(center + new Vector2(-halfWidth + corner, -halfHeight), center + new Vector2(halfWidth - corner, halfHeight), color);
                if (corner <= 0) return;
                Rect(center + new Vector2(-halfWidth, -halfHeight + corner), center + new Vector2(-halfWidth + corner, halfHeight - corner), color);
                Rect(center + new Vector2(halfWidth - corner, -halfHeight + corner), center + new Vector2(halfWidth, halfHeight - corner), color);
                foreach (var sign in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                    QuarterCircle(center + new Vector2(sign.x * (halfWidth - corner), sign.y * (halfHeight - corner)), corner, sign, color);
            }

            private void QuarterCircle(Vector2 center, float radius, Vector2 sign, Color color)
            {
                const int segments = 5;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * .5f / segments, a1 = (i + 1) * Mathf.PI * .5f / segments;
                    Tri(center, center + new Vector2(Mathf.Cos(a0) * sign.x, Mathf.Sin(a0) * sign.y) * radius,
                        center + new Vector2(Mathf.Cos(a1) * sign.x, Mathf.Sin(a1) * sign.y) * radius, color);
                }
            }
        }
    }
}
