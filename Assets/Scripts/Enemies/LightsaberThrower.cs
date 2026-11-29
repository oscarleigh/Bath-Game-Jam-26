using UnityEngine;

// Darth Vader's attack: throws his lightsaber at the Player. It spins out,
// slows down, then flies back to him like a boomerang, hurting the Player
// whenever it touches them (going out AND coming back). He can only throw
// again once he's caught it and the cooldown is over.
//
// Put this on an enemy prefab and drag the lightsaber picture into Saber Sprite.
// The flying saber (ThrownLightsaber) is made in code, so it needs no prefab.
public class LightsaberThrower : MonoBehaviour
{
    [Header("Saber")]
    public Sprite saberSprite;
    [Tooltip("How long the saber is in the world, in world units (the picture is scaled to fit).")]
    public float saberLength = 2f;
    [Tooltip("Damage when the saber touches the Player.")]
    public int damage = 15;
    [Tooltip("How close the Player must be to the spinning saber to get hit.")]
    public float hitRadius = 0.6f;

    [Header("Throw")]
    [Tooltip("Only throws when the Player is this close.")]
    public float throwRange = 10f;
    [Tooltip("How far the saber flies out before turning back, in world units.")]
    public float throwDistance = 8f;
    [Tooltip("Seconds the saber takes to fly out (it slows to a stop at the end).")]
    public float outTime = 0.7f;
    [Tooltip("Top speed on the way back.")]
    public float returnSpeed = 12f;
    [Tooltip("Degrees per second the saber spins while flying.")]
    public float spinSpeed = 900f;

    [Header("Timing")]
    [Tooltip("Seconds after catching the saber before the next throw.")]
    public float cooldown = 1.5f;
    [Tooltip("Seconds after appearing before the first throw.")]
    public float firstThrowDelay = 1.5f;

    ThrownLightsaber saber;   // made once, reused for every throw
    float nextThrowTime;

    void Start()
    {
        nextThrowTime = Time.time + firstThrowDelay;
    }

    void Update()
    {
        if (saber != null && saber.IsFlying) return;   // still out: wait for it to come back
        if (Time.time < nextThrowTime) return;

        Transform player = PlayerLocator.Find();
        if (player == null) return;

        Vector2 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > throwRange) return;

        if (saber == null) saber = ThrownLightsaber.Create(this);
        saber.Throw(toPlayer.normalized);
    }

    // The saber calls this when it's back in Vader's hand
    public void Caught()
    {
        nextThrowTime = Time.time + cooldown;
    }

    // Vader died or the world unloaded: take the saber with him
    void OnDestroy()
    {
        if (saber != null) Destroy(saber.gameObject);
    }
}
