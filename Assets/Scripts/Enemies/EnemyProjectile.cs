using UnityEngine;

/// <summary>
/// The glowing ball the enemy throws at the player.
///
/// - It flies in a straight line at a constant speed, so the player can see it coming and dodge it.
/// - The Rigidbody moves it (velocity, no gravity) and its collider is a trigger: it does not push anything,
///   it only tells us what it touches in OnTriggerEnter.
/// - If it touches the player, the player loses lives. It is destroyed when it touches anything solid,
///   or after lifeTime seconds if it touches nothing.
/// - The player can shoot it: the ball has an EnemyHealth with 1 health, and a Hitbox child collider
///   (not a trigger) that the shots of the player can hit.
/// - When it touches something it leaves a small burst (hitEffect). When it is shot, its EnemyHealth leaves the same burst.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EnemyProjectile : MonoBehaviour
{
    [Tooltip("Speed of the ball (m/s). Slow enough to dodge it")]
    [SerializeField] private float speed = 5f;
    [Tooltip("Lives the player loses when the ball touches it")]
    [SerializeField] private int damage = 1;
    [Tooltip("Seconds until the ball is destroyed if it touches nothing")]
    [SerializeField] private float lifeTime = 5f;
    [Tooltip("Optional: effect created where the ball touches something (a small burst)")]
    [SerializeField] private GameObject hitEffect;

    private void Start()
    {
        // The enemy creates the ball looking at the player: forward is the direction to fly.
        GetComponent<Rigidbody>().linearVelocity = transform.forward * speed;

        // Destroy with a delay: the ball disappears by itself if it flies away.
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Other triggers (like the weapon pickups) and the enemies (also the one that threw the ball, and the other balls,
        // which have EnemyHealth too) do not stop it.
        if (other.isTrigger || other.GetComponentInParent<EnemyHealth>() != null)
        {
            return;
        }

        // The collider of the player is its CharacterController, on the same object as PlayerHealth.
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
        }

        // The player, a wall, the floor...: the ball bursts and disappears.
        if (hitEffect != null)
        {
            Instantiate(hitEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
