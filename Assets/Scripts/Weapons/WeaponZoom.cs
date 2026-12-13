using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Zooms while the right mouse button is held. Each weapon (WeaponSO) says how much.
///
/// - Normal zoom (pistol, machine gun): the camera field of view gets smaller, so we see a smaller part of the
///   world, bigger. In third person the camera also comes closer to the shoulder, like aiming in Fortnite.
/// - Scope (sniper): the view goes to first person (also when we play in third person, like in Fortnite),
///   the field of view gets very small, and a vignette image shows the round scope. The first person weapon
///   is hidden, so it does not cover the scope. The crosshair stays: it is the reticle of the scope.
/// - In both cases the mouse sensitivity goes down, so small movements are possible when we see far away.
///
/// The zoom changes smoothly: zoomAmount goes from 0 (no zoom) to 1 (full zoom) in zoomTime seconds,
/// and every value (field of view, camera distance) is blended with Lerp.
/// </summary>
// Run after CameraModeSwitcher (100): when a scope changes the view, this script has the last word.
[DefaultExecutionOrder(110)]
public class WeaponZoom : MonoBehaviour
{
    [Header("Cameras")]
    [Tooltip("Cinemachine camera of the first person view")]
    [SerializeField] private CinemachineCamera firstPersonCamera;
    [Tooltip("Cinemachine camera of the third person view")]
    [SerializeField] private CinemachineCamera thirdPersonCamera;
    [Tooltip("Overlay camera that draws the first person weapon (Step 6): it is turned off while looking through a scope")]
    [SerializeField] private Camera firstPersonWeaponCamera;

    [Header("UI")]
    [Tooltip("Full screen image of the scope, inactive by default")]
    [SerializeField] private GameObject zoomVignette;

    [Header("Zoom")]
    [Tooltip("Seconds to zoom in or out")]
    [SerializeField] private float zoomTime = 0.15f;
    [Tooltip("Third person normal zoom: distance (m) from the camera to the shoulder, closer than the normal one")]
    [SerializeField] private float thirdPersonZoomDistance = 2f;
    [Tooltip("Seconds of the camera blend when a scope changes the view between third and first person")]
    [SerializeField] private float scopeBlendTime = 0.15f;

    [Header("Input")]
    [Tooltip("Action that zooms while it is held")]
    [SerializeField] private InputAction zoomAction = new InputAction("Zoom", InputActionType.Button, "<Mouse>/rightButton");

    private WeaponInventory inventory;
    private WeaponArmIK armIK;
    private CameraModeSwitcher cameraModeSwitcher;
    private InputAction lookAction;
    private CinemachineBrain brain;
    private CinemachineThirdPersonFollow thirdPersonFollow;

    // Values at the start of the game, to go back to them.
    private float defaultFirstPersonFieldOfView;
    private float defaultThirdPersonFieldOfView;
    private float defaultThirdPersonDistance;
    private CinemachineBlendDefinition defaultBlend;

    // The weapon we are zooming with (it keeps its values while we zoom out).
    private WeaponSO zoomWeapon;
    private bool isZooming;
    private float zoomAmount;            // 0 = no zoom, 1 = full zoom
    private bool scopeFromThirdPerson;   // The scope changed the view from third to first person
    private bool waitForButtonRelease;   // After a weapon or view change, the button must be pressed again
    private CameraMode zoomMode;         // View used while zooming

    private void Awake()
    {
        inventory = GetComponent<WeaponInventory>();
        armIK = GetComponent<WeaponArmIK>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();

        // The look action of the Starter Assets input (mouse delta and gamepad stick).
        lookAction = GetComponent<PlayerInput>().actions["Look"];
        thirdPersonFollow = thirdPersonCamera.GetComponent<CinemachineThirdPersonFollow>();

        defaultFirstPersonFieldOfView = firstPersonCamera.Lens.FieldOfView;
        defaultThirdPersonFieldOfView = thirdPersonCamera.Lens.FieldOfView;
        defaultThirdPersonDistance = thirdPersonFollow.CameraDistance;
    }

    private void Start()
    {
        brain = Camera.main.GetComponent<CinemachineBrain>();
        defaultBlend = brain.DefaultBlend;
        zoomVignette.SetActive(false);
    }

    private void OnEnable()
    {
        zoomAction.Enable();
        inventory.InventoryChanged += OnInventoryChanged;
    }

    private void OnDisable()
    {
        zoomAction.Disable();
        inventory.InventoryChanged -= OnInventoryChanged;
    }

