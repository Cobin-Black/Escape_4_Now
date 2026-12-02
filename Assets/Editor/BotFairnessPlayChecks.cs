// Play Mode checks that bots in every mode play like people do.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Escape4Now.Arena;
using Escape4Now.Bots;
using Escape4Now.Map;
using Escape4Now.Multiplayer;
using Escape4Now.Multiplayer.RelayTesting;
using Escape4Now.Player;
using Escape4Now.Puzzles;
using Escape4Now.TurnSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Checks real local/host bot decisions and guest authority, without contacting Unity Relay.
[InitializeOnLoad]
public static class BotFairnessPlayChecks
{
    private const string Running = "BotFairnessPlayChecks.Running";
    private static double deadline;
    // Unity reloads scripts when Play starts, so the checks resume from here once Play Mode is running.
    static BotFairnessPlayChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            deadline = EditorApplication.timeSinceStartup + 240;
            EditorApplication.update += Watchdog;
            var runner = new GameObject("Bot fairness checks").AddComponent<BotFairnessCheckRunner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Guard(Check()));
        };
    }
    // Run in a separate editor with -executeMethod BotFairnessPlayChecks.Run. Unity closes when it finishes.
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FreeForAll.unity");
        SessionState.SetBool(Running, true);
        EditorApplication.isPlaying = true;
    }
    // Fail instead of waiting forever if a check gets stuck.
    private static void Watchdog()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Bot fairness checks timed out"); Finish(1); }
    }
    // Run the checks, turning any exception into a failed exit code.
    private static IEnumerator Guard(IEnumerator check)
    {
        // Flatten nested checks so an exception in any coroutine reports a failing exit code.
        var stack = new Stack<IEnumerator>();
        stack.Push(check);
        while (stack.Count > 0)
        {
            object next;
            try
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                next = stack.Peek().Current;
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); yield break; }
            if (next is IEnumerator child) stack.Push(child);
            else yield return next;
        }
        Debug.Log(Array.IndexOf(Environment.GetCommandLineArgs(), "-botMonsterOnly") >= 0
            ? "BOT MONSTER PLAY PASSED: sight, memory, warning snapshots and real AI turn."
            : "BOT FAIRNESS PLAY PASSED: local and online-host arena movement, pause, pass reactions, guest authority, Race turns, Survival task pacing/timeouts/missed tasks, monster sight/memory and warning replication.");
        Finish(0);
    }
    // Put the editor back as it was and close Unity with the result. 0 = passed, 1 = failed.
    private static void Finish(int code)
    {
        SessionState.SetBool(Running, false);
        EditorApplication.update -= Watchdog;
        Time.timeScale = 1;
        EditorApplication.Exit(code);
    }
    // Every bot check, local and online.
    private static IEnumerator Check()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-botMonsterOnly") >= 0)
        { yield return CheckMonster(); yield break; }
        foreach (string scene in new[] { "FreeForAll", "HotPotato" })
            for (int role = 0; role < 3; role++) yield return CheckArena(scene, role);
        yield return CheckRace(false);
        yield return CheckRace(true);
        yield return CheckSurvival(false);
        yield return CheckSurvival(true);
        yield return CheckMonster();
    }
    // Arena bots move, stop on pause and pass the potato fairly.
    // role: 0 = local, 1 = online host, 2 = online guest.
    private static IEnumerator CheckArena(string scene, int role)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        var match = Object.FindFirstObjectByType<ArenaMatch>();
        if (role > 0) match.ConfigureOnline(role == 2);
        Require(match.StartMatch(4, new[] { "A", "B", "C", "D" }, new[] { -1, -1, -1, -1 },
            new[] { true, true, true, true }), match.Error);
        var starts = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            var actor = match.Players[i];
            starts[i] = actor.Position;
            Require((actor.GetComponent<ArenaBotController>() != null) == (role != 2), "Only the authority runs arena bots");
            Require(!actor.Input.UsesKeyboard, "Bots do not reserve human controls");
        }
        yield return new WaitForSeconds(.25f);
        for (int i = 0; i < 4; i++) Require(Vector2.Distance(starts[i], match.Players[i].Position) < .01f, "No bot head start");
        yield return new WaitForSeconds(2.5f);
        bool moved = false;
        for (int i = 0; i < 4; i++)
        {
            moved |= Vector2.Distance(starts[i], match.Players[i].Position) > .1f;
            Require(match.Map.Layout.Fits(match.Players[i].Position, match.Map.Settings.playerRadius), "Bots respect footprint collision");
        }
        Require(moved == (role != 2), "Local/host bots move; replicas do not simulate bots");
        match.SetPaused(true);
        if (role > 0) match.ApplyOnlineState(true, true, "", "");
        Vector2 paused = match.Players[0].Position;
        yield return new WaitForSecondsRealtime(.2f);
        Require(Vector2.Distance(paused, match.Players[0].Position) < .001f, "Pause stops bot movement");
        match.SetPaused(false);
        if (role > 0) match.ApplyOnlineState(true, false, "", "");

        if (match is HotPotatoController potato && role != 2)
        {
            // Use a fresh two-player round so another bot cannot receive the test pass.
            match.ReturnToSetup();
            Require(match.StartMatch(2, new[] { "Passer", "Receiver" }, new[] { -1, -1 }, new[] { true, true }), match.Error);
            // Hold positions still to isolate reaction and pass rules from pathfinding.
            foreach (var actor in match.Players) Set(actor, "speed", 0f);
            var cells = match.Map.Layout.Cells();
            Vector2Int pair = default;
            bool found = false;
            foreach (var cell in cells)
                if (match.Map.Layout.Fits(cell, .25f) && match.Map.Layout.Fits(cell + Vector2Int.right, .25f))
                { pair = cell; found = true; break; }
            Require(found, "Test has a safe passing pair");
            match.Players[0].Place(pair);
            match.Players[1].Place(pair + Vector2Int.right);
            potato.ApplyOnlineRound(potato.Round, 20, 0, false);
            Set(potato, "cooldown", 0f);
            yield return new WaitForSeconds(.2f);
            Require(potato.Holder == match.Players[0], "New holder cannot pass instantly");
            float end = Time.time + 2;
            while (potato.Holder == match.Players[0] && Time.time < end) yield return null;
            Require(potato.Holder == match.Players[1], "Bot makes a valid deliberate pass; holder=" + potato.Holder?.name
                + " distance=" + Vector2.Distance(match.Players[0].Position, match.Players[1].Position));
            yield return new WaitForSeconds(.2f);
            Require(potato.Holder == match.Players[1], "Receiving bot cannot instantly pass back");
        }
        match.ReturnToSetup();
        Debug.Log("BOT ARENA ROLE PASSED: " + scene + " role " + role);
    }
    // A Race bot takes a whole turn by itself, locally or for an online host.
    private static IEnumerator CheckRace(bool online)
    {
        yield return SceneManager.LoadSceneAsync("Race_Gamemode");
        yield return null;
        var local = Object.FindFirstObjectByType<LocalMultiplayerSession>();
        local.SetPlayerCount(2);
        for (int i = 0; i < 2; i++) local.SetBotPlayer(i, true);
        if (online)
        {
            var transport = Object.FindFirstObjectByType<LanMultiplayerSession>();
            Require(transport.StartRelayedHost(2, "RACE-BOT-CHECK") && transport.StartHostedMatch(true), "Online Race starts with bot filling");
            for (int i = 0; i < 4 && !local.Participants[local.Mode.Turns.CurrentPlayerIndex].IsBotControlled; i++)
            {
                yield return null;
                var current = local.Participants[local.Mode.Turns.CurrentPlayerIndex];
                Require(current.HasRolled || current.RollDice(), "Host rolls before handing its turn to a bot");
                while (current.IsRollAnimating) yield return null;
                local.Mode.Turns.AdvanceTurn();
            }
            Require(local.Participants[local.Mode.Turns.CurrentPlayerIndex].IsBotControlled, "Online Race reaches a bot turn");
        }
        else Require(local.TryStartLocalMatch(2), local.Status);
        yield return new WaitForSeconds(.2f);
        foreach (var actor in local.Participants)
            if (actor.IsCurrentTurn) Require(!actor.HasRolled, "Race bots think before rolling");
        float end = Time.time + 20;
        int turn = local.Mode.Turns.CurrentPlayerIndex;
        while (local.Mode.Turns.CurrentPlayerIndex == turn && !LocalMultiplayerSession.MatchHasEnded && Time.time < end) yield return null;
        Require(local.Mode.Turns.CurrentPlayerIndex != turn || LocalMultiplayerSession.MatchHasEnded, "Race bot finishes its turn");
        Debug.Log("BOT RACE TURN PASSED: online=" + online);
    }
    // A Survival bot misses a task and its turn ends. Then the next bot finishes the task at a normal pace.
    private static IEnumerator CheckSurvival(bool online)
    {
        yield return SceneManager.LoadSceneAsync(online ? "OnlineSurvival" : "SurvivalMode");
        yield return null;
        var local = Object.FindFirstObjectByType<LocalMultiplayerSession>();
        Set(local, "spawnAIMonsterWhenUnassigned", false);
        local.SetPlayerCount(2);
        local.SetBotPlayer(0, true);
        local.SetBotPlayer(1, true);
        OnlineSurvivalMatch onlineMode = null;
        if (online)
        {
            var transport = Object.FindFirstObjectByType<LanMultiplayerSession>();
            Require(transport.StartRelayedHost(2, "BOT-CHECK"), "In-process online host starts");
            onlineMode = Object.FindFirstObjectByType<OnlineSurvivalMatch>();
            Require(onlineMode.StartHost(2), "Online Survival starts");
        }
        else Require(local.TryStartLocalMatch(2), local.Status);
        var map = Object.FindFirstObjectByType<SurvivalMap>();
        var tasks = Object.FindFirstObjectByType<SurvivalTaskController>();
        foreach (var actor in local.Participants) actor.GetComponent<SurvivalBotController>().enabled = false;
        var station = map.Objectives.Tasks[0];

        // A bot that misses its task fails or gives up like a person: the task stays open and its turn ends.
        int missedTurn = local.Mode.Turns.CurrentPlayerIndex;
        var misser = local.Participants[missedTurn];
        var missBot = misser.GetComponent<SurvivalBotController>();
        Require(misser.SetGridPosition(station.InteractionCells[0]), "Bot reaches a real puzzle station");
        missBot.Configure(new TurnBotSettings { turnThinkSeconds = .1f, puzzleReadSeconds = .4f, puzzleActionSeconds = .15f, codeDigitSeconds = .1f, taskSuccessChance = 0 });
        missBot.enabled = true;
        float end = Time.time + 3;
        while (tasks.Puzzle == null && Time.time < end) yield return null;
        Require(tasks.Puzzle != null && tasks.Actor == misser, "Bot opens a puzzle it will miss");
        // Bots solve tasks without the puzzle window, so the screen stays on the map.
        yield return null;
        var puzzleWindow = (GameObject)typeof(Escape4Now.UI.SurvivalPuzzleUI).GetField("panel", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(Object.FindFirstObjectByType<Escape4Now.UI.SurvivalPuzzleUI>());
        Require(!puzzleWindow.activeSelf, "A bot's task does not open the puzzle window");
        var missed = tasks.Puzzle;
        end = Time.time + 14;
        while (tasks.Puzzle == missed && Time.time < end) yield return null;
        Require(tasks.Puzzle != missed && !station.Completed && !missed.Solved, "A missed bot attempt leaves the task open");
        end = Time.time + 3;
        while (local.Mode.Turns.CurrentPlayerIndex == missedTurn && Time.time < end) yield return null;
        Require(local.Mode.Turns.CurrentPlayerIndex != missedTurn && !misser.IsInMenu(), "A missed bot attempt ends its turn");
        missBot.enabled = false;

        var player = local.Participants[local.Mode.Turns.CurrentPlayerIndex];
        var bot = player.GetComponent<SurvivalBotController>();
        Require(player.IsBotControlled, "Survivor bot remains authority-controlled");
        bool placed = false;
        foreach (var cell in station.InteractionCells)
            if (cell != misser.GridPosition && player.SetGridPosition(cell)) { placed = true; break; }
        if (!placed) placed = player.SetGridPosition(station.InteractionCells[0]);
        Require(placed, "Next bot reaches the puzzle station");
        bot.Configure(new TurnBotSettings { turnThinkSeconds = .1f, puzzleReadSeconds = .4f, puzzleActionSeconds = .15f, codeDigitSeconds = .1f, taskSuccessChance = 1 });
        bot.enabled = true;
        end = Time.time + 3;
        while (tasks.Puzzle == null && Time.time < end) yield return null;
        Require(tasks.Puzzle != null, "Bot opens a puzzle locally/on host");
        var attempt = tasks.Puzzle;
        yield return new WaitForSeconds(.15f);
        Require(!station.Completed && !attempt.Solved, "Bot cannot instantly complete a task");
        end = Time.time + 14;
        while (!station.Completed && tasks.Puzzle == attempt && Time.time < end) yield return null;
        Require(station.Completed, "Paced bot completes through normal local/host task rules");
        bot.enabled = false;
        if (online) Require(!string.IsNullOrEmpty(onlineMode.Capture()), "Host publishes bot task completion");
        Debug.Log("BOT SURVIVAL TASK PASSED (missed and completed): online=" + online);
    }
    // The AI monster only reacts to survivors it can see, and online guests get its attack warnings.
    private static IEnumerator CheckMonster()
    {
        yield return SceneManager.LoadSceneAsync("OnlineSurvival");
        yield return null;
        var local = Object.FindFirstObjectByType<LocalMultiplayerSession>();
        var transport = Object.FindFirstObjectByType<LanMultiplayerSession>();
        var online = Object.FindFirstObjectByType<OnlineSurvivalMatch>();
        Require(transport.StartRelayedHost(2, "MONSTER-CHECK") && online.StartHost(2), "Monster online host starts");
        var monster = Object.FindFirstObjectByType<MonsterCharacter>();
        Require(monster != null && monster.IsAIControlled, "Host owns the AI monster");
        monster.enabled = false;
        var map = Object.FindFirstObjectByType<SurvivalMap>();
        var survivor = local.Participants[0];
        var brain = new MonsterBotPerception();
        // These sight tests use limited sight (See Whole Map off). Whole-map hunting is checked below.
        var settings = new MonsterBotSettings { seeWholeMap = false, detectionTiles = 100, memoryTurns = 2 };
        Vector2Int visible = default;
        bool found = false;
        for (int x = 0; x < map.Width && !found; x++)
            for (int y = 0; y < map.Height && !found; y++)
            {
                var cell = new Vector2Int(x, y);
                if (!map.IsWalkable(cell) || !survivor.SetGridPosition(cell)) continue;
                brain.Observe(map, monster.GridPosition, new[] { survivor }, 1, settings);
                if (brain.VisibleTarget == survivor) { visible = cell; found = true; }
            }
        Require(found, "Monster detects a survivor with a clear sight line");
        var known = brain.LastKnownCell;
        brain.Observe(map, monster.GridPosition, Array.Empty<PlayerCharacter>(), 2, settings);
        Require(brain.VisibleTarget == null && brain.LastKnownCell == known, "Lost survivor leaves only a remembered tile");
        brain.Observe(map, monster.GridPosition, Array.Empty<PlayerCharacter>(), 4, settings);
        Require(!brain.LastKnownCell.HasValue, "Monster eventually forgets a lost survivor");
        // Find a real map obstacle between the monster and another walkable tile.
        bool hidden = false;
        for (int x = 0; x < map.Width && !hidden; x++)
            for (int y = 0; y < map.Height && !hidden; y++)
            {
                var cell = new Vector2Int(x, y);
                if (!map.IsWalkable(cell) || !survivor.SetGridPosition(cell)) continue;
                brain.Observe(map, monster.GridPosition, new[] { survivor }, 5, settings);
                hidden = brain.VisibleTarget == null;
            }
        Require(hidden, "Map obstacles block AI sight");
        // With See Whole Map on (the default), the monster finds that same hidden survivor, like a player would.
        var hunter = new MonsterBotSettings();
        Require(hunter.seeWholeMap, "The AI monster sees the whole map by default");
        brain.Observe(map, monster.GridPosition, new[] { survivor }, 6, hunter);
        Require(brain.VisibleTarget == survivor, "The AI monster hunts survivors anywhere on the map");
        // A Blackout limits everyone's sight, the monster's too.
        map.Events.ApplyNetworkDisplay("", 3);
        survivor.SetGridPosition(FarCell(map, monster.GridPosition, hunter.blackoutDetectionTiles));
        brain.Observe(map, monster.GridPosition, new[] { survivor }, 7, hunter);
        Require(brain.VisibleTarget == null, "A Blackout limits the AI monster's sight");
        map.Events.ApplyNetworkDisplay("", 0);
        // A monster hit throws the survivor away and keeps them safe for the rest of that monster turn.
        var hitCell = FarCell(map, monster.GridPosition, 0);
        foreach (var direction in new[] { Vector2Int.left, Vector2Int.down, new Vector2Int(2, 0), new Vector2Int(0, 2) })
            if (map.IsWalkable(monster.GridPosition + direction) && survivor.SetGridPosition(monster.GridPosition + direction)) { hitCell = survivor.GridPosition; break; }
        int healthBefore = survivor.Health;
        survivor.TakeMonsterHit(monster.GridPosition);
        Require(survivor.Health == healthBefore - 1 && survivor.IsSafeFromMonster, "A monster hit takes a heart and makes the survivor safe for a moment");
        Require(survivor.GridPosition != hitCell, "A monster hit throws the survivor away so they can escape");
        survivor.SetGridPosition(hitCell);
        survivor.TakeMonsterHit(monster.GridPosition);
        Require(survivor.Health == healthBefore - 1 && survivor.GridPosition != hitCell, "A safe survivor takes no damage but is still pushed out of the way");
        monster.ApplyOnlineAIWarning(1, Vector2Int.right);
        string snapshot = online.Capture();
        Require(snapshot.Contains("\"monsterWarning\":1"), "Monster warning is carried in host snapshots");
        monster.ApplyOnlineAIWarning(0, Vector2Int.zero);
        Require(online.Apply(2, snapshot) && monster.AIWarning == 1, "Guest apply path restores host warning");
        monster.ApplyOnlineAIWarning(0, Vector2Int.zero);
        for (int i = 0; i < 4 && local.Mode.Turns.CurrentTurnOwner != TurnOwner.Enemy; i++)
        {
            yield return null;
            var current = local.Participants[local.Mode.Turns.CurrentPlayerIndex];
            Require(current.HasRolled || current.RollDice(), "Survivor rolls before ending its turn");
            while (current.IsRollAnimating) yield return null;
            local.Mode.Turns.AdvanceTurn();
        }
        Require(local.Mode.Turns.CurrentTurnOwner == TurnOwner.Enemy, "Monster gets its normal turn");
        var start = monster.GridPosition;
        // Put a survivor far away. The AI monster should come for them, not wander off.
        var target = local.Participants[0];
        target.SetGridPosition(FarCell(map, start, 12));
        int before = ClosestSurvivor(monster, local);
        monster.enabled = true;
        float end = Time.time + 6;
        bool acted = false;
        while (Time.time < end && local.Mode.Turns.CurrentTurnOwner == TurnOwner.Enemy)
        {
            acted |= monster.IsMoving || monster.GridPosition != start || monster.AIWarning > 0;
            yield return null;
        }
        Require(acted, "AI monster still searches, moves or warns before an attack");
        Require(ClosestSurvivor(monster, local) < before || monster.AIWarning > 0, "The AI monster moves toward a survivor it can't see up close");
        Debug.Log("BOT MONSTER PERCEPTION AND SNAPSHOT PASSED");
    }

    // Change a private setting for the test only.
    // How many tiles the closest living survivor is from the monster.
    private static int ClosestSurvivor(MonsterCharacter monster, LocalMultiplayerSession local)
    {
        int best = int.MaxValue;
        foreach (var player in local.Participants)
            if (player != null && player.isActiveAndEnabled && player.Health > 0)
                best = Mathf.Min(best, Mathf.Abs(player.GridPosition.x - monster.GridPosition.x) + Mathf.Abs(player.GridPosition.y - monster.GridPosition.y));
        return best;
    }

    // A walkable tile further than this many tiles from the monster.
    private static Vector2Int FarCell(SurvivalMap map, Vector2Int monster, int tiles)
    {
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var cell = new Vector2Int(x, y);
                if (map.IsWalkable(cell) && Mathf.Abs(cell.x - monster.x) + Mathf.Abs(cell.y - monster.y) > tiles + 4) return cell;
            }
        throw new InvalidOperationException("FAIL: no far tile on the map");
    }

    private static void Set(object owner, string name, object value)
    {
        for (var type = owner.GetType(); type != null; type = type.BaseType)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) { field.SetValue(owner, value); return; }
        }
        throw new MissingFieldException(name);
    }
    // Stop the check with a clear message when something is wrong.
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException("FAIL: " + message);
    }
}
// An empty object that runs the check coroutines during Play Mode.
public sealed class BotFairnessCheckRunner : MonoBehaviour { }
