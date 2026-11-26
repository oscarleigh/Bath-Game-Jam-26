using UnityEngine;

// A gem worth some XP, dropped when an enemy dies.
// Flying to the Player is handled by Pickup (": Pickup" means "built on Pickup").
public class XpGem : Pickup
{
    [Header("Colour by value")]
    public Color smallColor = new Color(0.35f, 0.75f, 1f);  // worth less than 3
    public Color mediumColor = new Color(0.4f, 1f, 0.45f);  // worth 3 to 9
    public Color largeColor = new Color(1f, 0.35f, 0.35f);  // worth 10 or more

    int value = 1;

    // EnemyDrops calls this right after creating the gem
    public void Setup(int xpValue)
    {
        value = Mathf.Max(1, xpValue);

        // Bigger, differently coloured gems for bigger values
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = value >= 10 ? largeColor : value >= 3 ? mediumColor : smallColor;
        transform.localScale *= value >= 10 ? 1.5f : value >= 3 ? 1.2f : 1f;
    }

    protected override void Collect(Transform player)
    {
        if (PlayerStats.Instance != null) PlayerStats.Instance.AddXp(value);
        SoundManager.Play(Sound.XpPickup);
    }
}
