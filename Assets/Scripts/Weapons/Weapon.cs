using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shoots with a raycast: when the player presses the shoot button, we find the point under the
/// crosshair (centre of the screen) and send an invisible ray from the weapon to that point.
/// If the ray hits an enemy, the enemy takes damage.
///
/// It works the same in first and third person: the crosshair decides where we aim,
/// and the visible weapon model only decides where the bullet starts.
/// The stats (damage, fire rate, automatic, range) come from the equipped WeaponSO:
/// WeaponInventory calls Equip every time the player changes the weapon.
/// </summary>
public class Weapon : MonoBehaviour
{
    [Header("Shot")]
    [Tooltip("Layers the shots can hit. Uncheck 'Player', so we never hit our own body in third person")]
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Visual")]
    [Tooltip("Draws a glowing line from the muzzle to the hit point")]
    [SerializeField] private ShotTracer shotTracer;
    [Tooltip("Arm IK of the character: in third person the arms stretch and kick back when we shoot")]
    [SerializeField] private WeaponArmIK armIK;
    [Tooltip("Effect created where a shot hits something (sparks). It looks along the normal of the surface")]
    [SerializeField] private GameObject impactEffect;

    [Header("Input")]
    [Tooltip("Action that fires the weapon. You can add more bindings, like <Gamepad>/rightTrigger")]
    [SerializeField] private InputAction shootAction = new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");

    private WeaponSO currentWeapon;
    private WeaponModel firstPersonModel;
    private WeaponModel thirdPersonModel;

    // Time.time when the weapon can shoot again (fire rate).
    private float nextShotTime;

    private void OnEnable()
    {
        // Actions created in code (not in an .inputactions asset) must be enabled by hand.
        shootAction.Enable();
    }

    private void OnDisable()
    {
        shootAction.Disable();
    }

    /// <summary>
    /// Called by WeaponInventory: the weapon data and its two models (first and third person).
    /// </summary>
    public void Equip(WeaponSO weapon, WeaponModel firstPerson, WeaponModel thirdPerson)
    {
        currentWeapon = weapon;
        firstPersonModel = firstPerson;
        thirdPersonModel = thirdPerson;
    }

    private void Update()
    {
        if (currentWeapon == null)
        {
            return;
        }

        // Automatic weapons shoot while the button is held (IsPressed).
        // The others shoot once per click: WasPressedThisFrame is true only in the frame the button goes down.
        bool wantsToShoot = currentWeapon.IsAutomatic ? shootAction.IsPressed() : shootAction.WasPressedThisFrame();

        // Fire rate: after a shot we wait 1 / fireRate seconds. With 10 shots per second, 0.1 s.
        if (!wantsToShoot || Time.time < nextShotTime)
        {
            return;
        }

        nextShotTime = Time.time + 1f / currentWeapon.FireRate;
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
        WeaponModel model = GetVisibleModel();

        // The muzzle flash and the kickback play on every shot, even when we shoot at the sky and hit nothing.
        model.PlayShootEffects();

        // The arm IK only changes what we see in third person (in first person the body is hidden).
        if (armIK != null)
        {
            armIK.OnShoot();
        }

        Vector3 origin = model.Muzzle.position;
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

        // The impact effect looks along the normal: the direction that points out of the surface we hit,
        // so the sparks jump out of the wall, not into it.
        if (impactEffect != null)
        {
            Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
        }

        // If what we hit has an EnemyHealth component, it takes damage. GetComponentInParent also looks in the parents:
        // the collider of the enemy ball (Step 10) is a child of the object with EnemyHealth.
        EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(currentWeapon.Damage);
        }
    }

    /// <summary>
    /// Phase 1: the point under the crosshair. Camera.main is the camera tagged "MainCamera",
    /// and its forward direction points to the centre of the screen.
    /// </summary>
    private Vector3 GetAimPoint(Vector3 weaponPosition)
    {
        Transform cameraTransform = Camera.main.transform;
        float range = currentWeapon.Range;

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
    /// The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
    /// </summary>
    private WeaponModel GetVisibleModel()
    {
        bool isFirstPerson = firstPersonModel != null && firstPersonModel.gameObject.activeInHierarchy;
        return isFirstPerson ? firstPersonModel : thirdPersonModel;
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
