using System.Collections.Generic;
using UnityEngine;

// Blades that spin around the player and cut anything they touch.
// The spinning visuals are handled by the OrbitBlades component (added automatically).
[CreateAssetMenu(fileName = "NewOrbit", menuName = "Attacks/Orbit Attack")]
public class OrbitAttackData : AttackData
{
    [Header("Blades")]
    public int bladeCount = 2;             // more with the Blade Storm evolution
    public float orbitRadius = 3f;         // distance from the player, in world units
    public float spinSpeed = 200f;         // degrees per second around the player
    public float bladeHitRadius = 0.7f;    // how close an enemy must be to a blade to get hit
    public LayerMask targetLayers;         // which layers it damages

    [Header("Visuals")]
    public Sprite bladeSprite;
    public Color bladeColor = Color.white;
    public float bladeSize = 1.2f;         // blade width in world units
    public float bladeSelfSpin = 600f;     // how fast each blade spins on itself

    // Always on, so it doesn't need IJKL
    public override bool RequiresDirection { get { return false; } }

    public int TotalBlades { get { return bladeCount + RunStats.extraBlades; } }

    public float FinalRadius(PlayerAttack player) { return orbitRadius * player.rangeMultiplier; }

    public override void OnEquipped(PlayerAttack player)
    {
        OrbitBlades orbit = player.GetComponent<OrbitBlades>();
        if (orbit == null) orbit = player.gameObject.AddComponent<OrbitBlades>();
        orbit.Setup(this, player);
    }

    public override void OnRemoved(PlayerAttack player)
    {
        OrbitBlades orbit = player.GetComponent<OrbitBlades>();
        if (orbit != null) Destroy(orbit);
    }

    // Runs once per cooldown: damages every enemy touching any blade (once each)
    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        OrbitBlades orbit = player.GetComponent<OrbitBlades>();
        if (orbit == null) return;

        HashSet<Health> hitThisTick = new HashSet<Health>();
        foreach (Vector2 bladePosition in orbit.BladePositions())
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(bladePosition, bladeHitRadius, targetLayers);
            foreach (Collider2D hit in hits)
            {
                Health health = hit.GetComponent<Health>();
                if (health != null && hitThisTick.Add(health))
                {
                    health.TakeDamage(finalDamage);
                }
            }
        }
    }

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(player.transform.position, FinalRadius(player));
    }
}
