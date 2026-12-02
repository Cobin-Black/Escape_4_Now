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
- Monster: select `MonsterCharacter` and expand **AI Detection and Reaction**.
  **See Whole Map** is on by default. A player controlling the monster can see the whole map, so the AI can too,
  and it always goes after the closest survivor. During a Blackout it only sees as far as Blackout Detection Tiles.
  Turn See Whole Map off to use Detection Tiles and line of sight instead. Then, when it loses a survivor,
  it searches where they were last seen.
  When the monster hits a survivor (person or bot), the survivor is thrown away from it and is safe from it for
  the rest of that monster turn, so they can get away. Set **Hit Knockback Tiles** (default 1) and **Hit Safe Rounds** (default 0, extra rounds of safety)
  under **Monster Hits** in the Survival rules asset. The AI monster goes after survivors it can still hurt first.
  Under **Hunting** on the monster: it picks who to chase by distance, how close they are to escaping
  (**Escaping Priority**) and how many hearts they have left (**Health Priority**). With **Cut Off At Exits** on,
  once the exits open it goes to the exit its target is running for when it can get there first. **Cut Off At
  Tasks** does the same for tasks but is off by default, because survivors just picked another task.
  Survival bots run from the monster using every tile they can reach that turn, not just the next step. If no
  tile is farther away, they slip toward the nearest exit or task instead of standing still next to it.
  These settings do not change human monster controls or ability rules.

Race and Survival bots get the same reveals as players from the Options page: a shown key is searched first,
visibly empty lockers are skipped when items are shown, and harmful event tiles are avoided when event tiles are shown.
The AI monster sticks to one survivor (switching only for one at least Target Switch Tiles closer), attacks any
survivor in reach, and searches unfinished task stations and exits when nobody is in sight. Its die runs from 1 to
Maximum Moves (6, the same die survivors roll).

Arena navigation reuses one footprint-aware search per decision. Bots avoid visible hazard warnings,
choose reachable potato targets, and favor escape routes with room to leave. Event effects can still hit bots.
The monster flashes a color right before an AI attack. Online guests get the same warning and charge direction.

## Checks

Run Unity checks in a separate project copy so they cannot interrupt an open scene:

- `BotFairnessChecks.PuzzlePlans`: all nine puzzle types over 80 seeds, expired attempts, missed attempts,
  and navigation across 80 gym/auditorium layouts.
- `BotFairnessPlayChecks.Run`: local and simulated online-host arena bots, guest authority,
  pause, delayed potato passing, Race turns, Survival tasks (missed and completed), monster sight/memory and warning snapshots.
- `LocalMultiplayerChecks.Run -raceBots`: existing Race bot turn and pause checks.
- `ArenaChecks.Run`: existing human controls, collision, arena rules and bot input isolation.
- `OnlineLobbyChecks.ModeScreens`: existing online room, bot-fill, rematch and mode checks.
- `SurvivalRulesChecks.Run`: existing Survival rules and task checks.

Simulated host/guest checks do not prove real internet behavior. Before release, use matching builds on two computers
to check bot-filled matches, monster warnings, puzzle completion, reconnects and rematches over Relay.
