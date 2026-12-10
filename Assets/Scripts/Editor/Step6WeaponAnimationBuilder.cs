using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 6 tutorial:
/// - Creates the Weapon Animator Controller with an Idle clip and a Shoot (kickback) clip.
/// - Adds a "Kickback" object with an Animator between each pistol and its model, and connects them to Weapon.
/// - First person: the weapon is drawn by an overlay camera, on top of the world, so it never goes through walls.
/// - Third person: WeaponArmIK bends the arm when not shooting, stretches it and kicks back when shooting,
///   and raises the weapon next to walls (it ignores the Player layer).
/// Menu: Tools > FPS TPS > Step 6 - Add Weapon Animation
/// </summary>
public static class Step6WeaponAnimationBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string AnimationFolder = "Assets/Animations/Weapon";
    private const string ControllerPath = AnimationFolder + "/Weapon.controller";
    private const string IdleClipPath = AnimationFolder + "/Idle.anim";
    private const string ShootClipPath = AnimationFolder + "/Shoot.anim";

    private const string FirstPersonWeaponName = "PistolFPS";
    private const string ThirdPersonWeaponName = "PistolTPS";
    private const string KickbackName = "Kickback";
    private const string WeaponCameraName = "FirstPersonWeaponCamera";

    private const int PlayerLayer = 8;
    private const int WeaponLayer = 9;
    private const string WeaponLayerName = "FirstPersonWeapon";

    // Kickback: the weapon goes back and its barrel turns up, then it returns.
    private const float KickTime = 0.05f;
    private const float ClipLength = 0.3f;
    private static readonly Vector3 KickPosition = new Vector3(0f, 0.01f, -0.06f);
    private static readonly Vector3 KickRotation = new Vector3(-12f, 0f, 0f);

    [MenuItem("Tools/FPS TPS/Step 6 - Add Weapon Animation")]
    public static void BuildStep6()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        NameLayer(WeaponLayer, WeaponLayerName);

        // 1. Animator Controller and clips.
        AnimatorController controller = CreateController();

        // 2. A Kickback object with an Animator on each pistol.
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        Transform firstPersonWeapon = FindInScene(scene, FirstPersonWeaponName);
        Transform thirdPersonWeapon = FindInScene(scene, ThirdPersonWeaponName);
        Animator firstPersonAnimator = AddKickback(firstPersonWeapon, controller);
        Animator thirdPersonAnimator = AddKickback(thirdPersonWeapon, controller);

        var serializedWeapon = new SerializedObject(player.GetComponent<Weapon>());
        serializedWeapon.FindProperty("firstPersonWeaponAnimator").objectReferenceValue = firstPersonAnimator;
        serializedWeapon.FindProperty("thirdPersonWeaponAnimator").objectReferenceValue = thirdPersonAnimator;
        serializedWeapon.FindProperty("armIK").objectReferenceValue = player.GetComponent<WeaponArmIK>();
        // The shots must not hit the first person weapon layer either.
        serializedWeapon.FindProperty("hitLayers").intValue = ~((1 << PlayerLayer) | (1 << WeaponLayer));
        serializedWeapon.ApplyModifiedProperties();

        // 3. First person: an overlay camera draws the weapon on top of the world.
        SetUpWeaponCamera(firstPersonWeapon);

        // 4. Third person: the arm IK raises the weapon next to walls, ignoring the player.
        var serializedArmIK = new SerializedObject(player.GetComponent<WeaponArmIK>());
        serializedArmIK.FindProperty("obstacleLayers").intValue = ~((1 << PlayerLayer) | (1 << WeaponLayer));
        serializedArmIK.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = controller;
        Debug.Log("Step 6 done: weapon kickback animation and weapon camera added to " + ScenePath);
    }

    private static AnimatorController CreateController()
    {
        if (!AssetDatabase.IsValidFolder(AnimationFolder))
        {
            AssetDatabase.CreateFolder("Assets/Animations", "Weapon");
        }

        // Idle: an empty clip. With "Write Defaults" the weapon goes back to its normal position.
        AnimationClip idleClip = CreateOrReplaceClip(IdleClipPath);
        AnimationClip shootClip = CreateOrReplaceClip(ShootClipPath);
        SetKickbackCurves(shootClip);

        // Running the tool again creates the controller from zero.
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        // The first state added is the default one (orange in the Animator window).
        stateMachine.AddState("Idle").motion = idleClip;
        // No transitions: Weapon plays "Shoot" from code with Animator.Play.
        stateMachine.AddState("Shoot").motion = shootClip;

        return controller;
    }

    private static AnimationClip CreateOrReplaceClip(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.frameRate = 60f;

        // Loop Time off: the kickback plays once and stops on its last frame (the rest pose).
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    /// <summary>
    /// Three keys for position and rotation: rest (0 s), kick (0.05 s), rest again (0.3 s).
    /// This is what we record by hand in the Animation window.
    /// </summary>
    private static void SetKickbackCurves(AnimationClip clip)
    {
        string[] axes = { "x", "y", "z" };
        for (int i = 0; i < 3; i++)
        {
            SetCurve(clip, "m_LocalPosition." + axes[i], KickPosition[i]);
            SetCurve(clip, "localEulerAnglesRaw." + axes[i], KickRotation[i]);
        }

        EditorUtility.SetDirty(clip);
    }

    private static void SetCurve(AnimationClip clip, string propertyName, float kickValue)
    {
        var curve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(KickTime, kickValue),
            new Keyframe(ClipLength, 0f));

        // Path "" = the object that has the Animator (Kickback).
        EditorCurveBinding binding = EditorCurveBinding.FloatCurve("", typeof(Transform), propertyName);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    /// <summary>
    /// Pistol (keeps its position in the hand or in front of the camera)
    ///   └ Kickback (Animator, starts at position 0 and rotation 0: the clip moves it)
    ///       └ Model, Muzzle...
    /// The clip animates Kickback, and everything inside it moves too.
    /// </summary>
    private static Animator AddKickback(Transform weapon, AnimatorController controller)
    {
        Transform kickback = weapon.Find(KickbackName);
        if (kickback == null)
        {
            kickback = new GameObject(KickbackName).transform;
            kickback.SetParent(weapon, false);
            kickback.gameObject.layer = weapon.gameObject.layer;

            // Move the children of the pistol (model, muzzle) inside Kickback.
            for (int i = weapon.childCount - 1; i >= 0; i--)
            {
                Transform child = weapon.GetChild(i);
                if (child != kickback)
                {
                    child.SetParent(kickback, false);
                }
            }
        }

        kickback.localPosition = Vector3.zero;
        kickback.localRotation = Quaternion.identity;

        if (!kickback.TryGetComponent(out Animator animator))
        {
            animator = kickback.gameObject.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        return animator;
    }

    /// <summary>
    /// The first person weapon goes to its own layer. The Main Camera does not draw that layer,
    /// and an overlay camera (URP Camera Stack) draws only that layer, on top of the image of the Main Camera.
    /// </summary>
    private static void SetUpWeaponCamera(Transform firstPersonWeapon)
    {
        foreach (Transform child in firstPersonWeapon.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = WeaponLayer;
        }

        Camera mainCamera = Camera.main;
        mainCamera.cullingMask &= ~(1 << WeaponLayer);

        Transform cameraTransform = mainCamera.transform.Find(WeaponCameraName);
        if (cameraTransform == null)
        {
            cameraTransform = new GameObject(WeaponCameraName, typeof(Camera)).transform;
            cameraTransform.SetParent(mainCamera.transform, false);
        }

        // Child of the Main Camera at position 0: it always looks from the same place.
        cameraTransform.localPosition = Vector3.zero;
        cameraTransform.localRotation = Quaternion.identity;

        var weaponCamera = cameraTransform.GetComponent<Camera>();
        weaponCamera.cullingMask = 1 << WeaponLayer;
        weaponCamera.nearClipPlane = 0.01f;
        weaponCamera.farClipPlane = 10f;

        // Same field of view as the first person camera, so the weapon and the world match (the tracer starts at the muzzle).
        CinemachineCamera firstPersonCamera = firstPersonWeapon.GetComponentInParent<CinemachineCamera>();
        weaponCamera.fieldOfView = firstPersonCamera != null ? firstPersonCamera.Lens.FieldOfView : mainCamera.fieldOfView;

        UniversalAdditionalCameraData weaponCameraData = weaponCamera.GetUniversalAdditionalCameraData();
        weaponCameraData.renderType = CameraRenderType.Overlay;
        weaponCameraData.renderShadows = false;
        weaponCameraData.renderPostProcessing = true;

        UniversalAdditionalCameraData mainCameraData = mainCamera.GetUniversalAdditionalCameraData();
        if (!mainCameraData.cameraStack.Contains(weaponCamera))
        {
            mainCameraData.cameraStack.Add(weaponCamera);
        }

        EditorUtility.SetDirty(mainCamera);
        EditorUtility.SetDirty(mainCameraData);
        EditorUtility.SetDirty(weaponCamera);
        EditorUtility.SetDirty(weaponCameraData);
    }

    private static void NameLayer(int layer, string layerName)
    {
        // The layer names are stored in ProjectSettings/TagManager.asset.
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layerProperty = tagManager.FindProperty("layers").GetArrayElementAtIndex(layer);
        if (string.IsNullOrEmpty(layerProperty.stringValue))
        {
            layerProperty.stringValue = layerName;
            tagManager.ApplyModifiedProperties();
        }
    }

    /// <summary>
    /// Finds an object by name anywhere in the scene, including inactive objects (the first person pistol may be inactive).
    /// </summary>
    private static Transform FindInScene(UnityEngine.SceneManagement.Scene scene, string objectName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            foreach (Transform child in rootObject.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child;
                }
            }
        }

        return null;
    }
}
