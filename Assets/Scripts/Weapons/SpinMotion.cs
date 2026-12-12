using UnityEngine;

/// <summary>
/// Turns an object around the vertical axis all the time. Together with HoverMotion (up and down),
/// it makes a pickup float in the air, so the player knows it can be picked up.
/// </summary>
public class SpinMotion : MonoBehaviour
{
    [Tooltip("Degrees per second")]
    [SerializeField] private float speed = 90f;

    private void Update()
    {
        // Space.World: turn around the world's up axis, even if the object is tilted.
        transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.World);
    }
}
