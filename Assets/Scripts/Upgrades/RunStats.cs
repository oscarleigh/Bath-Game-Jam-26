using System.Collections.Generic;

// Holds every upgrade the player has picked this run.
// It's "static", so it survives scene loads even though each world
// spawns a brand new Player. The Player reads from here when it spawns.
public static class RunStats
{
    // ---- Small upgrades ----
    public static float allDamageMultiplier = 1f;
    public static float rangeMultiplier = 1f;
    public static float cooldownMultiplier = 1f;    // lower = attacks faster
    public static float moveSpeedMultiplier = 1f;
    public static int bonusMaxHealth = 0;
    public static float projectileRangeMultiplier = 1f;
    public static float meleeRangeMultiplier = 1f;      // slash / punch
    public static float projectileSizeMultiplier = 1f;

    // ---- Large upgrades (evolutions) ----
    public static int extraProjectiles = 0;             // Triple Shot = +2
    public static bool piercingProjectiles = false;     // go through enemies
    public static bool twinSlash = false;               // also slash behind you
    public static int extraBlades = 0;                  // Blade Storm
    public static int extraChains = 0;                  // Thunderstorm

    // ---- Weapons the player owns this run ----
    // Filled from the Player's Attacks list the first time a Player spawns,
    // then new weapons from large upgrades get added here.
    public static List<AttackData> ownedAttacks = new List<AttackData>();
    public static bool attacksInitialized = false;

    // Damage multipliers for one specific attack (e.g. only the Fireball)
    static Dictionary<AttackData, float> attackDamageMultipliers = new Dictionary<AttackData, float>();

    // Upgrades already picked (so "only once" upgrades don't show again)
    static HashSet<UpgradeData> takenUpgrades = new HashSet<UpgradeData>();

    public static float GetAttackDamageMultiplier(AttackData attack)
    {
        if (attack != null && attackDamageMultipliers.ContainsKey(attack))
            return attackDamageMultipliers[attack];
        return 1f;
    }

    public static void MultiplyAttackDamage(AttackData attack, float amount)
    {
        attackDamageMultipliers[attack] = GetAttackDamageMultiplier(attack) * amount;
    }

    public static bool Owns(AttackData attack) { return ownedAttacks.Contains(attack); }

    public static void AddOwnedAttack(AttackData attack)
    {
        if (attack != null && !ownedAttacks.Contains(attack)) ownedAttacks.Add(attack);
    }

    public static bool HasTaken(UpgradeData upgrade) { return takenUpgrades.Contains(upgrade); }
    public static void MarkTaken(UpgradeData upgrade) { takenUpgrades.Add(upgrade); }

    // Runs every time you press Play, so upgrades never carry over between test runs
    // (needed because this project has Domain Reload turned off)
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        Reset();
        UnityEngine.Time.timeScale = 1f;
    }

    // Called when a new game starts so old upgrades don't carry over
    public static void Reset()
    {
        allDamageMultiplier = 1f;
        rangeMultiplier = 1f;
        cooldownMultiplier = 1f;
        moveSpeedMultiplier = 1f;
        bonusMaxHealth = 0;
        projectileRangeMultiplier = 1f;
        meleeRangeMultiplier = 1f;
        projectileSizeMultiplier = 1f;
        extraProjectiles = 0;
        piercingProjectiles = false;
        twinSlash = false;
        extraBlades = 0;
        extraChains = 0;
        ownedAttacks.Clear();
        attacksInitialized = false;
        attackDamageMultipliers.Clear();
        takenUpgrades.Clear();
    }
}
