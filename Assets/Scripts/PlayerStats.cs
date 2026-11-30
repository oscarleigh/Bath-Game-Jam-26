using UnityEngine;

// The player's stats for the whole run. Lives on the GameManager object in the
// Boot scene, so it survives world changes. Each world spawns a fresh Player,
// which reads its numbers from here when it spawns and writes its health back.
//
// Upgrades are still stored in RunStats. This holds the BASE stats (set in the
// Inspector), the player's current health, and their XP and level.
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Base stats (before upgrades)")]
    [SerializeField] private int baseMaxHealth = 100;
    [SerializeField] private float baseMoveSpeed = 5f;

    [Header("Between worlds")]
    [Tooltip("Fully heal the player when they escape to a new world. If off, damage carries over.")]
    [SerializeField] private bool healOnNewWorld = true;

    [Header("XP and levelling")]
    [Tooltip("XP needed to go from level 1 to level 2.")]
    [SerializeField] private int firstLevelXp = 5;
    [Tooltip("How much more XP each level after that needs. 5 = 5, 10, 15, 20...")]
    [SerializeField] private int extraXpPerLevel = 5;
    [Tooltip("Every this many levels, the level-up gives a LEGENDARY upgrade instead of a small one. 0 = never.")]
    [SerializeField] private int legendaryEveryLevels = 5;
    [Tooltip("XP gems within this many world units fly to the Player.")]
    [SerializeField] private float baseMagnetRange = 2.5f;

    // Final stats = base + upgrades from RunStats
    public int MaxHealth => baseMaxHealth + RunStats.bonusMaxHealth;
    public float MoveSpeed => baseMoveSpeed * RunStats.moveSpeedMultiplier;
    // Magnet multiplies it; Super Magnet makes it reach the whole map
    public float MagnetRange => RunStats.magnetEverywhere ? float.MaxValue : baseMagnetRange * RunStats.magnetMultiplier;

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }               // XP towards the NEXT level (goes back to 0 on level up)
    public int XpToNextLevel => firstLevelXp + (Level - 1) * extraXpPerLevel;

    // Level ups that haven't had their upgrade screen yet (several can stack up
    // if you grab lots of XP at once)
    int pendingLevelUps;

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
        Level = 1;
        Xp = 0;
        pendingLevelUps = 0;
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

    // XP gems call this when the Player picks them up
    public void AddXp(int amount)
    {
        Xp += amount;

        // "while", not "if": one big gem could be worth more than one level
        while (Xp >= XpToNextLevel)
        {
            Xp -= XpToNextLevel;
            Level++;
            pendingLevelUps++;
        }
    }

    // Each frame: if a level up is waiting and it's a good moment, show the upgrade screen
    private void Update()
    {
        if (pendingLevelUps <= 0 || !CanShowLevelUp()) return;

        pendingLevelUps--;
        SoundManager.Play(Sound.LevelUp);
        int level = Level - pendingLevelUps; // the level this screen is for

        // Every few levels (5, 10, 15...) you get a legendary upgrade instead of a small one
        if (legendaryEveryLevels > 0 && level % legendaryEveryLevels == 0)
        {
            UpgradeScreen.Instance.Show(null, true, $"LEVEL {level}!",
                $"Every {legendaryEveryLevels} levels = a LEGENDARY upgrade!  Next one at level {level + legendaryEveryLevels}");
            return;
        }

        UpgradeScreen.Instance.Show(null, false, $"LEVEL {level}!");
    }

    // Only while actually playing: not loading, dead, paused or already choosing
    private bool CanShowLevelUp()
    {
        return UpgradeScreen.Instance != null
            && GameManager.Instance != null && GameManager.Instance.IsGameplayActive
            && !GameManager.Instance.RunOver;
    }
}
