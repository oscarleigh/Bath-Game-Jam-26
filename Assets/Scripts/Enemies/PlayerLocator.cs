using UnityEngine;

// One place for enemies to ask "where is the Player?".
// Returns null if there's no living Player (in the menu, or after dying).
public static class PlayerLocator
{
    static PlayerHealth cached; // remembered so we don't search every frame

    // Domain Reload is off in this project, so clear it each time Play is pressed
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => cached = null;

    public static Transform Find()
    {
        if (cached == null)
        {
            // Normal game: GameManager knows which Player it spawned
            if (GameManager.Instance != null && GameManager.Instance.CurrentPlayer != null)
                cached = GameManager.Instance.CurrentPlayer.GetComponent<PlayerHealth>();
            // Testing a scene on its own: search for one
            else
                cached = Object.FindAnyObjectByType<PlayerHealth>();
        }

        if (cached == null || cached.IsDead) return null;
        return cached.transform;
    }
}
