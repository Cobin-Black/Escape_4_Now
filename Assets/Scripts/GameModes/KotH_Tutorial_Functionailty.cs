using System.Linq;
using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Items;
using Escape4Now.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;

// King of the Hill tutorial: 1) moving, 2) the Ruler, 3) the Spitball, 4) the Eraser,
// 5) holding the hill until 25 points. Loads the real King of the Hill scene and plays on its map.
// A practice dummy stands still as a target for the items.
public class KotH_Tutorial_Functionailty : ModeTutorialBase
{
    [SerializeField] private string modeScene = "FreeForAll";
    [SerializeField] private string playerName = "You";
    [SerializeField] private string dummyName = "Practice Dummy";
    [SerializeField, Min(1f)] private float moveDistance = 5f;
    [SerializeField, Min(1), Tooltip("Points needed to win the last lesson.")]
    private int scoreToWin = 25;
    [SerializeField, Min(1), Tooltip("Tiles between the player and each item placed for them.")]
    private int itemDistance = 2;

    private KingOfTheHillController match;
    private ArenaParticipant player, dummy;
    private Vector2 lastPosition;
    private float walked;
    private FreeForAllItem placed;
    private bool pickedUp;

    protected override string ModeScene => modeScene;
    protected override int SectionCount => 5;
    protected override Gamepad PlayerPad => ControllerHandling.GetGamepad(0);
    protected override bool ModeRunning => match == null || match.Playing || !string.IsNullOrEmpty(match.Result);
    protected override bool GamePaused => match != null && match.Paused;

    protected override void BeginTutorial()
    {
        match = FindFirstObjectByType<KingOfTheHillController>();
        if (match == null) { Debug.LogError("[Tutorial] No King of the Hill match in " + modeScene + "."); return; }
        // No random items and no hill until their lessons.
        match.TutorialSkipItems = true;
        match.TutorialHideHill = true;
        match.TutorialScoreToWin = scoreToWin;
        if (match.Items != null) match.Items.Paused = true;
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
        var bot = dummy.GetComponent<ArenaBotController>();
        if (bot != null) bot.enabled = false;
    }

    protected override void EnterSection(int section)
    {
        if (player == null) return;
        pickedUp = false;
        placed = null;
        switch (section)
        {
            case 1:
                lastPosition = player.Position;
                walked = 0f;
                break;
            case 2: Place(FreeForAllItemType.Ruler); break;
            case 3: Place(FreeForAllItemType.Spitball); break;
            case 4: Place(FreeForAllItemType.Eraser); break;
            case 5: match.TutorialHideHill = false; break;
        }
    }

    // Put one pickup a couple of tiles from the player, on open floor.
    private void Place(FreeForAllItemType type)
    {
        if (match.Items == null) return;
        // Drop anything left in the hands from the last lesson, so the new item can be picked up.
        var inventory = player.Character.Inventory;
        foreach (var old in inventory.Items.ToList())
        {
            inventory.RemoveItem(old);
            if (old != null) Destroy(old.gameObject);
        }
        Vector2Int here = Vector2Int.RoundToInt(player.Position);
        Vector2Int cell = here;
        for (int r = itemDistance; r <= itemDistance + 4 && cell == here; r++)
            foreach (var step in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down, new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1) })
            {
                Vector2Int candidate = here + step * r;
                if (match.Map.Layout.Fits(candidate, match.Map.Settings.playerRadius)) { cell = candidate; break; }
            }
        placed = match.Items.PlaceItem(match, type, cell);
    }

    private FreeForAllItem Held => player.Character.Inventory.Items.FirstOrDefault() as FreeForAllItem;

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
            case 3:
                // Done once the item was picked up and every charge has been used.
                if (Held != null) pickedUp = true;
                else if (pickedUp) CompleteSection();
                break;
            case 4:
                if (Held is EraserItem) pickedUp = true;
                if (pickedUp && player.HasEraserShield) CompleteSection();
                break;
            case 5:
                if (match.GetScore(player) >= scoreToWin || !match.Playing) CompleteSection();
                break;
        }
    }

    protected override void DrawCard(int section, bool done)
    {
        if (player == null) return;
        string move = Key("Player/Move"), use = Key("Player/Attack");
        var held = Held;
        string uses = held != null ? " Charges left: " + held.UsesRemaining + " / " + held.MaxUses + "." : "";
        switch (section)
        {
            case 1:
                ShowCard("Move around",
                    "King of the Hill plays in real time. Hold " + move + " to run in any direction. ("
                    + Mathf.Min(walked, moveDistance).ToString("0") + " / " + moveDistance.ToString("0") + ")",
                    "Nice moves!", "Items appear around the gym during a match. Next, try each one.");
                Card.Highlight(player.gameObject, Camera.main);
                break;
            case 2:
                ShowCard("The Ruler",
                    held == null ? "Walk over the Ruler to pick it up." : "Press " + use + " to swing the Ruler. It hits players right in front of you. Use every charge." + uses,
                    "Ruler done!", "The Ruler is a close-range swing that knocks players back and hurts them.");
                Card.Highlight(held == null && placed != null ? placed.gameObject : dummy.gameObject, Camera.main);
                break;
            case 3:
                ShowCard("The Spitball",
                    held == null ? "Walk over the Spitball to pick it up." : "Press " + use + " to shoot a Spitball the way you are facing. It flies until it hits someone or a wall. Use every charge." + uses,
                    "Spitball done!", "Spitballs hit players from far away. Aim by facing your target.");
                Card.Highlight(held == null && placed != null ? placed.gameObject : dummy.gameObject, Camera.main);
                break;
            case 4:
                var eraser = match.Items != null ? match.Items.FindPrefab<EraserItem>() : null;
                float seconds = eraser != null ? eraser.ShieldSeconds : 8f;
                ShowCard("The Eraser",
                    held == null ? "Walk over the Eraser to pick it up." : "Press " + use + " to use the Eraser.",
                    "Eraser shield up!", "Erasers orbit you and block the next " + Mathf.Max(1, player.EraserBlocksRemaining)
                    + " hits. The shield wears off after " + seconds.ToString("0.#") + " seconds, even if nothing hits it. Erasers are rarer than Rulers and Spitballs.");
                Card.Highlight(held == null && placed != null ? placed.gameObject : player.gameObject, Camera.main);
                break;
            case 5:
                int score = Mathf.Min(match.GetScore(player), scoreToWin);
                ShowCard("Hold the hill",
                    "Stand inside the circle to earn a point every second. The circle moves every " + match.HillSeconds.ToString("0") + " seconds, so follow it. Reach "
                    + scoreToWin + " points to win. Score: " + score + " / " + scoreToWin,
                    "You won!", "That's King of the Hill: hold the hill, use items to knock others out of it, and reach the target score first.");
                if (!done && match.ActiveHill != null) Card.Highlight(match.ActiveHill.gameObject, Camera.main);
                break;
        }
    }
}
