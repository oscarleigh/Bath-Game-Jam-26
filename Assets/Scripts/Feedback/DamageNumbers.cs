using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using TMPro;

// Little numbers that pop up when an enemy is hurt, float upwards and fade.
//
// Call DamageNumbers.Show(position, amount) from anywhere.
//
// With lots of enemies there can be hundreds of these a minute, so instead of
// creating and deleting a text object each time, finished numbers are hidden
// and reused. That's called "pooling" (see PrefabPool for the bullets' version).
public static class DamageNumbers
{
    // ---- Change these to restyle ----
    const float FontSize = 3.5f;
    const float Lifetime = 0.6f;
    const float RiseDistance = 0.9f;
    const int MaxOnScreen = 60;            // skip new numbers past this, so huge fights stay readable
    static readonly Color NumberColor = new Color(1f, 0.95f, 0.6f);

    static ObjectPool<DamageNumber> pool;
    static int active;

    // Domain Reload is off in this project: reset the statics on every Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        pool = null;
        active = 0;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    // The numbers live in the world scene, so they're destroyed when it unloads.
    // Start a fresh pool for the next world.
    static void OnSceneUnloaded(Scene scene) { pool = null; active = 0; }

    public static void Show(Vector3 position, int amount)
    {
        if (active >= MaxOnScreen) return;

        if (pool == null)
            pool = new ObjectPool<DamageNumber>(Create,
                n => { n.gameObject.SetActive(true); active++; },   // when taken out of the pool
                n => { n.gameObject.SetActive(false); active--; },  // when put back
                n => { if (n != null) Object.Destroy(n.gameObject); });

        DamageNumber number = pool.Get();
        number.Begin(position + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f), amount, pool);
    }

    static DamageNumber Create()
    {
        GameObject go = new GameObject("DamageNumber");
        TextMeshPro text = go.AddComponent<TextMeshPro>();
        text.fontSize = FontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.color = NumberColor;
        text.sortingOrder = 20;   // above enemies, the Player and bullets
        text.rectTransform.sizeDelta = new Vector2(3f, 1f);
        return go.AddComponent<DamageNumber>();
    }

    // One floating number. Animates itself, then goes back into the pool.
    public class DamageNumber : MonoBehaviour
    {
        TextMeshPro text;
        ObjectPool<DamageNumber> owner;
        Vector3 start;
        float age;

        public void Begin(Vector3 position, int amount, ObjectPool<DamageNumber> pool)
        {
            if (text == null) text = GetComponent<TextMeshPro>();
            owner = pool;
            start = position;
            age = 0f;
            text.text = amount.ToString();
            transform.position = position;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / Lifetime;
            if (t >= 1f) { owner.Release(this); return; }

            // Rise quickly then slow down; pop bigger at the start; fade out at the end
            float rise = 1f - (1f - t) * (1f - t);
            transform.position = start + Vector3.up * RiseDistance * rise;
            transform.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(1.5f, 1f, t / 0.15f) : 1f);
            Color c = NumberColor;
            c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            text.color = c;
        }
    }
}
