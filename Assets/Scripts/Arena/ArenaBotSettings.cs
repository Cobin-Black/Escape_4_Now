using System;
using UnityEngine;

namespace Escape4Now.Arena
{
    // These settings change bot decisions, never player speed, attack strength or mode rules.
    [Serializable]
    public sealed class ArenaBotSettings
    {
        // Give players a moment to see the arena before bots begin acting.
        [Min(.1f)] public float startingDelay = .8f;
        [Tooltip("Thinking interval, in seconds. Bots keep moving smoothly between decisions.")]
        public Vector2 decisionSeconds = new Vector2(.25f, .45f);
        [Tooltip("Reaction time after the potato changes hands.")]
        public Vector2 holderReactionSeconds = new Vector2(.35f, .65f);
        // These are bot attempt intervals. The game still checks whether an action is allowed.
        [Min(.05f)] public float passAttemptSeconds = .35f;
        [Min(.1f)] public float repathSeconds = .65f;
        [Min(.1f)] public float stuckSeconds = 1.2f;
        [Min(.1f)] public float recoverySeconds = .7f;
        [Min(0)] public float hillChaseAllowance = 1.5f;
        [Min(0)] public float escapeTravelCost = .15f;
        [Min(0)] public float deadEndPenalty = 3f;
        [Min(0)] public float targetMemorySeconds = 1.2f;
        [Min(.1f)] public float rulerAttemptSeconds = 1f;
        [Min(.1f)] public float spitballAttemptSeconds = 1.5f;

        [Header("Fairness")]
        [Min(1), Tooltip("During Lights Out, thinking takes this many times longer.")]
        public float blackoutDecisionScale = 1.5f;
        [Min(1), Tooltip("During Lights Out, bots only notice players within this many tiles. Farther players are remembered where they were last seen.")]
        public float blackoutSightTiles = 4f;
        [Tooltip("Reaction time after an opponent lines up before a bot swings or fires, in seconds.")]
        public Vector2 aimReactionSeconds = new Vector2(.15f, .35f);
        [Range(0, 1), Tooltip("Chance per decision to swing or fire a little early when an opponent is almost lined up. These can miss.")]
        public float earlySwingChance = .15f;
        [Min(1), Tooltip("How far past the real range and angle an early swing can happen.")]
        public float looseAimScale = 1.35f;
        [Tooltip("Time to notice the hill moving or a new item appearing, in seconds.")]
        public Vector2 noticeSeconds = new Vector2(.3f, .6f);

        // Sanitize Inspector ranges before choosing a delay.
        public static float Delay(Vector2 range) => UnityEngine.Random.Range(
            Mathf.Max(.05f, Mathf.Min(range.x, range.y)), Mathf.Max(.05f, Mathf.Max(range.x, range.y)));
    }
}
