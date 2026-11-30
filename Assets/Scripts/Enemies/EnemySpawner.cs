using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// One kind of enemy the spawner can create
[Serializable]
public class EnemySpawnEntry
{
    public GameObject prefab;
    [Tooltip("How likely this enemy is compared to the others. 3 vs 1 = three times as common.")]
    [Min(0f)] public float weight = 1f;
    [Tooltip("Seconds into the world before this enemy starts appearing.")]
    [Min(0f)] public float appearsAfter = 0f;
}

// Keeps creating enemies in a ring just outside the screen, around the Player.
// In a world with a WorldMap, enemies only appear on the ground, never in the lava.
//
// Put ONE of these in each world scene (an empty GameObject with this component)
// and fill in its Enemies list, so every world can have its own enemies.
//
// How the pace works:
//   - Survival: spawns get gradually faster, from Start Interval to Survival End Interval
//   - Apocalypse: GameManager's difficulty number grows exponentially. Spawns
//     come that many times faster, and new enemies get tougher.
//   - Later worlds: everything above is multiplied by the world's difficulty
//     (GameManager's World Difficulty Growth), and the boss gets more health.
//
// Testing shortcut (Unity Editor only): T spawns one of every enemy in this
// world's Enemies list just in front of the Player, in the direction they last walked.
public class EnemySpawner : MonoBehaviour
{
    [Header("Enemies")]
    public List<EnemySpawnEntry> enemies = new List<EnemySpawnEntry>();

    [Header("Spawn rate")]
    [Tooltip("Seconds between spawns when the world starts.")]
    public float startInterval = 1.5f;
    [Tooltip("Seconds between spawns when the survival timer runs out.")]
    public float survivalEndInterval = 0.5f;
    [Tooltip("Never spawn faster than this, however hard it gets.")]
    public float minInterval = 0.05f;
    [Tooltip("Stop spawning while this many enemies are alive (stops the game slowing down).")]
    public int maxAlive = 200;

    [Header("Boss")]
    [Tooltip("Appears once. Leave empty for no boss.")]
    public GameObject bossPrefab;
    [Tooltip("Seconds into the world before the boss appears. 0 = the moment apocalypse starts. " +
             "It always appears by apocalypse at the latest. The HUD counts down to it.")]
    [Min(0f)] public float bossAppearsAfter = 0f;

    [Header("Where")]
    [Tooltip("How far beyond the edge of the screen enemies appear.")]
    public float spawnMargin = 2f;

    [Header("How much the difficulty (world x apocalypse) affects new enemies")]
    [Tooltip("1 = health is multiplied by the full difficulty, 0 = health never changes.")]
    public float healthScaling = 1f;
    [Tooltip("How much faster enemies walk per extra point of difficulty.")]
    public float speedScaling = 0.15f;
    [Tooltip("Enemies never walk faster than this many times their normal speed.")]
    public float maxSpeedMultiplier = 2f;
    [Tooltip("How much faster shooters fire per extra point of difficulty.")]
    public float fireRateScaling = 0.5f;

    [Header("This world only")]
    [Tooltip("Shooting enemies in this world fire this many times as often, before difficulty. 0.5 = half as often. " +
             "Lets one world have gentler (or nastier) shooters without changing the enemy prefab.")]
    public float shooterFireRate = 1f;

    float timeInWorld;  // seconds since this world started (only counts while playing)

    // The spawner in the world that's loaded right now (the HUD reads the boss countdown from it)
    public static EnemySpawner Current { get; private set; }

    /// While true, no normal enemies spawn (the boss still can). Kevin sets this
    /// while his shield is up, so it's just you against the summoned bosses.
    public bool PauseSmallEnemies { get; set; }

    // Domain Reload is off, so statics must be reset by hand (see CLAUDE.md)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Current = null;

    void Awake() { Current = this; }
    void OnDestroy() { if (Current == this) Current = null; }

