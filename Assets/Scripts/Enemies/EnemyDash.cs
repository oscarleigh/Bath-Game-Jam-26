using UnityEngine;

// Makes an enemy suddenly dash at the Player every few seconds (the Sigmas enemy).
// Put it next to EnemyChase: between dashes the enemy walks as normal.
public class EnemyDash : MonoBehaviour
{
    [Tooltip("Seconds between dashes.")]
    public float interval = 3f;
    [Tooltip("How fast the dash is, in world units per second. The Player walks at 5.")]
    public float dashSpeed = 12f;
    [Tooltip("How long each dash lasts, in seconds. Distance = speed x time.")]
    public float dashSeconds = 0.3f;
    [Tooltip("Only dashes when the Player is this close, so it doesn't dash from off-screen.")]
    public float range = 10f;

    EnemyChase chase;
    float nextDashTime;

    void Awake()
    {
        chase = GetComponent<EnemyChase>();
    }

    void OnEnable()
    {
        // Spread the first dash out a little so a group doesn't all dash at once
        nextDashTime = Time.time + interval * Random.Range(0.5f, 1f);
    }

    void Update()
    {
        if (chase == null || Time.time < nextDashTime) return;

        Transform player = PlayerLocator.Find();
        if (player == null) return;
        Vector2 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > range) return;   // wait until the Player is near

        nextDashTime = Time.time + interval;

        // A burst of speed straight at the Player. Uses the same "fly for a moment"
        // as Knockout Punch, just aimed the other way, so walking resumes afterwards.
        chase.Knockback(toPlayer.normalized * dashSpeed * GetComponent<Rigidbody2D>().mass, dashSeconds);
    }
}
