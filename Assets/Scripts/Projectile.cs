using UnityEngine;

public class Projectile : MonoBehaviour
{
    int damage;
    float explosionRadius;        // 0 = no explosion (Exploding Fireballs sets this)
    float explosionDamageFraction;
    bool spent;                   // already hit something: don't hit twice in the same frame

    public void Launch(Vector2 velocity, int damageAmount, float lifetime,
                       float blastRadius = 0f, float blastDamageFraction = 0f)
    {
        damage = damageAmount;
        explosionRadius = blastRadius;
        explosionDamageFraction = blastDamageFraction;
        GetComponent<Rigidbody2D>().linearVelocity = velocity;

        // Distance = speed x time, so it travels exactly "range" units
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (spent) return;
        Health health = other.GetComponent<Health>();
        if (health == null) return;

        spent = true;
        health.TakeDamage(damage);
        if (explosionRadius > 0f) Explode(health);
        Destroy(gameObject);
    }

    // Exploding Fireballs: hurts every OTHER enemy nearby (the one it hit already took the full damage)
    void Explode(Health directHit)
    {
        Vector2 centre = transform.position;
        int splashDamage = Mathf.Max(1, Mathf.RoundToInt(damage * explosionDamageFraction));

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(centre, explosionRadius))
        {
            Health health = hit.GetComponent<Health>();   // only enemies have Health
            if (health != null && health != directHit && !health.IsDead) health.TakeDamage(splashDamage);
        }

        // Fiery burst, sized to the blast
        DeathBurst.Spawn(centre, new Color(1f, 0.55f, 0.15f), 14, explosionRadius);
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
