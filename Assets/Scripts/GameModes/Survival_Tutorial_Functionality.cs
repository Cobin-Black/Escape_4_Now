using Escape4Now.GameModes;
using Escape4Now.Map;
using Escape4Now.Multiplayer;
using Escape4Now.Player;
using Escape4Now.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Survival tutorial as a survivor: 1) rolling and moving, 2) solving a task right next to you (and where the HUD
// shows how many tasks unlock the exits), 3) reaching an exit while the Monster, placed on the far side of the map,
// chases you. Loads the real Survival scene and plays on its map with a computer Monster.
public class Survival_Tutorial_Functionality : ModeTutorialBase
{
    [SerializeField] private string modeScene = "SurvivalMode";
    [SerializeField, Min(1), Tooltip("Tiles between the player and the task in the task lesson.")]
    private int taskDistance = 2;
    [SerializeField, Min(60f), Tooltip("The match clock is kept above this, so the tutorial never runs out of time.")]
    private float minimumClock = 300f;

    // Restarting after the Monster catches you jumps straight back to the exit lesson.
    private static int retrySection;

    private LocalMultiplayerSession session;
    private SurvivalModeController survival;
    private PlayerCharacter player;
    private MonsterCharacter monster;
    private MatchHudUI hud;
    private bool hadRolled;

    protected override string ModeScene => modeScene;
    protected override int SectionCount => 3;
    // Any device can play a tutorial, so the lesson names the buttons of the one used last (keyboard, Xbox or PlayStation).
    protected override Gamepad PlayerPad => Escape4Now.UI.PlayerFocusHighlight.LastUsedPad;
    protected override bool ModeRunning => session == null || session.MatchStarted;
    protected override bool GamePaused => LocalMultiplayerSession.GameplayPaused;

    protected override void BeginTutorial()
    {
        session = FindFirstObjectByType<LocalMultiplayerSession>();
        survival = session != null ? session.Mode as SurvivalModeController : null;
        if (survival == null) { Debug.LogError("[Tutorial] No Survival session in " + modeScene + "."); return; }
        // Leaving goes to the main menu; the match clock and map events are off for the whole tutorial.
        session.ReturnSceneOverride = sceneAfterTutorial;
        if (session.Timer != null) session.Timer.Frozen = true;
        if (survival.Events != null) survival.Events.EventsDisabled = true;
        session.SetPlayerCount(1);
        session.SetBotPlayer(0, false);
        session.Skins?.FillMissing();
        if (!session.TryStartLocalMatch(1)) { Debug.LogError("[Tutorial] Could not start the match: " + session.Status); return; }
        player = session.Participants[0];
        monster = survival.Monster;
        // One task unlocks the exits, and the Monster waits until the exit lesson.
        survival.TutorialRequiredTasks = 1;
        if (monster != null) monster.TutorialHoldTurns = true;
        hud = FindFirstObjectByType<MatchHudUI>();
        int start = retrySection;
        retrySection = 0;
        if (start > 1) { SkipTo(start); }
    }

    // Jump to a later lesson after a retry (the base starts at section 1 and EnterSection handles the rest).
    private int skipTarget;
    private void SkipTo(int section) => skipTarget = section;

    protected override void EnterSection(int section)
    {
        if (player == null) return;
        if (skipTarget > section) { int target = skipTarget; skipTarget = 0; GoTo(target); return; }
        hadRolled = player.HasRolled;
        switch (section)
        {
            case 2: PlaceNearTask(); break;
            case 3:
                survival.TutorialExitsOpen = true;
                PlaceMonsterFarAway();
                if (monster != null) monster.TutorialHoldTurns = false;
                break;
        }
    }

    // Outline every unfinished task station on the map, so the player learns what a task looks like.
    private void HighlightTasks()
    {
        var stations = survival.Tasks != null ? survival.Tasks.StationMarkers : null;
        var tasks = survival.Objectives != null ? survival.Objectives.Tasks : null;
        int shown = 0;
        if (stations != null && tasks != null)
            for (int i = 0; i < stations.Count && i < tasks.Count; i++)
                if (stations[i] != null && !tasks[i].Completed) Card.HighlightAlso(shown++, stations[i].gameObject, Camera.main);
        Card.ClearExtras(shown);
    }

    // Move the player a couple of tiles from the task closest to the middle of the map.
    private void PlaceNearTask()
    {
        var objectives = survival.Objectives;
        var map = player.GridMap;
        if (objectives == null || map == null || objectives.Tasks.Count == 0) return;
        Vector2 middle = new Vector2(map.Width * .5f, map.Height * .5f);
        SurvivalTaskPlacement best = null;
        float bestDistance = float.MaxValue;
        foreach (var task in objectives.Tasks)
        {
            if (task.Completed) continue;
            float d = (task.Cell - middle).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = task; }
        }
        if (best == null) return;
        foreach (var stand in best.InteractionCells)
            for (int r = taskDistance; r >= 0; r--)
                foreach (var step in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    Vector2Int cell = stand + step * r;
                    if (objectives.IsWalkable(cell) && player.SetGridPosition(cell)) return;
                }
    }

    // Put the Monster on the open spot farthest from the player, so the chase starts across the map.
    private void PlaceMonsterFarAway()
    {
        var map = player.GridMap;
        if (monster == null || map == null) return;
        Vector2Int best = monster.GridPosition;
        int bestDistance = Distance(best, player.GridPosition);
        for (int y = 0; y < map.Height; y += 2)
            for (int x = 0; x < map.Width; x += 2)
            {
                var cell = new Vector2Int(x, y);
                int d = Distance(cell, player.GridPosition);
                if (d > bestDistance && monster.TutorialCanStandAt(cell)) { best = cell; bestDistance = d; }
            }
        monster.TutorialPlaceAt(best);
    }

    private static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    private bool frozen;

    protected override void Update()
    {
        // A finished lesson stops the player (no rolling, moving, items or tasks) until they continue.
        bool freeze = Ready && SectionDone && player != null;
        if (freeze) player.SetInMenu(true);
        else if (frozen && player != null) player.SetInMenu(false);
        frozen = freeze;
        base.Update();
    }

    protected override void UpdateSection(int section)
    {
        if (player == null || LocalMultiplayerSession.GameplayPaused) return;
        switch (section)
        {
            case 1:
                // A move is finished when the roll has been used up.
                if (hadRolled && !player.HasRolled && !player.IsMoving) CompleteSection();
                hadRolled = player.HasRolled;
                break;
            case 2:
                if (survival.CompletedPuzzles >= survival.RequiredTasks) CompleteSection();
                break;
            case 3:
                var outcome = survival.OutcomeOf(player);
                if (outcome != SurvivorOutcome.Active) CompleteSection();
                break;
        }
    }

    protected override bool ContinuePressed()
    {
        if (!base.ContinuePressed()) return false;
        // Caught by the Monster: try the exit lesson again instead of finishing.
        if (Section == 3 && survival.OutcomeOf(player) != SurvivorOutcome.Escaped)
        {
            retrySection = 3;
            SceneManager.LoadScene(gameObject.scene.name);
            return false;
        }
        return true;
    }

    protected override void DrawCard(int section, bool done)
    {
        if (player == null) return;
        string roll = Key("Player/Roll Dice"), move = Key("Player/Move"), interact = Key("Player/Interact");
        switch (section)
        {
            case 1:
                ShowCard("Roll and move",
                    player.HasRolled
                        ? "You rolled " + player.LastRoll + ". Use " + move + " to walk. Moves left: " + player.MovesRemaining + "."
                        : "Survival is turn-based. Press " + roll + " to roll the dice. The number you roll is how many spaces you can move.",
                    "Nice moves!", "Each turn you roll, then move up to that many spaces.");
                Card.Highlight(player.gameObject, Camera.main);
                break;
            case 2:
                ShowCard("Do a task",
                    "There's a task right next to you. " + (player.HasRolled ? "Walk up to it" : "Press " + roll + " to roll, walk up to it")
                    + ", then press " + interact + " to open it and solve the puzzle. Tasks are the stations outlined on the map.\nThe OBJECTIVE box shows how many tasks are needed to unlock the exits: "
                    + survival.CompletedPuzzles + " / " + survival.RequiredTasks + ".",
                    "Task complete!", "The OBJECTIVE box now shows the exits are open. In a real match more tasks are needed, and everyone's tasks count together.");
                // No outlines while the task puzzle is open, so they never cover it.
                if (survival.Tasks != null && survival.Tasks.Puzzle != null) Card.ClearHighlight();
                else
                {
                    if (hud != null) Card.Highlight(hud.ObjectiveRect);
                    if (!done) HighlightTasks(); else Card.ClearExtras();
                }
                break;
            case 3:
                var outcome = survival.OutcomeOf(player);
                ShowCard("Escape!",
                    "The exits are unlocked. Reach an exit before the Monster catches you! It has been waiting on the other side of the map and is coming for you now. Roll with " + roll + " and move with " + move + ".",
                    outcome == SurvivorOutcome.Escaped ? "You escaped!" : "Caught!",
                    outcome == SurvivorOutcome.Escaped
                        ? "That's Survival: finish tasks with your team to unlock the exits, then escape before time runs out or the Monster gets you."
                        : "The Monster caught you. Press " + ContinueLabel + " to try the escape again. Keep your distance and head straight for an exit.");
                if (!done && monster != null) Card.Highlight(monster.gameObject, Camera.main);
                break;
        }
    }
}
