using UnityEngine;

// The Punch ultra (Tornado): a whirlwind that drifts forward from the punch,
// hurting enemies it touches and blowing them back and out of its way.
// Made by MeleeAttackData, you don't add this yourself.
public class Tornado : MonoBehaviour
{
    MeleeAttackData data;
    Vector2 direction;
    int damage;
    float timeLeft;
    float nextTickTime;
    SpriteRenderer sprite;

    const float TickSeconds = 0.25f;   // how often it hurts and pushes what's inside it
    const float FadeOut = 0.3f;

    public static void Launch(MeleeAttackData data, Vector2 from, Vector2 direction, int damage)
    {
        GameObject go = new GameObject("Tornado");
        go.transform.position = from;
        Tornado tornado = go.AddComponent<Tornado>();
        tornado.data = data;
        tornado.direction = direction.normalized;
        tornado.damage = Mathf.Max(1, damage);
        tornado.timeLeft = data.tornadoLifetime;
        tornado.nextTickTime = Time.time;

        if (data.tornadoSprite != null)
        {
            tornado.sprite = go.AddComponent<SpriteRenderer>();
            tornado.sprite.sprite = data.tornadoSprite;
            tornado.sprite.sortingOrder = 4;
            float width = Mathf.Max(0.01f, data.tornadoSprite.bounds.size.x);
            go.transform.localScale = Vector3.one * (data.tornadoRadius * 2f / width);
        }
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }

        transform.position += (Vector3)(direction * data.tornadoSpeed * Time.deltaTime);

        if (sprite != null)
        {
            // Wobble side to side a little, like a real twister
            sprite.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 18f) * 8f);
            Color c = sprite.color;
            c.a = Mathf.Clamp01(timeLeft / FadeOut);
            sprite.color = c;
        }

        if (Time.time < nextTickTime) return;
        nextTickTime = Time.time + TickSeconds;

        Vector2 centre = transform.position;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(centre, data.tornadoRadius, data.targetLayers))
        {
            Health health = hit.GetComponent<Health>();
            if (health == null || health.IsDead) continue;
            health.TakeDamage(damage);

            // Blow it out of the way: mostly forward, partly away from the middle
            EnemyChase chase = hit.GetComponent<EnemyChase>();
            if (chase != null)
            {
                Vector2 outward = ((Vector2)hit.transform.position - centre).normalized;
                Vector2 push = (direction + outward).normalized * data.tornadoPush;
                chase.Knockback(push, 0.2f);
            }
        }
    }

    void OnDrawGizmos()
    {
        if (data == null) return;
        Gizmos.color = new Color(0.8f, 0.9f, 1f);
        Gizmos.DrawWireSphere(transform.position, data.tornadoRadius);
    }
}
