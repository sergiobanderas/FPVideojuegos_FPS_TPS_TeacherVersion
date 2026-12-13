using UnityEngine;

/// <summary>
/// Health of an enemy. Other scripts (like Weapon) call TakeDamage,
/// and the enemy is destroyed when its health reaches zero.
/// When it is destroyed, it can leave an effect in its place (an explosion).
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Tooltip("Health of the enemy when the game starts")]
    [SerializeField] private int startingHealth = 3;
    [Tooltip("Optional: effect created where the enemy is destroyed (an explosion)")]
    [SerializeField] private GameObject deathEffect;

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
        // Already destroyed in this frame (two shots in the same frame): do nothing.
        if (currentHealth <= 0)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (deathEffect != null)
        {
            Instantiate(deathEffect, GetCenter(), Quaternion.identity);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// The center of the enemy's collider: the middle of its body (transform.position is at its feet).
    /// </summary>
    private Vector3 GetCenter()
    {
        Collider enemyCollider = GetComponent<Collider>();
        return enemyCollider != null ? enemyCollider.bounds.center : transform.position;
    }
}
