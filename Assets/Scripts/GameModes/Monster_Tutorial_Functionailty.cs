using Escape4Now.Bots;
using Escape4Now.GameModes;
using Escape4Now.Multiplayer;
using Escape4Now.Player;
using Escape4Now.TurnSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Survival tutorial as the Monster: 1) rolling and moving, 2) Charge, 3) Roar, 4) Stomp, 5) catching a computer
// survivor before it finishes its tasks and escapes. Loads the real Survival scene and plays on its map.
public class Monster_Tutorial_Functionailty : ModeTutorialBase
{
    [SerializeField] private string modeScene = "SurvivalMode";
    [SerializeField] private string survivorName = "Practice Survivor";
    [SerializeField, Min(1), Tooltip("Tasks the survivor must finish before it can escape in the last lesson.")]
    private int survivorTasks = 2;
    [SerializeField, Min(60f), Tooltip("The match clock is kept above this, so the tutorial never runs out of time.")]
    private float minimumClock = 300f;

    private LocalMultiplayerSession session;
    private SurvivalModeController survival;
    private TurnSystemController turns;
    private MonsterCharacter monster;
    private PlayerCharacter survivor;
    private SurvivalBotController survivorBot;
    private Vector2Int sectionStart;
    private bool moved;
    private string usedAbility;

    protected override string ModeScene => modeScene;
    protected override int SectionCount => 5;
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
        session.SetPlayerCount(2);
        session.SetPlayerName(1, survivorName);
        session.SetBotPlayer(0, false);
        session.SetBotPlayer(1, true);
        if (!session.IsMonsterPlayer(0)) session.SetMonsterPlayer(0);
        session.Skins?.FillMissing();
        if (!session.TryStartLocalMatch(2)) { Debug.LogError("[Tutorial] Could not start the match: " + session.Status); return; }
        turns = FindFirstObjectByType<TurnSystemController>();
        monster = survival.Monster;
        survivor = session.Participants.Count > 0 ? session.Participants[0] : null;
        survivorBot = survivor != null ? survivor.GetComponent<SurvivalBotController>() : null;
        // The survivor waits until the last lesson.
        if (survivorBot != null) survivorBot.enabled = false;
        survival.TutorialRequiredTasks = survivorTasks;
        if (monster != null) monster.AbilityUsed += OnAbilityUsed;
    }

    private void OnDestroy()
    {
        if (monster != null) monster.AbilityUsed -= OnAbilityUsed;
    }

    // Bots get a random name when the match starts, so read it from the survivor itself.
    private string SurvivorName => survivor != null ? survivor.name : survivorName;

    private void OnAbilityUsed(string ability) => usedAbility = ability;

    protected override void Update()
    {
        // Until the chase, the survivor's turns are skipped so the Monster can practise.
        // A finished lesson stops the Monster until the player continues to the next one.
        if (monster != null) monster.TutorialFrozen = Ready && SectionDone;
        if (Ready && Section < 5 && turns != null && turns.CurrentTurnOwner == TurnOwner.Player) turns.TutorialSkipTurn();
        base.Update();
    }

    protected override void EnterSection(int section)
    {
        if (monster == null) return;
        sectionStart = monster.GridPosition;
        moved = false;
        usedAbility = null;
        if (section >= 2 && section <= 4) monster.TutorialResetCooldowns();
        if (section == 5 && survivorBot != null) survivorBot.enabled = true;
    }

    protected override void UpdateSection(int section)
    {
        if (monster == null || LocalMultiplayerSession.GameplayPaused) return;
        switch (section)
        {
            case 1:
                if (monster.GridPosition != sectionStart) moved = true;
                // Done once the Monster has used all its moves (or its turn already ended).
                if (moved && !monster.IsMoving && (!monster.HasRolled || monster.MovesRemaining == 0)) CompleteSection();
                break;
            case 2: if (usedAbility == "Charge") CompleteSection(); break;
            case 3: if (usedAbility == "Roar") CompleteSection(); break;
            case 4: if (usedAbility == "Stomp") CompleteSection(); break;
            case 5:
                if (survivor != null && survival.OutcomeOf(survivor) != SurvivorOutcome.Active) CompleteSection();
                break;
        }
    }

    protected override bool ContinuePressed()
    {
        if (!base.ContinuePressed()) return false;
        // The survivor escaped: play the chase again.
        if (Section == 5 && survivor != null && survival.OutcomeOf(survivor) != SurvivorOutcome.Dead)
        {
            SceneManager.LoadScene(gameObject.scene.name);
            return false;
        }
        return true;
    }

    protected override void DrawCard(int section, bool done)
    {
        if (monster == null) return;
        string roll = Key(monster.RollDiceAction), move = Key("Monster/Move");
        string charge = Key(monster.ChargeAction), roar = Key(monster.RoarAction), stomp = Key(monster.StompAction);
        bool myTurn = turns != null && turns.CurrentTurnOwner == TurnOwner.Enemy;
        string wait = myTurn ? "" : " (Wait for your turn.)";
        switch (section)
        {
            case 1:
                ShowCard("Roll and move",
                    (monster.HasRolled
                        ? "You rolled " + monster.LastRoll + ". Use " + move + " to stomp around. Moves left: " + monster.MovesRemaining + "."
                        : "You are the Monster! Press " + roll + " to roll. The Monster can move up to " + monster.MaximumMoves + " spaces each turn.") + wait,
                    "Nice moves!", "The Monster rolls each turn and moves up to " + monster.MaximumMoves + " spaces. Running into a survivor hurts them.");
                Card.Highlight(monster.gameObject, Camera.main);
                break;
            case 2:
                ShowCard("Charge",
                    "Press " + charge + ", then a direction with " + move + ". The Monster rushes in a straight line and hurts any survivor in the way. Charge needs a few turns to recharge after you use it." + wait,
                    "Charge!", "Charge is great for catching a survivor who is lined up with you, even from far away.");
                Card.Highlight(monster.gameObject, Camera.main);
                break;
            case 3:
                ShowCard("Roar",
                    "Press " + roar + " to Roar. Survivors close to you are slowed down, so they can't run as far on their next turn." + wait,
                    "Roar!", "Roar before chasing someone, so they can't get away.");
                Card.Highlight(monster.gameObject, Camera.main);
                break;
            case 4:
                ShowCard("Stomp",
                    "Press " + stomp + " to Stomp. It hurts and pushes every survivor right around you." + wait,
                    "Stomp!", "Stomp when survivors are next to you. Each ability has its own cooldown, so mix them up.");
                Card.Highlight(monster.gameObject, Camera.main);
                break;
            case 5:
                var outcome = survivor != null ? survival.OutcomeOf(survivor) : SurvivorOutcome.Active;
                ShowCard("Catch the survivor!",
                    SurvivorName + " is trying to finish " + survival.RequiredTasks + " tasks and escape. Catch them first! Tasks done: "
                    + survival.CompletedPuzzles + " / " + survival.RequiredTasks + "." + wait,
                    outcome == SurvivorOutcome.Dead ? "Caught them!" : "They escaped!",
                    outcome == SurvivorOutcome.Dead
                        ? "That's the Monster: hunt the survivors down before they unlock the exits and get out."
                        : SurvivorName + " got away. Press " + ContinueLabel + " to try the chase again. Use Charge, Roar and Stomp to stop them.");
                if (!done && survivor != null) Card.Highlight(survivor.gameObject, Camera.main);
                break;
        }
    }
}
