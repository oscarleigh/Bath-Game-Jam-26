using UnityEngine;

// A bullet fired by an enemy. Flies in a straight line and hurts the Player
// if it touches them. Disappears after its lifetime runs out.
//
// The bullet prefab needs: this script, a Rigidbody2D (Kinematic), and a
// CircleCollider2D with "Is Trigger" ticked (triggers detect touching
// without physically bouncing off things).
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBullet : MonoBehaviour
{
    int damage;

    // EnemyShooter calls this straight after creating the bullet
    public void Launch(Vector2 velocity, int damageAmount, float lifetime)
    {
        damage = damageAmount;
        GetComponent<Rigidbody2D>().linearVelocity = velocity;
        Destroy(gameObject, lifetime); // remove it after "lifetime" seconds
    }

    // Unity calls this when the bullet's trigger collider touches another collider
    void OnTriggerEnter2D(Collider2D other)
    {
        // Only the Player cares. Enemies and other bullets are ignored.
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player == null) return;

        player.TakeDamage(damage); // ignored if the Player is still invincible from a recent hit
        Destroy(gameObject);
    }
}
