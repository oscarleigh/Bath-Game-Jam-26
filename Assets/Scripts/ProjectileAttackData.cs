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
}