using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

// A little explosion of square pieces when an enemy dies.
//
// Call DeathBurst.Spawn(position, colour, pieces, size) from anywhere.
// The pieces are pooled (hidden and reused) like DamageNumbers.
public static class DeathBurst
{
    // ---- Change these to restyle ----
    const float Lifetime = 0.45f;
    const float PieceSize = 0.18f;
    const float Speed = 5f;
    const int MaxPieces = 300;   // stop adding pieces past this, so big fights don't slow down

    static ObjectPool<Piece> pool;
    static int active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        pool = null;
        active = 0;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    static void OnSceneUnloaded(Scene scene) { pool = null; active = 0; }

    public static void Spawn(Vector3 position, Color color, int pieces, float size = 1f)
    {
        if (pool == null)
            pool = new ObjectPool<Piece>(Create,
                p => { p.gameObject.SetActive(true); active++; },
                p => { p.gameObject.SetActive(false); active--; },
                p => { if (p != null) Object.Destroy(p.gameObject); });

        for (int i = 0; i < pieces && active < MaxPieces; i++)
        {
            // Spread evenly around a circle, with a bit of randomness
            float angle = (i + Random.value * 0.5f) / pieces * Mathf.PI * 2f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            pool.Get().Begin(position, direction * Speed * size * Random.Range(0.6f, 1.2f), color, PieceSize * size, pool);
        }
    }

    static Piece Create()
    {
        GameObject go = new GameObject("BurstPiece");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSprites.White;   // a plain white square, tinted per burst
        sr.sortingOrder = 3;
        return go.AddComponent<Piece>();
    }

    // One flying square. Slows down, spins, shrinks and fades, then goes back to the pool.
    public class Piece : MonoBehaviour
    {
        SpriteRenderer sr;
        ObjectPool<Piece> owner;
        Vector2 velocity;
        Color color;
        float size, age, spin;

        public void Begin(Vector3 position, Vector2 startVelocity, Color tint, float pieceSize, ObjectPool<Piece> pool)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            owner = pool;
            transform.position = position;
            velocity = startVelocity;
            color = tint;
            size = pieceSize;
            age = 0f;
            spin = Random.Range(-720f, 720f);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / Lifetime;
            if (t >= 1f) { owner.Release(this); return; }

            velocity *= 1f - 6f * Time.deltaTime;   // air resistance
            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            transform.localScale = Vector3.one * size * (1f - t);
            Color c = color;
            c.a = 1f - t;
            sr.color = c;
        }
    }
}
