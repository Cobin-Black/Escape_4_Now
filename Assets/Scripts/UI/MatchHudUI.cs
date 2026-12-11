// Shows the current turn, player, dice, time and mode-specific objective in the shared HUD.

using Escape4Now.Multiplayer;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Escape4Now.UI
{
    public sealed class MatchHudUI : MonoBehaviour
    {
        [Header("Unity UI References")]
        [SerializeField] private MatchUIContext context;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text turn;
        [SerializeField] private Text playerName;
        [SerializeField] private Text action;
        [SerializeField] private Text time;
        [SerializeField] private Text objective;
        [SerializeField] private GameObject objectiveSection;
        [SerializeField] private GameObject timerSection;
        [SerializeField] private GameObject timerDivider;
        [SerializeField] private DiceDisplay dice;
        [SerializeField] private RectTransform attachedNotice;
        [SerializeField, Tooltip("Optional. Lists the players' event effects and how long they last.")]
        private EventEffectsHudUI effects;
        [Header("Stacking")]
        [SerializeField, Min(0f), Tooltip("Space between the objective, the latest result and the effects list.")]
        private float sectionGap = 6f;
        [SerializeField, Min(0f), Tooltip("Space under the last section, above the Survival health or abilities.")]
        private float bottomPadding = 8f;
        [SerializeField, Min(1f), Tooltip("Height of the OBJECTIVE heading above the objective text.")]
        private float objectiveHeadingHeight = 18f;
        [Header("Panel Layout")]
        [SerializeField, Min(1f), Tooltip("Height of the turn and dice rows. The sections below stack under them.")]
        private float heightWithoutObjective = 121f;
        [Header("Copy")]
        [SerializeField] private string turnFormat = "TURN  {0}";
        [SerializeField] private string movesFormat = "MOVES {0}";
        [SerializeField] private string rollingText = "ROLLING";
        [SerializeField] private string rollFormat = "{0}";
        [SerializeField] private string rollFallback = "ROLL";
        // The objective text (such as the Survival task count), so a tutorial can point at it.
        public RectTransform ObjectiveRect => objective != null ? objective.rectTransform : null;
        public Rect PanelRect => panel.activeInHierarchy
            ? MatchUIContext.ScreenRect((RectTransform)panel.transform) : default;
        public Rect OccupiedRect
        {
            get
            {
                Rect bounds = PanelRect;
                if (attachedNotice == null || !attachedNotice.gameObject.activeInHierarchy) return bounds;
                Rect notice = MatchUIContext.ScreenRect(attachedNotice);
                return Rect.MinMaxRect(Mathf.Min(bounds.xMin, notice.xMin), Mathf.Min(bounds.yMin, notice.yMin),
                    Mathf.Max(bounds.xMax, notice.xMax), Mathf.Max(bounds.yMax, notice.yMax));
            }
        }


        //Shared by every gamemode. Monster health and abilities live in MonsterHudUI so this HUD
        //never depends on Monster-only references.
        private void LateUpdate()
        {
            var player = context.ActivePlayer;
            var monster = context.Monster;
            bool monsterTurn = monster != null && context.Turns != null
                && context.Turns.CurrentTurnOwner == Escape4Now.TurnSystem.TurnOwner.Enemy;
            panel.SetActive((player != null || monsterTurn) && !context.Finished);
            if (!panel.activeSelf) return;
            turn.text = string.Format(turnFormat, context.Turns != null ? context.Turns.TurnNumber : 1);
            bool hasTimer = context.Timer != null;
            timerSection.SetActive(hasTimer);
            timerDivider.SetActive(hasTimer);
            if (hasTimer) time.text = MatchUIContext.FormatTime(context.Timer.TimeRemaining);

            string text = "";
            if (monsterTurn)
            {
                playerName.text = "MONSTER";
                var monsterRoll = monster.RollDiceAction;
                action.text = monster.HasRolled ? string.Format(movesFormat, monster.MovesRemaining)
                    : monster.IsRolling || monster.IsAIControlled ? rollingText
                    : string.Format(rollFormat, monsterRoll != null ? monsterRoll.GetBindingDisplayString(0).ToUpperInvariant() : rollFallback);
                dice.Show(monster.HasRolled ? monster.LastRoll : 1, monster.IsRolling);
            }
            else
            {
                playerName.text = (context.Turns != null ? context.Turns.CurrentTurnName : player.name).ToUpperInvariant();
                var roll = player.InputBindings != null ? player.InputBindings.RollDice : null;
                action.text = player.IsRollAnimating ? rollingText : player.HasRolled
                    ? string.Format(movesFormat, player.MovesRemaining)
                    : string.Format(rollFormat, roll != null ? roll.GetBindingDisplayString(0).ToUpperInvariant() : rollFallback);
                //Double Dice shows both dice it rolled; every other roll shows one die.
                if (player.HasRolled && player.SecondDie > 0)
                    dice.Show(player.FirstDie, player.SecondDie, player.IsRollAnimating);
                else
                    dice.Show(player.HasRolled ? player.LastRoll : 1, player.IsRollAnimating);
                text = player.Mode != null ? player.Mode.GetObjective(player) : "";
            }
            bool hasObjective = !string.IsNullOrEmpty(text);
            objectiveSection.SetActive(hasObjective);
            objective.text = text;

            // Stack the sections from the top, each one only as tall as its text, so there is no empty gap:
            // objective, then the latest result, then the effects list.
            var sectionRect = (RectTransform)objectiveSection.transform;
            float y = hasObjective ? -sectionRect.anchoredPosition.y : heightWithoutObjective - bottomPadding;
            if (hasObjective)
            {
                var textRect = objective.rectTransform;
                float textHeight = Mathf.Max(textRect.sizeDelta.y, objective.preferredHeight);
                textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, textHeight);
                // A little room under the last line, the same as the saved layout.
                float sectionHeight = objectiveHeadingHeight + textHeight + 4f;
                sectionRect.sizeDelta = new Vector2(sectionRect.sizeDelta.x, sectionHeight);
                y += sectionHeight;
            }
            if (attachedNotice != null && attachedNotice.gameObject.activeSelf)
            {
                var message = attachedNotice.GetComponentInChildren<Text>();
                float noticeHeight = message != null ? Mathf.Ceil(message.preferredHeight) + 2f : attachedNotice.sizeDelta.y;
                PlaceBelow(attachedNotice, y + sectionGap, noticeHeight);
                y += sectionGap + noticeHeight;
            }
            if (effects != null)
            {
                float effectsHeight = effects.Layout(y + sectionGap);
                if (effectsHeight > 0f) y += sectionGap + effectsHeight;
            }
            float panelHeight = y + bottomPadding;

            // Add space for Health or Abilities only in Survival Mode.
            bool survivalMode = context.Session != null
                && context.Session.Mode is Escape4Now.GameModes.SurvivalModeController;

            if (survivalMode)
            {
                bool isMonsterTurn = monsterTurn;

                panelHeight += isMonsterTurn ? 92f : 40f;
            }

            ((RectTransform)panel.transform).SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical, panelHeight);
        }

        // Put a section at a distance from the top of the panel, keeping its side margins.
        private static void PlaceBelow(RectTransform rect, float top, float height)
        {
            float left = rect.offsetMin.x, right = rect.offsetMax.x;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(right, 0f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(right - left, height);
        }
    }
}
