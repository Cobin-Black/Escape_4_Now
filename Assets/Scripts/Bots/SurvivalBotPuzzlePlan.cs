// The correct steps a Survival bot takes to solve each kind of puzzle, one action at a time.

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
                    // Picking the first switch decides all the others, so there's no need to try every combination.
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

        // Only search connected routes instead of trying every rotation of the whole board.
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
