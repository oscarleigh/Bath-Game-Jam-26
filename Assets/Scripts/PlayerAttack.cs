using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    // Every attack the player has. All of them run at the same time.
    // This list is the STARTING loadout; weapons from large upgrades are added during the run.
    public List<AttackData> attacks = new List<AttackData>();

    // Upgrades that apply to every attack
    public int bonusDamage = 0;
    public float rangeMultiplier = 1f;
    public float cooldownMultiplier = 1f;

    Vector2 lastDirection = Vector2.right;   // used only to aim the gizmos

    // Remembers when each attack is next allowed to fire
    Dictionary<AttackData, float> nextAttackTimes = new Dictionary<AttackData, float>();

    void Start()
    {
        // Apply upgrades picked earlier in the run
        rangeMultiplier *= RunStats.rangeMultiplier;
        cooldownMultiplier *= RunStats.cooldownMultiplier;

        // Weapons: the first Player of a run sets the starting loadout,
        // later Players (next worlds) get everything owned so far
        if (!RunStats.attacksInitialized)
        {
            foreach (AttackData attack in attacks) RunStats.AddOwnedAttack(attack);
            RunStats.attacksInitialized = true;
        }
        attacks = new List<AttackData>(RunStats.ownedAttacks);

        // Set up anything the attacks need (like the aura's circle)
        foreach (AttackData attack in attacks)
        {
            attack.OnEquipped(this);
        }
}

    void Update()
    {
        Vector2 direction = GetAttackDirection();

        if (direction != Vector2.zero) lastDirection = direction;

        foreach (AttackData attack in attacks)
        {
            // Attacks that need a direction wait until a key is held
            if (attack.RequiresDirection && direction == Vector2.zero) continue;

            if (IsReady(attack))
            {
                Fire(attack, direction);
            }
    }
}

    // Reads I, J, K, L and turns them into a direction
    Vector2 GetAttackDirection()
    {
        // Asleep (Tall Girl's beam): IJKL do nothing, so aimed attacks stop.
        // Attacks that don't need aiming (Aura, Blades, Lightning...) still fire.
        if (PlayerSleep.Check(this)) return Vector2.zero;

        Keyboard keyboard = Keyboard.current;

        float x = 0f;
        float y = 0f;

        if (keyboard.lKey.isPressed) x += 1f;   // right
        if (keyboard.jKey.isPressed) x -= 1f;   // left
        if (keyboard.iKey.isPressed) y += 1f;   // up
        if (keyboard.kKey.isPressed) y -= 1f;   // down

        Vector2 direction = new Vector2(x, y);

        // Normalize so diagonals have the same length as straight directions
        return direction.normalized;
    }

    bool IsReady(AttackData attack)
    {
        // An attack we've never fired is ready straight away
        if (!nextAttackTimes.ContainsKey(attack)) return true;

        return Time.time >= nextAttackTimes[attack];
    }

    void Fire(AttackData attack, Vector2 direction)
    {
        nextAttackTimes[attack] = Time.time + FinalCooldown(attack);
        attack.Perform(this, direction, FinalDamage(attack));
    }

    // A weapon's damage with every upgrade applied
    public int FinalDamage(AttackData attack)
    {
        float multiplier = RunStats.allDamageMultiplier * RunStats.GetAttackDamageMultiplier(attack);
        return Mathf.RoundToInt((attack.damage + bonusDamage) * multiplier);
    }

    // Cooldown = the weapon's own cooldown x all-weapon upgrades x this weapon's upgrades
    public float FinalCooldown(AttackData attack)
    {
        return attack.cooldown * cooldownMultiplier * RunStats.GetAttackCooldownMultiplier(attack);
    }

    // ----- Call these from items and upgrades -----

    public void AddAttack(AttackData newAttack)
    {
        if (!attacks.Contains(newAttack))
        {
            attacks.Add(newAttack);
            newAttack.OnEquipped(this);
        }
    }

    public void RemoveAttack(AttackData oldAttack)
    {
        oldAttack.OnRemoved(this);
        attacks.Remove(oldAttack);
        nextAttackTimes.Remove(oldAttack);
    }

    public void AddDamage(int amount)          { bonusDamage += amount; }
    public void MultiplyRange(float amount)    { rangeMultiplier *= amount; }
    public void MultiplyCooldown(float amount) { cooldownMultiplier *= amount; }  // 0.8 = 20% faster
   
    void OnDrawGizmos()
    {
        foreach (AttackData attack in attacks)
        {
            if (attack != null)
            {
                attack.DrawGizmos(this, lastDirection);
            }
        }
    }
}