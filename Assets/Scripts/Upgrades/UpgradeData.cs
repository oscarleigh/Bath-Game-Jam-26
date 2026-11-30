using System.Collections.Generic;
using UnityEngine;

// What an upgrade changes. Add new kinds at the END of this list
// (the upgrade files store the position number, so don't reorder).
public enum UpgradeType
{
    AttackDamage,     // one attack only (set Target Attack)  amount 1.2 = x1.2
    AllDamage,        // every attack                         amount 1.2 = x1.2
    Range,            // every attack's range                 amount 1.2 = x1.2
    AttackSpeed,      // cooldown multiplier                  amount 0.8 = 20% faster
    MaxHealth,        // flat bonus                           amount 20  = +20 HP
    MoveSpeed,        // movement speed                       amount 1.1 = x1.1
    ProjectileRange,  // projectile attacks only              amount 1.2 = x1.2
    SlashRange,       // melee/slash attacks only             amount 1.2 = x1.2
    ProjectileSize,   // bigger projectiles + hitbox          amount 1.2 = x1.2
    UnlockAttack,     // gives the player Target Attack as a new weapon
    ExtraProjectiles, // more projectiles per shot            amount 2   = 1 -> 3 (Triple Shot)
    ExplodingShots,   // projectiles explode on impact, hurting enemies nearby (Exploding Fireballs)
    TwinSlash,        // slash in front AND behind
    ExtraBlades,      // more Orbiting Blades                amount 3 = +3 blades (Blade Storm)
    ExtraChains,      // more Chain Lightning jumps          amount 4 = +4 jumps (Thunderstorm)
    Heal,             // heal part of your MISSING HP now    amount 0.75 = heal 75% of what you've lost
    WeaponRange,      // one weapon's range (set Target Attack) amount 1.2 = x1.2 (Aura: bigger circle)
    WeaponSize,       // one weapon's size (set Target Attack)  amount 1.2 = x1.2 (Blades: bigger AND further out)
    WeaponCooldown,   // one weapon attacks faster, but each pick is weaker than the last
                      //   amount 0.15 = first pick 15% faster (see RunStats.CooldownFalloff)
    PunchKnockback,   // punches push enemies away              amount 14 = push speed (Knockout Punch)
    AuraFields,       // small auras appear around the level    (Aura Fields; sizes are in AuraFieldSpawner)
    OuterBladeRing,   // a second, wider ring of blades         amount 2 = 2 blades (Outer Ring)
    ExtraClouds,      // more poison puffs per shot, fanned out amount 2 = +2 puffs (Toxic Storm)
    WeaponDuration,   // one weapon's effects last longer (set Target Attack) amount 1.25 = x1.25 (Lingering Fumes)
    PoisonSpread,     // enemies killed by poison leave a cloud behind (Spreading Plague)
    IciclePierce,     // icicles go through enemies             (Glacial Lance)
    IcicleFreeze,     // icicle hits freeze enemies solid       (Deep Freeze; bosses are only slowed)

    // ---- Ultras: one per weapon, need that weapon's legendaries first ----
    PunchTornado,     // punches sometimes launch a tornado     (Tornado)
    MeteorStrike,     // a meteor lands on the Player every 15-30 s (Meteor Strike)
    SoulSiphon,       // enemies killed by the aura heal you    (Soul Siphon)
    LightningOvercharge, // lightning hits sometimes do triple damage (Overcharge)
    GiantBlades,      // blades twice as big, orbiting further out (Giant Blades)
    Venom,            // enemies stay poisoned after leaving the gas (Venom)
    Hailstorm,        // hail on screen every 15-30 s: slows + small damage (Hailstorm)

    // ---- Pickups ----
    Magnet,           // XP/health pickup range x amount        amount 4 = 4x range (Magnet)
    MagnetEverywhere, // pickups anywhere on the map fly to you (Super Magnet; needs Magnet)
    PunchAllDirections, // each punch also hits left, right and behind (Four-Way Punch)

