using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// The two camera modes the player can use.
/// </summary>
public enum CameraMode
{
    FirstPerson,
    ThirdPerson
}

/// <summary>
/// Switches the player between First Person and Third Person view.
///
/// How it works:
/// - The player always uses the same movement script (ThirdPersonController from Starter Assets).
/// - There are two Cinemachine cameras following the same target (PlayerCameraRoot):
///   one placed at the eyes (first person) and one behind the shoulder (third person).
/// - To switch, we change the cameras' Priority. The CinemachineBrain on the Main Camera
///   always shows the camera with the highest priority and blends smoothly between them
///   (the blend style and duration are set in the brain's "Default Blend").
/// - In first person we hide the character's body (but keep its shadow).
/// - In both modes the body faces where the camera looks: in a FPS it is the classic view, and in
///   a TPS (like Fortnite) it keeps the weapon pointing at the crosshair, so the shots make sense.
/// - The player has two weapon models: one in the character's hand (hidden with the body in
///   first person) and one in front of the first person camera (shown only in first person).
/// </summary>
// Run after ThirdPersonController.Update (default order 0), so our body rotation wins.
[DefaultExecutionOrder(100)]
public class CameraModeSwitcher : MonoBehaviour
{
    /// <summary>
    /// Settings that change depending on the camera mode.
    /// </summary>
    [System.Serializable]
    public struct ModeSettings
    {
        [Tooltip("Max degrees the camera can look down")]
        public float topClamp;
        [Tooltip("Max degrees the camera can look up (negative value)")]
        public float bottomClamp;
        [Tooltip("Walk speed in m/s")]
        public float moveSpeed;
        [Tooltip("Sprint speed in m/s")]
        public float sprintSpeed;
    }

    // Any value higher than the inactive one works. The highest priority camera is the live one.
    private const int ActivePriority = 20;
    private const int InactivePriority = 10;

    [Header("References")]
    [Tooltip("Movement script of the player (Starter Assets)")]
    [SerializeField] private ThirdPersonController playerController;
    [Tooltip("Cinemachine camera placed at the player's eyes")]
    [SerializeField] private CinemachineCamera firstPersonCamera;
    [Tooltip("Cinemachine camera placed behind the player's shoulder")]
    [SerializeField] private CinemachineCamera thirdPersonCamera;
    [Tooltip("Renderers of the character's body, hidden in first person")]
    [SerializeField] private Renderer[] bodyRenderers;
    [Tooltip("Objects shown only in first person, like the first person weapon")]
    [SerializeField] private GameObject[] firstPersonOnlyObjects;
    [Tooltip("Third person weapon mount: the weapon inside it is hidden like the body in first person")]
    [SerializeField] private Transform thirdPersonWeaponMount;

    [Header("Third Person")]
    [Tooltip("Third person: the body always faces the camera direction (like Fortnite), so the weapon points at the crosshair")]
    [SerializeField] private bool faceCameraInThirdPerson = true;

    [Header("Input")]
    [Tooltip("Action that toggles between first and third person")]
    [SerializeField] private InputAction switchModeAction = new InputAction("SwitchMode", InputActionType.Button, "<Keyboard>/m");

    [Header("Mode")]
    [Tooltip("Camera mode used when the game starts")]
    [SerializeField] private CameraMode startMode = CameraMode.FirstPerson;
    [Tooltip("In first person, the body is hidden when the camera gets closer than this distance (m) to the eyes")]
    [SerializeField] private float hideBodyDistance = 0.5f;

    [Header("Mode Settings")]
    [SerializeField] private ModeSettings firstPersonSettings = new ModeSettings
    {
        topClamp = 89f,
        bottomClamp = -89f,
        moveSpeed = 4f,
        sprintSpeed = 6f
    };
    [SerializeField] private ModeSettings thirdPersonSettings = new ModeSettings
    {
        topClamp = 70f,
        bottomClamp = -30f,
        moveSpeed = 2f,
        sprintSpeed = 5.335f
    };

    private CameraMode currentMode;
    private Transform mainCamera;
    private bool isBodyVisible = true;

    /// <summary>
    /// The camera mode currently in use.
    /// </summary>
    public CameraMode CurrentMode => currentMode;

    // Reset is called in the Editor when the component is added: fill the obvious references.
    private void Reset()
    {
        playerController = GetComponent<ThirdPersonController>();
        bodyRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();
    }

    private void OnEnable()
    {
        // Actions created in code (not in an .inputactions asset) must be enabled by hand.
        switchModeAction.Enable();
    }

