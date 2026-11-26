using System.Collections.Generic;
using UnityEngine;

// Moves the Orbiting Blades visuals around the player every frame.
// Added to the Player automatically by OrbitAttackData, you don't need to add it yourself.
public class OrbitBlades : MonoBehaviour
{
    OrbitAttackData data;
    PlayerAttack player;
    List<Transform> blades = new List<Transform>();
    float angle;

    public void Setup(OrbitAttackData orbitData, PlayerAttack owner)
    {
        data = orbitData;
        player = owner;
        Rebuild();
    }

    void Update()
    {
        if (data == null) return;

        // Blade Storm adds blades mid-run, so rebuild when the count changes
        if (blades.Count != data.TotalBlades) Rebuild();

        angle += data.spinSpeed * Time.deltaTime;
        float radius = data.FinalRadius(player);

        for (int i = 0; i < blades.Count; i++)
        {
            float a = (angle + i * 360f / blades.Count) * Mathf.Deg2Rad;
            blades[i].position = transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
            blades[i].rotation = Quaternion.Euler(0, 0, angle * data.bladeSelfSpin / Mathf.Max(1f, data.spinSpeed));
        }
    }

    public List<Vector2> BladePositions()
    {
        List<Vector2> positions = new List<Vector2>();
        foreach (Transform blade in blades) positions.Add(blade.position);
        return positions;
    }

    void Rebuild()
    {
        ClearBlades();

        Sprite sprite = data.bladeSprite != null ? data.bladeSprite : RuntimeSprites.White;
        float spriteWidth = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);

        for (int i = 0; i < data.TotalBlades; i++)
        {
            // Not a child of the player, so the player's scale doesn't squash it
            GameObject blade = new GameObject("OrbitBlade");
            SpriteRenderer sr = blade.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = data.bladeColor;
            sr.sortingOrder = 5;
            blade.transform.localScale = Vector3.one * (data.bladeSize / spriteWidth);
            blade.transform.position = transform.position;
            blades.Add(blade.transform);
        }
    }

    void ClearBlades()
    {
        foreach (Transform blade in blades)
        {
            if (blade != null) Destroy(blade.gameObject);
        }
        blades.Clear();
    }

    void OnDestroy() { ClearBlades(); }
}
