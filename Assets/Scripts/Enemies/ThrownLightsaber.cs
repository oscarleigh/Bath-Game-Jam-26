using UnityEngine;

// The spinning lightsaber thrown by LightsaberThrower (Darth Vader).
// Made in code by LightsaberThrower.Create, so there's no prefab for it.
//   Out:  flies away from Vader, slowing to a stop after Throw Distance
//   Back: speeds up towards wherever Vader is now, and disappears into his hand
// Hurts the Player whenever any part of the spinning blade touches them.
public class ThrownLightsaber : MonoBehaviour
{
    LightsaberThrower owner;
    Vector2 direction;
    float startSpeed;      // speed at the start of the throw (slows to 0)
    float timeOut;         // seconds since the throw
    float returnTimer;     // seconds since it turned back
    bool returning;
    SpriteRenderer spriteRenderer;

    public bool IsFlying { get; private set; }

    const float OutlineWidth = 0.04f;   // same thickness as the enemy bullets' outline

    public static ThrownLightsaber Create(LightsaberThrower owner)
    {
        GameObject go = new GameObject("ThrownLightsaber");
        ThrownLightsaber saber = go.AddComponent<ThrownLightsaber>();
        saber.owner = owner;

        saber.spriteRenderer = go.AddComponent<SpriteRenderer>();
        saber.spriteRenderer.sprite = owner.saberSprite;
        saber.spriteRenderer.sortingOrder = 6;   // above characters, so you can see it coming
        if (owner.saberSprite != null)
        {
            float width = Mathf.Max(0.01f, owner.saberSprite.bounds.size.x);
            go.transform.localScale = Vector3.one * (owner.saberLength / width);
        }
        // Black outline, like the enemy bullets: 8 black copies of the picture behind
        // it, each nudged a little, so only a thin black rim shows
        if (owner.saberSprite != null)
        {
            float scale = Mathf.Max(0.0001f, go.transform.localScale.x);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                GameObject copy = new GameObject("Outline");
                copy.transform.SetParent(go.transform, false);
                copy.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (OutlineWidth / scale);
                SpriteRenderer sr = copy.AddComponent<SpriteRenderer>();
                sr.sprite = owner.saberSprite;
                sr.color = Color.black;
                sr.sortingOrder = saber.spriteRenderer.sortingOrder - 1;
            }
        }

        go.SetActive(false);
        return saber;
    }

    public void Throw(Vector2 throwDirection)
    {
        direction = throwDirection;
        // Slowing evenly to 0 over Out Time covers Throw Distance when the start speed is twice the average
        startSpeed = 2f * owner.throwDistance / Mathf.Max(0.05f, owner.outTime);
        timeOut = 0f;
        returnTimer = 0f;
        returning = false;
        IsFlying = true;
        transform.position = owner.transform.position;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (owner == null) { Destroy(gameObject); return; }

        float dt = Time.deltaTime;
        transform.Rotate(0f, 0f, owner.spinSpeed * dt);

        if (!returning)
        {
            timeOut += dt;
            float t = Mathf.Clamp01(timeOut / owner.outTime);
            float speed = Mathf.Lerp(startSpeed, 0f, t);
            transform.position += (Vector3)(direction * speed * dt);
            if (t >= 1f) returning = true;
        }
        else
        {
            // Speed up over half a second, then fly at Return Speed towards Vader
            returnTimer += dt;
            float speed = owner.returnSpeed * Mathf.Clamp01(returnTimer / 0.5f);
            Vector3 toOwner = owner.transform.position - transform.position;
            if (toOwner.magnitude <= Mathf.Max(0.4f, speed * dt))
            {
                IsFlying = false;
                gameObject.SetActive(false);
                owner.Caught();
                return;
            }
            transform.position += toOwner.normalized * speed * dt;
        }

        HitPlayer();
    }

    // The blade is a line through the saber's middle, as long as Saber Length.
    // If the Player is close enough to any point on that line, they get hurt
    // (PlayerHealth ignores repeat hits during its invincibility time).
    void HitPlayer()
    {
        Transform player = PlayerLocator.Find();
        if (player == null) return;

        Vector2 half = (Vector2)transform.right * owner.saberLength / 2f;
        Vector2 a = (Vector2)transform.position - half;
        Vector2 b = (Vector2)transform.position + half;
        Vector2 p = player.position;
        float along = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        if (Vector2.Distance(p, a + (b - a) * along) > owner.hitRadius) return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.TakeDamage(owner.damage);
    }
}
