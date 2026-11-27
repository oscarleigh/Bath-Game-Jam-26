using UnityEngine;

// A hand-drawn map for a world: one big picture for the floor, plus an invisible
// wall around the edge of the safe ground so nobody can walk into the lava.
//
// How it works:
//   - The SpriteRenderer on this object draws the map picture.
//   - Walkable Outline is a list of points that trace the edge of the ground.
//     When the world starts, they're turned into an EdgeCollider2D: a chain of
//     thin physics walls joined into a loop. The Player and enemies use 2D
//     physics, so they bump into it just like any other wall.
//   - Other scripts ask WorldMap.Current about the map:
//       CameraFollow stops scrolling at the edge of the picture,
//       EnemySpawner only spawns enemies on the ground, not in the lava,
//       GameManager skips the endless floor, because the map is the floor.
//   A world without a WorldMap works as before (endless floor, no walls).
//
// To see the outline: select this object in a world scene. It's drawn in
// yellow in the Scene view.
// To make the whole map bigger or smaller: change this object's Scale, NOT the
// picture's Pixels Per Unit. Scale resizes the picture and the walls together.
//
// [DefaultExecutionOrder(-100)] makes Awake run before other scripts, so
// WorldMap.Current is ready by the time anything asks for it.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(SpriteRenderer))]
public class WorldMap : MonoBehaviour
{
    [Tooltip("How thick the lava wall is, in world units. Thicker walls are harder to squeeze through in a big crowd.")]
    [SerializeField] private float wallThickness = 0.5f;

    [Tooltip("Enemies never spawn closer than this to the lava wall, so they don't appear half inside it.")]
    [SerializeField] private float spawnDistanceFromWall = 1.5f;

    [Tooltip("The edge of the safe ground, going round in a loop. Positions are relative to this object, before Scale.")]
    [SerializeField] private Vector2[] walkableOutline = new Vector2[0];

    // The map in the world that's loaded right now (null in worlds without one)
    public static WorldMap Current { get; private set; }

    private SpriteRenderer spriteRenderer;

    // Domain Reload is off, so statics must be reset by hand (see CLAUDE.md)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;

    private void Awake()
    {
        Current = this;
        spriteRenderer = GetComponent<SpriteRenderer>();
        BuildLavaWall();
    }

    private void OnDestroy()
    {
        // The world is unloading: forget this map so the next world starts clean
        if (Current == this) Current = null;
    }

    // The rectangle the map picture covers, in world units. The camera stays inside it.
    public Bounds Bounds => spriteRenderer.bounds;

    // Turns the outline points into one closed loop of physics walls
    private void BuildLavaWall()
    {
        if (walkableOutline.Length < 3)
        {
            Debug.LogWarning($"{name} has no Walkable Outline, so there are no lava walls.");
            return;
        }

        var wall = gameObject.AddComponent<EdgeCollider2D>();

        // An EdgeCollider2D is a line, not a loop, so repeat the first point at
        // the end to close it
        var points = new Vector2[walkableOutline.Length + 1];
        walkableOutline.CopyTo(points, 0);
        points[points.Length - 1] = walkableOutline[0];
        wall.points = points;

        // edgeRadius makes the line thick, so fast or crowded objects can't slip through
        wall.edgeRadius = wallThickness / 2f;
    }

    /// True if a point is on the safe ground and at least `distanceFromWall` away from the lava.
    public bool IsWalkable(Vector2 worldPoint, float distanceFromWall = 0f)
    {
        if (walkableOutline.Length < 3) return true; // no outline: everywhere is fine

        // Work in the map's own space, so the outline doesn't need converting
        Vector2 point = transform.InverseTransformPoint(worldPoint);
        if (!InsideOutline(point)) return false;
        if (distanceFromWall <= 0f) return true;

        // Turn the distance into the map's own space too (in case it's scaled)
        float scale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        return DistanceToOutline(point) >= distanceFromWall / scale;
    }

    /// A random spot on the ground, safely away from the lava wall. EnemySpawner
    /// uses this when every spot just off screen would be in the lava.
    public Vector2 RandomWalkablePoint()
    {
        Bounds area = Bounds;
        for (int attempt = 0; attempt < 50; attempt++)
        {
            var point = new Vector2(Random.Range(area.min.x, area.max.x), Random.Range(area.min.y, area.max.y));
            if (IsWalkable(point, spawnDistanceFromWall)) return point;
        }
        return transform.position; // very unlikely: fall back to the middle of the map
    }

    /// The gap EnemySpawner should leave between new enemies and the wall
    public float SpawnDistanceFromWall => spawnDistanceFromWall;

    // The classic "is a point inside a shape" trick: draw a line from the point
    // out to the right, and count how many edges of the shape it crosses.
    // An odd number of crossings means the point is inside.
    private bool InsideOutline(Vector2 point)
    {
        bool inside = false;
        for (int i = 0, j = walkableOutline.Length - 1; i < walkableOutline.Length; j = i++)
        {
            Vector2 a = walkableOutline[i];
            Vector2 b = walkableOutline[j];
            bool crossesHeight = (a.y > point.y) != (b.y > point.y);
            if (crossesHeight && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }

    // How far a point is from the nearest edge of the outline
    private float DistanceToOutline(Vector2 point)
    {
        float nearest = float.MaxValue;
        for (int i = 0, j = walkableOutline.Length - 1; i < walkableOutline.Length; j = i++)
        {
            Vector2 a = walkableOutline[j];
            Vector2 b = walkableOutline[i];
            Vector2 edge = b - a;
            // How far along the edge the closest point is (0 = at a, 1 = at b)
            float along = Mathf.Clamp01(Vector2.Dot(point - a, edge) / Mathf.Max(0.0001f, edge.sqrMagnitude));
            nearest = Mathf.Min(nearest, Vector2.Distance(point, a + edge * along));
        }
        return nearest;
    }

    // Draws the outline in the Scene view when this object is selected
    private void OnDrawGizmosSelected()
    {
        if (walkableOutline == null || walkableOutline.Length < 2) return;
        Gizmos.color = Color.yellow;
        for (int i = 0, j = walkableOutline.Length - 1; i < walkableOutline.Length; j = i++)
            Gizmos.DrawLine(transform.TransformPoint(walkableOutline[j]), transform.TransformPoint(walkableOutline[i]));
    }
}
