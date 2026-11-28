using UnityEngine;

// Scatters copies of a prefab (like trees) at random spots on the world's
// hand-drawn map. It happens every time the world loads, so each visit has a
// different layout.
//
// Put this on an empty GameObject in a world scene that has a WorldMap, and set
// Prefab to the thing to scatter (e.g. Prefabs/Props/Tree_67).
//
// The spots are always:
//   - on the ground (never in the lava), and Distance From Wall away from it
//   - at least Min Spacing apart, so they don't clump together
//   - away from the PlayerSpawnPoint, so the Player never starts inside one
//
// Anything with a collider on the prefab (like the tree trunk) blocks the
// Player, because they use 2D physics. Enemies and bosses walk straight
// through it: the tree's collider has Exclude Layers = Enemies, so hiding
// behind a tree doesn't get them stuck.
public class PropScatter : MonoBehaviour
{
    [Tooltip("What to scatter, e.g. the Tree_67 prefab.")]
    public GameObject prefab;

    [Tooltip("How many to place. Fewer may appear if the map runs out of room.")]
    [Min(0)] public int count = 30;

    [Tooltip("Never closer than this to each other, in world units.")]
    [Min(0f)] public float minSpacing = 6f;

    [Tooltip("Keep this much empty ground around the PlayerSpawnPoint.")]
    [Min(0f)] public float clearAroundSpawn = 6f;

    [Tooltip("Never closer than this to the lava wall.")]
    [Min(0f)] public float distanceFromWall = 2f;

    [Tooltip("Each copy gets a random size between these two (1 = the prefab's own size).")]
    public Vector2 sizeRange = new Vector2(0.9f, 1.15f);

    // Awake runs before the Player and enemies spawn, so the props are already
    // there when they arrive. (WorldMap's Awake runs even earlier, so
    // WorldMap.Current is ready.)
    void Awake()
    {
        Scatter();
    }

    void Scatter()
    {
        WorldMap map = WorldMap.Current;
        if (prefab == null || map == null)
        {
            Debug.LogWarning($"{name}: PropScatter needs a Prefab and a WorldMap in the scene, so nothing was placed.");
            return;
        }

        PlayerSpawnPoint spawnPoint = FindAnyObjectByType<PlayerSpawnPoint>();
        Vector2 spawn = spawnPoint != null ? (Vector2)spawnPoint.transform.position : Vector2.zero;

        Bounds area = map.Bounds;
        Vector2[] placed = new Vector2[count];
        int placedCount = 0;

        // Try random spots until we have enough, giving up after lots of tries
        // (a small map might not fit them all)
        for (int attempt = 0; attempt < count * 50 && placedCount < count; attempt++)
        {
            Vector2 spot = new Vector2(Random.Range(area.min.x, area.max.x), Random.Range(area.min.y, area.max.y));

            if (!map.IsWalkable(spot, distanceFromWall)) continue;
            if (Vector2.Distance(spot, spawn) < clearAroundSpawn) continue;
            if (TooCloseToOthers(spot, placed, placedCount)) continue;

            GameObject prop = Instantiate(prefab, spot, Quaternion.identity, transform);
            prop.transform.localScale *= Random.Range(sizeRange.x, sizeRange.y);
            placed[placedCount++] = spot;
        }

        if (placedCount < count)
            Debug.Log($"{name}: only room for {placedCount} of {count} {prefab.name}s.");
    }

    bool TooCloseToOthers(Vector2 spot, Vector2[] placed, int placedCount)
    {
        for (int i = 0; i < placedCount; i++)
            if (Vector2.Distance(spot, placed[i]) < minSpacing) return true;
        return false;
    }
}