    // ---- Dash ----
    UnlockDash,       // Shift dashes the way you're moving     (Dash)
    DashDistance,     // dash goes further                      amount 1.25 = x1.25 (Longer Dash; needs Dash)
    DashCooldown      // dash cooldown multiplier               amount 0.5 = half (Quick Dash; needs Dash)
}

// One upgrade = one asset. Right-click in the Project window:
// Create > Upgrades > Upgrade
//   Small upgrades go in   Assets/Resources/Upgrades
//   Large upgrades go in   Assets/Resources/LargeUpgrades
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Upgrades/Upgrade")]
public class UpgradeData : ScriptableObject
{
    public string upgradeName = "Upgrade";
    public Sprite icon;                     // picture shown on the card (attack sprite, or player sprite)
    public Color iconColor = Color.white;   // tint for the picture (white = normal)
    public UpgradeType type;
    public float amount = 1.2f;

    [Tooltip("The weapon this upgrade is about. The upgrade only shows up if you OWN this weapon " +
             "(for Unlock Attack: only if you DON'T own it yet). Leave empty for upgrades that are always allowed.")]
    public AttackData targetAttack;

    [Tooltip("Optional. This upgrade only shows up after you've taken ALL of these (e.g. an ultra needs both of its weapon's legendaries).")]
    public List<UpgradeData> requiresUpgrades = new List<UpgradeData>();

    [Tooltip("Tick for ultra upgrades: shown with the ULTRA tag and their own card colour.")]
    public bool isUltra = false;

    [Tooltip("Tick for upgrades that can only be picked once per run (evolutions).")]
    public bool onlyOnce = false;

    [Tooltip("For 'x' multiplier upgrades you can take more than once: each extra pick is this fraction as strong " +
             "as the one before. 1 = every pick the same. 0.6 with Amount 1.4 gives +40%, then +24%, +14%, +9%...")]
    [Range(0f, 1f)] public float repeatFalloff = 1f;

    [Tooltip("Optional. If filled in, this text is shown on the card instead of the automatic one.")]
    [TextArea] public string customDescription = "";

    // Upgrades to the Player themselves (health, speed, healing). Everything else
    // counts as a weapon upgrade. On small level-ups, the left card is always a
    // Player upgrade and the other two are weapon upgrades.
    public bool IsPlayerUpgrade =>
        type == UpgradeType.MaxHealth || type == UpgradeType.MoveSpeed || type == UpgradeType.Heal
        || type == UpgradeType.DashDistance;

    // Weapon upgrades that boost EVERY weapon at once (Rage, Fast Hands). They
    // stack with the weapon-specific ones, so they're offered less often.
    public bool IsAllWeaponsUpgrade =>
        type == UpgradeType.AllDamage || type == UpgradeType.AttackSpeed || type == UpgradeType.Range;

    // Weapon cooldown upgrades smaller than this (0.02 = 2% faster) are no longer offered
    const float MinCooldownStep = 0.02f;

    // Can this upgrade be offered right now?
    public bool IsAvailable()
    {
        if (onlyOnce && RunStats.HasTaken(this)) return false;
        foreach (UpgradeData required in requiresUpgrades)
            if (required != null && !RunStats.HasTaken(required)) return false;

        // No point offering a heal when you're already at full health
        if (type == UpgradeType.Heal)
        {
            PlayerHealth player = Object.FindAnyObjectByType<PlayerHealth>();
            return player != null && !player.IsFullHealth;
        }

        if (type == UpgradeType.UnlockAttack)
            return targetAttack != null && !RunStats.Owns(targetAttack);

        // Weapon cooldown upgrades get weaker with every pick. Once the next one would
        // speed the weapon up by less than MinCooldownStep, it's not worth a card
        // (the card would read e.g. "Cooldown 0.69x -> 0.69x").
        if (type == UpgradeType.WeaponCooldown && 1f - RunStats.NextCooldownStep(targetAttack, amount) < MinCooldownStep)
            return false;

        if (targetAttack != null) return RunStats.Owns(targetAttack);

        return true;
    }

