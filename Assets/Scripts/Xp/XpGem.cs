using UnityEngine;

// A gem worth some XP, dropped when an enemy dies.
//
// It sits still until the Player comes within their magnet range, then flies
// to them, speeding up as it goes. When it reaches them, the XP is added.
// (No colliders needed: it just checks the distance each frame.)
public class XpGem : MonoBehaviour
{
    [Tooltip("Speed when the gem first starts flying to the Player.")]
    public float startSpeed = 3f;
    [Tooltip("How quickly it speeds up while flying (units per second, per second).")]
    public float acceleration = 25f;
    [Tooltip("Collected when this close to the Player's centre.")]
    public float collectDistance = 0.4f;

    [Header("Colour by value")]
    public Color smallColor = new Color(0.35f, 0.75f, 1f);  // worth less than 3
    public Color mediumColor = new Color(0.4f, 1f, 0.45f);  // worth 3 to 9
    public Color largeColor = new Color(1f, 0.35f, 0.35f);  // worth 10 or more

    int value = 1;
    bool flying;      // once a gem starts flying it keeps coming, even if you walk away
    float speed;

    // XpDropper calls this right after creating the gem
    public void Setup(int xpValue)
    {
        value = Mathf.Max(1, xpValue);

        // Bigger, differently coloured gems for bigger values
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = value >= 10 ? largeColor : value >= 3 ? mediumColor : smallColor;
        transform.localScale *= value >= 10 ? 1.5f : value >= 3 ? 1.2f : 1f;
    }

    void Update()
    {
        Transform player = PlayerLocator.Find();
        if (player == null) return;

        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        if (!flying)
        {
            float magnet = PlayerStats.Instance != null ? PlayerStats.Instance.MagnetRange : 2.5f;
            if (distance > magnet) return; // too far away: wait
            flying = true;
            speed = startSpeed;
        }

        if (distance <= collectDistance)
        {
            if (PlayerStats.Instance != null) PlayerStats.Instance.AddXp(value);
            Destroy(gameObject);
            return;
        }

        speed += acceleration * Time.deltaTime;
        // MoveTowards never overshoots, so the gem can't fly past the Player
        transform.position = Vector2.MoveTowards(transform.position, player.position, speed * Time.deltaTime);
    }
}
