using UnityEngine;
using TMPro;

// Puts the Player to sleep for a few seconds (Tall Girl's purple beam).
// While asleep the Player can't move or use aimed attacks (IJKL), but weapons
// that attack on their own (Aura, Orbiting Blades, Chain Lightning...) keep working.
// The Player turns a little purple and "z Z z" floats above them.
//
// You don't add this yourself: call PlayerSleep.Apply(player, 3f).
public class PlayerSleep : MonoBehaviour
{
    static readonly Color SleepTint = new Color(0.75f, 0.6f, 1f);

    float asleepUntil;
    SpriteRenderer sprite;
    Color normalColor;
    TextMeshPro zzz;
    bool showing;

    public bool IsAsleep => Time.time < asleepUntil;

    /// Puts the Player to sleep. Being hit again while asleep restarts the timer (it doesn't add up).
    public static void Apply(GameObject player, float seconds)
    {
        PlayerSleep sleep = player.GetComponent<PlayerSleep>();
        if (sleep == null) sleep = player.AddComponent<PlayerSleep>();
        sleep.asleepUntil = Time.time + seconds;
        sleep.Show(true);
    }

    /// True if this Player is asleep right now. Movement and attacks ask this.
    public static bool Check(Component player)
    {
        PlayerSleep sleep = player.GetComponent<PlayerSleep>();
        return sleep != null && sleep.IsAsleep;
    }

    void Update()
    {
        if (!showing) return;
        if (!IsAsleep) { Show(false); return; }

        // Little bob so the z's look like they're drifting
        zzz.transform.localPosition = new Vector3(0.4f, 1.6f + Mathf.Sin(Time.time * 3f) * 0.12f, 0f);
    }

    void Show(bool on)
    {
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (on == showing) return;
        showing = on;

        if (sprite != null)
        {
            if (on) { normalColor = sprite.color; sprite.color = normalColor * SleepTint; }
            else sprite.color = normalColor;
        }

        if (zzz == null)
        {
            GameObject go = new GameObject("Zzz");
            go.transform.SetParent(transform, false);
            zzz = go.AddComponent<TextMeshPro>();
            zzz.text = "z <size=130%>Z</size> <size=160%>z</size>";
            zzz.fontSize = 5f;
            zzz.fontStyle = FontStyles.Bold;
            zzz.color = new Color(0.8f, 0.6f, 1f);
            zzz.alignment = TextAlignmentOptions.Center;
            zzz.GetComponent<MeshRenderer>().sortingOrder = 50;
        }
        zzz.gameObject.SetActive(on);
    }

    void OnDisable()
    {
        if (showing) Show(false);
    }
}
