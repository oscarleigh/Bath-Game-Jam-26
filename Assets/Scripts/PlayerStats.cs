using UnityEngine;

// The player's stats for the whole run. Lives on the GameManager object in the
// Boot scene, so it survives world changes. Each world spawns a fresh Player,
// which reads its numbers from here when it spawns and writes its health back.
//
// Upgrades are still stored in RunStats. This holds the BASE stats (set in the
// Inspector) and the player's current health, and combines the two.
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Base stats (before upgrades)")]
    [SerializeField] private int baseMaxHealth = 100;
    [SerializeField] private float baseMoveSpeed = 5f;

    [Header("Between worlds")]
    [Tooltip("Fully heal the player when they arrive in a new world. If off, damage carries over.")]
    [SerializeField] private bool healOnNewWorld = false;

    // Final stats = base + upgrades from RunStats
    public int MaxHealth => baseMaxHealth + RunStats.bonusMaxHealth;
    public float MoveSpeed => baseMoveSpeed * RunStats.moveSpeedMultiplier;

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    // Domain Reload is off in this project, so clear the static on each Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        CurrentHealth = MaxHealth;
    }

    // Called by GameManager when a new game starts
    public void ResetForNewRun()
    {
        CurrentHealth = MaxHealth;
    }

    // Called by GameManager just before a Player is spawned in a world
    public void OnEnterWorld()
    {
        if (healOnNewWorld) CurrentHealth = MaxHealth;
        CurrentHealth = Mathf.Clamp(CurrentHealth, 0, MaxHealth);
    }

    // The live Player calls this whenever its health changes
    public void SetCurrentHealth(int health)
    {
        CurrentHealth = Mathf.Clamp(health, 0, MaxHealth);
    }
}
