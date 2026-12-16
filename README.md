<h1 align="center">Escape 4 Now</h1>

<p align="center">
  <b>Roll, run and get out before the bell.</b><br>
  A party game for 1 to 4 players, made in Unity as our senior project.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.3.25f1-111111?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.3.25f1">
  <img src="https://img.shields.io/badge/Language-C%23-3EE6C1?style=flat-square" alt="C#">
  <img src="https://img.shields.io/badge/Platform-Windows-1E3A6E?style=flat-square" alt="Windows">
  <img src="https://img.shields.io/badge/Players-1%20to%204-E5484D?style=flat-square" alt="1 to 4 players">
  <img src="https://img.shields.io/badge/Online-Unity%20Relay-111111?style=flat-square" alt="Online with Unity Relay">
</p>

<p align="center">
  <a href="Docs/Videos/trailer.mp4"><img src="Docs/Images/trailer.gif" width="100%" alt="Escape 4 Now gameplay trailer"></a><br>
  <sub>Click the trailer to watch it with the game's music and sound effects.</sub>
</p>

<p align="center">
  <a href="https://github.com/Cobin-Black/Escape_4_Now/releases/latest"><img src="https://img.shields.io/badge/Download-Windows%20.zip-3EE6C1?style=for-the-badge&labelColor=111111" alt="Download for Windows"></a>
</p>

<p align="center">
  <a href="#highlights">Highlights</a> ·
  <a href="#overview">Overview</a> ·
  <a href="#technologies">Technologies</a> ·
  <a href="#installation">Installation</a> ·
  <a href="#setup">Setup</a> ·
  <a href="#usage">Usage</a> ·
  <a href="#how-it-works">How it works</a> ·
  <a href="#project-documentation">Documentation</a> ·
  <a href="#authors">Authors</a> ·
  <a href="#credits">Credits</a>
</p>

---

## Highlights

- **Four game modes in one game.** Two turn-based board modes (Race and Survival) and two fast arena modes (King of the Hill and Hot Potato).
- **Play together your way.** Share one computer with keyboards and controllers, or play online in a private room with a join code.
- **Bots fill the empty seats.** Computer players follow the same movement, item and passing rules as everyone else.
- **A new map every match.** The school and the outdoor campus are generated fresh each time, with items, events and obstacles in new places.
- **Accounts and leaderboards.** Wins, losses, fastest times and match history are saved to your account, and each mode has its own leaderboard.
- **Pick how hard it is.** Easy, Normal and Hard presets, or Custom rules for timers, events, items and puzzles.
- **Tutorials for every mode**, including a separate one for playing as the Monster.
- **Music and sound** for every mode, with separate Music and Sound effects volume controls.

## Overview

Escape 4 Now is a multiplayer party game set in a school. Every mode shares the same characters, controls and look, but each one plays differently.

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="Docs/Images/screens/race-gameplay.jpg" alt="Race gameplay"><br>
      <b>Race</b> · <i>turn-based, dice rolls</i><br>
      Find the key hidden in a locker and carry it through the exit before anyone else.
    </td>
    <td width="50%" valign="top">
      <img src="Docs/Images/screens/survival-gameplay.jpg" alt="Survival gameplay"><br>
      <b>Survival</b> · <i>turn-based, dice rolls</i><br>
      Survivors solve puzzles to unlock the exits and escape before time runs out. One player (or the computer) is the Monster trying to catch them.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="Docs/Images/screens/king-of-the-hill-gameplay.jpg" alt="King of the Hill gameplay"><br>
      <b>King of the Hill</b> · <i>real-time arena (gym)</i><br>
      Stand on the moving hill to earn points. First to the target wins, or the leader when a Custom timer runs out.
    </td>
    <td width="50%" valign="top">
      <img src="Docs/Images/screens/hot-potato-gameplay.jpg" alt="Hot Potato gameplay"><br>
      <b>Hot Potato</b> · <i>real-time arena (auditorium)</i><br>
      Pass the potato before it explodes. The holder is knocked out each round and the last player standing wins.
    </td>
  </tr>
</table>

**Race** takes place in a generated school. Players roll dice to move, search lockers and other furniture for items, and race to find the key. Items such as Double Dice, Custom Dice and Key Stealer can help you or slow someone else down. Event tiles add risks and rewards like extra steps, bad rolls, teleports and position swaps. If two players end up on the same tile, they can battle for the key with a dice roll.

**Survival** moves outside to a generated campus. Survivors work together on tasks (connecting wires, rotating circuit pieces, entering codes, sorting supplies and arranging numbers), each with a time limit. Finishing the tasks unlocks the exits. The Monster has three abilities, Charge, Roar and Stomp, and campus events like mud, sprinklers, rain, fallen branches and car alarms change how everyone moves.

**King of the Hill** and **Hot Potato** are quicker, real-time matches. In King of the Hill you fight over a hill that keeps moving, using rulers, spitballs and erasers, and knocked-out players come back after a short wait. In Hot Potato one player holds a timed potato and has to tag someone else before it goes off. A short dash helps you get away or catch up. Both arenas have their own events that block routes, change movement, turn off the lights or swap players around.

**Online play** uses Unity Relay. The host picks the mode, room size and rules, everyone picks a skin and presses Ready, and the group can play again in the same room without making a new code. The online versions use the same rules as the same-computer versions.

## Technologies

| | |
| --- | --- |
| **Engine** | Unity 6.3 (6000.3.25f1) |
| **Language** | C# |
| **Input** | Unity Input System 1.20 (keyboard, mouse and controllers) |
| **UI** | Unity UI (uGUI) 2.0 |
| **Online play** | Netcode for GameObjects 2.13 and Unity Relay (Multiplayer Services 2.4) |
| **Accounts** | Unity Authentication (username and password) |
| **Saved data** | Unity Cloud Save 3.4 and Unity Leaderboards 2.3 |
| **Version control** | Git and GitHub |

## Installation

To play the game on Windows:

