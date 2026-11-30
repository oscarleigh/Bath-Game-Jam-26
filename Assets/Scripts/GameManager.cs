using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum WorldPhase
{
    None,       // in the menu or loading
    Survival,   // the normal timed phase at the start of a world
    Apocalypse, // after the timer runs out: gets harder the longer you stay
    FinalBoss   // the final arena: just you and Kevin. No timer, no apocalypse, no escape
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scenes")]
    [SerializeField] private string menuScene = "MainMenu";
    [Tooltip("The worlds in order. Escaping the LAST one takes you to the final arena.")]
    [SerializeField] private string[] worldScenes;
    [Tooltip("The final boss arena, after the last world. Killing its boss wins the run. Leave empty to win straight after the last world.")]
    [SerializeField] private string finalArenaScene = "FinalArena";

    [Header("Player")]
    [Tooltip("The Player prefab to spawn in each world.")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Timing")]
    [Tooltip("Seconds of normal survival before apocalypse mode starts (300 = 5 minutes).")]
    [SerializeField] private float survivalDuration = 300f;

    [Header("Apocalypse difficulty")]
    [Tooltip("Difficulty is multiplied by this every Doubling Period. 2 = doubles.")]
    [SerializeField] private float difficultyGrowth = 2f;
    [Tooltip("Seconds it takes for difficulty to grow by Difficulty Growth.")]
    [SerializeField] private float difficultyPeriod = 60f;

    [Header("World difficulty")]
    [Tooltip("Each world is this many times harder than the one before. 1.4 = World 1 x1, World 2 x1.4, World 3 x1.96...")]
    [SerializeField] private float worldDifficultyGrowth = 1.4f;

    [Header("Escape")]
    [SerializeField] private Key escapeKey = Key.Space;
    [Tooltip("Seconds after escaping before the player can escape again. The first escape is always allowed.")]
    [SerializeField] private float escapeCooldown = 60f;

    [Header("Debug")]
    [Tooltip("Shows world, phase, timer and difficulty in the top-left corner during play.")]
    [SerializeField] private bool showDebugOverlay = true;

    [Header("Escape portal animation")]
    [Tooltip("The portal pictures, smallest to biggest. It opens through them in this order and closes in reverse.")]
    [SerializeField] private Sprite[] portalFrames = new Sprite[0];
    [Tooltip("Seconds each portal picture shows while opening or closing.")]
    [SerializeField] private float portalFrameSeconds = 0.08f;
    [Tooltip("Seconds the Player takes to shrink and fade into the portal.")]
    [SerializeField] private float playerVanishSeconds = 0.45f;
    [Tooltip("Seconds the open portal stays after the Player has gone, before closing.")]
    [SerializeField] private float portalHoldSeconds = 0.2f;

    // ---- Things other scripts can read ----
    public WorldPhase Phase { get; private set; } = WorldPhase.None;
    public int CurrentWorldIndex { get; private set; }
    public int WorldCount => worldScenes != null ? worldScenes.Length : 0;

    /// Seconds of actual play this run (pauses while loading or picking upgrades).
    public float RunTime { get; private set; }
    public string CurrentWorldName => InFinalArena ? finalArenaScene
        : worldScenes != null && worldScenes.Length > 0 ? worldScenes[CurrentWorldIndex] : "";

    /// True in the final boss arena (after the last world).
    public bool InFinalArena { get; private set; }

    /// Seconds left before apocalypse starts (0 once it has started).
    public float SurvivalTimeRemaining => Phase == WorldPhase.Survival ? Mathf.Max(0f, survivalDuration - timeInWorld) : 0f;

    /// How far through the survival phase we are: 0 at the start, 1 when apocalypse begins.
    public float SurvivalProgress => Phase == WorldPhase.Survival
        ? Mathf.Clamp01(timeInWorld / Mathf.Max(0.01f, survivalDuration))
        : 1f;

    /// Seconds spent in apocalypse mode in the current world (use this for buffs later).
    public float ApocalypseTime => Phase == WorldPhase.Apocalypse ? timeInWorld - survivalDuration : 0f;

    /// 1 during survival, then grows exponentially during apocalypse.
    /// Spawners can multiply spawn rate / enemy health / damage by this.
    public float DifficultyMultiplier => Phase == WorldPhase.Apocalypse
        ? Mathf.Pow(difficultyGrowth, ApocalypseTime / difficultyPeriod)
        : 1f;

    /// How much harder this world is than World 1 (1 in World 1, then grows each world).
    public float WorldDifficulty => Mathf.Pow(worldDifficultyGrowth, CurrentWorldIndex);

    /// Everything together: the world's difficulty times the apocalypse difficulty.
    /// This is the number the spawner uses.
    public float TotalDifficulty => WorldDifficulty * DifficultyMultiplier;

    /// True in the last world, where escaping wins the game.
    public bool IsFinalWorld => CurrentWorldIndex >= WorldCount - 1;

    /// How many worlds' bosses were beaten this run.
    public int BossesKilled { get; private set; }

    /// Seconds between escapes. Other scripts (e.g. buffs) can change this at runtime.
    public float EscapeCooldown
    {
        get => escapeCooldown;
        set => escapeCooldown = Mathf.Max(0f, value);
    }

    /// Seconds until the player can escape again (0 = ready now).
    public float EscapeCooldownRemaining => Mathf.Max(0f, nextEscapeTime - Time.time);
    public bool CanEscape => IsGameplayActive && !InFinalArena && EscapeCooldownRemaining <= 0f;   // no escaping Kevin

    /// True while the Player is actually playing: in a world, alive, not loading,
    /// not paused, and not choosing an upgrade. Things like escaping and level-up
    /// screens wait for this.
    /// True once Kevin is dead: the run is won, so no more upgrade screens (level-ups
    /// from his XP drop included). Cleared when a new run starts.
    public bool RunOver { get; private set; }

    public bool IsGameplayActive =>
        !isLoading
        && !isEscaping
        && (Phase == WorldPhase.Survival || Phase == WorldPhase.Apocalypse || Phase == WorldPhase.FinalBoss)
        && !(UpgradeScreen.Instance != null && UpgradeScreen.Instance.IsShowing)
        && !(PauseMenu.Instance != null && PauseMenu.Instance.IsPaused);

    /// The Player in the current world (null in the menu).
    public GameObject CurrentPlayer { get; private set; }

    // ---- Events other scripts can listen to ----
    public event Action<int> WorldEntered;        // world index (the Player has already spawned)
    public event Action<GameObject> PlayerSpawned; // e.g. for a camera to start following
    public event Action<int> ApocalypseStarted;   // world index
    public event Action<int, float> WorldEscaped; // world index, seconds spent in apocalypse
    public event Action PlayerDied;
    public event Action RunWon;
    public event Action<int> BossKilled;          // world index

    /// True once this world's boss is dead (resets when a new world loads).
    public bool WorldCleared { get; private set; }

    private bool isLoading;
    private bool isEscaping;   // the portal animation is playing: nothing else happens until the next world loads
    private float timeInWorld;
    private float nextEscapeTime;

    // "Reload Domain" is off in this project's Play Mode settings, so statics
    // survive between play sessions. Clear it each time Play is pressed.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Player stats live on this object. Add it automatically if nobody has yet
        // (add it in the Inspector yourself to change the base stats).
        if (GetComponent<PlayerStats>() == null) gameObject.AddComponent<PlayerStats>();
    }

    private void Start() => ReturnToMenu();

    private void Update()
    {
        if (isLoading || Phase == WorldPhase.None) return;

        timeInWorld += Time.deltaTime;
        RunTime += Time.deltaTime;

        if (Phase == WorldPhase.Survival && timeInWorld >= survivalDuration)
        {
            Phase = WorldPhase.Apocalypse;
            Debug.Log($"Apocalypse started in {CurrentWorldName}");
            ApocalypseStarted?.Invoke(CurrentWorldIndex);
        }

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[escapeKey].wasPressedThisFrame)
        {
            EscapeWorld();
        }

        // Testing shortcut, only inside the Unity Editor (never in a real build):
        // F1 skips the rest of the survival timer, straight to apocalypse and the boss
        if (Application.isEditor && keyboard != null && keyboard.f1Key.wasPressedThisFrame
            && Phase == WorldPhase.Survival && IsGameplayActive)
        {
            Debug.Log("F1: skipping to apocalypse (Editor testing shortcut)");
            timeInWorld = survivalDuration;
        }

        // Testing shortcut, Editor only: Z escapes to the next world straight away,
        // ignoring the escape cooldown (escaping the last world still wins the run)
        if (Application.isEditor && keyboard != null && keyboard.zKey.wasPressedThisFrame && IsGameplayActive)
        {
            Debug.Log("Z: skipping to the next world (Editor testing shortcut)");
            nextEscapeTime = 0f;
            EscapeWorld();
        }
    }

    public void StartGame()
    {
        nextEscapeTime = 0f; // fresh run: escape is available straight away
        RunOver = false;
        RunStats.Reset();    // fresh run: no upgrades yet
        PlayerStats.Instance.ResetForNewRun();
        RunTime = 0f;
        BossesKilled = 0;
        LoadWorld(0);
    }

    /// PlayerHealth calls this when the Player's health hits 0.
    /// Stops the world (timer, spawning, escaping) and shows the game over screen.
    public void OnPlayerDied()
    {
        if (Phase == WorldPhase.None) return; // already over
        Phase = WorldPhase.None;

        Debug.Log($"Game over in {CurrentWorldName} after {RunTime:F0}s");
        PlayerDied?.Invoke();

        // An upgrade screen that opened as the Player died would sit on top of
        // the game over screen and block its buttons, so close it
        CloseUpgradeScreens();

        if (GameOverScreen.Instance != null) GameOverScreen.Instance.ShowGameOver();
    }

    /// BossController calls this when the world's boss dies.
    /// The reward for beating it is a legendary (large) upgrade.
    public void OnBossKilled()
    {
        if (WorldCleared) return;
        WorldCleared = true;
        BossesKilled++;

        Debug.Log($"Boss of {CurrentWorldName} defeated");
        BossKilled?.Invoke(CurrentWorldIndex);

        // No reward if the Player died at the same moment
        if (Phase == WorldPhase.None) return;

        // Killing Kevin in the final arena wins the run (after a moment, so you see him go)
        if (InFinalArena)
        {
            RunOver = true;
            CloseUpgradeScreens();   // in case a level-up screen was already open
            StartCoroutine(WinAfter(1.5f));
            return;
        }
        if (UpgradeScreen.Instance != null) UpgradeScreen.Instance.Show(null, true);
    }

    /// Leave the current world and go to the next one. Called by the escape key,
    /// but also public so a button/portal could call it.
    public void EscapeWorld()
    {
        if (!CanEscape)
        {
            if (!isLoading && Phase != WorldPhase.None)
                Debug.Log($"Escape on cooldown: {EscapeCooldownRemaining:F0}s left");
            return;
        }

        nextEscapeTime = Time.time + escapeCooldown;

        Debug.Log($"Escaped {CurrentWorldName} after {ApocalypseTime:F1}s of apocalypse");
        WorldEscaped?.Invoke(CurrentWorldIndex, ApocalypseTime);

        // Escaping gives no reward: upgrades come from levelling up, and the
        // legendary upgrade only from killing a world's boss.
        // Play the portal animation first, then move on.
        StartCoroutine(EscapeThroughPortal());
    }

    // The escape animation: a portal opens on the Player, the Player shrinks and
    // fades into it, the portal closes, then the next world loads (or, from the
    // last world, the run is won). The Player can't be hurt, move or attack
    // while it plays, and nothing else (pausing, level-ups, escaping) can start.
    private IEnumerator EscapeThroughPortal()
    {
        isEscaping = true;
        GameObject player = CurrentPlayer;
        SpriteRenderer portal = null;

        if (player != null)
        {
            // Freeze the Player and make them safe
            var movement = player.GetComponent<PlayerMovementScript>();
            if (movement != null) movement.enabled = false;
            var attack = player.GetComponent<PlayerAttack>();
            if (attack != null) attack.enabled = false;
            var health = player.GetComponent<PlayerHealth>();
            if (health != null) health.Untouchable = true;

            // Open the portal on the Player (drawn just behind them)
            if (portalFrames != null && portalFrames.Length > 0)
            {
                portal = new GameObject("EscapePortal").AddComponent<SpriteRenderer>();
                portal.transform.position = player.transform.position;
                portal.sortingOrder = 4;   // the Player is 5, so they stand in front of it
                foreach (Sprite frame in portalFrames)
                {
                    portal.sprite = frame;
                    yield return new WaitForSeconds(portalFrameSeconds);
                }
            }

            // Shrink and fade the Player into the portal
            Vector3 startScale = player.transform.localScale;
            SpriteRenderer[] sprites = player.GetComponentsInChildren<SpriteRenderer>();
            float t = 0f;
            while (t < 1f && player != null)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, playerVanishSeconds);
                float k = 1f - Mathf.Clamp01(t);
                player.transform.localScale = startScale * k;
                foreach (SpriteRenderer sr in sprites)
                {
                    if (sr == null) continue;
                    Color c = sr.color;
                    c.a = k;
                    sr.color = c;
                }
                // Spin the portal a little while it swallows the Player
                if (portal != null) portal.transform.Rotate(0f, 0f, -120f * Time.deltaTime);
                yield return null;
            }
            if (player != null) player.SetActive(false);

            yield return new WaitForSeconds(portalHoldSeconds);

            // Close the portal: the same pictures in reverse
            if (portal != null)
            {
                for (int i = portalFrames.Length - 1; i >= 0; i--)
                {
                    portal.sprite = portalFrames[i];
                    yield return new WaitForSeconds(portalFrameSeconds);
                }
                Destroy(portal.gameObject);
            }
        }

        // Escaping the last world takes you to the final arena (or wins, if there isn't one)
        if (IsFinalWorld)
        {
            if (string.IsNullOrEmpty(finalArenaScene)) { isEscaping = false; WinGame(); }
            else LoadFinalArena();
        }
        else LoadWorld(CurrentWorldIndex + 1);   // the new world spawns a fresh Player
    }

    // The final arena: no normal enemies, no timer, no apocalypse and no escape.
    // The arena's EnemySpawner brings in Kevin; killing him wins (see OnBossKilled).
    private void LoadFinalArena()
    {
        Phase = WorldPhase.None;
        isEscaping = false;
        CloseUpgradeScreens();
        InFinalArena = true;
        WorldCleared = false;
        StartCoroutine(LoadSceneRoutine(finalArenaScene, true));
    }

    private IEnumerator WinAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (Phase != WorldPhase.None) WinGame();   // (unless the Player died in the meantime)
    }

    /// The Player beat the final boss. Stops everything and shows the victory screen.
    private void WinGame()
    {
        Phase = WorldPhase.None;
        Debug.Log($"Run won in {RunTime:F0}s, {BossesKilled} of {WorldCount} bosses beaten");
        RunWon?.Invoke();

        if (GameOverScreen.Instance != null) GameOverScreen.Instance.ShowVictory();
    }

    public void ReturnToMenu()
    {
        isEscaping = false;
        InFinalArena = false;
        Phase = WorldPhase.None;
        CloseUpgradeScreens();
        StartCoroutine(LoadSceneRoutine(menuScene, false));
    }

    private void LoadWorld(int worldIndex)
    {
        if (worldScenes == null || worldScenes.Length == 0)
        {
            Debug.LogError("GameManager has no world scenes set.");
            return;
        }
        Phase = WorldPhase.None;
        isEscaping = false;
        InFinalArena = false;
        CloseUpgradeScreens(); // never carry an open upgrade screen into a new world or run
        CurrentWorldIndex = worldIndex;
        WorldCleared = false;
        StartCoroutine(LoadSceneRoutine(worldScenes[worldIndex], true));
    }

    // Closes any upgrade screen (and any waiting to show) without giving an upgrade
    private void CloseUpgradeScreens()
    {
        if (UpgradeScreen.Instance != null) UpgradeScreen.Instance.CloseWithoutPicking();
    }

    private IEnumerator LoadSceneRoutine(string sceneName, bool isWorld)
    {
        isLoading = true;

        var load = SceneManager.LoadSceneAsync(sceneName);
        while (!load.isDone) yield return null;

        timeInWorld = 0f;
        isLoading = false;

        if (isWorld)
        {
            SpawnPlayer();
            Phase = InFinalArena ? WorldPhase.FinalBoss : WorldPhase.Survival;
            Debug.Log($"Entered {sceneName}");
            WorldEntered?.Invoke(CurrentWorldIndex);
        }
    }

    private void SpawnPlayer()
    {
        PlayerStats.Instance.OnEnterWorld();

        // Someone left a Player in the world scene: use that one instead of spawning a second
        var existing = FindAnyObjectByType<PlayerMovementScript>();
        if (existing != null)
        {
            Debug.LogWarning($"{CurrentWorldName} already has a Player in it. Remove it and let GameManager spawn one.");
            CurrentPlayer = existing.gameObject;
        }
        else if (playerPrefab == null)
        {
            Debug.LogError("GameManager has no Player Prefab set, so no Player was spawned.");
            CurrentPlayer = null;
            return;
        }
        else
        {
            var spawnPoint = FindAnyObjectByType<PlayerSpawnPoint>();
            Vector3 position = spawnPoint != null ? spawnPoint.transform.position : Vector3.zero;
            if (spawnPoint == null) Debug.LogWarning($"{CurrentWorldName} has no PlayerSpawnPoint, spawning at (0, 0).");

            CurrentPlayer = Instantiate(playerPrefab, position, Quaternion.identity);
            CurrentPlayer.name = playerPrefab.name;
        }

        SetUpCamera();
        SetUpBackground();
        PlayerSpawned?.Invoke(CurrentPlayer);
    }

    // Makes the world's Main Camera follow the Player. Adds a CameraFollow to it
    // if the world scene doesn't already have one set up.
    private void SetUpCamera()
    {
        Camera cam = Camera.main; // the camera tagged "MainCamera" in this scene
        if (cam == null)
        {
            Debug.LogWarning($"{CurrentWorldName} has no camera tagged MainCamera, so nothing follows the Player.");
            return;
        }

        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.SetTarget(CurrentPlayer.transform);
    }

    // Gives the world an endless floor, unless the world scene already has its own,
    // or has a WorldMap (a hand-drawn map is the floor)
    private void SetUpBackground()
    {
        if (FindAnyObjectByType<InfiniteBackground>() != null) return;
        if (FindAnyObjectByType<WorldMap>() != null) return;
        new GameObject("Background").AddComponent<InfiniteBackground>();
    }

    private void OnGUI()
    {
        if (!showDebugOverlay || Phase == WorldPhase.None) return;

        string world = $"World {CurrentWorldIndex + 1} of {WorldCount}: {CurrentWorldName}  (difficulty x{TotalDifficulty:F2})";
        string text = Phase == WorldPhase.Survival
            ? $"{world}\nSurvival: {SurvivalTimeRemaining:F0}s until apocalypse"
            : $"{world}\nAPOCALYPSE: {ApocalypseTime:F0}s";
        string escape = CanEscape ? (IsFinalWorld ? "[Space] escape to the final boss" : "[Space] escape to next world")
            : EscapeCooldownRemaining > 0f ? $"Escape ready in {EscapeCooldownRemaining:F0}s"
            : ""; // e.g. while choosing an upgrade
        PlayerStats stats = PlayerStats.Instance;
        string xp = stats != null ? $"Level {stats.Level}   XP {stats.Xp} / {stats.XpToNextLevel}" : "";
        string boss = WorldCleared ? "Boss defeated!" : "";
        GUI.Label(new Rect(10, 10, 600, 100), text + "\n" + escape + "\n" + xp + "\n" + boss);
    }
}
