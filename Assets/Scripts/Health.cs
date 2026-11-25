using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHealth = 30;
    int currentHealth;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        Debug.Log(gameObject.name + " took " + amount + " damage, " + currentHealth + " left");

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
}
}