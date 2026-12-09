using System.Collections.Generic;
using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 3 tutorial:
/// - First person: a pistol in front of the first person camera and a crosshair in an overlay canvas.
/// - Third person: a pistol in the character's right hand, with the arm raised by humanoid IK.
/// Menu: Tools > FPS TPS > Step 3 - Equip Pistol
/// </summary>
public static class Step3WeaponBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";

    private const string PistolModelPath = "Assets/GDTV Sharp Shooter Assets/Models/Kinetic Weapons/Pistol_02_Blue_Team.fbx";
    private const string PaletteMaterialPath = "Assets/GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette.mat";
    private const string CrosshairSpritePath = "Assets/GDTV Sharp Shooter Assets/Images/Crosshair.png";

    private const string SourceControllerPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";
    private const string PlayerControllerPath = "Assets/Animations/PlayerArmature.controller";

    private const string FirstPersonWeaponName = "PistolFPS";
    private const string ThirdPersonWeaponName = "PistolTPS";
    private const string CanvasName = "OverlayCanvas";

    // The pistol model points its barrel to -X and its grip is at about (0.05, -0.05, 0).
    // The "Model" child turns it so the barrel points forward (+Z) and the grip is at the origin of the weapon.
    private static readonly Vector3 ModelLocalPosition = new Vector3(0f, 0.05f, 0.05f);
    private static readonly Vector3 ModelLocalRotation = new Vector3(0f, 90f, 0f);

    // First person: position of the pistol in front of the camera (right, down, forward).
    private static readonly Vector3 FirstPersonWeaponPosition = new Vector3(0.2f, -0.3f, 0.5f);
    private static readonly Vector3 FirstPersonWeaponRotation = new Vector3(-5f, -8f, 0f);

    // Third person: position and rotation of the pistol relative to the right hand bone.
    // These values put the grip inside the fist and the barrel pointing forward, with the hand posed by WeaponArmIK.
    private static readonly Vector3 ThirdPersonWeaponPosition = new Vector3(0.026f, -0.038f, 0.049f);
    private static readonly Vector3 ThirdPersonWeaponRotation = new Vector3(84.4f, 209.8f, 356.2f);

    private const float FirstPersonNearClipPlane = 0.01f;
    // 0 = camera behind the left shoulder, 0.5 = centred, 1 = behind the right shoulder.
    private const float ThirdPersonCameraSide = 0.8f;
    private const float CrosshairSize = 40f;

    [MenuItem("Tools/FPS TPS/Step 3 - Equip Pistol")]
    public static void BuildStep3()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        CameraModeSwitcher switcher = player.GetComponent<CameraModeSwitcher>();
        CinemachineCamera firstPersonCamera = GameObject.Find("FirstPersonCamera").GetComponent<CinemachineCamera>();
        Animator animator = player.GetComponent<Animator>();

        // 1. First person: pistol in front of the camera, and a near clip plane small enough to see it.
        GameObject firstPersonWeapon = CreateWeapon(FirstPersonWeaponName, firstPersonCamera.transform,
            FirstPersonWeaponPosition, FirstPersonWeaponRotation);
        // The FPS weapon does not cast shadows: its shadow would float in front of the character.
        SetCastShadows(firstPersonWeapon, ShadowCastingMode.Off);
        firstPersonCamera.Lens.NearClipPlane = FirstPersonNearClipPlane;
        EditorUtility.SetDirty(firstPersonCamera);

        // 2. Third person: pistol in the right hand, and the arm raised with IK.
        Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        GameObject thirdPersonWeapon = CreateWeapon(ThirdPersonWeaponName, rightHand,
            ThirdPersonWeaponPosition, ThirdPersonWeaponRotation);
        SetUpArmIK(player, animator);

        // Move the third person camera a bit more to the right shoulder, so the body does not hide the weapon.
        var thirdPersonFollow = GameObject.Find("ThirdPersonCamera").GetComponent<CinemachineThirdPersonFollow>();
        thirdPersonFollow.CameraSide = ThirdPersonCameraSide;
        EditorUtility.SetDirty(thirdPersonFollow);

        // 3. Crosshair in the centre of the screen.
        GameObject crosshair = CreateCrosshairCanvas();

        // 4. Tell the CameraModeSwitcher what belongs to each view.
        RegisterViewObjects(switcher, thirdPersonWeapon, firstPersonWeapon, crosshair);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = firstPersonWeapon;
        Debug.Log("Step 3 done: pistol for first and third person, arm IK and crosshair added to " + ScenePath);
    }

    /// <summary>
    /// Creates (or updates) a weapon with this structure:
    /// Weapon (empty, the object we move) > Model (empty, turns the model) > pistol FBX.
    /// </summary>
    private static GameObject CreateWeapon(string weaponName, Transform parent, Vector3 localPosition, Vector3 localRotation)
    {
        Transform existing = parent.Find(weaponName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        var weapon = new GameObject(weaponName);
        weapon.transform.SetParent(parent, false);
        weapon.transform.localPosition = localPosition;
        weapon.transform.localEulerAngles = localRotation;

        var model = new GameObject("Model");
        model.transform.SetParent(weapon.transform, false);
        model.transform.localPosition = ModelLocalPosition;
        model.transform.localEulerAngles = ModelLocalRotation;

        var pistolModel = AssetDatabase.LoadAssetAtPath<GameObject>(PistolModelPath);
        var pistol = (GameObject)PrefabUtility.InstantiatePrefab(pistolModel);
        pistol.transform.SetParent(model.transform, false);

        // Use the palette material of the pack (we only use it, we do not modify it).
        var paletteMaterial = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
        foreach (Renderer pistolRenderer in pistol.GetComponentsInChildren<Renderer>())
        {
            pistolRenderer.sharedMaterial = paletteMaterial;
        }

        return weapon;
    }

    private static void SetCastShadows(GameObject weapon, ShadowCastingMode mode)
    {
        foreach (Renderer weaponRenderer in weapon.GetComponentsInChildren<Renderer>())
        {
            weaponRenderer.shadowCastingMode = mode;
        }
    }

    private static void SetUpArmIK(ThirdPersonController player, Animator animator)
    {
        // OnAnimatorIK is only called if the layer has "IK Pass" enabled.
        // We can not modify the Starter Assets controller, so we use a copy.
        EnsureFolder("Assets", "Animations");
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath) == null)
        {
            AssetDatabase.CopyAsset(SourceControllerPath, PlayerControllerPath);
        }

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        AnimatorControllerLayer[] layers = controller.layers;
        layers[0].iKPass = true;
        // The layers array is a copy: assign it back to save the change.
        controller.layers = layers;
        EditorUtility.SetDirty(controller);

        animator.runtimeAnimatorController = controller;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        // Add the component again, so it gets the default values of the script.
        WeaponArmIK armIK = player.GetComponent<WeaponArmIK>();
        if (armIK != null)
        {
            Object.DestroyImmediate(armIK);
        }
        armIK = player.gameObject.AddComponent<WeaponArmIK>();

        var serializedArmIK = new SerializedObject(armIK);
        serializedArmIK.FindProperty("aimSource").objectReferenceValue = player.CinemachineCameraTarget.transform;
        serializedArmIK.ApplyModifiedProperties();
    }

    /// <summary>
    /// The third person weapon is hidden with the body in first person.
    /// The first person weapon and the crosshair are shown only in first person.
    /// </summary>
    private static void RegisterViewObjects(CameraModeSwitcher switcher, GameObject thirdPersonWeapon, params GameObject[] firstPersonOnlyObjects)
    {
        var serializedSwitcher = new SerializedObject(switcher);

        // Body renderers: the character's body plus the third person weapon (hidden together in first person).
        var renderers = new List<Renderer>(switcher.GetComponentsInChildren<SkinnedMeshRenderer>());
        renderers.AddRange(thirdPersonWeapon.GetComponentsInChildren<Renderer>());
        SerializedProperty bodyRenderersProperty = serializedSwitcher.FindProperty("bodyRenderers");
        bodyRenderersProperty.arraySize = renderers.Count;
        for (int i = 0; i < renderers.Count; i++)
        {
            bodyRenderersProperty.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
        }

        SerializedProperty firstPersonObjectsProperty = serializedSwitcher.FindProperty("firstPersonOnlyObjects");
        firstPersonObjectsProperty.arraySize = firstPersonOnlyObjects.Length;
        for (int i = 0; i < firstPersonOnlyObjects.Length; i++)
        {
            firstPersonObjectsProperty.GetArrayElementAtIndex(i).objectReferenceValue = firstPersonOnlyObjects[i];
        }

        serializedSwitcher.ApplyModifiedProperties();
    }

    private static GameObject CreateCrosshairCanvas()
    {
        GameObject canvasObject = GameObject.Find(CanvasName);
        if (canvasObject != null)
        {
            Object.DestroyImmediate(canvasObject);
        }

        // Screen Space - Overlay: the canvas is drawn on top of everything, always filling the screen.
        canvasObject = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // Scale With Screen Size: the UI keeps the same proportions at any resolution.
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var crosshairObject = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
        crosshairObject.layer = canvasObject.layer;
        crosshairObject.transform.SetParent(canvasObject.transform, false);

        // Anchored to the centre of the screen.
        var rectTransform = crosshairObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(CrosshairSize, CrosshairSize);

        var image = crosshairObject.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrosshairSpritePath);
        // The crosshair is only a picture: it does not need to receive clicks.
        image.raycastTarget = false;
        return crosshairObject;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + folderName))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
