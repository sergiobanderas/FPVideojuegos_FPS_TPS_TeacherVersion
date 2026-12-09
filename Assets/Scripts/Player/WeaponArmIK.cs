using UnityEngine;

/// <summary>
/// Raises the right arm of the character to hold the weapon in front of it, using humanoid IK
/// (Inverse Kinematics): we tell the Animator WHERE the hand must be, and Unity bends the
/// shoulder, elbow and wrist to get there.
///
/// The arm points forward from the body, and up or down with the camera (pitch), so in third
/// person the weapon follows where the player looks.
///
/// Requirements: this script must be on the same object as the Animator, and the Animator
/// Controller layer must have "IK Pass" enabled, or OnAnimatorIK is never called.
/// </summary>
[RequireComponent(typeof(Animator))]
public class WeaponArmIK : MonoBehaviour
{
    [Header("Aim")]
    [Tooltip("Object whose vertical rotation (pitch) tells where the player looks: PlayerCameraRoot")]
    [SerializeField] private Transform aimSource;
    [Tooltip("Max degrees the arm can aim up or down")]
    [SerializeField] private float maxAimPitch = 60f;

    [Header("Arm")]
    [Tooltip("How much the IK controls the arm: 0 = animation only, 1 = IK only")]
    [Range(0f, 1f)]
    [SerializeField] private float weight = 1f;
    [Tooltip("Distance (m) from the shoulder to the hand")]
    [SerializeField] private float armReach = 0.5f;
    [Tooltip("Sideways offset (m) of the hand from the shoulder: positive = to the right, so the camera behind the shoulder can see the weapon")]
    [SerializeField] private float handSideOffset = 0.12f;
    [Tooltip("Extra rotation of the hand (degrees). Z = -90 turns the palm to the side, with the thumb up, to hold a pistol")]
    [SerializeField] private Vector3 handRotationOffset = new Vector3(0f, 0f, -90f);

    private Animator animator;
    private Transform rightShoulder;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        // A humanoid Animator knows the bones by their role, whatever their names are.
        rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
    }

    /// <summary>
    /// Called by the Animator every frame, after the animation is calculated
    /// and before it is applied: the right moment to change the pose with IK.
    /// </summary>
    private void OnAnimatorIK(int layerIndex)
    {
        Quaternion aimRotation = GetAimRotation();

        // The hand goes in front of the shoulder, in the aim direction.
        Vector3 handPosition = rightShoulder.position + aimRotation * new Vector3(handSideOffset, 0f, armReach);
        Quaternion handRotation = aimRotation * Quaternion.Euler(handRotationOffset);

        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, handPosition);
        animator.SetIKRotation(AvatarIKGoal.RightHand, handRotation);
    }

    /// <summary>
    /// Forward direction of the body (yaw), tilted up or down like the camera (pitch).
    /// </summary>
    private Quaternion GetAimRotation()
    {
        float pitch = 0f;
        if (aimSource != null)
        {
            // eulerAngles.x goes from 0 to 360: DeltaAngle turns it into -180..180 (looking up is negative).
            pitch = Mathf.DeltaAngle(0f, aimSource.eulerAngles.x);
            pitch = Mathf.Clamp(pitch, -maxAimPitch, maxAimPitch);
        }

        return Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);
    }
}
