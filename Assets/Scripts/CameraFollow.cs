using UnityEngine;

// Makes the camera smoothly follow the Player around the world, and can shake it.
// In a world with a WorldMap, the camera stops scrolling at the edge of the map
// picture, so you never see past it.
//
// You don't need to add this to anything: when the Player spawns, GameManager
// adds it to the world's Main Camera automatically. Only add it to a camera
// yourself if you want different settings for that one world.
//
// To shake the screen from any script: CameraFollow.Shake(0.3f);
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Roughly how many seconds the camera takes to catch up. 0 = locked exactly on the Player.")]
    [SerializeField] private float smoothTime = 0.12f;

    [Tooltip("How long a shake lasts, in seconds.")]
    [SerializeField] private float shakeSeconds = 0.25f;

    private static CameraFollow current; // the camera following the Player right now

    private Transform target;
    private Vector3 velocity;        // used by SmoothDamp to remember how fast the camera is moving
    private Vector3 followPosition;  // where the camera is without any shake
    private float shakeStrength;
    private float shakeTimeLeft;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => current = null;

    // GameManager calls this when the Player spawns
    public void SetTarget(Transform newTarget)
    {
        current = this;
        target = newTarget;
        if (target == null) return;

        // Jump straight to the Player so the camera doesn't slide in from (0, 0)
        followPosition = KeepInsideMap(TargetPosition());
        transform.position = followPosition;
        velocity = Vector3.zero;
    }

    /// Shake the screen. strength = how far it moves, in world units (0.2 small, 0.6 big).
    /// A new shake only replaces the current one if it's stronger.
    public static void Shake(float strength)
    {
        if (current == null) return;
        if (strength >= current.shakeStrength * (current.shakeTimeLeft / current.shakeSeconds))
        {
            current.shakeStrength = strength;
            current.shakeTimeLeft = current.shakeSeconds;
        }
    }

    // LateUpdate runs after every Update, so the Player has already moved this frame
    private void LateUpdate()
    {
        if (target == null) return;

        // Aim for the Player, but never past the edge of the map
        Vector3 goal = KeepInsideMap(TargetPosition());
        followPosition = smoothTime <= 0f
            ? goal
            : Vector3.SmoothDamp(followPosition, goal, ref velocity, smoothTime);

        // Shake: a random offset that gets smaller as the shake runs out
        Vector3 shake = Vector3.zero;
        if (shakeTimeLeft > 0f)
        {
            shakeTimeLeft -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeTimeLeft / shakeSeconds);
            shake = (Vector3)(Random.insideUnitCircle * shakeStrength * fade);
        }

        // Clamp again after the shake, so shaking at the edge can't show past the map
        transform.position = KeepInsideMap(followPosition + shake);
    }

    // Moves a camera position back so the screen stays inside the map picture.
    // Worlds without a WorldMap are endless, so nothing changes there.
    private Vector3 KeepInsideMap(Vector3 position)
    {
        WorldMap map = WorldMap.Current;
        Camera cam = GetComponent<Camera>();
        if (map == null || cam == null) return position;

        Bounds area = map.Bounds;
        // Half of what the screen shows, in world units
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        position.x = ClampAxis(position.x, area.min.x + halfWidth, area.max.x - halfWidth, area.center.x);
        position.y = ClampAxis(position.y, area.min.y + halfHeight, area.max.y - halfHeight, area.center.y);
        return position;
    }

    // Keeps a value between min and max. If the map is smaller than the screen
    // (min ends up bigger than max), just centre the camera on the map.
    private static float ClampAxis(float value, float min, float max, float centre)
    {
        return min > max ? centre : Mathf.Clamp(value, min, max);
    }

    // Where the camera wants to be: over the Player, but keeping its own Z
    // (a 2D camera has to stay in front of the sprites to see them)
    private Vector3 TargetPosition()
    {
        return new Vector3(target.position.x, target.position.y, transform.position.z);
    }
}