    private void OnDisable()
    {
        switchModeAction.Disable();
    }

    private void Start()
    {
        mainCamera = Camera.main.transform;
        SetMode(startMode);

        // The camera starts far from the eyes: show the body and hide the first person objects.
        SetBodyVisible(true);
    }

    private void Update()
    {
        if (switchModeAction.WasPressedThisFrame())
        {
            ToggleMode();
        }

        // In third person this is a design choice: with the body always facing the camera, the shots go
        // where the weapon points. Side and back movement look like sliding (no strafe animations).
        if (currentMode == CameraMode.FirstPerson || faceCameraInThirdPerson)
        {
            FaceCameraDirection();
        }

        UpdateBodyVisibility();
    }

    /// <summary>
    /// Switches to the other camera mode.
    /// </summary>
    public void ToggleMode()
    {
        CameraMode newMode = currentMode == CameraMode.FirstPerson ? CameraMode.ThirdPerson : CameraMode.FirstPerson;
        SetMode(newMode);
    }

    /// <summary>
    /// Activates the given camera mode.
    /// </summary>
    public void SetMode(CameraMode mode)
    {
        currentMode = mode;
        bool isFirstPerson = mode == CameraMode.FirstPerson;

        // The CinemachineBrain shows the camera with the highest priority
        // and blends from the previous one: this is what makes the transition smooth.
        firstPersonCamera.Priority = isFirstPerson ? ActivePriority : InactivePriority;
        thirdPersonCamera.Priority = isFirstPerson ? InactivePriority : ActivePriority;

        ApplySettings(isFirstPerson ? firstPersonSettings : thirdPersonSettings);
    }

    /// <summary>
    /// Applies again the settings of the current mode. PlayerCrouch calls it when the player stands up,
    /// to get back the walk and sprint speeds.
    /// </summary>
    public void RefreshModeSettings()
    {
        ApplySettings(currentMode == CameraMode.FirstPerson ? firstPersonSettings : thirdPersonSettings);
    }

    private void ApplySettings(ModeSettings settings)
    {
        playerController.TopClamp = settings.topClamp;
        playerController.BottomClamp = settings.bottomClamp;
        playerController.MoveSpeed = settings.moveSpeed;
        playerController.SprintSpeed = settings.sprintSpeed;
    }

    /// <summary>
    /// The body looks where the camera looks (always in a FPS, and in a TPS too when faceCameraInThirdPerson is on, like Fortnite).
    /// ThirdPersonController rotates the body towards the movement direction,
    /// so we override that rotation with the camera's horizontal angle (yaw).
    /// </summary>
    private void FaceCameraDirection()
    {
        float cameraYaw = playerController.CinemachineCameraTarget.transform.eulerAngles.y;
        transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
    }

    /// <summary>
    /// Hides the body in first person so the camera does not see the inside of the head.
    /// We wait until the camera is close to the eyes, so during the blend
    /// the player still sees the character while the camera moves in.
    /// </summary>
    private void UpdateBodyVisibility()
    {
        bool cameraIsAtEyes = Vector3.Distance(mainCamera.position, firstPersonCamera.transform.position) < hideBodyDistance;
        bool shouldBeVisible = currentMode == CameraMode.ThirdPerson || !cameraIsAtEyes;

        if (shouldBeVisible != isBodyVisible)
        {
            SetBodyVisible(shouldBeVisible);
        }
    }

    /// <summary>
    /// Called by WeaponInventory after it creates a new weapon model: hides the third person weapon if we are in first person.
    /// </summary>
    public void RefreshWeaponVisibility()
    {
        SetBodyVisible(isBodyVisible);
    }

    private void SetBodyVisible(bool visible)
    {
        isBodyVisible = visible;

        // ShadowsOnly: the body is invisible but still casts its shadow on the ground.
        ShadowCastingMode shadowMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        foreach (Renderer bodyRenderer in bodyRenderers)
        {
            bodyRenderer.shadowCastingMode = shadowMode;
        }

        // The third person weapon is created when the player changes the weapon, so we look for its renderers now.
        if (thirdPersonWeaponMount != null)
        {
            foreach (Renderer weaponRenderer in thirdPersonWeaponMount.GetComponentsInChildren<Renderer>())
            {
                weaponRenderer.shadowCastingMode = shadowMode;
            }
        }

        // The first person objects (the FPS weapon) are the opposite: only visible when the body is hidden.
        foreach (GameObject firstPersonObject in firstPersonOnlyObjects)
        {
            firstPersonObject.SetActive(!visible);
        }
    }
}