1. Download **Escape_4_Now_WindowsVersion.zip** from the [latest release](https://github.com/Cobin-Black/Escape_4_Now/releases/latest).
2. Extract **all** of the files. Keep them together in one folder, since the game needs its data folder next to the .exe.
3. Open **Escape_4_Now.exe**.

> [!NOTE]
> You can play same-computer matches as a guest. Online rooms, saved stats and leaderboards need an internet connection and an account.

## Setup

To open and run the project in Unity:

1. Install [Unity Hub](https://unity.com/download) and Unity **6000.3.25f1** with Windows Build Support.
2. Clone the repository:
   ```
   git clone https://github.com/Cobin-Black/Escape_4_Now.git
   ```
3. In Unity Hub, choose **Add > Add project from disk** and select the cloned folder. The first import takes a few minutes.
4. Open `Assets/Scenes/StartScreen.unity` and press **Play**.
5. To make your own build, open **File > Build Profiles**, choose **Windows**, and select **Build**. The scenes are already listed in the right order, with the Start Screen first.

> [!IMPORTANT]
> Accounts, leaderboards and online rooms use the team's Unity Cloud project (**Edit > Project Settings > Services**). To use them in the editor, sign in to Unity Hub with an account in that organization. Everything else works offline.

## Usage

### Starting a match

1. On the start screen, press **Space** (or **A** on a controller).
2. Log in, create an account, or select **Play as Guest**.
3. Choose **Game Mode**, pick a mode, and select **Start**. You can also open its **Tutorial** from the same screen.
4. Choose how many players, switch any seat between **Player** and **Bot**, and pick skins with the arrows on each card.
5. Open **Options** to choose Easy, Normal, Hard or Custom, then start the match.

### Playing online

1. Log in, then choose **Online Mode** and a game mode.
2. Select **Host Room** to make a room and share its code, or enter a friend's code and select **Join Room**.
3. Everyone picks a skin and selects **Ready**. The host starts the match once everyone is ready.

> [!TIP]
> If a network blocks the connection, **Connection Settings** lets you switch between DTLS and WebSocket (WSS).

### Controls

**Race and Survival**

| Action | Keyboard | Controller |
| --- | --- | --- |
| Move | WASD or arrow keys | Left stick |
| Roll the dice | Space | A / Cross |
| Search, interact, key battle | Enter | X / Square |
| Use an item | E | Y / Triangle |
| Pause | Esc | Start |

**Playing as the Monster:** move and roll the same way, then use **Q** for Charge, **E** for Roar and **R** for Stomp (X, Y and B on a controller).

**King of the Hill and Hot Potato**

| Action | Player 1 keyboard | Controller |
| --- | --- | --- |
| Move | WASD | Left stick |
| Attack (King of the Hill) or pass the potato | Enter | X / Square |
| Dash (Hot Potato) | Space | A / Cross |

When more than one person shares the keyboard, Player 2 uses the arrow keys with Right Ctrl, Player 3 uses I J K L with O, and Player 4 uses the number pad (8, 4, 5, 6) with Numpad 0. In Hot Potato their dash keys are /, U and Numpad +.

**Menus:** arrow keys or WASD to move, Enter or Space to select and Backspace to go back. On a controller, use the left stick or d-pad, A to select and B to go back.

## How it works

### Start screen

<img src="Docs/Images/screens/start-screen.jpg" width="640" alt="Start screen">

Press Space, click, or press A on a controller to roll in.

### Login

<img src="Docs/Images/screens/log-in.jpg" width="640" alt="Log in screen">

Enter your username and password and select **Log In**. A wrong password shows an error and keeps you signed out. **Play as Guest** skips the login. Guests can play every mode on the same computer, but their results are not saved and online rooms need an account.

### Register

<img src="Docs/Images/screens/create-account.jpg" width="640" alt="Create account screen">

Choose **Create Account** and pick a username of 3 to 12 letters, numbers or `. - @ _`. Passwords need 8 to 30 characters with an uppercase letter, a lowercase letter, a number and a symbol. Passwords can't be recovered, so keep track of yours. Accounts are handled by Unity Authentication, and your stats are stored with Cloud Save.

### Main menu

<img src="Docs/Images/screens/main-menu.jpg" width="640" alt="Main menu">

Everything starts from the main menu: Game Mode, Online Mode, Settings, Leaderboard, Account and Quit. Each mode has an info page that explains the goal before you start.

<table>
  <tr>
    <td><img src="Docs/Images/screens/race-info.jpg" alt="Race info"></td>
    <td><img src="Docs/Images/screens/survival-info.jpg" alt="Survival info"></td>
  </tr>
  <tr>
    <td align="center">Race</td>
    <td align="center">Survival</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/king-of-the-hill-info.jpg" alt="King of the Hill info"></td>
    <td><img src="Docs/Images/screens/hot-potato-info.jpg" alt="Hot Potato info"></td>
  </tr>
  <tr>
    <td align="center">King of the Hill</td>
    <td align="center">Hot Potato</td>
  </tr>
</table>

### Settings, leaderboard and account

<table>
  <tr>
    <td><img src="Docs/Images/screens/settings.jpg" alt="Settings"></td>
    <td><img src="Docs/Images/screens/leaderboard.jpg" alt="Leaderboard"></td>
  </tr>
  <tr>
    <td align="center">Settings</td>
    <td align="center">Leaderboard</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/account.jpg" alt="Account"></td>
    <td><img src="Docs/Images/screens/quit.jpg" alt="Quit"></td>
  </tr>
  <tr>
    <td align="center">Account</td>
    <td align="center">Quit</td>
  </tr>
</table>

- **Settings** has separate Music and Sound effects volumes and a Fullscreen or Windowed switch. The same volume controls are also in every pause menu.
- **Leaderboard** ranks players for Race, King of the Hill and Hot Potato, and for Survival as the Monster or as a survivor. Same-computer and online results are kept apart.
- **Account** shows your match history and lets you log out.
- **Quit** asks once more before closing the game.

### Race

<table>
  <tr>
    <td><img src="Docs/Images/screens/race-setup.jpg" alt="Race setup"></td>
    <td><img src="Docs/Images/screens/race-options.jpg" alt="Race options"></td>
  </tr>
  <tr>
    <td align="center">Choosing players and skins</td>
    <td align="center">Difficulty options</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/race-custom.jpg" alt="Custom Race"></td>
    <td><img src="Docs/Images/screens/race-gameplay.jpg" alt="Race gameplay"></td>
  </tr>
  <tr>
    <td align="center">Custom rules</td>
    <td align="center">In a match</td>
  </tr>
</table>

On your turn, roll and move up to the number shown. Search lockers, desks and shelves for items, use them when they help, and get the key to the exit. Display options can show event tiles, which objects hold items, and where the key is. Custom Race lets you set the timer and choose which events and items appear.

### Survival

<table>
  <tr>
    <td><img src="Docs/Images/screens/survival-setup.jpg" alt="Survival setup"></td>
    <td><img src="Docs/Images/screens/survival-options.jpg" alt="Survival options"></td>
  </tr>
  <tr>
    <td align="center">Choosing survivors and the Monster</td>
    <td align="center">Difficulty options</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/survival-custom.jpg" alt="Custom Survival"></td>
    <td><img src="Docs/Images/screens/survival-gameplay.jpg" alt="Survival gameplay"></td>
  </tr>
  <tr>
    <td align="center">Custom rules</td>
    <td align="center">In a match</td>
  </tr>
</table>

One player can choose to be the Monster. If nobody does, the computer plays it. Survivors take turns moving to task stations and solving puzzles before the task timer runs out. Each finished task counts toward unlocking the exits, and the effects list shows which events are active and who they affect. A car alarm can pull the computer-controlled Monster away, and a survivor who loses two hearts in one Monster turn is safe for the rest of that turn.

### King of the Hill

<table>
  <tr>
    <td><img src="Docs/Images/screens/king-of-the-hill-setup.jpg" alt="King of the Hill setup"></td>
    <td><img src="Docs/Images/screens/king-of-the-hill-options.jpg" alt="King of the Hill options"></td>
  </tr>
  <tr>
    <td align="center">Choosing players</td>
    <td align="center">Difficulty options</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/king-of-the-hill-custom.jpg" alt="Custom King of the Hill"></td>
    <td><img src="Docs/Images/screens/king-of-the-hill-gameplay.jpg" alt="King of the Hill gameplay"></td>
  </tr>
  <tr>
    <td align="center">Custom rules</td>
    <td align="center">In a match</td>
  </tr>
</table>

You earn a point for every second you stand on the hill, and the hill moves to a new spot every so often. Rulers swing at close range, spitballs fly across the gym and erasers block hits. In Custom you can play to a points target or against a clock, with overtime if the top scores are tied. The results show every player's place and points.

### Hot Potato

<table>
  <tr>
    <td><img src="Docs/Images/screens/hot-potato-setup.jpg" alt="Hot Potato setup"></td>
    <td><img src="Docs/Images/screens/hot-potato-options.jpg" alt="Hot Potato options"></td>
  </tr>
  <tr>
    <td align="center">Choosing players</td>
    <td align="center">Difficulty options</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/hot-potato-custom.jpg" alt="Custom Hot Potato"></td>
    <td><img src="Docs/Images/screens/hot-potato-gameplay.jpg" alt="Hot Potato gameplay"></td>
  </tr>
  <tr>
    <td align="center">Custom rules</td>
    <td align="center">In a match</td>
  </tr>
</table>

Get close to another player and pass the potato before the timer hits zero. Whoever holds it when it explodes is out, and a new round starts with the players left. The dash has a short cooldown. Final places follow the order players were knocked out.

### Online rooms

<table>
  <tr>
    <td><img src="Docs/Images/screens/online-race.jpg" alt="Online Race room"></td>
    <td><img src="Docs/Images/screens/online-survival.jpg" alt="Online Survival room"></td>
  </tr>
  <tr>
    <td align="center">Race</td>
    <td align="center">Survival</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/screens/online-king-of-the-hill.jpg" alt="Online King of the Hill room"></td>
    <td><img src="Docs/Images/screens/online-hot-potato.jpg" alt="Online Hot Potato room"></td>
  </tr>
  <tr>
    <td align="center">King of the Hill</td>
    <td align="center">Hot Potato</td>
  </tr>
</table>

<img src="Docs/Images/screens/online-connection-settings.jpg" width="640" alt="Connection settings">

The host's difficulty, Custom rules and display choices apply to everyone. Changing them clears everyone's Ready so nobody starts with rules they didn't see. If a connection fails, the game explains why and you can try again or join a different room. Bots can fill empty seats online too.

### Sound and music

Each mode has its own music, and Survival switches to a creepier track during the Monster's turn. Sound effects cover dice, searching, items, tasks, events, hits, passes, explosions and results. There's also a secret hidden on the main menu.

## Project documentation

### User stories

Each story lists who worked on it, by GitHub username.

<details>
<summary><b>Sprint 1: Core gameplay foundation</b></summary>

**US01: Explore the school**  
As a player, I want to move around the school and interact with objects so that I can find useful items and reach the objective.  
*Contributions:* sames007 built the first map, character movement, and turn system. Cobin-Black added obstacles, interactions with objects, and better movement controls.

**US02: Move according to a dice roll**  
As a player, I want my dice roll to decide how many spaces I can move so that I know how far I can go on each turn.  
*Contributions:* LamarP581 built the first dice-rolling script and result display, and connected rolling to changing turns. sames007 built the turn system and made each roll limit how far the character could move. Cobin-Black added Input System controls and improved how Double Dice rolls are shown.

**US03: Collect and use items**  
As a player, I want to collect and use items so that I can help myself or interfere with opponents.  
*Contributions:* GabeMejia04 built the item system and key-related items. Cobin-Black made storage objects searchable and added item controls. Atahmez built the inventory bar used to access collected items. More items were added later.

**US04: Encounter event tiles**  
As a player, I want event tiles to change my movement, position, or abilities when I cross them so that my route can bring risks or rewards.  
*Contributions:* sames007 made events affect movement and turns. Cobin-Black added settings for where events appear. Later, sames007 added tile colors, icons, names that appear when pointing at a tile, and an effects list to help players understand each event and plan their next move.

**US05: Resolve damage during gameplay**  
As a player in a mode that uses health, I want hits and hazards to reduce my health so that I need to avoid damage to stay in the match.  
*Contributions:* Cobin-Black added the first player health value. GabeMejia04 made monster hits and arena attacks cause damage, removed defeated survivors from the match, and added knockback and protection after losing two hearts in one monster turn. sames007 added the health display and online updates, made Stomp use the same knockback, and made online guests see each survivor's hit protection.


</details>

<details>
<summary><b>Sprint 2: Race Mode and tutorial</b></summary>

**US06: Learn through guided practice**  
As a new player, I want to practice each mode's controls and objectives in guided lessons so that I understand how to play before joining a match.  
*Contributions:* Cobin-Black wrote the first tutorial gameplay code for movement, obstacles, and events. Atahmez built the on-screen guide, the steps between lessons, the item instructions, and the ending, and improved the tutorial scenes. After Sprint 5, Cobin-Black added hands-on tutorials for Survival, the monster role, King of the Hill, and Hot Potato. sames007 fixed an extra audio listener when these tutorials load their game scenes.

**US07: Play with friends on one computer**  
As a player, I want several people to control separate characters on one computer so that we can play together without separate devices.  
*Contributions:* sames007 made same-device multiplayer work and added the player setup. Cobin-Black added keyboard and controller controls and assigned controllers to the right players. Atahmez built the player-selection screen and later improved the arena player cards. LamarP581 improved the setup layout and added match options for same-device play.

**US08: Play on different generated layouts**  
As a returning player, I want paths, obstacles, items, and events to appear in different places each match so that I need to try different routes and strategies.  
*Contributions:* sames007 built the map generator and the rules for placing map features. Cobin-Black added obstacle generation and settings for where obstacles can appear.

**US09: Win Race Mode**  
As a Race player, I want to find the key and carry it through the exit before my opponents so that I can win the match.  
*Contributions:* sames007 built the map and movement, connected multiplayer, and added the match-results display. GabeMejia04 built the key items and first game timer. Cobin-Black added interactions with objects and player controls. LamarP581 added the timer display.


</details>

<details>
<summary><b>Sprint 3: Survival, bots and player interaction</b></summary>

**US10: Play Race with missing players**  
As a Race player, I want bots to fill empty player spots and follow the same movement and item rules so that I can play alone or with fewer friends in a fair match.  
*Contributions:* GabeMejia04 built the Race bots. sames007 added them to same-device and online setup. Later, sames007 made bots wait before acting and searching. Bots use the same item, key, and event information shown to players, and can take a short detour to a helpful shown event when it is worth the extra movement.

**US11: Control the monster**  
As a Survival player, I want to control the monster's movement and attacks so that I can chase survivors and try to stop their escape.  
*Contributions:* GabeMejia04 built the player-controlled monster and its interactions with survivors. Cobin-Black connected its controls to the Unity Input System and gamepads. Later, GabeMejia04 made walls block Roar and Stomp. Cobin-Black added the monster sprites and ability effects.

**US12: Escape in Survival Mode**  
As a survivor, I want to finish the required tasks, unlock an exit, and escape without being caught so that I can win Survival Mode.  
*Contributions:* sames007 built the campus, objectives, tasks, events, and match-ending rules. GabeMejia04 built the monster behavior and survivor bots. Cobin-Black added player controls, skins, and choosing who controls the monster. Later, sames007 helped survivor bots notice the monster, use their available moves to escape, and keep moving when the direct route is blocked.

**US13: Choose a character's appearance**  
As a player, I want to select an available character skin before starting so that I can recognize my character during the match.  
*Contributions:* Cobin-Black added character skins and the first skin-selection controls. Atahmez built the arcade player-selection screen, prevented duplicate skin choices in arena lobbies, and made matching online player cards. LamarP581 improved the same-device selection layout. sames007 made skin choices carry into gameplay and update for other players online. sames007 later matched the local and online player cards to the Race layout and centered the skin previews.

**US14: Complete interactive Survival tasks**  
As a survivor, I want to solve puzzles before the task timer runs out so that I can help unlock the exits while trying to stay away from the monster.  
*Contributions:* sames007 built the puzzle rules, controls, timers, feedback, and how completed tasks count toward escaping. The first tasks were added in Sprint 3 and expanded in Sprint 4. Later, sames007 made bots take time to solve puzzles and sometimes make a mistake or give up. Failed attempts end the bot's turn without completing the task. Bot puzzles run in the background so the map stays visible.

**US15: Manage the current match**  
As a player, I want to pause, resume, or leave a match so that I can take a break or stop playing without closing the game.  
*Contributions:* sames007 added pausing, resuming, returning to the menu, and later support for online matches. Atahmez and LamarP581 built the menus used by this flow. Cobin-Black later made the pause menu work with the keyboard and mouse during a controller player's turn. After Sprint 5, sames007 added Music and Sound effects controls to pause menus and a second press to confirm leaving a match.


</details>

<details>
<summary><b>Sprint 4: Accounts, Survival improvements and Hot Potato</b></summary>

**US16: Face a computer-controlled monster**  
As a survivor, I want the AI monster to chase the closest survivor and use its abilities when someone is within range so that Survival stays challenging without a human-controlled monster.  
*Contributions:* GabeMejia04 built the computer-controlled monster, how it finds routes, and when it uses Charge, Roar, and Stomp. GabeMejia04 also added the first monster spawning, connected its turns, and built its ability display. sames007 improved where the monster can safely spawn and added the car-alarm lure. Cobin-Black added monster sprites, ability effects, and gamepad support.

**US17: Create an account**  
As a new player, I want to register an account so that my progress and results can be saved under my username.  
*Contributions:* Cobin-Black developed account creation and connected it to Unity's account services.

**US18: Access an account securely**  
As a returning player, I want to sign in to use my saved progress and sign out when I finish so that someone else using the computer cannot use my account.  
*Contributions:* Cobin-Black added signing in, signing out, and keeping track of which account is being used.

**US19: Save and review personal progress**  
As a player, I want completed matches to update my statistics and history so that I can review my progress across game sessions.  
*Contributions:* Cobin-Black added saving account statistics, showing profile information, and loading saved match history. sames007 later made online matches update these records and tracked same-device and online wins and losses separately.

**US20: Survive Hot Potato rounds**  
As a Hot Potato player, I want to move, dash, and pass the potato before its timer expires so that I can avoid elimination and become the last player remaining.  
*Contributions:* sames007 built the rounds, potato passing, timer, player elimination, and explosion effects. Cobin-Black improved gamepad support and later added a short dash with a cooldown for local and online players. GabeMejia04 added bots for the mode. sames007 later added final places based on the order players were eliminated.

**US21: Compare results with other players**  
As a player, I want my results saved to the leaderboard for the mode I played so that I can compare them with other players' results.  
*Contributions:* Cobin-Black connected the leaderboard to Unity's services, made scores save and load, and built the first leaderboard panel. sames007 separated same-device and online results, tracked online wins and losses, and fixed the online rankings and King of the Hill name.

**US22: Respond to environmental changes**  
As a survivor, I want events around the campus to change movement, routes, visibility, or the monster's behavior so that I need to react as the match changes.  
*Contributions:* sames007 built the environmental events and their visuals and sounds, including movement changes, temporary obstacles, weather, and the car-alarm lure. Later, sames007 added an effects list showing who is affected, what each effect does, and how long it lasts. Repeated notices are hidden to keep the screen readable.


</details>

<details>
<summary><b>Sprint 5: King of the Hill and online multiplayer</b></summary>

**US23: Compete in King of the Hill**  
As a King of the Hill player, I want to earn points by holding the active hill so that I can win by reaching the chosen score or leading when a Custom match timer ends.  
*Contributions:* GabeMejia04 built hill scoring and bringing players back after a knockout. sames007 built the gym arena, the first arena movement code, and events. Cobin-Black improved controls and the feedback shown during combat. After Sprint 5, sames007 added Custom score targets and timed matches, including overtime when the highest scores are tied. Cobin-Black made the characters larger and added a Custom setting for how often the hill moves. sames007 later added final places and points, including shared places when scores are tied.

**US24: Prepare and start an online match**  
As an online player, I want to choose my setup and select Ready before the host starts so that everyone begins with the players and settings they agreed on.  
*Contributions:* sames007 built online setup and Ready checks, and kept the room's player list updated using Cobin-Black's account and controller systems. Atahmez built matching online player cards and controls for skins and the monster role. sames007 later let the host choose difficulty and display help for everyone, with Ready cleared whenever those choices change.

**US25: Create or join a private online room**  
As an online player, I want to host a private room or join one using a code so that I can connect with friends on different networks.  
*Contributions:* sames007 made room hosting and joining by code work through Unity Relay and added messages for connection problems.

**US26: Play Race online**  
As a Race player, I want to take turns, use items, and compete for the key against remote friends so that we can play without sharing a computer.  
*Contributions:* sames007 developed online turns, movement, item actions, and match-state updates using the team's existing Race systems.

**US27: Play Survival online**  
As a Survival player, I want friends online to share the same tasks, monster, and events so that we can play one match together from different computers.  
*Contributions:* sames007 developed online Survival using the shared task and event systems and GabeMejia04 and Cobin-Black's monster work. Later updates share hit protection, event effects, visual feedback, and the host's options with guests. The host also handles bot task successes and failures so everyone sees the same outcome.

**US28: Play King of the Hill online**  
As a King of the Hill player, I want to compete for the same hill with friends online so that everyone shares the same scores, attacks, and respawn rules.  
*Contributions:* sames007 made online players share hill, score, item, and combat updates. This uses GabeMejia04's scoring and item systems and Cobin-Black's combat visuals from the same-device version.

**US29: Play Hot Potato online**  
As a Hot Potato player, I want to pass the potato between remote players under one shared timer so that everyone follows the same round and elimination rules.  
*Contributions:* sames007 made potato passing, rounds, the timer, and explosions stay consistent between the host and other players.

**US30: Play with keyboard or controller controls**  
As a player, I want to navigate menus and control my character with a keyboard or controller so that I can use my preferred device without interfering with other players.  
*Contributions:* Cobin-Black set up the keyboard and gamepad actions and assigned controllers to players. GabeMejia04 fixed controller-handling issues. sames007 connected online controls and stopped bot controls from interfering with human players. Cobin-Black later added controller navigation highlights and controller support on the Start Screen. sames007 fixed the highlight after Unity reloads scripts.

**US31: Play arena modes without a full group**  
As a King of the Hill or Hot Potato player, I want bots to fill empty player spots and follow the same movement, combat, and passing rules so that I can play a fair match with fewer friends.  
*Contributions:* GabeMejia04 built bots for both arena modes. sames007 made them fill online player spots and shared their actions with the group. Later, sames007 improved their reaction times, routes around obstacles, target choices, and ability to recover when stuck. Bots use the same movement speed, item rules, and potato passing checks as players.

**US32: Recover from a failed connection**  
As an online player, I want to try connecting again or join a different room after a connection fails so that I can keep playing without restarting the game.  
*Contributions:* sames007 made the game reject rooms for the wrong mode, clear failed connections, and let players try again, with messages explaining connection errors.

**US33: Play another match with the same group**  
As an online player, I want to return to the same room after a match so that the group can play again without creating and sharing another room code.  
*Contributions:* sames007 let the group return to the same room and start another match. The host's difficulty, Custom rules, and display choices stay selected for the rematch.

**US34: Use King of the Hill combat items**  
As a King of the Hill player, I want to use attack and protection items so that I can challenge opponents and defend my position.  
*Contributions:* GabeMejia04 built rulers, spitballs, erasers, the first ruler-swing effect, and the display showing the current item and its remaining uses. Cobin-Black improved attack direction, ruler-swing visuals, and the feedback shown during temporary invincibility. sames007 made the items and their effects work online.

**US35: Choose difficulty, Custom rules, and display help**  
As a player, I want to choose a difficulty or set up Custom rules and display help before a match so that the game suits the group and everyone knows the rules before starting.  
*Contributions:* LamarP581 added difficulty choices for same-device matches and saved them between sessions. LamarP581 connected them to timers, score targets, and respawn times, and built the options cards and rules pages. sames007 made these options work online, let the host choose settings for the group, and cleared Ready when settings changed. sames007 also made the values editable in Unity's Inspector and fixed differences between the options shown and the rules used in a match. Leaving a room restores each computer's saved same-device choices. After Sprint 5, sames007 added Custom options for all four modes: Race timers, events and ordinary items; Survival timers, events and extra puzzles; King of the Hill score or time rules and events; and Hot Potato round timers and events. sames007 added event explanations, shared the host's Custom rules with guests, and fixed larger settings updates not reaching them. Cobin-Black later added hill-movement timing. sames007 matched those controls on the local and online Options pages.


</details>

<details>
<summary><b>After Sprint 5: Final updates</b></summary>

**US36: Adjust sound and screen settings**  
As a player, I want to change the music volume, sound effects volume, and screen mode so that the game is comfortable to hear and easy to see.  
*Contributions:* Atahmez built the main-menu interface used for Settings. sames007 connected the audio settings to the new music and sound players, added fullscreen and windowed switching, and made Settings work with keyboard and controller input. sames007 also added audio controls to local and online pause menus. Cobin-Black built the controller highlight used to show the selected control.

**US37: Hear what is happening in the game**  
As a player, I want music and sound cues to match the mode and my actions so that I can notice important events and understand the result of what I do.  
*Contributions:* sames007 added background music for the menus and all four modes, a separate monster-turn track, and sounds for dice, searching, items, tasks, events, combat, potato passing, and results. sames007 matched dice sounds to their animations and balanced playback, with music lowering during pause and announcements. sames007 also added a secret menu sound and message. The audio assets come from the creators listed in Citations.

**US38: Tutorials for each game mode**  
As a player, I want to have a tutorial for each game mode so that I can learn the controls for each individual mode. This will help me learn the game faster.  
*Contributions:* Cobin-Black added game mode tutorials on each screen for the game modes. It has full controller/keyboard support so it doesn't matter what you are playing with.

**US39: Dash for Hot Potato**  
As a player, I want there to be a dash in the hot potato game mode. This would help other players to be able to make a comeback and not just lose once they get the potato.  
*Contributions:* Cobin-Black added a dash mechanic only to hot potato since user feedback said it would make the game mode more balanced.


</details>

### Test plan

Each test is written as Given, When, Then.

<details>
<summary><b>Account and Setup Tests</b></summary>

**TP01: Create an Account**  
*Given:* The player is signed out and has an unused username.  
*When:* The player enters valid account information and submits it.  
*Then:* The account is created, and the player can sign in using that account.

**TP02: Log In**  
*Given:* The player has an existing account.  
*When:* The player first enters an incorrect password and then retries with the correct information.  
*Then:* The wrong password shows an error and leaves the player signed out. Entering the correct details signs the player in.

**TP03: Log Out**  
*Given:* The player is signed in.  
*When:* The player selects Log Out.  
*Then:* The player is signed out and must sign in again to use the account's saved information.

**TP04: Complete the Tutorial**  
*Given:* The player selects a mode's tutorial from the game-mode menu. In Survival, test the survivor and monster tutorials separately.  
*When:* The player completes the lessons shown for that mode using a keyboard, then repeats with a controller.  
*Then:* The lesson controls work, and the next step becomes available after its practice action is complete. Race covers movement, events, and items. Survival covers rolling, solving a task, and escaping. The monster tutorial covers movement and its three abilities. King of the Hill covers movement, combat items, and scoring. Hot Potato covers movement, dashing, and passing. Finishing or leaving returns to the menu.

**TP05: Set Up a Same-Device Match**  
*Given:* The players are on a game mode's setup screen.  
*When:* They choose the player count, available skins, and controls, then start the match.  
*Then:* The match starts with the selected players, names, and skins. Each keyboard or controller operates the right character.


</details>

<details>
<summary><b>General Gameplay Tests</b></summary>

**TP06: Move Around Obstacles**  
*Given:* A match has started.  
*When:* A player moves beside walls, furniture, and other blocked objects.  
*Then:* The player can move along open routes and around obstacles. They cannot walk through blocked objects or get stuck during normal movement.

**TP07: Generate Playable Maps**  
*Given:* Random map generation is enabled.  
*When:* The tester starts several Race and Survival matches.  
*Then:* The layouts change between matches. Players can still reach the required objectives, and all characters start in places where they can move.

**TP08: Roll Dice and Finish a Turn**  
*Given:* It is the player's turn in Race or Survival.  
*When:* The player rolls the dice and uses the available movement.  
*Then:* The player gets the number of moves allowed by the roll, cannot pass through blocked routes, and finishes the turn correctly.

**TP09: Trigger Tile Events**  
*Given:* A Race or Survival match contains event tiles.  
*When:* A player steps onto or passes through an event tile during normal movement.  
*Then:* The right player or group receives the event's effect, and the game shows what happened. Being pushed or teleported onto another event tile does not trigger a second event.  
Repeat this test for the available tile events and record which event was tested.

**TP10: Play with Bots**  
*Given:* A supported mode has one or more bot slots.  
*When:* The match starts and continues through its objective.  
*Then:* Bots pause briefly before acting, follow open routes, and do not interfere with human controls. They follow the same movement, combat, and passing rules as players. Survivor bots use their available moves to get away from the monster. Arena bots take time to react and notice fewer opponents during Blackout.  
Repeat in Race, Survival, King of the Hill, and Hot Potato, both on the same device and in an online room with bots. Check puzzle timing separately in TP39.

**TP11: Pause, Resume, and Leave**  
*Given:* A same-device match is running.  
*When:* The player pauses using the keyboard or mouse during a controller player's turn, resumes, and pauses again. Press Leave once, wait for the confirmation to clear, then press Leave twice within three seconds.  
*Then:* The same-device match and its timers stop while paused and continue after resuming. One Leave press only asks for confirmation. Waiting cancels it, while two presses within three seconds leave the match. The old match no longer responds to gameplay controls. Repeat the leave confirmation in each mode's local and online pause menu.


</details>

<details>
<summary><b>Race Mode Tests</b></summary>

**TP12: Collect and Use Items**  
*Given:* A player finds an item in a searchable object.  
*When:* The player collects the item and uses it under the required conditions.  
*Then:* The inventory shows the change, and the item does what it should. Searching an empty locker still opens its door. A locker that was already searched stays open.  
Repeat for each available Race item.

**TP13: Attempt to Steal the Key**  
*Given:* One player holds the key, and another player has a usable Key Stealer item.  
*When:* The second player uses the item and completes the dice interaction.  
*Then:* The dice match the game's style and the players' colors. The result decides whether the key changes hands. Everyone sees the correct key holder and inventory afterward.

**TP14: Win a Race Match**  
*Given:* A player has found the key.  
*When:* The player reaches the exit while carrying it.  
*Then:* That player wins, normal match actions stop, and the result identifies the correct winner.  
Also confirm that reaching the exit without the key does not award a win.

**TP15: Reach the Race Time Limit**  
*Given:* A Race match is running without a winner.  
*When:* The timer reaches zero.  
*Then:* The match ends with the timeout result, and players cannot keep taking normal turns.


</details>

<details>
<summary><b>Survival Mode Tests</b></summary>

**TP16: Control the Monster**  
*Given:* A player selects the monster role.  
*When:* The player moves and attacks a survivor within range.  
*Then:* The assigned keyboard or controller operates the monster. The monster faces the way it moves, its ability effects are visible, and valid attacks affect the right survivor. Check walls and damage protection separately in TP40.

**TP17: Play Against the AI Monster**  
*Given:* Survival starts with a computer-controlled monster.  
*When:* Survivors spread out and move around tasks and exits. In a separate match, trigger a Car Alarm.  
*Then:* The monster starts clear of obstacles and follows open routes toward the closest reachable survivor. It uses Charge when the full route is clear and brings it closer to its target. When abilities are ready and a survivor is in range with a clear path, it uses Roar and then Stomp. A Car Alarm draws its movement toward the car; it returns to hunting after reaching the car or when the alarm ends. Repeat locally and online, checking that guests see the same movement and attacks.

**TP18: Complete Survival Puzzles**  
*Given:* A survivor opens an unfinished task.  
*When:* The player completes the required puzzle interactions before time expires.  
*Then:* The puzzle controls respond, correct moves give feedback, and solving the puzzle counts toward the Survival task objective.  
Repeat for every available puzzle type.

**TP19: Fail or Leave a Puzzle**  
*Given:* A survivor has opened an unfinished task.  
*When:* The player makes an incorrect move, lets time expire, or leaves the puzzle.  
*Then:* The game gives feedback for incorrect actions. Running out of time or leaving does not count as completing the task, and the player can return to the match.  
Test incorrect input, timeout, and leaving separately.

**TP20: Trigger Environmental Events**  
*Given:* An environmental event is active in Survival or an arena mode.  
*When:* A player enters or interacts with the affected area.  
*Then:* The event changes gameplay as described and shows what happened. Sound plays when the event includes it, and temporary effects stop when they should. In Survival, check that Rain, Mud, Sprinklers, Fallen Branch, Car Alarm, and Blackout appear in the effects list while active, including for online guests.  
Record each event tested.

**TP21: Finish a Survival Match**  
*Given:* Survivors are working toward the escape objective.  
*When:* They complete the required tasks and use an unlocked exit.  
*Then:* Players who escape are recorded correctly, and the final results show who made it out.  
Also test survivor defeat and timeout separately.


</details>

<details>
<summary><b>King of the Hill Tests</b></summary>

**TP22: Score and Win**  
*Given:* A score-based King of the Hill match is running.  
*When:* A player occupies the hill, leaves it, and follows it when it moves.  
*Then:* The active hill stays clearly marked, and scoring follows which players are inside it. The first player to reach the score shown in Options wins, including when that target is not 100 points.

**TP23: Use Combat Items**  
*Given:* A player has an available combat item.  
*When:* The player uses it against another player under valid conditions.  
*Then:* The item does what it should. Health changes correctly, players are knocked out when their health runs out, and they return according to the respawn rules.  
Repeat for each available combat item.


</details>

<details>
<summary><b>Hot Potato Tests</b></summary>

**TP24: Pass the Potato**  
*Given:* A Hot Potato match is running with one potato holder.  
*When:* The holder first tries to pass while too far away or separated by an obstacle, then tries again within valid passing range after the cooldown.  
*Then:* Invalid attempts do not change the holder. A valid pass gives the potato to one receiving player, moves the holder indicator, and keeps the same round timer running. Human and bot passes follow the same checks.

**TP25: Explode and Finish the Match**  
*Given:* A player holds the potato as the timer approaches zero.  
*When:* The timer expires.  
*Then:* The holder is eliminated with a visible explosion and sound at a comfortable volume. Rounds continue until one player wins. No health or hearts are shown.


</details>

<details>
<summary><b>Online Multiplayer Tests</b></summary>

**TP26: Require an Account**  
*Given:* The player is signed out.  
*When:* The player attempts to use online multiplayer.  
*Then:* The game requires account sign-in before hosting or joining a room.

**TP27: Host and Join a Private Room**  
*Given:* Two signed-in players use the same game version and connection protocol.  
*When:* One player hosts a room and the other enters its code.  
*Then:* Both players appear in the same room with the correct names and skins.  
Repeat between different internet networks using DTLS and WSS separately. Record the network, protocol, and actual result or error for each attempt. School Wi-Fi needs a separate test when available.

**TP28: Ready Up and Start**  
*Given:* At least two players are connected to an online room.  
*When:* Players change their available selections, select Ready, and the host starts the match.  
*Then:* Other players see changes to names, linked accounts, skins, and Ready. Changing the room settings clears Ready, so the required players must confirm the new choices before the host starts. Everyone enters the selected mode.

**TP29: Play Each Mode Online**  
*Given:* Players have joined an online room.  
*When:* They play Race, Survival, King of the Hill, and Hot Potato in separate matches.  
*Then:* Players see consistent movement, objectives, events, timers, and results. In Survival, also compare event visuals, the effects list, monster movement, knockback, hit protection, and bot task outcomes between the host and guest.  
Repeat the relevant gameplay tests for each online mode and record any differences from same-device play.

**TP30: Recover from a Failed Connection**  
*Given:* A player is on the online room screen.  
*When:* The player tries an invalid code or a room hosted for another mode, then tries a valid room.  
*Then:* The failed attempt displays a useful error, and the player can retry successfully without restarting the game.

**TP31: Handle Leaving and Disconnects**  
*Given:* Players are connected online.  
*When:* A guest leaves or disconnects. In a separate test, the host leaves.  
*Then:* The game explains who left or disconnected and updates the open player spots. Affected players can return to a working menu or room screen without the game freezing.

**TP32: Start an Online Rematch**  
*Given:* An online match has ended.  
*When:* The group chooses to play again in the same room.  
*Then:* The group stays in the same room, the next match starts fresh, and the host's difficulty, Custom rules, and display choices stay selected. Players can select Ready and start again without sharing a new code.


</details>

<details>
<summary><b>Saved Results and Presentation Tests</b></summary>

**TP33: Save Match Results**  
*Given:* A signed-in player completes a match.  
*When:* The player opens their profile, then signs out and back in.  
*Then:* The result and statistics are saved under the right account and game mode and remain after signing in again. Bots and same-device players without a linked account do not add results to someone else's account.

**TP34: Load the Correct Leaderboard**  
*Given:* Recorded results exist for a game mode.  
*When:* The player opens the leaderboard and changes mode categories.  
*Then:* Each mode shows the right rankings. Same-device and online results stay in their own categories, and the mode name reads King of the Hill.

**TP35: Read Gameplay Information**  
*Given:* A match is running at a supported display resolution.  
*When:* Players move, trigger events, take damage where applicable, and finish the match.  
*Then:* Names, objectives, timers, player states, and results stay readable without covering important controls. The monster's facing and ability effects are visible, the potato holder is clear, and explosion and event sounds are not too loud. The Survival health row, arena player names, and End Turn and Pause buttons stay readable. Local and online player cards show centered skin previews without overlapping controls.

**TP36: Choose Difficulty Before a Match**  
*Given:* The players are on a same-device setup screen.  
*When:* They open Options, choose Easy, Normal, and Hard in separate matches, and start each match.  
*Then:* The match uses the values shown in Options at every difficulty: the time limit in Race and Survival, the score target and respawn time in King of the Hill, and the round time in Hot Potato. Repeat after editing the difficulty values in Unity's Inspector. The options cards and actual matches must use the edited values in both same-device and online play.

**TP37: Share Online Match Options**  
*Given:* A host and guest are in the same room and have selected Ready.  
*When:* The host changes the difficulty, a Custom rule, or an available display option, then everyone selects Ready again and starts. Repeat for all four modes, including a guest joining after the host has already set the options.  
*Then:* Both players see the same settings, and a change clears Ready for everyone. Guests can read the settings but cannot change the room's rules. The match uses the host's choices, including Custom timers, selected events, and mode-specific rules. A guest with different saved settings still receives the full room settings. After leaving, each computer uses its own saved same-device settings again.

**TP38: Use Display Help in Race and Survival**  
*Given:* Race or Survival is on its Options page.  
*When:* The player starts separate matches with each display option on and off. In Race, also trigger Blackout with item and key location help enabled. Repeat online using the host's choices and include bot players.  
*Then:* Race can show event tiles, objects that contain items, and the key's location. Survival can show event tiles and task names. The selected help appears correctly for players. Bots use that same information: they skip visibly empty lockers and avoid shown harmful events when another route is available. During Race Blackout, item and key location highlights disappear for players and stop guiding bots. They return when Blackout ends if the options are still enabled.

**TP39: Let Survivor Bots Complete Tasks**  
*Given:* A Survival match contains a bot survivor and unfinished tasks.  
*When:* The bot reaches a task and attempts its puzzle. To check success and failure, repeat with Task Success Chance set to 1 (100%) and 0 (0%) in the session's Bot Thinking and Puzzle Timing settings in Unity's Inspector.  
*Then:* The bot takes time to work on the puzzle while the map stays visible. Solving it before time runs out completes the task. On a failed attempt, the bot makes a mistake or gives up, its turn ends, and the task stays unfinished. Running out of time also gives no progress. Repeat for the available puzzles in same-device and online matches. The host and guest must see the same result.

**TP40: Block Monster Attacks and Check Hit Protection**  
*Given:* A survivor with at least three hearts is near a monster, with a wall available between them.  
*When:* Test Roar and Stomp with a wall in the way, then with an open path. Have the monster hit the survivor several times in one turn, including a hit beside an obstacle. After the survivor loses two hearts, try another hit. Repeat on a later monster turn.  
*Then:* Walls block Roar and Stomp. Movement hits, Charge and Stomp damage the survivor and push them up to two tiles, using a side route if the first direction is blocked. The push stops at walls or the monster. Landing on an exit does not count as escaping. After losing two hearts in one monster turn, the survivor takes no more damage that turn. Protection resets when the turn ends. Repeat with human and bot survivors and human or AI monsters, locally and online.

**TP41: Identify Event Tiles and Hover Labels**  
*Given:* A Race or Survival match has event tiles and Show Event Tiles is turned on.  
*When:* The player moves the map pointer over a tile, opens a menu over the map, and then starts another match with Show Event Tiles turned off.  
*Then:* Pointing at a tile lifts it and shows a readable label. Race shows the event's icon and name. Survival shows only Good event, Bad event, or Surprise event. A menu blocks pointing at tiles behind it. Turning Show Event Tiles off hides the plates and labels, but crossing those tiles still triggers the events. Repeat in same-device and online matches.

**TP42: Follow Active Event Effects**  
*Given:* A Race or Survival match is running with more than one player.  
*When:* Different players receive effects such as Lucky Roll, Freeze, or Second Chance, and a shared effect such as Blackout starts. Players then use the effects or wait for them to end.  
*Then:* The EFFECTS list shows who is affected and what each effect does. Effects on the whole group show how many turns are left. The list updates when effects are used or end. The same notice does not keep repeating without a new result. The text stays readable, and online guests see the same information as the host.

**TP43: Let Bots Choose Helpful Events**  
*Given:* A Race or Survival bot can see a useful event nearby and has enough movement to reach it.  
*When:* The bot chooses its route toward the objective. Repeat with a longer detour, an effect the bot already has, and event tiles hidden.  
*Then:* The bot can take a short side route when the event is worth the extra movement and is within the detour setting. It skips benefits it already has and keeps working toward the match objective. When events are hidden, it does not plan a route using their hidden locations, but can still cross one on its normal route. Repeat in same-device and online bot matches.


</details>

<details>
<summary><b>Custom Match Tests</b></summary>

**TP44: Set Up a Custom Race**  
*Given:* Race is selected on the Options page.  
*When:* Choose Custom, set a two-minute timer, select Lucky Roll and Double Dice, and set each count to one. Start a match, then repeat with duplicates allowed and with ALL and NONE.  
*Then:* The timer starts at two minutes, and only the selected event and ordinary item types are placed. Allowing duplicates lets a type appear more than once, within the chosen count and available safe spaces. NONE removes the selected events or ordinary items, but exactly one key remains. Players still need the key to win. Repeat in same-device and online matches.

**TP45: Set Up Custom Survival**  
*Given:* Survival is selected on the Options page.  
*When:* Choose Custom, change the timer, select a small event pool and its type count, and add extra puzzles. Start matches with and without the extra puzzles. Repeat with Allow duplicates on and off, then with NONE.  
*Then:* The timer follows the chosen value. The task goal increases by the extra puzzles the enabled puzzle pool can support. Completing the required tasks still unlocks the exits. Events are chosen only from enabled, compatible types, up to the selected number of different types. With Allow duplicates off, each selected event type is used at most once. With it on, eligible events can repeat under their normal limits. NONE disables the selected events. Repeat in same-device and online matches.

**TP46: Win Custom King of the Hill**  
*Given:* King of the Hill is selected on the Options page.  
*When:* Start a Custom match with a 25-point target. Then start a timed Custom match, first with one clear leader when time runs out and then with a tie for the highest score. Choose a hill-movement interval and a small gym event pool. Repeat with Allow duplicates on and off, allowing enough time for the selected events to occur.  
*Then:* The score-based match ends when a player reaches 25 points. The timed match ends with the highest-scoring player as the winner. A tie starts overtime until one player leads. The HUD shows the chosen target or timer and overtime. The hill moves at the chosen interval, adjustable from 5 to 60 seconds in five-second steps. Respawns use Normal timing. Only selected event types occur. With Allow duplicates on, they can happen again after their cooldowns. With it off, each selected type happens at most once. Repeat in same-device and online matches.

**TP47: Set Up Custom Hot Potato**  
*Given:* Hot Potato is selected on the Options page.  
*When:* Choose Custom and set the potato timer to 10 seconds. Start a match with no events, then repeat with selected auditorium events and Allow duplicates on and off. Play enough rounds to check whether an event can happen again. Also check the timer controls at their lowest and highest values.  
*Then:* The timer can be set from 10 to 60 seconds in five-second steps. Each round starts with the chosen time, and active timer-changing events adjust it during play. With no events, only the normal round countdown changes the timer. Only selected event types occur. With Allow duplicates on, they can happen again after their cooldowns. With it off, each selected type happens at most once. Passing, explosions, elimination, and the last-player-standing win still work, with no hearts shown. Repeat in same-device and online matches.

**TP48: Save Custom Options and Return to a Preset**  
*Given:* Custom settings have been chosen for each mode.  
*When:* Leave and reopen each setup screen, then restart the game and check again. Switch between Custom and Easy, Normal, and Hard, starting a match for each choice. Point at an event or its information icon on the local and online Options pages.  
*Then:* Each mode keeps its own saved Custom choices. A preset match uses the preset values rather than the saved Custom rules. Selecting Custom again restores its saved values. Local and online pages explain the same rules in clear wording. Pointing at an event shows what it does, and clicking its information icon does not turn it on or off.

**TP49: Keep Custom Times Out of Fastest-Time Records**  
*Given:* A signed-in player has saved Race and Survival statistics and fastest-time records.  
*When:* Finish Custom Race and Survival matches and check the profile and leaderboard after the results save. Include wins and losses, the survivor and player-controlled monster roles, and same-device and online play. Then finish a preset match with a better time.  
*Then:* Custom results count toward the correct account, mode, role, and win or loss totals. Their times do not replace fastest-time records. A qualifying preset win can still update its fastest time. Same-device and online totals remain in the correct categories.


</details>

<details>
<summary><b>Final Gameplay and Settings Tests</b></summary>

**TP50: Dash in Hot Potato**  
*Given:* A Hot Potato match is running with the default dash settings.  
*When:* Press the assigned Dash control while moving, then try again immediately. Wait three seconds and try again. Also dash diagonally, while standing still, and beside a wall.  
*Then:* A dash gives a short burst in the movement direction, or the facing direction when standing still. It cannot be repeated before the cooldown ends and cannot pass through walls. Passing and elimination still follow the normal rules. Repeat locally and online, checking the host and guest see the same dash.

**TP51: Navigate Menus with a Controller**  
*Given:* A controller is connected before the game starts.  
*When:* Use it on the Start Screen, game-mode menu, player setup, Options, and Settings. Move between controls, change a selection, and confirm or go back.  
*Then:* The highlighted control matches the current selection, and the displayed controller buttons match the device. Starting, selecting, and going back work without needing the mouse. Repeat in local and online setup. Moving through a menu does not operate another player's character.

**TP52: Change Audio and Screen Settings**  
*Given:* The built game is open with audible music and sound effects.  
*When:* Open Settings. Set Music to zero while leaving Sound effects on, then reverse the two settings. Adjust both through their full ranges using the mouse, keyboard, and controller. Switch between fullscreen and windowed mode. During a match, change audio from Pause, then restart the game.  
*Then:* Each slider controls its own audio, zero mutes that category, and volume changes are smooth. Screen mode changes without hiding controls. Pause-menu values match Settings and remain saved after restarting. In online play, changing one computer's volume does not change another player's volume.

**TP53: Hear the Correct Background Music**  
*Given:* Music is enabled in Settings.  
*When:* Open the main menu and play each mode. In Survival, wait for a monster turn and then a survivor turn. Pause and resume, listen during a title or mode announcement, and return to the menu.  
*Then:* The menu and each mode play their own looping track. Survival changes to the monster track during its turn and returns afterward. Music lowers while paused or during announcements, then returns smoothly. Tracks do not play over one another when changing scenes. Repeat online and in the mode tutorials.

**TP54: Hear Gameplay Sound Cues**  
*Given:* Sound effects are enabled and a match is running.  
*When:* In Race, search an empty and a filled object, find the key, and use an item. In Survival, finish a task, unlock exits, and use a monster ability. In King of the Hill, attack and block with an eraser. In Hot Potato, pass the potato and let a round expire. Finish each mode.  
*Then:* Sounds match the visible actions, task and event changes, hits, passes, explosions, and final result. Failed passes do not play a successful-pass sound. Repeated state updates do not produce a constant stream of the same cue. Repeat locally and online so both host and guests hear the actions they see.

**TP55: Match Dice Sounds to Dice Animations**  
*Given:* Race or Survival is running with sound effects enabled.  
*When:* Watch a normal roll, Double Dice, Custom Dice, a Key Stealer contest, and the monster's roll where available. Repeat online while watching the host and guest screens.  
*Then:* The rolling sound starts with the visible roll and stops when it finishes. The landing sound matches the dice settling, including the separate dice in a contest. Online guests hear sounds with the dice shown on their own screen. The sounds do not change the roll result or turn order.

**TP56: Show Arena Finishing Places**  
*Given:* A King of the Hill or Hot Potato match has three or four players.  
*When:* Finish King of the Hill with different scores, then repeat with a tie below the winner. Finish Hot Potato while noting the elimination order. Repeat online and start a rematch.  
*Then:* The winner is first. King of the Hill lists the other players by points and shows their scores. Equal scores share a place, with later place numbers skipped where needed. Hot Potato puts later-eliminated players ahead of earlier ones. Host and guests see the same names and places. A rematch clears the old results.

**TP57: Find the Secret Menu Surprise**  
*Given:* The main menu is open and sound effects are enabled.  
*When:* On the keyboard, press Up, Up, Down, Down, Left, Right, Left, Right, B, A. Repeat using the controller's directional pad and equivalent B and A buttons. Also try an incorrect sequence.  
*Then:* The correct sequence plays the secret sound and shows the secret message. The message is a joke: it does not add lives or change match rules, saved progress, or rankings. An incorrect sequence does not trigger the surprise.


</details>

### Diagrams

<details>
<summary><b>Context diagram</b></summary>

<img src="Docs/Images/diagrams/context-diagram.png" alt="Context diagram">

</details>

<details>
<summary><b>Use-case diagram: accounts, setup and online rooms</b></summary>

<img src="Docs/Images/diagrams/use-case-accounts-and-online.png" alt="Use-case diagram for accounts, setup and online rooms">

</details>

<details>
<summary><b>Use-case diagram: gameplay and game modes</b></summary>

<img src="Docs/Images/diagrams/use-case-gameplay.png" alt="Use-case diagram for gameplay and game modes">

</details>

<details>
<summary><b>Entity relationship diagram</b></summary>

<img src="Docs/Images/diagrams/entity-relationship.png" width="700" alt="Entity relationship diagram">

</details>

### Interface sketches

Our first plans for the screens, drawn before the menus were built.

<details>
<summary><b>First rough sketch and second sketch</b></summary>

<table>
  <tr>
    <td><img src="Docs/Images/sketches/first-rough-sketch.jpg" alt="First rough sketch of the menus on a whiteboard"></td>
  </tr>
  <tr>
    <td align="center">First rough sketch: the main menu, online join or create, the mode list and account and audio settings</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/sketches/second-sketch.png" alt="Second sketch of every screen and how they connect"></td>
  </tr>
  <tr>
    <td align="center">Second sketch: every screen and how they connect, from the title screen to the lobby, match, stats and leaderboard</td>
  </tr>
</table>

</details>

### Burndown chart

<details>
<summary><b>Planned and actual hours by week</b></summary>

<img src="Docs/Images/diagrams/burndown-chart.png" alt="Burndown chart">

</details>

### Sprint retrospectives

<details>
<summary><b>Sprints 1 to 5</b></summary>

<table>
  <tr>
    <td><img src="Docs/Images/retrospectives/sprint-1.png" alt="Sprint 1 retrospective"></td>
    <td><img src="Docs/Images/retrospectives/sprint-2.png" alt="Sprint 2 retrospective"></td>
    <td><img src="Docs/Images/retrospectives/sprint-3.png" alt="Sprint 3 retrospective"></td>
  </tr>
  <tr>
    <td align="center">Sprint 1</td>
    <td align="center">Sprint 2</td>
    <td align="center">Sprint 3</td>
  </tr>
  <tr>
    <td><img src="Docs/Images/retrospectives/sprint-4.png" alt="Sprint 4 retrospective"></td>
    <td><img src="Docs/Images/retrospectives/sprint-5.png" alt="Sprint 5 retrospective"></td>
    <td></td>
  </tr>
  <tr>
    <td align="center">Sprint 4</td>
    <td align="center">Sprint 5</td>
    <td></td>
  </tr>
</table>

</details>

### Technical notes

More detail on how the systems are set up in Unity:

- [Game modes](Docs/GameModes.md) and [Survival Mode](Docs/SurvivalMode.md)
- [School map](Docs/SchoolMap.md) and [Survival map](Docs/SurvivalMap.md)
- [Events](Docs/Events.md) and [arena events](Docs/ArenaEvents.md)
- [Same-computer multiplayer](Docs/LocalMultiplayer.md), [online multiplayer](Docs/InternetMultiplayer.md) and [online difficulty](Docs/OnlineDifficulty.md)
- [Real-time modes](Docs/RealtimeModes.md) and [bot fairness](Docs/BotFairness.md)

## Authors

| | GitHub | Main work |
| --- | --- | --- |
| <img src="https://github.com/Cobin-Black.png?size=80" width="40" alt="Cobin-Black"> | [Cobin-Black](https://github.com/Cobin-Black) | Accounts and sign-in, saved stats and match history, leaderboards, keyboard and controller support, skins, Monster sprites and ability effects, tutorials for every mode, Hot Potato dash |
| <img src="https://github.com/sames007.png?size=80" width="40" alt="sames007"> | [sames007](https://github.com/sames007) | Maps and map generation, turn system, same-computer and online multiplayer, Survival Mode and its puzzles, events, arena modes, bot behavior, difficulty and Custom options online, music and sound |
| <img src="https://github.com/GabeMejia04.png?size=80" width="40" alt="GabeMejia04"> | [GabeMejia04](https://github.com/GabeMejia04) | Item system and key items, the Monster (player-controlled and computer-controlled), health and damage, bots for every mode, King of the Hill scoring and combat items |
| <img src="https://github.com/LamarP581.png?size=80" width="40" alt="LamarP581"> | [LamarP581](https://github.com/LamarP581) | Dice rolling, timer display, difficulty options and rules pages, setup screen layout |
| <img src="https://github.com/Atahmez.png?size=80" width="40" alt="Atahmez"> | [Atahmez](https://github.com/Atahmez) | Inventory bar, tutorial guide and lessons, player selection screens and player cards, main menu interface |

## Credits

All music and sound effects are CC0 (public domain) and come from OpenGameArt.

**Music**

| Used for | Track | Artist |
| --- | --- | --- |
| Main menu | [Funky Menu Loop](https://opengameart.org/content/funky-menu-loop) | iamoneabe |
| Race | [As fast as you can](https://opengameart.org/content/as-fast-as-you-can) | Centurion_of_war |
| Survival | [Haunting Chiptune Loop [Void Estate]](https://opengameart.org/content/haunting-chiptune-loop-void-estate) | Zane Little Music |
| Monster's turn | [The Lurker](https://opengameart.org/content/the-lurker) | congusbongus |
| King of the Hill | [Confrontation](https://opengameart.org/content/confrontation-1) | Centurion_of_war |
| Hot Potato | [Charge!](https://opengameart.org/content/charge) | Centurion_of_war |

**Sound effects**

| Used for | Pack | Creator |
| --- | --- | --- |
| Items, hits, events and other actions | [512 Sound Effects (8-bit style)](https://opengameart.org/content/512-sound-effects-8-bit-style) | SubspaceAudio (Juhani Junkala) |
| Dice rolling and landing | [54 Casino sound effects (cards, dice, chips)](https://opengameart.org/content/54-casino-sound-effects-cards-dice-chips) | Kenney |
| Searching objects | [50 RPG sound effects](https://opengameart.org/content/50-rpg-sound-effects) | Kenney |
| Win and loss jingles | [85 Short music jingles](https://opengameart.org/content/85-short-music-jingles) | Kenney |
| Monster sounds | [80 CC0 creature SFX](https://opengameart.org/content/80-cc0-creature-sfx) | rubberduck |

**References**

- Unity Technologies, [Unity 6.3 Documentation](https://docs.unity3d.com/6000.3/Documentation/Manual/index.html): GameObjects, prefabs, procedural meshes, animation, audio, particles and Inspector settings.
- Unity Technologies, [Input System Documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html): keyboard, controller and UI input.
- Unity Technologies, [Unity UI Documentation](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/index.html): puzzle screens, buttons, drag controls, the HUD and online lobby screens.
- Unity Technologies, [Configure Relay with Netcode for GameObjects](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo): private rooms, join codes and Relay setup.
- Unity Technologies, [Netcode for GameObjects Documentation](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/index.html): connection approval, network messages, syncing player state and disconnects.
- Microsoft, [System.Random Class](https://learn.microsoft.com/en-us/dotnet/api/system.random): seeded random choices for map layouts and events.
