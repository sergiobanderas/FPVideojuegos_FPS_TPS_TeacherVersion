using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 5 tutorial:
/// - Creates our own glowing material for the muzzle flash (URP Particles/Unlit, HDR colour).
/// - Makes a MuzzleFlash prefab from a copy of the Simple FX "FX_Fireworks_Yellow_Small" particle system,
///   tweaked to be small, fast and pointing forward. The Simple FX package itself is not modified.
/// - Places a MuzzleFlash on the Muzzle of each pistol (first and third person) and connects them to Weapon.
/// Menu: Tools > FPS TPS > Step 5 - Add Muzzle Flash
/// </summary>
public static class Step5MuzzleFlashBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string SourceEffectPath = "Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small.prefab";
    private const string MaterialPath = "Assets/Materials/MuzzleFlash.mat";
    private const string PrefabFolder = "Assets/Prefabs/Effects";
    private const string PrefabPath = PrefabFolder + "/MuzzleFlash.prefab";
    private const string MuzzleFlashName = "MuzzleFlash";
    private const string MuzzleName = "Muzzle";
    private const string FirstPersonWeaponName = "PistolFPS";
    private const string ThirdPersonWeaponName = "PistolTPS";

    // With Scaling Mode = Hierarchy the whole effect (size, speed, shape) is scaled by the Transform.
    private static readonly Vector3 EffectScale = Vector3.one * 0.05f;
    // The third person camera is about 4 m away: a bigger flash on the hand pistol, so it can be seen.
    private static readonly Vector3 ThirdPersonEffectScale = Vector3.one * 0.1f;
    private static readonly Color MaterialColor = Color.white * 3f;

    [MenuItem("Tools/FPS TPS/Step 5 - Add Muzzle Flash")]
    public static void BuildStep5()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SourceEffectPath) == null)
        {
            Debug.LogError("Simple FX - Cartoon Particles is not imported. Import it from the Asset Store first (" + SourceEffectPath + ").");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Our own material, so the Simple FX materials stay as they are.
        Material material = CreateMaterial();

        // 2. Our MuzzleFlash prefab.
        GameObject prefab = CreateMuzzleFlashPrefab(material);

        // 3. One muzzle flash on the Muzzle of each pistol, connected to Weapon.
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        ParticleSystem firstPersonFlash = PlaceOnMuzzle(prefab, FindChild(player.transform.root, FirstPersonWeaponName, true), EffectScale);
        ParticleSystem thirdPersonFlash = PlaceOnMuzzle(prefab, FindChild(player.transform, ThirdPersonWeaponName, false), ThirdPersonEffectScale);

        var serializedWeapon = new SerializedObject(player.GetComponent<Weapon>());
        serializedWeapon.FindProperty("firstPersonMuzzleFlash").objectReferenceValue = firstPersonFlash;
        serializedWeapon.FindProperty("thirdPersonMuzzleFlash").objectReferenceValue = thirdPersonFlash;
        serializedWeapon.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = prefab;
        Debug.Log("Step 5 done: MuzzleFlash prefab created and added to both pistols in " + ScenePath);
    }

    private static Material CreateMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        // HDR colour (values above 1): brighter than the Bloom threshold, so the particles glow.
        // The particle colour (Color over Lifetime) is multiplied by this colour.
        material.SetColor("_BaseColor", MaterialColor);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreateMuzzleFlashPrefab(Material material)
    {
        // Instantiate (not InstantiatePrefab): we get a plain copy, not linked to the Simple FX prefab.
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceEffectPath);
        GameObject effect = Object.Instantiate(source);
        effect.name = MuzzleFlashName;

        var particles = effect.GetComponent<ParticleSystem>();

        var main = particles.main;
        main.startDelay = 0f;                                    // the original waits 0.1 s: a flash must be instant
        main.scalingMode = ParticleSystemScalingMode.Hierarchy; // the Transform scale changes the whole effect
        main.startSpeed = 25f;                                   // fast and snappy
        main.startLifetime = 0.33f;
        main.playOnAwake = false;                                // Weapon plays it when we shoot
        main.simulationSpace = ParticleSystemSimulationSpace.Local; // the particles follow the pistol

        // Only one burst at the start: no particles over time.
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBurst(0, new ParticleSystem.Burst(0f, 30));

        // A cone shoots the particles forward (+Z of the effect = the direction of the barrel).
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.rotation = Vector3.zero;

        // From orange-yellow to bright yellow.
        var colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.6f, 0.1f), 0f), new GradientColorKey(new Color(1f, 0.95f, 0.4f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        colorOverLifetime.color = gradient;

        var particleRenderer = effect.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
        particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        effect.transform.localScale = EffectScale;

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Effects");
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(effect, PrefabPath);
        Object.DestroyImmediate(effect);
        return prefab;
    }

    private static ParticleSystem PlaceOnMuzzle(GameObject prefab, Transform weapon, Vector3 scale)
    {
        Transform muzzle = weapon.Find(MuzzleName);

        // Running the tool again replaces the old muzzle flash.
        Transform oldFlash = muzzle.Find(MuzzleFlashName);
        if (oldFlash != null)
        {
            Object.DestroyImmediate(oldFlash.gameObject);
        }

        var flash = (GameObject)PrefabUtility.InstantiatePrefab(prefab, muzzle);
        flash.transform.localPosition = Vector3.zero;
        flash.transform.localRotation = Quaternion.identity;
        flash.transform.localScale = scale;
        return flash.GetComponent<ParticleSystem>();
    }

    /// <summary>
    /// Finds a child by name at any depth. The first person pistol may be inactive, so we include inactive objects.
    /// </summary>
    private static Transform FindChild(Transform root, string childName, bool searchWholeScene)
    {
        if (searchWholeScene)
        {
            foreach (GameObject rootObject in root.gameObject.scene.GetRootGameObjects())
            {
                Transform found = FindChild(rootObject.transform, childName, false);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName)
            {
                return child;
            }
        }

        return null;
    }
}
