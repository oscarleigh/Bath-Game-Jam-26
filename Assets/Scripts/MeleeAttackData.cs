using UnityEngine;

[CreateAssetMenu(fileName = "NewMelee", menuName = "Attacks/Melee Attack")]
public class MeleeAttackData : AttackData
{
    public float range = 1.5f;
    public float arcAngle = 90f;      // how wide the swing is, in degrees
    public LayerMask targetLayers;    // which layers this attack can hit
    public GameObject effectPrefab;

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        Vector2 playerPosition = player.transform.position;

        if (effectPrefab != null)
        {
            GameObject effect = Instantiate(effectPrefab, playerPosition + direction * (range * 0.5f), Quaternion.identity);
            Destroy(effect, 0.15f);
        }

        // Find everything inside a circle around the player
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            playerPosition,
            range * player.rangeMultiplier,
            targetLayers);

        foreach (Collider2D hit in hits)
        {
            // Direction from the player to this target
            Vector2 toTarget = (Vector2)hit.transform.position - playerPosition;

            // How far is the target from the direction we're swinging?
            float angle = Vector2.Angle(direction, toTarget);

            // Only hit targets inside the swing arc
            if (angle <= arcAngle / 2f)
            {
                Health health = hit.GetComponent<Health>();
                if (health != null)
                {
                    health.TakeDamage(finalDamage);
                }
            }
        }
    }
}