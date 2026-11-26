using UnityEngine;

// The shapes an enemy can shoot in
public enum ShotPattern
{
    Aimed,   // straight at the Player (a fan of bullets if Bullets Per Shot > 1)
    Ring,    // a full circle of bullets in every direction
    Spiral   // a ring that turns a little each shot, making a spinning spiral
}

// Makes an enemy shoot EnemyBullets at the Player in a pattern.
public class EnemyShooter : MonoBehaviour
{
    [Header("Bullet")]
    public EnemyBullet bulletPrefab;
    public int damage = 10;
    [Tooltip("World units per second. The Player walks at 5.")]
    public float bulletSpeed = 5f;
    [Tooltip("Seconds before a bullet disappears.")]
    public float bulletLifetime = 4f;

    [Header("Pattern")]
    public ShotPattern pattern = ShotPattern.Aimed;
    [Tooltip("Aimed: bullets in the fan. Ring / Spiral: bullets around the circle.")]
    public int bulletsPerShot = 1;
    [Tooltip("Aimed only: degrees between the bullets in the fan.")]
    public float spreadAngle = 15f;
    [Tooltip("Spiral only: degrees the ring turns between shots.")]
    public float spiralTurn = 12f;

    [Header("Timing")]
    [Tooltip("Seconds between shots.")]
    public float fireInterval = 2f;
    [Tooltip("Only shoots when the Player is this close, so enemies off-screen don't snipe you.")]
    public float range = 9f;
    [Tooltip("Seconds after appearing before the first shot (randomised a little so a crowd doesn't fire in sync).")]
    public float firstShotDelay = 1f;

    // The spawner raises this as the game gets harder. 2 = shoots twice as often.
    public float FireRateMultiplier { get; set; } = 1f;

    float nextShotTime;
    float spiralAngle; // how far the spiral has turned so far

    void Start()
    {
        nextShotTime = Time.time + firstShotDelay * Random.Range(0.5f, 1.5f);
    }

    void Update()
    {
        if (Time.time < nextShotTime || bulletPrefab == null) return;

        Transform player = PlayerLocator.Find();
        if (player == null) return;

        Vector2 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > range) return; // too far: wait until they're closer

        nextShotTime = Time.time + fireInterval / Mathf.Max(0.01f, FireRateMultiplier);
        Fire(toPlayer.normalized);
    }

    void Fire(Vector2 aim)
    {
        int count = Mathf.Max(1, bulletsPerShot);

        switch (pattern)
        {
            case ShotPattern.Aimed:
                for (int i = 0; i < count; i++)
                {
                    // e.g. 3 bullets: -15, 0, +15 degrees around the aim
                    float offset = (i - (count - 1) / 2f) * spreadAngle;
                    Shoot(Rotate(aim, offset));
                }
                break;

            case ShotPattern.Ring:
                for (int i = 0; i < count; i++)
                    Shoot(Rotate(Vector2.right, 360f * i / count));
                break;

            case ShotPattern.Spiral:
                for (int i = 0; i < count; i++)
                    Shoot(Rotate(Vector2.right, spiralAngle + 360f * i / count));
                spiralAngle += spiralTurn;
                break;
        }
    }

    void Shoot(Vector2 direction)
    {
        // Reuse a finished bullet if there is one (much cheaper than creating a new one)
        EnemyBullet bullet = PrefabPool.Get(bulletPrefab, transform.position);
        bullet.Launch(direction * bulletSpeed, damage, bulletLifetime);
    }

    // Turns a direction by some degrees (positive = anticlockwise)
    static Vector2 Rotate(Vector2 direction, float degrees)
    {
        return Quaternion.Euler(0f, 0f, degrees) * direction;
    }

    // Shows the shooting range in the Scene view when the enemy is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
