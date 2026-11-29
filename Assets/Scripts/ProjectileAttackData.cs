using UnityEngine;

[CreateAssetMenu(fileName = "NewProjectile", menuName = "Attacks/Projectile Attack")]
public class ProjectileAttackData : AttackData
{
    [Header("Projectile")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 8f;
    public float range = 8f;            // how far the projectile travels from where it spawns
    public float spawnOffset = 0.5f;    // how far from the player's centre it starts

    [Header("Multi-shot")]
    public float spreadAngle = 15f;     // degrees between shots when you have Triple Shot etc.

    [Header("Exploding Fireballs (evolution)")]
    public float explosionRadius = 2f;            // world units around the impact
    [Range(0f, 1f)]
    public float explosionDamageFraction = 0.6f;  // nearby enemies take this much of the hit's damage

    [Header("Meteor Strike (ultra)")]
    public float meteorMinInterval = 15f;       // seconds between meteors: a random time between these two
    public float meteorMaxInterval = 30f;
    public float meteorRadius = 6f;             // blast radius around the Player
    public float meteorDamageMultiplier = 4f;   // x the fireball's damage
    public float meteorWarning = 1.2f;          // seconds the shadow shows before it lands
    public float meteorSize = 2.5f;             // how big the meteor looks, in world units
    [Tooltip("PLACEHOLDER: Assets/Sprites/AttackSprites/meteor.png")]
    public Sprite meteorSprite;
    [Tooltip("PLACEHOLDER: Assets/Sprites/AttackSprites/meteor_shadow.png (scaled to the blast radius)")]
    public Sprite meteorShadowSprite;

    [Header("Visuals")]
    public float rotationOffset = 0f;   // degrees: image points up = -90, left = 180, down = 90

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        // 1 shot normally, more with Triple Shot. They fan out around the aim direction.
        int count = 1 + RunStats.extraProjectiles;
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) / 2f) * spreadAngle;
            Vector2 shotDirection = Quaternion.Euler(0, 0, offset) * direction;
            FireOne(player, shotDirection, finalDamage);
        }
    }

    void FireOne(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        // Work out the angle of the direction, in degrees
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // Start a little way out from the player, in the firing direction
        Vector3 spawnPosition = player.transform.position + (Vector3)(direction * spawnOffset);

        GameObject projectile = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.Euler(0, 0, angle + rotationOffset));

        // Bigger projectile from size upgrades (the hitbox grows with it)
        projectile.transform.localScale *= RunStats.projectileSizeMultiplier;

        // Distance = speed x time, so this makes it travel exactly "range" units
        float finalRange = FinalRange(player);
        float lifetime = finalRange / projectileSpeed;

        Projectile script = projectile.GetComponent<Projectile>();
        if (RunStats.explodingProjectiles)
            script.Launch(direction * projectileSpeed, finalDamage, lifetime, explosionRadius * player.rangeMultiplier, explosionDamageFraction);
        else
            script.Launch(direction * projectileSpeed, finalDamage, lifetime);
    }

    // Base range x every range upgrade (global + projectile-only)
    float FinalRange(PlayerAttack player)
    {
        return range * player.rangeMultiplier * RunStats.projectileRangeMultiplier;
    }

    // Shows the travel path and the projectile's hitbox when Gizmos is on
    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Vector3 start = player.transform.position + (Vector3)(direction * spawnOffset);
        Vector3 end = start + (Vector3)(direction * FinalRange(player));

        // Line showing how far the shot travels
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start, end);

        // The projectile's real hitbox at the start and at the end of its travel
        if (projectilePrefab == null) return;
        BoxCollider2D box = projectilePrefab.GetComponent<BoxCollider2D>();
        if (box == null) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Vector3 scale = projectilePrefab.transform.localScale * RunStats.projectileSizeMultiplier;
        Vector3 size = new Vector3(box.size.x * scale.x, box.size.y * scale.y, 0f);
        Vector3 offset = new Vector3(box.offset.x * scale.x, box.offset.y * scale.y, 0f);

        foreach (Vector3 position in new[] { start, end })
        {
            Gizmos.matrix = Matrix4x4.TRS(
                position, Quaternion.Euler(0, 0, angle + rotationOffset), Vector3.one);
            Gizmos.DrawWireCube(offset, size);
        }
        Gizmos.matrix = Matrix4x4.identity;
    }
}