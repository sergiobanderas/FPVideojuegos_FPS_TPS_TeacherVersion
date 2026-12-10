using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 4 tutorial:
/// - Names layer 8 "Player" (the layer of PlayerArmature) so shots can ignore the player.
/// - Adds the Weapon component (raycast shooting) to the player.
/// - Adds a visual tracer: a Muzzle point on each pistol and a glowing LineRenderer (ShotTracer).
/// - Shows the crosshair in third person too (the body faces the camera, like in Fortnite).
/// - Adds the EnemyHealth component to the HoveringRobot prefab.
/// - Places more robots in the level, so there is something to shoot.
/// Menu: Tools > FPS TPS > Step 4 - Add Shooting and Enemy Health
/// </summary>
public static class Step4ShootingBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string RobotPrefabPath = "Assets/Prefabs/Enemies/HoveringRobot.prefab";
    private const string EnemiesObjectName = "Enemies";

    // PlayerArmature (Starter Assets) is already on layer 8, but the layer has no name.
    private const int PlayerLayer = 8;
    private const string PlayerLayerName = "Player";

    // Tracer (the visual line of each shot).
    private const string FirstPersonWeaponName = "PistolFPS";
    private const string ThirdPersonWeaponName = "PistolTPS";
    private const string MuzzleName = "Muzzle";
    private const string TracerObjectName = "ShotTracer";
    private const string CrosshairName = "Crosshair";
    private const string TracerMaterialPath = "Assets/Materials/ShotTracer.mat";
    private static readonly Vector3 MuzzleLocalPosition = new Vector3(0f, 0.11f, 0.25f);
    private static readonly Color TracerColor = new Color(1f, 0.75f, 0.3f) * 4f;

    // Extra robots: one on the floor and one on top of the JumpPlatform of Step 2.
    private static readonly Vector3[] ExtraRobotPositions =
    {
        new Vector3(-8f, 0f, 15f),
        new Vector3(6.5f, 1.07f, 0.5f)
    };

    [MenuItem("Tools/FPS TPS/Step 4 - Add Shooting and Enemy Health")]
    public static void BuildStep4()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. A named layer for the player.
        NameLayer(PlayerLayer, PlayerLayerName);

        // 2. The weapon logic goes on the player (always active), not on a weapon model.
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        Weapon weapon = AddWeapon(player.gameObject);

        // 2b. Visual tracer: a muzzle point on each pistol and a glowing line.
        SetUpTracer(player, weapon);

        // 2c. Third person aiming like Fortnite: the crosshair is shown in both views.
        ShowCrosshairInBothViews(player);

        // 3. Health for the robot prefab: every robot in the scene gets it.
        AddEnemyHealthToPrefab();

        // 4. More robots to shoot.
        PlaceExtraRobots(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = player.gameObject;
        Debug.Log("Step 4 done: Weapon added to the player, EnemyHealth added to the robots in " + ScenePath);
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

    private static Weapon AddWeapon(GameObject player)
    {
        Weapon weapon = player.GetComponent<Weapon>();
        if (weapon == null)
        {
            weapon = player.AddComponent<Weapon>();
        }

        // Hit everything except the player itself: ~ inverts the bits of the mask.
        var serializedWeapon = new SerializedObject(weapon);
        serializedWeapon.FindProperty("hitLayers").intValue = ~(1 << PlayerLayer);
        serializedWeapon.ApplyModifiedProperties();
        return weapon;
    }

    private static void SetUpTracer(ThirdPersonController player, Weapon weapon)
    {
        // A "Muzzle" point at the end of the barrel of each pistol model (created in Step 3).
        Transform firstPersonWeapon = GameObject.Find("FirstPersonCamera").transform.Find(FirstPersonWeaponName);
        Transform rightHand = player.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
        Transform thirdPersonWeapon = rightHand.Find(ThirdPersonWeaponName);
        Transform firstPersonMuzzle = CreateMuzzle(firstPersonWeapon);
        Transform thirdPersonMuzzle = CreateMuzzle(thirdPersonWeapon);

        // The tracer: a LineRenderer with an unlit HDR material, so the Bloom makes it glow.
        GameObject tracerObject = GameObject.Find(TracerObjectName);
        if (tracerObject == null)
        {
            tracerObject = new GameObject(TracerObjectName, typeof(LineRenderer), typeof(ShotTracer));
        }

        var line = tracerObject.GetComponent<LineRenderer>();
        line.sharedMaterial = CreateTracerMaterial();
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.enabled = false;

        var serializedWeapon = new SerializedObject(weapon);
        serializedWeapon.FindProperty("shotTracer").objectReferenceValue = tracerObject.GetComponent<ShotTracer>();
        serializedWeapon.FindProperty("firstPersonMuzzle").objectReferenceValue = firstPersonMuzzle;
        serializedWeapon.FindProperty("thirdPersonMuzzle").objectReferenceValue = thirdPersonMuzzle;
        serializedWeapon.ApplyModifiedProperties();
    }

    private static Transform CreateMuzzle(Transform weapon)
    {
        Transform muzzle = weapon.Find(MuzzleName);
        if (muzzle == null)
        {
            muzzle = new GameObject(MuzzleName).transform;
            muzzle.SetParent(weapon, false);
        }

        // Weapon space: +Z is the barrel direction (see Step 3), so the muzzle is in front and a bit up.
        muzzle.localPosition = MuzzleLocalPosition;
        muzzle.localRotation = Quaternion.identity;
        return muzzle;
    }

    private static Material CreateTracerMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(TracerMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, TracerMaterialPath);
        }

        // A colour brighter than 1 (HDR): the Bloom threshold is 1, so the tracer glows.
        material.SetColor("_BaseColor", TracerColor);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>
    /// In Step 3 the crosshair was a first person only object. Now that the body faces the camera
    /// in third person, the crosshair tells where the shots go in both views.
    /// </summary>
    private static void ShowCrosshairInBothViews(ThirdPersonController player)
    {
        var switcher = player.GetComponent<CameraModeSwitcher>();
        var serializedSwitcher = new SerializedObject(switcher);
        serializedSwitcher.FindProperty("faceCameraInThirdPerson").boolValue = true;

        // Remove the crosshair from the "first person only" list and make sure it is active.
        SerializedProperty firstPersonObjects = serializedSwitcher.FindProperty("firstPersonOnlyObjects");
        for (int i = firstPersonObjects.arraySize - 1; i >= 0; i--)
        {
            var listedObject = firstPersonObjects.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
            if (listedObject != null && listedObject.name == CrosshairName)
            {
                listedObject.SetActive(true);
                EditorUtility.SetDirty(listedObject);
                firstPersonObjects.DeleteArrayElementAtIndex(i);
            }
        }

        serializedSwitcher.ApplyModifiedProperties();
    }

    private static void AddEnemyHealthToPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(RobotPrefabPath);
        if (root.GetComponent<EnemyHealth>() == null)
        {
            root.AddComponent<EnemyHealth>();
        }
        PrefabUtility.SaveAsPrefabAsset(root, RobotPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void PlaceExtraRobots(UnityEngine.SceneManagement.Scene scene)
    {
        GameObject enemiesObject = GameObject.Find(EnemiesObjectName);

        // Do not add more robots if we run the tool again.
        int expectedRobots = 1 + ExtraRobotPositions.Length;
        if (enemiesObject.GetComponentsInChildren<EnemyAI>().Length >= expectedRobots)
        {
            return;
        }

        var robotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RobotPrefabPath);
        foreach (Vector3 position in ExtraRobotPositions)
        {
            var robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab, scene);
            robot.transform.SetParent(enemiesObject.transform, true);
            robot.transform.position = position;
        }
    }
}
