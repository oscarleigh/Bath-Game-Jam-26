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
        DrawDebugArc(playerPosition, direction, range * player.rangeMultiplier);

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

    // Draws the real damage area: two edge lines, a direction line, and the curved edge
    void DrawDebugArc(Vector2 origin, Vector2 direction, float radius)
    {
        float half = arcAngle / 2f;
        float duration = 0.2f;

        // Straight edges of the arc
        Vector2 leftEdge = Quaternion.Euler(0, 0, half) * direction;
        Vector2 rightEdge = Quaternion.Euler(0, 0, -half) * direction;
        Debug.DrawLine(origin, origin + leftEdge * radius, Color.red, duration);
        Debug.DrawLine(origin, origin + rightEdge * radius, Color.red, duration);

        // Direction of the punch
        Debug.DrawLine(origin, origin + direction * radius, Color.yellow, duration);

        // Curved outer edge, drawn as short line segments
        int segments = 20;
        Vector2 previousPoint = origin + rightEdge * radius;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -half + (arcAngle * i / segments);
            Vector2 point = origin + (Vector2)(Quaternion.Euler(0, 0, angle) * direction) * radius;
            Debug.DrawLine(previousPoint, point, Color.red, duration);
            previousPoint = point;
        }
}
}

