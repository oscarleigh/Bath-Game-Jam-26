using UnityEngine;

// Sprays a puff of poison gas in the direction you aim (IJKL). The gas drifts
// out from the Player, slowing down as it goes, hurts every enemy it passes
// over, then fades away after half a second.
//
// Upgrades that work on it:
//   Toxic Potency (damage), Quick Brew (cooldown), Bigger Clouds (size),
//   Lingering Fumes (gas lasts longer)
//   Toxic Storm (more puffs per shot, fanned out), Spreading Plague (kills leave a cloud behind)
[CreateAssetMenu(fileName = "NewPoisonCloud", menuName = "Attacks/Poison Cloud Attack")]
public class PoisonCloudAttackData : AttackData
{
    [Header("Shot")]
    [Tooltip("How far the gas drifts from the Player before it stops.")]
    public float range = 4f;
    [Tooltip("How far from the Player's centre the gas starts.")]
    public float spawnOffset = 0.5f;
    [Tooltip("Puffs per shot (more with Toxic Storm). They fan out around the aim direction.")]
    public int cloudsPerCast = 1;
    [Tooltip("Degrees between puffs when there's more than one.")]
    public float spreadAngle = 20f;
    public LayerMask targetLayers;

    [Header("Gas")]
    [Tooltip("Radius of the gas, in world units.")]
    public float cloudRadius = 1.5f;
    [Tooltip("Seconds the gas lingers before it disappears.")]
    public float cloudDuration = 0.5f;
    [Tooltip("Seconds between each time the gas hurts the enemies inside it. Damage is per tick.")]
    public float tickInterval = 0.25f;

    [Header("Spreading Plague (evolution)")]
    [Tooltip("Size of the cloud an enemy leaves behind, compared to the gas.")]
    [Range(0.1f, 1f)] public float spreadSizeFraction = 0.6f;
    [Tooltip("Seconds that cloud stays where the enemy died.")]
    public float spreadDuration = 1.5f;

    [Header("Venom (ultra)")]
    [Tooltip("Seconds an enemy stays poisoned after leaving the gas.")]
    public float venomDuration = 3f;
    [Tooltip("Venom damage per tick, compared to the gas. 0.5 = half.")]
    [Range(0f, 1f)] public float venomDamageFraction = 0.5f;

    [Header("Visuals")]
    [Tooltip("PLACEHOLDER: Assets/Sprites/AttackSprites/poison_cloud.png. Any size works, it's scaled to the gas.")]
    public Sprite cloudSprite;
    [Tooltip("Tint for the sprite. Lower alpha = more see-through.")]
    public Color cloudColor = new Color(1f, 1f, 1f, 0.75f);
    [Tooltip("Draw order. -1 = under the Player and enemies, like the Aura.")]
    public int sortingOrder = -1;

    public int TotalClouds { get { return cloudsPerCast + RunStats.extraClouds; } }

    public float FinalRange(PlayerAttack player)
    {
        return range * player.rangeMultiplier * RunStats.GetAttackRangeMultiplier(this);
    }

    // Bigger Clouds and the all-weapons range upgrade both make the gas wider
    public float FinalRadius(PlayerAttack player)
    {
        return cloudRadius * player.rangeMultiplier * RunStats.GetAttackSizeMultiplier(this);
    }

    public float FinalDuration()
    {
        return cloudDuration * RunStats.GetAttackDurationMultiplier(this);
    }

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        int count = TotalClouds;
        for (int i = 0; i < count; i++)
        {
            // Fan the puffs out evenly around the aim direction
            float offset = (i - (count - 1) / 2f) * spreadAngle;
            Vector2 puffDirection = Quaternion.Euler(0f, 0f, offset) * direction;

            Vector2 start = (Vector2)player.transform.position + puffDirection * spawnOffset;
            PoisonCloud.Shoot(this, start, puffDirection * FinalRange(player),
                FinalRadius(player), finalDamage, FinalDuration());
        }
    }

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Gizmos.color = new Color(0.4f, 0.9f, 0.2f);
        Vector3 start = player.transform.position + (Vector3)(direction * spawnOffset);
        Vector3 end = start + (Vector3)(direction * FinalRange(player));
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(end, FinalRadius(player));
    }
}
