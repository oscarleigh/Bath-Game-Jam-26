using UnityEngine;

// What an upgrade changes. Add a new line here if you want a new kind.
public enum UpgradeType
{
    AttackDamage,   // one attack only (set Target Attack)  amount 1.2 = x1.2
    AllDamage,      // every attack                         amount 1.2 = x1.2
    Range,          // every attack's range                 amount 1.2 = x1.2
    AttackSpeed,    // cooldown multiplier                  amount 0.8 = 20% faster
    MaxHealth,      // flat bonus                           amount 20  = +20 HP
    MoveSpeed,      // movement speed                       amount 1.1 = x1.1
    ProjectileRange,// projectile attacks only              amount 1.2 = x1.2
    SlashRange,     // melee/slash attacks only             amount 1.2 = x1.2
    ProjectileSize  // bigger projectiles + hitbox          amount 1.2 = x1.2
}

// One upgrade = one asset. Right-click in the Project window:
// Create > Upgrades > Upgrade
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Upgrades/Upgrade")]
public class UpgradeData : ScriptableObject
{
    public string upgradeName = "Upgrade";
    public Sprite icon;                 // picture shown on the card (attack sprite, or player sprite)
    public Color iconColor = Color.white;   // tint for the picture (white = normal)
    public UpgradeType type;
    public float amount = 1.2f;

    [Tooltip("Only used when Type is Attack Damage")]
    public AttackData targetAttack;

    // Text shown on the card, e.g. "Damage 1.0x -> 1.2x"
    public string GetDescription()
    {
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
        }
        return "";
    }

    // Called when the player clicks this card
    public void Apply()
    {
        switch (type)
        {
            case UpgradeType.AttackDamage: RunStats.MultiplyAttackDamage(targetAttack, amount); break;
            case UpgradeType.AllDamage:    RunStats.allDamageMultiplier *= amount; break;
            case UpgradeType.Range:        RunStats.rangeMultiplier *= amount; break;
            case UpgradeType.AttackSpeed:  RunStats.cooldownMultiplier *= amount; break;
            case UpgradeType.MaxHealth:    RunStats.bonusMaxHealth += Mathf.RoundToInt(amount); break;
            case UpgradeType.MoveSpeed:    RunStats.moveSpeedMultiplier *= amount; break;
            case UpgradeType.ProjectileRange: RunStats.projectileRangeMultiplier *= amount; break;
            case UpgradeType.SlashRange:      RunStats.meleeRangeMultiplier *= amount; break;
            case UpgradeType.ProjectileSize:  RunStats.projectileSizeMultiplier *= amount; break;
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
            case UpgradeType.Range:       if (attack != null) attack.MultiplyRange(amount); break;
            case UpgradeType.AttackSpeed: if (attack != null) attack.MultiplyCooldown(amount); break;
            case UpgradeType.MaxHealth:   if (health != null) health.AddMaxHealth(Mathf.RoundToInt(amount)); break;
            case UpgradeType.MoveSpeed:   if (movement != null) movement.playerSpeed *= amount; break;
            // Damage upgrades are read live every attack, so nothing to do here
        }
    }

    // 1 -> "1.0x", 1.44 -> "1.44x"
    static string X(float value) { return value.ToString("0.0#") + "x"; }
}
