using System.Collections.Generic;
using UnityEngine;

// Moves the Orbiting Blades visuals around the player every frame.
// Added to the Player automatically by OrbitAttackData, you don't need to add it yourself.
public class OrbitBlades : MonoBehaviour
{
    OrbitAttackData data;
    PlayerAttack player;
    List<Transform> blades = new List<Transform>();
    List<Transform> outerBlades = new List<Transform>(); // Outer Ring evolution
    float spriteWidth = 1f; // the blade picture's width at scale 1, for sizing

    // When each enemy can next be hurt by the blades. The blades check for hits
    // every frame, so without this an enemy would be hit 60 times a second.
    Dictionary<Health, float> nextHitTimes = new Dictionary<Health, float>();
    float nextCleanupTime;
    float angle;

    public void Setup(OrbitAttackData orbitData, PlayerAttack owner)
    {
        data = orbitData;
        player = owner;
        Rebuild();
    }

    void Update()
    {
        if (data == null) return;

        // Blade Storm adds blades mid-run, so rebuild when the count changes
        if (blades.Count != data.TotalBlades || outerBlades.Count != data.OuterRingBlades) Rebuild();

        angle += data.spinSpeed * Time.deltaTime;
        float radius = data.FinalRadius(player);
        float scale = data.FinalBladeSize / spriteWidth; // set every frame so size upgrades show at once

        for (int i = 0; i < blades.Count; i++)
        {
            float a = (angle + i * 360f / blades.Count) * Mathf.Deg2Rad;
            blades[i].position = transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
            blades[i].rotation = Quaternion.Euler(0, 0, angle * data.bladeSelfSpin / Mathf.Max(1f, data.spinSpeed));
            blades[i].localScale = Vector3.one * scale;
        }

        // Outer ring: further out and spinning the opposite way
        float outerRadius = radius * OrbitAttackData.OuterRingDistance;
        for (int i = 0; i < outerBlades.Count; i++)
        {
            float a = (-angle + i * 360f / outerBlades.Count) * Mathf.Deg2Rad;
            outerBlades[i].position = transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * outerRadius;
            outerBlades[i].rotation = Quaternion.Euler(0, 0, -angle * data.bladeSelfSpin / Mathf.Max(1f, data.spinSpeed));
            outerBlades[i].localScale = Vector3.one * scale;
        }

        HitEnemies();
    }

    // Damages every enemy a blade is touching right now, unless that enemy was
    // hit too recently (the weapon's cooldown, so Faster Cuts = more hits).
    void HitEnemies()
    {
        if (player == null) return;

        float hitRadius = data.FinalHitRadius;
        int damage = player.FinalDamage(data);
        float cooldown = player.FinalCooldown(data);

        foreach (Vector2 bladePosition in BladePositions())
        {
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(bladePosition, hitRadius, data.targetLayers))
            {
                Health health = hit.GetComponent<Health>();
                if (health == null) continue;
                if (nextHitTimes.TryGetValue(health, out float readyAt) && Time.time < readyAt) continue;

                nextHitTimes[health] = Time.time + cooldown;
                health.TakeDamage(damage);
            }
        }

        // Every few seconds, forget enemies that have died
        if (Time.time >= nextCleanupTime)
        {
            nextCleanupTime = Time.time + 5f;
            List<Health> dead = new List<Health>();
            foreach (Health h in nextHitTimes.Keys) if (h == null) dead.Add(h);
            foreach (Health h in dead) nextHitTimes.Remove(h);
        }
    }

    public List<Vector2> BladePositions()
    {
        List<Vector2> positions = new List<Vector2>();
        foreach (Transform blade in blades) positions.Add(blade.position);
        foreach (Transform blade in outerBlades) positions.Add(blade.position);
        return positions;
    }

    void Rebuild()
    {
        ClearBlades();

        Sprite sprite = data.bladeSprite != null ? data.bladeSprite : RuntimeSprites.White;
        spriteWidth = Mathf.Max(0.0001f, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));

        for (int i = 0; i < data.TotalBlades; i++) blades.Add(MakeBlade(sprite));
        for (int i = 0; i < data.OuterRingBlades; i++) outerBlades.Add(MakeBlade(sprite));
    }

    Transform MakeBlade(Sprite sprite)
    {
        // Not a child of the player, so the player's scale doesn't squash it
        GameObject blade = new GameObject("OrbitBlade");
        SpriteRenderer sr = blade.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = data.bladeColor;
        sr.sortingOrder = 5;
        blade.transform.localScale = Vector3.one * (data.FinalBladeSize / spriteWidth);
        blade.transform.position = transform.position;
        return blade.transform;
    }

    void ClearBlades()
    {
        foreach (Transform blade in blades)
        {
            if (blade != null) Destroy(blade.gameObject);
        }
        blades.Clear();
        foreach (Transform blade in outerBlades)
        {
            if (blade != null) Destroy(blade.gameObject);
        }
        outerBlades.Clear();
    }

    void OnDestroy() { ClearBlades(); }
}
