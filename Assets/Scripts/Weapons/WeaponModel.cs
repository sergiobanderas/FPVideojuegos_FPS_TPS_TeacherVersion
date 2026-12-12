using UnityEngine;

/// <summary>
/// The visual model of a weapon held by the player. It is the root of each weapon prefab:
///
/// Weapon prefab (WeaponModel)
///  └ Kickback (Animator: the kickback animation of Step 6)
///     ├ Model (the FBX)
///     ├ Muzzle (end of the barrel) └ MuzzleFlash
///     ├ RightHandGrip (where the right hand holds the weapon, for the third person IK)
///     └ LeftHandGrip (only two-handed weapons: where the left hand holds it)
///
/// The same prefab is used twice: in front of the first person camera and in the third person character.
/// </summary>
public class WeaponModel : MonoBehaviour
{
    // Name of the state in the Weapon Animator Controller (Step 6).
    private const string ShootStateName = "Shoot";

    [Tooltip("End of the barrel: the bullet and the tracer start here")]
    [SerializeField] private Transform muzzle;
    [Tooltip("Particle system played on every shot")]
    [SerializeField] private ParticleSystem muzzleFlash;
    [Tooltip("Animator of the Kickback object, with the Weapon controller")]
    [SerializeField] private Animator kickbackAnimator;
    [Tooltip("Target of the right hand IK (third person)")]
    [SerializeField] private Transform rightHandGrip;
    [Tooltip("Target of the left hand IK (third person). Empty for one-handed weapons")]
    [SerializeField] private Transform leftHandGrip;

    public Transform Muzzle => muzzle;
    public ParticleSystem MuzzleFlash => muzzleFlash;
    public Transform RightHandGrip => rightHandGrip;
    public Transform LeftHandGrip => leftHandGrip;

    /// <summary>
    /// The muzzle flash and the kickback animation of one shot.
    /// </summary>
    public void PlayShootEffects()
    {
        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

        if (kickbackAnimator != null)
        {
            // Play(state, layer, normalizedTime): time 0 restarts the kickback on every shot.
            kickbackAnimator.Play(ShootStateName, 0, 0f);
        }
    }
}
