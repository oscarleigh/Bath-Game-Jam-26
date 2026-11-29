using UnityEngine;
using UnityEngine.InputSystem;

// Moves the Player with WASD using Unity's 2D physics.
//
// The Player has a Rigidbody2D (a 2D physics body) and a CircleCollider2D
// (its physical shape). Instead of teleporting the Player a little each frame,
// we tell the Rigidbody2D how fast to go and let physics move it. That way the
// Player properly bumps into walls and enemies instead of walking through them.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovementScript : MonoBehaviour
{
    public float playerSpeed = 5f;

    private Rigidbody2D body;
    private Vector2 moveInput; // which way the keys are pointing, read every frame

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (PlayerStats.Instance != null)
            playerSpeed = PlayerStats.Instance.MoveSpeed;      // base speed + upgrades, from Boot
        else
            playerSpeed *= RunStats.moveSpeedMultiplier;       // testing without Boot: Inspector value + upgrades
    }

    // Update runs every frame: the best place to read the keyboard
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) { moveInput = Vector2.zero; return; }

        // Asleep (Tall Girl's beam): can't move
        if (PlayerSleep.Check(this)) { moveInput = Vector2.zero; return; }

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.wKey.isPressed) vertical += 1f;
        if (keyboard.sKey.isPressed) vertical -= 1f;

        // Normalize so moving diagonally isn't faster than moving straight
        moveInput = new Vector2(horizontal, vertical).normalized;
    }

    // FixedUpdate runs in step with the physics engine: the place to move a Rigidbody2D
    private void FixedUpdate()
    {
        body.linearVelocity = moveInput * playerSpeed;
    }

    // When the Player dies this script gets turned off. Stop them sliding away.
    private void OnDisable()
    {
        moveInput = Vector2.zero;
        if (body != null) body.linearVelocity = Vector2.zero;
    }
}
