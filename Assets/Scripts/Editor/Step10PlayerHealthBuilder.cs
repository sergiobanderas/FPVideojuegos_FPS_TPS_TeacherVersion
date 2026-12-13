using System.Collections.Generic;
using System.Linq;
using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 10 tutorial:
/// - Creates the glowing ball: material EnemyBall and prefab EnemyBall (EnemyProjectile).
/// - Adds EnemyAttack and a FirePoint to the HoveringRobot prefab, and makes it stop farther from the player.
/// - Adds PlayerHealth and a CinemachineImpulseSource to the player, and a CinemachineImpulseListener to both cameras.
/// - Creates the UI: the lives icons, the red damage flash and the Game Over panel with its Play Again button.
/// - Adds Level1 to the scene list of the build, so the button can load it again.
/// It can be run again: it removes what it created the last time first.
/// Menu: Tools > FPS TPS > Step 10 - Add Player Health and Enemy Attack
/// </summary>
public static class Step10PlayerHealthBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string EnemyPrefabPath = "Assets/Prefabs/Enemies/HoveringRobot.prefab";
    private const string BallPrefabPath = "Assets/Prefabs/Enemies/EnemyBall.prefab";
    private const string BallMaterialPath = "Assets/Materials/EnemyBall.mat";
    private const string LifeIconPath = "Assets/GDTV Sharp Shooter Assets/Images/Shield Icon.png";
    private const string CanvasName = "OverlayCanvas";
    private const string ProjectileLayerName = "EnemyProjectile";

    private const int StartingLives = 3;
    private const float EnemyStoppingDistance = 7f;
    private static readonly Color ButtonColor = new Color(1f, 0.72f, 0.3f);

    [MenuItem("Tools/FPS TPS/Step 10 - Add Player Health and Enemy Attack")]
    public static void BuildStep10()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // 1. The layer of the ball hitbox, the ball and the enemy prefab.
        int projectileLayer = SetupProjectileLayer();
        GameObject ballPrefab = CreateBallPrefab(CreateBallMaterial(), projectileLayer);
        SetupEnemyPrefab(ballPrefab, projectileLayer);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();

        // The shots of the player must hit the layer of the ball hitbox.
        var serializedWeapon = new SerializedObject(player.GetComponent<Weapon>());
        SerializedProperty hitLayers = serializedWeapon.FindProperty("hitLayers");
        hitLayers.intValue |= 1 << projectileLayer;
        serializedWeapon.ApplyModifiedProperties();

        // 2. Camera shake: the source on the player, a listener on each camera.
        CinemachineImpulseSource impulseSource = SetupImpulseSource(player.gameObject);
        foreach (CinemachineCamera cinemachineCamera in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include))
        {
            SetupImpulseListener(cinemachineCamera.gameObject);
        }

        // 3. PlayerHealth.
        if (!player.TryGetComponent(out PlayerHealth health))
        {
            health = player.gameObject.AddComponent<PlayerHealth>();
        }

        // 4. The UI.
        Transform canvas = GameObject.Find(CanvasName).transform;
        if (!canvas.TryGetComponent(out GraphicRaycaster _))
        {
            // The GraphicRaycaster finds the UI element under the mouse: without it, buttons can not be clicked.
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        Font font = canvas.GetComponentInChildren<Text>(true).font;
        Image damageFlash = CreateDamageFlash(canvas);
        CreateLivesDisplay(canvas, health, damageFlash);
        GameOverScreen gameOver = CreateGameOverPanel(canvas, font, player.GetComponent<StarterAssetsInputs>());

        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("startingLives").intValue = StartingLives;
        serializedHealth.FindProperty("impulseSource").objectReferenceValue = impulseSource;
        serializedHealth.FindProperty("gameOverScreen").objectReferenceValue = gameOver;
        SetArray(serializedHealth.FindProperty("disableOnDeath"), new Object[]
        {
            player,
            player.GetComponent<PlayerInput>(),
            player.GetComponent<CameraModeSwitcher>(),
            player.GetComponent<Weapon>(),
            player.GetComponent<WeaponInventory>(),
            player.GetComponent<WeaponZoom>(),
            player.GetComponent<PlayerCrouch>()
        });
        serializedHealth.ApplyModifiedProperties();

        AddSceneToBuild();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = health;
        Debug.Log("Step 10 done: player health and enemy attack added to " + ScenePath);
    }

    /// <summary>
    /// The EnemyProjectile layer (Project Settings > Tags and Layers), in the first free user layer if it does not exist.
    /// In the Layer Collision Matrix (Project Settings > Physics) it collides with no layer.
    /// </summary>
    private static int SetupProjectileLayer()
    {
        int layer = LayerMask.NameToLayer(ProjectileLayerName);
        if (layer == -1)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset"));
            SerializedProperty layers = tagManager.FindProperty("layers");
            // Layers 0 to 7 are Unity's built-in layers: the user layers start at 8.
            for (int i = 8; i < 32 && layer == -1; i++)
            {
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                {
                    layers.GetArrayElementAtIndex(i).stringValue = ProjectileLayerName;
                    layer = i;
                }
            }
            tagManager.ApplyModifiedProperties();
        }

        for (int i = 0; i < 32; i++)
        {
            Physics.IgnoreLayerCollision(layer, i, true);
        }

        return layer;
    }

    /// <summary>
    /// URP Lit material with a strong HDR emission: with the Bloom of the Global Volume, the ball glows.
    /// </summary>
    private static Material CreateBallMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(BallMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, BallMaterialPath);
        }

        material.SetColor("_BaseColor", new Color(1f, 0.35f, 0.1f));
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        // Intensity 1.5 in the color picker = multiply the color by 2^1.5 (about 2.8). More intensity looks white.
        material.SetColor("_EmissionColor", new Color(1f, 0.25f, 0f) * Mathf.Pow(2f, 1.5f));
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>
    /// EnemyBall: the root has the physics (Rigidbody, trigger SphereCollider, EnemyProjectile) and an EnemyHealth
    /// with 1 health; the Hitbox child is the collider the shots of the player hit; the Model child is the visible
    /// sphere, floating up and down with HoverMotion (Step 2).
    /// </summary>
    private static GameObject CreateBallPrefab(Material material, int projectileLayer)
    {
        var ball = new GameObject("EnemyBall");

        var rigidbody = ball.AddComponent<Rigidbody>();
        rigidbody.useGravity = false;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var sphereCollider = ball.AddComponent<SphereCollider>();
        sphereCollider.isTrigger = true;
        sphereCollider.radius = 0.2f;

        ball.AddComponent<EnemyProjectile>();

        // One shot destroys the ball.
        var health = ball.AddComponent<EnemyHealth>();
        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("startingHealth").intValue = 1;
        serializedHealth.ApplyModifiedProperties();

        // The raycast of the weapon ignores triggers, so the ball needs a normal collider too. It is on the
        // EnemyProjectile layer, which collides with nothing: it does not push or bounce, only the raycasts see it.
        var hitbox = new GameObject("Hitbox");
        hitbox.layer = projectileLayer;
        hitbox.transform.SetParent(ball.transform, false);
        hitbox.AddComponent<SphereCollider>().radius = 0.2f;

        GameObject model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        model.name = "Model";
        Object.DestroyImmediate(model.GetComponent<Collider>());
        model.transform.SetParent(ball.transform, false);
        model.transform.localScale = Vector3.one * 0.35f;
        var meshRenderer = model.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var hover = model.AddComponent<HoverMotion>();
        var serializedHover = new SerializedObject(hover);
        serializedHover.FindProperty("amplitude").floatValue = 0.08f;
        serializedHover.FindProperty("frequency").floatValue = 1.5f;
        serializedHover.ApplyModifiedProperties();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(ball, BallPrefabPath);
        Object.DestroyImmediate(ball);
        return prefab;
    }

    /// <summary>
    /// The robot stops farther from the player (to throw balls that can be dodged), gets a FirePoint in front
    /// of its model and the EnemyAttack script. Changing the prefab changes the three robots of the scene.
    /// </summary>
    private static void SetupEnemyPrefab(GameObject ballPrefab, int projectileLayer)
    {
        GameObject enemy = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);

        var serializedAI = new SerializedObject(enemy.GetComponent<EnemyAI>());
        serializedAI.FindProperty("chaseStoppingDistance").floatValue = EnemyStoppingDistance;
        serializedAI.ApplyModifiedProperties();

        // FirePoint is a child of the model, so it floats with it. 0.75 m in front: outside the robot's collider.
        Transform model = enemy.transform.Find("Model");
        Transform firePoint = model.Find("FirePoint");
        if (firePoint == null)
        {
            firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(model, false);
        }
        firePoint.localPosition = new Vector3(0f, 0f, 0.75f);

        if (!enemy.TryGetComponent(out EnemyAttack attack))
        {
            attack = enemy.AddComponent<EnemyAttack>();
        }

        var serializedAttack = new SerializedObject(attack);
        serializedAttack.FindProperty("projectilePrefab").objectReferenceValue = ballPrefab;
        serializedAttack.FindProperty("firePoint").objectReferenceValue = firePoint;
        serializedAttack.FindProperty("attackDistance").floatValue = EnemyStoppingDistance + 1f;
        serializedAttack.FindProperty("attackCooldown").floatValue = 1f;
        serializedAttack.FindProperty("sightBlockingLayers").intValue =
            Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "FirstPersonWeapon") & ~(1 << projectileLayer);
        serializedAttack.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(enemy, EnemyPrefabPath);
        PrefabUtility.UnloadPrefabContents(enemy);
    }

    /// <summary>
    /// The impulse source: an "Explosion" shape, a signal that goes back and forth and fades out: a short shake.
    /// Default Velocity is the direction and the strength (a small value: a small shake).
    /// </summary>
    private static CinemachineImpulseSource SetupImpulseSource(GameObject player)
    {
        if (!player.TryGetComponent(out CinemachineImpulseSource source))
        {
            source = player.AddComponent<CinemachineImpulseSource>();
        }

        source.ImpulseDefinition.ImpulseChannel = 1;
        source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Explosion;
        source.ImpulseDefinition.ImpulseDuration = 0.3f;
        // Uniform: all the listeners feel the same shake, at any distance.
        source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        source.DefaultVelocity = new Vector3(-0.06f, -0.06f, 0f);
        EditorUtility.SetDirty(source);
        return source;
    }

    /// <summary>
    /// The listener moves its camera with the impulse signal. Reaction Settings could add extra noise: not needed here.
    /// </summary>
    private static void SetupImpulseListener(GameObject cameraObject)
    {
        if (!cameraObject.TryGetComponent(out CinemachineImpulseListener listener))
        {
            listener = cameraObject.AddComponent<CinemachineImpulseListener>();
        }

        listener.ApplyAfter = CinemachineCore.Stage.Noise;
        listener.ChannelMask = 1;
        listener.Gain = 1f;
        listener.Use2DDistance = false;
        listener.UseCameraSpace = true;
        listener.ReactionSettings = new CinemachineImpulseListener.ImpulseReaction
        {
            m_SecondaryNoise = null,
            AmplitudeGain = 1f,
            FrequencyGain = 1f,
            Duration = 1f
        };
        EditorUtility.SetDirty(listener);
    }

    /// <summary>
    /// A red image over the whole screen, transparent at the start. It does not block the mouse (raycastTarget false).
    /// </summary>
    private static Image CreateDamageFlash(Transform canvas)
    {
        GameObject flash = CreateUIObject(canvas, "DamageFlash");
        // After ZoomVignette, under the crosshair and the rest of the UI.
        flash.transform.SetSiblingIndex(1);
        Stretch(flash.GetComponent<RectTransform>());

        var image = flash.AddComponent<Image>();
        image.color = new Color(1f, 0f, 0f, 0f);
        image.raycastTarget = false;
        return image;
    }

    /// <summary>
    /// LivesDisplay, at the bottom left: a Horizontal Layout Group with one icon per life.
    /// </summary>
    private static void CreateLivesDisplay(Transform canvas, PlayerHealth health, Image damageFlash)
    {
        GameObject display = CreateUIObject(canvas, "LivesDisplay");
        var rect = display.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(30f, 30f);

        var layout = display.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var fitter = display.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LifeIconPath);
        var icons = new List<Object>();
        for (int i = 0; i < StartingLives; i++)
        {
            GameObject icon = CreateUIObject(display.transform, "Life" + (i + 1));
            var image = icon.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var element = icon.AddComponent<LayoutElement>();
            element.preferredWidth = 56f;
            element.preferredHeight = 56f;
            icons.Add(image);
        }

        var livesDisplay = display.AddComponent<PlayerLivesDisplay>();
        var serializedDisplay = new SerializedObject(livesDisplay);
        serializedDisplay.FindProperty("playerHealth").objectReferenceValue = health;
        serializedDisplay.FindProperty("damageFlash").objectReferenceValue = damageFlash;
        SetArray(serializedDisplay.FindProperty("lifeIcons"), icons.ToArray());
        serializedDisplay.ApplyModifiedProperties();
    }

    /// <summary>
    /// GameOverPanel: a dark full screen panel (it blocks the clicks on the game), the "GAME OVER" title
    /// and the Play Again button. It is the last child of the canvas, so it is drawn on top of everything. Inactive.
    /// </summary>
    private static GameOverScreen CreateGameOverPanel(Transform canvas, Font font, StarterAssetsInputs inputs)
    {
        GameObject panel = CreateUIObject(canvas, "GameOverPanel");
        panel.transform.SetAsLastSibling();
        Stretch(panel.GetComponent<RectTransform>());
        panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        GameObject title = CreateUIObject(panel.transform, "Title");
        var titleRect = title.GetComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(900f, 140f);
        titleRect.anchoredPosition = new Vector2(0f, 90f);
        var titleText = title.AddComponent<Text>();
        titleText.font = font;
        titleText.text = "GAME OVER";
        titleText.fontSize = 110;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(1f, 0.25f, 0.2f);

        GameObject buttonObject = CreateUIObject(panel.transform, "PlayAgainButton");
        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(340f, 80f);
        buttonRect.anchoredPosition = new Vector2(0f, -70f);
        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = ButtonColor;
        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;

        GameObject label = CreateUIObject(buttonObject.transform, "Label");
        Stretch(label.GetComponent<RectTransform>());
        var labelText = label.AddComponent<Text>();
        labelText.font = font;
        labelText.text = "PLAY AGAIN";
        labelText.fontSize = 40;
        labelText.fontStyle = FontStyle.Bold;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.black;

        var gameOver = panel.AddComponent<GameOverScreen>();
        var serializedGameOver = new SerializedObject(gameOver);
        serializedGameOver.FindProperty("playerInputs").objectReferenceValue = inputs;
        serializedGameOver.ApplyModifiedProperties();

        // Like dragging the panel to the On Click list of the Button and choosing GameOverScreen > PlayAgain.
        UnityEventTools.AddPersistentListener(button.onClick, gameOver.PlayAgain);

        panel.SetActive(false);
        return gameOver;
    }

    /// <summary>
    /// SceneManager.LoadScene can only load scenes in the scene list of the build (File > Build Profiles).
    /// </summary>
    private static void AddSceneToBuild()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScenePath))
        {
            return;
        }

        // First in the list: index 0 is the scene that starts the game.
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>
    /// Creates a UI object (with a RectTransform) under the parent. If one with the same name exists, it is replaced.
    /// </summary>
    private static GameObject CreateUIObject(Transform parent, string objectName)
    {
        Transform old = parent.Find(objectName);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        var uiObject = new GameObject(objectName, typeof(RectTransform));
        uiObject.layer = parent.gameObject.layer;
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    // Anchors at the corners and offsets 0: the object always fills its parent.
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetArray(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
