using UnityEngine;

// A sniper-style weapon: fires a tiny, very fast icicle where you aim (IJKL).
// Slow to fire but hits hard, and chills whatever it hits: the enemy is slowed
// for a moment and turns slightly blue.
//
// Upgrades that work on it:
//   Sharper Icicles (damage), Quick Freeze (cooldown), Eagle Eye (range),
//   Deep Chill (chill lasts longer)
//   Glacial Lance (icicles go through enemies), Deep Freeze (hits freeze enemies solid)
[CreateAssetMenu(fileName = "NewIcicle", menuName = "Attacks/Icicle Attack")]
public class IcicleAttackData : AttackData
{
    [Header("Shot")]
    [Tooltip("World units per second. Fast, like a sniper round.")]
    public float projectileSpeed = 22f;
    [Tooltip("How far the icicle flies before it disappears.")]
    public float range = 7.5f;
    [Tooltip("How far from the Player's centre the icicle starts.")]
    public float spawnOffset = 0.6f;
    [Tooltip("Radius of the hitbox. Small = you have to aim.")]
    public float hitRadius = 0.12f;
    public LayerMask targetLayers;

    [Header("Chill")]
    [Tooltip("Speed multiplier while chilled. 0.5 = half speed.")]
    [Range(0f, 1f)] public float slowMultiplier = 0.5f;
    [Tooltip("Seconds an enemy stays chilled.")]
    public float slowDuration = 1f;
    [Tooltip("Colour a chilled enemy is tinted. Nearer white = subtler.")]
    public Color chillTint = new Color(0.6f, 0.8f, 1f, 1f);

    [Header("Visuals")]
    [Tooltip("PLACEHOLDER: Assets/Sprites/AttackSprites/icicle.png. Draw it pointing RIGHT.")]
    public Sprite icicleSprite;
    [Tooltip("How long the icicle looks, in world units (the picture is scaled to this).")]
    public float icicleLength = 0.7f;
    public int sortingOrder = 5;

    public float FinalRange(PlayerAttack player)
    {
        return range * player.rangeMultiplier * RunStats.GetAttackRangeMultiplier(this);
    }

    // Deep Chill makes it last longer
    public float FinalSlowDuration()
    {
        return slowDuration * RunStats.GetAttackDurationMultiplier(this);
    }

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        Vector2 start = (Vector2)player.transform.position + direction * spawnOffset;
        Icicle.Fire(this, start, direction, FinalRange(player), finalDamage);
    }

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Vector3 start = player.transform.position + (Vector3)(direction * spawnOffset);
        Vector3 end = start + (Vector3)(direction * FinalRange(player));
        Gizmos.color = new Color(0.6f, 0.85f, 1f);
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(end, hitRadius);
    }
}
