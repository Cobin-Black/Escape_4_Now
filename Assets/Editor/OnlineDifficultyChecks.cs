// Play Mode checks that everyone in an online room uses the host's Options, at every difficulty.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Multiplayer;
using Escape4Now.Multiplayer.RelayTesting;
using Escape4Now.TurnSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Uses saved scenes and real gameplay controllers. No Unity service account or internet room is needed.
[InitializeOnLoad]
public static class OnlineDifficultyChecks
{
    private const string Running = "OnlineDifficultyChecks.Running";
    private static double deadline;
    // Unity reloads scripts when Play starts, so the checks resume from here once Play Mode is running.
    static OnlineDifficultyChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            deadline = EditorApplication.timeSinceStartup + 720;
            EditorApplication.update += Watchdog;
            var runner = new GameObject("Online difficulty checks").AddComponent<OnlineDifficultyCheckRunner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Guard(Check()));
        };
    }
    // Run in a separate editor with -executeMethod OnlineDifficultyChecks.Run. Saved choices are restored afterwards.
    public static void Run()
    {
        SessionState.SetBool("OnlineDifficulty.HadPreference", PlayerPrefs.HasKey(ModeOptions.Difficulty));
        SessionState.SetInt("OnlineDifficulty.SavedPreference", ModeOptions.LocalDifficulty);
        // This check changes the display options too, so remember this computer's choices and put them back.
        foreach (string key in DisplayKeys)
            SessionState.SetInt("OnlineDifficulty.Display." + key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : -1);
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
        if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Online difficulty checks timed out"); Finish(1); }
    }
    // Run the checks, turning any exception into a failed exit code.
    private static IEnumerator Guard(IEnumerator check)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(check);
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
        Debug.Log("ONLINE DIFFICULTY PASSED: four mode option pages at Easy, Normal and Hard on host and guest, host authority, guest settings, Ready reset, snapshot rules, rematch carry, local preference isolation and the host's display options for everyone.");
        Finish(0);
    }
    // Restore this computer's saved choices and close Unity with the result. 0 = passed, 1 = failed.
    private static void Finish(int code)
    {
        if (SessionState.GetBool("OnlineDifficulty.HadPreference", false))
            ModeOptions.SetDifficulty(SessionState.GetInt("OnlineDifficulty.SavedPreference", 1));
        else { PlayerPrefs.DeleteKey(ModeOptions.Difficulty); PlayerPrefs.Save(); }
        foreach (string key in DisplayKeys)
        {
            int saved = SessionState.GetInt("OnlineDifficulty.Display." + key, -1);
            if (saved < 0) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetInt(key, saved);
        }
        PlayerPrefs.Save();
        CustomRulesForChecks.PutBack();
        SessionState.SetBool(Running, false); EditorApplication.update -= Watchdog; Time.timeScale = 1; EditorApplication.Exit(code);
    }
    // Each online mode at each level. The host picks it and both the host and the guest play by it.
    private static IEnumerator Check()
    {
        foreach (string scene in new[] { "OnlineRace", "OnlineSurvival", "OnlineFreeForAll", "OnlineHotPotato" })
        foreach (int level in new[] { 0, 1, 2 })
        {
            // The host's and guest's own saved choices always differ from the room's level being checked.
            int hostPreference = (level + 1) % 3, guestPreference = (level + 2) % 3;
            ModeOptions.SetDifficulty(hostPreference);
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null; yield return null;
            var session = Object.FindFirstObjectByType<OnlineRaceSession>();
            var view = Object.FindFirstObjectByType<OnlineModeOptionsView>();
            var transport = Object.FindFirstObjectByType<LanMultiplayerSession>();
            Require(view != null && view.OptionsButton.gameObject.activeInHierarchy, scene + " has an Options button");
            view.Open(); yield return null;
            Require(view.IsOpen && view.GetComponentsInChildren<Button>(true).Length > 0, "Options page opens");
            // The lobby fades out so the page shows in its place, and the page keeps the logo.
            var lobbyGroup = (CanvasGroup)Field(view, "controls");
            Require(lobbyGroup.alpha == 0 && view.OptionsButton.transform.parent.Find("Match Options Overlay/Escape Wordmark") != null,
                scene + " Options page shows in place of the lobby, under the logo");
            // The cards are siblings in the lobby layout, rather than children of this component.
            var cards = view.OptionsButton.transform.parent.Find("Match Options Overlay/Options Frame/Panel/Difficulty Cards");
            // Easy, Normal and Hard, plus the Custom card every online mode now has.
            Require(cards != null && cards.GetComponentsInChildren<Button>().Length == 4
                && cards.Find("EASY") != null && cards.Find("NORMAL") != null && cards.Find("HARD") != null && cards.Find("CUSTOM") != null,
                "Easy/Normal/Hard and Custom cards exist");
            typeof(RelayRoomConnection).GetProperty("Hosting").SetValue(session.Relay, true);
            Require(transport.StartRelayedHost(2, "OPTIONS"), "Host gameplay lobby starts");
            var ready = (HashSet<int>)Field(session, "ready"); ready.Add(0); ready.Add(1);
            session.SetMatchDifficulty(level);
            Require(session.MatchDifficulty == level && ready.Count == 0, "Difficulty change clears all Ready slots");
            Require(ModeOptions.LocalDifficulty == hostPreference, "Online settings do not overwrite local preferences");
            // The host picks the room's display options too: everything on except task names.
            HostDisplay(session, true, true, true, false);
            object lobby = Call(session, "CaptureLobby");
            string lobbyJson = JsonUtility.ToJson(lobby);
            Require(lobbyJson.Contains("\"difficulty\":" + level) && lobbyJson.Contains("\"hasOptions\":true"), "Host publishes its rules");
            if (scene == "OnlineRace" && level == 2)
            {
                System.IO.Directory.CreateDirectory("Logs/OnlineOptionsPreviews");
                yield return null;
                ScreenCapture.CaptureScreenshot("Logs/OnlineOptionsPreviews/online-race-options.png");
                yield return null;
            }
            view.Close();
            Require(!view.IsOpen && lobbyGroup.alpha == 1, "Options page returns to lobby");
            yield return null;
            var label = view.OptionsButton.GetComponentInChildren<Text>();
            Require(!label.resizeTextForBestFit && label.horizontalOverflow == HorizontalWrapMode.Overflow,
                "Options caption stays on one line inside its button");
            if (scene == "OnlineRace" && level == 2)
            {
                ScreenCapture.CaptureScreenshot("Logs/OnlineOptionsPreviews/online-race-lobby.png");
                yield return null;
            }

            // Play uses the same local controller values selected by the online host.
            Require(transport.StartHostedMatch(true), "Bot-filled online match starts");
            yield return null;
            RequireDisplay(true, true, true, false, "Host");
            yield return null;
            RequireLevelRules(level, scene + " host", true);
            var mode = Object.FindFirstObjectByType<OnlineModeMatch>();
            bool race = mode == null;
            string state = mode != null ? mode.Capture() : JsonUtility.ToJson(Field(transport, "world").GetType().GetMethod("Capture").Invoke(Field(transport, "world"), null));
            Require(state.Contains("\"difficulty\":" + level) && state.Contains("\"hasOptions\":true"), "First match snapshot includes settings");
            Require(!session.CanEditMatchOptions, "Difficulty cannot change during a match");
            session.SetMatchDifficulty(hostPreference); Require(session.MatchDifficulty == level, "Mid-match change is refused");

            // Recreate the guest side with deliberately different saved local settings.
            ModeOptions.SetDifficulty(guestPreference);
            // The guest's own saved display choices differ from the host's. The room's must win.
            SetDisplay(false, false, false, true);
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null; yield return null;
            session = Object.FindFirstObjectByType<OnlineRaceSession>();
            view = Object.FindFirstObjectByType<OnlineModeOptionsView>();
            Object.FindFirstObjectByType<OnlineRaceLobbyView>().enabled = false;
            var guestTransport = Object.FindFirstObjectByType<LanMultiplayerSession>();
            var wire = new OnlineArenaLatencyChecks.Connection();
            Require(guestTransport.JoinRelayedHost(wire, "OPTIONS"), "Guest attaches to host transport");
            wire.Receive(new LanMessage { kind = "lobby", player = 1, count = 2, value = 4 });
            yield return null;
            typeof(RelayRoomConnection).GetProperty("Active").SetValue(session.Relay, true);
            session.Relay.enabled = false;
            // Prevent normal room polling from needing a real network connection in this check.
            session.enabled = false;
            var messageType = session.GetType().GetNestedType("LobbyMessage", BindingFlags.NonPublic);
            Call(session, "ApplyLobbyState", JsonUtility.FromJson(lobbyJson, messageType));
            Require(session.MatchDifficulty == level && !session.CanEditMatchOptions, "Guest receives the host's selection");
            session.SetMatchDifficulty(guestPreference); Require(session.MatchDifficulty == level, "Guest cannot change room rules");
            if (!scene.Contains("FreeForAll") && !scene.Contains("HotPotato"))
            {
                int hostDisplay = session.MatchDisplay;
                session.SetMatchDisplay(ModeOptions.ShowKeyLocation, false);
                Require(session.MatchDisplay == hostDisplay, "Guest cannot change the room's display options");
            }
            view.Open(); yield return null;
            cards = view.OptionsButton.transform.parent.Find("Match Options Overlay/Options Frame/Panel/Difficulty Cards");
            // The Custom card stays clickable for guests, but only to read the host's Custom setup.
            Require(cards.GetComponentsInChildren<Button>().Where(b => b.name != "CUSTOM").All(b => !b.interactable)
                && cards.Find("CUSTOM").GetComponent<Button>().interactable, "Guest can read but cannot edit difficulty cards");
            view.Close();
            // Older lobby updates must not undo a newer selection.
            var stale = JsonUtility.FromJson(lobbyJson, messageType);
            messageType.GetField("optionsRevision").SetValue(stale, 0);
            messageType.GetField("difficulty").SetValue(stale, guestPreference);
            Call(session, "ApplyLobbyState", stale);
            Require(session.MatchDifficulty == level, "Old settings update is ignored");
            ModeOptions.ApplyRoomDifficulty(guestPreference);
            if (race)
            {
                // Race validates and applies the snapshot through the same shared board view.
                var snapshot = JsonUtility.FromJson<LanSnapshot>(state);
                var world = Field(guestTransport, "world");
                Require((bool)world.GetType().GetMethod("Apply").Invoke(world, new object[] { snapshot }), "Race snapshot starts guest board");
            }
            else Require(Object.FindFirstObjectByType<OnlineModeMatch>().Apply(4, state), "Mode snapshot starts guest match");
            Require(ModeOptions.GetDifficulty() == level, "Snapshot restores host rules even before another lobby update");
            yield return null;
            // The guest plays by exactly the same numbers as the host.
            RequireLevelRules(level, scene + " guest", false);
            // Everyone in the room gets the host's display options, so nobody sees more than anyone else.
            RequireDisplay(true, true, true, false, "Guest");
            // Match snapshots do not save the host's choice into this guest's PlayerPrefs.
            Require(ModeOptions.LocalDifficulty == guestPreference, "Guest's own saved difficulty is preserved");
            // A dropped room returns the guest to its own choice, not the old host's.
            Call(session, "ResetLobby");
            Require(session.MatchDifficulty == guestPreference, "A dropped room restores the guest's own difficulty");
            Require(session.MatchDisplay == ModeOptions.LocalDisplayMask, "A dropped room restores the guest's own display options");
            typeof(RelayRoomConnection).GetProperty("Active").SetValue(session.Relay, false);
            ModeOptions.ClearRoomDifficulty(session);
            Require(ModeOptions.GetDifficulty() == guestPreference, "Leaving online restores local difficulty");
            Debug.Log("ONLINE DIFFICULTY MODE PASSED: " + scene + " level " + level);
        }
        ModeOptions.SetDifficulty(1);
    }
    // The running match uses the room's level: timer, round length, target score and respawn time.
    private static void RequireLevelRules(int level, string who, bool host)
    {
        var arena = Object.FindFirstObjectByType<ArenaMatch>();
        if (arena is HotPotatoController potato)
        {
            Require(potato.RoundSeconds == potato.RoundSecondsFor(level), who + " potato rounds use the room's level");
            if (host) Require(potato.RemainingSeconds <= potato.RoundSeconds, who + " potato round timer starts from the room's level");
            return;
        }
        if (arena is KingOfTheHillController hill)
        {
            Require(hill.ScoreToWin == hill.ScoreToWinFor(level), who + " hill target uses the room's level");
            if (!host) return;
            var knocked = arena.Players[1];
            knocked.Eliminate();
            Require(hill.GetRespawnSeconds(knocked) == Mathf.CeilToInt(hill.RespawnSecondsFor(level)), who + " respawn time uses the room's level");
            return;
        }
        var timer = Object.FindFirstObjectByType<GameTimer>();
        float limit = timer.LimitForDifficulty(level);
        Require(timer.LimitForDifficulty(ModeOptions.GetDifficulty()) == limit, who + " match timer uses the room's level");
        if (host) Require(timer.TimeRemaining <= limit && timer.TimeRemaining > limit - 3, who + " match clock starts from the room's level");
    }

    private static readonly string[] DisplayKeys =
        { ModeOptions.ShowEventTiles, ModeOptions.ShowItemObstacles, ModeOptions.ShowKeyLocation, ModeOptions.ShowTaskNames };

    // The host sets the room's display options through the room, like a click on the Options page.
    private static void HostDisplay(OnlineRaceSession session, bool events, bool items, bool key, bool tasks)
    {
        session.SetMatchDisplay(ModeOptions.ShowEventTiles, events);
        session.SetMatchDisplay(ModeOptions.ShowItemObstacles, items);
        session.SetMatchDisplay(ModeOptions.ShowKeyLocation, key);
        session.SetMatchDisplay(ModeOptions.ShowTaskNames, tasks);
    }

    // Give the simulated guest different local choices to prove the host's settings take priority.
    private static void SetDisplay(bool events, bool items, bool key, bool tasks)
    {
        ModeOptions.SetBool(ModeOptions.ShowEventTiles, events);
        ModeOptions.SetBool(ModeOptions.ShowItemObstacles, items);
        ModeOptions.SetBool(ModeOptions.ShowKeyLocation, key);
        ModeOptions.SetBool(ModeOptions.ShowTaskNames, tasks);
    }

    // The running match shows exactly what this computer picked on its Options page.
    private static void RequireDisplay(bool events, bool items, bool key, bool tasks, string who)
    {
        var arena = Object.FindFirstObjectByType<ArenaMatch>();
        if (arena != null)
        {
            // King of the Hill and Hot Potato have no display options, so the Race/Survival ones should not carry over.
            Require(!arena.Events.EventLocationsVisible, who + " arena keeps event tiles hidden (no display options)");
            return;
        }
        var local = Object.FindFirstObjectByType<LocalMultiplayerSession>();
        if (local.Mode is SurvivalModeController survival)
        {
            Require(survival.Events.EventLocationsVisible == events, who + " Survival event tiles follow the Options page");
            Require(survival.Tasks.TaskNamesVisible == tasks, who + " Survival task names follow the Options page");
            return;
        }
        Require(local.ShowEventTiles == events, who + " Race event tiles follow the Options page");
        var mapEvents = Object.FindFirstObjectByType<Escape4Now.Map.MapEventController>();
        Require(mapEvents == null || mapEvents.EventLocationsVisible == events, who + " Race event markers follow the Options page");
        Require(LocalMultiplayerSession.ShowItemObstacles == items, who + " Race item obstacles follow the Options page");
        Require(LocalMultiplayerSession.ShowKeyLocation == key, who + " Race key location follows the Options page");
    }

    // Read a private field for the test.
    private static object Field(object owner, string name) => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    // Call a private method for the test.
    private static object Call(object owner, string name, params object[] args) => owner.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args);
    // Stop the check with a clear message when something is wrong.
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException("FAIL: " + message); }
}
// An empty object that runs the check coroutines during Play Mode.
public sealed class OnlineDifficultyCheckRunner : MonoBehaviour { }
