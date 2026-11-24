using UnityEngine;

public class Projectile : MonoBehaviour
{
    int damage;

    public void Launch(Vector2 velocity, int damageAmount)
    {
        damage = damageAmount;
        GetComponent<Rigidbody2D>().linearVelocity = velocity;

        Destroy(gameObject, 5f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Health health = other.GetComponent<Health>();
        if (health != null)
        {
            health.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
    // Draws the projectile's hitbox in red in the Scene view
    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}

