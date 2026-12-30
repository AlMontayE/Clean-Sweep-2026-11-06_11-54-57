# Clean Sweep

**Single-player tactical FPS · Unity 6 · C# · UNC Charlotte senior capstone**

Clean Sweep is a first-person shooter about clearing buildings room by room. At each doorway, you can crack the door open for a look, lean around the frame, or set a breaching charge and step back. Enemies investigate gunfire, so the room you checked a moment ago may no longer be empty.

![Aiming down the rifle sights at the last enemy on a rooftop at sunset](docs/screenshots/rooftop-encounter.webp)

*The final rooftop encounter. One hostile remaining, 30 health, and no flashbangs left.*

[Gameplay](#gameplay) · [Controls](#controls) · [How it works](#how-it-works) · [Run in Unity](#run-in-unity)

## Gameplay

Clear all hostiles and survive to unlock the next mission. The three missions start with **4, 10, and 14 hostiles** respectively. The first takes you through a storefront at night, the second through a row of offices, and the third up a staircase to the roof.

| Nighttime entry | Office doorway |
| :---: | :---: |
| ![A red light above the closed entrance beside an outdoor ice machine](docs/screenshots/night-entry.webp) | ![Leaning right to line up a shot through an office doorway](docs/screenshots/office-lean.webp) |
| Aim at the handle to peek or the panel to open the door fully. | Lean to check the next room while keeping most of your body behind cover. |

| Stairwell encounter | Remote breach |
| :---: | :---: |
| ![Two enemies on opposite sides of a staircase, one silhouetted against the balcony](docs/screenshots/stairwell-encounter.webp) | ![A breaching charge detonating as the door swings open](docs/screenshots/door-breach.webp) |
| Watch both sides of the stairs. An enemy near the railing can be easy to miss. | Place a charge on the door, move into position, and detonate it remotely. |

The rifle has no on-screen crosshair. Use the iron sights to line up shots and switch between semi-automatic and automatic fire. A flashbang can stun enemies before you enter, but it can also blind you if you stay exposed.

**Continue** loads the furthest mission you've unlocked. **Level Select** lets you replay earlier missions. **New Game** resets campaign progress.

## Controls

| Input | Action |
| --- | --- |
| `W` `A` `S` `D` | Move |
| Mouse | Look around |
| Hold `Left Ctrl` | Crouch |
| `Q` / `E` | Lean left / right. Press the same key again to straighten up. |
| Left mouse button | Fire |
| Right mouse button | Aim down sights |
| `B` | Switch fire mode |
| `R` | Reload |
| `F` | Peek, open, or close a door |
| `G` | Throw a flashbang |
| `V` / `N` | Place / detonate a breaching charge |
| `Esc` | Pause or resume |

## How it works

### Seeing a player behind cover

Leaning creates a problem for enemy AI. The player can see around a corner while their body is still behind the wall. If an enemy only checks the center of the player's body, the player can fire from that position without being seen.

`EnemyVision` checks the player's body first, then the camera position if the body is hidden. Both checks account for distance, field of view, and obstacles. `EnemyShooting` aims at the point the enemy actually saw and checks the shot path again before applying damage. This lets an enemy respond to an exposed lean while solid cover still blocks shots.

### From gunshot to investigation

When the player fires, `WeaponController` broadcasts the shot's position and hearing radius through `GunshotNoise`. Each nearby enemy's `EnemyHearing` component records the location. `EnemyPatrol` uses a Unity `NavMeshAgent` to investigate that spot and resume its route if it finds nothing. Moving after a shot can draw a patrol toward a position you've already left.

### Doors, damage, and progression

- **Doors.** A raycast from the center of the camera identifies the handle or panel. `DoorController` uses the hit location and the player's side of the door to choose how far and in which direction it swings.
- **Damage.** `DamageHitbox` distinguishes head, chest, stomach, arm, and leg hits. Each region has its own damage value.
- **Progression.** `MissionManager` tracks living enemies and saves the next unlocked mission in `PlayerPrefs` before showing the completion screen. `MainMenuController` reads the same value for Continue and Level Select.

## Run in Unity

1. Open the project folder containing `Assets`, `Packages`, and `ProjectSettings` in Unity Hub.
2. Use the Unity 6 editor version listed in `ProjectSettings/ProjectVersion.txt`. Let Unity import the assets and restore packages.
3. Check that **Active Input Handling** is set to **Both** in Player Settings. Movement and weapon controls use the Input System, while the flashbang uses the legacy input API.
4. In **File → Build Profiles**, check that the scene list includes `MainMenu`, the three mission scenes in campaign order, and `ThanksForPlaying`.
5. Open the `MainMenu` scene, press **Play**, and select **New Game** to begin the campaign.

## Author

[Al'Montay Eley](https://github.com/AlMontayE) · Computer Science, University of North Carolina at Charlotte · 2026
