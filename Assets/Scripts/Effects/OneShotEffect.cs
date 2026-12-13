using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// An effect that plays once and then removes itself: the impact sparks, the explosions...
///
/// - The particle systems of the prefab have Play On Awake: they start when the effect is created (Instantiate).
/// - After lifeTime seconds the whole effect is destroyed, so the scene does not fill up with finished effects.
///   lifeTime must be longer than the longest particle of the effect.
/// - Optional: a CinemachineImpulseSource on the effect shakes the camera when it starts (a big explosion).
///
/// The scripts that create effects (Weapon, EnemyHealth, EnemyProjectile) only call Instantiate:
/// they do not need to know how long the effect lasts.
/// </summary>
public class OneShotEffect : MonoBehaviour
{
    [Tooltip("Seconds until the effect is destroyed. Longer than its longest particle")]
    [SerializeField] private float lifeTime = 2f;
    [Tooltip("Optional: shakes the camera when the effect starts")]
    [SerializeField] private CinemachineImpulseSource impulseSource;

    private void Start()
    {
        if (impulseSource != null)
        {
            // The impulse starts at the position of the effect: with a Dissipating impulse, far explosions shake less.
            impulseSource.GenerateImpulse();
        }

        Destroy(gameObject, lifeTime);
    }
}
