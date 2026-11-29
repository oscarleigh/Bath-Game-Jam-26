using UnityEngine;

[CreateAssetMenu(fileName = "NewAura", menuName = "Attacks/Aura Attack")]
public class AuraAttackData : AttackData
{
    [Header("Hit Area")]
    public float range = 2f;            // radius of the aura, in world units
    public LayerMask targetLayers;      // which layers it damages

    [Header("Soul Siphon (ultra)")]
    public int siphonHealPerKill = 1;   // HP healed for each enemy the aura kills

    [Header("Visuals")]
    public GameObject auraPrefab;       // your blue circle
    public float spriteDiameter = 1f;   // how wide the prefab is at scale 1, in world units

    // The aura's real radius: its Range x all-weapon range upgrades x aura range upgrades (Wider Aura)
    public float FinalRange(PlayerAttack player)
    {
        return range * player.rangeMultiplier * RunStats.GetAttackRangeMultiplier(this);
    }

    // The aura is always on, so it doesn't need IJKL
    public override bool RequiresDirection { get { return false; } }

    string VisualName { get { return "Aura_" + name; } }

    public override void OnEquipped(PlayerAttack player)
    {
        if (auraPrefab == null) return;

        // Don't spawn a second circle
        if (player.transform.Find(VisualName) != null) return;

        // Spawn the circle as a child so it follows the player
        GameObject visual = Instantiate(auraPrefab, player.transform);
        visual.name = VisualName;
        visual.transform.localPosition = Vector3.zero;

        UpdateVisual(player);
    }

    public override void OnRemoved(PlayerAttack player)
    {
        AuraFieldSpawner spawner = player.GetComponent<AuraFieldSpawner>();
        if (spawner != null) Destroy(spawner);

        Transform visual = player.transform.Find(VisualName);
        if (visual != null)
        {
            Destroy(visual.gameObject);
        }
    }

    // Runs once per cooldown tick
    public override void Perform(PlayerAttack player, Vector2 direction, int finalDamage)
    {
        UpdateVisual(player);

        // Aura Fields evolution: make small auras appear around the level
        if (RunStats.auraFields && player.GetComponent<AuraFieldSpawner>() == null)
            player.gameObject.AddComponent<AuraFieldSpawner>().Setup(this, player);

        float finalRange = FinalRange(player);

        // Everything whose collider touches the circle
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            player.transform.position, finalRange, targetLayers);

        foreach (Collider2D hit in hits)
        {
            Health health = hit.GetComponent<Health>();
            if (health != null)
            {
                health.TakeDamage(finalDamage);

                // Soul Siphon ultra: every kill heals the Player
                if (RunStats.soulSiphon && health.IsDead)
                {
                    PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
                    if (playerHealth != null) playerHealth.Heal(siphonHealPerKill);
                }
            }
        }
    }

    // Keeps the circle the same size as the real hit area (including upgrades)
    void UpdateVisual(PlayerAttack player)
    {
        Transform visual = player.transform.Find(VisualName);
        if (visual == null) return;

        float finalRange = FinalRange(player);
        float worldDiameter = finalRange * 2f;

        // Divide by the player's scale so the circle isn't affected by it
        float scale = (worldDiameter / spriteDiameter) / player.transform.lossyScale.x;
        visual.localScale = Vector3.one * scale;
    }
    
    public override void DrawGizmos(PlayerAttack player, Vector2 direction)
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(player.transform.position, FinalRange(player));
    }
}