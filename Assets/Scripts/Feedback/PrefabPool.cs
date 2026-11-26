using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

// Reuses copies of a prefab instead of creating and deleting them over and over.
//
// Creating (Instantiate) and deleting (Destroy) objects is slow-ish, and a
// bullet-hell boss fires hundreds of bullets. With a pool, a bullet that's
// finished is just hidden, and the next shot un-hides it in a new place.
//
//   EnemyBullet b = PrefabPool.Get(bulletPrefab, position);   // instead of Instantiate
//   PrefabPool.Release(b);                                     // instead of Destroy
//
// Pooled objects belong to the world scene, so a new pool starts in every world.
public static class PrefabPool
{
    // One pool per prefab
    static Dictionary<Component, ObjectPool<Component>> pools = new Dictionary<Component, ObjectPool<Component>>();

    // Domain Reload is off in this project: reset on every Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        pools = new Dictionary<Component, ObjectPool<Component>>();
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    // The old world's pooled objects were destroyed with it: forget them
    static void OnSceneUnloaded(Scene scene) => pools.Clear();

    public static T Get<T>(T prefab, Vector3 position) where T : Component
    {
        if (!pools.TryGetValue(prefab, out ObjectPool<Component> pool))
        {
            pool = new ObjectPool<Component>(
                () => CreateCopy(prefab),
                item => item.gameObject.SetActive(true),
                item => item.gameObject.SetActive(false),
                item => { if (item != null) Object.Destroy(item.gameObject); },
                collectionCheck: false, defaultCapacity: 64, maxSize: 2000);
            pools[prefab] = pool;
        }

        Component copy = pool.Get();
        copy.transform.position = position;
        // Physics keeps its own copy of the position: move that too, or the
        // object would "teleport" back to where it was last used for one step
        Rigidbody2D body = copy.GetComponent<Rigidbody2D>();
        if (body != null) body.position = position;
        return (T)copy;
    }

    public static void Release(Component item)
    {
        if (item == null || !item.gameObject.activeSelf) return;   // already released
        PooledFrom tag = item.GetComponent<PooledFrom>();
        if (tag != null && pools.TryGetValue(tag.prefab, out ObjectPool<Component> pool))
            pool.Release(item);
        else
            Object.Destroy(item.gameObject);   // not from a pool (or the pool was reset): just delete it
    }

    static Component CreateCopy(Component prefab)
    {
        Component copy = Object.Instantiate(prefab);
        copy.name = prefab.name;
        // Remember which prefab it's a copy of, so Release knows which pool it goes back to
        copy.gameObject.AddComponent<PooledFrom>().prefab = prefab;
        return copy;
    }

    // A tag added to every pooled copy
    public class PooledFrom : MonoBehaviour
    {
        public Component prefab;
    }
}
