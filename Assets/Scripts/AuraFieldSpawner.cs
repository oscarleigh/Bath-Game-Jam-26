using UnityEngine;

// The Aura Fields evolution: every few seconds a small aura appears somewhere
// near the Player and damages enemies inside it for a while.
//
// You don't add this yourself: the Aura weapon adds it to the Player once the
// Aura Fields upgrade has been taken. The fields copy the Player's aura, so aura
// upgrades (damage, range, cooldown) make the fields stronger too.
public class AuraFieldSpawner : MonoBehaviour
{
    // ---- Change these to tune Aura Fields ----
    const float SizeFraction = 0.5f;     // a field is half as wide as the Player's aura
    const float DamageFraction = 0.75f;  // and does 3/4 of its damage
    const float SpawnEvery = 3f;         // seconds between new fields
    const float FieldLifetime = 9f;      // seconds each field lasts (so about 3 at once)
    const float SpawnDistance = 9f;      // fields appear up to this far from the Player

    AuraAttackData aura;
    PlayerAttack player;
    float nextSpawnTime;

    public void Setup(AuraAttackData auraData, PlayerAttack owner)
    {
        aura = auraData;
        player = owner;
        nextSpawnTime = Time.time; // the first field appears straight away
    }

    void Update()
    {
        if (aura == null || player == null || Time.time < nextSpawnTime) return;
        nextSpawnTime = Time.time + SpawnEvery;

        Vector2 spot;
        if (!FindSpot(out spot)) return;

        float radius = aura.FinalRange(player) * SizeFraction;
        int damage = Mathf.Max(1, Mathf.RoundToInt(player.FinalDamage(aura) * DamageFraction));
        float tick = player.FinalCooldown(aura);

        GameObject field = new GameObject("AuraField");
        field.transform.position = spot;
        field.AddComponent<AuraField>().Setup(aura, radius, damage, tick, FieldLifetime);
    }

    // A random spot near the Player. In a world with a map, it has to be on the ground.
    bool FindSpot(out Vector2 spot)
    {
        WorldMap map = WorldMap.Current;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            spot = (Vector2)transform.position + Random.insideUnitCircle * SpawnDistance;
            if (map == null || map.IsWalkable(spot)) return true;
        }
        spot = transform.position;
        return false;
    }
}
