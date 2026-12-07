using UnityEngine;

/// <summary>
/// Makes an object float up and down smoothly, like a hovering robot.
/// Put it on the visual model (a child object), not on the object moved by the NavMeshAgent:
/// the agent controls the root position and this script only moves the model inside it.
/// </summary>
public class HoverMotion : MonoBehaviour
{
    [Tooltip("How many meters the model goes up and down")]
    [SerializeField] private float amplitude = 0.15f;
    [Tooltip("Up and down cycles per second")]
    [SerializeField] private float frequency = 0.5f;

    private Vector3 startLocalPosition;
    private float timeOffset;

    private void Start()
    {
        startLocalPosition = transform.localPosition;
        // A random offset so several robots do not move exactly at the same time.
        timeOffset = Random.Range(0f, 10f);
    }

    private void Update()
    {
        // Mathf.Sin goes from -1 to 1 and back: a smooth wave.
        float offsetY = Mathf.Sin((Time.time + timeOffset) * frequency * 2f * Mathf.PI) * amplitude;
        transform.localPosition = startLocalPosition + Vector3.up * offsetY;
    }
}
