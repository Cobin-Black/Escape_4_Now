// Play Mode checks for the Race and Survival event tiles, their online copies and the online Survival event bursts.

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Escape4Now.Bots;
using Escape4Now.GameModes;
using Escape4Now.Map;
using Escape4Now.Multiplayer;
using Escape4Now.Multiplayer.RelayTesting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Checks the Race and Survival event tiles: each plate has the right color and icon, an online guest's copy
// looks exactly like the host's, the Options page can hide them, and the mouse shows the event's name.
// Pictures are saved to Logs/event-tiles-*.png for review.
// Run in a separate editor with -executeMethod EventTileChecks.Run.
[InitializeOnLoad]
public static class EventTileChecks
{
    private const string Running = "EventTileChecks.Running";
    private static double deadline;
    private static InputSettings.BackgroundBehavior previousBackground;
    private static InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;

    // Unity reloads scripts when Play starts, so the checks resume from here once Play Mode is running.
    static EventTileChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            deadline = EditorApplication.timeSinceStartup + 120;
            EditorApplication.update += Watchdog;
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var runner = new GameObject("Event tile checks").AddComponent<ModeOptionsCheckRunner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Guard(Check()));
        };
    }

    // Remember this computer's event tile choice, then open the menu and start Play Mode.
    public static void Run()
    {
        SessionState.SetInt("EventTileChecks.Saved", PlayerPrefs.HasKey(ModeOptions.ShowEventTiles) ? PlayerPrefs.GetInt(ModeOptions.ShowEventTiles) : -1);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        SessionState.SetBool(Running, true);
        NativeUiChecks.SetSize(1280, 720);
        EditorApplication.isPlaying = true;
    }

    // Fail instead of waiting forever if a check gets stuck.
    private static void Watchdog()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Event tile checks timed out"); Finish(1); }
    }

    // Run the checks, turning any exception into a failed exit code.
    private static IEnumerator Guard(IEnumerator work)
    {
        while (true)
        {
            object next;
            try { if (!work.MoveNext()) break; next = work.Current; }
            catch (Exception e) { Debug.LogException(e); Finish(1); yield break; }
            yield return next;
        }
        Debug.Log("EVENT TILE CHECKS PASSED: Race and Survival plates from the shared style, icons, online copies, show/hide option, hover names and online event bursts.");
        Finish(0);
    }

    // Restore the saved choice and input settings, then close Unity with the result. 0 = passed, 1 = failed.
    private static void Finish(int code)
    {
        int saved = SessionState.GetInt("EventTileChecks.Saved", -1);
        if (saved < 0) PlayerPrefs.DeleteKey(ModeOptions.ShowEventTiles); else PlayerPrefs.SetInt(ModeOptions.ShowEventTiles, saved);
        PlayerPrefs.Save();
        InputSystem.settings.backgroundBehavior = previousBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
        SessionState.SetBool(Running, false);
        EditorApplication.update -= Watchdog;
        EditorApplication.Exit(code);
    }

    // Start a Race and a Survival match with still bots, then check and photograph their event tiles.
    private static IEnumerator Check()
    {
        string tag = "now";
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length - 1; i++)
            if (arguments[i] == "-captureTag") tag = arguments[i + 1];
        foreach (string scene in new[] { "Race_Gamemode", "SurvivalMode" })
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            yield return null;
            ModeOptions.SetBool(ModeOptions.ShowEventTiles, true);
            var local = Object.FindFirstObjectByType<LocalMultiplayerSession>();
            local.SetPlayerCount(2);
            local.SetBotPlayer(0, true);
            local.SetBotPlayer(1, true);
            Require(local.TryStartLocalMatch(2), scene + " starts: " + local.Status);
            foreach (var player in local.Participants)
            {
                var race = player.GetComponent<BotController>();
                if (race != null) race.enabled = false;
                var survivor = player.GetComponent<SurvivalBotController>();
                if (survivor != null) survivor.enabled = false;
            }
            for (int i = 0; i < 10; i++) yield return null;

            var pads = new List<EventTilePad>();
            if (local.Mode is SurvivalModeController survival)
            {
                CheckSurvival(survival, pads);
                CheckOnlineBursts(survival, local);
            }
            else yield return CheckRace(pads);
            Require(pads.Count > 0, scene + " has event tiles");
            yield return CheckHover(pads[0], scene);
            yield return CheckEffectsHud(local, scene);
            Capture(pads, scene, tag);
            Debug.Log("EVENT TILES " + scene + ": " + pads.Count + " plates checked");
        }
    }

    // Each Race tile shows its own icon, and an online guest's copy is drawn exactly like the host's.
    private static IEnumerator CheckRace(List<EventTilePad> pads)
    {
        var events = Object.FindFirstObjectByType<MapEventController>();
        var map = Object.FindFirstObjectByType<IsometricMapTemplate>();
        foreach (var marker in Object.FindObjectsByType<EventTileMarker>(FindObjectsSortMode.None))
        {
            var pad = marker.GetComponent<EventTilePad>();
            Require(pad != null, marker.EventType + " draws the event plate");
            Require(pad.Category == MapEventController.Category(marker.EventType), marker.EventType + " plate uses its category color");
            Require(pad.Icon == marker.Icon, marker.EventType + " plate uses the icon picked on its prefab");
            Require(pad.Style == SharedStyle(), marker.EventType + " uses the shared Event Tile Style asset");
            Require(!string.IsNullOrEmpty(pad.HoverName), marker.EventType + " has a name to show");
            // The hover name label is also text, and shows whenever the real mouse pointer happens to be over
            // a tile, so only text outside that label counts as the old flat label.
            bool flatLabel = false;
            foreach (var text in marker.GetComponentsInChildren<TextMesh>(false))
                flatLabel |= text.GetComponentInParent<EventTileLabel>() == null;
            Require(!flatLabel, marker.EventType + " no longer draws the old flat label");
            pads.Add(pad);
        }

        // Build a guest copy the way LanWorldView does, on the same tile, and compare the drawings.
        EventTileMarker host = Object.FindFirstObjectByType<EventTileMarker>();
        Vector2Int cell = events.GetEventCell(host);
        EventTileMarker guest = Object.Instantiate(events.GetNetworkPrefab((int)host.EventType), map.GridToWorld(cell), Quaternion.identity, map.transform);
        guest.Configure(map.TileWidth, map.TileHeight);
        yield return null;
        yield return null;
        Mesh hostMesh = host.GetComponent<MeshFilter>().sharedMesh, guestMesh = guest.GetComponent<MeshFilter>().sharedMesh;
        Require(hostMesh != guestMesh && hostMesh.vertexCount == guestMesh.vertexCount, "Online copy draws the same plate");
        Vector3[] hv = hostMesh.vertices, gv = guestMesh.vertices;
        Color[] hc = hostMesh.colors, gc = guestMesh.colors;
        for (int i = 0; i < hv.Length; i++)
            Require((hv[i] - gv[i]).sqrMagnitude < 1e-8f && ((Vector4)(hc[i] - gc[i])).sqrMagnitude < 1e-6f, "Online copy matches the host's plate exactly");
        Require(guest.GetComponent<EventTilePad>().HoverName == host.GetComponent<EventTilePad>().HoverName, "Online copy shows the same name");
        Object.Destroy(guest.gameObject);
        yield return null;

        events.SetEventLocationsVisible(false);
        yield return null;
        foreach (var pad in pads) Require(!pad.GetComponent<MeshRenderer>().enabled, "Race event plates hide with the Options choice");
        events.SetEventLocationsVisible(true);
        yield return null;
        foreach (var pad in pads) Require(pad.GetComponent<MeshRenderer>().enabled, "Race event plates show with the Options choice");
    }

    // Survival tiles only show whether the event helps or hurts, using the same plate as Race.
    private static void CheckSurvival(SurvivalModeController mode, List<EventTilePad> pads)
    {
        var markers = (List<SurvivalWorldMarker>)typeof(SurvivalEventController)
            .GetField("markers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(mode.Events);
        Require(markers.Count == mode.Events.Tiles.Count, "Every Survival event tile has a marker");
        var map = (SurvivalMap)mode.GridMap;
        foreach (var pair in mode.Events.Tiles)
        {
            SurvivalWorldMarker marker = markers.Find(m => Vector2.Distance(m.transform.position, map.GridToWorld(pair.Key)) < .01f);
            Require(marker != null, "Survival event at " + pair.Key + " has a marker");
            var pad = marker.GetComponentInChildren<EventTilePad>();
            Require(pad != null, pair.Value.title + " draws the event plate");
            Require(pad.Style == SharedStyle(), pair.Value.title + " uses the shared Event Tile Style asset");
            Require(pad.Category == pair.Value.category && pad.Icon == pad.Style.IconFor(pair.Value.category),
                pair.Value.title + " plate shows only whether it helps or hurts");
            Require(pad.HoverName != pair.Value.title, pair.Value.title + " keeps its name secret");
            Require(marker.GetComponentsInChildren<SpriteRenderer>(false).Length == 0, pair.Value.title + " no longer draws the old sticker");
            pads.Add(pad);
        }
        mode.Events.SetEventLocationsVisible(false);
        foreach (var marker in markers)
            foreach (var renderer in marker.GetComponentsInChildren<Renderer>())
                Require(!renderer.enabled, "Survival event plates hide with the Options choice");
        mode.Events.SetEventLocationsVisible(true);
        foreach (var marker in markers)
            foreach (var renderer in marker.GetComponentsInChildren<Renderer>())
                Require(renderer.enabled, "Survival event plates show with the Options choice");
    }

    // Online guests play the same event bursts as the host: new ones once, old and invalid ones never.
    private static void CheckOnlineBursts(SurvivalModeController mode, LocalMultiplayerSession local)
    {
        var effects = mode.Events.WorldFeedback;
        var players = local.Participants;
        Require(effects != null, "Survival has event burst effects");

        // The host records each burst it shows, in order, with the affected player.
        var host = new OnlineSurvivalFeedback();
        host.Host(effects, players);
        effects.Emit(SurvivalEventType.Mud, players[1]);
        effects.Emit(SurvivalEventType.LuckyRoll, players[0]);
        var cues = new List<OnlineSurvivalFeedback.Cue>(host.Capture());
        host.Host(null, null);
        Require(cues.Count == 2 && cues[0].type == (int)SurvivalEventType.Mud && cues[0].player == 1 && cues[1].id > cues[0].id,
            "The host records its event bursts for guests");

        // The guest's first update is just a starting point. After that each new burst plays once.
        int played = 0;
        Action<SurvivalEventType, Escape4Now.Player.PlayerCharacter> count = (type, player) => played++;
        effects.Emitted += count;
        try
        {
            var guest = new OnlineSurvivalFeedback();
            guest.Join();
            guest.Apply(cues.ToArray(), mode.Events.ShowOnlineBurst, players);
            Require(played == 0, "A joining guest does not replay old event bursts");
            int next = cues[1].id + 1;
            cues.Add(new OnlineSurvivalFeedback.Cue { id = next, type = (int)SurvivalEventType.Trip, player = 0 });
            guest.Apply(cues.ToArray(), mode.Events.ShowOnlineBurst, players);
            guest.Apply(cues.ToArray(), mode.Events.ShowOnlineBurst, players);
            Require(played == 1, "A guest plays each new host burst exactly once");
            cues.Add(new OnlineSurvivalFeedback.Cue { id = next + 1, type = 999, player = 0 });
            cues.Add(new OnlineSurvivalFeedback.Cue { id = next + 2, type = (int)SurvivalEventType.Mud, player = 9 });
            guest.Apply(cues.ToArray(), mode.Events.ShowOnlineBurst, players);
            Require(played == 1, "A guest ignores invalid bursts");
        }
        finally { effects.Emitted -= count; }
    }

    // The HUD lists the current player's effects and how long they last, and guests get the same list.
    private static IEnumerator CheckEffectsHud(LocalMultiplayerSession local, string scene)
    {
        var hud = Object.FindFirstObjectByType<Escape4Now.UI.EventEffectsHudUI>();
        Require(hud != null, scene + " HUD has the event effects list");
        var player = local.Participants[local.Mode.Turns.CurrentPlayerIndex];
        player.EventState.GiveLuckyRoll();
        player.EventState.GiveSecondChance();
        player.EventState.GiveMovementBonus(2);
        yield return null;
        yield return null;
        string shown = string.Join("|", hud.Lines);
        Require(shown.Contains("Lucky Roll: next turn") && shown.Contains("Second Chance") && shown.Contains("+2 moves next turn"),
            scene + " HUD shows the player's effects and when they happen (" + shown + ")");

        // Other players' effects show too, with their name in front, and the Latest Result about them is hidden.
        int otherIndex = (local.Mode.Turns.CurrentPlayerIndex + 1) % local.Participants.Count;
        var other = local.Participants[otherIndex];
        other.EventState.GiveBadRoll();
        yield return null;
        yield return null;
        string otherName = local.GetPlayerName(otherIndex);
        shown = string.Join("|", hud.Lines);
        Require(shown.Contains(otherName + ": Bad Roll"), scene + " HUD shows other players' effects with their name (" + shown + ")");
        Require(hud.Covers(otherName + ": Bad Roll: keep the lower die next turn."), scene + " a Latest Result about another player's effect is not repeated");

        // Online guests unpack the same effects from the host's update.
        int packed = player.EventState.NetworkEffects;
        var copy = new Escape4Now.Player.PlayerEventState();
        typeof(Escape4Now.Player.PlayerEventState).GetMethod("ApplyNetworkEffects", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(copy, new object[] { packed });
        Require(copy.NetworkEffects == packed && copy.HasLuckyEffect && copy.HasSecondChance && copy.NextMovementChange == 2,
            scene + " online guests get the same effects");

        if (local.Mode is SurvivalModeController survival)
        {
            // Start rain directly, since this match's event plan may not include it.
            var rain = survival.Events.RuleFor(SurvivalEventType.RainStorm);
            Require(rain != null, "Survival has a Rain Storm rule");
            typeof(SurvivalEventController).GetMethod("AddTemporary", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(survival.Events, new object[] { rain, player.GridPosition });
            yield return null;
            yield return null;
            shown = string.Join("|", hud.Lines);
            Require(survival.Events.RainTurns == rain.durationTurns && shown.Contains("Rain: -" + rain.amount)
                && shown.Contains(rain.durationTurns + " turns left"), "Survival HUD shows the rain and its turns left (" + shown + ")");
        }
    }

    // Hovering a tile shows its name. Moving away or hiding the tiles removes it.
    private static IEnumerator CheckHover(EventTilePad pad, string scene)
    {
        Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        Camera camera = Camera.main;
        Vector3 screen = camera.WorldToScreenPoint(pad.transform.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(screen.x, screen.y) });
        yield return null;
        yield return null;
        Require(pad.Hovered && pad.Caption != null && pad.Caption.activeSelf, scene + " shows the event name under the mouse");
        Require(pad.Caption.GetComponentInChildren<TextMesh>().text == pad.HoverName, scene + " hover label shows the event name");
        pad.GetComponent<MeshRenderer>().enabled = false;
        yield return null;
        Require(!pad.Caption.activeSelf, scene + " hidden tiles never show a name");
        pad.GetComponent<MeshRenderer>().enabled = true;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(screen.x + 400, screen.y + 300) });
        yield return null;
        yield return null;
        Require(!pad.Hovered && !pad.Caption.activeSelf, scene + " name goes away when the mouse leaves");
    }

    // Saves the whole map and close-ups of three tiles, the first with its name showing.
    private static void Capture(List<EventTilePad> pads, string scene, string tag)
    {
        Camera camera = Camera.main;
        Save(camera, "Logs/event-tiles-" + tag + "-" + scene + "-full.png");
        Vector3 position = camera.transform.position;
        float size = camera.orthographicSize;
        for (int i = 0; i < Mathf.Min(3, pads.Count); i++)
        {
            Vector3 spot = pads[i].transform.position;
            camera.transform.position = new Vector3(spot.x, spot.y, position.z);
            camera.orthographicSize = 1.6f;
            if (i == 0)
                typeof(EventTilePad).GetMethod("ShowLabel", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(pads[i], new object[] { true });
            Save(camera, "Logs/event-tiles-" + tag + "-" + scene + "-close" + i + ".png");
        }
        camera.transform.position = position;
        camera.orthographicSize = size;
    }

    // Render the camera into a 1280x720 picture and save it as a PNG.
    private static void Save(Camera camera, string path)
    {
        var target = new RenderTexture(1280, 720, 24);
        RenderTexture previousTarget = camera.targetTexture, previousActive = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(target);
        }
    }

    // The one style asset both modes must use.
    private static EventTileStyle SharedStyle() => AssetDatabase.LoadAssetAtPath<EventTileStyle>("Assets/Settings/Event Tile Style.asset");

    // Stop the check with a clear message when something is wrong.
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAIL: " + message);
    }
}
