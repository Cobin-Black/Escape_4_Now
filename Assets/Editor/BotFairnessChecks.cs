// Editor checks that bots solve every puzzle legally, miss tasks fairly, respect timeouts and can reach arena spaces.

using System;
using Escape4Now.Bots;
using Escape4Now.Puzzles;
using Escape4Now.Arena;
using UnityEditor;
using UnityEngine;

// Regression checks use real puzzle rules; they never change a normal match.
public static class BotFairnessChecks
{
    // Check generated puzzle solutions and confirm that bot actions cannot solve an expired attempt.
    public static void PuzzlePlans()
    {
        try
        {
            int attempts = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:SurvivalPuzzleDefinition"))
            {
                var definition = AssetDatabase.LoadAssetAtPath<SurvivalPuzzleDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                for (int seed = 0; seed < 80; seed++)
                {
                    var puzzle = new PuzzleSession(definition, seed);
                    // Waiting for the preview consumes real attempt time too.
                    if (definition.type == SurvivalPuzzleType.ButtonSequence)
                        puzzle.Tick(puzzle.Sequence.Length * (definition.sequenceFlashSeconds + definition.sequenceGapSeconds) + .01f);
                    int actions = 0;
                    foreach (var action in SurvivalBotPuzzlePlan.Actions(puzzle))
                    {
                        action();
                        if (++actions > 200) throw new Exception("Unbounded bot puzzle actions");
                        if (puzzle.Solved) break;
                    }
                    Require(puzzle.Solved && !puzzle.Failed, definition.name + " bot solution, seed " + seed);
                    var expired = new PuzzleSession(definition, seed);
                    expired.Tick(definition.timeLimitSeconds + 1);
                    foreach (var action in SurvivalBotPuzzlePlan.Actions(expired)) action();
                    Require(expired.Failed && expired.TimedOut && !expired.Solved, "Bot cannot bypass task timeout");
                    CheckMistake(definition, seed);
                    attempts++;
                }
            }
            Require(attempts >= 720, "All nine task definitions are covered");
            CheckNavigation();
            Debug.Log("BOT PUZZLE FAIRNESS PASSED: " + attempts + " legal solutions and timeout checks.");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    // A bot that misses a task makes a wrong move partway through, or gives up when the task has none.
    // Either way the attempt is never solved.
    private static void CheckMistake(SurvivalPuzzleDefinition definition, int seed)
    {
        var puzzle = new PuzzleSession(definition, seed);
        if (definition.type == SurvivalPuzzleType.ButtonSequence)
            puzzle.Tick(puzzle.Sequence.Length * (definition.sequenceFlashSeconds + definition.sequenceGapSeconds) + .01f);
        var random = new System.Random(seed);
        int mistakeStep = SurvivalBotPuzzleMistakes.MistakeStep(puzzle, random), step = 0;
        bool wrongMove = false;
        foreach (var action in SurvivalBotPuzzlePlan.Actions(puzzle))
        {
            if (step++ == mistakeStep)
            {
                var mistake = SurvivalBotPuzzleMistakes.Mistake(puzzle, random);
                wrongMove = mistake != null;
                mistake?.Invoke();
                break;
            }
            action();
        }
        Require(step == mistakeStep + 1, definition.name + " bot reaches its mistake before finishing, seed " + seed);
        bool canGoWrong = definition.type == SurvivalPuzzleType.EnterCode || definition.type == SurvivalPuzzleType.MatchWires
            || definition.type == SurvivalPuzzleType.Batteries || definition.type == SurvivalPuzzleType.ButtonSequence;
        Require(wrongMove == canGoWrong, definition.name + " bot makes a wrong move only where a person can");
        Require(!puzzle.Solved && puzzle.Failed == canGoWrong && !puzzle.TimedOut, definition.name + " missed attempt fails by the task's own rules, seed " + seed);
    }

    // Stop the check with a clear message when something is wrong.
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException("FAIL: " + message);
    }

    // Check real generated layouts, including the extra clearance a player's body needs.
    private static void CheckNavigation()
    {
        foreach (string name in new[] { "FreeForAll", "HotPotato" })
        {
            var settings = AssetDatabase.LoadAssetAtPath<ArenaMapSettings>("Assets/Settings/Arena/" + name + " Map.asset");
            for (int seed = 0; seed < 40; seed++)
            {
                var layout = new ArenaLayout(settings, new System.Random(seed));
                var cells = layout.Cells();
                Vector2Int start = cells.Find(c => layout.Fits(c, settings.playerRadius));
                var navigation = new ArenaBotNavigation();
                navigation.Rebuild(layout, start, settings.playerRadius);
                int count = 0;
                foreach (var goal in navigation.Reachable)
                {
                    var path = navigation.PathTo(goal);
                    Require(path.Count == navigation.DistanceTo(goal), "Cached route distance matches its path");
                    Vector2 previous = start;
                    foreach (var step in path)
                    {
                        Require(navigation.FitsStep(previous, step), "Route has clearance between tile centers");
                        previous = step;
                    }
                    count++;
                }
                Require(count > 1, "Bot has reachable movement space");
                var avoid = cells.Find(c => c != start && navigation.DistanceTo(c) != int.MaxValue);
                navigation.Rebuild(layout, start, settings.playerRadius, c => c == avoid);
                Require(navigation.DistanceTo(avoid) == int.MaxValue, "Visible hazard is excluded from routes");
            }
        }
        Debug.Log("BOT NAVIGATION PASSED: 80 gym/auditorium layouts, cached routes, footprint clearance and hazard avoidance.");
    }
}
