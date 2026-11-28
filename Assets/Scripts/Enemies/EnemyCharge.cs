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

    enum Step { Walk, WindUp, Dash, Rest }
    Step step = Step.Walk;
    float stepEndsAt;
    Vector2 dashDirection;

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
                Face(player.position - transform.position);
                if (Time.time >= stepEndsAt)
                {
                    // Lock in the direction NOW, so the Player can dodge sideways
                    dashDirection = ((Vector2)(player.position - transform.position)).normalized;
                    StartStep(Step.Dash, dashTime);
                }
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
        transform.localScale = normalScale;

        // EnemyChase only walks during the Walk step
        if (chase != null) chase.enabled = next == Step.Walk;
    }

    // Mirrors the sprite so it looks at the Player (same rule as EnemyChase)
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
