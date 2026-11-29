using UnityEngine;

// One falling hailstone. Lands on its target enemy (following it as it falls)
// or, for show-only stones, on a fixed spot.
public class Hailstone : MonoBehaviour
{
    IcicleAttackData data;
    Health target;
    Vector2 landingSpot;
    float delay;
    float elapsed;
    int damage;
    SpriteRenderer sprite;
    static readonly Vector2 SkyOffset = new Vector2(1.5f, 7f);   // where it starts, relative to where it lands

    public static void Fall(IcicleAttackData data, Health target, Vector2 spot, float delay, int damage)
    {
        GameObject go = new GameObject("Hailstone");
        Hailstone stone = go.AddComponent<Hailstone>();
        stone.data = data;
        stone.target = target;
        stone.landingSpot = spot;
        stone.delay = delay;
        stone.damage = damage;

        if (data.hailSprite != null)
        {
            stone.sprite = go.AddComponent<SpriteRenderer>();
            stone.sprite.sprite = data.hailSprite;
            stone.sprite.sortingOrder = 20;
            stone.sprite.enabled = false;   // hidden until its delay is over
            go.transform.localScale = Vector3.one * (data.hailSize / Mathf.Max(0.01f, data.hailSprite.bounds.size.x));
        }
        go.transform.position = spot + SkyOffset;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed < delay) return;
        if (sprite != null) sprite.enabled = true;

        // Keep aiming at the enemy while it falls (unless it already died)
        if (target != null && !target.IsDead) landingSpot = target.transform.position;

        float t = Mathf.Clamp01((elapsed - delay) / data.hailFallTime);
        transform.position = landingSpot + SkyOffset * (1f - t);
        if (t < 1f) return;

        if (target != null && !target.IsDead)
        {
            target.TakeDamage(damage);
            if (!target.IsDead) Chill.Apply(target.gameObject, data.slowMultiplier, data.hailSlowDuration, data.chillTint);
        }
        DeathBurst.Spawn(landingSpot, new Color(0.85f, 0.95f, 1f), data.hailShatterPieces, 0.3f);   // little shatter
        Destroy(gameObject);
    }
}
