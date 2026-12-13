using UnityEngine;

/// <summary>
/// Holds the weapon in third person with humanoid IK (Inverse Kinematics).
///
/// 1. This script places the weapon: it moves the weapon mount (a child of the player) in front of
///    the right shoulder, using the poses of the equipped WeaponSO.
/// 2. The hands follow the weapon: we tell the Animator WHERE each hand must be (the grips of the
///    weapon), and Unity bends the shoulder, elbow and wrist to get there. One-handed weapons only
///    have a right hand grip; rifles have a left hand grip too.
///
/// The weapon blends between three poses:
/// - Guard: when the player is not shooting (pistol low, rifle across the body).
/// - Aim: when the player shoots, the weapon points where the player looks. Each shot adds a small recoil.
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
    [Tooltip("Max degrees the weapon can aim up or down")]
    [SerializeField] private float maxAimPitch = 60f;
    [Tooltip("Seconds the weapon stays in the aim pose after the last shot")]
    [SerializeField] private float aimHoldTime = 1f;
    [Tooltip("How fast (per second) the weapon goes from guard to aim and back: 1 / speed = seconds")]
    [SerializeField] private float aimSpeed = 8f;
    [Tooltip("When aiming, the barrel points at the target under the crosshair, at least this far (m), so a very close target does not turn the weapon too much")]
    [SerializeField] private float minAimDistance = 4f;
    [Tooltip("Distance (m) used when the crosshair is on the sky")]
    [SerializeField] private float maxAimDistance = 100f;

    [Header("Weapon")]
    [Tooltip("Third person weapon mount: an empty child of the player. This script moves it, and the weapon model is inside it")]
    [SerializeField] private Transform weaponMount;
    [Tooltip("How much the IK controls the arms: 0 = animation only, 1 = IK only")]
    [Range(0f, 1f)]
    [SerializeField] private float weight = 1f;

    [Header("Recoil")]
    [Tooltip("Distance (m) the weapon moves back with each shot")]
    [SerializeField] private float recoilDistance = 0.08f;
    [Tooltip("Degrees the weapon turns up with each shot (negative = up)")]
    [SerializeField] private float recoilPitch = -15f;
    [Tooltip("Length (m) of the weapon that uses the full Recoil Pitch (the pistol). Longer weapons turn up less, so their muzzle rises about the same distance")]
    [SerializeField] private float recoilReferenceLength = 0.27f;
    [Tooltip("How fast (per second) the weapon comes back after the recoil: 1 / speed = seconds")]
    [SerializeField] private float recoilRecoverSpeed = 5f;

    [Header("Two-Handed Weapons")]
    [Tooltip("Where the right elbow points when aiming a rifle, relative to the right shoulder: up and out, so the arm leaves room for the stock")]
    [SerializeField] private Vector3 rightElbowHint = new Vector3(0.4f, -0.25f, -0.1f);
    [Tooltip("Where the left elbow points when holding a rifle, relative to the left shoulder: down, under the weapon")]
    [SerializeField] private Vector3 leftElbowHint = new Vector3(0f, -0.45f, 0.2f);

    [Header("Walls")]
    [Tooltip("Layers that block the weapon. Uncheck 'Player', so our own body does not block it")]
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [Tooltip("Pose of the weapon next to a wall, relative to the right shoulder and where the player aims")]
    [SerializeField] private WeaponHoldPose raisedPose = new WeaponHoldPose(new Vector3(0.126f, -0.059f, 0.25f), new Vector3(-70f, 0f, 0f));
    [Tooltip("How fast (per second) the weapon goes up and down: 1 / speed = seconds")]
    [SerializeField] private float raiseSpeed = 6f;

    private Animator animator;
    private Transform rightShoulder;
    private Transform leftShoulder;

    private WeaponSO weapon;
    private WeaponModel model;
    // Distance from the weapon pivot to the muzzle: how long the weapon is in front of the hand.
    private float weaponLength;

    // Each value goes from 0 to 1 and tells how much of each pose we use.
    private float aimAmount;     // 0 = guard, 1 = aim
    private float recoilAmount;  // 1 just after a shot, then back to 0
    private float raisedAmount;  // 0 = weapon pointing forward, 1 = weapon raised (a wall is in front)

    private float lastShotTime = Mathf.NegativeInfinity;
    // True while the player zooms (WeaponZoom): the weapon stays in the aim pose without shooting.
    private bool isHoldingAim;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        // A humanoid Animator knows the bones by their role, whatever their names are.
        rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
    }

    /// <summary>
    /// Called by WeaponInventory when the player changes the weapon.
    /// </summary>
    public void SetWeapon(WeaponSO newWeapon, WeaponModel newModel)
    {
        weapon = newWeapon;
        model = newModel;
        weaponLength = newModel.Muzzle.localPosition.magnitude;
    }

    /// <summary>
    /// Called by WeaponZoom: while zooming, the weapon stays in the aim pose, like aiming down sights in Fortnite.
    /// </summary>
    public void SetAiming(bool aiming)
    {
        isHoldingAim = aiming;
    }

    /// <summary>
    /// Called by Weapon on every shot: the weapon goes to the aim pose (if it was in guard) and kicks back.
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
        if (weapon == null || model == null)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            return;
        }

        Quaternion aimRotation = GetAimRotation();
        UpdateAimAndRecoil();
        UpdateRaisedAmount(aimRotation);

        PlaceWeapon(aimRotation);

        // The hands go to the grips of the weapon. The grips are children of the weapon,
        // so they have already moved with it (and with its kickback animation).
        SetHandIK(AvatarIKGoal.RightHand, model.RightHandGrip);
        SetHandIK(AvatarIKGoal.LeftHand, model.LeftHandGrip);
        SetElbowHints(aimRotation);
    }

    /// <summary>
    /// Moves the weapon mount: guard and aim poses blended, plus the recoil, plus the raised pose next to walls.
    /// </summary>
    private void PlaceWeapon(Quaternion aimRotation)
    {
        Vector3 shoulder = rightShoulder.position;

        // The guard pose follows the body (only its horizontal rotation), the aim pose follows where the player looks.
        Quaternion bodyRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Vector3 guardPosition = shoulder + bodyRotation * weapon.GuardPose.position;
        Quaternion guardRotation = bodyRotation * Quaternion.Euler(weapon.GuardPose.rotation);
        Vector3 aimPosition = shoulder + aimRotation * weapon.AimPose.position;
        // When aiming, the barrel points at the target under the crosshair: the bullet goes from the muzzle to that
        // point (Weapon, two-phase shot), so it comes straight out of the barrel instead of going out to one side.
        // The camera is over the shoulder, so "straight forward" and "to the crosshair" are not the same direction.
        Quaternion barrelRotation = Quaternion.LookRotation(GetCrosshairTarget() - aimPosition, aimRotation * Vector3.up);
        Quaternion aimPoseRotation = barrelRotation * Quaternion.Euler(weapon.AimPose.rotation);

        // 1. From guard to aim. Lerp blends two positions and Slerp two rotations: aimAmount 0 = guard, 1 = aim.
        Vector3 position = Vector3.Lerp(guardPosition, aimPosition, aimAmount);
        Quaternion rotation = Quaternion.Slerp(guardRotation, aimPoseRotation, aimAmount);

        // 2. Recoil: the weapon goes back along its barrel and turns up. recoilAmount goes back to 0, and the weapon with it.
        position -= rotation * Vector3.forward * (recoilDistance * recoilAmount);
        float pitch = recoilPitch * Mathf.Min(1f, recoilReferenceLength / weaponLength);
        rotation *= Quaternion.Euler(pitch * recoilAmount, 0f, 0f);

        // 3. Next to a wall the weapon turns up, close to the shoulder, so it does not go through the wall.
        Quaternion raisedRotation = aimRotation * Quaternion.Euler(raisedPose.rotation);
        Vector3 raisedPosition = shoulder + raisedRotation * raisedPose.position;
        position = Vector3.Lerp(position, raisedPosition, raisedAmount);
        rotation = Quaternion.Slerp(rotation, raisedRotation, raisedAmount);

        weaponMount.SetPositionAndRotation(position, rotation);
    }

    private void SetHandIK(AvatarIKGoal hand, Transform grip)
    {
        // No grip (the left hand of a pistol): weight 0, the hand keeps the animation.
        float handWeight = grip != null ? weight : 0f;
        animator.SetIKPositionWeight(hand, handWeight);
        animator.SetIKRotationWeight(hand, handWeight);

        if (grip != null)
        {
            animator.SetIKPosition(hand, grip.position);
            animator.SetIKRotation(hand, grip.rotation);
        }
    }

    /// <summary>
    /// The weapon aims while we shot less than aimHoldTime seconds ago: if we keep shooting, it keeps aiming.
    /// MoveTowards changes a value a little every frame, so the weapon moves smoothly between poses.
    /// </summary>
    private void UpdateAimAndRecoil()
    {
        bool isAiming = isHoldingAim || Time.time - lastShotTime < aimHoldTime;
        aimAmount = Mathf.MoveTowards(aimAmount, isAiming ? 1f : 0f, aimSpeed * Time.deltaTime);

        recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, recoilRecoverSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Checks if the weapon would go through a wall: a sphere cast from the shoulder, in the aim direction,
    /// as long as the aim pose plus the weapon. Then raisedAmount moves towards 1 (wall) or 0 (no wall).
    /// </summary>
    private void UpdateRaisedAmount(Quaternion aimRotation)
    {
        Vector3 direction = aimRotation * Vector3.forward;
        float distance = weapon.AimPose.position.z + weaponLength;
        bool isBlocked = Physics.SphereCast(rightShoulder.position, 0.05f, direction, out _, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

        // MoveTowards changes the value a little every frame, so the weapon goes up and down smoothly.
        float target = isBlocked ? 1f : 0f;
        raisedAmount = Mathf.MoveTowards(raisedAmount, target, raiseSpeed * Time.deltaTime);
    }

    /// <summary>
    /// An IK hint tells Unity which way to bend a joint. A hand can reach its target with the elbow
    /// up, down or to the side: the hint chooses. With a rifle (a weapon with a left hand grip):
    /// - Aiming, the right elbow goes up and out, like a real shooter, so the stock fits between the arm and the chest.
    /// - The left elbow always stays down, under the weapon.
    /// With a pistol the weights are 0 and the elbows bend as the animation says.
    /// </summary>
    private void SetElbowHints(Quaternion aimRotation)
    {
        bool isTwoHanded = model.LeftHandGrip != null;
        float rightWeight = isTwoHanded ? weight * aimAmount * (1f - raisedAmount) : 0f;
        float leftWeight = isTwoHanded ? weight : 0f;

        animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, rightWeight);
        animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightShoulder.position + aimRotation * rightElbowHint);
        animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, leftWeight);
        animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftShoulder.position + aimRotation * leftElbowHint);
    }

    /// <summary>
    /// The point under the crosshair (centre of the screen), like phase 1 of the shot in Weapon:
    /// a ray from the camera forward. It is never closer than minAimDistance.
    /// </summary>
    private Vector3 GetCrosshairTarget()
    {
        Transform cameraTransform = Camera.main.transform;
        float distance = maxAimDistance;
        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, maxAimDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            distance = Mathf.Max(hit.distance, minAimDistance);
        }

        return cameraTransform.position + cameraTransform.forward * distance;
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
