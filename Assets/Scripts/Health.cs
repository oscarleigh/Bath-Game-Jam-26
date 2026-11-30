using System;
using UnityEngine;

// Health for enemies (the Player uses PlayerHealth instead).
// When it reaches 0 the enemy announces it died, then is removed.
public class Health : MonoBehaviour
{
    public int maxHealth = 30;

    [Tooltip("Print a line to the Console every time this takes damage. Handy for testing, noisy with lots of enemies.")]
    public bool logDamage = false;

    // Other scripts can listen for this, e.g. to drop XP or count kills:
    //   health.Died += MyMethod;
    public event Action<Health> Died;

    // Every time it takes damage (with how much). Used for hit flashes and damage numbers.
    public event Action<Health, int> Damaged;

    public int CurrentHealth => currentHealth;
    public bool IsDead => dead;

    int currentHealth;
    bool dead;

    // Awake runs as soon as the enemy is created, so it's ready even if it
    // gets hit on its very first frame
    void Awake()
    {
        currentHealth = maxHealth;
    }

    // The spawner uses this to make enemies tougher as the game gets harder
    public void SetMaxHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        currentHealth = maxHealth;
    }

    /// Multiplies both max and current health (Freaky Taxi's aura: 1.5 going in,
    /// 1 / 1.5 coming out), so an enemy keeps the same fraction of its health.
    public void ScaleHealth(float factor)
    {
        if (dead) return;
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * factor));
        currentHealth = Mathf.Clamp(Mathf.RoundToInt(currentHealth * factor), 1, maxHealth);
    }

    /// While true, this takes no damage at all (Kevin's shield in phase 3).
    public bool Invulnerable { get; set; }

    /// Damage can't take health below this (0 = no limit). Bosses with phases use it
    /// so one big hit can't skip a phase: health stops at the next phase's threshold.
    public int Floor { get; set; }

    public void TakeDamage(int amount)
    {
        if (dead) return; // already dying: don't die twice
        if (Invulnerable) return;

        currentHealth -= amount;
        if (Floor > 0 && currentHealth < Floor) currentHealth = Floor;
        if (logDamage) Debug.Log(gameObject.name + " took " + amount + " damage, " + currentHealth + " left");
        Damaged?.Invoke(this, amount);

        if (currentHealth <= 0)
        {
            dead = true;
            Died?.Invoke(this); // tell everyone listening ("?." = only if someone is)
            Destroy(gameObject);
        }
    }

    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
