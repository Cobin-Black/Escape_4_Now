// Editable look of the Race and Survival event tiles: colors, names, sizes, glow and the hover label.
// One shared asset (Assets/Settings/Event Tile Style.asset) is used by both modes, so they always match.

using UnityEngine;

namespace Escape4Now.Map
{
    // Linked from each Race event prefab and from Survival Event Settings.
    [CreateAssetMenu(menuName = "Escape 4 Now/Events/Event Tile Style")]
    public sealed class EventTileStyle : ScriptableObject
    {
        [Header("Colors: who the event affects")]
        public Color positiveColor = new Color(.24f, .82f, .44f, 1);
        public Color negativeColor = new Color(.95f, .33f, .31f, 1);
        public Color neutralColor = new Color(.27f, .66f, 1f, 1);
        [Tooltip("Events that affect every player.")]
        public Color globalColor = new Color(1f, .74f, .2f, 1);
        [Tooltip("Color of the icon drawn on the plate.")]
        public Color iconColor = new Color(.07f, .08f, .12f, 1);

        [Header("Survival: tiles only show whether the event helps or hurts")]
        public EventTileIcon positiveIcon = EventTileIcon.Plus;
        public EventTileIcon negativeIcon = EventTileIcon.Exclamation;
        public EventTileIcon neutralIcon = EventTileIcon.Question;
        public string positiveName = "Good event";
        public string negativeName = "Bad event";
        public string neutralName = "Surprise event";
        public string globalName = "Affects everyone";

        [Header("Plate shape (fractions of a map tile)")]
        [Range(.2f, .5f), Tooltip("Half the plate's width and height compared with the tile.")]
        public float plateSize = .45f;
        [Range(0f, .4f), Tooltip("Plate thickness compared with the tile height.")]
        public float thickness = .09f;
        [Range(0f, .4f), Tooltip("Plate thickness while the mouse is over it.")]
        public float hoverThickness = .17f;
        [Range(.5f, 1f), Tooltip("Size of the colored top inside the dark rim.")]
        public float topInset = .84f;
        [Range(.1f, 1f), Tooltip("Icon height compared with the tile height.")]
        public float iconSize = .56f;
        [Range(0f, 1f), Tooltip("How much lighter the back of the top face is.")]
        public float topHighlight = .4f;

        [Header("Glow")]
        [Range(0f, 1f), Tooltip("Glow strength at the quietest point of the pulse.")] public float glowMinimum = .18f;
        [Range(0f, 1f), Tooltip("Extra glow strength at the brightest point of the pulse.")] public float glowPulse = .3f;
        [Tooltip("How far the glow reaches past the plate, from its smallest to its largest.")]
        public Vector2 glowReach = new Vector2(1.06f, 1.22f);
        [Min(0f), Tooltip("Pulses per second times 2π. 0 stops the pulse.")]
        public float pulseSpeed = 2.4f;

        [Header("Hover label")]
        [Tooltip("Show the event's name above the tile while the map pointer is over it.")]
        public bool showNameOnHover = true;
        [Range(.05f, .3f), Tooltip("Text size compared with the tile height.")]
        public float labelTextSize = .12f;
        [Tooltip("How high the label sits above the tile, compared with the tile height.")]
        public float labelHeight = 1.02f;
        public Color labelBackground = new Color(.06f, .07f, .1f, .92f);
        public Color labelText = Color.white;
        [Tooltip("Draws the label over furniture and players.")]
        public int labelSortingOrder = 32000;

        private static EventTileStyle fallback;

        // Used only if a prefab or setting has no style assigned, so a missing reference never hides events.
        public static EventTileStyle Fallback
        {
            get
            {
                if (fallback == null)
                {
                    fallback = CreateInstance<EventTileStyle>();
                    fallback.hideFlags = HideFlags.DontSave;
                }
                return fallback;
            }
        }

        // Plate color for who the event affects.
        public Color ColorFor(MapEventCategory category)
        {
            switch (category)
            {
                case MapEventCategory.Positive: return positiveColor;
                case MapEventCategory.Negative: return negativeColor;
                case MapEventCategory.Neutral: return neutralColor;
                default: return globalColor;
            }
        }

        // Survival symbol for who the event affects.
        public EventTileIcon IconFor(MapEventCategory category)
            => category == MapEventCategory.Positive ? positiveIcon : category == MapEventCategory.Negative ? negativeIcon : neutralIcon;

        // Survival hover name for who the event affects.
        public string NameFor(MapEventCategory category)
        {
            switch (category)
            {
                case MapEventCategory.Positive: return positiveName;
                case MapEventCategory.Negative: return negativeName;
                case MapEventCategory.Neutral: return neutralName;
                default: return globalName;
            }
        }
    }
}
