// Short-lived visuals that show when the Monster uses Roar, Stomp or Charge. Visual only: no gameplay state.

using System.Collections;
using System.Collections.Generic;
using Escape4Now.Map;
using UnityEngine;

namespace Escape4Now.Player
{
    [DisallowMultipleComponent]
    public sealed class MonsterAbilityEffects : MonoBehaviour
    {
        // Above the floor and event tile markers, below players and the Monster.
        private const int GroundOrder = -850;

        [Header("Roar")]
        [SerializeField] private Color roarColor = new Color(0.95f, 0.08f, 0.05f, 1f);
        [SerializeField, Min(0.05f)] private float roarDuration = 0.6f;

        [Header("Stomp")]
        [SerializeField] private Color stompColor = new Color(1f, 0.55f, 0.12f, 1f);
        [SerializeField, Min(0.05f)] private float stompDuration = 0.8f;
        [SerializeField, Min(0f), Tooltip("How far each tile rises while lit.")]
        private float stompLift = 0.08f;

        [Header("Charge")]
        [SerializeField] private Color dashColor = new Color(0f, 0f, 0f, 0.85f);
        [SerializeField, Min(0.02f), Tooltip("Seconds each speed line lingers behind the Monster.")]
        private float dashLineTime = 0.16f;

        private const int RingSegments = 48;
        private static Material sharedMaterial;
        private readonly List<TrailRenderer> dashLines = new List<TrailRenderer>();
        private Coroutine dashTimer;

        private static Material EffectMaterial
        {
            get
            {
                if (sharedMaterial == null)
                    sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                return sharedMaterial;
            }
        }

        // ---------- Roar ----------

        // Two red rings with a soft red fill grow from startRadius to endRadius (in tiles) and fade.
        // Rings are circles on the grid, drawn through the map so they lie flat on the isometric floor.
        public void PlayRoar(SurvivalMap map, Vector2 gridCenter, float startRadius, float endRadius)
        {
            if (isActiveAndEnabled)
                StartCoroutine(RoarRoutine(map, gridCenter, startRadius, endRadius));
            // Heard on every screen, since guests play the same effect when the host's Roar arrives.
            Escape4Now.Audio.GameSfx.Play("Monster Roar");
        }

