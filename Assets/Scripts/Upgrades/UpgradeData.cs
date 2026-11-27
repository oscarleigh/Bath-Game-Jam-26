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
    PiercingShots,    // projectiles go through enemies
    TwinSlash,        // slash in front AND behind
    ExtraBlades,      // more Orbiting Blades                amount 3 = +3 blades (Blade Storm)
    ExtraChains,      // more Chain Lightning jumps          amount 4 = +4 jumps (Thunderstorm)
    Heal,             // heal part of your max HP right now  amount 0.75 = heal 75%
    WeaponRange,      // one weapon's range (set Target Attack) amount 1.2 = x1.2 (Aura: bigger circle)
    WeaponSize,       // one weapon's size (set Target Attack)  amount 1.2 = x1.2 (Blades: bigger AND further out)
    WeaponCooldown,   // one weapon attacks faster, but each pick is weaker than the last
                      //   amount 0.15 = first pick 15% faster (see RunStats.CooldownFalloff)
    PunchKnockback,   // punches push enemies away              amount 14 = push speed (Knockout Punch)
    AuraFields,       // small auras appear around the level    (Aura Fields; sizes are in AuraFieldSpawner)
    OuterBladeRing    // a second, wider ring of blades         amount 2 = 2 blades (Outer Ring)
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

    [Tooltip("Optional. This upgrade only shows up after you've taken that one (e.g. Outer Ring needs Blade Storm).")]
    public UpgradeData requiresUpgrade;

    [Tooltip("Tick for upgrades that can only be picked once per run (evolutions).")]
    public bool onlyOnce = false;

    [Tooltip("Optional. If filled in, this text is shown on the card instead of the automatic one.")]
    [TextArea] public string customDescription = "";

    // Upgrades to the Player themselves (health, speed, healing). Everything else
    // counts as a weapon upgrade. On small level-ups, the left card is always a
    // Player upgrade and the other two are weapon upgrades.
    public bool IsPlayerUpgrade =>
        type == UpgradeType.MaxHealth || type == UpgradeType.MoveSpeed || type == UpgradeType.Heal;

    // Weapon upgrades that boost EVERY weapon at once (Rage, Fast Hands). They
    // stack with the weapon-specific ones, so they're offered less often.
    public bool IsAllWeaponsUpgrade =>
        type == UpgradeType.AllDamage || type == UpgradeType.AttackSpeed || type == UpgradeType.Range;

    // Can this upgrade be offered right now?
    public bool IsAvailable()
    {
        if (onlyOnce && RunStats.HasTaken(this)) return false;
        if (requiresUpgrade != null && !RunStats.HasTaken(requiresUpgrade)) return false;

        // No point offering a heal when you're already at full health
        if (type == UpgradeType.Heal)
        {
            PlayerHealth player = Object.FindAnyObjectByType<PlayerHealth>();
            return player != null && !player.IsFullHealth;
        }

        if (type == UpgradeType.UnlockAttack)
            return targetAttack != null && !RunStats.Owns(targetAttack);

        if (targetAttack != null) return RunStats.Owns(targetAttack);

        return true;
    }

    // Text shown on the card, e.g. "Damage 1.0x -> 1.2x"
    public string GetDescription()
    {
        if (!string.IsNullOrEmpty(customDescription)) return customDescription;

        switch (type)
        {
            case UpgradeType.AttackDamage:
                float now = RunStats.GetAttackDamageMultiplier(targetAttack);
                return "Damage " + X(now) + " -> " + X(now * amount);
            case UpgradeType.AllDamage:
                return "All damage " + X(RunStats.allDamageMultiplier) + " -> " + X(RunStats.allDamageMultiplier * amount);
            case UpgradeType.Range:
                return "Range " + X(RunStats.rangeMultiplier) + " -> " + X(RunStats.rangeMultiplier * amount);
            case UpgradeType.AttackSpeed:
                return "Cooldown " + X(RunStats.cooldownMultiplier) + " -> " + X(RunStats.cooldownMultiplier * amount);
            case UpgradeType.MaxHealth:
                return "+" + amount + " max HP";
            case UpgradeType.MoveSpeed:
                return "Speed " + X(RunStats.moveSpeedMultiplier) + " -> " + X(RunStats.moveSpeedMultiplier * amount);
            case UpgradeType.ProjectileRange:
                return "Range " + X(RunStats.projectileRangeMultiplier) + " -> " + X(RunStats.projectileRangeMultiplier * amount);
            case UpgradeType.SlashRange:
                return "Range " + X(RunStats.meleeRangeMultiplier) + " -> " + X(RunStats.meleeRangeMultiplier * amount);
            case UpgradeType.ProjectileSize:
                return "Size " + X(RunStats.projectileSizeMultiplier) + " -> " + X(RunStats.projectileSizeMultiplier * amount);
            case UpgradeType.UnlockAttack:
                return "New weapon!";
            case UpgradeType.ExtraProjectiles:
                int shots = 1 + RunStats.extraProjectiles;
                return "Projectiles per shot " + shots + " -> " + (shots + Mathf.RoundToInt(amount));
            case UpgradeType.PiercingShots:
                return "Projectiles go through enemies";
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
                return "Heal " + Mathf.RoundToInt(amount * 100f) + "% of your max HP";
            case UpgradeType.WeaponRange:
                float range = RunStats.GetAttackRangeMultiplier(targetAttack);
                return "Range " + X(range) + " -> " + X(range * amount);
            case UpgradeType.WeaponSize:
                float size = RunStats.GetAttackSizeMultiplier(targetAttack);
                return "Size " + X(size) + " -> " + X(size * amount);
            case UpgradeType.WeaponCooldown:
                float cooldown = RunStats.GetAttackCooldownMultiplier(targetAttack);
                return "Cooldown " + X(cooldown) + " -> " + X(cooldown * RunStats.NextCooldownStep(targetAttack, amount));
        }
        return "";
    }

    // Called when the player clicks this card
    public void Apply()
    {
        RunStats.MarkTaken(this);

        switch (type)
        {
            case UpgradeType.AttackDamage:     RunStats.MultiplyAttackDamage(targetAttack, amount); break;
            case UpgradeType.AllDamage:        RunStats.allDamageMultiplier *= amount; break;
            case UpgradeType.Range:            RunStats.rangeMultiplier *= amount; break;
            case UpgradeType.AttackSpeed:      RunStats.cooldownMultiplier *= amount; break;
            case UpgradeType.MaxHealth:        RunStats.bonusMaxHealth += Mathf.RoundToInt(amount); break;
            case UpgradeType.MoveSpeed:        RunStats.moveSpeedMultiplier *= amount; break;
            case UpgradeType.ProjectileRange:  RunStats.projectileRangeMultiplier *= amount; break;
            case UpgradeType.SlashRange:       RunStats.meleeRangeMultiplier *= amount; break;
            case UpgradeType.ProjectileSize:   RunStats.projectileSizeMultiplier *= amount; break;
            case UpgradeType.UnlockAttack:     RunStats.AddOwnedAttack(targetAttack); break;
            case UpgradeType.ExtraProjectiles: RunStats.extraProjectiles += Mathf.RoundToInt(amount); break;
            case UpgradeType.PiercingShots:    RunStats.piercingProjectiles = true; break;
            case UpgradeType.TwinSlash:        RunStats.twinSlash = true; break;
            case UpgradeType.ExtraBlades:      RunStats.extraBlades += Mathf.RoundToInt(amount); break;
            case UpgradeType.ExtraChains:      RunStats.extraChains += Mathf.RoundToInt(amount); break;
            case UpgradeType.WeaponRange:      RunStats.MultiplyAttackRange(targetAttack, amount); break;
            case UpgradeType.WeaponSize:       RunStats.MultiplyAttackSize(targetAttack, amount); break;
            case UpgradeType.WeaponCooldown:   RunStats.TakeCooldownUpgrade(targetAttack, amount); break;
            case UpgradeType.PunchKnockback:   RunStats.punchKnockback += amount; break;
            case UpgradeType.AuraFields:       RunStats.auraFields = true; break;
            case UpgradeType.OuterBladeRing:   RunStats.outerRingBlades += Mathf.RoundToInt(amount); break;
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
            case UpgradeType.Heal:         if (health != null) health.Heal(Mathf.RoundToInt(health.maxHealth * amount)); break;
            // Everything else is read live from RunStats every attack, so nothing to do here
        }
    }

    // 1 -> "1.0x", 1.44 -> "1.44x"
    static string X(float value) { return value.ToString("0.0#") + "x"; }
}
