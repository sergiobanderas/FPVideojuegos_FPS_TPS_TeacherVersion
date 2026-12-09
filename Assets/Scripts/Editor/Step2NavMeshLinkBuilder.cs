using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Editor tool for the extra section of Step 2: adds a cube platform that the player can jump on
/// (1 m high, more than the agent Step Height, so it is a separate NavMesh island), bakes the NavMesh
/// again and creates a NavMeshLink that connects the floor with the top of the cube.
/// Menu: Tools > FPS TPS > Step 2 Extra - Add Jump Platform with NavMeshLink
/// </summary>
public static class Step2NavMeshLinkBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string PlatformMaterialPath = "Assets/GDTV Sharp Shooter Assets/Textures & Materials/Custom/Gray.mat";

    private const string PlatformObjectName = "JumpPlatform";
    private const string LinkObjectName = "NavMeshLink_Platform";
    private const string NavMeshObjectName = "NavMesh";

    // The platform: 1 m high (the player jumps 1.2 m, the agent only climbs steps of 0.75 m).
    private static readonly Vector3 PlatformPosition = new Vector3(6f, 0.5f, 0f);
    private static readonly Vector3 PlatformSize = new Vector3(4f, 1f, 4f);

    // Approximate ends of the link (world positions), on the side of the platform that faces the player:
    // a point of the floor next to the platform, and a point on top of it.
    private static readonly Vector3 FloorPoint = new Vector3(3.2f, 0f, 0f);
    private static readonly Vector3 TopPoint = new Vector3(4.8f, 1f, 0f);

    // Max distance (m) to search for the closest NavMesh point to each end.
    private const float SnapDistance = 1f;

    [MenuItem("Tools/FPS TPS/Step 2 Extra - Add Jump Platform with NavMeshLink")]
    public static void BuildLink()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject navMeshObject = GameObject.Find(NavMeshObjectName);
        if (navMeshObject == null)
        {
            Debug.LogError("There is no NavMesh object. Run 'Step 2 - Add NavMesh and Enemy' first.");
            return;
        }

        // 1. The platform. The level geometry changed, so the NavMesh must be baked again.
        CreatePlatform();
        Step2EnemyBuilder.BakeNavMesh(navMeshObject.GetComponent<NavMeshSurface>());

        // 2. The link. Each end must be ON the NavMesh: snap both points to the closest NavMesh point.
        if (!TrySnapToNavMesh(FloorPoint, out Vector3 start) || !TrySnapToNavMesh(TopPoint, out Vector3 end))
        {
            Debug.LogError("Could not find the NavMesh next to the platform.");
            return;
        }

        NavMeshLink link = CreateOrUpdateLink(navMeshObject.transform, start, end);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Selection.activeGameObject = link.gameObject;
        Debug.Log($"Jump platform and NavMeshLink created from {start} (floor) to {end} (top of the platform).");
    }

    private static void CreatePlatform()
    {
        // Reuse the object if we run the tool again.
        GameObject platform = GameObject.Find(PlatformObjectName);
        if (platform == null)
        {
            // A primitive cube already has a MeshRenderer (used by the NavMesh bake) and a BoxCollider (to stand on it).
            platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = PlatformObjectName;
        }

        platform.transform.position = PlatformPosition;
        platform.transform.rotation = Quaternion.identity;
        platform.transform.localScale = PlatformSize;

        // We only use the material of the pack, we do not modify it.
        var material = AssetDatabase.LoadAssetAtPath<Material>(PlatformMaterialPath);
        if (material != null)
        {
            platform.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }

    private static NavMeshLink CreateOrUpdateLink(Transform parent, Vector3 start, Vector3 end)
    {
        GameObject linkObject = GameObject.Find(LinkObjectName);
        if (linkObject == null)
        {
            linkObject = new GameObject(LinkObjectName);
        }

        // Keep it under the NavMesh object, so the navigation objects stay together in the Hierarchy.
        linkObject.transform.SetParent(parent, true);

        // Put the object between the two ends, with no rotation, so the local points are easy to read.
        linkObject.transform.position = (start + end) * 0.5f;
        linkObject.transform.rotation = Quaternion.identity;

        NavMeshLink link = linkObject.GetComponent<NavMeshLink>();
        if (link == null)
        {
            link = linkObject.AddComponent<NavMeshLink>();
        }

        // The points of a NavMeshLink are local to its object.
        link.startPoint = linkObject.transform.InverseTransformPoint(start);
        link.endPoint = linkObject.transform.InverseTransformPoint(end);
        link.width = 0f;                 // From point to point.
        link.bidirectional = true;       // Up and down.
        link.agentTypeID = 0;            // Humanoid, like the NavMeshSurface and the robot.
        link.area = 0;                   // Walkable.
        link.costModifier = -1f;         // Negative = no cost override.
        link.autoUpdate = false;         // The link does not move during the game.
        link.UpdateLink();
        EditorUtility.SetDirty(link);
        return link;
    }

    private static bool TrySnapToNavMesh(Vector3 point, out Vector3 navMeshPoint)
    {
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, SnapDistance, NavMesh.AllAreas))
        {
            navMeshPoint = hit.position;
            return true;
        }

        navMeshPoint = point;
        return false;
    }
}
