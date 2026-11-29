# Bath Game Jam 26

A 2D top-down **bullet-hell roguelite** made in Unity for Bath Game Jam 2026.

Survive the swarm, beat the boss, or run for it. Then do it again, four more times.

## How it plays

1. **Survive** for 5 minutes while enemies pour in. Kill them for **XP gems** and level up to pick upgrades. Every 5th level gives a **legendary upgrade**.
2. A **boss** arrives partway through (the HUD counts down to it; 3:30 in every world), and when the timer runs out, **apocalypse** starts and the difficulty keeps climbing. Kill the boss for a **legendary upgrade**: new weapons and evolutions. Every legendary screen offers at least one new weapon until you have them all, and picking a legendary upgrade **fully heals** you.
3. Press **Space** whenever you like to **escape to the next world**. Escaping gives no reward, so leaving before the boss is dead means missing its legendary upgrade.
4. There are **5 worlds**, each harder than the last: Brainrot World, Christmas World, Movie World, Freaky Taxi World, then Kevin World. Escape the fifth to reach the **final arena**, and beat **Kevin** to win.
5. Brainrot World and Christmas World are hand-drawn maps with a deadly edge (lava, or the drop off the snow platform) and scenery scattered around (67 trees, candy canes). Scenery blocks **you**, but enemies walk straight through it, so you can't hide behind it.

## Controls

| Key | Action |
|---|---|
| **W A S D** | Move |
| **I J K L** | Attack in that direction |
| **Space** | Escape to the next world (60s cooldown) |
| **Esc** / **P** | Pause |

## Running it

1. Install **Unity 6000.6.10f1** (via Unity Hub).
2. Clone the repo and open the project folder in Unity.
3. Open `Assets/Scenes/Boot.unity` and press **Play**. Always start from **Boot**: it sets up the game.

Testing shortcuts (Unity Editor only): **F1** skips to apocalypse; **F3** spawns the boss; **Z** jumps to the next world (no cooldown); **U** / **Y** open a normal / legendary upgrade screen; **B** / **N** show every available normal / legendary upgrade; **T** spawns one of each of the world's enemies in front of you.

## Project layout

| Folder | What's in it |
|---|---|
| `Assets/Scenes` | `Boot` (start here), `MainMenu`, and the five worlds in `Worlds/` |
| `Assets/Scripts` | Game code: `Enemies/`, `Xp/` (pickups), `Feedback/` (effects, sound), `Upgrades/` |
| `Assets/Prefabs` | Player, enemies and bosses, pickups, attack effects, scenery (`Props/`) |
| `Assets/Resources` | Upgrade cards (`Upgrades/` for level-ups, `LargeUpgrades/` for legendaries) |
| `Assets/Definitions/Attacks` | Weapon settings |
| `Assets/Sprites` | Art (`Worlds/` holds hand-drawn world maps) |

Most tuning is done in the **Inspector**, with no code needed:
- the timer, difficulty and world list are on the **GameManager** in Boot
- each world's enemies and boss are on its **EnemySpawner**
- a world with a hand-drawn map (Brainrot World, Christmas World, Movie World) has a **WorldMap** object: the picture plus the outline of the walkable ground
- Brainrot World's **Trees** and Christmas World's **CandyCanes** objects scatter scenery randomly over the map each time you enter the world (how many and how far apart is set on them). The player bumps into it; enemies walk straight through
- each enemy's stats are on its prefab

## Status

The full game loop is playable. Still to do:
- hand-drawn maps and scenery for worlds 4–5 (Brainrot, Christmas and Movie World have theirs; [`CLAUDE.md`](CLAUDE.md) has step-by-step recipes)
- a map for Freaky Taxi World (it has its own Kaya, Remy, Mia and Yukio enemies and the Freaky Taxi boss), unique enemies and a boss for world 5, (Christmas World has its Elf, Reindeer and Boss Reindeer; Movie World has Billy, Darth Vader and Super Darth Vader)
- real sounds and music (sound effects are generated placeholders)
- a balance pass from playtests (the latest tweaks: Berserk now gets weaker with each pick, and Reindeer shoot ~30% less)
- a Windows build

## Contributing

- Work on a branch and open a pull request into `main`.
- Most changes (enemy stats, upgrade numbers, how many props) are Inspector values, listed under *Project layout* above.
- AI coding agents: read [`CLAUDE.md`](CLAUDE.md) first. It covers the agreed design, how the code fits together, and how to work in the Editor safely.
