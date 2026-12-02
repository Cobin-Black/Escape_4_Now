# Events

This page describes Race/indoor events. Survival reuses the shared event state and effect helpers but has its own placement and outdoor pool; see [Survival Mode Rules](SurvivalMode.md).

Events activate during normal movement, including when passing through a tile.
Forced movement and teleports never activate another event.
Every event has a prefab in `Assets/Prefabs/Event Tiles/Resources/EventTiles`.
The Latest Result panel names the affected player and explains what happened.
It stays visible until the next result. Blackout also shows its remaining turns.
Event tiles are still visible; hidden events and setup counts are not added yet.

## How event tiles look

Race and Survival draw event tiles the same way, as a raised plate with a soft glow. The color says who
the event affects: green helps you, red hurts you, blue is a surprise and gold affects everyone.
In Race each event has its own icon:

| Icon | Events |
| --- | --- |
| Die | Lucky Roll (green), Bad Roll (red) |
| Up arrows / down arrows | Extra Step / Stumble |
| Heart | Second Chance |
| Snowflake | Freeze |
| Portal ring | Warp |
| Question mark | Random Event |
| Door | Wrong Room |
| Moon | Blackout |
| Swap arrows | Location Switch |
| Flame | Fire Drill |
| Star | Good Luck Day |

Survival keeps which event it is secret, so its plates show only `+` (good), `!` (bad) or `?` (surprise).
The HUD has an **EFFECTS** list. It shows every player's effects, the current player's first and everyone else's
with their name in front, and what each one does and when, like
"Lucky Roll: next turn, keep higher die", "Freeze: skip your next turn" or "Second Chance: blocks next bad event",
plus effects on everyone with the turns left (Blackout, and in Survival Rain, Mud, Sprinklers, Fallen Branch and
Car Alarm). Online guests see the same list. The HUD stacks the objective, the latest result and this list right under
each other, so it only grows when there's more to show (spacing is on **Match HUD UI**). The text is on **Event Effects HUD UI** in the `MatchInterface` prefab.

Moving the map pointer over a tile lifts it and shows a label above it: the event's name in Race, or
"Good event", "Bad event" or "Surprise event" in Survival. The pointer is the **Map Pointer / Point** action in
Gameplay Input Bindings, and menus in front of the map block it. The **Show Event Tiles** option hides the plates
and labels without removing the events.

### Where to edit the look

- **Assets/Settings/Event Tile Style.asset** (shared by Race and Survival): category colors and icon color,
  Survival icons and hover names, plate size and thickness, glow and pulse, and the hover label.
- **Each Race event prefab** in `Assets/Prefabs/Event Tiles/Resources/EventTiles`: **Icon**, **Style** and
  sorting order under **Look**. The prefab's label text is the name shown on hover.
- **Survival Event Settings** (`Assets/Settings/Survival/Event Settings.asset`): **Tile Style**.
- **Escape 4 Now > Events > Set Up Event Tile Look** (`EventTileAuthoring.Apply`) creates the style asset if it's
  missing and links it. Icons already picked on prefabs are kept.

Scripts: `EventTilePad` (one tile), `EventTileLabel` (hover name), `EventTilePointer` (map pointer),
`EventTileArt` (drawing), `EventTileMeshBuilder` (triangles), `EventTileStyle` (settings) and `EventTileIcon`.
Every computer in an online match builds the tiles from the same event data, so they look the same.
`EventTileChecks.Run` checks the plates, online copies, the option, the hover label and online Survival
event bursts, and saves pictures to `Logs/event-tiles-*.png`.

## Positive

- Lucky Roll: use the higher of two dice on the next turn.
- Extra Step: add up to two moves immediately.
- Second Chance: block one negative event, then remove the protection.

## Negative

- Freeze: skip the next turn. Multiple Freeze effects still skip only one turn.
- Bad Roll: use the lower of two dice on the next turn.
- Stumble: lose up to two remaining moves, never going below zero.

## Neutral

- Warp: teleport to a safe empty tile and keep unused moves.
- Random Event: receive one effect from the list below.
- Wrong Room: teleport to a safe tile in another main room.

Random Event has a 20% chance each for forward two spaces, backward two spaces,
Lucky Roll, or Bad Roll. Freeze and Warp each have a 10% chance.
Second Chance blocks backward movement, Bad Roll, or Freeze from this event.
Forced movement stops before walls or other players.

## Global

- Blackout: reduce everyone's visibility immediately. Lasts four full player
  turns with two players, three with three players, or two with four players.
  The starting partial turn does not count. Another Blackout cannot extend it.
- Location Switch: give everyone another player's old position.
  If shared positions make it impossible to move everyone, nobody moves.
- Fire Drill: move everyone to different clear hallway tiles.
- Good Luck Day: add one move to each player's next normal dice roll, once.

Global events ignore both Second Chance and protection from other players.
Teleports and switches keep inventories and remaining moves unchanged.
If there are not enough safe destinations, nobody is moved by Fire Drill.

## Placement and Saved Effects

Each type can appear once per map. Small events always appear when space allows.
Warp and Wrong Room have a 60% appearance chance. Freeze, Blackout,
Location Switch, and Fire Drill have a 35% chance. Not every match has every type.
Tiles avoid players, obstacles, exits, other events, and reserved special-room items.

Lucky Roll and Bad Roll replace each other: the newest effect wins.
Second Chance and Good Luck Day do not stack. Their bonuses wait until used.
The host handles effects during network play. All players need the same build.
Item-specific dice rules are unchanged.
