using UnityEngine;

// Base class for every attack. Never attached to anything.
public abstract class AttackData : ScriptableObject
{
    public string attackName = "Attack";
    public int damage = 10;
    public float cooldown = 1f;

    // Each attack type decides what it does in the direction it's given
    public abstract void Perform(PlayerAttack player, Vector2 direction, int finalDamage);
}