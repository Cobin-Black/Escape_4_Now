// Draws the event plate, its icon and the hover label as colored triangles, so they stay sharp at any size.
// Every color and size comes from the EventTileStyle asset; only the icon shapes themselves live here.

using UnityEngine;

namespace Escape4Now.Map
{
    // Draws event tiles for EventTilePad and the Race prefab preview.
    public static class EventTileArt
    {
        private static readonly EventTileMeshBuilder Shared = new EventTileMeshBuilder();

        // A plain material that shows the mesh's own colors, made per tile and cleaned up with it.
        public static Material NewMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            return shader == null ? null : new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        // pulse runs from 0 to 1 and grows the glow; lifted raises the plate while the pointer is over it.
        public static void Build(Mesh mesh, EventTileStyle style, Vector2 tile, MapEventCategory category, EventTileIcon icon, float pulse, bool lifted)
        {
            EventTileMeshBuilder b = Shared;
            b.Clear();
            Color main = style.ColorFor(category);
            float hw = tile.x * style.plateSize, hh = tile.y * style.plateSize;
            var up = new Vector2(0, tile.y * (lifted ? style.hoverThickness : style.thickness));

            // A soft glow on the floor around the plate.
            Color glow = main, clear = main;
            glow.a = style.glowMinimum + style.glowPulse * pulse;
            clear.a = 0;
            float reach = Mathf.Lerp(style.glowReach.x, style.glowReach.y, pulse);
            b.DiamondRing(Vector2.zero, hw * .96f, hh * .96f, hw * reach, hh * reach, glow, clear);

            // The two front faces show the plate's thickness.
            Vector2 left = new Vector2(-hw, 0), right = new Vector2(hw, 0), bottom = new Vector2(0, -hh);
            b.Quad(left + up, bottom + up, bottom, left, Shade(main, .62f));
            b.Quad(bottom + up, right + up, right, bottom, Shade(main, .45f));

            // Dark rim, then a top face that is lighter at the back, like light from above.
            b.Diamond(up, hw, hh, Shade(main, .32f));
            float inset = style.topInset;
            Color top = Color.Lerp(main, Color.white, style.topHighlight), low = Shade(main, .86f);
            b.DiamondGradient(up, hw * inset, hh * inset, top, low);
            float bevel = inset * .85f;
            b.DiamondRing(up, hw * bevel, hh * bevel, hw * (bevel + .04f), hh * (bevel + .04f), new Color(1, 1, 1, .3f), new Color(1, 1, 1, .3f));

            // Cut-outs in the icon use the exact top-face color at that height.
            float faceBottom = up.y - hh * inset, faceHeight = 2 * hh * inset;
            System.Func<Vector2, Color> face = p => Color.Lerp(low, top, Mathf.Clamp01((p.y - faceBottom) / faceHeight));
            DrawIcon(b, icon, up + new Vector2(0, tile.y * .01f), tile.y * style.iconSize, style.iconColor, face);
            b.Apply(mesh);
        }

        // A dark rounded label with a small pointer down to the tile. textSize is the name's size.
        public static void BuildLabel(Mesh mesh, EventTileStyle style, Vector2 textSize, float tileHeight, MapEventCategory category)
        {
            EventTileMeshBuilder b = Shared;
            b.Clear();
            float halfWidth = textSize.x * .5f + tileHeight * .2f, halfHeight = textSize.y * .5f + tileHeight * .06f;
            float corner = Mathf.Min(halfHeight * .6f, tileHeight * .12f);
            b.RoundedRect(Vector2.zero, halfWidth, halfHeight, corner, style.labelBackground);
            float pointer = tileHeight * .14f;
            b.Tri(new Vector2(-pointer, -halfHeight + .001f), new Vector2(pointer, -halfHeight + .001f), new Vector2(0, -halfHeight - pointer), style.labelBackground);
            // A thin stripe in the event's color ties the label to its tile.
            float stripeHeight = tileHeight * .045f;
            b.RoundedRect(new Vector2(0, -halfHeight + stripeHeight), halfWidth - corner, stripeHeight * .5f, 0, style.ColorFor(category));
            b.Apply(mesh);
        }

        // Darker version of a color, for rims and the sides of the plate.
        private static Color Shade(Color color, float amount) => new Color(color.r * amount, color.g * amount, color.b * amount, color.a);

