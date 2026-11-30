using System.Collections.Generic;
using UnityEngine;

// Gives a boss extra phases as its health drops (Kevin, the final boss).
//   Phase 1 (full health down to Phase 2 At): the boss's normal attacks only.
//   Phase 2 (below Phase 2 At): enemies from every other world start spawning.
//   Phase 3 (below Phase 3 At): one of every other world's boss is summoned, and
//            this boss is SHIELDED (takes no damage) until they're all dead.
//            No normal enemies spawn while the shield is up; they come back after.
// When health reaches a phase's threshold it stops there (one big hit can't skip a
// phase), and the boss spins round once, unhurtable, to show the new phase starting.
// The boss's own attacks (BossController, EnemyCharge, EnemyShooter...) carry on throughout.
[RequireComponent(typeof(Health))]
public class BossPhases : MonoBehaviour
{
    [Header("When")]
    [Tooltip("Phase 2 starts below this fraction of health. 0.66 = 66%.")]
    [Range(0f, 1f)] public float phase2At = 0.66f;
    [Tooltip("Phase 3 starts below this fraction of health. 0.33 = 33%.")]
    [Range(0f, 1f)] public float phase3At = 0.33f;

    [Header("Phase 2: enemies")]
    [Tooltip("Enemies that start spawning in phase 2 (and keep spawning in phase 3).")]
    public List<GameObject> phase2Enemies = new List<GameObject>();

    [Header("Phase 3: bosses")]
    [Tooltip("One of each is summoned at the start of phase 3.")]
    public List<GameObject> phase3Bosses = new List<GameObject>();
    [Tooltip("Summoned bosses' health compared to a normal boss in this world. 1 = full health.")]
    public float summonedBossHealth = 1f;
    [Tooltip("This boss is tinted this colour while shielded.")]
    public Color shieldTint = new Color(0.55f, 0.75f, 1f);

    [Header("Phase change")]
    [Tooltip("Seconds the boss takes to spin round once when a new phase starts. It can't be hurt or move meanwhile.")]
    public float spinSeconds = 1f;

    Health health;
    BossController controller;
    EnemyFeedback feedback;
    Rigidbody2D body;
    EnemyChase chase;
    bool spinning;
    float spinElapsed;
    int phase = 1;
    readonly List<Health> summoned = new List<Health>();
    bool shielded;

    public int Phase => phase;

    void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<BossController>();
        feedback = GetComponent<EnemyFeedback>();
        body = GetComponent<Rigidbody2D>();
        chase = GetComponent<EnemyChase>();
    }

    void Update()
    {
        if (health.IsDead) return;

        if (spinning)
        {
            spinElapsed += Time.deltaTime;
            if (spinElapsed >= spinSeconds) FinishSpin();
            return;
        }

        // Health can't drop past the next phase's threshold...
        float nextAt = phase == 1 ? phase2At : phase == 2 ? phase3At : 0f;
        health.Floor = nextAt > 0f ? Mathf.Max(1, Mathf.CeilToInt(health.maxHealth * nextAt)) : 0;

        // ...and the moment it reaches it, spin into the next phase
        if (health.Floor > 0 && health.CurrentHealth <= health.Floor) StartSpin();

        // Shield drops once every summoned boss is dead
        if (shielded)
        {
            int before = summoned.Count;
            summoned.RemoveAll(b => b == null || b.IsDead);
            if (summoned.Count == 0) SetShield(false);
            else if (summoned.Count != before) ShowName($"SHIELDED - defeat the {summoned.Count} bosses!");
        }
    }

    void StartSpin()
    {
        spinning = true;
        spinElapsed = 0f;
        health.Invulnerable = true;
        if (chase != null) chase.slowMultiplier = 0f;   // stand still while spinning
    }

    void FinishSpin()
    {
        spinning = false;
        if (body != null) body.rotation = 0f;
        else transform.rotation = Quaternion.identity;
        if (chase != null) chase.slowMultiplier = 1f;
        health.Invulnerable = false;   // (phase 3 turns its shield straight back on)

        if (phase == 1) StartPhase2();
        else if (phase == 2) StartPhase3();
    }

    // Turns the boss through the physics body, so the movement stays smooth
    void FixedUpdate()
    {
        if (!spinning) return;
        float angle = 360f * Mathf.Clamp01(spinElapsed / Mathf.Max(0.01f, spinSeconds));
        if (body != null) body.rotation = angle;
        else transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void StartPhase2()
    {
        phase = 2;
        Debug.Log($"{name}: phase 2");
        if (EnemySpawner.Current != null) EnemySpawner.Current.AddEnemies(phase2Enemies);
        ShowName("PHASE 2");
    }

    void StartPhase3()
    {
        phase = 3;
        Debug.Log($"{name}: phase 3");
        if (EnemySpawner.Current != null)
        {
            foreach (GameObject bossPrefab in phase3Bosses)
            {
                Health boss = EnemySpawner.Current.SpawnSummonedBoss(bossPrefab, summonedBossHealth);
                if (boss != null) summoned.Add(boss);
            }
        }
        if (summoned.Count > 0) SetShield(true);
        else ShowName("PHASE 3");
    }

    void SetShield(bool on)
    {
        shielded = on;
        health.Invulnerable = on;
        // Just you and the summoned bosses while the shield is up
        if (EnemySpawner.Current != null) EnemySpawner.Current.PauseSmallEnemies = on;
        if (feedback != null) feedback.SetTint(on ? shieldTint : Color.white);
        ShowName(on ? $"SHIELDED - defeat the {summoned.Count} bosses!" : "PHASE 3");
    }

    // Puts the phase (or shield) next to the boss's name on the health bar
    void ShowName(string extra)
    {
        if (ApocalypseHud.Instance == null) return;
        string bossName = controller != null ? controller.bossName : name;
        ApocalypseHud.Instance.ShowBoss(health, $"{bossName}  -  {extra}");
    }
}
