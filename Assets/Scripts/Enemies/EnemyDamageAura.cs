using UnityEngine;

// A glowing circle around an enemy that hurts the Player while they're inside it
// (the Sigmas enemy). The circle is drawn the same size as the area that hurts.
//
// The Player is invincible for a moment after every hit, so standing in the
// aura hurts about once a second rather than every frame.
public class EnemyDamageAura : MonoBehaviour
{
    [Tooltip("How far the aura reaches from the enemy's centre, in world units.")]
    public float radius = 2.5f;
    [Tooltip("Damage each time it hurts the Player.")]
    public int damage = 5;
    [Tooltip("Seconds between checks. The Player's own invincibility after a hit also limits how often it hurts.")]
    public float tickSeconds = 0.5f;

    [Header("Look")]
    [Tooltip("A plain circle picture (the Aura weapon's circle works). It's scaled to the radius.")]
    public Sprite circleSprite;
    public Color color = new Color(1f, 0.1f, 0.1f, 0.3f);
    [Tooltip("How fast the aura pulses (0 = steady).")]
    public float pulseSpeed = 3f;

    SpriteRenderer circle;
    float nextTickTime;

    void Start()
    {
        if (circleSprite != null)
        {
            GameObject go = new GameObject("DamageAura");
            go.transform.SetParent(transform, false);
            circle = go.AddComponent<SpriteRenderer>();
            circle.sprite = circleSprite;
            circle.color = color;
            circle.sortingOrder = -1;   // under the enemies and the Player

            // Same size as the real hit area, whatever the enemy's own scale is
            float spriteWidth = Mathf.Max(0.01f, circleSprite.bounds.size.x);
            float parentScale = Mathf.Max(0.01f, transform.lossyScale.x);
            go.transform.localScale = Vector3.one * (radius * 2f / spriteWidth / parentScale);
        }
        nextTickTime = Time.time + tickSeconds;
    }

    void Update()
    {
        if (circle != null && pulseSpeed > 0f)
        {
            Color c = color;
            c.a *= 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
            circle.color = c;
        }

        if (Time.time < nextTickTime) return;
        nextTickTime = Time.time + tickSeconds;

        Transform player = PlayerLocator.Find();
        if (player == null) return;
        if (((Vector2)(player.position - transform.position)).magnitude > radius) return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.TakeDamage(damage);   // ignored while the Player is invincible
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
