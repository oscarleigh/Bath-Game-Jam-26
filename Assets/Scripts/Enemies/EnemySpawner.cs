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
// Testing shortcut (Unity Editor only): T spawns a Tung just in front of the
// Player, in the direction they last walked.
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
    [Tooltip("Appears once, the moment apocalypse mode starts. Leave empty for no boss.")]
    public GameObject bossPrefab;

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

    float timeInWorld;  // seconds since this world started (only counts while playing)
    float spawnTimer;   // counts down to the next spawn
    bool bossSpawned;
    readonly List<Health> alive = new List<Health>();
    Vector2 playerFacing = Vector2.right; // the way the Player last walked (for the T test key)

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.Phase != WorldPhase.Survival && gm.Phase != WorldPhase.Apocalypse) return;

        Transform player = PlayerLocator.Find();
        if (player == null) return; // no Player (or they died): stop spawning

        TestSpawnTung(player, gm.TotalDifficulty);

        timeInWorld += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        // The first frame of apocalypse: bring in the boss (only once per world)
        if (!bossSpawned && gm.Phase == WorldPhase.Apocalypse)
        {
            bossSpawned = true;
            if (bossPrefab != null)
            {
                GameObject boss = Instantiate(bossPrefab, SpawnPosition(player.position), Quaternion.identity);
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
            shooter.FireRateMultiplier = 1f + extra * fireRateScaling;
    }

    // Testing only: press T in the Unity Editor to spawn a Tung in front of the Player.
    // It's made just as tough as a normal Tung would be right now.
    void TestSpawnTung(Transform player, float difficulty)
    {
        if (!Application.isEditor) return;

        // Remember which way the Player last walked, so "in front" still works when they stop
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null && body.linearVelocity.sqrMagnitude > 0.01f)
            playerFacing = body.linearVelocity.normalized;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.tKey.wasPressedThisFrame) return;

        // Find the Tung in this world's Enemies list
        GameObject tung = null;
        foreach (EnemySpawnEntry entry in enemies)
            if (entry.prefab != null && entry.prefab.name.Contains("Tung")) tung = entry.prefab;
        if (tung == null)
        {
            Debug.LogWarning("T test key: this world's EnemySpawner has no Tung in its Enemies list.");
            return;
        }

        SpawnAt(tung, player.position + (Vector3)(playerFacing * 3f), difficulty);
    }

    // Picks a random enemy from the list, using the weights.
    // Imagine each enemy gets a slice of a line as long as its weight,
    // then we drop a pin at a random point on the whole line.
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
