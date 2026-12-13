using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Crouch with Left Ctrl, like in Fortnite: press it once to crouch, and again to stand up.
///
/// When the player crouches:
/// - The Animator plays the crouch animations (Mixamo): the "Crouch" bool parameter of PlayerArmature.controller.
/// - The CharacterController gets shorter, so the player fits under low obstacles.
/// - The camera target (PlayerCameraRoot) goes down: the view is lower in first and third person.
/// - The player walks slower and can not sprint.
///
/// The player can not stand up under a low ceiling, and jumping or falling makes the player stand up.
/// The height and the camera change smoothly: crouchAmount goes from 0 (standing) to 1 (crouched).
/// </summary>
// Run before ThirdPersonController (order 0): the speed and the jump input are ready when it moves the player.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(CharacterController))]
public class PlayerCrouch : MonoBehaviour
{
    // Name of the bool parameter in the Animator Controller.
    private static readonly int CrouchParameter = Animator.StringToHash("Crouch");

    [Header("Crouch")]
    [Tooltip("Height (m) of the CharacterController when crouched. Standing, it is the height set in the CharacterController")]
    [SerializeField] private float crouchHeight = 1.4f;
    [Tooltip("Meters the camera goes down when crouched")]
    [SerializeField] private float cameraDrop = 0.4f;
    [Tooltip("Walk speed (m/s) when crouched. 1.25 is the speed of the CrouchWalk animation, so the feet do not slide")]
    [SerializeField] private float crouchMoveSpeed = 1.25f;
    [Tooltip("Seconds to crouch or stand up")]
    [SerializeField] private float crouchTime = 0.2f;

    [Header("Ceiling")]
    [Tooltip("Layers that can block the player when standing up. Uncheck 'Player' and 'FirstPersonWeapon'")]
    [SerializeField] private LayerMask ceilingLayers = ~0;

    [Header("Input")]
    [Tooltip("Action that toggles crouch")]
    [SerializeField] private InputAction crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");

    private CharacterController characterController;
    private ThirdPersonController playerController;
    private StarterAssetsInputs input;
    private Animator animator;
    private CameraModeSwitcher cameraModeSwitcher;
    private Transform cameraTarget;

    // Standing values, read at the start.
    private float standHeight;
    private float standCenterY;
    private float standCameraY;

    private bool isCrouching;
    private float crouchAmount;   // 0 = standing, 1 = crouched

    public bool IsCrouching => isCrouching;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<ThirdPersonController>();
        input = GetComponent<StarterAssetsInputs>();
        animator = GetComponent<Animator>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();
        cameraTarget = playerController.CinemachineCameraTarget.transform;

        standHeight = characterController.height;
        standCenterY = characterController.center.y;
        standCameraY = cameraTarget.localPosition.y;
    }

    private void OnEnable()
    {
        crouchAction.Enable();
    }

    private void OnDisable()
    {
        crouchAction.Disable();
    }

    private void Update()
    {
        if (crouchAction.WasPressedThisFrame())
        {
            if (isCrouching)
            {
                TryStandUp();
            }
            else if (playerController.Grounded)
            {
                SetCrouching(true);
            }
        }

        if (isCrouching)
        {
            HandleJumpAndFall();
        }

        // While crouched the player is slow, also after CameraModeSwitcher changes the speeds (key M).
        // It is set every frame, because pressing M sets the walk speeds of the new view again.
        if (isCrouching)
        {
            playerController.MoveSpeed = crouchMoveSpeed;
            playerController.SprintSpeed = crouchMoveSpeed;
        }

        // MoveTowards: crouchAmount reaches 0 or 1 in crouchTime seconds, so the change is smooth.
        crouchAmount = Mathf.MoveTowards(crouchAmount, isCrouching ? 1f : 0f, Time.deltaTime / crouchTime);
        ApplyHeight();
    }

    /// <summary>
    /// Jumping stands the player up (and then the jump happens). If the player can not stand up, there is no jump.
    /// Falling from a ledge also stands the player up.
    /// </summary>
    private void HandleJumpAndFall()
    {
        if (input.jump && !TryStandUp())
        {
            // The ThirdPersonController reads input.jump after this script: false = no jump.
            input.jump = false;
        }

        if (!playerController.Grounded)
        {
            SetCrouching(false);
        }
    }

    private bool TryStandUp()
    {
        if (IsCeilingAbove())
        {
            return false;
        }

        SetCrouching(false);
        return true;
    }

    private void SetCrouching(bool crouching)
    {
        isCrouching = crouching;
        animator.SetBool(CrouchParameter, crouching);

        if (!crouching)
        {
            // Back to the walk and sprint speeds of the current view (first or third person).
            cameraModeSwitcher.RefreshModeSettings();
        }
    }

    /// <summary>
    /// Is there room to stand up? A capsule as tall as the standing player: if it touches something, a ceiling is above.
    /// The bottom sphere starts a bit above the ground, so the floor does not count.
    /// </summary>
    private bool IsCeilingAbove()
    {
        float radius = characterController.radius * 0.9f;
        Vector3 bottom = transform.position + Vector3.up * (radius + 0.1f);
        Vector3 top = transform.position + Vector3.up * (standHeight - radius);
        return Physics.CheckCapsule(bottom, top, radius, ceilingLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Blends the height of the CharacterController and the camera target between standing and crouched.
    /// The center goes down with the height, so the feet stay on the ground.
    /// </summary>
    private void ApplyHeight()
    {
        float height = Mathf.Lerp(standHeight, crouchHeight, crouchAmount);
        characterController.height = height;
        characterController.center = new Vector3(0f, standCenterY - (standHeight - height) / 2f, 0f);

        Vector3 cameraPosition = cameraTarget.localPosition;
        cameraPosition.y = standCameraY - cameraDrop * crouchAmount;
        cameraTarget.localPosition = cameraPosition;
    }
}
