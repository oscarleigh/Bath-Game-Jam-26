using System.Collections.Generic;
using UnityEngine;

// One icicle in flight, made by the Icicle weapon.
// It's tiny and very fast, so instead of a physics trigger (which a fast,
// small bullet can skip straight past) it sweeps its hitbox along the path it
// travelled each frame and hits anything in the way.
public class Icicle : MonoBehaviour
{
    IcicleAttackData data;
    Vector2 direction;
    float distanceLeft;
    int damage;
    readonly HashSet<Health> alreadyHit = new HashSet<Health>();

    public static Icicle Fire(IcicleAttackData data, Vector2 from, Vector2 direction, float range, int damage)
    {
        GameObject go = new GameObject("Icicle");
        go.transform.position = from;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        Icicle icicle = go.AddComponent<Icicle>();
        icicle.data = data;
        icicle.direction = direction.normalized;
        icicle.distanceLeft = range;
        icicle.damage = damage;

        if (data.icicleSprite != null)
        {
            SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = data.icicleSprite;
            sprite.sortingOrder = data.sortingOrder;
            float spriteLength = Mathf.Max(0.01f, data.icicleSprite.bounds.size.x);
            go.transform.localScale = Vector3.one * (data.icicleLength / spriteLength);
        }
        return icicle;
    }

    void Update()
    {
        float step = Mathf.Min(data.projectileSpeed * Time.deltaTime, distanceLeft);
        Vector2 position = transform.position;

        // Everything the hitbox passes through this frame, nearest first
        RaycastHit2D[] hits = Physics2D.CircleCastAll(position, data.hitRadius, direction, step, data.targetLayers);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit2D hit in hits)
        {
            Health health = hit.collider.GetComponent<Health>();
            if (health == null || health.IsDead || alreadyHit.Contains(health)) continue;
            alreadyHit.Add(health);

            health.TakeDamage(damage);
            if (!health.IsDead) Chill.Apply(health.gameObject, SlowFor(health), data.FinalSlowDuration(), data.chillTint);

            // Glacial Lance: keep going through enemies. Otherwise the icicle breaks here.
            if (!RunStats.iciclePierce) { Destroy(gameObject); return; }
        }

        transform.position = position + direction * step;
        distanceLeft -= step;
        if (distanceLeft <= 0f) Destroy(gameObject);
    }

    // Deep Freeze stops normal enemies dead. Bosses only get the normal slow.
    float SlowFor(Health enemy)
    {
        bool isBoss = enemy.GetComponent<BossController>() != null;
        return RunStats.icicleFreeze && !isBoss ? 0f : data.slowMultiplier;
    }

    void OnDrawGizmos()
    {
        if (data == null) return;
        Gizmos.color = new Color(0.6f, 0.85f, 1f);
        Gizmos.DrawWireSphere(transform.position, data.hitRadius);
    }
}