        private IEnumerator RoarRoutine(SurvivalMap map, Vector2 center, float startRadius, float endRadius)
        {
            var root = new GameObject("Roar Burst");
            Mesh fill = CreateMesh(root.transform, "Roar Fill", GroundOrder);
            LineRenderer outerRing = CreateRing(root.transform, "Roar Ring", GroundOrder + 2, 0.12f);
            LineRenderer innerRing = CreateRing(root.transform, "Roar Echo", GroundOrder + 1, 0.07f);

            var fillVertices = new Vector3[RingSegments + 1];
            var fillColors = new Color[RingSegments + 1];
            var fillTriangles = new int[RingSegments * 3];
            for (int i = 0; i < RingSegments; i++)
            {
                fillTriangles[i * 3] = 0;
                fillTriangles[i * 3 + 1] = i + 1;
                fillTriangles[i * 3 + 2] = (i + 1) % RingSegments + 1;
            }

            float elapsed = 0f;
            while (elapsed < roarDuration && map != null)
            {
                float progress = elapsed / roarDuration;
                float outerRadius = Mathf.Lerp(startRadius, endRadius, EaseOut(progress));
                float echoProgress = Mathf.Clamp01((elapsed - roarDuration * 0.2f) / (roarDuration * 0.8f));
                float innerRadius = Mathf.Lerp(startRadius, endRadius, EaseOut(echoProgress));
                float fade = 1f - progress * progress;

                SetRing(outerRing, map, center, outerRadius, WithAlpha(roarColor, fade));
                SetRing(innerRing, map, center, innerRadius, WithAlpha(roarColor, 0.7f * fade * (echoProgress > 0f ? 1f : 0f)));

                fillVertices[0] = map.GridToWorld(center);
                fillColors[0] = WithAlpha(roarColor, 0.08f * fade);
                for (int i = 0; i < RingSegments; i++)
                {
                    fillVertices[i + 1] = map.GridToWorld(center + Circle(i) * outerRadius);
                    fillColors[i + 1] = WithAlpha(roarColor, 0.35f * fade);
                }

                fill.vertices = fillVertices;
                fill.colors = fillColors;
                if (fill.GetIndexCount(0) == 0)
                    fill.triangles = fillTriangles;
                fill.RecalculateBounds();

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(fill);
            Destroy(root);
        }

        // ---------- Stomp ----------

        // Lights up the given tiles in a quick ripple out from the Monster, lifts them slightly, then fades.
        // The floor itself is untouched: this is an overlay that only exists while the cast plays.
        public void PlayStomp(SurvivalMap map, Vector2 gridCenter, IReadOnlyList<Vector2Int> cells)
        {
            if (isActiveAndEnabled && cells.Count > 0)
                StartCoroutine(StompRoutine(map, gridCenter, cells));
            // A heavy thud with the shockwave, on the host and on guests.
            Escape4Now.Audio.GameSfx.Play("Monster Stomp");
        }

        private IEnumerator StompRoutine(SurvivalMap map, Vector2 center, IReadOnlyList<Vector2Int> cells)
        {
            var root = new GameObject("Stomp Tiles");
            Mesh mesh = CreateMesh(root.transform, "Stomp Tiles", GroundOrder);

            int count = cells.Count;
            var vertices = new Vector3[count * 4];
            var colors = new Color[count * 4];
            var triangles = new int[count * 6];
            var delays = new float[count];
            const float rippleStep = 0.05f;
            const float riseTime = 0.12f;
            const float inset = 0.46f;

            for (int i = 0; i < count; i++)
            {
                delays[i] = Vector2.Distance(cells[i], center) * rippleStep;
                int v = i * 4;
                triangles[i * 6] = v;
                triangles[i * 6 + 1] = v + 1;
                triangles[i * 6 + 2] = v + 2;
                triangles[i * 6 + 3] = v;
                triangles[i * 6 + 4] = v + 2;
                triangles[i * 6 + 5] = v + 3;
            }

            float elapsed = 0f;
            while (elapsed < stompDuration && map != null)
            {
                float fadeOut = Mathf.Clamp01((stompDuration - elapsed) / (stompDuration * 0.4f));

                for (int i = 0; i < count; i++)
                {
                    float rise = EaseOut(Mathf.Clamp01((elapsed - delays[i]) / riseTime));
                    Vector3 lift = Vector3.up * (stompLift * rise * fadeOut);
                    Vector2 cell = cells[i];
                    int v = i * 4;
                    vertices[v] = map.GridToWorld(cell + new Vector2(-inset, -inset)) + lift;
                    vertices[v + 1] = map.GridToWorld(cell + new Vector2(-inset, inset)) + lift;
                    vertices[v + 2] = map.GridToWorld(cell + new Vector2(inset, inset)) + lift;
                    vertices[v + 3] = map.GridToWorld(cell + new Vector2(inset, -inset)) + lift;

                    Color tint = WithAlpha(stompColor, 0.6f * rise * fadeOut);
                    colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = tint;
                }

                mesh.vertices = vertices;
                mesh.colors = colors;
                if (mesh.GetIndexCount(0) == 0)
                    mesh.triangles = triangles;
                mesh.RecalculateBounds();

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(mesh);
            Destroy(root);
        }

        // ---------- Charge ----------

        // Starts the short black speed lines that stream behind the Monster while it charges.
        public void StartDash()
        {
            // A rising growl as the Charge starts; guests reach here through DashFor.
            Escape4Now.Audio.GameSfx.Play("Monster Charge");
            EnsureDashLines();
            if (dashTimer != null)
            {
                StopCoroutine(dashTimer);
                dashTimer = null;
            }

            foreach (TrailRenderer line in dashLines)
            {
                line.Clear();
                line.emitting = true;
            }
        }

        // Stops new speed lines. The existing ones fade out unless clearNow removes them at once (after a teleport).
        public void StopDash(bool clearNow)
        {
            if (dashTimer != null)
            {
                StopCoroutine(dashTimer);
                dashTimer = null;
            }

            foreach (TrailRenderer line in dashLines)
            {
                line.emitting = false;
                if (clearNow)
                    line.Clear();
            }
        }

        // Online guests only see the Monster's position, so their speed lines run for the Charge's expected length.
        public void DashFor(float seconds)
        {
            if (!isActiveAndEnabled)
                return;

            StartDash();
            dashTimer = StartCoroutine(StopDashAfter(seconds));
        }

        private IEnumerator StopDashAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            dashTimer = null;
            StopDash(false);
        }

        // Keeps the speed lines drawn just behind the Monster's body.
        public void SetDashSortingOrder(int order)
        {
            foreach (TrailRenderer line in dashLines)
                line.sortingOrder = order;
        }

        private void EnsureDashLines()
        {
            if (dashLines.Count > 0)
                return;

            // Spread across the Monster's body so the lines read as motion streaks rather than one thick trail.
            Vector3[] offsets =
            {
                new Vector3(-0.35f, 0.45f, 0f),
                new Vector3(0.05f, 0.95f, 0f),
                new Vector3(0.4f, 0.6f, 0f),
            };

            foreach (Vector3 offset in offsets)
            {
                var point = new GameObject("Charge Speed Line");
                point.transform.SetParent(transform, false);
                point.transform.localPosition = offset;

                TrailRenderer line = point.AddComponent<TrailRenderer>();
                line.sharedMaterial = EffectMaterial;
                line.time = dashLineTime;
                line.minVertexDistance = 0.05f;
                line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.06f), new Keyframe(1f, 0f));
                line.startColor = dashColor;
                line.endColor = WithAlpha(dashColor, 0f);
                line.numCapVertices = 2;
                line.emitting = false;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                dashLines.Add(line);
            }
        }

        // ---------- Helpers ----------

        private static Mesh CreateMesh(Transform parent, string name, int order)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EffectMaterial;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return mesh;
        }

        private static LineRenderer CreateRing(Transform parent, string name, int order, float width)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            LineRenderer line = holder.AddComponent<LineRenderer>();
            line.sharedMaterial = EffectMaterial;
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = RingSegments;
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static void SetRing(LineRenderer line, SurvivalMap map, Vector2 center, float radius, Color color)
        {
            line.startColor = line.endColor = color;
            for (int i = 0; i < RingSegments; i++)
                line.SetPosition(i, map.GridToWorld(center + Circle(i) * radius));
        }

        private static Vector2 Circle(int segment)
        {
            float angle = segment * Mathf.PI * 2f / RingSegments;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }
    }
}
