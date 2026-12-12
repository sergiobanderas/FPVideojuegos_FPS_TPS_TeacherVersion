using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 7 tutorial:
/// - Creates a WeaponSO asset (stats and poses), a model prefab and a floating pickup prefab for each weapon:
///   Pistol, MachineGun and Sniper (models from GDTV Sharp Shooter Assets > Models > Kinetic Weapons).
/// - Replaces the fixed pistols of Steps 3-6 with two weapon mounts (first and third person) and a WeaponInventory.
/// - Adds the weapon hotbar to the overlay canvas, and places the two new weapons in the level.
/// Menu: Tools > FPS TPS > Step 7 - Add Weapon Pickups and Inventory
/// </summary>
public static class Step7WeaponsBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string ModelsFolder = "Assets/GDTV Sharp Shooter Assets/Models/Kinetic Weapons/";
    private const string PaletteMaterialPath = "Assets/GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette.mat";
    private const string KickbackControllerPath = "Assets/Animations/Weapon/Weapon.controller";
    private const string ShootClipPath = "Assets/Animations/Weapon/Shoot.anim";
    private const string RifleShootClipPath = "Assets/Animations/Weapon/ShootRifle.anim";
    private const string RifleControllerPath = "Assets/Animations/Weapon/WeaponRifle.overrideController";
    private const string MuzzleFlashPrefabPath = "Assets/Prefabs/Effects/MuzzleFlash.prefab";
    private const string WeaponDataFolder = "Assets/ScriptableObjects/Weapons";
    private const string WeaponPrefabFolder = "Assets/Prefabs/Weapons";
    private const string PickupPrefabFolder = "Assets/Prefabs/Pickups";

    private const string FirstPersonMountName = "WeaponMountFPS";
    private const string ThirdPersonMountName = "WeaponMountTPS";
    private const string CanvasName = "OverlayCanvas";
    private const string HotbarName = "WeaponHotbar";
    private const string PickupsParentName = "Pickups";
    private const int WeaponLayer = 9;
    private const int MaxWeapons = 2;

    // The FBX models point their barrel to -X: the Model object turns them so the barrel points to +Z (forward).
    private static readonly Vector3 ModelLocalPosition = new Vector3(0f, 0.05f, 0.05f);
    private static readonly Vector3 ModelLocalRotation = new Vector3(0f, 90f, 0f);

    // Right hand grip: the same place in the three models (their grip is at the origin of the FBX).
    // Measured from the pistol of Step 3, so the pistol looks exactly the same as before.
    private static readonly WeaponHoldPose RightHandGrip = new WeaponHoldPose(new Vector3(-0.006f, 0.059f, -0.032f), new Vector3(0f, 0f, -90f));

    /// <summary>
    /// Everything that is different in each weapon.
    /// </summary>
    private struct WeaponSetup
    {
        public string assetName;
        public string displayName;
        public string fbxName;
        public int damage;
        public float fireRate;
        public bool isAutomatic;
        public float range;
        public Vector3 muzzlePosition;
        public bool hasLeftHandGrip;
        public WeaponHoldPose leftHandGrip;
        public WeaponHoldPose firstPersonPose;
        public WeaponHoldPose aimPose;
        public WeaponHoldPose guardPose;
    }

    private static readonly WeaponSetup Pistol = new WeaponSetup
    {
        assetName = "Pistol", displayName = "Pistol", fbxName = "Pistol_02_Blue_Team",
        damage = 1, fireRate = 4f, isAutomatic = false, range = 100f,
        muzzlePosition = new Vector3(0f, 0.11f, 0.25f),
        hasLeftHandGrip = false,
        firstPersonPose = new WeaponHoldPose(new Vector3(0.2f, -0.3f, 0.5f), new Vector3(-5f, -8f, 0f)),
        aimPose = new WeaponHoldPose(new Vector3(0.126f, -0.059f, 0.532f), Vector3.zero),
        guardPose = new WeaponHoldPose(new Vector3(0.126f, -0.302f, 0.226f), new Vector3(25f, 0f, 0f))
    };

    private static readonly WeaponSetup MachineGun = new WeaponSetup
    {
        assetName = "MachineGun", displayName = "Machine Gun", fbxName = "Heavy_machine_gun_01_Blue_Team",
        damage = 1, fireRate = 10f, isAutomatic = true, range = 80f,
        muzzlePosition = new Vector3(0f, 0.136f, 0.667f),
        hasLeftHandGrip = true,
        leftHandGrip = new WeaponHoldPose(new Vector3(-0.04f, 0.06f, 0.37f), new Vector3(0f, 30f, 110f)),
        firstPersonPose = new WeaponHoldPose(new Vector3(0.16f, -0.26f, 0.3f), new Vector3(0f, -4f, 0f)),
        aimPose = new WeaponHoldPose(new Vector3(-0.06f, -0.14f, 0.3f), Vector3.zero),
        guardPose = new WeaponHoldPose(new Vector3(-0.05f, -0.35f, 0.25f), new Vector3(25f, -60f, 0f))
    };

    private static readonly WeaponSetup Sniper = new WeaponSetup
    {
        assetName = "Sniper", displayName = "Sniper", fbxName = "Sniper_01_Blue",
        damage = 3, fireRate = 1f, isAutomatic = false, range = 200f,
        muzzlePosition = new Vector3(0f, 0.128f, 0.872f),
        hasLeftHandGrip = true,
        leftHandGrip = new WeaponHoldPose(new Vector3(-0.04f, 0.055f, 0.27f), new Vector3(0f, 30f, 110f)),
        firstPersonPose = new WeaponHoldPose(new Vector3(0.16f, -0.25f, 0.3f), new Vector3(0f, -4f, 0f)),
        aimPose = new WeaponHoldPose(new Vector3(-0.06f, -0.14f, 0.3f), Vector3.zero),
        guardPose = new WeaponHoldPose(new Vector3(-0.05f, -0.35f, 0.25f), new Vector3(25f, -60f, 0f))
    };

    // Where the two new weapons float in the level (the height is found with a raycast).
    private static readonly Vector3 MachineGunPickupPosition = new Vector3(2.5f, 0f, 5f);
    private static readonly Vector3 SniperPickupPosition = new Vector3(-2.5f, 0f, 5f);

    [MenuItem("Tools/FPS TPS/Step 7 - Add Weapon Pickups and Inventory")]
    public static void BuildStep7()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureFolder("Assets", "ScriptableObjects");
        EnsureFolder("Assets/ScriptableObjects", "Weapons");
        EnsureFolder("Assets/Prefabs", "Weapons");
        EnsureFolder("Assets/Prefabs", "Pickups");

        // 0. A softer kickback for the rifles (an Animator Override Controller).
        rifleController = CreateRifleController();

        // 1. Data, model prefab and pickup prefab of each weapon.
        WeaponSO pistol = CreateWeapon(Pistol);
        WeaponSO machineGun = CreateWeapon(MachineGun);
        WeaponSO sniper = CreateWeapon(Sniper);

        // 2. The player: weapon mounts and inventory, instead of the fixed pistols.
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        WeaponInventory inventory = SetUpPlayer(scene, player, pistol);

        // 3. The hotbar on the screen.
        CreateHotbar(inventory);

        // 4. The two new weapons floating in the level.
        Transform pickupsParent = GetOrCreateRoot(scene, PickupsParentName);
        PlacePickup(machineGun, MachineGunPickupPosition, pickupsParent);
        PlacePickup(sniper, SniperPickupPosition, pickupsParent);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = inventory.gameObject;
        Debug.Log("Step 7 done: weapons, pickups, inventory and hotbar added to " + ScenePath);
    }

    // ---------- Rifle kickback ----------

    // The kickback of Step 6 turns the weapon 12 degrees up: fine for a pistol, but the muzzle of a long rifle
    // would rise about 14 cm, and the machine gun (a shot every 0.1 s) would be always raised.
    private const float RifleKickTime = 0.04f;
    private const float RifleClipLength = 0.15f;
    private static readonly Vector3 RifleKickPosition = new Vector3(0f, 0.005f, -0.05f);
    private static readonly Vector3 RifleKickRotation = new Vector3(-3f, 0f, 0f);

    private static AnimatorOverrideController rifleController;

    /// <summary>
    /// An Animator Override Controller uses the states of another controller (Weapon: Idle and Shoot)
    /// but replaces some of their clips. Here, Shoot plays ShootRifle: a short kick, back and only a bit up.
    /// </summary>
    private static AnimatorOverrideController CreateRifleController()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RifleShootClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, RifleShootClipPath);
        }

        clip.ClearCurves();
        clip.frameRate = 60f;
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string[] axes = { "x", "y", "z" };
        for (int i = 0; i < 3; i++)
        {
            SetKickCurve(clip, "m_LocalPosition." + axes[i], RifleKickPosition[i]);
            SetKickCurve(clip, "localEulerAnglesRaw." + axes[i], RifleKickRotation[i]);
        }

        EditorUtility.SetDirty(clip);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(RifleControllerPath);
        if (controller == null)
        {
            controller = new AnimatorOverrideController();
            AssetDatabase.CreateAsset(controller, RifleControllerPath);
        }

        controller.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(KickbackControllerPath);
        controller[AssetDatabase.LoadAssetAtPath<AnimationClip>(ShootClipPath)] = clip;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void SetKickCurve(AnimationClip clip, string propertyName, float kickValue)
    {
        var curve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(RifleKickTime, kickValue),
            new Keyframe(RifleClipLength, 0f));
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), propertyName), curve);
    }

    // ---------- Weapons ----------

    private static WeaponSO CreateWeapon(WeaponSetup setup)
    {
        string dataPath = WeaponDataFolder + "/" + setup.assetName + ".asset";
        var weapon = AssetDatabase.LoadAssetAtPath<WeaponSO>(dataPath);
        if (weapon == null)
        {
            weapon = ScriptableObject.CreateInstance<WeaponSO>();
            AssetDatabase.CreateAsset(weapon, dataPath);
        }

        WeaponModel model = CreateModelPrefab(setup);
        WeaponPickup pickup = CreatePickupPrefab(setup, weapon);

        // The fields of WeaponSO are private: SerializedObject writes them like the Inspector does.
        var serializedWeapon = new SerializedObject(weapon);
        serializedWeapon.FindProperty("weaponName").stringValue = setup.displayName;
        serializedWeapon.FindProperty("damage").intValue = setup.damage;
        serializedWeapon.FindProperty("fireRate").floatValue = setup.fireRate;
        serializedWeapon.FindProperty("isAutomatic").boolValue = setup.isAutomatic;
        serializedWeapon.FindProperty("range").floatValue = setup.range;
        serializedWeapon.FindProperty("modelPrefab").objectReferenceValue = model;
        serializedWeapon.FindProperty("pickupPrefab").objectReferenceValue = pickup;
        SetPose(serializedWeapon.FindProperty("firstPersonPose"), setup.firstPersonPose);
        SetPose(serializedWeapon.FindProperty("aimPose"), setup.aimPose);
        SetPose(serializedWeapon.FindProperty("guardPose"), setup.guardPose);
        serializedWeapon.ApplyModifiedProperties();
        EditorUtility.SetDirty(weapon);

        return weapon;
    }

    private static void SetPose(SerializedProperty property, WeaponHoldPose pose)
    {
        property.FindPropertyRelative("position").vector3Value = pose.position;
        property.FindPropertyRelative("rotation").vector3Value = pose.rotation;
    }

    /// <summary>
    /// Weapon (WeaponModel) > Kickback (Animator) > Model > FBX, Muzzle > MuzzleFlash, RightHandGrip, LeftHandGrip.
    /// </summary>
    private static WeaponModel CreateModelPrefab(WeaponSetup setup)
    {
        var root = new GameObject(setup.assetName);
        var model = root.AddComponent<WeaponModel>();

        Transform kickback = CreateChild("Kickback", root.transform, Vector3.zero, Vector3.zero);
        var kickbackAnimator = kickback.gameObject.AddComponent<Animator>();
        // Rifles use the override controller: the same states, with a softer Shoot clip.
        kickbackAnimator.runtimeAnimatorController = setup.hasLeftHandGrip
            ? rifleController
            : AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(KickbackControllerPath);
        kickbackAnimator.applyRootMotion = false;

        Transform modelHolder = CreateChild("Model", kickback, ModelLocalPosition, ModelLocalRotation);
        AddFbx(setup.fbxName, modelHolder);

        Transform muzzle = CreateChild("Muzzle", kickback, setup.muzzlePosition, Vector3.zero);
        var flashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MuzzleFlashPrefabPath);
        var flash = (GameObject)PrefabUtility.InstantiatePrefab(flashPrefab, muzzle);

        Transform rightGrip = CreateChild("RightHandGrip", kickback, RightHandGrip.position, RightHandGrip.rotation);
        Transform leftGrip = setup.hasLeftHandGrip
            ? CreateChild("LeftHandGrip", kickback, setup.leftHandGrip.position, setup.leftHandGrip.rotation)
            : null;

        var serializedModel = new SerializedObject(model);
        serializedModel.FindProperty("muzzle").objectReferenceValue = muzzle;
        serializedModel.FindProperty("muzzleFlash").objectReferenceValue = flash.GetComponent<ParticleSystem>();
        serializedModel.FindProperty("kickbackAnimator").objectReferenceValue = kickbackAnimator;
        serializedModel.FindProperty("rightHandGrip").objectReferenceValue = rightGrip;
        serializedModel.FindProperty("leftHandGrip").objectReferenceValue = leftGrip;
        serializedModel.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WeaponPrefabFolder + "/" + setup.assetName + ".prefab");
        Object.DestroyImmediate(root);
        return prefab.GetComponent<WeaponModel>();
    }

    /// <summary>
    /// Pickup (WeaponPickup + trigger) > Visual (HoverMotion + SpinMotion) > FBX.
    /// </summary>
    private static WeaponPickup CreatePickupPrefab(WeaponSetup setup, WeaponSO weapon)
    {
        var root = new GameObject(setup.assetName + "Pickup");

        // A big trigger around the floating weapon: walking near it is enough.
        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.7f;
        trigger.center = new Vector3(0f, 0.9f, 0f);

        var pickup = root.AddComponent<WeaponPickup>();
        var serializedPickup = new SerializedObject(pickup);
        serializedPickup.FindProperty("weapon").objectReferenceValue = weapon;
        serializedPickup.ApplyModifiedPropertiesWithoutUndo();

        // The visual floats: HoverMotion (Step 2) moves it up and down, SpinMotion turns it.
        Transform visual = CreateChild("Visual", root.transform, new Vector3(0f, 0.9f, 0f), Vector3.zero);
        visual.gameObject.AddComponent<HoverMotion>();
        visual.gameObject.AddComponent<SpinMotion>();
        GameObject fbx = AddFbx(setup.fbxName, visual);
        fbx.transform.localScale = Vector3.one * 1.3f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabFolder + "/" + setup.assetName + "Pickup.prefab");
        Object.DestroyImmediate(root);
        return prefab.GetComponent<WeaponPickup>();
    }

    private static GameObject AddFbx(string fbxName, Transform parent)
    {
        var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsFolder + fbxName + ".fbx");
        var fbx = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, parent);

        // Use the palette material of the pack (we only use it, we do not modify it).
        var paletteMaterial = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
        foreach (Renderer fbxRenderer in fbx.GetComponentsInChildren<Renderer>())
        {
            fbxRenderer.sharedMaterial = paletteMaterial;
        }

        return fbx;
    }

    // ---------- Player ----------

    private static WeaponInventory SetUpPlayer(UnityEngine.SceneManagement.Scene scene, ThirdPersonController player, WeaponSO startingWeapon)
    {
        // The fixed pistols of Steps 3-6 are replaced by models that the inventory creates when the game runs.
        DestroyInScene(scene, "PistolFPS");
        DestroyInScene(scene, "PistolTPS");

        CinemachineCamera firstPersonCamera = FindFirstPersonCamera();
        Transform firstPersonMount = GetOrCreateChild(FirstPersonMountName, firstPersonCamera.transform);
        firstPersonMount.gameObject.layer = WeaponLayer;
        Transform thirdPersonMount = GetOrCreateChild(ThirdPersonMountName, player.transform);

        var switcher = new SerializedObject(player.GetComponent<CameraModeSwitcher>());
        SerializedProperty firstPersonObjects = switcher.FindProperty("firstPersonOnlyObjects");
        firstPersonObjects.arraySize = 1;
        firstPersonObjects.GetArrayElementAtIndex(0).objectReferenceValue = firstPersonMount.gameObject;
        SerializedProperty bodyRenderers = switcher.FindProperty("bodyRenderers");
        SkinnedMeshRenderer[] skinnedRenderers = player.GetComponentsInChildren<SkinnedMeshRenderer>();
        bodyRenderers.arraySize = skinnedRenderers.Length;
        for (int i = 0; i < skinnedRenderers.Length; i++)
        {
            bodyRenderers.GetArrayElementAtIndex(i).objectReferenceValue = skinnedRenderers[i];
        }
        switcher.FindProperty("thirdPersonWeaponMount").objectReferenceValue = thirdPersonMount;
        switcher.ApplyModifiedProperties();

        var armIK = new SerializedObject(player.GetComponent<WeaponArmIK>());
        armIK.FindProperty("weaponMount").objectReferenceValue = thirdPersonMount;
        // Rifles: right elbow up and out when aiming, left elbow down under the weapon.
        armIK.FindProperty("rightElbowHint").vector3Value = new Vector3(0.4f, -0.25f, -0.1f);
        armIK.FindProperty("leftElbowHint").vector3Value = new Vector3(0f, -0.45f, 0.2f);
        armIK.ApplyModifiedProperties();

        if (!player.TryGetComponent(out WeaponInventory inventory))
        {
            inventory = player.gameObject.AddComponent<WeaponInventory>();
        }

        var serializedInventory = new SerializedObject(inventory);
        serializedInventory.FindProperty("maxWeapons").intValue = MaxWeapons;
        serializedInventory.FindProperty("startingWeapon").objectReferenceValue = startingWeapon;
        serializedInventory.FindProperty("firstPersonMount").objectReferenceValue = firstPersonMount;
        serializedInventory.FindProperty("thirdPersonMount").objectReferenceValue = thirdPersonMount;
        serializedInventory.ApplyModifiedProperties();

        return inventory;
    }

    private static CinemachineCamera FindFirstPersonCamera()
    {
        foreach (CinemachineCamera cinemachineCamera in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include))
        {
            if (cinemachineCamera.name == "FirstPersonCamera")
            {
                return cinemachineCamera;
            }
        }

        return null;
    }

    // ---------- Hotbar ----------

    /// <summary>
    /// WeaponHotbar (bottom right, Horizontal Layout Group) > SlotTemplate (Image, hidden) > Label (Text).
    /// </summary>
    private static void CreateHotbar(WeaponInventory inventory)
    {
        Transform canvas = GameObject.Find(CanvasName).transform;
        Transform old = canvas.Find(HotbarName);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        var hotbar = new GameObject(HotbarName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        hotbar.layer = canvas.gameObject.layer;
        hotbar.transform.SetParent(canvas, false);

        // Anchor and pivot at the bottom right corner: it stays in the corner at any screen size.
        var rect = hotbar.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-30f, 30f);

        var layout = hotbar.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // The hotbar grows with its slots.
        var fitter = hotbar.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var slot = new GameObject("SlotTemplate", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        slot.layer = hotbar.layer;
        slot.transform.SetParent(hotbar.transform, false);
        slot.GetComponent<Image>().raycastTarget = false;
        var slotLayout = slot.GetComponent<LayoutElement>();
        slotLayout.preferredWidth = 160f;
        slotLayout.preferredHeight = 44f;

        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.layer = hotbar.layer;
        label.transform.SetParent(slot.transform, false);
        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        var text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;

        var weaponHotbar = hotbar.AddComponent<WeaponHotbar>();
        var serializedHotbar = new SerializedObject(weaponHotbar);
        serializedHotbar.FindProperty("inventory").objectReferenceValue = inventory;
        serializedHotbar.FindProperty("slotTemplate").objectReferenceValue = slot.GetComponent<Image>();
        serializedHotbar.ApplyModifiedProperties();
    }

    // ---------- Pickups in the level ----------

    private static void PlacePickup(WeaponSO weapon, Vector3 position, Transform parent)
    {
        WeaponPickup pickupPrefab = weapon.PickupPrefab;
        Transform old = parent.Find(pickupPrefab.name);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        // Put it on the floor: a raycast down from above finds the ground.
        if (Physics.Raycast(position + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore))
        {
            position = hit.point;
        }

        var pickup = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab.gameObject, parent);
        pickup.transform.position = position;
    }

    // ---------- Helpers ----------

    private static Transform CreateChild(string childName, Transform parent, Vector3 localPosition, Vector3 localRotation)
    {
        var child = new GameObject(childName).transform;
        child.SetParent(parent, false);
        child.localPosition = localPosition;
        child.localEulerAngles = localRotation;
        return child;
    }

    private static Transform GetOrCreateChild(string childName, Transform parent)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
        }

        child.localPosition = Vector3.zero;
        child.localRotation = Quaternion.identity;
        return child;
    }

    private static Transform GetOrCreateRoot(UnityEngine.SceneManagement.Scene scene, string rootName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            if (rootObject.name == rootName)
            {
                return rootObject.transform;
            }
        }

        return new GameObject(rootName).transform;
    }

    private static void DestroyInScene(UnityEngine.SceneManagement.Scene scene, string objectName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            foreach (Transform child in rootObject.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    Object.DestroyImmediate(child.gameObject);
                    return;
                }
            }
        }
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + folderName))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
