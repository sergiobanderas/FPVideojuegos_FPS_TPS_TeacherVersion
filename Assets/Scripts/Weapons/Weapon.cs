using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shoots with a raycast: when the player presses the shoot button, we find the point under the
/// crosshair (centre of the screen) and send an invisible ray from the weapon to that point.
/// If the ray hits an enemy, the enemy takes damage.
///
/// It works the same in first and third person: the crosshair decides where we aim,
/// and the visible weapon model only decides where the bullet starts.
/// </summary>
public class Weapon : MonoBehaviour
{
    // Name of the state in the Weapon Animator Controller. A const avoids typing the same string in many places.
    private const string ShootStateName = "Shoot";

    [Header("Shot")]
    [Tooltip("Damage done to an enemy with each shot")]
    [SerializeField] private int damageAmount = 1;
    [Tooltip("Max distance (m) a shot can reach")]
    [SerializeField] private float range = 100f;
    [Tooltip("Layers the shots can hit. Uncheck 'Player', so we never hit our own body in third person")]
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Visual")]
    [Tooltip("Draws a glowing line from the muzzle to the hit point")]
    [SerializeField] private ShotTracer shotTracer;
    [Tooltip("Muzzle (end of the barrel) of the first person weapon model")]
    [SerializeField] private Transform firstPersonMuzzle;
    [Tooltip("Muzzle (end of the barrel) of the third person weapon model")]
    [SerializeField] private Transform thirdPersonMuzzle;
    [Tooltip("Particle system played at the muzzle of the first person weapon when we shoot")]
    [SerializeField] private ParticleSystem firstPersonMuzzleFlash;
    [Tooltip("Particle system played at the muzzle of the third person weapon when we shoot")]
    [SerializeField] private ParticleSystem thirdPersonMuzzleFlash;
    [Tooltip("Animator (with the Weapon controller) on the Kickback object of the first person weapon")]
    [SerializeField] private Animator firstPersonWeaponAnimator;
    [Tooltip("Animator (with the Weapon controller) on the Kickback object of the third person weapon")]
    [SerializeField] private Animator thirdPersonWeaponAnimator;
    [Tooltip("Arm IK of the character: in third person the arm stretches and kicks back when we shoot")]
    [SerializeField] private WeaponArmIK armIK;

    [Header("Input")]
    [Tooltip("Action that fires the weapon. You can add more bindings, like <Gamepad>/rightTrigger")]
    [SerializeField] private InputAction shootAction = new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");

    private void OnEnable()
    {
        // Actions created in code (not in an .inputactions asset) must be enabled by hand.
        shootAction.Enable();
    }

    private void OnDisable()
    {
        shootAction.Disable();
    }

    private void Update()
    {
        // WasPressedThisFrame is true only in the frame the button goes down: one click, one shot.
        if (!shootAction.WasPressedThisFrame())
        {
            return;
        }

        Shoot();
    }

    /// <summary>
    /// Shoots in two phases, like most third person shooters (Fortnite, for example):
    /// 1. Aim: a ray from the camera through the crosshair tells us WHAT the player is aiming at.
    /// 2. Bullet: a ray from the muzzle of the weapon to that point is the real shot.
    ///    If something is between the weapon and the target (a corner, a box), the bullet hits it.
    /// In first person the camera and the weapon are almost in the same place, so both rays go the same way.
    /// </summary>
    private void Shoot()
    {
        Transform muzzle = GetActiveMuzzle();

        // The muzzle flash and the kickback play on every shot, even when we shoot at the sky and hit nothing.
        PlayMuzzleFlash();
        PlayKickback();

        // The arm IK only changes what we see in third person (in first person the body is hidden).
        if (armIK != null)
        {
            armIK.OnShoot();
        }

        // Without a muzzle (not set in the Inspector) we shoot from the camera, as before.
        Vector3 origin = muzzle != null ? muzzle.position : Camera.main.transform.position;
        Vector3 targetPoint = GetAimPoint(origin);
        Vector3 toTarget = targetPoint - origin;

        // The bullet ray goes a little further than the target point, so it reaches the surface we aimed at.
        float distance = toTarget.magnitude + 0.1f;
        Vector3 direction = toTarget.normalized;

        // RaycastHit is filled by Physics.Raycast with the information of what we hit.
        RaycastHit hit;

        // "out hit": the method writes its result in our variable. Physics.Raycast returns true only if it hits a collider,
        // so when we shoot at the sky we only draw the tracer (and we never read an empty hit).
        if (!Physics.Raycast(origin, direction, out hit, distance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            ShowTracer(origin, targetPoint);
            return;
        }

        ShowTracer(origin, hit.point);
        Debug.Log("Hit: " + hit.collider.name);

        // If what we hit has an EnemyHealth component, it takes damage.
        if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
        {
            enemyHealth.TakeDamage(damageAmount);
        }
    }

    /// <summary>
    /// Phase 1: the point under the crosshair. Camera.main is the camera tagged "MainCamera",
    /// and its forward direction points to the centre of the screen.
    /// </summary>
    private Vector3 GetAimPoint(Vector3 weaponPosition)
    {
        Transform cameraTransform = Camera.main.transform;

        // In third person the camera is behind the player. We start the aim ray at the depth of the weapon,
        // so an enemy between the camera and the weapon is not chosen as the target (the bullet would go backwards).
        // Vector3.Dot gives how far the weapon is from the camera along the camera's forward direction.
        float weaponDepth = Mathf.Max(0f, Vector3.Dot(weaponPosition - cameraTransform.position, cameraTransform.forward));
        Vector3 aimStart = cameraTransform.position + cameraTransform.forward * weaponDepth;

        if (Physics.Raycast(aimStart, cameraTransform.forward, out RaycastHit aimHit, range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            return aimHit.point;
        }

        // Aiming at the sky: a point far away, at the max range of the weapon.
        return aimStart + cameraTransform.forward * range;
    }

    /// <summary>
    /// The muzzle of the visible weapon model.
    /// </summary>
    private Transform GetActiveMuzzle()
    {
        return IsFirstPersonWeaponVisible() ? firstPersonMuzzle : thirdPersonMuzzle;
    }

    /// <summary>
    /// Plays the muzzle flash of the visible weapon model.
    /// Play() also starts the particle systems that are children of this one.
    /// </summary>
    private void PlayMuzzleFlash()
    {
        ParticleSystem muzzleFlash = IsFirstPersonWeaponVisible() ? firstPersonMuzzleFlash : thirdPersonMuzzleFlash;

        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }
    }

    /// <summary>
    /// Plays the kickback animation of the visible weapon model.
    /// </summary>
    private void PlayKickback()
    {
        Animator weaponAnimator = IsFirstPersonWeaponVisible() ? firstPersonWeaponAnimator : thirdPersonWeaponAnimator;
        if (weaponAnimator == null)
        {
            return;
        }

        // Play(state, layer, normalizedTime): layer 0 is the Base Layer, and time 0 is the start of the clip.
        // Passing time 0 restarts the animation on every shot, even if the previous kickback has not finished.
        weaponAnimator.Play(ShootStateName, 0, 0f);
    }

    /// <summary>
    /// The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
    /// </summary>
    private bool IsFirstPersonWeaponVisible()
    {
        return firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy;
    }

    /// <summary>
    /// Draws the tracer along the bullet: from the muzzle to the point the bullet reached.
    /// </summary>
    private void ShowTracer(Vector3 start, Vector3 end)
    {
        if (shotTracer != null)
        {
            shotTracer.Show(start, end);
        }
    }
}
