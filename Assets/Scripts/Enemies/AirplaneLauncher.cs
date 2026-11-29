using UnityEngine;

// Tall Girl's attack: launches paper-airplane bombs at the Player. Each one
// homes in (turning only so fast, so you can dodge by side-stepping) and
// explodes when it reaches the Player, or on its own when its time runs out.
//
// Put this on an enemy. The airplanes are made in code, so there's no prefab.
public class AirplaneLauncher : MonoBehaviour
{
    [Header("Timing")]
    public float interval = 3.5f;          // seconds between airplanes
    public float firstDelay = 2f;
    public float range = 14f;              // only launches when the Player is this close
    [Tooltip("Below half health it launches this many times as often.")]
    public float enragedRateMultiplier = 1.4f;

    [Header("Flight")]
    public float speed = 5f;               // the same as the Player's base walking speed
    [Tooltip("Degrees per second it can turn. Lower = easier to dodge.")]
    public float turnSpeed = 120f;
    [Tooltip("Seconds before it explodes on its own.")]
    public float lifetime = 4f;

    [Header("Explosion")]
    public int damage = 15;
    public float blastRadius = 1.6f;
    [Tooltip("How close it must get to the Player to go off.")]
    public float triggerRadius = 0.6f;

    [Header("Look")]
    [Tooltip("Drawn with the nose pointing RIGHT. Leave empty for a plain white square.")]
    public Sprite airplaneSprite;
    public Color color = Color.white;
    public float size = 0.5f;               // world units

    Health health;
    float nextLaunchTime;

    void Awake() { health = GetComponent<Health>(); }
    void Start() { nextLaunchTime = Time.time + firstDelay; }

    void Update()
    {
        if (Time.time < nextLaunchTime) return;
        Transform player = PlayerLocator.Find();
        if (player == null) return;
        Vector2 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > range) return;

        bool enraged = health != null && health.CurrentHealth <= health.maxHealth / 2;
        nextLaunchTime = Time.time + interval / (enraged ? enragedRateMultiplier : 1f);
        Airplane.Launch(this, transform.position, toPlayer.normalized);
    }
}
