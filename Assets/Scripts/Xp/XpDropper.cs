using UnityEngine;

// Put this on an enemy (next to its Health) to make it drop an XP gem when it dies.
[RequireComponent(typeof(Health))]
public class XpDropper : MonoBehaviour
{
    public XpGem gemPrefab;
    [Tooltip("How much XP the gem is worth. Tougher enemies should give more.")]
    public int xpValue = 1;

    void Awake()
    {
        // Sign up to hear when this enemy's Health says it died
        GetComponent<Health>().Died += DropGem;
    }

    void DropGem(Health health)
    {
        if (gemPrefab == null) return;

        // Don't drop anything if the game just ended (e.g. enemies cleared on game over)
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.Phase == WorldPhase.None) return;

        XpGem gem = Instantiate(gemPrefab, transform.position, Quaternion.identity);
        gem.Setup(xpValue);
    }
}
