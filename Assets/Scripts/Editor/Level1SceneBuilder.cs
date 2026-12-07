using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool that builds the "Level1" scene automatically:
/// it does by code the same steps explained in the Step 1 tutorial.
/// Menu: Tools > FPS TPS > Create Level1 Scene
/// </summary>
public static class Level1SceneBuilder
{
    private const string SourceScenePath = "Assets/Starter Assets/Sample/ThirdPersonController/Playground.unity";
    private const string TargetScenePath = "Assets/Scenes/Level1.unity";
    private const string FirstPersonCameraPrefabPath = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/PlayerFollowCamera.prefab";

    // Duration in seconds of the smooth transition between cameras.
    private const float BlendTime = 0.6f;

    [MenuItem("Tools/FPS TPS/Create Level1 Scene")]
    public static void CreateLevel1Scene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScenePath) != null &&
            !EditorUtility.DisplayDialog("Create Level1 Scene", TargetScenePath + " already exists. Overwrite it?", "Overwrite", "Cancel"))
        {
            return;
        }

        // Let the user save the scene that is currently open before we close it.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // 1. Duplicate the Third Person sample scene (environment, lights, player, cameras).
        AssetDatabase.DeleteAsset(TargetScenePath);
        if (!AssetDatabase.CopyAsset(SourceScenePath, TargetScenePath))
        {
            Debug.LogError("Could not copy " + SourceScenePath + ". Is the Starter Assets package imported?");
            return;
        }

        var scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);

        // 2. Find the objects we need in the scene.
        var player = Object.FindAnyObjectByType<ThirdPersonController>();
        var brain = Object.FindAnyObjectByType<CinemachineBrain>();
        var thirdPersonCamera = Object.FindAnyObjectByType<CinemachineCamera>();
        Transform cameraTarget = player.CinemachineCameraTarget.transform;

        // 3. Rename the existing camera so its role is clear.
        thirdPersonCamera.gameObject.name = "ThirdPersonCamera";

        // 4. Add the First Person camera from the First Person sample.
        var firstPersonCameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirstPersonCameraPrefabPath);
        var firstPersonCameraObject = (GameObject)PrefabUtility.InstantiatePrefab(firstPersonCameraPrefab, scene);
        firstPersonCameraObject.name = "FirstPersonCamera";
        firstPersonCameraObject.transform.SetSiblingIndex(thirdPersonCamera.transform.GetSiblingIndex() + 1);

        var firstPersonCamera = firstPersonCameraObject.GetComponent<CinemachineCamera>();
        firstPersonCamera.Target.TrackingTarget = cameraTarget;
        // A smaller near plane avoids seeing through walls when the player is very close to them.
        firstPersonCamera.Lens.NearClipPlane = 0.1f;

        // PlayerCameraRoot is at chest height on this character: raise the camera to the eyes.
        var firstPersonFollow = firstPersonCameraObject.GetComponent<CinemachineThirdPersonFollow>();
        firstPersonFollow.ShoulderOffset = new Vector3(0f, 0.25f, 0f);

        // Changes made by code on prefab instances must be recorded, or they are lost on save.
        PrefabUtility.RecordPrefabInstancePropertyModifications(firstPersonCameraObject);
        PrefabUtility.RecordPrefabInstancePropertyModifications(firstPersonCamera);
        PrefabUtility.RecordPrefabInstancePropertyModifications(firstPersonFollow);

        // 5. Make the transition between cameras smooth.
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, BlendTime);
        PrefabUtility.RecordPrefabInstancePropertyModifications(brain);

        // 6. Add the CameraModeSwitcher to the player and connect its references.
        var switcher = player.gameObject.AddComponent<CameraModeSwitcher>();
        var serializedSwitcher = new SerializedObject(switcher);
        serializedSwitcher.FindProperty("playerController").objectReferenceValue = player;
        serializedSwitcher.FindProperty("firstPersonCamera").objectReferenceValue = firstPersonCamera;
        serializedSwitcher.FindProperty("thirdPersonCamera").objectReferenceValue = thirdPersonCamera;

        SkinnedMeshRenderer[] bodyRenderers = player.GetComponentsInChildren<SkinnedMeshRenderer>();
        SerializedProperty bodyRenderersProperty = serializedSwitcher.FindProperty("bodyRenderers");
        bodyRenderersProperty.arraySize = bodyRenderers.Length;
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            bodyRenderersProperty.GetArrayElementAtIndex(i).objectReferenceValue = bodyRenderers[i];
        }
        serializedSwitcher.ApplyModifiedPropertiesWithoutUndo();

        // 7. Save the scene and add it to the build profile scene list.
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddSceneToBuildSettings(TargetScenePath);

        Debug.Log("Level1 scene created at " + TargetScenePath + ". Press Play and use M to switch camera mode.");
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(buildScene => buildScene.path == scenePath))
        {
            return;
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
