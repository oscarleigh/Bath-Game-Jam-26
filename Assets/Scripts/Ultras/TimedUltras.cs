using UnityEngine;

// Runs the ultras that go off on their own every so often, instead of when you attack:
//   Meteor Strike (Fireball ultra) and Hailstorm (Icicle ultra).
// Each waits a random 15-30 seconds (set on the weapon assets), then fires.
// They have separate random timers, so they rarely go off at the same moment.
//
// Creates itself when the game starts, so you don't need to put it in a scene.
public class TimedUltras : MonoBehaviour
{
    static TimedUltras instance;

    float nextMeteorTime = -1f;   // -1 = not owned yet
    float nextHailTime = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (instance != null) return;
        GameObject go = new GameObject("TimedUltras");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TimedUltras>();
    }

    void Update()
    {
        // Uses game time, so the timers stop while paused or choosing an upgrade
        float now = Time.time;

        Transform player = PlayerLocator.Find();
        PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
        PlayerAttack attack = player != null ? player.GetComponent<PlayerAttack>() : null;
        bool playing = attack != null && health != null && !health.IsDead;

        // ---- Meteor Strike ----
        ProjectileAttackData fireball = Owned<ProjectileAttackData>();
        if (!RunStats.meteorStrike || fireball == null) nextMeteorTime = -1f;
        else if (nextMeteorTime < 0f) nextMeteorTime = now + Random.Range(fireball.meteorMinInterval, fireball.meteorMaxInterval);
        else if (playing && now >= nextMeteorTime)
        {
            MeteorStrike.Drop(fireball, player, attack.FinalDamage(fireball));
            nextMeteorTime = now + Random.Range(fireball.meteorMinInterval, fireball.meteorMaxInterval);
        }

        // ---- Hailstorm ----
        IcicleAttackData icicle = Owned<IcicleAttackData>();
        if (!RunStats.hailstorm || icicle == null) nextHailTime = -1f;
        else if (nextHailTime < 0f) nextHailTime = now + Random.Range(icicle.hailMinInterval, icicle.hailMaxInterval);
        else if (playing && now >= nextHailTime)
        {
            int hailDamage = Mathf.Max(1, Mathf.RoundToInt(attack.FinalDamage(icicle) * icicle.hailDamageFraction));
            Hailstorm.Start(icicle, hailDamage);
            nextHailTime = now + Random.Range(icicle.hailMinInterval, icicle.hailMaxInterval);
        }
    }

    // The first weapon of this kind the Player owns this run (or null)
    static T Owned<T>() where T : AttackData
    {
        foreach (AttackData attack in RunStats.ownedAttacks)
            if (attack is T match) return match;
        return null;
    }
}
