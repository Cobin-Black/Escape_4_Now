// Shows the current player's event effects on the HUD and how long they last, plus effects on everyone
// like Blackout or Rain. Works the same in Race and Survival, locally and online.

using System.Collections.Generic;
using Escape4Now.GameModes;
using Escape4Now.Map;
using Escape4Now.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    // Sits on the match HUD next to MatchHudUI, which asks it how much room it needs.
    public sealed class EventEffectsHudUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchUIContext context;
        [SerializeField, Tooltip("The HUD panel the effects are drawn in.")] private RectTransform hud;
        [SerializeField, Tooltip("Text to copy the font and color from.")] private Text styleSource;

        [Header("Layout")]
        [SerializeField, Min(0f)] private float padding = 14f;
        [SerializeField, Min(1f), Tooltip("Height of each effect line.")] private float lineHeight = 18f;
        [SerializeField, Min(1)] private int fontSize = 13;
        [SerializeField] private string heading = "EFFECTS";
        [SerializeField] private Color headingColor = new Color(1f, .78f, .2f);

        [Header("Your Effects")]
        [SerializeField] private string freezeText = "Freeze: skip your next turn";
        [SerializeField] private string luckyNextText = "Lucky Roll: next turn, keep higher die";
        [SerializeField] private string luckyNowText = "Lucky Roll: this roll keeps higher die";
        [SerializeField] private string badNextText = "Bad Roll: next turn, keep lower die";
        [SerializeField] private string badNowText = "Bad Roll: this roll keeps lower die";
        [SerializeField] private string rollBonusText = "+1 on your next roll";
        [SerializeField, Tooltip("{0} = the change, like +2 or -1.")] private string movesNextFormat = "{0} moves next turn";
        [SerializeField, Tooltip("{0} = the change, like +2 or -1.")] private string movesNowFormat = "{0} moves this roll";
        [SerializeField] private string secondChanceText = "Second Chance: blocks a bad event";
        [SerializeField] private string protectedText = "Safe from players until your turn";
        [SerializeField] private string monsterSafeText = "Safe from the monster for now";
        [SerializeField, Tooltip("How other players' effects are shown. {0} = their name, {1} = the effect.")]
        private string otherPlayerFormat = "{0}: {1}";

        [Header("Effects On Everyone ({0} = amount, {1} = turns left)")]
        [SerializeField] private string blackoutFormat = "Blackout: {1} turns left";
        [SerializeField] private string rainFormat = "Rain: -{0} per roll, {1} turns left";
        [SerializeField] private string mudFormat = "Mud: +{0} move cost, {1} turns left";
        [SerializeField] private string sprinklersFormat = "Sprinklers: +{0} moves, {1} turns left";
        [SerializeField] private string branchFormat = "Branch: path blocked, {1} turns left";
        [SerializeField] private string carAlarmFormat = "Car Alarm: monster lured, {1} turns left";

        [Header("Hide The Latest Result When EFFECTS Already Shows It (event names, comma separated)")]
        [SerializeField] private string luckyNames = "Lucky Roll, Random Event";
        [SerializeField] private string badNames = "Bad Roll, Random Event";
        [SerializeField] private string freezeNames = "Freeze, Random Event";
        [SerializeField] private string rollBonusNames = "Good Luck Day";
        [SerializeField] private string movesNames = "Energy Drink, Exhausted, School Bell";
        [SerializeField] private string secondChanceNames = "Second Chance";
        [SerializeField] private string blackoutNames = "Blackout";
        [SerializeField] private string rainNames = "Rain Storm";
        [SerializeField] private string mudNames = "Mud";
        [SerializeField] private string sprinklersNames = "Sprinklers";
        [SerializeField] private string branchNames = "Fallen Branch";
        [SerializeField] private string carAlarmNames = "Car Alarm";

        private RectTransform section;
        private RectTransform notice;
        private float noticeStart;
        private Text label;
        private Image divider;
        private readonly List<string> lines = new List<string>();
        // Event names behind the lines being shown, used to hide a Latest Result that says the same thing.
        private readonly List<string> shownNames = new List<string>();

        public IReadOnlyList<string> Lines => lines;

        // Remember where the event notice starts, since it moves up to make room for the effects.
        private void Awake()
        {
            notice = hud != null ? hud.Find("Event Notice") as RectTransform : null;
            if (notice != null) noticeStart = notice.anchoredPosition.y;
        }

        // True when the Latest Result is about an effect this list already shows, so it isn't shown twice.
        public bool Covers(string message)
        {
            if (string.IsNullOrEmpty(message)) return false;
            foreach (string name in shownNames)
                if (message.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // Called by MatchHudUI every frame. bottom is how much room the sections below it use.
        // Returns the height this section needs, or 0 when there is nothing to show.
        public float Layout(float bottom)
        {
            Collect();
            if (lines.Count == 0 || hud == null)
            {
                if (section != null) section.gameObject.SetActive(false);
                PlaceNotice(bottom, 0f);
                return 0f;
            }
            if (section == null) Build();
            section.gameObject.SetActive(true);
            label.text = "<color=#" + ColorUtility.ToHtmlStringRGB(headingColor) + ">" + heading + "</color>\n" + string.Join("\n", lines);
            // Long lines can wrap, so size the section from the text's real height.
            section.anchoredPosition = new Vector2(0f, bottom);
            section.sizeDelta = new Vector2(0f, (lines.Count + 1) * lineHeight + 10f);
            float height = Mathf.Max((lines.Count + 1) * lineHeight, label.preferredHeight) + 10f;
            section.sizeDelta = new Vector2(0f, height);
            PlaceNotice(bottom, height);
            return height;
        }

        // Make the list of effects for the player whose turn it is, then the ones on everyone.
        private void Collect()
        {
            lines.Clear();
            shownNames.Clear();
            if (context == null || !context.Playing || context.Finished) return;
            // The player whose turn it is goes first, then everyone else with their name in front.
            PlayerCharacter player = context.ActivePlayer;
            if (player != null) AddPlayer(player, "");
            var session = context.Session;
            if (session != null && session.Participants != null)
                for (int i = 0; i < session.Participants.Count; i++)
                {
                    var other = session.Participants[i];
                    if (other == null || other == player || !other.isActiveAndEnabled || other.Health <= 0 || other.HasReachedExit) continue;
                    AddPlayer(other, string.Format(otherPlayerFormat, session.GetPlayerName(i), ""));
                }
            AddEveryone();
        }

        // One player's effects. prefix is empty for the player whose turn it is, or "Name: " for everyone else.
        private void AddPlayer(PlayerCharacter player, string prefix)
        {
            var state = player.EventState;
            if (state == null) return;
            if (state.HasPendingFreeze) Add(prefix + freezeText, freezeNames);
            if (state.HasLuckyRoll) Add(prefix + luckyNowText, luckyNames);
            else if (state.HasLuckyEffect) Add(prefix + luckyNextText, luckyNames);
            if (state.HasBadRoll) Add(prefix + badNowText, badNames);
            else if (state.HasBadRollEffect) Add(prefix + badNextText, badNames);
            if (state.HasRollBonus) Add(prefix + rollBonusText, rollBonusNames);
            if (state.ReadyMovementChange != 0) Add(prefix + string.Format(movesNowFormat, Signed(state.ReadyMovementChange)), movesNames);
            if (state.NextMovementChange != 0) Add(prefix + string.Format(movesNextFormat, Signed(state.NextMovementChange)), movesNames);
            if (state.HasSecondChance) Add(prefix + secondChanceText, secondChanceNames);
            if (state.IsProtectedFromPlayers) Add(prefix + protectedText, "");
            if (player.IsSafeFromMonster) Add(prefix + monsterSafeText, "");
        }

        private void AddEveryone()
        {
            var events = context.Events;
            if (events != null && events.BlackoutTurns > 0) Add(string.Format(blackoutFormat, 0, events.BlackoutTurns), blackoutNames);
            if (context.Session == null || !(context.Session.Mode is SurvivalModeController survival) || survival.Events == null) return;
            var rain = survival.Events.RuleFor(SurvivalEventType.RainStorm);
            if (survival.Events.RainActive)
                Add(string.Format(rainFormat, rain != null ? rain.amount : 1, survival.Events.RainTurns), rainNames);
            if (survival.Events.Environment == null) return;
            foreach (var area in survival.Events.Environment.ActiveEffects)
            {
                string format = area.Type == SurvivalEventType.Mud ? mudFormat
                    : area.Type == SurvivalEventType.Sprinklers ? sprinklersFormat
                    : area.Type == SurvivalEventType.FallenBranch ? branchFormat
                    : area.Type == SurvivalEventType.CarAlarm ? carAlarmFormat : null;
                string names = area.Type == SurvivalEventType.Mud ? mudNames
                    : area.Type == SurvivalEventType.Sprinklers ? sprinklersNames
                    : area.Type == SurvivalEventType.FallenBranch ? branchNames : carAlarmNames;
                if (format == null || area.TurnsLeft <= 0) continue;
                // Two patches of the same thing show as one line.
                string line = string.Format(format, area.Amount, area.TurnsLeft);
                if (!lines.Contains(line)) Add(line, names);
            }
        }

        // From the bottom up: the Survival section, then the effects, then the event notice.
        // In Race there is no section below, so the notice just moves up by the effects' height.
        private void PlaceNotice(float bottom, float height)
        {
            if (notice == null) return;
            float y = bottom > 0f ? bottom + 8f : noticeStart;
            notice.anchoredPosition = new Vector2(notice.anchoredPosition.x, y + height);
        }

        // Show a line and remember which event names it stands for.
        private void Add(string line, string names)
        {
            lines.Add(line);
            if (string.IsNullOrEmpty(names)) return;
            foreach (string name in names.Split(','))
                if (name.Trim().Length > 0) shownNames.Add(name.Trim());
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        // Make the section once: a divider line and one text block, in the HUD's font.
        private void Build()
        {
            var go = new GameObject("Event Effects", typeof(RectTransform));
            section = (RectTransform)go.transform;
            section.SetParent(hud, false);
            section.anchorMin = new Vector2(0f, 0f);
            section.anchorMax = new Vector2(1f, 0f);
            section.pivot = new Vector2(.5f, 0f);

            var line = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var lineRect = (RectTransform)line.transform;
            lineRect.SetParent(section, false);
            lineRect.anchorMin = new Vector2(0f, 1f);
            lineRect.anchorMax = new Vector2(1f, 1f);
            lineRect.offsetMin = new Vector2(padding, -1f);
            lineRect.offsetMax = new Vector2(-padding, 0f);
            divider = line.GetComponent<Image>();
            divider.color = new Color(.25f, .36f, .42f);
            divider.raycastTarget = false;

            var words = new GameObject("Effects Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var rect = (RectTransform)words.transform;
            rect.SetParent(section, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, 4f);
            // A little extra room on the right so long lines wrap inside the panel's border.
            rect.offsetMax = new Vector2(-padding - 6f, -6f);
            label = words.GetComponent<Text>();
            label.font = styleSource != null ? styleSource.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.color = styleSource != null ? styleSource.color : Color.white;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.UpperLeft;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }
}
