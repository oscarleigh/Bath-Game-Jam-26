using System.Collections.Generic;
using UnityEngine;

// Zaps the nearest enemy, then the bolt jumps to the next nearest, and so on.
[CreateAssetMenu(fileName = "NewLightning", menuName = "Attacks/Lightning Attack")]
public class LightningAttackData : AttackData
{
    [Header("Targeting")]
    public float range = 8f;                  // how far away the first target can be
    public int chains = 2;                    // extra jumps after the first hit (more with Thunderstorm)
    public float chainRange = 5f;             // how far each jump can reach
    [Range(0f, 1f)]
    public float chainDamageFalloff = 0.8f;   // each jump does this much of the previous jump's damage
    public LayerMask targetLayers;

    [Header("Visuals")]
    public Color boltColor = new Color(0.55f, 0.85f, 1f);
    public float boltWidth = 0.15f;
    public float boltDuration = 0.18f;

    [Header("Overcharge (ultra)")]
    [Range(0f, 1f)] public float overchargeChance = 0.25f;   // chance each hit does extra damage
    public float overchargeMultiplier = 3f;                  // triple damage
    public Color overchargeColor = new Color(1f, 0.85f, 0.2f);  // overcharged bolts are gold and thicker

    // Aims itself, so it doesn't need IJKL
    public override bool RequiresDirection { get { return false; } }

    public int TotalChains { get { return chains + RunStats.extraChains; } }

    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        HashSet<Health> alreadyHit = new HashSet<Health>();
        Vector2 from = player.transform.position;

        Health target = Nearest(from, range * player.rangeMultiplier, alreadyHit);
        float damage = finalDamage;

        // First hit + every chain jump
        for (int i = 0; i <= TotalChains && target != null; i++)
        {
            Vector2 targetPosition = target.transform.position;

            // Overcharge ultra: some hits do triple damage
            bool overcharged = RunStats.lightningOvercharge && Random.value < overchargeChance;
            float hitDamage = overcharged ? damage * overchargeMultiplier : damage;
            if (overcharged) LightningBolt.Spawn(from, targetPosition, overchargeColor, boltWidth * 1.8f, boltDuration * 1.5f);
            else LightningBolt.Spawn(from, targetPosition, boltColor, boltWidth, boltDuration);

            alreadyHit.Add(target);
            target.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(hitDamage)));

            damage *= chainDamageFalloff;
            from = targetPosition;
            target = Nearest(from, chainRange * player.rangeMultiplier, alreadyHit);
        }
    }

    // Closest enemy within "radius" of "point" that hasn't been hit yet
    Health Nearest(Vector2 point, float radius, HashSet<Health> skip)
    {
        Health best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, radius, targetLayers))
        {
            Health health = hit.GetComponent<Health>();
            if (health == null || skip.Contains(health)) continue;

            float distance = ((Vector2)hit.transform.position - point).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = health;
            }
        }
        return best;
    }

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(player.transform.position, range * player.rangeMultiplier);
    }
}
