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
    [Tooltip("Damage the Player takes from touching this enemy. 0 = touching doesn't hurt.")]
    public int contactDamage = 10;

    [Header("Optional extras")]
    [Tooltip("If closer than this, walk AWAY from the Player (for enemies that keep their distance). 0 = never.")]
    public float keepAwayDistance = 0f;
    [Tooltip("Speed multiplier when far from the Player, easing back to normal speed up close " +
             "(Billy: very fast from far away, slows down as he gets near). 1 = always the same speed.")]
    public float farSpeedMultiplier = 1f;
    [Tooltip("At this distance or further, the enemy moves at the full Far Speed Multiplier.")]
    public float farDistance = 12f;

    // Set by Chill (the Icicle weapon). 1 = normal speed, 0.5 = half, 0 = frozen.
    [HideInInspector] public float slowMultiplier = 1f;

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

        // Faster when far away (only if Far Speed Multiplier isn't 1): full boost at
        // Far Distance or more, sliding down to normal speed as it gets close
        float speed = moveSpeed;
        if (farSpeedMultiplier != 1f && farDistance > 0f)
            speed *= Mathf.Lerp(1f, farSpeedMultiplier, Mathf.Clamp01(distance / farDistance));
        speed *= slowMultiplier;

        Vector2 towardsPlayer = distance > 0.01f ? toPlayer / distance : Vector2.zero; // length 1

        if (distance < keepAwayDistance)
            body.linearVelocity = -towardsPlayer * speed;   // too close: back off
        else if (distance > stopDistance)
            body.linearVelocity = towardsPlayer * speed;    // head straight for the Player
        else
            body.linearVelocity = Vector2.zero;             // close enough: stay put

        // Face the Player
        if (spriteRenderer != null && Mathf.Abs(toPlayer.x) > 0.05f)
        {
            bool playerIsRight = toPlayer.x > 0f;
            spriteRenderer.flipX = playerIsRight != artFacesRight;
        }
    }
}
