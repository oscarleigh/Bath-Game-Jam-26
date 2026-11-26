using UnityEngine;

// Makes the camera smoothly follow the Player around the world.
//
// You don't need to add this to anything: when the Player spawns, GameManager
// adds it to the world's Main Camera automatically. Only add it to a camera
// yourself if you want different settings for that one world.
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Roughly how many seconds the camera takes to catch up. 0 = locked exactly on the Player.")]
    [SerializeField] private float smoothTime = 0.12f;

    private Transform target;
    private Vector3 velocity; // used by SmoothDamp to remember how fast the camera is moving

    // GameManager calls this when the Player spawns
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target == null) return;

        // Jump straight to the Player so the camera doesn't slide in from (0, 0)
        transform.position = TargetPosition();
        velocity = Vector3.zero;
    }

    // LateUpdate runs after every Update, so the Player has already moved this frame
    private void LateUpdate()
    {
        if (target == null) return;

        transform.position = smoothTime <= 0f
            ? TargetPosition()
            : Vector3.SmoothDamp(transform.position, TargetPosition(), ref velocity, smoothTime);
    }

    // Where the camera wants to be: over the Player, but keeping its own Z
    // (a 2D camera has to stay in front of the sprites to see them)
    private Vector3 TargetPosition()
    {
        return new Vector3(target.position.x, target.position.y, transform.position.z);
    }
}
