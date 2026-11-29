using System.Collections.Generic;
using UnityEngine;

// A big golden aura around a boss (Freaky Taxi). Every normal enemy inside it
// has 1.5x health and turns slightly golden. When they leave (or the boss dies)
// they go back to normal, keeping the same fraction of their health.
// Bosses are never buffed.
//
// Put this on a boss prefab and drag a circle picture into Circle Sprite
// (the Aura weapon's circle works). The golden circle is made in code.
public class BossBuffAura : MonoBehaviour
{
    [Tooltip("Radius of the aura, in world units.")]
    public float radius = 7f;
    [Tooltip("Enemies inside have their health multiplied by this.")]
    public float healthMultiplier = 1.5f;
    [Tooltip("Which layers count as enemies.")]
    public LayerMask enemyLayers;

    [Header("Looks")]
    public Sprite circleSprite;
    [Tooltip("The aura on the floor: a see-through golden yellow.")]
    public Color auraColor = new Color(1f, 0.76f, 0.15f, 0.25f);
    [Tooltip("Buffed enemies are multiplied by this colour (slightly golden).")]
    public Color buffedTint = new Color(1f, 0.9f, 0.55f, 1f);

    // Enemies buffed right now, and the colour to give each one back
    readonly Dictionary<Health, Color> buffed = new Dictionary<Health, Color>();
    SpriteRenderer circle;
    float nextCheckTime;

    void Start()
    {
        // The golden circle: its own object (not a child), so the boss squashing
        // before a charge doesn't squash the aura too
        if (circleSprite != null)
        {
            circle = new GameObject("BossBuffAura").AddComponent<SpriteRenderer>();
            circle.sprite = circleSprite;
            circle.color = auraColor;
            circle.sortingOrder = -6;   // on the floor, under everything
            float spriteWidth = Mathf.Max(0.01f, circleSprite.bounds.size.x);
            circle.transform.localScale = Vector3.one * (radius * 2f / spriteWidth);
        }
    }

    void LateUpdate()
    {
        if (circle != null) circle.transform.position = transform.position;

        // Checking 5 times a second is plenty, and cheaper than every frame
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + 0.2f;

        // Who's inside right now?
        HashSet<Health> inside = new HashSet<Health>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius, enemyLayers))
        {
            Health health = hit.GetComponent<Health>();
            if (health == null || health.IsDead || health.gameObject == gameObject) continue;
            if (health.GetComponent<BossController>() != null) continue;   // never buff bosses
            inside.Add(health);
        }

        // Newcomers get the buff
        foreach (Health health in inside)
            if (!buffed.ContainsKey(health)) Buff(health);

        // Anyone who left (or died) loses it
        List<Health> leaving = new List<Health>();
        foreach (Health health in buffed.Keys)
            if (health == null || !inside.Contains(health)) leaving.Add(health);
        foreach (Health health in leaving) Unbuff(health);
    }

    void Buff(Health health)
    {
        EnemyFeedback feedback = health.GetComponent<EnemyFeedback>();
        SpriteRenderer sprite = health.GetComponent<SpriteRenderer>();
        Color original = feedback != null ? feedback.BaseColor : (sprite != null ? sprite.color : Color.white);
        buffed[health] = original;

        health.ScaleHealth(healthMultiplier);
        if (feedback != null) feedback.SetBaseColor(original * buffedTint);
        else if (sprite != null) sprite.color = original * buffedTint;
    }

    void Unbuff(Health health)
    {
        Color original = buffed[health];
        buffed.Remove(health);
        if (health == null) return;   // it died: nothing to undo

        health.ScaleHealth(1f / healthMultiplier);
        EnemyFeedback feedback = health.GetComponent<EnemyFeedback>();
        SpriteRenderer sprite = health.GetComponent<SpriteRenderer>();
        if (feedback != null) feedback.SetBaseColor(original);
        else if (sprite != null) sprite.color = original;
    }

    // The boss died (or the world unloaded): everyone goes back to normal
    void OnDestroy()
    {
        foreach (Health health in new List<Health>(buffed.Keys)) Unbuff(health);
        if (circle != null) Destroy(circle.gameObject);
    }
}
