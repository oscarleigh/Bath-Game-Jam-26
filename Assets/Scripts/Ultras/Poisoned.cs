using UnityEngine;

// The Poison Cloud ultra (Venom): an enemy that's been in the gas stays poisoned
// for a few seconds after leaving it, taking half the gas's damage each tick.
// It doesn't add up with the gas: it only hurts once the enemy is out of it.
// Being gassed again restarts the timer.
//
// You don't add this yourself: PoisonCloud calls Poisoned.Apply.
public class Poisoned : MonoBehaviour
{
    Health health;
    int damage;
    float tickSeconds;
    float poisonedUntil;
    float lastGasHit;
    float nextTickTime;

    public static void Apply(Health enemy, int damagePerTick, float tickSeconds, float duration)
    {
        Poisoned poison = enemy.GetComponent<Poisoned>();
        if (poison == null) poison = enemy.gameObject.AddComponent<Poisoned>();

        poison.health = enemy;
        poison.damage = Mathf.Max(1, damagePerTick);
        poison.tickSeconds = Mathf.Max(0.05f, tickSeconds);
        poison.lastGasHit = Time.time;
        poison.poisonedUntil = Time.time + duration;
        poison.nextTickTime = Time.time + poison.tickSeconds;
        poison.enabled = true;
    }

    void Update()
    {
        if (Time.time >= poisonedUntil) { enabled = false; return; }

        // Still being hit by the gas: the gas does the damage, not the venom
        if (Time.time - lastGasHit < tickSeconds) return;

        if (Time.time < nextTickTime) return;
        nextTickTime = Time.time + tickSeconds;
        if (health != null && !health.IsDead) health.TakeDamage(damage);
    }
}
