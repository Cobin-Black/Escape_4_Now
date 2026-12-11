using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;

// Hot Potato tutorial: 1) moving, 2) dashing and its cooldown, 3) passing the potato while chasing a
// practice dummy until the timer runs out. Loads the real Hot Potato scene and plays on its map.
public class HP_Tutorial_Functionailty : ModeTutorialBase
{
    [SerializeField] private string modeScene = "HotPotato";
    [SerializeField] private string playerName = "You";
    [SerializeField] private string dummyName = "Practice Dummy";
    [SerializeField, Min(1f), Tooltip("How far the player walks to finish the movement lesson, in tiles.")]
    private float moveDistance = 5f;
    [SerializeField, Min(1), Tooltip("Dashes needed to finish the dash lesson.")]
    private int dashesNeeded = 2;
    [SerializeField, Min(5f), Tooltip("Potato timer for the passing lesson, in seconds.")]
    private float passingSeconds = 20f;

    private HotPotatoController match;
    private ArenaParticipant player, dummy;
    private ArenaBotController dummyBot;
    private Vector2 lastPosition;
    private float walked;
    private int dashesAtStart;
    private ArenaParticipant loser;

    protected override string ModeScene => modeScene;
    protected override int SectionCount => 3;
    protected override Gamepad PlayerPad => ControllerHandling.GetGamepad(0);
    protected override bool ModeRunning => match == null || match.Playing || !string.IsNullOrEmpty(match.Result);
    protected override bool GamePaused => match != null && match.Paused;

    protected override void BeginTutorial()
    {
        match = FindFirstObjectByType<HotPotatoController>();
        if (match == null) { Debug.LogError("[Tutorial] No Hot Potato match in " + modeScene + "."); return; }
        // Leaving through the pause menu or the results goes to the main menu, and no gym events happen.
        match.ReturnSceneOverride = sceneAfterTutorial;
        if (match.Events != null) match.Events.Disabled = true;
        if (!match.StartMatch(2, new[] { playerName, dummyName }, new[] { 0, 1 }, new[] { false, true }))
        {
            Debug.LogError("[Tutorial] Could not start the match: " + match.Error);
            return;
        }
        match.Events?.Stop();
        player = match.Players[0];
        dummy = match.Players[1];
        // The dummy stands still until the passing lesson.
        dummyBot = dummy.GetComponent<ArenaBotController>();
        if (dummyBot != null) dummyBot.enabled = false;
        match.TutorialFreezeClock = true;
        match.TutorialNoPass = true;
        match.TutorialNoElimination = true;
        match.TutorialTimeUp += OnTimeUp;
        match.TutorialSetHolder(dummy, passingSeconds);
    }

    private void OnDestroy()
    {
        if (match != null) match.TutorialTimeUp -= OnTimeUp;
    }

    protected override void EnterSection(int section)
    {
        if (player == null) return;
        switch (section)
        {
            case 1:
                lastPosition = player.Position;
                walked = 0f;
                break;
            case 2:
                dashesAtStart = player.DashCount;
                break;
            case 3:
                loser = null;
                match.TutorialSetHolder(player, passingSeconds);
                match.TutorialFreezeClock = false;
                match.TutorialNoPass = false;
                if (dummyBot != null) dummyBot.enabled = true;
                break;
        }
    }

    protected override void UpdateSection(int section)
    {
        if (player == null || match.Paused) return;
        switch (section)
        {
            case 1:
                walked += Vector2.Distance(player.Position, lastPosition);
                lastPosition = player.Position;
                if (walked >= moveDistance) CompleteSection();
                break;
            case 2:
                if (player.DashCount - dashesAtStart >= dashesNeeded && !player.IsDashing) CompleteSection();
                break;
            case 3:
                if (loser != null) CompleteSection();
                break;
        }
    }

    private void OnTimeUp(ArenaParticipant holder)
    {
        loser = holder;
        if (dummyBot != null) dummyBot.enabled = false;
    }

    protected override void DrawCard(int section, bool done)
    {
        if (player == null) return;
        string move = Key("Player/Move"), dash = Key("Player/Dash"), pass = Key("Player/Potato Pass");
        switch (section)
        {
            case 1:
                ShowCard("Move around",
                    "Hot Potato plays in real time. Hold " + move + " to run in any direction. Walk around the gym. ("
                    + Mathf.Min(walked, moveDistance).ToString("0") + " / " + moveDistance.ToString("0") + ")",
                    "Nice moves!", "You can run in any direction, not just up, down, left and right.");
                Card.Highlight(player.gameObject, Camera.main);
                break;
            case 2:
                float cooldown = match.DashCooldown;
                string state = player.DashCooldownRemaining > 0f ? "Dash ready in " + player.DashCooldownRemaining.ToString("0.0") + "s" : "Dash ready!";
                ShowCard("Dash",
                    "Press " + dash + " to dash a short distance in the exact direction you are moving. After a dash you have to wait "
                    + cooldown.ToString("0.#") + " seconds before you can dash again.\n" + state + "   Dashes: "
                    + Mathf.Min(player.DashCount - dashesAtStart, dashesNeeded) + " / " + dashesNeeded,
                    "Dash learned!", "Use dashes to escape whoever has the potato, or to catch someone when you have it. Remember the "
                    + cooldown.ToString("0.#") + " second cooldown.");
                Card.Highlight(player.gameObject, Camera.main);
                break;
            case 3:
                bool holding = match.Holder == player;
                string clock = Mathf.CeilToInt(match.RemainingSeconds) + "s";
                string result = loser == player
                    ? "Boom! You were holding the potato when time ran out. In a real match you would be out."
                    : "Boom! " + dummyName + " was holding the potato when time ran out. In a real match they would be out, and you would survive the round.";
                ShowCard(holding ? "Pass the potato!" : dummyName + " has the potato!",
                    (holding
                        ? "Chase " + dummyName + " and press " + pass + " when you are close to pass the potato to them."
                        : "Run! Keep away from " + dummyName + " so they cannot pass it back.")
                    + " Whoever holds it when the timer hits zero loses. Time left: " + clock,
                    "Time's up!", result + " Last player standing wins the match.");
                if (!done) Card.Highlight((holding ? dummy : player).gameObject, Camera.main);
                break;
        }
    }
}
