using UnityEngine;

// A charging attack, used by the Boss Reindeer. It repeats this loop:
//   1. Walk  - follows the Player normally (EnemyChase does the walking)
//   2. Wind up - stops and crouches for a moment, so you can see it coming
//   3. Dash  - charges in a straight line at the spot the Player was in
//   4. Rest  - stands still, worn out. Your chance to hit it!
// then back to 1.
//
// Put this next to an EnemyChase. While winding up, dashing and resting it
// switches EnemyChase off and moves the enemy itself. Touching the Player
// still does EnemyChase's Contact Damage. Below half health (if it has a
// BossController and is enraged) it rests for less time.
// If it dashes into a wall (anything solid that doesn't move, like the
// WorldMap's lava edge), the dash ends early and it rests straight away, as if
// it crashed. Trees don't count: enemies pass through them.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyCharge : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [Tooltip("How long it walks towards the Player between charges.")]
    public float walkTime = 2f;
    [Tooltip("How long it crouches before charging. Longer = easier to dodge.")]
    public float windUpTime = 0.7f;
    [Tooltip("How long the dash lasts.")]
    public float dashTime = 0.8f;
    [Tooltip("How long it rests after a dash.")]
    public float restTime = 1.5f;
    [Tooltip("Rest time is multiplied by this below half health. 0.5 = rests half as long.")]
    public float enragedRestMultiplier = 0.5f;

    [Header("Dash")]
    [Tooltip("World units per second while dashing. The Player walks at 5.")]
    public float dashSpeed = 13f;

    [Header("Warning before each dash")]
    [Tooltip("Picture at the end of the warning, pointing the way the dash will go (drawn pointing RIGHT). Optional.")]
    public Sprite warningArrow;
    [Tooltip("The see-through path on the floor showing where the dash will go.")]
    public Color warningColor = new Color(1f, 0.15f, 0.15f, 0.4f);
    [Tooltip("Width of the warning path, in world units (about as wide as the enemy).")]
    public float warningWidth = 1.5f;
    [Tooltip("Length of the arrow picture, in world units.")]
    public float warningArrowLength = 2f;
    [Tooltip("The last part of the wind-up where the aim stops following the Player and the warning flashes. " +
             "0.35 = last 35%. That's when to dodge!")]
    [Range(0f, 1f)] public float lockFraction = 0.35f;

    enum Step { Walk, WindUp, Dash, Rest }
    Step step = Step.Walk;
    float stepEndsAt;
    Vector2 dashDirection;
    float lockAt;               // during the wind-up, the aim stops moving at this time

    SpriteRenderer warningPath;   // made in code from a plain white square
    SpriteRenderer warningTip;    // the arrow picture

    Rigidbody2D body;
    EnemyChase chase;
    Health health;
    SpriteRenderer spriteRenderer;
    Vector3 normalScale;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        chase = GetComponent<EnemyChase>();
        health = GetComponent<Health>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        normalScale = transform.localScale;
    }

    void Start()
    {
        StartStep(Step.Walk, walkTime);
    }

    void FixedUpdate()
    {
        Transform player = PlayerLocator.Find();
        if (player == null) { StartStep(Step.Walk, walkTime); body.linearVelocity = Vector2.zero; return; }

        switch (step)
        {
            case Step.Walk:
                if (Time.time >= stepEndsAt) StartStep(Step.WindUp, windUpTime);
                break;

            case Step.WindUp:
                body.linearVelocity = Vector2.zero;
                // Aim at the Player until the lock, then keep that direction (the warning shows it)
                Vector2 toPlayer = player.position - transform.position;
                if (Time.time < lockAt && toPlayer.sqrMagnitude > 0.0001f) dashDirection = toPlayer.normalized;
                Face(dashDirection);
                if (Time.time >= stepEndsAt) StartStep(Step.Dash, dashTime);
                break;

            case Step.Dash:
                body.linearVelocity = dashDirection * dashSpeed;
                if (Time.time >= stepEndsAt) StartRest();
                break;

            case Step.Rest:
                body.linearVelocity = Vector2.zero;
                if (Time.time >= stepEndsAt) StartStep(Step.Walk, walkTime);
                break;
        }
    }

    void Update()
    {
        // Wind up: squash down and wobble, like it's about to pounce
        if (step == Step.WindUp)
        {
            float wobble = Mathf.Sin(Time.time * 40f) * 0.04f;
            transform.localScale = new Vector3(normalScale.x * (1.12f + wobble), normalScale.y * 0.88f, normalScale.z);
        }
        DrawWarning(step == Step.WindUp);
    }

    // The warning: a red path on the floor as long as the dash, with the arrow at
    // the end pointing the way it will go. It flashes once the aim is locked.
    void DrawWarning(bool show)
    {
        if (!show)
        {
            if (warningPath != null) warningPath.gameObject.SetActive(false);
            if (warningTip != null) warningTip.gameObject.SetActive(false);
            return;
        }

        if (warningPath == null)
        {
            warningPath = new GameObject("ChargeWarningPath").AddComponent<SpriteRenderer>();
            warningPath.sprite = RuntimeSprites.White;   // 1 x 1 unit white square, stretched into the path
            warningPath.sortingOrder = -5;               // on the floor, under the characters
            if (warningArrow != null)
            {
                warningTip = new GameObject("ChargeWarningArrow").AddComponent<SpriteRenderer>();
                warningTip.sprite = warningArrow;
                warningTip.sortingOrder = -4;
            }
        }
        warningPath.gameObject.SetActive(true);

        float length = dashSpeed * dashTime;   // how far the dash goes (unless it hits something)
        float angle = Mathf.Atan2(dashDirection.y, dashDirection.x) * Mathf.Rad2Deg;
        Vector2 start = transform.position;

        warningPath.transform.position = start + dashDirection * length / 2f;
        warningPath.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        warningPath.transform.localScale = new Vector3(length, warningWidth, 1f);

        bool locked = Time.time >= lockAt;
        Color c = warningColor;
        bool flashOn = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
        if (locked) c.a = flashOn ? Mathf.Min(1f, warningColor.a * 2f) : warningColor.a * 0.5f;
        warningPath.color = c;

        if (warningTip != null)
        {
            warningTip.gameObject.SetActive(true);
            warningTip.transform.position = start + dashDirection * (length - warningArrowLength / 2f);
            warningTip.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            float spriteLength = Mathf.Max(0.01f, warningArrow.bounds.size.x);
            warningTip.transform.localScale = Vector3.one * (warningArrowLength / spriteLength);
            warningTip.color = locked && !flashOn ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
        }
    }

    void OnDestroy()
    {
        if (warningPath != null) Destroy(warningPath.gameObject);
        if (warningTip != null) Destroy(warningTip.gameObject);
    }

    // Unity calls this when our collider bumps into a solid one. Hitting
    // scenery mid-dash ends the dash, instead of grinding along it.
    // Scenery (the WorldMap wall) has no Rigidbody2D, which is how we
    // tell it apart from the Player.
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (step == Step.Dash && collision.rigidbody == null)
        {
            body.linearVelocity = Vector2.zero;
            StartRest();
        }
    }

    void StartRest()
    {
        StartStep(Step.Rest, IsEnraged() ? restTime * enragedRestMultiplier : restTime);
    }

    void StartStep(Step next, float seconds)
    {
        step = next;
        stepEndsAt = Time.time + seconds;
        if (next == Step.WindUp) lockAt = stepEndsAt - seconds * lockFraction;
        transform.localScale = normalScale;

        // EnemyChase only walks during the Walk step
        if (chase != null) chase.enabled = next == Step.Walk;
    }

    // Mirrors the sprite so it looks the given way (same rule as EnemyChase)
    void Face(Vector2 toPlayer)
    {
        if (spriteRenderer == null || chase == null || Mathf.Abs(toPlayer.x) < 0.05f) return;
        spriteRenderer.flipX = (toPlayer.x > 0f) != chase.artFacesRight;
    }

    // BossController turns enemies angry below half health
    bool IsEnraged()
    {
        return health != null && health.CurrentHealth <= health.maxHealth / 2;
    }
}