        // Icon shapes in units of the icon's height, centered on the plate.
        private static void DrawIcon(EventTileMeshBuilder b, EventTileIcon icon, Vector2 origin, float s, Color ink, System.Func<Vector2, Color> face)
        {
            Vector2 P(float x, float y) => origin + new Vector2(x * s, y * s);
            switch (icon)
            {
                case EventTileIcon.Plus:
                    b.Rect(P(-.1f, -.34f), P(.1f, .34f), ink);
                    b.Rect(P(-.34f, -.1f), P(.34f, .1f), ink);
                    break;
                case EventTileIcon.Exclamation:
                    b.Quad(P(-.12f, .36f), P(.12f, .36f), P(.07f, -.1f), P(-.07f, -.1f), ink);
                    b.Circle(P(0, -.27f), .1f * s, ink);
                    break;
                case EventTileIcon.Question:
                    b.Arc(P(0, .13f), .19f * s, .12f * s, 165, -90, ink);
                    b.Line(P(0, -.06f), P(0, -.13f), .12f * s, ink);
                    b.Circle(P(0, -.31f), .085f * s, ink);
                    break;
                case EventTileIcon.Ring:
                    b.Arc(origin, .27f * s, .12f * s, 0, 360, ink);
                    b.Circle(origin, .07f * s, ink);
                    break;
                case EventTileIcon.Snowflake:
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = (90 + i * 60) * Mathf.Deg2Rad;
                        var arm = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .36f * s;
                        b.Line(origin - arm, origin + arm, .085f * s, ink);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = (90 + i * 60) * Mathf.Deg2Rad;
                        Vector2 joint = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .2f * s;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float branch = angle + side * 45 * Mathf.Deg2Rad;
                            b.Line(joint, joint + new Vector2(Mathf.Cos(branch), Mathf.Sin(branch)) * .12f * s, .07f * s, ink);
                        }
                    }
                    break;
                case EventTileIcon.Die:
                    b.RoundedRect(origin, .3f * s, .3f * s, .08f * s, ink);
                    foreach (var pip in new[] { P(-.15f, .15f), origin, P(.15f, -.15f) })
                        b.Circle(pip, .065f * s, face(pip));
                    break;
                case EventTileIcon.MoreMoves:
                case EventTileIcon.FewerMoves:
                    float flip = icon == EventTileIcon.MoreMoves ? 1 : -1;
                    for (int i = 0; i < 2; i++)
                    {
                        float y = (.2f - i * .26f) * flip;
                        b.Line(P(-.28f, y - .26f * flip), P(0, y), .13f * s, ink);
                        b.Line(P(0, y), P(.28f, y - .26f * flip), .13f * s, ink);
                        b.Circle(P(0, y), .065f * s, ink);
                    }
                    break;
                case EventTileIcon.Heart:
                    b.Circle(P(-.14f, .1f), .17f * s, ink);
                    b.Circle(P(.14f, .1f), .17f * s, ink);
                    b.Tri(P(-.305f, .03f), P(.305f, .03f), P(0, -.33f), ink);
                    break;
                case EventTileIcon.Moon:
                    b.Circle(origin, .3f * s, ink);
                    b.Circle(P(.15f, .11f), .26f * s, face, 28);
                    break;
                case EventTileIcon.Swap:
                    b.Line(P(-.3f, .13f), P(.14f, .13f), .11f * s, ink);
                    b.Tri(P(.1f, .28f), P(.36f, .13f), P(.1f, -.02f), ink);
                    b.Line(P(.3f, -.15f), P(-.14f, -.15f), .11f * s, ink);
                    b.Tri(P(-.1f, 0), P(-.36f, -.15f), P(-.1f, -.3f), ink);
                    break;
                case EventTileIcon.Flame:
                    b.Circle(P(0, -.12f), .21f * s, ink);
                    b.Tri(P(-.205f, -.07f), P(.205f, -.07f), P(.03f, .38f), ink);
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
                    b.Fan(P(0, -.01f), points, ink);
                    break;
                case EventTileIcon.Door:
                    b.RoundedRect(origin, .2f * s, .34f * s, .04f * s, ink);
                    b.Circle(P(.09f, -.02f), .05f * s, face(P(.09f, -.02f)));
                    break;
            }
        }
    }
}
