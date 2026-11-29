using System.Collections;
using UnityEngine;

// Makes hitting and killing an enemy FEEL good ("game juice"):
//   - the enemy flashes a colour when hit
//   - a damage number pops up
//   - it bursts into little pieces when it dies, with a sound
//   - optionally the screen shakes when it dies (for bosses)
//
// Put this on an enemy prefab next to its Health. It just listens to Health's
// Damaged and Died events, so it never changes how the enemy works.
[RequireComponent(typeof(Health))]
public class EnemyFeedback : MonoBehaviour
{
    [Header("Hit flash")]
    [Tooltip("The colour the enemy turns for a moment when hit.")]
    public Color flashColor = new Color(1f, 0.35f, 0.35f);
    public float flashSeconds = 0.08f;

    [Header("Damage numbers")]
    public bool showDamageNumbers = true;

    [Header("Death burst")]
    [Tooltip("Colour of the pieces it bursts into.")]
    public Color burstColor = new Color(0.95f, 0.9f, 0.75f);
    public int burstPieces = 8;
    [Tooltip("How big the burst is. Bosses should be bigger.")]
    public float burstSize = 1f;

    [Header("Screen shake on death (0 = none, bosses use ~0.5)")]
    public float deathShake = 0f;

    SpriteRenderer spriteRenderer;
    Color baseColor;     // the colour to go back to after a flash
    Coroutine flashing;
    Color tint = Color.white;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;

        Health health = GetComponent<Health>();
        health.Damaged += OnDamaged;
        health.Died += OnDied;
    }

    // Other scripts that change the enemy's colour (like an enraged boss) call this,
    // so a hit flash doesn't change it back to the old colour
    public Color BaseColor => baseColor;

    public void SetBaseColor(Color color)
    {
        baseColor = color;
        if (flashing == null && spriteRenderer != null) spriteRenderer.color = color * tint;
    }

    // A temporary tint on top of the base colour, e.g. blue while chilled by an icicle.
    // Color.white = no tint.
    public void SetTint(Color newTint)
    {
        tint = newTint;
        if (flashing == null && spriteRenderer != null) spriteRenderer.color = baseColor * tint;
    }

    void OnDamaged(Health health, int amount)
    {
        if (spriteRenderer != null)
        {
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash());
        }

        if (showDamageNumbers) DamageNumbers.Show(TopOfSprite(), amount);
        SoundManager.Play(Sound.EnemyHit);
    }

    IEnumerator Flash()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashSeconds);
        spriteRenderer.color = baseColor * tint;
        flashing = null;
    }

    void OnDied(Health health)
    {
        DeathBurst.Spawn(transform.position, burstColor, burstPieces, burstSize);
        SoundManager.Play(Sound.EnemyDeath);
        if (deathShake > 0f) CameraFollow.Shake(deathShake);
    }

    // Damage numbers appear just above the enemy's head
    Vector3 TopOfSprite()
    {
        if (spriteRenderer == null) return transform.position;
        Bounds b = spriteRenderer.bounds;
        return new Vector3(b.center.x, b.max.y - b.size.y * 0.2f, 0f);
    }
}
