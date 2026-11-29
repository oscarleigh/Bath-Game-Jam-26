using UnityEngine;

// One puff of poison gas, made by the Poison Cloud weapon.
// Drifts from where it was shot, slowing to a stop, hurts every enemy inside it
// once per tick, fades out at the end, then disappears.
// With Spreading Plague, an enemy it kills leaves a still cloud behind.
public class PoisonCloud : MonoBehaviour
{
    PoisonCloudAttackData data;
    Vector2 start;
    Vector2 travel;   // where it drifts to, relative to the start (zero = stays still)
    float radius;
    int damage;
    float lifetime;
    float timeLeft;
    float nextTickTime;
    bool canSpread;   // clouds left by Spreading Plague don't spread again, so it can't run away
    SpriteRenderer sprite;
    Color baseColor;

    const float FadeIn = 0.05f;
    const float FadeOut = 0.2f;

    // A moving puff shot by the Player
    public static PoisonCloud Shoot(PoisonCloudAttackData data, Vector2 from, Vector2 travel, float radius, int damage, float lifetime)
    {
        return Create(data, from, travel, radius, damage, lifetime, true);
    }

    // A cloud that stays in one place (Spreading Plague)
    public static PoisonCloud Place(PoisonCloudAttackData data, Vector2 at, float radius, int damage, float lifetime)
    {
        return Create(data, at, Vector2.zero, radius, damage, lifetime, false);
    }

    static PoisonCloud Create(PoisonCloudAttackData data, Vector2 position, Vector2 travel, float radius, int damage, float lifetime, bool canSpread)
    {
        GameObject go = new GameObject("PoisonCloud");
        go.transform.position = position;
        PoisonCloud cloud = go.AddComponent<PoisonCloud>();
        cloud.Setup(data, travel, radius, damage, lifetime, canSpread);
        return cloud;
    }

    void Setup(PoisonCloudAttackData cloudData, Vector2 cloudTravel, float cloudRadius, int cloudDamage, float cloudLifetime, bool spreads)
    {
        data = cloudData;
        start = transform.position;
        travel = cloudTravel;
        radius = cloudRadius;
        damage = Mathf.Max(1, cloudDamage);
        lifetime = Mathf.Max(0.05f, cloudLifetime);
        timeLeft = lifetime;
        canSpread = spreads;
        nextTickTime = Time.time;   // hurt straight away

        if (data.cloudSprite != null)
        {
            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = data.cloudSprite;
            sprite.sortingOrder = data.sortingOrder;
            baseColor = data.cloudColor;

            // Scale the picture to the real hit area, whatever size the sprite is
            float spriteWidth = Mathf.Max(0.01f, data.cloudSprite.bounds.size.x);
            transform.localScale = Vector3.one * (radius * 2f / spriteWidth);
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));   // so puffs don't all look the same
            UpdateFade();
        }
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }

        // Drift out fast, then slow to a stop at the end of its travel (ease-out)
        float t = 1f - timeLeft / lifetime;
        float eased = 1f - (1f - t) * (1f - t);
        transform.position = start + travel * eased;

        UpdateFade();
        if (sprite != null) transform.Rotate(0f, 0f, 60f * Time.deltaTime);   // swirl

        if (Time.time < nextTickTime) return;
        nextTickTime = Time.time + Mathf.Max(0.05f, data.tickInterval);

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius, data.targetLayers))
        {
            Health health = hit.GetComponent<Health>();
            if (health == null || health.IsDead) continue;

            Vector2 where = health.transform.position;
            health.TakeDamage(damage);

            // Venom ultra: it stays poisoned for a while after leaving the gas
            if (!health.IsDead && RunStats.venom)
                Poisoned.Apply(health, Mathf.RoundToInt(damage * data.venomDamageFraction), data.tickInterval, data.venomDuration);

            // Spreading Plague: the poison bursts out of the enemy it killed
            if (health.IsDead && canSpread && RunStats.poisonSpread)
                Place(data, where, radius * data.spreadSizeFraction, damage, data.spreadDuration);
        }
    }

    // Fade in when it appears, fade out at the end
    void UpdateFade()
    {
        if (sprite == null) return;
        float age = lifetime - timeLeft;
        float alpha = Mathf.Min(Mathf.Clamp01(age / FadeIn), Mathf.Clamp01(timeLeft / FadeOut));
        Color c = baseColor;
        c.a *= alpha;
        sprite.color = c;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 0.9f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
