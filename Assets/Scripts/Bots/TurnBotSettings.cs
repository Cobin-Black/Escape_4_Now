// Inspector timing for Race and Survival bots, so they take about as long as a person to act.

using System;
using UnityEngine;

namespace Escape4Now.Bots
{
    // Shared pacing only. Race and Survival keep their own decisions and game rules.
    [Serializable]
    public sealed class TurnBotSettings
    {
        [Min(.05f), Tooltip("Thinking time before a bot starts its turn.")]
        public float turnThinkSeconds = .6f;
        [Min(.05f), Tooltip("Time spent looking through a storage object before collecting its item.")]
        public float searchSeconds = .8f;
        [Min(.05f), Tooltip("Time spent reading a newly opened Survival puzzle.")]
        public float puzzleReadSeconds = 2f;
        [Min(.05f), Tooltip("Time between connections, button presses, switches and circuit rotations.")]
        public float puzzleActionSeconds = .55f;
        [Min(.05f), Tooltip("Time to enter each digit before submitting a code.")]
        public float codeDigitSeconds = .4f;
        [Range(0f, 1f), Tooltip("Chance a Survival bot completes a task it starts. On a miss it makes a wrong move a person could make "
            + "(wrong pair, button or code), or gives up on tasks with no wrong move. Its turn ends and the task stays open, as for a person.")]
        public float taskSuccessChance = .8f;
        [Min(0), Tooltip("When event tiles are shown, the most extra tiles a bot will walk to use a helpful event. It only goes "
            + "if the event is worth more than the extra walking, so winning stays the main goal. 0 turns it off.")]
        public int helpfulEventDetourTiles = 2;
        [Min(0), Tooltip("How many tiles a Lucky Roll is worth to a bot. Keeping the higher of two dice is about 1 move more.")]
        public int luckyRollWorth = 1;
        [Min(0), Tooltip("How many tiles Second Chance is worth to a bot.")]
        public int secondChanceWorth = 1;
        [Min(1), Tooltip("Survival bots notice the monster within this many tiles, with a clear sight line.")]
        public int monsterAwarenessTiles = 8;
    }
}
