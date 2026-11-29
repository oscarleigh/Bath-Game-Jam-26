using UnityEngine;

// Slows an enemy down for a while and tints it blue (the Icicle weapon adds
// this to enemies it hits). Hitting a chilled enemy again just restarts the timer.
//
// You don't add this yourself: call Chill.Apply(enemy, 0.5f, 1f, tint).
public class Chill : MonoBehaviour
{
    EnemyChase chase;
    EnemyFeedback feedback;
    SpriteRenderer spriteRenderer;
    Color colorBeforeChill;   // only used for enemies without EnemyFeedback
    float chilledUntil;
    float currentMultiplier = 1f;
    bool chilled;

    public static void Apply(GameObject enemy, float speedMultiplier, float seconds, Color tint)
    {
        Chill chill = enemy.GetComponent<Chill>();
        if (chill == null) chill = enemy.AddComponent<Chill>();
        chill.Refresh(speedMultiplier, seconds, tint);
    }

    void Awake()
    {
        chase = GetComponent<EnemyChase>();
        feedback = GetComponent<EnemyFeedback>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Refresh(float speedMultiplier, float seconds, Color tint)
    {
        // A weaker slow doesn't replace a stronger one that's still going
        currentMultiplier = chilled ? Mathf.Min(currentMultiplier, speedMultiplier) : speedMultiplier;
        chilledUntil = Mathf.Max(chilledUntil, Time.time + seconds);

        if (chase != null) chase.slowMultiplier = currentMultiplier;

        if (!chilled)
        {
            if (feedback != null) feedback.SetTint(tint);
            else if (spriteRenderer != null)
            {
                colorBeforeChill = spriteRenderer.color;
                spriteRenderer.color = colorBeforeChill * tint;
            }
        }

        chilled = true;
        enabled = true;
    }

    void Update()
    {
        if (Time.time < chilledUntil) return;

        // Warm again
        if (chase != null) chase.slowMultiplier = 1f;
        if (feedback != null) feedback.SetTint(Color.white);
        else if (spriteRenderer != null) spriteRenderer.color = colorBeforeChill;

        chilled = false;
        currentMultiplier = 1f;
        enabled = false;
    }
}
