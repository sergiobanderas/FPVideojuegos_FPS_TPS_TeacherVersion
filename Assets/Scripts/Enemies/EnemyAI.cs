using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// The states of our enemy's brain.
/// </summary>
public enum EnemyState
{
    Patrol,
    Chase
}

/// <summary>
/// Simple enemy AI with two states, moved by a NavMeshAgent:
/// - Patrol: walks to random points of the NavMesh around its start position.
/// - Chase: runs after the player when the player gets closer than chaseDistance.
///   It stops chasing when the player gets farther than loseDistance.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The player to chase. If empty, the object tagged 'Player' is used")]
    [SerializeField] private Transform player;

    [Header("Patrol")]
    [Tooltip("Max distance (m) from the start position to pick patrol points")]
    [SerializeField] private float patrolRadius = 20f;
    [Tooltip("Seconds the enemy waits when it reaches a patrol point")]
    [SerializeField] private float patrolWaitTime = 2f;
    [Tooltip("Movement speed (m/s) while patrolling")]
    [SerializeField] private float patrolSpeed = 2f;

    [Header("Chase")]
    [Tooltip("The enemy starts chasing when the player is closer than this distance (m)")]
    [SerializeField] private float chaseDistance = 10f;
    [Tooltip("The enemy stops chasing when the player is farther than this distance (m). Must be bigger than Chase Distance")]
    [SerializeField] private float loseDistance = 15f;
    [Tooltip("Movement speed (m/s) while chasing")]
    [SerializeField] private float chaseSpeed = 4.5f;
    [Tooltip("The enemy stops at this distance (m) from the player, so it does not get stuck to the player's body and weapon")]
    [SerializeField] private float chaseStoppingDistance = 2.5f;
    [Tooltip("How fast the enemy turns to face the player when it is stopped (degrees/s)")]
    [SerializeField] private float turnSpeed = 360f;

    private NavMeshAgent agent;
    private EnemyState currentState;
    private Vector3 startPosition;
    private float waitTimer;

    /// <summary>
    /// The state the enemy is in right now.
    /// </summary>
    public EnemyState CurrentState => currentState;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        startPosition = transform.position;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        EnterState(EnemyState.Patrol);
    }

    private void Update()
    {
        // 1. Decide the state (transitions).
        float distanceToPlayer = player != null ? Vector3.Distance(transform.position, player.position) : Mathf.Infinity;

        if (currentState == EnemyState.Patrol && distanceToPlayer < chaseDistance)
        {
            EnterState(EnemyState.Chase);
        }
        else if (currentState == EnemyState.Chase && distanceToPlayer > loseDistance)
        {
            EnterState(EnemyState.Patrol);
        }

        // 2. Act according to the state.
        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;
            case EnemyState.Chase:
                UpdateChase();
                break;
        }
    }

    /// <summary>
    /// Changes the state and applies the settings of the new state.
    /// </summary>
    private void EnterState(EnemyState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case EnemyState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0f;
                GoToRandomPatrolPoint();
                break;
            case EnemyState.Chase:
                agent.speed = chaseSpeed;
                agent.stoppingDistance = chaseStoppingDistance;
                break;
        }
    }

    private void UpdatePatrol()
    {
        // pathPending: the agent is still calculating the path, so remainingDistance is not valid yet.
        bool hasArrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
        if (!hasArrived)
        {
            return;
        }

        // Wait a little at the patrol point, then go to the next one.
        waitTimer += Time.deltaTime;
        if (waitTimer >= patrolWaitTime)
        {
            GoToRandomPatrolPoint();
        }
    }

    private void UpdateChase()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // We stop the agent ourselves. The NavMeshAgent only starts to brake when it reaches its stopping distance,
        // and at chase speed it needs almost 1 m to brake: it would end up stuck to the player.
        if (distanceToPlayer <= chaseStoppingDistance)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            // A stopped agent does not rotate by itself: face the player.
            FacePlayer();
            return;
        }

        // The player moves, so we update the destination every frame.
        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    private void GoToRandomPatrolPoint()
    {
        waitTimer = 0f;

        // Pick a random point inside a circle around the start position...
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        Vector3 randomPoint = startPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

        // ...and find the closest point of the NavMesh to it (the random point may be inside a wall).
        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    private void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    // Draws the distances in the Scene view when the enemy is selected.
    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? startPosition : transform.position;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, patrolRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, loseDistance);
    }
}
