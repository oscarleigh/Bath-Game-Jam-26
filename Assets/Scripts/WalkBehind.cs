using UnityEngine;

// For tall things the Player can walk behind, like trees.
//
// In a top-down game, something further up the screen is further away. So when
// the Player is above the tree's base, the tree is drawn ON TOP of them, and
// when they're below it, the tree is drawn underneath them. While the tree is
// covering the Player it fades out a bit, so you never lose sight of yourself
// (or the bullets around you).
//
// Setting up the prefab:
//   - The sprite's pivot must be at the base of the trunk (where it meets the ground).
//   - Set the SpriteRenderer's Sprite Sort Point to Pivot.
//   - The 2D Renderer (Assets/Settings/Renderer2D) sorts by height (Transparency
//     Sort Mode = Custom Axis, Y), so things on the same Order in Layer as the
//     tree (the enemies, order 0) are drawn in front of or behind it by how far
//     up the screen they are.
[RequireComponent(typeof(SpriteRenderer))]
public class WalkBehind : MonoBehaviour
{
    [Tooltip("Order in Layer while the Player is in front. 0 = the same as enemies, so they sort by height against it.")]
    public int normalOrder = 0;

    [Tooltip("Order in Layer while the Player is behind. Must be above the Player (5) and below bullets (10).")]
    public int behindPlayerOrder = 6;

    [Tooltip("How see-through the tree gets while it covers the Player. 1 = not at all, 0 = invisible.")]
    [Range(0f, 1f)] public float fadedAlpha = 0.45f;

    [Tooltip("How quickly it fades in and out.")]
    public float fadeSpeed = 6f;

    SpriteRenderer spriteRenderer;
    float alpha = 1f;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        Transform player = PlayerLocator.Find();
        bool playerBehind = player != null && player.position.y > transform.position.y;
        spriteRenderer.sortingOrder = playerBehind ? behindPlayerOrder : normalOrder;

        // Fade only when the tree is actually drawn over the Player's picture
        bool coveringPlayer = false;
        if (playerBehind)
        {
            SpriteRenderer playerSprite = player.GetComponent<SpriteRenderer>();
            coveringPlayer = playerSprite != null && OverlapsOnScreen(spriteRenderer.bounds, playerSprite.bounds);
        }

        alpha = Mathf.MoveTowards(alpha, coveringPlayer ? fadedAlpha : 1f, fadeSpeed * Time.deltaTime);
        Color color = spriteRenderer.color;
        color.a = alpha;
        spriteRenderer.color = color;
    }

    // Do two pictures overlap? (Only x and y matter in 2D.)
    static bool OverlapsOnScreen(Bounds a, Bounds b)
    {
        return a.min.x < b.max.x && b.min.x < a.max.x && a.min.y < b.max.y && b.min.y < a.max.y;
    }
}
