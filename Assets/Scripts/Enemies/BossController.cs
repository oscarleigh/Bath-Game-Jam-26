using UnityEngine;

// Turns an enemy into a boss.
//
// Put several EnemyShooter components on the boss prefab, each with a different
// pattern (Spiral, Ring, Aimed...). The boss uses ONE of them at a time and
// switches to the next every few seconds, so its attacks change as you fight.
// Below half health it gets angry and fires faster.
//
// When it dies it tells the GameManager, which awards the legendary upgrade.
[RequireComponent(typeof(Health))]
public class BossController : MonoBehaviour
{
    [Tooltip("Shown above the boss health bar.")]
    public string bossName = "Boss";

    [Tooltip("Seconds of each attack before switching to the next one.")]
    public float secondsPerAttack = 5f;

    [Header("Enrage (below half health)")]
    [Tooltip("Fire rate multiplier once the boss drops below half health. 1.5 = 50% faster.")]
    public float enragedFireRate = 1.5f;
    [Tooltip("The boss turns this colour when enraged.")]
    public Color enragedTint = new Color(1f, 0.35f, 0.35f);

    Health health;
    EnemyShooter[] attacks;
    int currentAttack;
    float nextSwitchTime;
    bool enraged;

    void Awake()
    {
        health = GetComponent<Health>();
        attacks = GetComponents<EnemyShooter>();
        health.Died += OnDied;
    }

    /// Summoned as a minion by another boss (Kevin's phase 3). A summoned boss
    /// doesn't take over the health bar, and killing it isn't "beating the boss".
    /// Set straight after creating it (before its first frame).
    [HideInInspector] public bool summoned;

    void Start()
    {
        // Show the health bar at the top of the screen
        if (!summoned && ApocalypseHud.Instance != null) ApocalypseHud.Instance.ShowBoss(health, bossName);

        UseAttack(0);
    }

    void Update()
    {
        if (attacks.Length > 1 && Time.time >= nextSwitchTime)
            UseAttack((currentAttack + 1) % attacks.Length); // % wraps back to the first attack

        if (!enraged && health.CurrentHealth <= health.maxHealth / 2)
        {
            enraged = true;
            foreach (EnemyShooter attack in attacks) attack.FireRateMultiplier *= enragedFireRate;
            // Through EnemyFeedback if there is one, so its hit flash doesn't undo the tint
            EnemyFeedback feedback = GetComponent<EnemyFeedback>();
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (feedback != null) feedback.SetBaseColor(enragedTint);
            else if (sr != null) sr.color = enragedTint;
        }
    }

    // Turn on one attack and turn off the others
    void UseAttack(int index)
    {
        currentAttack = index;
        nextSwitchTime = Time.time + secondsPerAttack;
        for (int i = 0; i < attacks.Length; i++)
            attacks[i].enabled = i == index;
    }

    void OnDied(Health h)
    {
        if (summoned) return;
        if (GameManager.Instance != null) GameManager.Instance.OnBossKilled();
    }
}
