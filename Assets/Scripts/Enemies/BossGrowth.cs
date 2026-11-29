using UnityEngine;

// Makes a boss grow a little every few seconds, up to a maximum size (Tall Girl).
// The hitbox grows with the picture.
public class BossGrowth : MonoBehaviour
{
    [Tooltip("Seconds between growth spurts.")]
    public float interval = 15f;
    [Tooltip("Each growth spurt multiplies the size by this. 1.1 = 10% bigger.")]
    public float growthPerStep = 1.1f;
    [Tooltip("Never grows past this many times its starting size.")]
    public float maxSize = 3f;
    [Tooltip("Seconds each growth spurt takes, so it swells up instead of popping.")]
    public float growSeconds = 0.6f;
    [Tooltip("Never grows taller or wider than this fraction of the screen. 0.9 = 90% of the screen. 0 = no screen limit.")]
    [Range(0f, 1f)] public float maxScreenFraction = 0.9f;

    Vector3 startScale;
    float currentSize = 1f;   // compared to the start
    float targetSize = 1f;
    float nextGrowTime;

    void Start()
    {
        startScale = transform.localScale;
        nextGrowTime = Time.time + interval;
    }

    void Update()
    {
        if (Time.time >= nextGrowTime && targetSize < maxSize)
        {
            nextGrowTime = Time.time + interval;
            targetSize = Mathf.Min(maxSize, ScreenLimit(), targetSize * growthPerStep);
        }

        // The screen limit can shrink (e.g. a smaller window): don't grow past it
        targetSize = Mathf.Max(currentSize, Mathf.Min(targetSize, ScreenLimit()));

        if (currentSize < targetSize)
        {
            float step = targetSize / growthPerStep * (growthPerStep - 1f) * Time.deltaTime / Mathf.Max(0.01f, growSeconds);
            currentSize = Mathf.Min(targetSize, currentSize + step);
            transform.localScale = startScale * currentSize;
        }
    }

    // The biggest size (compared to the start) that still fits on screen
    float ScreenLimit()
    {
        Camera cam = Camera.main;
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (maxScreenFraction <= 0f || cam == null || sprite == null || sprite.sprite == null) return maxSize;

        // The picture's size at starting scale (the sprite itself ignores rotation and flipping)
        Vector2 startWorldSize = Vector2.Scale(sprite.sprite.bounds.size, startScale);
        float screenHeight = cam.orthographicSize * 2f;
        float screenWidth = screenHeight * cam.aspect;

        float fitHeight = screenHeight * maxScreenFraction / Mathf.Max(0.01f, startWorldSize.y);
        float fitWidth = screenWidth * maxScreenFraction / Mathf.Max(0.01f, startWorldSize.x);
        return Mathf.Max(1f, Mathf.Min(fitHeight, fitWidth));   // never shrinks below its start size
    }
}