    // The multiplier the NEXT pick of this upgrade gives: Amount the first time,
    // then weaker each time you take it again if Repeat Falloff is below 1.
    // e.g. Amount 1.4, falloff 0.6: x1.4, then x1.24, then x1.144...
    // (Works for cooldowns too: Amount 0.8 = 20% faster, then 12%, then 7.2%...)
    float NextMultiplier => 1f + (amount - 1f) * Mathf.Pow(repeatFalloff, RunStats.TimesTaken(this));

    // Text shown on the card, e.g. "Damage 1.0x -> 1.2x"
    public string GetDescription()
    {
        if (!string.IsNullOrEmpty(customDescription)) return customDescription;

        switch (type)
        {
            case UpgradeType.AttackDamage:
                float now = RunStats.GetAttackDamageMultiplier(targetAttack);
                return "Damage " + X(now) + " -> " + X(now * NextMultiplier);
            case UpgradeType.AllDamage:
                return "All damage " + X(RunStats.allDamageMultiplier) + " -> " + X(RunStats.allDamageMultiplier * NextMultiplier);
            case UpgradeType.Range:
                return "Range " + X(RunStats.rangeMultiplier) + " -> " + X(RunStats.rangeMultiplier * NextMultiplier);
            case UpgradeType.AttackSpeed:
                return "Cooldown " + X(RunStats.cooldownMultiplier) + " -> " + X(RunStats.cooldownMultiplier * NextMultiplier);
            case UpgradeType.MaxHealth:
                return "+" + amount + " max HP";
            case UpgradeType.MoveSpeed:
                return "Speed " + X(RunStats.moveSpeedMultiplier) + " -> " + X(RunStats.moveSpeedMultiplier * NextMultiplier);
            case UpgradeType.ProjectileRange:
                return "Range " + X(RunStats.projectileRangeMultiplier) + " -> " + X(RunStats.projectileRangeMultiplier * NextMultiplier);
            case UpgradeType.SlashRange:
                return "Range " + X(RunStats.meleeRangeMultiplier) + " -> " + X(RunStats.meleeRangeMultiplier * NextMultiplier);
            case UpgradeType.ProjectileSize:
                return "Size " + X(RunStats.projectileSizeMultiplier) + " -> " + X(RunStats.projectileSizeMultiplier * NextMultiplier);
            case UpgradeType.UnlockAttack:
                return "New weapon!";
            case UpgradeType.ExtraProjectiles:
                int shots = 1 + RunStats.extraProjectiles;
                return "Projectiles per shot " + shots + " -> " + (shots + Mathf.RoundToInt(amount));
            case UpgradeType.ExplodingShots:
                return "Fireballs explode on impact, hurting enemies nearby";
            case UpgradeType.TwinSlash:
                return "Also slash behind you";
            case UpgradeType.ExtraBlades:
                OrbitAttackData orbit = targetAttack as OrbitAttackData;
                int blades = (orbit != null ? orbit.bladeCount : 0) + RunStats.extraBlades;
                return "Blades " + blades + " -> " + (blades + Mathf.RoundToInt(amount));
            case UpgradeType.ExtraChains:
                LightningAttackData lightning = targetAttack as LightningAttackData;
                int jumps = (lightning != null ? lightning.chains : 0) + RunStats.extraChains;
                return "Chain jumps " + jumps + " -> " + (jumps + Mathf.RoundToInt(amount));
            case UpgradeType.Heal:
                return "Heal " + Mathf.RoundToInt(amount * 100f) + "% of your missing HP";
            case UpgradeType.WeaponRange:
                float range = RunStats.GetAttackRangeMultiplier(targetAttack);
                return "Range " + X(range) + " -> " + X(range * NextMultiplier);
            case UpgradeType.WeaponSize:
                float size = RunStats.GetAttackSizeMultiplier(targetAttack);
                return "Size " + X(size) + " -> " + X(size * NextMultiplier);
            case UpgradeType.WeaponCooldown:
                float cooldown = RunStats.GetAttackCooldownMultiplier(targetAttack);
                return "Cooldown " + X(cooldown) + " -> " + X(cooldown * RunStats.NextCooldownStep(targetAttack, amount));
            case UpgradeType.ExtraClouds:
                PoisonCloudAttackData poison = targetAttack as PoisonCloudAttackData;
                int clouds = (poison != null ? poison.cloudsPerCast : 1) + RunStats.extraClouds;
                return "Puffs per shot " + clouds + " -> " + (clouds + Mathf.RoundToInt(amount));
            case UpgradeType.WeaponDuration:
                float duration = RunStats.GetAttackDurationMultiplier(targetAttack);
                return "Duration " + X(duration) + " -> " + X(duration * NextMultiplier);
            case UpgradeType.PoisonSpread:
                return "Enemies killed by poison leave a cloud behind";
            case UpgradeType.IciclePierce:
                return "Icicles go through enemies";
            case UpgradeType.IcicleFreeze:
                return "Icicle hits freeze enemies solid (bosses are only slowed)";
            case UpgradeType.PunchTornado:
                return "Punches have a 20% chance to launch a tornado that blows enemies back";
            case UpgradeType.MeteorStrike:
                return "Every 15-30 seconds a meteor crashes down on you, blasting enemies around you";
            case UpgradeType.SoulSiphon:
                return "Every enemy killed by your aura heals you";
            case UpgradeType.LightningOvercharge:
                return "Lightning hits have a 25% chance to do triple damage";
            case UpgradeType.GiantBlades:
                return "Blades are twice as big";
            case UpgradeType.Venom:
                return "Enemies stay poisoned after leaving the gas, taking half damage";
            case UpgradeType.UnlockDash:
                return "Press SHIFT to dash (every " + Mathf.RoundToInt(PlayerMovementScript.BaseDashCooldown) + " s)";
            case UpgradeType.DashDistance:
                return "Dash distance " + X(RunStats.dashDistanceMultiplier) + " -> " + X(RunStats.dashDistanceMultiplier * NextMultiplier);
            case UpgradeType.DashCooldown:
                float dashNow = PlayerMovementScript.BaseDashCooldown * RunStats.dashCooldownMultiplier;
                return "Dash every " + dashNow.ToString("0.#") + " s -> " + (dashNow * amount).ToString("0.#") + " s";
            case UpgradeType.PunchAllDirections:
                return "Every punch hits in all 4 directions";
            case UpgradeType.Magnet:
                return "Pick up XP from " + Mathf.RoundToInt(amount) + "x further away";
            case UpgradeType.MagnetEverywhere:
                return "XP from anywhere on the map flies to you";
            case UpgradeType.Hailstorm:
                return "Every 15-30 seconds hail hits every enemy on screen, slowing and hurting them";
        }
        return "";
    }

