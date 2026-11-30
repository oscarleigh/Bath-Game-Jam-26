using UnityEngine;

[CreateAssetMenu(fileName = "NewMelee", menuName = "Attacks/Melee Attack")]
public class MeleeAttackData : AttackData
{
    [Header("Hit Area")]
    public float range = 1.5f;
    public float arcAngle = 90f;       // how wide the swing is, in degrees
    public LayerMask targetLayers;     // which layers this attack can hit

    [Header("Visuals")]
    public GameObject effectPrefab;          // your sprite or animation
    public float effectDuration = 0.15f;     // how long the effect stays
    public float spriteDesignRange = 1.5f;   // how far your sprite reaches from its pivot at scale 1
    public float effectOffset = 0.5f;   // how far from the player's centre the slash starts

    [Header("Debug")]
    public bool showDebugArc = true;   // red lines showing the real hit area

    [Header("Tornado (ultra)")]
    [Range(0f, 1f)] public float tornadoChance = 0.2f;   // chance each punch launches one
    public float tornadoSpeed = 4f;                      // world units per second
    public float tornadoLifetime = 2.5f;                 // seconds before it dies out
    public float tornadoRadius = 1.5f;
    [Range(0f, 2f)] public float tornadoDamageFraction = 0.5f;   // of the punch's damage, every 0.25 s
    public float tornadoPush = 12f;                      // how hard it blows enemies back
    [Tooltip("Assets/Sprites/AttackSprites/tornado.png")]
    public Sprite tornadoSprite;

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        Swing(player, direction, finalDamage);

        // Twin Slash evolution: a second swing behind you (Four-Way Punch includes this)
        if (RunStats.twinSlash || RunStats.punchAllDirections) Swing(player, -direction, finalDamage);

        // Four-Way Punch evolution: left and right too
        if (RunStats.punchAllDirections)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);   // the aim turned 90 degrees
            Swing(player, side, finalDamage);
            Swing(player, -side, finalDamage);
        }

        // Tornado ultra: sometimes a tornado flies out the way you punched
        if (RunStats.punchTornado && Random.value < tornadoChance)
        {
            Vector2 start = (Vector2)player.transform.position + direction * effectOffset;
            Tornado.Launch(this, start, direction, Mathf.RoundToInt(finalDamage * tornadoDamageFraction));
        }
    }

    const float KnockbackSeconds = 0.15f; // how long a punched enemy flies back for

    void Swing(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        Vector2 playerPosition = player.transform.position;
        float finalRange = FinalRange(player);

        SpawnEffect(playerPosition, direction, finalRange);

        if (showDebugArc)
        {
            DrawDebugArc(playerPosition, direction, finalRange);
        }

        // Find everything inside a circle around the player
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            playerPosition, finalRange, targetLayers);

        foreach (Collider2D hit in hits)
        {
            // Direction from the player to this target
            Vector2 toTarget = (Vector2)hit.transform.position - playerPosition;

            // Only hit targets inside the swing arc
            float angle = Vector2.Angle(direction, toTarget);
            if (angle <= arcAngle / 2f)
            {
                Health health = hit.GetComponent<Health>();
                if (health != null)
                {
                    health.TakeDamage(finalDamage);
                }

                // Knockout Punch evolution: shove the enemy away from the Player
                if (RunStats.punchKnockback > 0f)
                {
                    EnemyChase chase = hit.GetComponent<EnemyChase>();
                    if (chase != null) chase.Knockback(toTarget.normalized * RunStats.punchKnockback, KnockbackSeconds);
                }
            }
        }
    }

    // Base range x every range upgrade (global + slash-only)
    float FinalRange(PlayerAttack player)
    {
        return range * player.rangeMultiplier * RunStats.meleeRangeMultiplier;
    }

    // Spawns your art, rotated to the swing direction and scaled to the real range
    void SpawnEffect(Vector2 origin, Vector2 direction, float finalRange)
    {
        // No prefab assigned, so no visual
        if (effectPrefab == null) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // How much bigger than normal the range is. The offset grows by the same amount,
        // so the whole slash scales out from the player and stays matched to the hit area.
        float growth = finalRange / range;

        GameObject effect = Instantiate(
            effectPrefab, origin + direction * effectOffset * growth, Quaternion.Euler(0, 0, angle));

        effect.transform.localScale = Vector3.one * (finalRange / spriteDesignRange);

        Destroy(effect, effectDuration);
    }

    // Draws the real damage area as lines
    void DrawDebugArc(Vector2 origin, Vector2 direction, float radius)
    {
        float half = arcAngle / 2f;
        float duration = 0.2f;

        Vector2 leftEdge = Quaternion.Euler(0, 0, half) * direction;
        Vector2 rightEdge = Quaternion.Euler(0, 0, -half) * direction;
        Debug.DrawLine(origin, origin + leftEdge * radius, Color.red, duration);
        Debug.DrawLine(origin, origin + rightEdge * radius, Color.red, duration);
        Debug.DrawLine(origin, origin + direction * radius, Color.yellow, duration);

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

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Vector3 origin = player.transform.position;
        float radius = FinalRange(player);
        float half = arcAngle / 2f;

        Vector3 leftEdge = Quaternion.Euler(0, 0, half) * (Vector3)direction;
        Vector3 rightEdge = Quaternion.Euler(0, 0, -half) * (Vector3)direction;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + leftEdge * radius);
        Gizmos.DrawLine(origin, origin + rightEdge * radius);

        // Curved outer edge
        int segments = 20;
        Vector3 previous = origin + rightEdge * radius;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -half + arcAngle * i / segments;
            Vector3 point = origin + Quaternion.Euler(0, 0, angle) * (Vector3)direction * radius;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
    }
}