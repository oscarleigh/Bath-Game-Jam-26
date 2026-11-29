using UnityEngine;

// A floor that never runs out, so a world can be "infinite".
//
// How it works: one big tiled sprite always sits under the camera. Every frame
// it jumps to the camera, but only in whole-tile steps, so the pattern never
// looks like it is moving. The Player walks across it, and when the camera gets
// near the edge, the floor quietly hops along with it.
//
// You don't need to add this to anything: if a world has no InfiniteBackground,
// GameManager creates one with a plain chequered floor. To give a world its own
// floor, add an empty GameObject to that world scene, add this component, and
// drag a sprite into Tile Sprite. That sprite must:
//   - repeat seamlessly (its left edge matches its right edge, top matches bottom)
//   - have Mesh Type set to "Full Rect" in its import settings (click the image
//     in the Project window, look in the Inspector), or tiling won't work
//
// [DefaultExecutionOrder(100)] makes this run after CameraFollow, so it
// moves to where the camera ended up this frame, not where it was.
[DefaultExecutionOrder(100)]
public class InfiniteBackground : MonoBehaviour
{
    [Header("Your own floor (optional)")]
    [Tooltip("A seamless, repeating image. Leave empty to use the chequered floor below.")]
    [SerializeField] private Sprite tileSprite;

    [Header("Chequered floor (used when Tile Sprite is empty)")]
    [SerializeField] private Color colorA = new Color(0.16f, 0.18f, 0.22f);
    [SerializeField] private Color colorB = new Color(0.19f, 0.21f, 0.26f);
    [Tooltip("Width of one square, in world units.")]
    [SerializeField] private float squareSize = 2f;

    [Header("Drawing")]
    [Tooltip("Lower = further back. Keep this below everything else so the floor is always behind.")]
    [SerializeField] private int sortingOrder = -1000;

    private SpriteRenderer spriteRenderer;
    private Vector2 tileSize; // how big one repeat of the pattern is, in world units

    private void Awake()
    {
        // A world with a hand-drawn map (WorldMap) uses that as its floor. Both are
        // drawn at the same depth, so leaving this on makes the map flicker in and
        // out as the camera moves. Switch this one off instead.
        if (FindAnyObjectByType<WorldMap>() != null)
        {
            Debug.LogWarning($"{gameObject.scene.name} has a WorldMap AND an InfiniteBackground. Turning the InfiniteBackground off: delete it from the scene.");
            gameObject.SetActive(false);
            return;
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

        if (tileSprite == null) tileSprite = MakeChequerSprite();

        spriteRenderer.sprite = tileSprite;
        spriteRenderer.drawMode = SpriteDrawMode.Tiled;   // repeat the image instead of stretching it
        spriteRenderer.tileMode = SpriteTileMode.Continuous;
        spriteRenderer.sortingOrder = sortingOrder;

        tileSize = tileSprite.bounds.size;
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // Make the floor big enough to cover the whole screen, plus one extra
        // tile on every side so the edges are never visible while it hops
        float viewHeight = cam.orthographicSize * 2f;
        float viewWidth = viewHeight * cam.aspect;
        int tilesWide = Mathf.CeilToInt(viewWidth / tileSize.x) + 2;
        int tilesHigh = Mathf.CeilToInt(viewHeight / tileSize.y) + 2;
        spriteRenderer.size = new Vector2(tilesWide * tileSize.x, tilesHigh * tileSize.y);

        // Follow the camera, rounded to the nearest whole tile
        Vector3 camPos = cam.transform.position;
        transform.position = new Vector3(
            Mathf.Round(camPos.x / tileSize.x) * tileSize.x,
            Mathf.Round(camPos.y / tileSize.y) * tileSize.y,
            0f);
    }

    // Builds a 2x2 chequerboard image in code, so we don't need an art file yet.
    // One tile of the pattern = 2 squares wide, so it repeats seamlessly.
    private Sprite MakeChequerSprite()
    {
        const int pixelsPerSquare = 16;
        const int size = pixelsPerSquare * 2;

        var texture = new Texture2D(size, size)
        {
            filterMode = FilterMode.Point,      // crisp edges instead of blurry ones
            wrapMode = TextureWrapMode.Repeat,
            name = "ChequerFloor"
        };

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                bool sameSquare = (x < pixelsPerSquare) == (y < pixelsPerSquare);
                texture.SetPixel(x, y, sameSquare ? colorA : colorB);
            }
        }
        texture.Apply();

        // "Pixels per unit" sets how big the image is in the world:
        // 16 pixels per square / squareSize units per square
        float pixelsPerUnit = pixelsPerSquare / Mathf.Max(0.01f, squareSize);

        // FullRect is required for Tiled drawing
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }
}
