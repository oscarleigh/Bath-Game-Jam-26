using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    int damage;
    bool piercing;                                     // goes through enemies instead of stopping
    HashSet<Health> alreadyHit = new HashSet<Health>(); // so a piercing shot hits each enemy once

    public void Launch(Vector2 velocity, int damageAmount, float lifetime, bool pierce = false)
    {
        damage = damageAmount;
        piercing = pierce;
        GetComponent<Rigidbody2D>().linearVelocity = velocity;

        // Distance = speed x time, so it travels exactly "range" units
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Health health = other.GetComponent<Health>();
        if (health != null && !alreadyHit.Contains(health))
        {
            alreadyHit.Add(health);
            health.TakeDamage(damage);
            if (!piercing) Destroy(gameObject);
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
