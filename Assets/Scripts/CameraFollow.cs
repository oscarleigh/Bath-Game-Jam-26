using UnityEngine;

// Makes the camera smoothly follow the Player around the world, and can shake it.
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
        followPosition = TargetPosition();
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

        followPosition = smoothTime <= 0f
            ? TargetPosition()
            : Vector3.SmoothDamp(followPosition, TargetPosition(), ref velocity, smoothTime);

        // Shake: a random offset that gets smaller as the shake runs out
        Vector3 shake = Vector3.zero;
        if (shakeTimeLeft > 0f)
        {
            shakeTimeLeft -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeTimeLeft / shakeSeconds);
            shake = (Vector3)(Random.insideUnitCircle * shakeStrength * fade);
        }

        transform.position = followPosition + shake;
    }

    // Where the camera wants to be: over the Player, but keeping its own Z
    // (a 2D camera has to stay in front of the sprites to see them)
    private Vector3 TargetPosition()
    {
        return new Vector3(target.position.x, target.position.y, transform.position.z);
    }
}
