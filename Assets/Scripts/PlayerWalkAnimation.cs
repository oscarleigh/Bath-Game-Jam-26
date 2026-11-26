using UnityEngine;

// A simple flipbook animation for the Player.
//
// Standing still: shows the Idle Sprite.
// Moving: flicks through the Walk Frames in order, looping, like a flipbook.
//
// It decides "moving or not" from the Rigidbody2D's velocity, so it always
// matches what the Player is really doing (stopped by a wall = idle).
//
// Everything is set in the Inspector on the Player prefab:
//   - drag sprites into Walk Frames (and change their order) to change the cycle
//   - Frames Per Second changes how fast the legs move
public class PlayerWalkAnimation : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private Sprite idleSprite;
    [Tooltip("Played in order, then loops back to the first one.")]
    [SerializeField] private Sprite[] walkFrames;

    [Header("Timing")]
    [Tooltip("How many walk frames to show per second. Higher = faster steps.")]
    [SerializeField] private float framesPerSecond = 6f;
    [Tooltip("Below this speed the Player counts as standing still.")]
    [SerializeField] private float minWalkSpeed = 0.1f;

    [Header("Facing")]
    [Tooltip("Mirror the sprite so the Player faces the way they walk.")]
    [SerializeField] private bool faceWalkDirection = true;
    [Tooltip("Which way the drawings face. The current player art faces left, so it gets mirrored when walking right.")]
    [SerializeField] private bool artFacesRight = false;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private int frameIndex;  // which walk frame we're on
    private float frameTimer; // seconds since we last changed frame

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();

        // If no idle sprite was set, use whatever the SpriteRenderer started with
        if (idleSprite == null) idleSprite = spriteRenderer.sprite;
    }

    private void Update()
    {
        Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
        bool walking = velocity.magnitude > minWalkSpeed && walkFrames != null && walkFrames.Length > 0;

        if (walking)
        {
            // Count up time; every 1/framesPerSecond seconds, move to the next frame
            frameTimer += Time.deltaTime;
            float secondsPerFrame = 1f / Mathf.Max(0.01f, framesPerSecond);
            while (frameTimer >= secondsPerFrame)
            {
                frameTimer -= secondsPerFrame;
                frameIndex = (frameIndex + 1) % walkFrames.Length; // % wraps back to 0 at the end
            }
            spriteRenderer.sprite = walkFrames[frameIndex];
        }
        else
        {
            // Standing still: idle pose, and start the walk from frame 0 next time
            spriteRenderer.sprite = idleSprite;
            frameIndex = 0;
            frameTimer = 0f;
        }

        // Only change facing while actually moving sideways, so the Player
        // keeps facing the last direction when they stop.
        // flipX = true draws the sprite mirrored left-to-right.
        if (faceWalkDirection && Mathf.Abs(velocity.x) > minWalkSpeed)
        {
            bool movingRight = velocity.x > 0f;
            bool artAlreadyFacesThatWay = movingRight == artFacesRight;
            spriteRenderer.flipX = !artAlreadyFacesThatWay;
        }
    }
}