    // Called when the player clicks this card
    public void Apply()
    {
        float step = NextMultiplier; // worked out before this pick is counted
        RunStats.MarkTaken(this);

        switch (type)
        {
            case UpgradeType.AttackDamage:     RunStats.MultiplyAttackDamage(targetAttack, step); break;
            case UpgradeType.AllDamage:        RunStats.allDamageMultiplier *= step; break;
            case UpgradeType.Range:            RunStats.rangeMultiplier *= step; break;
            case UpgradeType.AttackSpeed:      RunStats.cooldownMultiplier *= step; break;
            case UpgradeType.MaxHealth:        RunStats.bonusMaxHealth += Mathf.RoundToInt(amount); break;
            case UpgradeType.MoveSpeed:        RunStats.moveSpeedMultiplier *= step; break;
            case UpgradeType.ProjectileRange:  RunStats.projectileRangeMultiplier *= step; break;
            case UpgradeType.SlashRange:       RunStats.meleeRangeMultiplier *= step; break;
            case UpgradeType.ProjectileSize:   RunStats.projectileSizeMultiplier *= step; break;
            case UpgradeType.UnlockAttack:     RunStats.AddOwnedAttack(targetAttack); break;
            case UpgradeType.ExtraProjectiles: RunStats.extraProjectiles += Mathf.RoundToInt(amount); break;
            case UpgradeType.ExplodingShots:   RunStats.explodingProjectiles = true; break;
            case UpgradeType.TwinSlash:        RunStats.twinSlash = true; break;
            case UpgradeType.ExtraBlades:      RunStats.extraBlades += Mathf.RoundToInt(amount); break;
            case UpgradeType.ExtraChains:      RunStats.extraChains += Mathf.RoundToInt(amount); break;
            case UpgradeType.WeaponRange:      RunStats.MultiplyAttackRange(targetAttack, step); break;
            case UpgradeType.WeaponSize:       RunStats.MultiplyAttackSize(targetAttack, step); break;
            case UpgradeType.WeaponCooldown:   RunStats.TakeCooldownUpgrade(targetAttack, amount); break;
            case UpgradeType.PunchKnockback:   RunStats.punchKnockback += amount; break;
            case UpgradeType.AuraFields:       RunStats.auraFields = true; break;
            case UpgradeType.OuterBladeRing:   RunStats.outerRingBlades += Mathf.RoundToInt(amount); break;
            case UpgradeType.ExtraClouds:      RunStats.extraClouds += Mathf.RoundToInt(amount); break;
            case UpgradeType.WeaponDuration:   RunStats.MultiplyAttackDuration(targetAttack, step); break;
            case UpgradeType.PoisonSpread:     RunStats.poisonSpread = true; break;
            case UpgradeType.IciclePierce:     RunStats.iciclePierce = true; break;
            case UpgradeType.IcicleFreeze:     RunStats.icicleFreeze = true; break;
            case UpgradeType.PunchTornado:     RunStats.punchTornado = true; break;
            case UpgradeType.MeteorStrike:     RunStats.meteorStrike = true; break;
            case UpgradeType.SoulSiphon:       RunStats.soulSiphon = true; break;
            case UpgradeType.LightningOvercharge: RunStats.lightningOvercharge = true; break;
            case UpgradeType.GiantBlades:      RunStats.giantBlades = true; break;
            case UpgradeType.Venom:            RunStats.venom = true; break;
            case UpgradeType.Hailstorm:        RunStats.hailstorm = true; break;
            case UpgradeType.Magnet:           RunStats.magnetMultiplier *= amount; break;
            case UpgradeType.MagnetEverywhere: RunStats.magnetEverywhere = true; break;
            case UpgradeType.PunchAllDirections: RunStats.punchAllDirections = true; break;
            case UpgradeType.UnlockDash:       RunStats.hasDash = true; break;
            case UpgradeType.DashDistance:     RunStats.dashDistanceMultiplier *= step; break;
            case UpgradeType.DashCooldown:     RunStats.dashCooldownMultiplier *= amount; break;
        }
    }