    private void Update()
    {
        if (!zoomAction.IsPressed())
        {
            waitForButtonRelease = false;
        }

        WeaponSO weapon = inventory.CurrentWeapon;
        bool wantsToZoom = zoomAction.IsPressed() && !waitForButtonRelease && weapon != null && weapon.CanZoom;

        if (wantsToZoom && !isZooming)
        {
            StartZoom(weapon);
        }
        else if (!wantsToZoom && isZooming)
        {
            StopZoom();
        }

        // The player pressed M while zooming: stop the zoom (without changing the view again).
        if (isZooming && cameraModeSwitcher.CurrentMode != zoomMode)
        {
            scopeFromThirdPerson = false;
            StopZoom();
            waitForButtonRelease = true;
        }

        // MoveTowards: zoomAmount goes to 1 (zooming) or 0 at a constant speed: zoomTime seconds for the whole change.
        zoomAmount = Mathf.MoveTowards(zoomAmount, isZooming ? 1f : 0f, Time.deltaTime / zoomTime);
        ApplyZoom();
        UpdateScopeView();
    }

    private void StartZoom(WeaponSO weapon)
    {
        isZooming = true;
        zoomWeapon = weapon;
        SetLookSensitivity(weapon.ZoomSensitivity);
        armIK.SetAiming(true);

        // Like Fortnite: a scope in third person goes to the first person view while we aim.
        if (weapon.UseScope && cameraModeSwitcher.CurrentMode == CameraMode.ThirdPerson)
        {
            scopeFromThirdPerson = true;
            SetBlendTime(scopeBlendTime);
            cameraModeSwitcher.SetMode(CameraMode.FirstPerson);
        }

        zoomMode = cameraModeSwitcher.CurrentMode;
    }

    private void StopZoom()
    {
        isZooming = false;
        SetLookSensitivity(1f);
        armIK.SetAiming(false);

        if (scopeFromThirdPerson)
        {
            scopeFromThirdPerson = false;
            SetBlendTime(scopeBlendTime);
            cameraModeSwitcher.SetMode(CameraMode.ThirdPerson);
        }
    }

    /// <summary>
    /// Changing, picking up or dropping a weapon stops the zoom. To zoom with the new weapon,
    /// the player releases the button and presses it again.
    /// </summary>
    private void OnInventoryChanged()
    {
        if (isZooming)
        {
            StopZoom();
            waitForButtonRelease = true;
        }
    }

    /// <summary>
    /// Blends the field of view of both cameras (and the third person distance) by zoomAmount.
    /// </summary>
    private void ApplyZoom()
    {
        if (zoomWeapon == null)
        {
            return;
        }

        float zoomFieldOfView = zoomWeapon.ZoomFieldOfView;
        firstPersonCamera.Lens.FieldOfView = Mathf.Lerp(defaultFirstPersonFieldOfView, zoomFieldOfView, zoomAmount);
        thirdPersonCamera.Lens.FieldOfView = Mathf.Lerp(defaultThirdPersonFieldOfView, zoomFieldOfView, zoomAmount);

        // Third person: the camera also comes closer to the shoulder (not with a scope: then the view is first person).
        float zoomDistance = zoomWeapon.UseScope ? defaultThirdPersonDistance : thirdPersonZoomDistance;
        thirdPersonFollow.CameraDistance = Mathf.Lerp(defaultThirdPersonDistance, zoomDistance, zoomAmount);
    }

    /// <summary>
    /// Looking through the scope: vignette on, first person weapon off.
    /// We wait until the zoom is complete and the camera blend has finished, so the scope appears at the eyes.
    /// </summary>
    private void UpdateScopeView()
    {
        bool isInScope = isZooming && zoomWeapon.UseScope && zoomAmount >= 1f
            && cameraModeSwitcher.CurrentMode == CameraMode.FirstPerson && !brain.IsBlending;

        if (zoomVignette.activeSelf != isInScope)
        {
            zoomVignette.SetActive(isInScope);
            firstPersonWeaponCamera.enabled = !isInScope;
        }

        // The fast scope blend is only for the scope: go back to the normal blend when it has finished.
        if (!scopeFromThirdPerson && !brain.IsBlending)
        {
            brain.DefaultBlend = defaultBlend;
        }
    }

    private void SetBlendTime(float seconds)
    {
        brain.DefaultBlend = new CinemachineBlendDefinition(defaultBlend.Style, seconds);
    }

    /// <summary>
    /// Mouse sensitivity without changing the Starter Assets: each binding of the Look action has processors
    /// (for the mouse: ScaleVector2(x=0.05,y=0.05)). A binding override adds one more ScaleVector2 at the end,
    /// which multiplies the movement again. RemoveBindingOverride goes back to the original processors.
    /// </summary>
    private void SetLookSensitivity(float multiplier)
    {
        for (int i = 0; i < lookAction.bindings.Count; i++)
        {
            if (Mathf.Approximately(multiplier, 1f))
            {
                lookAction.RemoveBindingOverride(i);
                continue;
            }

            string scale = multiplier.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string processors = lookAction.bindings[i].processors;
            string extraProcessor = "ScaleVector2(x=" + scale + ",y=" + scale + ")";
            lookAction.ApplyBindingOverride(i, new InputBinding
            {
                overrideProcessors = string.IsNullOrEmpty(processors) ? extraProcessor : processors + "," + extraProcessor
            });
        }
    }
}
