using UnityEngine;

// Darth Vader's attack: first a red warning line shows where he's aiming, then
// he throws his lightsaber that way. It spins out,
// slows down, then flies back to him like a boomerang, hurting the Player
// whenever it touches them (going out AND coming back). He can only throw
// again once he's caught it and the cooldown is over.
//
// Put this on an enemy prefab and drag the lightsaber picture into Saber Sprite.
// The flying saber (ThrownLightsaber) is made in code, so it needs no prefab.
public class LightsaberThrower : MonoBehaviour
{
    [Header("Saber")]
    public Sprite saberSprite;
    [Tooltip("How long the saber is in the world, in world units (the picture is scaled to fit).")]
    public float saberLength = 2f;
    [Tooltip("Damage when the saber touches the Player.")]
    public int damage = 15;
    [Tooltip("How close the Player must be to the spinning saber to get hit.")]
    public float hitRadius = 0.6f;

    [Header("Throw")]
    [Tooltip("Only throws when the Player is this close.")]
    public float throwRange = 10f;
    [Tooltip("How far the saber flies out before turning back, in world units.")]
    public float throwDistance = 8f;
    [Tooltip("Seconds the saber takes to fly out (it slows to a stop at the end).")]
    public float outTime = 0.7f;
    [Tooltip("Top speed on the way back.")]
    public float returnSpeed = 12f;
    [Tooltip("Degrees per second the saber spins while flying.")]
    public float spinSpeed = 900f;

    [Header("Warning line")]
    [Tooltip("Seconds the red aim line shows before each throw. It follows the Player, then stops moving " +
             "for the last part (Lock Fraction) so you know exactly where the saber will go.")]
    public float aimTime = 1f;
    [Tooltip("The last part of Aim Time where the line stops following the Player and flashes. 0.35 = last 35%.")]
    [Range(0f, 1f)] public float lockFraction = 0.35f;
    public Color aimColor = new Color(1f, 0.15f, 0.15f, 0.45f);
    [Tooltip("Width of the aim line, in world units.")]
    public float aimWidth = 0.3f;

    [Header("Timing")]
    [Tooltip("Seconds after catching the saber before the next throw.")]
    public float cooldown = 1.5f;
    [Tooltip("Seconds after appearing before the first throw.")]
    public float firstThrowDelay = 1.5f;

    ThrownLightsaber saber;   // made once, reused for every throw
    float nextThrowTime;

    bool aiming;
    float aimEndsAt;
    Vector2 aimDirection;
    SpriteRenderer aimLine;   // the red warning line (made in code from a plain white square)

    void Start()
    {
        nextThrowTime = Time.time + firstThrowDelay;
    }

    void Update()
    {
        if (saber != null && saber.IsFlying) return;   // still out: wait for it to come back
        if (Time.time < nextThrowTime) return;

        Transform player = PlayerLocator.Find();
        if (player == null) { StopAiming(); return; }
        Vector2 toPlayer = player.position - transform.position;

        // Not aiming yet: start when the Player is in range
        if (!aiming)
        {
            if (toPlayer.magnitude > throwRange) return;
            aiming = true;
            aimEndsAt = Time.time + aimTime;
        }

        // Follow the Player until the lock, then keep the direction fixed
        float timeLeft = aimEndsAt - Time.time;
        bool locked = timeLeft <= aimTime * lockFraction;
        if (!locked && toPlayer.sqrMagnitude > 0.0001f) aimDirection = toPlayer.normalized;
        DrawAimLine(locked);

        if (timeLeft > 0f) return;

        // Throw!
        StopAiming();
        if (saber == null) saber = ThrownLightsaber.Create(this);
        saber.Throw(aimDirection);
    }

    // A red bar from Vader out to where the saber will turn back. Flashes once locked.
    void DrawAimLine(bool locked)
    {
        if (aimLine == null)
        {
            GameObject go = new GameObject("SaberAimLine");
            aimLine = go.AddComponent<SpriteRenderer>();
            aimLine.sprite = RuntimeSprites.White;   // a 1 x 1 unit white square, stretched into a line
            aimLine.sortingOrder = -5;               // on the floor, under the characters
        }
        aimLine.gameObject.SetActive(true);

        Vector2 start = transform.position;
        aimLine.transform.position = start + aimDirection * throwDistance / 2f;
        aimLine.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg);
        aimLine.transform.localScale = new Vector3(throwDistance, aimWidth, 1f);

        Color c = aimColor;
        if (locked) c.a = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? Mathf.Min(1f, aimColor.a * 2f) : aimColor.a * 0.5f;
        aimLine.color = c;
    }

    void StopAiming()
    {
        aiming = false;
        if (aimLine != null) aimLine.gameObject.SetActive(false);
    }

    // The saber calls this when it's back in Vader's hand
    public void Caught()
    {
        nextThrowTime = Time.time + cooldown;
    }

    // Vader died or the world unloaded: take the saber with him
    void OnDestroy()
    {
        if (saber != null) Destroy(saber.gameObject);
        if (aimLine != null) Destroy(aimLine.gameObject);
    }
}
