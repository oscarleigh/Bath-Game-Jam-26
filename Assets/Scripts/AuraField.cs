using UnityEngine;

// One small aura on the ground, made by AuraFieldSpawner (the Aura Fields evolution).
// Damages every enemy inside it once per tick, fades out at the end, then disappears.
public class AuraField : MonoBehaviour
{
    float radius;
    int damage;
    float tickSeconds;
    float timeLeft;
    float nextTickTime;
    LayerMask targetLayers;
    SpriteRenderer[] sprites;  // the circle picture(s), for fading out
    Color[] startColors;

    public void Setup(AuraAttackData aura, float fieldRadius, int fieldDamage, float tick, float lifetime)
    {
        radius = fieldRadius;
        damage = fieldDamage;
        tickSeconds = Mathf.Max(0.05f, tick);
        timeLeft = lifetime;
        targetLayers = aura.targetLayers;
        nextTickTime = Time.time;

        // Use the same circle picture as the Player's aura, sized to this field
        if (aura.auraPrefab != null)
        {
            GameObject visual = Instantiate(aura.auraPrefab, transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one * (radius * 2f / Mathf.Max(0.01f, aura.spriteDiameter));
        }
        sprites = GetComponentsInChildren<SpriteRenderer>();
        startColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) startColors[i] = sprites[i].color;
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }

        // Fade out during the last second
        float fade = Mathf.Clamp01(timeLeft);
        for (int i = 0; i < sprites.Length; i++)
        {
            Color c = startColors[i];
            c.a *= fade;
            sprites[i].color = c;
        }

        if (Time.time < nextTickTime) return;
        nextTickTime = Time.time + tickSeconds;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius, targetLayers))
        {
            Health health = hit.GetComponent<Health>();
            if (health != null) health.TakeDamage(damage);
        }
    }
}
