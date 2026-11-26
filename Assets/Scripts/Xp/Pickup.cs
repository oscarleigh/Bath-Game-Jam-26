using UnityEngine;

// Shared behaviour for things the Player picks up (XP gems, health).
//
// It sits still until the Player comes within their magnet range, then flies
// to them, speeding up as it goes. When it reaches them, Collect() runs.
// (No colliders needed: it just checks the distance each frame.)
//
// "abstract" means you can't put a plain Pickup on anything. Instead, other
// scripts build on it with ": Pickup" and fill in what Collect() does.
public abstract class Pickup : MonoBehaviour
{
    [Tooltip("Speed when the pickup first starts flying to the Player.")]
    public float startSpeed = 3f;
    [Tooltip("How quickly it speeds up while flying (units per second, per second).")]
    public float acceleration = 25f;
    [Tooltip("Collected when this close to the Player's centre.")]
    public float collectDistance = 0.4f;

    bool flying;      // once a pickup starts flying it keeps coming, even if you walk away
    float speed;

    // What happens when the Player reaches it. Each kind of pickup fills this in.
    protected abstract void Collect(Transform player);

    // Can the Player pick this up right now? (Health says no at full health.)
    // "virtual" = other scripts may change this; by default the answer is yes.
    protected virtual bool CanCollect(Transform player) => true;

    void Update()
    {
        Transform player = PlayerLocator.Find();
        if (player == null) return;

        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        if (!flying)
        {
            float magnet = PlayerStats.Instance != null ? PlayerStats.Instance.MagnetRange : 2.5f;
            if (distance > magnet || !CanCollect(player)) return; // wait
            flying = true;
            speed = startSpeed;
        }

        if (distance <= collectDistance)
        {
            Collect(player);
            Destroy(gameObject);
            return;
        }

        speed += acceleration * Time.deltaTime;
        // MoveTowards never overshoots, so the pickup can't fly past the Player
        transform.position = Vector2.MoveTowards(transform.position, player.position, speed * Time.deltaTime);
    }
}
