using UnityEngine;

// Put this on an enemy (next to its Health) to make it drop something when it dies:
// usually an XP gem, but sometimes a heart that heals the Player instead.
[RequireComponent(typeof(Health))]
public class EnemyDrops : MonoBehaviour
{
    [Header("XP")]
    public XpGem gemPrefab;
    [Tooltip("How much XP the gem is worth. Tougher enemies should give more.")]
    public int xpValue = 1;

    [Header("Health")]
    public HealthPickup healthPrefab;
    [Tooltip("Chance of dropping a heart INSTEAD of the XP gem. 0.05 = 5% (1 in 20 kills). 0 = never.")]
    [Range(0f, 1f)] public float healthDropChance = 0.05f;

    void Awake()
    {
        // Sign up to hear when this enemy's Health says it died
        GetComponent<Health>().Died += Drop;
    }

    void Drop(Health health)
    {
        // Don't drop anything if the game just ended
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.Phase == WorldPhase.None) return;

        // Random.value is a random number from 0 to 1, so this is true
        // healthDropChance of the time (e.g. 5% of the time for 0.05)
        if (healthPrefab != null && Random.value < healthDropChance)
        {
            Instantiate(healthPrefab, transform.position, Quaternion.identity);
            return;
        }

        if (gemPrefab != null)
        {
            XpGem gem = Instantiate(gemPrefab, transform.position, Quaternion.identity);
            gem.Setup(xpValue);
        }
    }
}
