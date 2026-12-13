using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 8 tutorial:
/// - Fills in the zoom values of the three weapons (Pistol, MachineGun, Sniper).
/// - Adds the ZoomVignette image (the sniper scope) to the overlay canvas, inactive.
/// - Adds WeaponZoom to the player and connects its references.
/// Menu: Tools > FPS TPS > Step 8 - Add Weapon Zoom
/// </summary>
public static class Step8WeaponZoomBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string WeaponDataFolder = "Assets/ScriptableObjects/Weapons/";
    private const string VignetteSpritePath = "Assets/GDTV Sharp Shooter Assets/Images/Zoom Vignette.png";
    private const string CanvasName = "OverlayCanvas";
    private const string VignetteName = "ZoomVignette";

    [MenuItem("Tools/FPS TPS/Step 8 - Add Weapon Zoom")]
    public static void BuildStep8()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Zoom values of each weapon: field of view, mouse sensitivity and scope.
        SetZoom("Pistol", 30f, 0.7f, false);
        SetZoom("MachineGun", 30f, 0.7f, false);
        SetZoom("Sniper", 10f, 0.3f, true);

        // 2. The scope image, full screen and inactive.
        GameObject vignette = CreateVignette();

        // 3. WeaponZoom on the player.
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        if (!player.TryGetComponent(out WeaponZoom zoom))
        {
            zoom = player.gameObject.AddComponent<WeaponZoom>();
        }

        var serializedZoom = new SerializedObject(zoom);
        serializedZoom.FindProperty("firstPersonCamera").objectReferenceValue = FindCinemachineCamera("FirstPersonCamera");
        serializedZoom.FindProperty("thirdPersonCamera").objectReferenceValue = FindCinemachineCamera("ThirdPersonCamera");
        serializedZoom.FindProperty("firstPersonWeaponCamera").objectReferenceValue =
            Camera.main.transform.Find("FirstPersonWeaponCamera").GetComponent<Camera>();
        serializedZoom.FindProperty("zoomVignette").objectReferenceValue = vignette;
        serializedZoom.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = zoom;
        Debug.Log("Step 8 done: weapon zoom added to " + ScenePath);
    }

    private static void SetZoom(string weaponName, float fieldOfView, float sensitivity, bool useScope)
    {
        var weapon = AssetDatabase.LoadAssetAtPath<WeaponSO>(WeaponDataFolder + weaponName + ".asset");
        var serializedWeapon = new SerializedObject(weapon);
        serializedWeapon.FindProperty("canZoom").boolValue = true;
        serializedWeapon.FindProperty("zoomFieldOfView").floatValue = fieldOfView;
        serializedWeapon.FindProperty("zoomSensitivity").floatValue = sensitivity;
        serializedWeapon.FindProperty("useScope").boolValue = useScope;
        serializedWeapon.ApplyModifiedProperties();
        EditorUtility.SetDirty(weapon);
    }

    /// <summary>
    /// OverlayCanvas > ZoomVignette: an Image stretched over the whole screen. It is the first child of the canvas,
    /// so it is drawn first and the crosshair (the scope reticle) is drawn on top of it.
    /// </summary>
    private static GameObject CreateVignette()
    {
        Transform canvas = GameObject.Find(CanvasName).transform;
        Transform old = canvas.Find(VignetteName);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        var vignette = new GameObject(VignetteName, typeof(RectTransform), typeof(Image));
        vignette.layer = canvas.gameObject.layer;
        vignette.transform.SetParent(canvas, false);
        vignette.transform.SetAsFirstSibling();

        // Anchors at the corners and offsets 0: the image always fills the screen.
        var rect = vignette.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = vignette.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VignetteSpritePath);
        image.raycastTarget = false;

        vignette.SetActive(false);
        return vignette;
    }

    private static CinemachineCamera FindCinemachineCamera(string cameraName)
    {
        foreach (CinemachineCamera cinemachineCamera in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include))
        {
            if (cinemachineCamera.name == cameraName)
            {
                return cinemachineCamera;
            }
        }

        return null;
    }
}
