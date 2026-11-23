using UnityEngine;

public class Projectile : MonoBehaviour
{
    int damage;

    public void Launch(Vector2 velocity, int damageAmount)
    {
        damage = damageAmount;
        GetComponent<Rigidbody2D>().linearVelocity = velocity;

        Destroy(gameObject, 5f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Health health = other.GetComponent<Health>();
        if (health != null)
        {
            health.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}