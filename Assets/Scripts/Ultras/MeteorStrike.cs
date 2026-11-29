using UnityEngine;

// The Fireball ultra (Meteor Strike): a shadow grows under the Player while a
// meteor falls out of the sky, then it crashes down on the Player's position,
// hurting every enemy in a big circle. It never hurts the Player.
// Started by TimedUltras, you don't add this yourself.
public class MeteorStrike : MonoBehaviour
{
    ProjectileAttackData data;
    Transform player;
    int damage;
    float elapsed;
    SpriteRenderer shadow;
    SpriteRenderer meteor;
    Vector2 skyOffset = new Vector2(5f, 14f);   // where the meteor starts, relative to where it lands

    public static void Drop(ProjectileAttackData data, Transform player, int fireballDamage)
    {
        GameObject go = new GameObject("MeteorStrike");
        go.transform.position = player.position;
        MeteorStrike strike = go.AddComponent<MeteorStrike>();
        strike.data = data;
        strike.player = player;
        strike.damage = Mathf.Max(1, Mathf.RoundToInt(fireballDamage * data.meteorDamageMultiplier));

        strike.shadow = MakeSprite("Shadow", go.transform, data.meteorShadowSprite, data.meteorRadius * 2f, -1);
        strike.meteor = MakeSprite("Meteor", go.transform, data.meteorSprite, data.meteorSize, 20);
        strike.Place(0f);
    }

    static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, float worldSize, int order)
    {
        if (sprite == null) return null;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.01f, sprite.bounds.size.x));
        return renderer;
    }

    void Update()
    {
        elapsed += Time.deltaTime;

        // Follow the Player until it lands: it always hits where you are
        if (player != null) transform.position = player.position;

        float t = Mathf.Clamp01(elapsed / data.meteorWarning);
        Place(t);

        if (t >= 1f) Impact();
    }

    // t = 0 when it appears, 1 when it lands
    void Place(float t)
    {
        if (shadow != null)
        {
            Color c = shadow.color;
            c.a = Mathf.Lerp(0.15f, 0.6f, t);
            shadow.color = c;
        }
        if (meteor != null)
        {
            // Speeds up as it falls
            meteor.transform.localPosition = skyOffset * (1f - t * t);
            meteor.transform.Rotate(0f, 0f, -360f * Time.deltaTime);
        }
    }

    void Impact()
    {
        Vector2 centre = transform.position;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(centre, data.meteorRadius))
        {
            Health health = hit.GetComponent<Health>();   // only enemies have Health
            if (health != null && !health.IsDead) health.TakeDamage(damage);
        }

        DeathBurst.Spawn(centre, new Color(1f, 0.45f, 0.1f), 30, data.meteorRadius);
        CameraFollow.Shake(0.7f);
        SoundManager.Play(Sound.BossDefeated);   // the biggest boom in the game (placeholder)
        Destroy(gameObject);
    }
}
