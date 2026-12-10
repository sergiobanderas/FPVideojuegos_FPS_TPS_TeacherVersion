using UnityEngine;

/// <summary>
/// Raises the right arm of the character to hold the weapon in front of it, using humanoid IK
/// (Inverse Kinematics): we tell the Animator WHERE the hand must be, and Unity bends the
/// shoulder, elbow and wrist to get there.
///
/// The arm points forward from the body, and up or down with the camera (pitch), so in third
/// person the weapon follows where the player looks. The arm has three poses, blended smoothly:
/// - Relaxed: when the player is not shooting, the arm is bent and the weapon a bit lower.
/// - Aiming: when the player shoots, the arm is stretched. Each shot adds a small recoil.
/// - Raised: next to a wall, the weapon turns up so it does not go through the wall.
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
    [Tooltip("Distance (m) from the shoulder to the hand when aiming (arm stretched)")]
    [SerializeField] private float armReach = 0.5f;
    [Tooltip("Sideways offset (m) of the hand from the shoulder: positive = to the right, so the camera behind the shoulder can see the weapon")]
    [SerializeField] private float handSideOffset = 0.12f;
    [Tooltip("Extra rotation of the hand (degrees). Z = -90 turns the palm to the side, with the thumb up, to hold a pistol")]
    [SerializeField] private Vector3 handRotationOffset = new Vector3(0f, 0f, -90f);

    [Header("Relaxed Pose")]
    [Tooltip("Distance (m) from the shoulder to the hand when the player is not shooting (arm bent)")]
    [SerializeField] private float relaxedArmReach = 0.3f;
    [Tooltip("Height (m) of the hand in the relaxed pose: negative = lower than the shoulder line")]
    [SerializeField] private float relaxedHandHeight = -0.12f;
    [Tooltip("Degrees the weapon points down in the relaxed pose")]
    [SerializeField] private float relaxedPitch = 25f;
    [Tooltip("Seconds the arm stays stretched after the last shot")]
    [SerializeField] private float aimHoldTime = 1f;
    [Tooltip("How fast (per second) the arm stretches and bends: 1 / speed = seconds")]
    [SerializeField] private float aimSpeed = 8f;

    [Header("Recoil")]
    [Tooltip("Distance (m) the hand moves back with each shot")]
    [SerializeField] private float recoilDistance = 0.08f;
    [Tooltip("Degrees the weapon turns up with each shot (negative = up)")]
    [SerializeField] private float recoilPitch = -15f;
    [Tooltip("How fast (per second) the arm comes back after the recoil: 1 / speed = seconds")]
    [SerializeField] private float recoilRecoverSpeed = 5f;

    [Header("Walls")]
    [Tooltip("Layers that block the weapon. Uncheck 'Player', so our own body does not block it")]
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [Tooltip("Length (m) of the weapon in front of the hand")]
    [SerializeField] private float weaponLength = 0.35f;
    [Tooltip("Distance (m) from the shoulder to the hand when the weapon is raised next to a wall")]
    [SerializeField] private float raisedArmReach = 0.25f;
    [Tooltip("Degrees the weapon turns up when it is raised next to a wall")]
    [SerializeField] private float raisedPitch = -70f;
    [Tooltip("How fast (per second) the weapon goes up and down: 1 / speed = seconds")]
    [SerializeField] private float raiseSpeed = 6f;

    private Animator animator;
    private Transform rightShoulder;

    // Each value goes from 0 to 1 and tells how much of each pose we use.
    private float aimAmount;     // 0 = relaxed, 1 = aiming (arm stretched)
    private float recoilAmount;  // 1 just after a shot, then back to 0
    private float raisedAmount;  // 0 = weapon pointing forward, 1 = weapon raised (a wall is in front)

    private float lastShotTime = Mathf.NegativeInfinity;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        // A humanoid Animator knows the bones by their role, whatever their names are.
        rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
    }

    /// <summary>
    /// Called by Weapon on every shot: the arm stretches (if it was relaxed) and kicks back.
    /// </summary>
    public void OnShoot()
    {
        lastShotTime = Time.time;
        recoilAmount = 1f;
    }

    /// <summary>
    /// Called by the Animator every frame, after the animation is calculated
    /// and before it is applied: the right moment to change the pose with IK.
    /// </summary>
    private void OnAnimatorIK(int layerIndex)
    {
        Quaternion aimRotation = GetAimRotation();
        UpdateAimAndRecoil();
        UpdateRaisedAmount(aimRotation);

        // 1. From relaxed to aiming. Lerp (numbers) blends two values: aimAmount 0 gives the first one, 1 gives the second one.
        float reach = Mathf.Lerp(relaxedArmReach, armReach, aimAmount);
        float height = Mathf.Lerp(relaxedHandHeight, 0f, aimAmount);
        float pitch = Mathf.Lerp(relaxedPitch, 0f, aimAmount);

        // 2. Recoil: the hand goes back and the weapon turns up. recoilAmount goes back to 0, and the arm with it.
        reach -= recoilDistance * recoilAmount;
        pitch += recoilPitch * recoilAmount;
        Quaternion poseRotation = aimRotation * Quaternion.Euler(pitch, 0f, 0f);

        // 3. Next to a wall the weapon turns up and the hand gets closer to the shoulder, so the weapon does not go through the wall.
        // Slerp does the same as Lerp, with rotations.
        poseRotation = Quaternion.Slerp(poseRotation, aimRotation * Quaternion.Euler(raisedPitch, 0f, 0f), raisedAmount);
        reach = Mathf.Lerp(reach, raisedArmReach, raisedAmount);
        height = Mathf.Lerp(height, 0f, raisedAmount);

        // The hand goes in front of the shoulder, in the direction of the pose.
        Vector3 handPosition = rightShoulder.position + poseRotation * new Vector3(handSideOffset, height, reach);
        Quaternion handRotation = poseRotation * Quaternion.Euler(handRotationOffset);

        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, handPosition);
        animator.SetIKRotation(AvatarIKGoal.RightHand, handRotation);
    }

    /// <summary>
    /// The arm is stretched while we shot less than aimHoldTime seconds ago: if we keep shooting, it stays stretched.
    /// MoveTowards changes a value a little every frame, so the arm moves smoothly between poses.
    /// </summary>
    private void UpdateAimAndRecoil()
    {
        bool isAiming = Time.time - lastShotTime < aimHoldTime;
        aimAmount = Mathf.MoveTowards(aimAmount, isAiming ? 1f : 0f, aimSpeed * Time.deltaTime);

        recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, recoilRecoverSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Checks if the weapon would go through a wall: a sphere cast from the shoulder, in the aim direction,
    /// as long as the arm plus the weapon. Then raisedAmount moves towards 1 (wall) or 0 (no wall).
    /// </summary>
    private void UpdateRaisedAmount(Quaternion aimRotation)
    {
        Vector3 direction = aimRotation * Vector3.forward;
        float distance = armReach + weaponLength;
        bool isBlocked = Physics.SphereCast(rightShoulder.position, 0.05f, direction, out _, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

        // MoveTowards changes the value a little every frame, so the weapon goes up and down smoothly.
        float target = isBlocked ? 1f : 0f;
        raisedAmount = Mathf.MoveTowards(raisedAmount, target, raiseSpeed * Time.deltaTime);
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
