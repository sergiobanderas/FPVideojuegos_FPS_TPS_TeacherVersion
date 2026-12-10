using System.Collections;
using UnityEngine;

/// <summary>
/// Draws a short-lived glowing line (a "tracer") from the muzzle of the weapon to the hit point,
/// so the player sees exactly where each shot goes. The line gets thinner until it disappears.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class ShotTracer : MonoBehaviour
{
    [Tooltip("Seconds the tracer stays visible")]
    [SerializeField] private float duration = 0.08f;
    [Tooltip("Width (m) of the tracer when it appears")]
    [SerializeField] private float startWidth = 0.02f;

    private LineRenderer line;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();

        // The two points are world positions, not relative to this object.
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.enabled = false;
    }

    /// <summary>
    /// Shows the tracer from start to end. A new shot replaces the previous tracer.
    /// </summary>
    public void Show(Vector3 start, Vector3 end)
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(Fade(start, end));
    }

    private IEnumerator Fade(Vector3 start, Vector3 end)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.enabled = true;

        float time = 0f;
        while (time < duration)
        {
            // From startWidth to 0: the line gets thinner every frame.
            line.widthMultiplier = Mathf.Lerp(startWidth, 0f, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        line.enabled = false;
        fadeCoroutine = null;
    }
}
