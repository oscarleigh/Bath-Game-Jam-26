using UnityEngine;

// A jagged lightning bolt between two points that fades out and removes itself.
public class LightningBolt : MonoBehaviour
{
    SpriteRenderer[] parts;
    Color color;
    float duration;
    float timer;

    public static void Spawn(Vector2 from, Vector2 to, Color color, float width, float duration)
    {
        GameObject root = new GameObject("LightningBolt");

        // Break the line into zig-zag pieces
        const int segments = 6;
        Vector2 line = to - from;
        Vector2 sideways = new Vector2(-line.y, line.x).normalized;
        float jitter = Mathf.Min(0.5f, line.magnitude * 0.15f);

        Vector2 previous = from;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 point = i == segments
                ? to
                : from + line * (i / (float)segments) + sideways * Random.Range(-jitter, jitter);
            MakeSegment(root.transform, previous, point, color, width);
            previous = point;
        }

        LightningBolt bolt = root.AddComponent<LightningBolt>();
        bolt.parts = root.GetComponentsInChildren<SpriteRenderer>();
        bolt.color = color;
        bolt.duration = duration;
    }

    static void MakeSegment(Transform parent, Vector2 a, Vector2 b, Color color, float width)
    {
        GameObject segment = new GameObject("Segment");
        segment.transform.SetParent(parent, false);

        SpriteRenderer sr = segment.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSprites.White;
        sr.color = color;
        sr.sortingOrder = 20;

        Vector2 piece = b - a;
        segment.transform.position = (a + b) / 2f;
        segment.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(piece.y, piece.x) * Mathf.Rad2Deg);
        segment.transform.localScale = new Vector3(piece.magnitude + width, width, 1f); // + width hides gaps at the corners
    }

    void Update()
    {
        timer += Time.deltaTime;
        float alpha = 1f - timer / duration;
        if (alpha <= 0f) { Destroy(gameObject); return; }

        Color c = new Color(color.r, color.g, color.b, alpha);
        foreach (SpriteRenderer part in parts) part.color = c;
    }
}

// A plain white 1x1 world-unit square, made in code so no image file is needed.
public static class RuntimeSprites
{
    static Sprite white;

    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                Texture2D texture = new Texture2D(4, 4);
                Color[] pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                texture.SetPixels(pixels);
                texture.Apply();
                white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }
            return white;
        }
    }
}
