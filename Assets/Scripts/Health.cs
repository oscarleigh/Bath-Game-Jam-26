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
}