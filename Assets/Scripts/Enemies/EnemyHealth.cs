using UnityEngine;

/// <summary>
/// Health of an enemy. Other scripts (like Weapon) call TakeDamage,
/// and the enemy is destroyed when its health reaches zero.
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Tooltip("Health of the enemy when the game starts")]
    [SerializeField] private int startingHealth = 3;

    private int currentHealth;

    private void Awake()
    {
        currentHealth = startingHealth;
    }

    /// <summary>
    /// Public, so other scripts can damage the enemy. The health itself stays private:
    /// nobody can change it without going through this method.
    /// </summary>
    public void TakeDamage(int amount)
    {
        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}
