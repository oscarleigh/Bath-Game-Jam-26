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

    [Header("Giant Blades (ultra)")]
    public float giantSizeMultiplier = 2f;     // blades (and their hitbox) this many times bigger
    public float giantOrbitMultiplier = 1.35f; // orbit this much further out so the bigger blades still fit

    // Always on, so it doesn't need IJKL
    public override bool RequiresDirection { get { return false; } }

    public int TotalBlades { get { return bladeCount + RunStats.extraBlades; } }

    // Size upgrades (Bigger Blades) make the blades bigger AND orbit further from the Player
    // Giant Blades ultra makes them bigger again, and pushes the orbit out to make room
    public float SizeMultiplier { get { return RunStats.GetAttackSizeMultiplier(this); } }
    float GiantSize { get { return RunStats.giantBlades ? giantSizeMultiplier : 1f; } }
    float GiantOrbit { get { return RunStats.giantBlades ? giantOrbitMultiplier : 1f; } }
    public float FinalRadius(PlayerAttack player) { return orbitRadius * player.rangeMultiplier * SizeMultiplier * GiantOrbit; }
    public float FinalBladeSize { get { return bladeSize * SizeMultiplier * GiantSize; } }
    public float FinalHitRadius { get { return bladeHitRadius * SizeMultiplier * GiantSize; } }

    // Outer Ring evolution: a second ring of blades this much further out, spinning the other way
    public const float OuterRingDistance = 1.7f;
    public int OuterRingBlades { get { return RunStats.outerRingBlades; } }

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

    // Nothing to do here: the blades check for hits EVERY FRAME in OrbitBlades.
    // (Checking only once per cooldown let fast blades skip straight past enemies.)
    // The cooldown is now how often the same enemy can be hit again.
    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage) { }

    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(player.transform.position, FinalRadius(player));
    }
}
