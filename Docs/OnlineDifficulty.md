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

The online cards read these values from the gameplay controllers. They do not maintain a second set of rules.
Difficulty here adjusts time, score targets and respawn time; it does not add hidden bot speed or damage bonuses.

Lobby updates and match snapshots include the selected difficulty. Ready requests carry the settings revision,
so a delayed Ready request cannot approve an older choice. Same-room rematches keep the host's selection.
Leaving online play restores the computer's saved local preference.

Gameplay connection version is **27**. Host and guests must use matching updated builds.

## Display options

Each Options page (local and online) also has a **DISPLAY** box: Show Event Tiles in every mode,
Show Item Obstacles and Show Key Location in Race, and Show Task Names in Survival. These used to be
in the pause menu. They are saved on each computer and only change what that screen shows, so in an
online room every player, host or guest, picks their own. They apply when the match starts.

## Checks

Run `OnlineDifficultyChecks.Run` to check all four pages, host and guest permissions, Ready resets,
snapshot settings, local preference isolation, and each player's own display options.
Run `ModeOptionsChecks.Run` to check every difficulty and display option in the four local modes,
including that King of the Hill ends at the score shown on the page. `OnlineLobbyChecks.ModeScreens` also checks difficulty
preservation through the existing same-room rematch flow. These checks simulate connections; a teammate
test over Relay is still useful before release.
