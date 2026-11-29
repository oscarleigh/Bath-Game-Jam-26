using UnityEngine;

// Makes an enemy spin round and round while it walks (the Imogen enemy).
// Put it on an enemy next to EnemyChase: EnemyChase still walks it towards the
// Player, this just keeps it turning.
//
// It spins the physics body, not just the picture, so the movement stays smooth
// and the hitbox turns with it.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemySpin : MonoBehaviour
{
    [Tooltip("Degrees per second. Negative = clockwise.")]
    public float spinSpeed = 360f;

    Rigidbody2D body;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = false;   // enemies normally can't rotate; this one has to
    }

    // FixedUpdate = physics step. Set every step so bumping into things can't stop the spin.
    void FixedUpdate()
    {
        body.angularVelocity = spinSpeed;
    }
}