    /// Seconds until the boss appears, or -1 if it already has (or this world has no boss).
    public float BossSecondsLeft
    {
        get
        {
            if (bossSpawned || bossPrefab == null) return -1f;
            GameManager gm = GameManager.Instance;
            // (the final arena has no apocalypse, so only the boss's own time counts there)
            float untilApocalypse = gm != null && gm.InFinalArena ? float.MaxValue : gm != null ? gm.SurvivalTimeRemaining : 0f;
            if (bossAppearsAfter <= 0f) return untilApocalypse;
            return Mathf.Min(untilApocalypse, Mathf.Max(0f, bossAppearsAfter - timeInWorld));
        }
    }
    float spawnTimer;   // counts down to the next spawn
    bool bossSpawned;
    readonly List<Health> alive = new List<Health>();
    Vector2 playerFacing = Vector2.right; // the way the Player last walked (for the T test key)

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.Phase != WorldPhase.Survival && gm.Phase != WorldPhase.Apocalypse && gm.Phase != WorldPhase.FinalBoss) return;

        Transform player = PlayerLocator.Find();
        if (player == null) return; // no Player (or they died): stop spawning

        TestSpawnAll(player, gm.TotalDifficulty);

        // Testing shortcut, Editor only: F3 brings in this world's boss right now,
        // a few units in front of the Player. It counts as the world's boss, so the
        // timed one won't come as well. Press again for another.
        Keyboard f3Keyboard = Keyboard.current;
        if (Application.isEditor && f3Keyboard != null && f3Keyboard.f3Key.wasPressedThisFrame && bossPrefab != null)
        {
            Debug.Log("F3: spawning the boss (Editor testing shortcut)");
            bossSpawned = true;
            SpawnBoss(player.position + (Vector3)(playerFacing * 6f), gm);
        }

        timeInWorld += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        // Bring in the boss (only once per world): at its time, or when apocalypse
        // starts, whichever comes first
        bool bossTime = bossAppearsAfter > 0f && timeInWorld >= bossAppearsAfter;
        if (!bossSpawned && (bossTime || gm.Phase == WorldPhase.Apocalypse))
        {
            bossSpawned = true;
            if (bossPrefab != null)
            {
                // Work out where it goes BEFORE creating it. (Creating it on the Player and
                // moving it after left its hitbox on the Player for a frame: a free hit.)
                Vector3 spot = BossSpawnPosition(player.position, bossPrefab);
                GameObject boss = Instantiate(bossPrefab, spot, Quaternion.identity);
                boss.name = bossPrefab.name;

                // Later worlds' bosses are tougher
                Health bossHealth = boss.GetComponent<Health>();
                if (bossHealth != null)
                    bossHealth.SetMaxHealth(Mathf.RoundToInt(bossHealth.maxHealth * gm.WorldDifficulty));
            }
        }

        // If spawns are faster than the frame rate, several can be due in one
        // frame. The cap of 10 stops a huge burst after a lag spike.
        int spawnedThisFrame = 0;
        while (spawnTimer <= 0f && spawnedThisFrame < 10)
        {
            spawnTimer += CurrentInterval(gm);
            spawnedThisFrame++;

            alive.RemoveAll(h => h == null); // forget enemies that have been destroyed
            if (alive.Count >= maxAlive) continue;
            if (PauseSmallEnemies) continue;

            SpawnOne(player.position, gm.TotalDifficulty);
        }
    }

    // Seconds until the next spawn, right now
    float CurrentInterval(GameManager gm)
    {
        float survivalInterval = Mathf.Lerp(startInterval, survivalEndInterval, gm.SurvivalProgress);
        return Mathf.Max(minInterval, survivalInterval / gm.TotalDifficulty);
    }

    void SpawnOne(Vector3 playerPosition, float difficulty)
    {
        GameObject prefab = PickEnemy();
        if (prefab == null) return;
        SpawnAt(prefab, SpawnPosition(playerPosition), difficulty);
    }

    // Creates the world's boss. Later worlds' bosses are tougher.
    void SpawnBoss(Vector3 position, GameManager gm)
    {
        if (bossPrefab == null) return;
        GameObject boss = Instantiate(bossPrefab, position, Quaternion.identity);
        boss.name = bossPrefab.name;

        Health bossHealth = boss.GetComponent<Health>();
        if (bossHealth != null)
            bossHealth.SetMaxHealth(Mathf.RoundToInt(bossHealth.maxHealth * gm.WorldDifficulty));
    }

    // Creates one enemy at a position and makes it as tough as the difficulty says
    void SpawnAt(GameObject prefab, Vector3 position, float difficulty)
    {
        GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
        enemy.name = prefab.name;

        // Make it tougher based on the difficulty (difficulty 1 = no change)
        float extra = difficulty - 1f;

        Health health = enemy.GetComponent<Health>();
        if (health != null)
        {
            health.SetMaxHealth(Mathf.RoundToInt(health.maxHealth * (1f + extra * healthScaling)));
            alive.Add(health);
        }

        EnemyChase chase = enemy.GetComponent<EnemyChase>();
        if (chase != null)
            chase.moveSpeed *= Mathf.Min(maxSpeedMultiplier, 1f + extra * speedScaling);

        EnemyShooter shooter = enemy.GetComponent<EnemyShooter>();
        if (shooter != null)
            shooter.FireRateMultiplier = shooterFireRate * (1f + extra * fireRateScaling);
    }

    // Testing only: press T in the Unity Editor to spawn one of every enemy in this
    // world's Enemies list, in a row in front of the Player. They're made just as
    // tough as normal spawns would be right now. (The boss isn't included.)
    void TestSpawnAll(Transform player, float difficulty)
    {
        if (!Application.isEditor) return;

        // Remember which way the Player last walked, so "in front" still works when they stop
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null && body.linearVelocity.sqrMagnitude > 0.01f)
            playerFacing = body.linearVelocity.normalized;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.tKey.wasPressedThisFrame) return;

        // Line them up side by side, 4 units in front of the Player, 2 units apart
        List<GameObject> prefabs = new List<GameObject>();
        foreach (EnemySpawnEntry entry in enemies)
            if (entry.prefab != null && !prefabs.Contains(entry.prefab)) prefabs.Add(entry.prefab);
        if (prefabs.Count == 0)
        {
            Debug.LogWarning("T test key: this world's EnemySpawner has no enemies in its list.");
            return;
        }

        Vector2 sideways = new Vector2(-playerFacing.y, playerFacing.x);
        for (int i = 0; i < prefabs.Count; i++)
        {
            float across = (i - (prefabs.Count - 1) / 2f) * 2f;
            Vector2 spot = (Vector2)player.position + playerFacing * 4f + sideways * across;
            SpawnAt(prefabs[i], spot, difficulty);
        }
    }

    // Picks a random enemy from the list, using the weights.
    // Imagine each enemy gets a slice of a line as long as its weight,
    // then we drop a pin at a random point on the whole line.
    /// Adds more kinds of enemy to spawn from now on (Kevin's phase 2).
    /// They can appear straight away and are as common as each other.
    public void AddEnemies(IEnumerable<GameObject> prefabs)
    {
        foreach (GameObject prefab in prefabs)
        {
            if (prefab == null || enemies.Exists(e => e.prefab == prefab)) continue;
            enemies.Add(new EnemySpawnEntry { prefab = prefab, weight = 1f, appearsAfter = 0f });
        }
    }

    /// Brings in another boss as a minion (Kevin's phase 3): just off screen, as tough
    /// as this world's boss would be x healthMultiplier. It won't take over the boss
    /// health bar and killing it doesn't count as beating the world's boss.
    public Health SpawnSummonedBoss(GameObject prefab, float healthMultiplier)
    {
        Transform player = PlayerLocator.Find();
        GameManager gm = GameManager.Instance;
        if (prefab == null || player == null || gm == null) return null;

        GameObject boss = Instantiate(prefab, BossSpawnPosition(player.position, prefab), Quaternion.identity);
        boss.name = prefab.name + " (summoned)";
        BossController controller = boss.GetComponent<BossController>();
        if (controller != null) controller.summoned = true;

        Health health = boss.GetComponent<Health>();
        if (health != null) health.SetMaxHealth(Mathf.RoundToInt(health.maxHealth * gm.WorldDifficulty * healthMultiplier));
        return health;
    }

    GameObject PickEnemy()
    {
        float totalWeight = 0f;
        foreach (EnemySpawnEntry entry in enemies)
            if (IsAvailable(entry)) totalWeight += entry.weight;
        if (totalWeight <= 0f) return null;

        float pin = UnityEngine.Random.Range(0f, totalWeight);
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (!IsAvailable(entry)) continue;
            pin -= entry.weight;
            if (pin <= 0f) return entry.prefab;
        }
        return null;
    }

    bool IsAvailable(EnemySpawnEntry entry)
    {
        return entry.prefab != null && entry.weight > 0f && timeInWorld >= entry.appearsAfter;
    }

    // Bosses appear just past the EDGE of the screen (not the corners, like normal
    // enemies), pushed out by their own size, so they walk into view within a second
    // or two whichever side they come from. Big or slow bosses would otherwise take
    // ages to arrive while their health bar is already showing.
    Vector3 BossSpawnPosition(Vector3 playerPosition, GameObject boss)   // boss = the prefab
    {
        Camera cam = Camera.main;
        if (cam == null) return SpawnPosition(playerPosition);

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        // How far the boss's picture reaches from its centre
        float bossReach = 1f;
        SpriteRenderer sprite = boss.GetComponent<SpriteRenderer>();
        if (sprite != null && sprite.sprite != null)
        {
            Vector3 extents = Vector3.Scale(sprite.sprite.bounds.extents, boss.transform.localScale);
            bossReach = Mathf.Max(extents.x, extents.y);
        }

        WorldMap map = WorldMap.Current;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            // Distance from the middle of the screen to its edge in this direction
            float toEdgeX = Mathf.Abs(direction.x) > 0.001f ? halfWidth / Mathf.Abs(direction.x) : float.MaxValue;
            float toEdgeY = Mathf.Abs(direction.y) > 0.001f ? halfHeight / Mathf.Abs(direction.y) : float.MaxValue;
            float distance = Mathf.Min(toEdgeX, toEdgeY) + bossReach + 0.5f;

            Vector3 spot = playerPosition + (Vector3)(direction * distance);
            if (map == null || map.IsWalkable(spot, map.SpawnDistanceFromWall)) return spot;
        }
        // Nowhere on the ground at the screen's edge (a small arena, like Kevin's):
        // use the spot on the ground furthest from the Player
        if (map != null)
        {
            Vector3 best = map.RandomWalkablePoint();
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector3 spot = map.RandomWalkablePoint();
                if ((spot - playerPosition).sqrMagnitude > (best - playerPosition).sqrMagnitude) best = spot;
            }
            return best;
        }
        return SpawnPosition(playerPosition);
    }

    // A random point on a circle just bigger than the screen, centred on the Player
    Vector3 SpawnPosition(Vector3 playerPosition)
    {
        float radius = 12f; // fallback if there's no camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            // Half the screen's diagonal = distance from the centre to a corner
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            radius = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight);
        }
        radius += spawnMargin;

        // A world with a hand-drawn map has lava around the edge. Try a few
        // random spots on the circle and keep the first one that's on the ground.
        WorldMap map = WorldMap.Current;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 spot = playerPosition + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            if (map == null || map.IsWalkable(spot, map.SpawnDistanceFromWall)) return spot;
        }

        // The Player is so close to the lava that the whole circle is lava:
        // spawn somewhere else on the map instead
        return map.RandomWalkablePoint();
    }
}
