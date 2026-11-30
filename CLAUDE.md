# Bath Game Jam 26: notes for AI agents

A 2D top-down bullet-hell roguelite made in Unity by a student team. Read this before changing anything.

## The game
- Spawn in a world and **survive 5 minutes** while enemies swarm. Then **apocalypse**: difficulty grows exponentially. The **boss** appears at the spawner's Boss Appears After time (every world: 3:30), or at apocalypse at the latest. The HUD counts down to it.
- **Killing the boss gives a legendary upgrade.** Kills drop **XP gems**; enemies no longer drop hearts (healing is the **Second Wind** upgrade, which heals 75% of max HP).
- **Levelling up** opens the small upgrade picker: left card = a Player upgrade (Tough Skin, Quick Feet, Second Wind), middle and right = weapon upgrades (20% chance each of an all-weapons one, Rage or Fast Hands). The right card is locked until level 5.
- **Every 5th level (5, 10, 15...) gives a legendary upgrade** instead, with a heading saying why and when the next one is.
- **Every legendary screen offers at least one NEW WEAPON** (in a random slot) until you own every weapon.
- **Picking any legendary upgrade also fully heals the Player** (shown in green under the cards; `UpgradeScreen.FullHeal`).
- **Space escapes to the next world** at any time (60s cooldown) and gives **no reward**. Escaping plays a portal animation first (`GameManager.EscapeThroughPortal`: portal opens, the Player shrinks into it, it closes, then the next world loads; frames and timings are on GameManager in Boot, art in `Assets/Sprites/Portal`). The cost of leaving early is missing that world's legendary upgrade.
- 5 worlds, each ×1.4 harder. **Escaping World 5 takes you to the final arena** (`FinalArena` scene, `WorldPhase.FinalBoss`): no timer, no apocalypse, no escape, no normal enemies; Kevin (`Boss_Kevin`) arrives after 3s, and **killing him wins**. Dying shows game over.

These design rules were agreed with the team. Don't change them without asking.

Controls: WASD move, IJKL attack, Space escape, Esc/P pause. Editor-only test keys: F1 skips to apocalypse, F3 spawns the world's boss in front of the Player, Z escapes to the next world with no cooldown, U/Y open a small/legendary upgrade screen, B/N show every available small/legendary upgrade, T spawns one of each of the world's enemies in front of the Player.

