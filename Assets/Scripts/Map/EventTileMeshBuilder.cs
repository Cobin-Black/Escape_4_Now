// Collects colored triangles for the event tile drawings. Triangles draw in the order they are added.

using System.Collections.Generic;
using UnityEngine;

namespace Escape4Now.Map
{
    // Shared by all event tiles; each drawing clears it, adds shapes, then copies them into a mesh.
    internal sealed class EventTileMeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        // Start a new drawing.
        public void Clear()
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
        }

        // Copy the collected triangles and colors into the mesh.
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

        // Add one corner of a triangle.
        private void Add(Vector2 point, Color color)
        {
            triangles.Add(vertices.Count);
            vertices.Add(point);
            colors.Add(color);
        }

        // A triangle whose color blends between its three corners.
        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
        {
            Add(a, ca);
            Add(b, cb);
            Add(c, cc);
        }

        // A triangle in one color.
        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color color) => Tri(a, b, c, color, color, color);

        // A four-sided shape, corners in order around the edge.
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            Tri(a, b, c, color);
            Tri(a, c, d, color);
        }

        // An upright rectangle from its lower-left to upper-right corner.
        public void Rect(Vector2 min, Vector2 max, Color color)
            => Quad(min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y), color);

        // A flat diamond the shape of a map tile; hw and hh are half its width and height.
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

        // A diamond outline from an inner to an outer size, fading between the two colors.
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

        // A filled shape from a center point to each point around its edge (used for the star).
        public void Fan(Vector2 center, IList<Vector2> ring, Color color)
        {
            for (int i = 0; i < ring.Count; i++) Tri(center, ring[i], ring[(i + 1) % ring.Count], color);
        }

        // A filled circle in one color.
        public void Circle(Vector2 center, float radius, Color color, int segments = 18)
            => Circle(center, radius, _ => color, segments);

        // A filled circle whose color is picked per point, used for cut-outs that match the plate's shading.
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

        // A straight bar of the given width between two points.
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

        // A rectangle with rounded corners; corner is the corner radius.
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

        // One rounded corner; sign says which corner (-1 or 1 on each axis).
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
