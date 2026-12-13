using UnityEngine;

/// <summary>
/// The enemy throws glowing balls (EnemyProjectile) at the player.
///
/// It attacks when all of this is true:
/// - It is chasing the player (EnemyAI in the Chase state) and the player is closer than attackDistance.
/// - It is facing the player (EnemyAI turns it when it stops).
/// - It can see the player: no wall between them (Physics.Linecast).
/// - attackCooldown seconds have passed since the last ball.
///
/// The ball flies to the point where the player is when it is thrown: if the player moves, it can dodge it.
/// </summary>
[RequireComponent(typeof(EnemyAI))]
public class EnemyAttack : MonoBehaviour
{
    [Header("Projectile")]
    [Tooltip("The ball prefab (with EnemyProjectile)")]
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("Point in front of the robot where the balls are created")]
    [SerializeField] private Transform firePoint;

    [Header("Attack")]
    [Tooltip("The enemy attacks when the player is closer than this distance (m). A bit more than the Chase Stopping Distance of EnemyAI")]
    [SerializeField] private float attackDistance = 8f;
    [Tooltip("Seconds between two balls")]
    [SerializeField] private float attackCooldown = 1f;
    [Tooltip("The enemy only attacks if the player is inside this angle (degrees) in front of it")]
    [SerializeField] private float maxAttackAngle = 20f;
    [Tooltip("Layers that block the view of the enemy (walls). Uncheck 'Player' and 'FirstPersonWeapon'")]
    [SerializeField] private LayerMask sightBlockingLayers = ~0;

    private EnemyAI enemyAI;
    private Transform player;
    private CharacterController playerController;
    private float nextAttackTime;

    private void Awake()
    {
        enemyAI = GetComponent<EnemyAI>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerController = playerObject.GetComponent<CharacterController>();
        }

        // The first ball comes one cooldown after the enemy sees the player, not at once.
        nextAttackTime = Time.time + attackCooldown;
    }

    private void Update()
    {
        if (player == null || enemyAI.CurrentState != EnemyState.Chase)
        {
            return;
        }

        if (Time.time >= nextAttackTime && CanAttack())
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    /// <summary>
    /// The center of the player's body. bounds.center is the center of the CharacterController capsule,
    /// so it is also right when the player crouches.
    /// </summary>
    private Vector3 GetTargetPoint()
    {
        return playerController != null ? playerController.bounds.center : player.position + Vector3.up;
    }

    private bool CanAttack()
    {
        Vector3 target = GetTargetPoint();
        Vector3 toPlayer = target - transform.position;

        if (toPlayer.magnitude > attackDistance)
        {
            return false;
        }

        // Only on the horizontal plane: the robot turns left and right, not up and down.
        Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
        if (Vector3.Angle(transform.forward, flatToPlayer) > maxAttackAngle)
        {
            return false;
        }

        // Linecast: is there a collider between the fire point and the player? Triggers do not block the view.
        return !Physics.Linecast(firePoint.position, target, sightBlockingLayers, QueryTriggerInteraction.Ignore);
    }

    private void Attack()
    {
        // The ball is created looking at the player: EnemyProjectile flies forward.
        Quaternion lookAtPlayer = Quaternion.LookRotation(GetTargetPoint() - firePoint.position);
        Instantiate(projectilePrefab, firePoint.position, lookAtPlayer);
    }

    // Draws the attack distance in the Scene view when the enemy is selected.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }
}
