using UnityEngine;

// One airplane bomb from an AirplaneLauncher. Made in code, you don't add this yourself.
public class Airplane : MonoBehaviour
{
    AirplaneLauncher data;
    Vector2 direction;
    float timeLeft;
    SpriteRenderer sprite;

    public static void Launch(AirplaneLauncher data, Vector2 from, Vector2 direction)
    {
        GameObject go = new GameObject("Airplane");
        go.transform.position = from;
        Airplane plane = go.AddComponent<Airplane>();
        plane.data = data;
        plane.direction = direction;
        plane.timeLeft = data.lifetime;

        plane.sprite = go.AddComponent<SpriteRenderer>();
        plane.sprite.sprite = data.airplaneSprite != null ? data.airplaneSprite : RuntimeSprites.White;
        plane.sprite.color = data.color;
        plane.sprite.sortingOrder = 15;
        float width = Mathf.Max(0.01f, plane.sprite.sprite.bounds.size.x);
        go.transform.localScale = Vector3.one * (data.size / width);
        plane.FaceDirection();
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        Transform player = PlayerLocator.Find();

        // Turn towards the Player, but only so fast
        if (player != null)
        {
            Vector2 toPlayer = player.position - transform.position;
            if (toPlayer.magnitude <= data.triggerRadius) { Explode(); return; }

            float maxTurn = data.turnSpeed * Time.deltaTime;
            float angle = Vector2.SignedAngle(direction, toPlayer);
            direction = Quaternion.Euler(0f, 0f, Mathf.Clamp(angle, -maxTurn, maxTurn)) * direction;
        }

        transform.position += (Vector3)(direction * data.speed * Time.deltaTime);
        FaceDirection();

        // Flash red in its last second, so you can see it's about to go off
        if (timeLeft < 1f)
            sprite.color = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? Color.red : data.color;

        if (timeLeft <= 0f) Explode();
    }

    void FaceDirection()
    {
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    void Explode()
    {
        Vector2 centre = transform.position;
        Transform player = PlayerLocator.Find();
        if (player != null && ((Vector2)player.position - centre).magnitude <= data.blastRadius)
        {
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null) health.TakeDamage(data.damage);
        }

        DeathBurst.Spawn(centre, new Color(1f, 0.55f, 0.15f), 12, data.blastRadius * 0.6f);
        CameraFollow.Shake(0.15f);
        SoundManager.Play(Sound.EnemyDeath);
        Destroy(gameObject);
    }
}
