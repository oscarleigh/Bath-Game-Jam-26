using UnityEngine;

[CreateAssetMenu(fileName = "NewProjectile", menuName = "Attacks/Projectile Attack")]
public class ProjectileAttackData : AttackData
{
    public GameObject projectilePrefab;
    public float projectileSpeed = 8f;

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        // Spawn the projectile at the player
        GameObject projectile = Instantiate(
            projectilePrefab, player.transform.position, Quaternion.identity);

        // Send it flying in the chosen direction
        Projectile script = projectile.GetComponent<Projectile>();
        script.Launch(direction * projectileSpeed, finalDamage);
    }
}