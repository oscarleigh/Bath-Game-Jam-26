using UnityEngine;

// A bullet fired by an enemy. Flies in a straight line and hurts the Player
// if it touches them. Disappears after its lifetime runs out.
//
// Bullets are POOLED: instead of being deleted, a finished bullet is hidden and
// reused for the next shot (see PrefabPool). So "disappearing" means
// PrefabPool.Release(this), not Destroy.
//
// The bullet prefab needs: this script, a Rigidbody2D (Kinematic), and a
// CircleCollider2D with "Is Trigger" ticked (triggers detect touching
// without physically bouncing off things).
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBullet : MonoBehaviour
{
    int damage;
    float timeLeft;
    Rigidbody2D body;

    // EnemyShooter calls this straight after taking the bullet from the pool
    public void Launch(Vector2 velocity, int damageAmount, float lifetime)
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        damage = damageAmount;
        timeLeft = lifetime;
        body.linearVelocity = velocity;

        // Point the picture the way it's flying (bullet art is drawn facing right)
        if (velocity.sqrMagnitude > 0.0001f) transform.right = velocity;
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) PrefabPool.Release(this);   // back to the pool
    }

    // Unity calls this when the bullet's trigger collider touches another collider
    void OnTriggerEnter2D(Collider2D other)
    {
        // Only the Player cares. Enemies and other bullets are ignored.
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player == null) return;

        player.TakeDamage(damage); // ignored if the Player is still invincible from a recent hit
        PrefabPool.Release(this);
    }
}
