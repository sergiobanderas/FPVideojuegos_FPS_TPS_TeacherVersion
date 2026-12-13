using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 11 tutorial:
/// - ImpactSparks: a small burst of sparks where a shot hits (a copy of a Simple FX effect, like the MuzzleFlash).
/// - RobotExplosion: fire, glowing rubble and smoke, with a camera shake (a copy of FX_Explosion_Rubble).
/// - BallExplosion: a small burst of fire for the enemy ball (the same explosion, small, only the fire).
/// - Our own URP materials for the effects (the Simple FX materials use the Built-in Standard shader).
/// - Connects them: Weapon (impact), HoveringRobot and EnemyBall (EnemyHealth death effect, EnemyProjectile hit effect).
/// It can be run again: it creates the prefabs and materials again.
/// Menu: Tools > FPS TPS > Step 11 - Add Hit Effects
/// </summary>
public static class Step11HitEffectsBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string SparksSourcePath = "Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small.prefab";
    private const string ExplosionSourcePath = "Assets/SimpleFX/Prefabs/FX_Explosion_Rubble.prefab";
    private const string SparksMaterialPath = "Assets/Materials/MuzzleFlash.mat";
    private const string FireMaterialPath = "Assets/Materials/ExplosionFire.mat";
    private const string SmokeMaterialPath = "Assets/Materials/ExplosionSmoke.mat";
    private const string EffectsFolder = "Assets/Prefabs/Effects/";
    private const string EnemyPrefabPath = "Assets/Prefabs/Enemies/HoveringRobot.prefab";
    private const string BallPrefabPath = "Assets/Prefabs/Enemies/EnemyBall.prefab";

    // Names of the three particle systems of FX_Explosion_Rubble: the root (rubble) and its two children.
    private const string FireName = "FX_Explosion_Fire";
    private const string SmokeName = "FX_Explosion_Smoke";

    [MenuItem("Tools/FPS TPS/Step 11 - Add Hit Effects")]
    public static void BuildStep11()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // 1. Materials.
        Material fireMaterial = CreateParticleMaterial(FireMaterialPath, Color.white * 1.5f); // HDR: it glows with Bloom. More looks white
        Material smokeMaterial = CreateParticleMaterial(SmokeMaterialPath, Color.white);      // not HDR: no glow

        // 2. Prefabs.
        GameObject sparks = CreateImpactSparks();
        GameObject robotExplosion = CreateExplosion("RobotExplosion", fireMaterial, smokeMaterial, 0.25f, true);
        GameObject ballExplosion = CreateExplosion("BallExplosion", fireMaterial, smokeMaterial, 0.06f, false);

        // 3. The robot explodes, and the ball bursts when it is shot or touches something.
        SetPrefabReference(EnemyPrefabPath, typeof(EnemyHealth), "deathEffect", robotExplosion);
        SetPrefabReference(BallPrefabPath, typeof(EnemyHealth), "deathEffect", ballExplosion);
        SetPrefabReference(BallPrefabPath, typeof(EnemyProjectile), "hitEffect", ballExplosion);

        // 4. The weapon of the player creates the sparks.
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Weapon weapon = Object.FindAnyObjectByType<ThirdPersonController>().GetComponent<Weapon>();
        var serializedWeapon = new SerializedObject(weapon);
        serializedWeapon.FindProperty("impactEffect").objectReferenceValue = sparks;
        serializedWeapon.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = robotExplosion;
        Debug.Log("Step 11 done: impact sparks and explosions added");
    }

    /// <summary>
    /// URP Particles/Unlit material. The particles multiply this color by their own color (Color over Lifetime):
    /// white keeps the colors of the effect, and white * 3 (HDR) makes them glow with the Bloom.
    /// </summary>
    private static Material CreateParticleMaterial(string path, Color color)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>
    /// ImpactSparks: the same Simple FX effect as the MuzzleFlash (Step 5), with other settings: the sparks jump out
    /// of the surface in a wide cone (+Z of the effect = the normal of the surface) and fall with gravity.
    /// </summary>
    private static GameObject CreateImpactSparks()
    {
        // Instantiate (not InstantiatePrefab): a plain copy, not linked to the Simple FX prefab.
        GameObject effect = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SparksSourcePath));
        effect.name = "ImpactSparks";

        var particles = effect.GetComponent<ParticleSystem>();
        var main = particles.main;
        main.startDelay = 0f;
        main.loop = false;
        main.playOnAwake = true;                                  // it starts when Weapon creates it
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;  // the Transform scale changes the whole effect
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = new ParticleSystem.MinMaxCurve(25f, 50f);  // scaled by 0.12: 3 to 6 m/s
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        main.gravityModifier = 1f;                                // the sparks fall

        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBurst(0, new ParticleSystem.Burst(0f, 20));

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 50f;
        shape.rotation = Vector3.zero;

        var particleRenderer = effect.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SparksMaterialPath);
        particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        effect.transform.localScale = Vector3.one * 0.12f;
        AddOneShotEffect(effect, 1f);
        return SavePrefab(effect, "ImpactSparks");
    }

    /// <summary>
    /// An explosion from FX_Explosion_Rubble: the root system throws rubble, the child FX_Explosion_Fire throws fire
    /// cubes and the child FX_Explosion_Smoke throws smoke cubes. scale makes it smaller (Scaling Mode: Hierarchy).
    /// The big one (robot) keeps the rubble and the smoke and shakes the camera; the small one (ball) is only fire.
    /// </summary>
    private static GameObject CreateExplosion(string effectName, Material fireMaterial, Material smokeMaterial, float scale, bool isBig)
    {
        GameObject effect = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionSourcePath));
        effect.name = effectName;

        foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>())
        {
            var main = particles.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.playOnAwake = true;
            main.loop = false;
            // The original waits 0.1 s (and the smoke 1 s): an explosion must start at once.
            main.startDelay = particles.name == SmokeName ? 0.1f : 0f;

            // Our own colors: the original fire starts almost white. Fire: orange, red, dark red. Smoke: dark grey.
            // Little green: the material multiplies by 1.5, and with no tonemapping each channel stops at 1,
            // so (1, 0.3, 0.05) is seen as (1, 0.45, 0.07), orange. With more green it would look yellow.
            var colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = particles.name == SmokeName
                ? MakeGradient(new Color(0.2f, 0.2f, 0.2f), new Color(0.45f, 0.45f, 0.45f), new Color(0.6f, 0.6f, 0.6f))
                : MakeGradient(new Color(1f, 0.3f, 0.05f), new Color(1f, 0.12f, 0f), new Color(0.4f, 0.02f, 0f));

            var particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = particles.name == SmokeName ? smokeMaterial : fireMaterial;
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // The root throws the rubble: hot pieces (fire material) that fly and fall. The original lives up to 15 s.
        var rubble = effect.GetComponent<ParticleSystem>();
        var rubbleMain = rubble.main;
        rubbleMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);

        var smoke = effect.transform.Find(SmokeName).GetComponent<ParticleSystem>();
        var smokeMain = smoke.main;
        smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);

        if (!isBig)
        {
            // Only the fire: no rubble (emission off) and no smoke (removed).
            var rubbleEmission = rubble.emission;
            rubbleEmission.enabled = false;
            Object.DestroyImmediate(smoke.gameObject);
        }

        effect.transform.localScale = Vector3.one * scale;

        CinemachineImpulseSource impulse = null;
        if (isBig)
        {
            impulse = effect.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseChannel = 1;
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Explosion;
            impulse.ImpulseDefinition.ImpulseDuration = 0.4f;
            // Dissipating: the shake is weaker the farther the camera is from the explosion. At 20 m it is gone.
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Dissipating;
            impulse.ImpulseDefinition.DissipationDistance = 20f;
            impulse.ImpulseDefinition.DissipationRate = 0.25f;
            impulse.DefaultVelocity = new Vector3(0f, -0.08f, 0f);
        }

        AddOneShotEffect(effect, isBig ? 3f : 1.5f, impulse);
        return SavePrefab(effect, effectName);
    }

    /// <summary>
    /// A gradient with three colors: at the start, in the middle and at the end of the life of each particle.
    /// </summary>
    private static Gradient MakeGradient(Color start, Color middle, Color end)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, 0.4f), new GradientColorKey(end, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }

    private static void AddOneShotEffect(GameObject effect, float lifeTime, CinemachineImpulseSource impulse = null)
    {
        var oneShot = effect.AddComponent<OneShotEffect>();
        var serializedEffect = new SerializedObject(oneShot);
        serializedEffect.FindProperty("lifeTime").floatValue = lifeTime;
        serializedEffect.FindProperty("impulseSource").objectReferenceValue = impulse;
        serializedEffect.ApplyModifiedProperties();
    }

    private static GameObject SavePrefab(GameObject effect, string effectName)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(effect, EffectsFolder + effectName + ".prefab");
        Object.DestroyImmediate(effect);
        return prefab;
    }

    /// <summary>
    /// Sets a reference field of a component on the root of a prefab.
    /// </summary>
    private static void SetPrefabReference(string prefabPath, System.Type componentType, string fieldName, Object value)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        var serializedComponent = new SerializedObject(root.GetComponent(componentType));
        serializedComponent.FindProperty(fieldName).objectReferenceValue = value;
        serializedComponent.ApplyModifiedProperties();
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
