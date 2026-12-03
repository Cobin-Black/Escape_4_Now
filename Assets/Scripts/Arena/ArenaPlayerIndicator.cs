using UnityEngine;

namespace Escape4Now.Arena
{
    // A small ground ring in each player's color sits under them. The potato holder also gets a pulsing gold outer ring.
    [RequireComponent(typeof(ArenaParticipant))]
    public sealed class ArenaPlayerIndicator : MonoBehaviour
    {
        [Header("Ground Ring")]
        [SerializeField, Min(.1f)]
        private float radius = .38f;
        [SerializeField, Min(.005f)]
        private float width = .035f;
        [SerializeField, Range(16, 64)]
        private int segments = 32;
        [Header("Potato Holder")]
        [SerializeField]
        private Color holderColor = new Color(1, .72f, .12f);
        [SerializeField, Min(1)]
        private float holderRadiusMultiplier = 1.3f;
        [SerializeField, Min(0)]
        private float pulseStrength = .06f;
        [SerializeField, Min(.1f)]
        private float pulseSpeed = 3;
        [Header("Name Plate")]
        [SerializeField, Tooltip("Dark backing behind the name above the player, like the name tag in Race and Survival.")]
        private Color plateColor = new Color(.04f, .07f, .11f, .82f);
        [SerializeField, Tooltip("Extra space around the name, in world units.")]
        private Vector2 platePadding = new Vector2(.08f, .04f);
        private ArenaParticipant player;
        private LineRenderer ring, holder;
        private SpriteRenderer plate;
        private static Sprite plateSprite;
        private float clock;
        private void Awake()
        {
            player = GetComponent<ArenaParticipant>();
        }

        // Build a player-colored floor ring to keep each character easy to identify.
        private LineRenderer Create(string label)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = segments;
            line.startWidth = line.endWidth = width;
            line.sharedMaterial = player.Match.Events != null && player.Match.Events.Pool != null && player.Match.Events.Pool.visuals != null ? player.Match.Events.Pool.visuals.lineMaterial : player.Match.Map.Settings.material;
            return line;
        }

        // Follow the player and refresh the marker for their current state.
        private void LateUpdate()
        {
            DrawNamePlate();
            if (player.Match == null || !player.Alive)
                return;
            if (ring == null)
            {
                ring = Create("Player color ring");
                holder = Create("Potato holder ring");
            }

            if (!player.Match.Paused)
                clock += Time.deltaTime;
            Draw(ring, radius, player.Character.IdentityColor);
            bool carrying = player.Match is HotPotatoController mode && mode.Holder == player && !mode.BetweenRounds;
            holder.enabled = carrying;
            if (carrying)
                Draw(holder, radius * holderRadiusMultiplier * (1 + Mathf.Sin(clock * pulseSpeed) * pulseStrength), holderColor);
        }

        // Fit a dark plate behind the name above the player so it reads on any floor.
        private void DrawNamePlate()
        {
            var label = player.NameLabel;
            bool show = player.Match != null && player.Alive && label != null && label.gameObject.activeInHierarchy
                && !string.IsNullOrEmpty(label.text);
            if (plate == null)
            {
                if (!show) return;
                if (plateSprite == null)
                    plateSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4);
                plate = new GameObject("Name plate").AddComponent<SpriteRenderer>();
                plate.transform.SetParent(transform, false);
                plate.sprite = plateSprite;
            }
            plate.enabled = show;
            if (!show) return;
            var text = label.GetComponent<MeshRenderer>();
            Bounds bounds = text.bounds;
            plate.color = plateColor;
            plate.sortingLayerID = text.sortingLayerID;
            plate.sortingOrder = text.sortingOrder - 2;
            plate.transform.position = new Vector3(bounds.center.x, bounds.center.y, label.transform.position.z + .01f);
            Vector3 parentScale = transform.lossyScale;
            plate.transform.localScale = new Vector3((bounds.size.x + platePadding.x * 2) / parentScale.x,
                (bounds.size.y + platePadding.y * 2) / parentScale.y, 1);
        }

        // Draw the marker in the same isometric floor space as the map.
        private void Draw(LineRenderer line, float size, Color color)
        {
            line.startColor = line.endColor = color;
            line.sortingOrder = player.Match.Map.Order(player.Position) - 1;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                line.SetPosition(i, player.Match.Map.World(player.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size));
            }
        }
    }
}
