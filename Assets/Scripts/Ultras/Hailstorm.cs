using UnityEngine;

// The Icicle ultra (Hailstorm): hail rains down over the screen. Every enemy on
// screen gets hit by a hailstone, taking a little damage and getting chilled
// (slowed and tinted blue). Extra hailstones fall in between, just for show.
// Started by TimedUltras, you don't add this yourself.
public static class Hailstorm
{
    public static void Start(IcicleAttackData data, int damage)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // The area the camera can see
        Vector2 centre = cam.transform.position;
        float halfHeight = cam.orthographicSize;
        Vector2 half = new Vector2(halfHeight * cam.aspect, halfHeight);

        // One hailstone aimed at every enemy on screen
        foreach (Collider2D hit in Physics2D.OverlapAreaAll(centre - half, centre + half, data.targetLayers))
        {
            Health health = hit.GetComponent<Health>();
            if (health == null || health.IsDead) continue;
            Hailstone.Fall(data, health, health.transform.position, Random.Range(0f, data.hailSpread), damage);
        }

        // Some extra hail around the screen so it looks like a storm
        for (int i = 0; i < data.hailExtraStones; i++)
        {
            Vector2 spot = centre + new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
            Hailstone.Fall(data, null, spot, Random.Range(0f, data.hailSpread), 0);
        }
    }
}
