# Bot fairness settings

Local and online games use the same bot scripts. Online, only the host controls the bots.
Guests just see the host's movement, task progress and monster warnings.

## Where to edit settings

- Race and Survival: select the scene's `LocalMultiplayerSession`, then expand **Bot Thinking and Puzzle Timing**.
  Reading, searching, individual puzzle actions, and code entry all take time. Puzzle deadlines still apply.
  **Task Success Chance** (default 0.8) is how often a Survival bot finishes a task it starts. When it misses,
  it makes a mistake a player could make, like a wrong wire or battery pair, a wrong button or a wrong code.
  Number, switch and circuit tasks can't be failed by a move, so the bot gives up on those instead. Just like
  a player, its turn ends and the task stays open. Online, the host does the roll, so it's the same for everyone.
  The mistakes are in `SurvivalBotPuzzleMistakes` and the solving steps are in `SurvivalBotPuzzlePlan`.
  Bots don't open the puzzle window. They solve the task in the background and the screen stays on the map.
  **Helpful Event Detour Tiles** (default 2): when event tiles are shown, a bot will step onto a helpful event,
  but only if it can reach it this turn and the event is worth more than the extra walking. Extra Step and
  Adrenaline Rush are worth their moves, and **Lucky Roll Worth** and **Second Chance Worth** set the others
  (1 each). So winning stays the main goal and events are just a bonus. Bots skip effects they already have.
- King of the Hill and Hot Potato: select the mode controller and expand **Bot Decisions**.
  Adjust start delay, thinking intervals, holder reaction, pass attempts, target memory, and stuck recovery.
  Under **Fairness**: during Lights Out bots think slower and only notice nearby players. Players farther away
  are remembered where they were last seen. Bots wait a moment before swinging or firing, and sometimes go
  early and miss. They also take a moment to notice when the hill moves or a new item shows up.
  Bot speed, collision, event effects, item uses, and pass validation still come from the shared player systems.
- Monster: the AI monster uses Gabriel's hunting logic. It rolls, charges a survivor when a charge would bring it
  closer, roars and then stomps when someone is in range, and otherwise walks toward the closest survivor.
  I tested a version that scored targets by health and escape distance and waited at exits, but in 16 bot-only
  games each it caught 3 of 48 bots, while Gabriel's caught 24 of 48, so the monster keeps his.
  On top of that, select `MonsterCharacter` and expand **AI Attack Warning**: the monster flashes
  **Warning Color** for **Ability Warning Seconds** before each Charge, Roar or Stomp, so survivors and online
  guests can see it coming.
  Monster hits use the team's existing rules: running or charging into a survivor pushes them back up to two
  tiles, and Stomp now uses that same push so a cornered survivor gets thrown clear. A survivor who loses two
  hearts in one monster turn can't be hurt again until that turn ends.
  Survival bots run from the monster using every tile they can reach that turn, not just the next step. If no
  tile is farther away, they slip toward the nearest exit or task instead of standing still next to it.
  These settings do not change human monster controls or ability rules.

Race and Survival bots get the same reveals as players from the Options page: a shown key is searched first,
visibly empty lockers are skipped when items are shown, and harmful event tiles are avoided when event tiles are shown.
The AI monster's die runs from 1 to Maximum Moves (6, the same die survivors roll).

Arena navigation reuses one footprint-aware search per decision. Bots avoid visible hazard warnings,
choose reachable potato targets, and favor escape routes with room to leave. Event effects can still hit bots.
The monster flashes a color right before an AI attack. Online guests get the same warning and charge direction.

## Checks

Run Unity checks in a separate project copy so they cannot interrupt an open scene:

- `BotFairnessChecks.PuzzlePlans`: all nine puzzle types over 80 seeds, expired attempts, missed attempts,
  and navigation across 80 gym/auditorium layouts.
- `BotFairnessPlayChecks.Run`: local and simulated online-host arena bots, guest authority,
  pause, delayed potato passing, Race turns, Survival tasks (missed and completed), monster hunting, knockback and warning snapshots.
- `LocalMultiplayerChecks.Run -raceBots`: existing Race bot turn and pause checks.
- `ArenaChecks.Run`: existing human controls, collision, arena rules and bot input isolation.
- `OnlineLobbyChecks.ModeScreens`: existing online room, bot-fill, rematch and mode checks.
- `SurvivalRulesChecks.Run`: existing Survival rules and task checks.

Simulated host/guest checks do not prove real internet behavior. Before release, use matching builds on two computers
to check bot-filled matches, monster warnings, puzzle completion, reconnects and rematches over Relay.
