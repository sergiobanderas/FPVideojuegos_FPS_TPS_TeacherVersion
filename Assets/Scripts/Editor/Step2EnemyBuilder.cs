using StarterAssets;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 2 tutorial:
/// bakes a NavMesh for the whole Level1 scene, creates the HoveringRobot enemy prefab
/// (material with emission, NavMeshAgent, EnemyAI) and places one robot in the level.
/// Menu: Tools > FPS TPS > Step 2 - Add NavMesh and Enemy
/// </summary>
public static class Step2EnemyBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string NavMeshDataPath = "Assets/Scenes/Level1/NavMesh-Level1.asset";

    private const string RobotModelPath = "Assets/GDTV Sharp Shooter Assets/Models/Enemies/HoveringRobot02.fbx";
    private const string SourceMaterialPath = "Assets/GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette.mat";
    private const string RobotMaterialPath = "Assets/Materials/HoveringRobot.mat";
    private const string RobotPrefabPath = "Assets/Prefabs/Enemies/HoveringRobot.prefab";

    private const string VolumeProfilePath = "Assets/Settings/Level1VolumeProfile.asset";

    private const string NavMeshObjectName = "NavMesh";
    private const string VolumeObjectName = "Global Volume";
    private const string EnemiesObjectName = "Enemies";

    // Height (m) of the bottom of the robot above the ground.
    private const float HoverHeight = 0.5f;
    // Distance (m) in front of the player where the first robot is placed.
    private const float SpawnDistanceFromPlayer = 20f;

    [MenuItem("Tools/FPS TPS/Step 2 - Add NavMesh and Enemy")]
    public static void BuildStep2()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. NavMesh for the whole level.
        NavMeshSurface surface = CreateOrUpdateNavMeshSurface();
        BakeNavMesh(surface);

        // 2. Enemy material and prefab.
        Material robotMaterial = CreateRobotMaterial();
        GameObject robotPrefab = CreateRobotPrefab(robotMaterial);

        // 3. Bloom post-processing, so the emissive parts glow.
        SetUpBloom();

        // 4. Place one robot in the level.
        PlaceRobotInScene(robotPrefab, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = robotPrefab;
        Debug.Log("Step 2 done: NavMesh baked and HoveringRobot enemy added to " + ScenePath);
    }

    private static NavMeshSurface CreateOrUpdateNavMeshSurface()
    {
        GameObject navMeshObject = GameObject.Find(NavMeshObjectName);
        if (navMeshObject == null)
        {
            navMeshObject = new GameObject(NavMeshObjectName);
        }

        NavMeshSurface surface = navMeshObject.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = navMeshObject.AddComponent<NavMeshSurface>();
        }

        // Use every object of the scene, and their render meshes, to build the NavMesh.
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        return surface;
    }

    // Public so other builders (for example Step2NavMeshLinkBuilder) can bake again after changing the level.
    public static void BakeNavMesh(NavMeshSurface surface)
    {
        surface.BuildNavMesh();

        // BuildNavMesh creates the data in memory: save it as an asset next to the scene
        // (the same thing the "Bake" button of the NavMeshSurface does).
        EnsureFolder("Assets/Scenes", "Level1");
        AssetDatabase.DeleteAsset(NavMeshDataPath);
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshDataPath);
        EditorUtility.SetDirty(surface);
    }

    private static Material CreateRobotMaterial()
    {
        // Copy the palette material of the asset pack, so we never modify the original.
        EnsureFolder("Assets", "Materials");
        if (AssetDatabase.LoadAssetAtPath<Material>(RobotMaterialPath) == null)
        {
            AssetDatabase.CopyAsset(SourceMaterialPath, RobotMaterialPath);
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(RobotMaterialPath);

        // Emission: the emission map says which parts of the palette glow.
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.white * 2f);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreateRobotPrefab(Material robotMaterial)
    {
        var robotModel = AssetDatabase.LoadAssetAtPath<GameObject>(RobotModelPath);

        // Root: the object moved by the NavMeshAgent. It stays on the ground.
        var root = new GameObject("HoveringRobot");

        // Child: the visual model. It floats above the root.
        var model = (GameObject)PrefabUtility.InstantiatePrefab(robotModel);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        foreach (Renderer modelRenderer in renderers)
        {
            var materials = new Material[modelRenderer.sharedMaterials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = robotMaterial;
            }
            modelRenderer.sharedMaterials = materials;
        }

        // Measure the model and lift it so its bottom is HoverHeight above the ground.
        Bounds bounds = CalculateBounds(renderers);
        model.transform.localPosition = new Vector3(0f, HoverHeight - bounds.min.y, 0f);
        model.AddComponent<HoverMotion>();

        float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
        float totalHeight = HoverHeight + bounds.size.y;

        // NavMeshAgent: moves the robot over the NavMesh avoiding obstacles.
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = radius;
        agent.height = totalHeight;
        agent.baseOffset = 0f;
        agent.speed = 2f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;

        // Collider: needed later to be hit by bullets.
        var capsule = root.AddComponent<CapsuleCollider>();
        capsule.radius = radius;
        capsule.height = Mathf.Max(bounds.size.y, radius * 2f);
        capsule.center = new Vector3(0f, HoverHeight + bounds.extents.y, 0f);

        // The robot must not be part of the NavMesh when we bake it again.
        var modifier = root.AddComponent<NavMeshModifier>();
        modifier.ignoreFromBuild = true;

        root.AddComponent<EnemyAI>();

        // Crosses NavMeshLinks with a smooth arc instead of a straight line.
        root.AddComponent<AgentLinkMover>();

        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "Enemies");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RobotPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void SetUpBloom()
    {
        // A Volume Profile asset with a Bloom override.
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        if (!profile.TryGet(out Bloom bloom))
        {
            bloom = profile.Add<Bloom>();
            // Volume components are stored inside the profile asset.
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        bloom.threshold.Override(1f);
        bloom.intensity.Override(1f);
        EditorUtility.SetDirty(bloom);
        EditorUtility.SetDirty(profile);

        // A Global Volume in the scene that uses the profile.
        GameObject volumeObject = GameObject.Find(VolumeObjectName);
        if (volumeObject == null)
        {
            volumeObject = new GameObject(VolumeObjectName);
        }
        Volume volume = volumeObject.GetComponent<Volume>();
        if (volume == null)
        {
            volume = volumeObject.AddComponent<Volume>();
        }
        volume.isGlobal = true;
        volume.sharedProfile = profile;

        // The camera must have Post Processing enabled to show the Bloom.
        var brain = Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineBrain>();
        var cameraData = brain.GetComponent<UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(cameraData);
    }

    private static void PlaceRobotInScene(GameObject robotPrefab, UnityEngine.SceneManagement.Scene scene)
    {
        GameObject enemiesObject = GameObject.Find(EnemiesObjectName);
        if (enemiesObject == null)
        {
            enemiesObject = new GameObject(EnemiesObjectName);
        }

        // Do not add a second robot if we run the tool again.
        if (enemiesObject.GetComponentInChildren<EnemyAI>() != null)
        {
            return;
        }

        // Find a point of the NavMesh in front of the player.
        Transform player = Object.FindAnyObjectByType<ThirdPersonController>().transform;
        Vector3 wantedPosition = player.position + player.forward * SpawnDistanceFromPlayer;
        Vector3 spawnPosition = wantedPosition;
        if (NavMesh.SamplePosition(wantedPosition, out NavMeshHit hit, SpawnDistanceFromPlayer, NavMesh.AllAreas))
        {
            spawnPosition = hit.position;
        }

        var robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab, scene);
        robot.transform.SetParent(enemiesObject.transform, true);
        robot.transform.position = spawnPosition;
    }

    private static Bounds CalculateBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + folderName))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
