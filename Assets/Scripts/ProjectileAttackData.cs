using UnityEngine;

[CreateAssetMenu(fileName = "NewProjectile", menuName = "Attacks/Projectile Attack")]
public class ProjectileAttackData : AttackData
{
    public GameObject projectilePrefab;
    public float projectileSpeed = 8f;

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        // Work out the angle of the direction, in degrees
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // Spawn the projectile rotated to face that direction
        GameObject projectile = Instantiate(
            projectilePrefab,
            player.transform.position,
            Quaternion.Euler(0, 0, angle));

        // Send it flying in the chosen direction
        Projectile script = projectile.GetComponent<Projectile>();
        script.Launch(direction * projectileSpeed, finalDamage);
    }

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Vector3 start = player.transform.position;
        Vector3 end = start + (Vector3)(direction);

        // Line showing how far the shot travels
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start, end);

        // The projectile's real hitbox at the start and at the end of its travel
        if (projectilePrefab == null) return;
        BoxCollider2D box = projectilePrefab.GetComponent<BoxCollider2D>();
        if (box == null) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Vector3 scale = projectilePrefab.transform.localScale;
        Vector3 size = new Vector3(box.size.x * scale.x, box.size.y * scale.y, 0f);
        Vector3 offset = new Vector3(box.offset.x * scale.x, box.offset.y * scale.y, 0f);

        foreach (Vector3 position in new[] { start, end })
        {
            Gizmos.matrix = Matrix4x4.TRS(position, Quaternion.Euler(0, 0, angle), Vector3.one);
            Gizmos.DrawWireCube(offset, size);
        }
        Gizmos.matrix = Matrix4x4.identity;
    }
}