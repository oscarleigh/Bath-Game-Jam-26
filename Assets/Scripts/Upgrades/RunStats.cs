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
    public static bool explodingProjectiles = false;    // Exploding Fireballs: blow up on impact
    public static bool twinSlash = false;               // also slash behind you
    public static bool punchAllDirections = false;      // Four-Way Punch: punch forwards, backwards, left and right
    public static int extraBlades = 0;                  // Blade Storm
    public static int extraChains = 0;                  // Thunderstorm
    public static float punchKnockback = 0f;            // Knockout Punch: how hard punches push (0 = no knockback)
    public static bool auraFields = false;              // Aura Fields: small auras appear around you
    public static int outerRingBlades = 0;              // Outer Ring: blades in a second, wider ring
    public static int extraClouds = 0;                  // Toxic Storm: more poison clouds per cast
    public static bool poisonSpread = false;            // Spreading Plague: enemies killed by poison burst into a new cloud
    public static bool iciclePierce = false;            // Glacial Lance: icicles go through enemies
    public static bool icicleFreeze = false;            // Deep Freeze: icicle hits stop enemies dead (bosses are only slowed)

    // ---- Dash ----
    public static bool hasDash = false;                 // Dash legendary: Shift dashes
    public static float dashDistanceMultiplier = 1f;    // Longer Dash small upgrades
    public static float dashCooldownMultiplier = 1f;    // Quick Dash legendary: 0.5 = half the cooldown

    // ---- Pickups ----
    public static float magnetMultiplier = 1f;          // Magnet: pickup range multiplier
    public static bool magnetEverywhere = false;        // Super Magnet: pickups anywhere fly to you

    // ---- Ultras ----
    public static bool punchTornado = false;            // Tornado
    public static bool meteorStrike = false;            // Meteor Strike
    public static bool soulSiphon = false;              // Soul Siphon
    public static bool lightningOvercharge = false;     // Overcharge
    public static bool giantBlades = false;             // Giant Blades
    public static bool venom = false;                   // Venom
    public static bool hailstorm = false;               // Hailstorm

    // ---- Weapons the player owns this run ----
    // Filled from the Player's Attacks list the first time a Player spawns,
    // then new weapons from large upgrades get added here.
    public static List<AttackData> ownedAttacks = new List<AttackData>();
    public static bool attacksInitialized = false;

    // Multipliers for one specific attack (e.g. only the Fireball)
    static Dictionary<AttackData, float> attackDamageMultipliers = new Dictionary<AttackData, float>();
    static Dictionary<AttackData, float> attackRangeMultipliers = new Dictionary<AttackData, float>();
    static Dictionary<AttackData, float> attackSizeMultipliers = new Dictionary<AttackData, float>();
    static Dictionary<AttackData, float> attackDurationMultipliers = new Dictionary<AttackData, float>();
    static Dictionary<AttackData, float> attackCooldownMultipliers = new Dictionary<AttackData, float>();
    static Dictionary<AttackData, int> attackCooldownPicks = new Dictionary<AttackData, int>(); // how many cooldown upgrades each weapon has had

    // Weapon cooldown upgrades get weaker each time you take one: every pick is
    // this fraction as strong as the one before. 0.6 with a first pick of 15% faster
    // gives 15%, 9%, 5.4%, 3.2%... so you can never get to a zero cooldown.
    public const float CooldownFalloff = 0.6f;

    // Upgrades already picked, and how many times each (so "only once" upgrades
    // don't show again, and repeat picks can get weaker: UpgradeData.repeatFalloff)
    static Dictionary<UpgradeData, int> takenUpgrades = new Dictionary<UpgradeData, int>();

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

    public static float GetAttackRangeMultiplier(AttackData attack) { return Get(attackRangeMultipliers, attack); }
    public static void MultiplyAttackRange(AttackData attack, float amount) { attackRangeMultipliers[attack] = GetAttackRangeMultiplier(attack) * amount; }

    public static float GetAttackSizeMultiplier(AttackData attack) { return Get(attackSizeMultipliers, attack); }
    public static void MultiplyAttackSize(AttackData attack, float amount) { attackSizeMultipliers[attack] = GetAttackSizeMultiplier(attack) * amount; }

    public static float GetAttackDurationMultiplier(AttackData attack) { return Get(attackDurationMultipliers, attack); }
    public static void MultiplyAttackDuration(AttackData attack, float amount) { attackDurationMultipliers[attack] = GetAttackDurationMultiplier(attack) * amount; }

    public static float GetAttackCooldownMultiplier(AttackData attack) { return Get(attackCooldownMultipliers, attack); }

    // What the NEXT cooldown upgrade for this weapon would multiply its cooldown by.
    // firstReduction 0.15 = the first pick is 15% faster; later picks shrink by CooldownFalloff.
    public static float NextCooldownStep(AttackData attack, float firstReduction)
    {
        int picks = attack != null && attackCooldownPicks.ContainsKey(attack) ? attackCooldownPicks[attack] : 0;
        return 1f - firstReduction * UnityEngine.Mathf.Pow(CooldownFalloff, picks);
    }

    public static void TakeCooldownUpgrade(AttackData attack, float firstReduction)
    {
        attackCooldownMultipliers[attack] = GetAttackCooldownMultiplier(attack) * NextCooldownStep(attack, firstReduction);
        attackCooldownPicks[attack] = (attackCooldownPicks.ContainsKey(attack) ? attackCooldownPicks[attack] : 0) + 1;
    }

    // Looks up a weapon in one of the lists above. Weapons not in the list are 1 (unchanged).
    static float Get(Dictionary<AttackData, float> list, AttackData attack)
    {
        return attack != null && list.ContainsKey(attack) ? list[attack] : 1f;
    }

    public static bool Owns(AttackData attack) { return ownedAttacks.Contains(attack); }

    public static void AddOwnedAttack(AttackData attack)
    {
        if (attack != null && !ownedAttacks.Contains(attack)) ownedAttacks.Add(attack);
    }

    public static bool HasTaken(UpgradeData upgrade) { return takenUpgrades.ContainsKey(upgrade); }
    public static int TimesTaken(UpgradeData upgrade) { return takenUpgrades.TryGetValue(upgrade, out int times) ? times : 0; }
    public static void MarkTaken(UpgradeData upgrade) { takenUpgrades[upgrade] = TimesTaken(upgrade) + 1; }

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
        explodingProjectiles = false;
        twinSlash = false;
        punchAllDirections = false;
        extraBlades = 0;
        extraChains = 0;
        punchKnockback = 0f;
        auraFields = false;
        outerRingBlades = 0;
        extraClouds = 0;
        poisonSpread = false;
        iciclePierce = false;
        icicleFreeze = false;
        hasDash = false;
        dashDistanceMultiplier = 1f;
        dashCooldownMultiplier = 1f;
        magnetMultiplier = 1f;
        magnetEverywhere = false;
        punchTornado = false;
        meteorStrike = false;
        soulSiphon = false;
        lightningOvercharge = false;
        giantBlades = false;
        venom = false;
        hailstorm = false;
        ownedAttacks.Clear();
        attacksInitialized = false;
        attackDamageMultipliers.Clear();
        attackRangeMultipliers.Clear();
        attackSizeMultipliers.Clear();
        attackDurationMultipliers.Clear();
        attackCooldownMultipliers.Clear();
        attackCooldownPicks.Clear();
        takenUpgrades.Clear();
    }
}
