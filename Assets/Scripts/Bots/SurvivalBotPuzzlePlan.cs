using System;
using System.Collections.Generic;
using Escape4Now.Puzzles;

namespace Escape4Now.Bots
{
    // Plans legal puzzle actions. The controller spaces them out and checks the real attempt deadline.
    public static class SurvivalBotPuzzlePlan
    {
        // Return one legal action at a time. The bot controller decides when to perform it.
        public static IEnumerable<Action> Actions(PuzzleSession puzzle)
        {
            switch (puzzle.Definition.type)
            {
                case SurvivalPuzzleType.EnterCode:
                    yield return () => puzzle.SubmitCode(puzzle.Code);
                    break;
                case SurvivalPuzzleType.MatchWires:
                case SurvivalPuzzleType.Batteries:
                    for (int left = 0; left < puzzle.Left.Length; left++)
                        for (int right = 0; right < puzzle.Right.Length; right++)
                            if (puzzle.Left[left] == puzzle.Right[right])
                            {
                                int a = left, b = right;
                                yield return () => puzzle.Connect(a, b);
                                break;
                            }
                    break;
                case SurvivalPuzzleType.SortSupplies:
                case SurvivalPuzzleType.ArrangeNumbers:
                    for (int i = 0; i < puzzle.Values.Length; i++)
                        if (puzzle.Values[i] != i)
                            for (int j = i + 1; j < puzzle.Values.Length; j++)
                                if (puzzle.Values[j] == i)
                                {
                                    int a = i, b = j;
                                    yield return () => puzzle.SwapNumbers(a, b);
                                    break;
                                }
                    break;
                case SurvivalPuzzleType.Breaker:
                    for (int i = 0; i < puzzle.Switches.Length; i++)
                        if (puzzle.Switches[i] != puzzle.Targets[i])
                        {
                            int button = i;
                            yield return () => puzzle.FlipSwitch(button);
                        }
                    break;
                case SurvivalPuzzleType.PowerSwitches:
                    int count = puzzle.Switches.Length;
                    // In this ring each switch changes itself and its next neighbor.
                    // Trying either first switch determines every other switch; no exhaustive combinations needed.
                    for (int first = 0; first <= 1; first++)
                    {
                        var flips = new bool[count];
                        flips[0] = first != 0;
                        for (int i = 1; i < count; i++)
                            flips[i] = !puzzle.Switches[i] ^ flips[i - 1];
                        if ((puzzle.Switches[0] ^ flips[0] ^ flips[count - 1]) != true) continue;
                        for (int i = 0; i < count; i++)
                            if (flips[i])
                            {
                                int button = i;
                                yield return () => puzzle.FlipSwitch(button);
                            }
                        break;
                    }
                    break;
                case SurvivalPuzzleType.ButtonSequence:
                    foreach (int value in puzzle.Sequence)
                    {
                        int button = value;
                        yield return () => puzzle.PressSequence(button);
                    }
                    break;
                case SurvivalPuzzleType.Circuit:
                    foreach (int cell in CircuitRotations(puzzle))
                    {
                        int piece = cell;
                        yield return () => puzzle.RotateCircuit(piece);
                    }
                    break;
            }
        }

        // When a bot will miss this attempt: the number of correct actions it makes first.
        // Wires, batteries and button order can go wrong partway through; other tasks go wrong at the start.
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

        // A wrong move a person could make: a wrong pair, a wrong button or a wrong code. Each one fails the
        // attempt through the puzzle's own rules. Number, switch and circuit tasks have no wrong move
        // (people fail them only by running out of time), so they return null and the bot gives up instead.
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

        // Search connected routes instead of all 4^(board size) whole-board rotations.
        private static IEnumerable<int> CircuitRotations(PuzzleSession puzzle)
        {
            int[] turns = new int[puzzle.Ports.Length];
            bool[] visited = new bool[turns.Length];
            int budget = 20000;
            if (!FindRoute(puzzle, puzzle.StartCell, 8, visited, turns, ref budget)) yield break;
            for (int cell = 0; cell < turns.Length; cell++)
                for (int turn = 0; turn < turns[cell]; turn++) yield return cell;
        }

        // Try rotations along one connected route. The limit prevents a difficult board from freezing a frame.
        private static bool FindRoute(PuzzleSession puzzle, int cell, int incoming, bool[] visited, int[] turns, ref int budget)
        {
            if (--budget < 0) return false;
            visited[cell] = true;
            int ports = puzzle.Ports[cell], size = puzzle.Definition.circuitSize;
            int[] bits = { 1, 2, 4, 8 }, dx = { 0, 1, 0, -1 }, dy = { -1, 0, 1, 0 };
            for (int turn = 0; turn < 4; turn++)
            {
                if ((ports & incoming) != 0)
                {
                    turns[cell] = turn;
                    if (cell == puzzle.EndCell && (ports & 2) != 0) return true;
                    for (int d = 0; d < 4; d++)
                    {
                        if ((ports & bits[d]) == 0 || bits[d] == incoming) continue;
                        int x = cell % size + dx[d], y = cell / size + dy[d];
                        if (x < 0 || y < 0 || x >= size || y >= size) continue;
                        int next = y * size + x;
                        if (!visited[next] && FindRoute(puzzle, next, bits[(d + 2) % 4], visited, turns, ref budget)) return true;
                    }
                }
                ports = ((ports << 1) & 15) | (ports >> 3);
            }
            visited[cell] = false;
            turns[cell] = 0;
            return false;
        }
    }
}