    // Also upgrade a player that's already in the scene (new players read RunStats when they spawn)
    public void ApplyToLivePlayer()
    {
        PlayerAttack attack = Object.FindAnyObjectByType<PlayerAttack>();
        PlayerHealth health = Object.FindAnyObjectByType<PlayerHealth>();
        PlayerMovementScript movement = Object.FindAnyObjectByType<PlayerMovementScript>();

        switch (type)
        {
            case UpgradeType.Range:        if (attack != null) attack.MultiplyRange(amount); break;
            case UpgradeType.AttackSpeed:  if (attack != null) attack.MultiplyCooldown(amount); break;
            case UpgradeType.MaxHealth:    if (health != null) health.AddMaxHealth(Mathf.RoundToInt(amount)); break;
            case UpgradeType.MoveSpeed:    if (movement != null) movement.playerSpeed *= amount; break;
            case UpgradeType.UnlockAttack: if (attack != null) attack.AddAttack(targetAttack); break;
            case UpgradeType.Heal:         if (health != null) health.Heal(Mathf.CeilToInt((health.maxHealth - health.CurrentHealth) * amount)); break;
            // Everything else is read live from RunStats every attack, so nothing to do here
        }
    }

    // 1 -> "1.0x", 1.44 -> "1.44x"
    static string X(float value) { return value.ToString("0.0#") + "x"; }
}