## Stack and layout
- **Unity 6000.6.10f1**, URP 2D, new Input System, TextMeshPro, C#.
- Always play from `Assets/Scenes/Boot.unity`. It holds `GameManager` + `PlayerStats` (`DontDestroyOnLoad`), which load `MainMenu` and the worlds in `Assets/Scenes/Worlds/`. `SampleScene` is an old test scene, not part of the game.
- A world scene only needs: Main Camera (orthographic size 8.5), `PlayerSpawnPoint`, `EnemySpawner`, and optionally a floor. Camera follow and a default endless floor are added at runtime.
- **Floors:** either `InfiniteBackground` (endless tiled floor) or `WorldMap` (one hand-drawn map with walls). Never both: when adding a map to a world, delete its `Background` (InfiniteBackground) object (they draw at the same depth, so the map flickers away). InfiniteBackground switches itself off with a warning if a WorldMap exists. BrainrotWorld, ChristmasWorld and MovieWorld have a `WorldMap`; FreakyTaxiWorld and World 5 still use the endless floor.
- **Scenery (trees, candy canes):** a `PropScatter` object (BrainrotWorld → `Trees` with `Prefabs/Props/Tree_67`, ChristmasWorld → `CandyCanes` with `Prefabs/Props/CandyCane`) places 30 copies of a prefab at random walkable spots on the `WorldMap` every time the world loads (count, spacing, gap from the spawn point and from the lava are Inspector values). Each prop has a small `CapsuleCollider2D` at its base and no Rigidbody2D (static scenery), with **Exclude Layers = Enemies**: it blocks the Player, but enemies and bosses walk straight through it, so the Player can't cheese them by hiding behind it (bullets pass through too). `WalkBehind` draws the prop over the Player (and fades it to 45%) when they're behind it. Give any new prop the same setup.
- **Draw order:** the 2D Renderer (`Assets/Settings/Renderer2D`) sorts by height (Transparency Sort Mode = Custom Axis 0,1,0), so sprites on the same Order in Layer draw higher-up ones behind lower ones. Orders: map -1000, XP gems -5, enemies and trees 0, bosses 1, Player 5, trees covering the Player 6, bullets 10. Tall props need their sprite pivot at the base and Sprite Sort Point = Pivot.
- **`WorldMap`** (`Assets/Scripts/WorldMap.cs`): a map sprite plus a `Walkable Outline` (points in the map's local space). At runtime it builds an `EdgeCollider2D` loop so nothing walks into the lava. `WorldMap.Current` is used by `CameraFollow` (stops at the map edge), `EnemySpawner` (only spawns on the ground) and `GameManager` (no endless floor). Resize a map with the object's Scale, not the sprite's Pixels Per Unit. The BrainrotWorld outline was traced from the image's green and purple pixels; the ChristmasWorld one (`christmas_map.png`, 15 pixels per unit) from the light-blue snow (blue ≥ 180), so the grey cliff shadow and the night sky are outside it.
- Scripts in `Assets/Scripts/`:
  - root: GameManager, player, camera, screens
  - `Enemies/`: chase, shooter, bullet, charge (dash attack), spawner, boss
  - `Xp/`: pickups and drops
  - `Feedback/`: effects, sounds, pooling
  - `Upgrades/`: upgrade data and screen
- Prefabs live in `Assets/Prefabs/` (`Enemies/`, `Pickups/`, `Props/`, `Player.prefab`). Upgrade assets live in `Assets/Resources/Upgrades` and `Assets/Resources/LargeUpgrades`. Weapons live in `Assets/Definitions/Attacks`.
- **Screens create themselves** in code, so nothing needs adding to scenes: `UpgradeScreen`, `GameOverScreen` (also victory), `ApocalypseHud`, `GameHud`, `PauseMenu`, `SoundManager`. The main menu (`MainMenu.cs` in the MainMenu scene) also builds its Play / How to Play / About / Quit buttons and pages in code; the How to Play and About text are Inspector fields on it. Play first shows the intro comic (`Assets/Resources/Comic/intro_panel_1`–`9`: each is the full page with one panel visible, stacked in order; a panel every 1.2s, click to show all, then GO starts the run).
- **Volume:** Music and Sound each have − / + buttons (pause menu and main menu) going Off, 1–5 (`MusicManager` / `SoundManager`: `Level`, `Louder`, `Quieter`, `ButtonLabel`). Level 3 = the managers' Volume / Master Volume; levels and mute are saved in PlayerPrefs.
- **All text has a black outline** from the font's material (`LiberationSans SDF` in `Assets/TextMesh Pro/Resources/Fonts & Materials`: Outline on, width 0.25, face dilate 0.1). Change it there, not per text.
- **Events connect things:**
  - `Health.Died` / `Health.Damaged`: drops, effects, boss reward
  - `GameManager`: `WorldEntered`, `PlayerSpawned`, `ApocalypseStarted`, `BossKilled`, `WorldEscaped`, `PlayerDied`, `RunWon`
- **Shared state:**
  - Upgrades persist through the static `RunStats`; health, XP and level through `PlayerStats`.
  - Use `GameManager.IsGameplayActive` for "actually playing": not loading, paused, choosing an upgrade or dead.
  - `GameManager.TotalDifficulty` is world × apocalypse difficulty. Apocalypse difficulty is ×5 every 60s (Boot → GameManager → Difficulty Growth), so 1 minute in = 5×, 2 minutes = 25×.
- **Weapons and upgrades:**
  - Each upgrade asset has a `UpgradeType` (enum in `UpgradeData.cs`; add new types at the END only). Small cards sort themselves by type: `IsPlayerUpgrade` (left card), `IsAllWeaponsUpgrade` (20% of middle/right), everything else is single-weapon.
  - Per-weapon multipliers (damage, range, size, cooldown) live in `RunStats` and are read live; `PlayerAttack.FinalDamage` / `FinalCooldown` combine everything.
  - Per-weapon cooldown upgrades get weaker each pick (`RunStats.CooldownFalloff`, 0.6).
  - Any repeatable "x" multiplier upgrade can do the same with its own **Repeat Falloff** (Inspector, default 1 = no falloff; `RunStats.TimesTaken` counts picks). Berserk uses Amount 1.4 + falloff 0.6: ×1.4, ×1.74, ×1.99, ×2.16, ×2.27 total after 1–5 picks (it was ×1.5 per pick, ×7.6 after 5).
  - Evolutions are `onlyOnce` legendaries that need their weapon. `requiresUpgrade` can chain one upgrade after another, but none use it right now (any order is allowed).
  - Orbiting Blades check for hits every frame in `OrbitBlades` (with a per-enemy cooldown); checking once per cooldown let fast blades skip past enemies.
  - Aura Fields are made by `AuraFieldSpawner` on the Player; its tuning constants are at the top of that file.
- **Enemies:** touch damage is per enemy (`EnemyChase.contactDamage`, 0 = harmless to touch); `PlayerHealth.contactDamage` is only the fallback. Knockback goes through `EnemyChase.Knockback`.
  - `EnemyChase` extras: `keepAwayDistance` (backs away when closer, used by Darth Vader) and `farSpeedMultiplier` / `farDistance` (faster when far, easing to normal up close, used by Billy).
  - Enemy bullets point the way they fly (`EnemyBullet.Launch`), so bullet art is drawn facing right. Tung and Big Tung shoot `EnemyBullet_Branch`, the Reindeer `EnemyBullet_Carrot`; `EnemyBullet` (the pink orb) is unused for now.
  - Darth Vader's boomerang lightsaber: `LightsaberThrower` (on the prefab, all tuning, including the red aim warning line shown for 1s before each throw) and `ThrownLightsaber` (made in code, no prefab, not pooled: one per Vader, reused; black outline like the bullets).
- **Pickups art:** `Assets/Sprites/xp_gem.png` (purple gem, untinted; bigger gems are just bigger) and `health_pickup.png` (also the Second Wind card icon) were replaced in place, so every reference uses the new art.
- **Bosses** use a **Dynamic** Rigidbody2D (mass 20) with **Exclude Layers = Enemies**: they walk straight through the horde but stop at `WorldMap` walls. Don't make a boss Kinematic (it would ignore walls and walk into the lava). Copy these settings to any new boss. `EnemyCharge` ends a dash early when it hits static scenery (a `WorldMap` wall: anything without a Rigidbody2D that it collides with).
- **Tuning is Inspector values:**
  - Boot → GameManager / Player Stats
  - each world → EnemySpawner (and WorldMap, if it has one). Spawn gaps are 2.15s at the start of survival, 0.72s at the end, never under 0.07s, all ÷ difficulty (cut to ~70% of the original rate after playtesting). World 1 (BrainrotWorld) is gentler: 3s → 1s, never under 0.1s, and its Shooter Fire Rate is 0.5 (Tungs fire half as often)
  - legendary-every-N-levels → Boot → Player Stats → Legendary Every Levels; small-card rules are constants at the top of `UpgradeScreen`
  - enemy prefabs → Health, EnemyChase (speed and touch damage), EnemyShooter, EnemyDrops, EnemyFeedback, BossController

## Recipes
**Give a world a hand-drawn map** (how BrainrotWorld and ChristmasWorld were done):
1. Save the art as PNG in `Assets/Sprites/Worlds/` (Unity can't import .webp; `sips -s format png in.webp --out out.png` converts on macOS). Import as a Sprite, pivot Center, Pixels Per Unit 12–15 so the walkable area is about 70 units across.
2. Trace the walkable edge: load the PNG in a script eval, mark "ground" pixels by colour, march rays outward from the ground's centre (every 0.5°) to the last ground pixel, simplify (Douglas-Peucker, ~2 px) to 60–100 points, and convert to local units: `(px - width/2) / ppu`, `(py - height/2) / ppu` (y up). Draw the outline onto a copy of the image and look at it before using it.
3. In the world scene: delete the `Background` (`InfiniteBackground`) object, add a `WorldMap` GameObject at (0,0) with a SpriteRenderer (the sprite, Order in Layer -1000) and `WorldMap`, and set its `walkableOutline` through a `SerializedObject`. Make sure the `PlayerSpawnPoint` is inside the outline.

**Add a scenery prop** (how Tree_67 and CandyCane were done):
1. Crop the art to its content and import it as a Sprite with a **custom pivot where it touches the ground**. Pixels Per Unit so it's 1.5–2× the Player's height (Player is ~3.5 units tall).
2. Make a prefab in `Assets/Prefabs/Props/`: SpriteRenderer (Order in Layer 0, Sprite Sort Point = Pivot), a small horizontal `CapsuleCollider2D` around the base with Exclude Layers = Enemies, and `WalkBehind`.
3. Add an empty GameObject with `PropScatter` to the world scene and set its Prefab.

## Code rules
- **Domain Reload is off.** Every `static` field must be reset in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method, and static event subscriptions must be removed before being re-added. Existing scripts show the pattern.
- **Enemy bullets are pooled:** use `PrefabPool.Get(prefab, position)` / `PrefabPool.Release(this)`, never `Instantiate` / `Destroy`. Pools reset when a scene unloads. `DamageNumbers` and `DeathBurst` pool themselves.
- Keep the existing **plain-English, beginner-friendly comments**. The team is learning Unity, so explain what changes do and why.
- `Object.GetInstanceID()` is a compile error in this Unity version; use `GetEntityId()`.
- One `MonoBehaviour` per file, with the file named after the class, for anything placed in a scene or prefab.

## Working in the Editor
The project includes the **Unity Pipeline** package (`com.unity.pipeline`), so the `unity` CLI can control the open Editor. Prefer it to hand-editing `.unity` / `.prefab` YAML.

- `unity status`, `unity recompile --project-path "$PWD"`, `unity command script eval --caller plugin --skill unity-cli --project-path "$PWD" '<C#>'`
- Build prefabs with `PrefabUtility.LoadPrefabContents` → edit → `SaveAsPrefabAsset` → `UnloadPrefabContents`. Open other scenes with `EditorSceneManager.OpenScene(path, OpenSceneMode.Additive)`, save, then close.
- The project path contains spaces, so quote it.
- Parameters for an Editor command go after `--`, e.g. `unity command editor set_auto_tick --caller plugin --skill unity-cli --project-path "$PWD" -- --enabled false`.

**Before any recompile, asset edit or scene save:**
1. **Check Play mode is stopped** (`unity command editor status`). Someone may be playtesting. Ask before stopping their session, and never compile during it.
2. **Check `scene.isDirty` before `EditorSceneManager.SaveScene`.** Otherwise you'll save a person's unsaved edits. If it's dirty, stop and ask.

## Testing in Play mode
1. Run `editor set_auto_tick` and `editor.playmode set_run_in_background`, then `editor.playmode start`, then wait for `unity status --until-ready`.
2. Start a run with `GameManager.Instance.StartGame()` in a script eval, then wait for `GameManager.Instance.Phase` to equal `Survival` (`unity command job wait -- --condition '{...}'`).
3. Useful shortcuts, all via reflection:
   - Make the Player tanky: set `PlayerHealth.currentHealth`.
   - Skip to apocalypse: set `GameManager.timeInWorld` to 299.9.
   - Allow escaping again: set `GameManager.nextEscapeTime` to 0.
   - Clear a quiet test area: disable the `EnemySpawner`. Note this also stops the boss spawning.
4. **Wait on game time** (`job wait` on `UnityEngine.Time.time`), not real time. An unfocused Editor runs slower than real time.
5. Close open upgrade screens before escaping. Escape is (correctly) blocked while one is open, and level-up screens can pop up at any time.
6. **Simulated key presses** (`InputSystem.QueueStateEvent`) don't reach the game while the Editor is unfocused, so call the code path directly instead.
7. Check `unity command console get -- --level error`, and take screenshots with `unity command capture game_view -- --source screen --output-path <file>`.
8. When done, stop Play mode and turn `set_run_in_background` and `set_auto_tick` back off.
9. Gotchas:
   - Jump to another world with `GameManager.Instance.EscapeWorld()`, then wait for `CurrentWorldIndex` and `Phase == Survival`.
   - After a game over, restart with `GameOverScreen.Instance.Restart()` (it unfreezes time). Calling `StartGame()` directly leaves `Time.timeScale` at 0.
   - A Player standing still with no attacks dies to the normal spawns in ~15s: make them tanky in the same eval that starts the test.
   - With `PlayerMovementScript` disabled, enemies can shove the Player around. Set the Player's Rigidbody2D to Kinematic to pin them for a test.
   - Put longer C# for `script eval` in a file and pass `"$(cat file.cs)"`; quotes and `;` inside a single-quoted shell string break it.
   - Right after stopping Play mode the Editor reloads and briefly can't be reached: run `unity status --until-ready` before the next command.

## Git
- Commit messages look like `feat: short summary`, with a body listing the changes.
- Don't commit or push unless asked, and work on the branch the team asks for.

## Open work (as of the Christmas World map PR)
- **Placeholders:**
  - World 2 is ChristmasWorld (was MovieWorld): Elf and Reindeer (shoots 2 bullets 30° either side of the Player every 3.6s; was 2.5s, cut ~30% after playtesting) enemies, and the Boss Reindeer (`Boss_Reindeer`: no shooting, charges with `EnemyCharge`: walk, wind up, dash, rest; during the wind-up a red path shows the dash, locking and flashing for the last 35%). Its map is a snow platform floating in space.
  - World 3 is MovieWorld (was World3): Billy (`Enemy_Billy`: chases, very fast from far away, slows near you) and Darth Vader (`Enemy_DarthVader`: 1.4x size, keeps 4–6 units away, 10 touch damage, throws a slow boomerang lightsaber every ~5s). Boss: Super Darth Vader (`Boss_SuperDarthVader`): BossController cycles three saber attacks (fan, ring, spiral, all firing `EnemyBullet_Lightsaber`) every 5s, while a big boomerang lightsaber (LightsaberThrower, red aim line) runs on its own timer. Its map (`movie_map.png`) is a grass island with walk-of-fame star tiles, floating in space. Props: 25 popcorn boxes (`Popcorn` prefab, scattered by a `PropScatter` like Christmas World's candy canes; you walk behind them, enemies walk through).
  - World 4 is FreakyTaxiWorld (was World4): four chasers that never shoot, all equally common from the start: Kaya (`Enemy_Kaya`: slow 1.8, 40 HP, 3 XP), Remy (`Enemy_Remy`: speed 2.8, 10 HP), Mia (`Enemy_Mia`: speed 2.8, 20 HP, 2 XP) and Yukio (`Enemy_Yukio`: very fast 4.5, 8 HP). All do 10 touch damage. Boss: Freaky Taxi (`Boss_FreakyTaxi`: no shooting, 35 touch damage, charges like the Boss Reindeer with `EnemyCharge`, dash speed 16; a golden `BossBuffAura` (radius 7) gives normal enemies inside 1.5x health and a golden tint, undone when they leave or the taxi dies). Still the endless floor.
  - World 5 is a copy of BrainrotWorld with only a different floor colour: no map, no props, and the same Skibidi / Tung / Big Tung.
  - Final arena (`FinalArena`, after World 5): `final_arena_map.png` (fenced floor in a red void) with a WorldMap (outline traced from the floor, then raised 1.25 units so the Player's feet line up with the fence); the spawner has no enemies, just Kevin after 3s. Kevin (`Boss_Kevin`): 1500 HP × World 5's difficulty, 30 touch damage, charges with a red warning path (EnemyCharge) while cycling a ring of 10 and an aimed fan of 3 knives (`EnemyBullet_Knife`, BossController); a normal (dynamic) body so the fence stops him. Small enemies (Kevin's phase 2 onwards) are capped at 5 alive (the arena spawner's Max Alive), and don't spawn at all while his phase-3 shield is up (`EnemySpawner.PauseSmallEnemies`, set by `BossPhases`).
  - FreakyTaxiWorld map is now `freaky_taxi_map.png` (a road square on pink), with 25 traffic cones (`Cone` prefab, PropScatter).
  - `Boss_BigTung` is a purple-tinted Tung. After playtesting it only has the ring attack: 8 bullets in all directions every 19s (about 0.4 bullets a second; enraged every ~13s).
  - Sounds are generated beeps: add real clips via a `SoundManager` in Boot. (Music is real: `Assets/Resources/Music`.)
  - Weapon and ultra art in `Assets/Sprites/AttackSprites` is now drawn by the team (hailstone, icicle, meteor, tornado, poison_cloud); `arrow.png` is unused (it was the charge warning's tip, removed); only `meteor_shadow.png` is still a code-era placeholder.
- **Open design questions:** the escape speedrun (surviving 60s per world and escaping); the floating player health text duplicating the HUD.
- **Still to do:** maps, props, enemies and bosses for Worlds 3–5 (see Recipes); a balance pass from real playtests (Berserk and Reindeer were the latest tweaks); a Windows build; a manual check of the F1 key.
- **Known issues:**
  - Worlds 4–5 have no hand-drawn map yet; they still use the endless floor.
  - Enemy damage, bullet speed and XP don't scale with difficulty; only health, walk speed (capped at 2x, which outruns the base Player) and Tung fire rate do.
