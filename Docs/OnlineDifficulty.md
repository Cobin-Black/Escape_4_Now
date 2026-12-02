# Online difficulty options

Race, Survival, King of the Hill, and Hot Potato have an **OPTIONS** button in the online lobby.
The page follows the existing lobby style and shows Easy, Normal, and Hard cards.

Before hosting, choose a difficulty for the room. Once connected, only the host can change it.
Guests can open the same page to view the host's selection. A change clears everyone's Ready choice,
so players confirm the new rules before starting. Settings cannot change during a match.

The options use the existing local rules:

| Mode | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Race / Survival | 150% of the base timer | Inspector timer | 60% of the base timer |
| King of the Hill | 50 points, 5-second respawn | Inspector target and respawn | 150 points, 15-second respawn |
| Hot Potato | 35-second rounds | Inspector round time | 15-second rounds |

These are the defaults. Every value is editable in the Inspector, under **Difficulty (Options page)**:
**Game Timer** (Easy/Hard time multipliers) in the Race and Survival scenes, **King of the Hill Controller**
(Easy/Hard score to win and respawn seconds) and **Hot Potato Controller** (Easy/Hard round seconds).
The local and online Options cards read these values from the gameplay controllers, so the cards always show
what the match uses. They do not maintain a second set of rules. `ModeOptionsChecks.Run` (local) and
`OnlineDifficultyChecks.Run` (online host and guest) check every mode at Easy, Normal and Hard.
Difficulty here adjusts time, score targets and respawn time; it does not add hidden bot speed or damage bonuses.

Lobby updates and match snapshots include the selected difficulty. Ready requests carry the settings revision,
so a delayed Ready request cannot approve an older choice. Same-room rematches keep the host's selection.
Leaving online play restores the computer's saved local preference.

Gameplay connection version is **29**. Host and guests must use matching updated builds.

## Display options

The Race and Survival Options pages (local and online) also have a **DISPLAY** box: Show Event Tiles,
Show Item Obstacles and Show Key Location in Race, and Show Event Tiles and Show Task Names in Survival.
Task names are on unless a player turns them off. These used to be in the pause menu.
King of the Hill and Hot Potato have no display options.

Shown event tiles, items and the key are information, so they are treated like difficulty: in an online
room the host picks them for everyone (a change clears Ready), and guests can see but not change them.
A guest's own choices come back after leaving the room. Bots get the same information: with the key shown,
Race bots go for it; with items shown, they skip empty lockers; with event tiles shown, Race and Survival
bots route around harmful events. On one computer they are saved for that computer. They apply when the match starts.

## Checks

Run `OnlineDifficultyChecks.Run` to check all four pages, host and guest permissions, Ready resets,
snapshot settings, local preference isolation, and each player's own display options.
Run `ModeOptionsChecks.Run` to check every difficulty option in the four local modes and the display options in Race and Survival,
including that King of the Hill ends at the score shown on the page. `OnlineLobbyChecks.ModeScreens` also checks difficulty
preservation through the existing same-room rematch flow. These checks simulate connections; a teammate
test over Relay is still useful before release.
