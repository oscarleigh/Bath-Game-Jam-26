# Bath Game Jam 26: notes for AI agents

A 2D top-down bullet-hell roguelite made in Unity by a student team. Read this before changing anything.

## The game
- Spawn in a world and **survive 5 minutes** while enemies swarm. Then **apocalypse**: difficulty grows exponentially and a **boss** appears.
- **Killing the boss gives a legendary upgrade.** Kills drop **XP gems** (5% drop a **heart**, +5 HP instead). Levelling up opens the upgrade picker.
- **Space escapes to the next world** at any time (60s cooldown) and gives **no reward**. The cost of leaving early is missing that world's legendary upgrade.
- 5 worlds, each ×1.4 harder. **Escaping World 5 wins.** Dying shows game over.

These design rules were agreed with the team. Don't change them without asking.

Controls: WASD move, IJKL attack, Space escape, Esc/P pause. Editor-only test keys: F1 skips to apocalypse, U/Y open a small/legendary upgrade screen.

## Stack and layout
- **Unity 6000.6.10f1**, URP 2D, new Input System, TextMeshPro, C#.
- Always play from `Assets/Scenes/Boot.unity`. It holds `GameManager` + `PlayerStats` (`DontDestroyOnLoad`), which load `MainMenu` and the worlds in `Assets/Scenes/Worlds/`. `SampleScene` is an old test scene, not part of the game.
- A world scene only needs: Main Camera, `PlayerSpawnPoint`, `EnemySpawner`, and optionally `Background` (`InfiniteBackground`). Camera follow and a default floor are added at runtime.
- Scripts in `Assets/Scripts/`:
  - root: GameManager, player, camera, screens
  - `Enemies/`: chase, shooter, bullet, spawner, boss
  - `Xp/`: pickups and drops
  - `Feedback/`: effects, sounds, pooling
  - `Upgrades/`: upgrade data and screen
- Prefabs live in `Assets/Prefabs/` (`Enemies/`, `Pickups/`, `Player.prefab`). Upgrade assets live in `Assets/Resources/Upgrades` and `Assets/Resources/LargeUpgrades`. Weapons live in `Assets/Definitions/Attacks`.
- **Screens create themselves** in code, so nothing needs adding to scenes: `UpgradeScreen`, `GameOverScreen` (also victory), `ApocalypseHud`, `GameHud`, `PauseMenu`, `SoundManager`.
- **Events connect things:**
  - `Health.Died` / `Health.Damaged`: drops, effects, boss reward
  - `GameManager`: `WorldEntered`, `PlayerSpawned`, `ApocalypseStarted`, `BossKilled`, `WorldEscaped`, `PlayerDied`, `RunWon`
- **Shared state:**
  - Upgrades persist through the static `RunStats`; health, XP and level through `PlayerStats`.
  - Use `GameManager.IsGameplayActive` for "actually playing": not loading, paused, choosing an upgrade or dead.
  - `GameManager.TotalDifficulty` is world × apocalypse difficulty.
- **Tuning is Inspector values:**
  - Boot → GameManager / Player Stats
  - each world → EnemySpawner
  - enemy prefabs → Health, EnemyChase, EnemyShooter, EnemyDrops, EnemyFeedback, BossController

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

## Git
- Commit messages look like `feat: short summary`, with a body listing the changes.
- Don't commit or push unless asked, and work on the branch the team asks for.

## Open work (as of the first full-loop PR)
- **Placeholders:**
  - Worlds 3–5 are copies of BrainrotWorld with only a different floor colour.
  - `Boss_BigTung` is a purple-tinted Tung.
  - Sounds are generated beeps: add real clips via a `SoundManager` in Boot.
  - There's no music.
- **Open design questions:** the escape speedrun (surviving 60s per world and escaping); escaping World 5 as the win condition; the floating player health text duplicating the HUD.
- **Still to do:** a balance pass from real playtests, a Windows build, and a manual check of the F1 key.
