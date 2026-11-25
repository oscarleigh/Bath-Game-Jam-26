using UnityEngine;

public abstract class AttackData : ScriptableObject
{
    public string attackName = "Attack";
    public int damage = 10;
    public float cooldown = 1f;

    // Most attacks need an IJKL direction. Passive attacks like auras don't.
    public virtual bool RequiresDirection { get { return true; } }

    // Called when the attack is added to / removed from the player
    public virtual void OnEquipped(PlayerAttack player) { }
    public virtual void OnRemoved(PlayerAttack player) { }

    public abstract void Perform(PlayerAttack player, Vector2 direction, int finalDamage);

    public virtual void DrawGizmos(PlayerAttack player, Vector2 direction) { }
}