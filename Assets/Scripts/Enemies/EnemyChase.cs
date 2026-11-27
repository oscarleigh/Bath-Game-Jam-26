using UnityEngine;

// Walks the enemy towards the Player, using 2D physics so enemies bump into
// each other (and the Player) instead of all stacking on one spot.
//
// Shooting enemies can set Stop Distance so they keep back and shoot instead.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyChase : MonoBehaviour
{
    [Tooltip("World units per second.")]
    public float moveSpeed = 2.5f;

    [Tooltip("Stop getting closer once this near the Player. 0 = walk right into them.")]
    public float stopDistance = 0f;

    [Tooltip("Tick if the drawing faces right. The sprite is mirrored so the enemy always looks at the Player.")]
    public bool artFacesRight = false;
    [Tooltip("Damage the Player takes from touching this enemy.")]
    public int contactDamage = 10;

    Rigidbody2D body;
    float knockedBackUntil; // while Time.time is before this, the enemy is flying back and doesn't chase
    SpriteRenderer spriteRenderer;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// Pushes the enemy away for a moment (Knockout Punch). Heavier enemies
    /// (higher Rigidbody2D Mass, like the boss) are pushed less.
    public void Knockback(Vector2 velocity, float seconds)
    {
        body.linearVelocity = velocity / Mathf.Max(0.01f, body.mass);
        knockedBackUntil = Time.time + seconds;
    }

    // FixedUpdate = physics step, the right place to move a Rigidbody2D
    void FixedUpdate()
    {
        // Being knocked back: let it fly instead of walking
        if (Time.time < knockedBackUntil) return;

        Transform player = PlayerLocator.Find();
        if (player == null)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        // Head straight for the Player, unless we're already close enough
        body.linearVelocity = distance > stopDistance && distance > 0.01f
            ? toPlayer / distance * moveSpeed   // dividing by distance makes it length 1
            : Vector2.zero;

        // Face the Player
        if (spriteRenderer != null && Mathf.Abs(toPlayer.x) > 0.05f)
        {
            bool playerIsRight = toPlayer.x > 0f;
            spriteRenderer.flipX = playerIsRight != artFacesRight;
        }
    }
}
