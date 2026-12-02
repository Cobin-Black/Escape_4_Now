# Bot fairness settings

Local and online games use the same bot controllers. Only the online host makes bot decisions;
guests display the host's movement, task progress, and monster warnings.

## Where to edit settings

- Race and Survival: select the scene's `LocalMultiplayerSession`, then expand **Bot Thinking and Puzzle Timing**.
  Reading, searching, individual puzzle actions, and code entry all take time. Puzzle deadlines still apply.
  **Task Success Chance** (default 0.8) is how often a Survival bot completes a task it starts. On a miss it
  makes a wrong move a person could make: a wrong wire or battery pair or a wrong button partway through, or
  a wrong code. Number, switch and circuit tasks have no wrong move, so the bot gives up instead. As for a
  person, its turn ends and the task stays open. Online, only the host runs bots, so it rolls once for everyone.
  The wrong moves are in `SurvivalBotPuzzleMistakes`; the solving steps stay in `SurvivalBotPuzzlePlan`.
- King of the Hill and Hot Potato: select the mode controller and expand **Bot Decisions**.
  Adjust start delay, thinking intervals, holder reaction, pass attempts, target memory, and stuck recovery.
  Under **Fairness**: during Lights Out bots think slower and only notice nearby players (farther ones are
  remembered where last seen); they wait a short reaction time before swinging or firing and sometimes go
  early and miss; and they notice a moved hill or a new item after a short delay.
  Bot speed, collision, event effects, item uses, and pass validation still come from the shared player systems.
- Monster: select `MonsterCharacter` and expand **AI Detection and Reaction**.
  Adjust sight distance, Blackout sight distance, remembered turns, decision time, warning time, and warning color.
  A lost survivor leaves a last-seen location; the AI searches instead of following hidden live positions.
  These settings do not change human monster controls or ability rules.

Race and Survival bots get the same reveals as players from the Options page: a shown key is searched first,
visibly empty lockers are skipped when items are shown, and harmful event tiles are avoided when event tiles are shown.
The AI monster sticks to one survivor (switching only for one at least Target Switch Tiles closer), attacks any
survivor in reach, and searches unfinished task stations and exits when nobody is in sight. Its die runs from 1 to
Maximum Moves (6, the same die survivors roll).

Arena navigation reuses one footprint-aware search per decision. Bots avoid visible hazard warnings,
choose reachable potato targets, and favor escape routes with room to leave. Event effects can still hit bots.
The monster briefly changes color before an AI ability; online snapshots carry the same warning and charge direction.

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
