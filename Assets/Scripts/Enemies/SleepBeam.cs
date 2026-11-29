using UnityEngine;

// Tall Girl's beam: a thin purple line aims at the Player, stops following and
// flashes (step out of the way now!), then a purple beam fires along it.
// Getting hit puts the Player to sleep for a few seconds (see PlayerSleep).
public class SleepBeam : MonoBehaviour
{
    [Header("Timing")]
    public float interval = 6f;            // seconds between beams
    public float firstDelay = 4f;
    public float range = 14f;              // only aims when the Player is this close
    [Tooltip("Below half health it fires this many times as often.")]
    public float enragedRateMultiplier = 1.4f;

    [Header("Aim")]
    [Tooltip("Seconds the warning line shows before the beam fires.")]
    public float aimTime = 1.3f;
    [Tooltip("The last part of Aim Time where the line stops following the Player. 0.4 = last 40%.")]
    [Range(0f, 1f)] public float lockFraction = 0.4f;

    [Header("Beam")]
    public float length = 16f;
    public float width = 0.7f;
    [Tooltip("Seconds the beam stays on screen (it only hurts while it's showing).")]
    public float fireTime = 0.3f;
    public float sleepSeconds = 3f;
    [Tooltip("Damage on hit as well as the sleep. 0 = just sleep.")]
    public int damage = 0;
    public Color aimColor = new Color(0.7f, 0.3f, 1f, 0.35f);
    public Color beamColor = new Color(0.75f, 0.35f, 1f, 0.9f);

    Health health;
    SpriteRenderer line;   // the warning line, then the beam (a stretched white square)
    float nextBeamTime;
    float stateEndsAt;
    Vector2 aimDirection = Vector2.right;
    Vector2 beamStart;
    enum State { Waiting, Aiming, Firing }
    State state;
    bool hitThisBeam;

    void Awake() { health = GetComponent<Health>(); }
    void Start() { nextBeamTime = Time.time + firstDelay; }

    void Update()
    {
        Transform player = PlayerLocator.Find();

        switch (state)
        {
            case State.Waiting:
                if (player == null || Time.time < nextBeamTime) return;
                if (((Vector2)(player.position - transform.position)).magnitude > range) return;
                state = State.Aiming;
                stateEndsAt = Time.time + aimTime;
                break;

            case State.Aiming:
                float timeLeft = stateEndsAt - Time.time;
                bool locked = timeLeft <= aimTime * lockFraction;
                if (!locked && player != null)
                {
                    Vector2 toPlayer = player.position - transform.position;
                    if (toPlayer.sqrMagnitude > 0.0001f) aimDirection = toPlayer.normalized;
                }
                beamStart = transform.position;
                Color c = aimColor;
                if (locked) c.a = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? Mathf.Min(1f, aimColor.a * 2f) : aimColor.a * 0.5f;
                Draw(width * 0.35f, c);

                if (timeLeft <= 0f)
                {
                    state = State.Firing;
                    stateEndsAt = Time.time + fireTime;
                    hitThisBeam = false;
                }
                break;

            case State.Firing:
                Draw(width, beamColor);
                if (!hitThisBeam && player != null && Hits(player.position))
                {
                    hitThisBeam = true;
                    PlayerSleep.Apply(player.gameObject, sleepSeconds);
                    PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
                    if (damage > 0 && playerHealth != null) playerHealth.TakeDamage(damage);
                }
                if (Time.time >= stateEndsAt)
                {
                    state = State.Waiting;
                    bool enraged = health != null && health.CurrentHealth <= health.maxHealth / 2;
                    nextBeamTime = Time.time + interval / (enraged ? enragedRateMultiplier : 1f);
                    if (line != null) line.gameObject.SetActive(false);
                }
                break;
        }
    }

    // Is this point inside the beam? (distance from the beam's centre line)
    bool Hits(Vector2 point)
    {
        Vector2 toPoint = point - beamStart;
        float along = Vector2.Dot(toPoint, aimDirection);
        if (along < 0f || along > length) return false;
        float sideways = (toPoint - aimDirection * along).magnitude;
        return sideways <= width / 2f + 0.35f;   // + roughly the Player's own radius
    }

    void Draw(float thickness, Color color)
    {
        if (line == null)
        {
            GameObject go = new GameObject("SleepBeam");
            line = go.AddComponent<SpriteRenderer>();
            line.sprite = RuntimeSprites.White;
            line.sortingOrder = 12;
        }
        line.gameObject.SetActive(true);
        line.transform.position = beamStart + aimDirection * length / 2f;
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg);
        line.transform.localScale = new Vector3(length, thickness, 1f);
        line.color = color;
    }

    void OnDestroy()
    {
        if (line != null) Destroy(line.gameObject);
    }
}
