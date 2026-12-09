using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Moves a NavMeshAgent across NavMeshLinks with a smooth arc, instead of the default
/// straight line at constant speed (which looks too abrupt).
/// The agent still decides WHERE to go (EnemyAI); this script only decides HOW it crosses a link.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class AgentLinkMover : MonoBehaviour
{
    [Tooltip("Seconds the agent takes to cross a link")]
    [SerializeField] private float linkDuration = 0.8f;
    [Tooltip("Extra height (m) of the arc in the middle of the link")]
    [SerializeField] private float arcHeight = 0.5f;
    [Tooltip("How fast the agent turns to face the end of the link (degrees/s)")]
    [SerializeField] private float turnSpeed = 360f;

    private NavMeshAgent agent;
    private bool isCrossingLink;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        // We move the agent across links ourselves.
        // When it reaches a link, it stops there and waits until we call CompleteOffMeshLink().
        agent.autoTraverseOffMeshLink = false;
    }

    private void Update()
    {
        if (agent.isOnOffMeshLink && !isCrossingLink)
        {
            StartCoroutine(CrossLink());
        }
    }

    /// <summary>
    /// A coroutine runs a little every frame: each "yield return null" waits until the next frame.
    /// </summary>
    private IEnumerator CrossLink()
    {
        isCrossingLink = true;

        // The two ends of the link the agent is on. baseOffset: the agent may be above its NavMesh point.
        OffMeshLinkData linkData = agent.currentOffMeshLinkData;
        Vector3 startPosition = transform.position;
        Vector3 endPosition = linkData.endPos + Vector3.up * agent.baseOffset;

        float time = 0f;
        while (time < linkDuration)
        {
            float t = time / linkDuration;

            // SmoothStep: starts slowly, goes faster in the middle and slows down at the end.
            float easedT = Mathf.SmoothStep(0f, 1f, t);
            Vector3 position = Vector3.Lerp(startPosition, endPosition, easedT);

            // Sin(t * PI) is 0 at the start, 1 in the middle and 0 at the end: a small arc.
            position.y += arcHeight * Mathf.Sin(t * Mathf.PI);
            transform.position = position;

            FaceDirection(endPosition - startPosition);

            time += Time.deltaTime;
            yield return null;
        }

        transform.position = endPosition;

        // Tell the agent that the link is done, so it continues along its path.
        agent.CompleteOffMeshLink();
        isCrossingLink = false;
    }

    private void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }
}
