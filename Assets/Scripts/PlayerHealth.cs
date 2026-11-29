using UnityEngine;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    [Tooltip("Damage from touching an enemy that doesn't set its own (enemies set theirs on EnemyChase).")]
    public int contactDamage = 10;
    public float invincibilityTime = 1f;

    public float contactRadius = 0.5f;     // how close an enemy must be to hurt the player
    public LayerMask enemyLayers;          // tick Enemies here

    public TextMeshPro healthText;         // the text shown below the player

    [Tooltip("How fast the Player blinks while invincible after a hit (blinks per second).")]
    public float blinkRate = 12f;

    int currentHealth;
    float invincibleUntil = 0f;
    SpriteRenderer spriteRenderer;

    public bool IsDead => currentHealth <= 0;
    public int CurrentHealth => currentHealth; // for the HUD
    public bool IsInvincible => Time.time < invincibleUntil;

    // While true, nothing can hurt the Player (used while escaping through the portal)
    public bool Untouchable { get; set; }

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (PlayerStats.Instance != null)
        {
            // Spawned by the GameManager: carry on with this run's health
            maxHealth = PlayerStats.Instance.MaxHealth;
            currentHealth = PlayerStats.Instance.CurrentHealth;
        }
        else
        {
            // No Boot scene (e.g. testing in SampleScene): use the Inspector values
            maxHealth += RunStats.bonusMaxHealth;   // from +max HP upgrades
            currentHealth = maxHealth;
        }
        UpdateText();
    }

    void Update()
    {
        // Blink while invincible, so you can see you just got hit
        if (spriteRenderer != null)
            spriteRenderer.enabled = !IsInvincible || Mathf.Repeat(Time.time * blinkRate, 1f) < 0.5f;

        // Still in the 1 second buffer? Ignore enemies.
        if (IsInvincible) return;

        // Is any enemy touching the player? If several are, the hardest-hitting one counts.
        Collider2D[] touching = Physics2D.OverlapCircleAll(
            transform.position, contactRadius, enemyLayers);
        if (touching.Length == 0) return;

        int damage = 0;
        foreach (Collider2D enemy in touching)
        {
            EnemyChase chase = enemy.GetComponent<EnemyChase>();
            damage = Mathf.Max(damage, chase != null ? chase.contactDamage : contactDamage);
        }
        if (damage > 0) TakeDamage(damage);   // some enemies (Darth Vader) don't hurt by touch
    }

    // Enemies touching you and enemy bullets both call this.
    // Does nothing during the invincibility buffer after a hit, or once dead.
    public void TakeDamage(int amount)
    {
        if (IsInvincible || IsDead || Untouchable) return;

        currentHealth -= amount;
        CameraFollow.Shake(0.25f);
        SoundManager.Play(Sound.PlayerHurt);
        SaveHealth();

        // Start the 1 second buffer
        invincibleUntil = Time.time + invincibilityTime;

        UpdateText();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public bool IsFullHealth => currentHealth >= maxHealth;

    // Health pickups call this. Can't go above max health, and can't revive the dead.
    public void Heal(int amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        SaveHealth();
        UpdateText();
    }

    // Used by +max HP upgrades. Also heals by the same amount.
    public void AddMaxHealth(int amount)
    {
        maxHealth += amount;
        currentHealth += amount;
        SaveHealth();
        UpdateText();
    }

    // Keep PlayerStats (in Boot) up to date so the next world's Player has this health
    void SaveHealth()
    {
        if (PlayerStats.Instance != null) PlayerStats.Instance.SetCurrentHealth(currentHealth);
    }

    void UpdateText()
    {
        if (healthText != null)
        {
            healthText.text = currentHealth + " / " + maxHealth;
        }
    }

    void Die()
    {
        Debug.Log("Player died");

        // Stop the player moving and attacking
        GetComponent<PlayerMovementScript>().enabled = false;
        GetComponent<PlayerAttack>().enabled = false;
        enabled = false;

        // Don't leave the sprite hidden if we died mid-blink
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        // Tell the GameManager, which stops the world and shows the game over screen
        if (GameManager.Instance != null) GameManager.Instance.OnPlayerDied();
    }

    // Shows the contact area in the Scene view when the Player is selected
    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, contactRadius);
    }
}