// Wrong moves a Survival bot makes when it misses a task. How often that happens is
// Task Success Chance in the session's Bot Thinking and Puzzle Timing settings.

using System;
using Escape4Now.Puzzles;

namespace Escape4Now.Bots
{
    // Plans the mistake for a missed task. SurvivalBotController decides when a task is missed.
    public static class SurvivalBotPuzzleMistakes
    {
        // When a bot will miss this attempt: the number of correct actions it makes first.
        // Wires, batteries and button order can go wrong partway through. Other tasks go wrong at the start.
        public static int MistakeStep(PuzzleSession puzzle, System.Random random)
        {
            switch (puzzle.Definition.type)
            {
                case SurvivalPuzzleType.ButtonSequence: return random.Next(puzzle.Sequence.Length);
                case SurvivalPuzzleType.MatchWires:
                case SurvivalPuzzleType.Batteries: return random.Next(puzzle.Left.Length);
                default: return 0;
            }
        }

        // A wrong move a player could make: wrong pair, wrong button or wrong code. These fail the puzzle normally.
        // Number, switch and circuit puzzles can't be failed by a move, only by time, so this returns null
        // and the bot gives up instead.
        public static Action Mistake(PuzzleSession puzzle, System.Random random)
        {
            switch (puzzle.Definition.type)
            {
                case SurvivalPuzzleType.EnterCode:
                    if (string.IsNullOrEmpty(puzzle.Code)) return null;
                    int last = puzzle.Code.Length - 1;
                    int digit = (puzzle.Code[last] - '0' + 1 + random.Next(9)) % 10;
                    string wrong = puzzle.Code.Substring(0, last) + digit;
                    return () => puzzle.SubmitCode(wrong);
                case SurvivalPuzzleType.MatchWires:
                case SurvivalPuzzleType.Batteries:
                    for (int left = 0; left < puzzle.Left.Length; left++)
                    {
                        if (puzzle.Matched[left]) continue;
                        for (int right = 0; right < puzzle.Right.Length; right++)
                            if (puzzle.Left[left] != puzzle.Right[right])
                            {
                                int a = left, b = right;
                                return () => puzzle.Connect(a, b);
                            }
                    }
                    return null;
                case SurvivalPuzzleType.ButtonSequence:
                    int count = puzzle.Definition.Count;
                    if (count < 2 || puzzle.SequenceProgress >= puzzle.Sequence.Length) return null;
                    int button = (puzzle.Sequence[puzzle.SequenceProgress] + 1 + random.Next(count - 1)) % count;
                    return () => puzzle.PressSequence(button);
                default:
                    return null;
            }
        }
    }
}
