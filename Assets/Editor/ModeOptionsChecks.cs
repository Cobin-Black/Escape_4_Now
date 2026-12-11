// Play Mode checks that every local Options setting changes the match it promises, in all four modes.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Escape4Now.Arena;
using Escape4Now.Bots;
using Escape4Now.GameModes;
using Escape4Now.Map;
using Escape4Now.Multiplayer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Checks every Options page setting in the four local modes. Each setting is picked after the lobby
// opens, the same way a player clicks it, and the started match must use it.
// This computer's saved choices are put back when the check finishes.
[InitializeOnLoad]
public static class ModeOptionsChecks
{
    private const string Running = "ModeOptionsChecks.Running";
    private static readonly string[] SavedKeys =
    {
        ModeOptions.Difficulty, ModeOptions.ShowEventTiles, ModeOptions.ShowItemObstacles,
        ModeOptions.ShowKeyLocation, ModeOptions.ShowTaskNames
    };
    private static double deadline;

    // Unity reloads scripts when Play starts, so the checks resume from here once Play Mode is running.
    static ModeOptionsChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            deadline = EditorApplication.timeSinceStartup + 240;
            EditorApplication.update += Watchdog;
            var runner = new GameObject("Mode options checks").AddComponent<ModeOptionsCheckRunner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Guard(Check()));
        };
    }

    // Run with -executeMethod ModeOptionsChecks.Run. Your saved choices get put back after.
    public static void Run()
    {
        foreach (string key in SavedKeys)
            SessionState.SetInt("ModeOptionsChecks." + key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : -1);
        // Test the normal rules even if this computer has a Custom match turned on. Finish puts it back.
        CustomRulesForChecks.TurnOff();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        SessionState.SetBool(Running, true);
        NativeUiChecks.SetSize(1280, 720);
        EditorApplication.isPlaying = true;
    }

    // Fail instead of waiting forever if a check gets stuck.
    private static void Watchdog()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Mode options checks timed out"); Finish(1); }
    }

    // Catch failures inside nested checks too, so they produce a failing Unity exit code.
    private static IEnumerator Guard(IEnumerator check)
    {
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
            if (next is IEnumerator nested) stack.Push(nested); else yield return next;
        }
        Debug.Log("MODE OPTIONS PASSED: difficulty in Race, Survival, King of the Hill and Hot Potato at Easy, Normal and Hard, display options in Race and Survival, and bots using the same reveals.");
        Finish(0);
    }

    // Restore this computer's saved choices and close Unity with the result. 0 = passed, 1 = failed.
    private static void Finish(int code)
    {
        foreach (string key in SavedKeys)
        {
            int saved = SessionState.GetInt("ModeOptionsChecks." + key, -1);
            if (saved < 0) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetInt(key, saved);
        }
        PlayerPrefs.Save();
        CustomRulesForChecks.PutBack();
        SessionState.SetBool(Running, false);
        EditorApplication.update -= Watchdog;
        Time.timeScale = 1;
        EditorApplication.Exit(code);
    }

    // Every mode at Easy, Normal and Hard, with the display options flipped between runs.
    private static IEnumerator Check()
    {
        foreach (string scene in new[] { "Race_Gamemode", "SurvivalMode", "FreeForAll", "HotPotato" })
            for (int level = 0; level <= 2; level++)
            {
                Time.timeScale = 1;
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                yield return null;
                // Pick the options on the lobby, then start. Normal uses the opposite display choices.
                bool on = level != 1;
                ModeOptions.SetDifficulty(level);
                ModeOptions.SetBool(ModeOptions.ShowEventTiles, on);
                ModeOptions.SetBool(ModeOptions.ShowItemObstacles, !on);
                ModeOptions.SetBool(ModeOptions.ShowKeyLocation, on);
                ModeOptions.SetBool(ModeOptions.ShowTaskNames, !on);
                var arena = Object.FindFirstObjectByType<ArenaMatch>();
                if (arena != null) yield return CheckArena(arena, level, on, scene);
                else yield return CheckTurnMode(level, on, scene);
                Debug.Log("MODE OPTIONS " + scene + " level " + level + " passed");
            }
    }

    // Race and Survival: the match timer and the display options.
    private static IEnumerator CheckTurnMode(int level, bool on, string scene)
    {
        var local = Object.FindFirstObjectByType<LocalMultiplayerSession>();
        local.SetPlayerCount(2);
        local.SetBotPlayer(0, true);
        local.SetBotPlayer(1, true);
        Require(local.TryStartLocalMatch(2), scene + " starts: " + local.Status);
        // Keep bots still while checking settings, so their actions cannot change the test conditions.
        foreach (var player in local.Participants)
        {
            var race = player.GetComponent<BotController>();
            if (race != null) race.enabled = false;
            var survivor = player.GetComponent<SurvivalBotController>();
            if (survivor != null) survivor.enabled = false;
        }
        yield return null;
        yield return null;
        var timer = local.Timer;
        float expected = timer.LimitForDifficulty(level);
        Require(timer.LimitForDifficulty(0) > timer.LimitForDifficulty(1) && timer.LimitForDifficulty(1) > timer.LimitForDifficulty(2),
            scene + " Easy has the most time and Hard the least");
        Require(Mathf.Abs(timer.TimeRemaining - expected) < 2, scene + " timer uses the picked difficulty (" + timer.TimeRemaining + " vs " + expected + ")");
        if (local.Mode is SurvivalModeController survival)
        {
            Require(survival.Events.EventLocationsVisible == on, scene + " event tiles follow the Options page");
            Require(survival.Tasks.TaskNamesVisible == !on, scene + " task names follow the Options page");
        }
        else
        {
            Require(local.ShowEventTiles == on, scene + " event tiles follow the Options page");
            var events = Object.FindFirstObjectByType<MapEventController>();
            Require(events == null || events.EventLocationsVisible == on, scene + " event markers follow the Options page");
            Require(LocalMultiplayerSession.ShowItemObstacles == !on, scene + " item obstacles follow the Options page");
            Require(LocalMultiplayerSession.ShowKeyLocation == on, scene + " key location follows the Options page");
            // Bots get the same reveals people see. If the key is shown they go for it first.
            // If items are shown they skip lockers that are clearly empty.
            // Items, including the key, are placed a few frames after the match starts.
            var spawner = Object.FindFirstObjectByType<Escape4Now.Items.ItemSpawner>();
            float itemsDeadline = Time.realtimeSinceStartup + 5;
            while (spawner != null && !spawner.HasSpawnedItems && Time.realtimeSinceStartup < itemsDeadline) yield return null;
            var bot = local.Participants[0].GetComponent<BotController>();
            var pick = (Escape4Now.Obstacles.ObstacleStorage)typeof(BotController)
                .GetMethod("FindUnsearchedObject", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bot, null);
            if (on) Require(pick != null && pick.ContainsKey, scene + " bots go for the key when its location is shown");
            else Require(pick == null || pick.HasItem, scene + " bots skip visibly empty lockers when items are shown");
        }
    }

    // King of the Hill and Hot Potato: score, respawn and round time. They have no display options.
    private static IEnumerator CheckArena(ArenaMatch match, int level, bool on, string scene)
    {
        // The Options page takes the place of the lobby's three panels, like Race's, and gives them back
        // when it closes. START stays so the match can still be started from it.
        var options = Object.FindFirstObjectByType<ArenaOptionsOverlay>();
        var lobby = Object.FindFirstObjectByType<ArenaLobbyView>().transform.Find("Lobby Screen");
        var setOpen = typeof(ArenaOptionsOverlay).GetMethod("SetOpen", BindingFlags.Instance | BindingFlags.NonPublic);
        setOpen.Invoke(options, new object[] { true });
        Require(!lobby.Find("Players Panel Fill").gameObject.activeSelf && !lobby.Find("Mode Panel Fill").gameObject.activeSelf
            && lobby.Find("Escape Wordmark").gameObject.activeSelf && lobby.GetComponentsInChildren<UnityEngine.UI.Button>().Length > 0,
            scene + " Options page hides the lobby panels but keeps the logo and START");
        setOpen.Invoke(options, new object[] { false });
        Require(lobby.Find("Players Panel Fill").gameObject.activeSelf && lobby.Find("Mode Panel Fill").gameObject.activeSelf,
            scene + " closing Options brings the lobby panels back");
        Require(match.StartMatch(2, new[] { "A", "B" }, new[] { -1, -1 }, new[] { true, true }), scene + " starts: " + match.Error);
        foreach (var player in match.Players)
        {
            var bot = player.GetComponent<ArenaBotController>();
            if (bot != null) bot.enabled = false;
        }
        yield return null;
        // The Options page card shows the same numbers the match uses.
        var overlay = Object.FindFirstObjectByType<ArenaOptionsOverlay>();
        Require(overlay != null, scene + " has its Options page");
        string heading = overlay.CardHeading(level);
        string shown = match is HotPotatoController round ? round.RoundSecondsFor(level).ToString("0.#") + "s ROUNDS"
            : ((KingOfTheHillController)match).ScoreToWinFor(level) + " POINTS · " + ((KingOfTheHillController)match).RespawnSecondsFor(level).ToString("0.#") + "s RESPAWN";
        Require(heading == shown, scene + " Options card shows the values the match uses (" + heading + ")");
        // These modes have no display options: Race and Survival's event tile choice must not leak in.
        Require(!match.Events.EventLocationsVisible, scene + " keeps event tiles hidden (no display options)");
        if (match is HotPotatoController potato)
        {
            float rounds = potato.RoundSecondsFor(level);
            Require(potato.RoundSecondsFor(0) > potato.RoundSecondsFor(1) && potato.RoundSecondsFor(1) > potato.RoundSecondsFor(2),
                scene + " Easy rounds are longest and Hard rounds shortest");
            float end = Time.time + 3;
            while (potato.BetweenRounds && Time.time < end) yield return null;
            Require(potato.RemainingSeconds <= rounds && potato.RemainingSeconds > rounds - 3,
                scene + " round time uses the picked difficulty (" + potato.RemainingSeconds + " vs " + rounds + ")");
            yield break;
        }

        var hill = (KingOfTheHillController)match;
        int target = hill.ScoreToWinFor(level);
        Require(hill.ScoreToWin == target, scene + " target score uses the picked difficulty");
        Require(hill.ScoreToWinFor(0) < hill.ScoreToWinFor(1) && hill.ScoreToWinFor(1) < hill.ScoreToWinFor(2)
            && hill.RespawnSecondsFor(0) < hill.RespawnSecondsFor(1) && hill.RespawnSecondsFor(1) < hill.RespawnSecondsFor(2),
            scene + " Easy has the lowest target and quickest respawn, Hard the highest and slowest");
        // Knock out one player: their respawn wait follows the difficulty.
        var knocked = match.Players[1];
        knocked.Eliminate();
        Require(hill.GetRespawnSeconds(knocked) == Mathf.CeilToInt(hill.RespawnSecondsFor(level)), scene + " respawn time uses the picked difficulty");
        // One point short of the target, standing on the hill: the next point must win the match.
        var leader = match.Players[0];
        var scores = (Dictionary<ArenaParticipant, int>)typeof(KingOfTheHillController)
            .GetField("scores", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hill);
        scores[leader] = target - 1;
        float timeout = Time.time + 4;
        while (match.Playing && Time.time < timeout)
        {
            if (hill.HillCenter.HasValue) leader.Place(hill.HillCenter.Value);
            yield return null;
        }
        Require(!match.Playing && match.WinnerSlot == leader.Slot, scene + " ends at the shown target of " + target + " points");
    }

    // Stop the check with a clear message when something is wrong.
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException("FAIL: " + message);
    }
}

// Empty object that runs the check coroutines in Play Mode. Other checks use it too.
public sealed class ModeOptionsCheckRunner : MonoBehaviour { }
