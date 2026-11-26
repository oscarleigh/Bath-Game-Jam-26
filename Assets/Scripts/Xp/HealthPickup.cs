using UnityEngine;

// A heart that heals the Player when picked up. Enemies sometimes drop one
// instead of an XP gem (see EnemyDrops).
//
// At full health it isn't pulled in, so it stays on the floor for later.
public class HealthPickup : Pickup
{
    [Tooltip("How much health it gives back.")]
    public int healAmount = 5;

    protected override bool CanCollect(Transform player)
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        return health != null && !health.IsFullHealth;
    }

    protected override void Collect(Transform player)
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.Heal(healAmount);
        SoundManager.Play(Sound.HealthPickup);
    }
}
