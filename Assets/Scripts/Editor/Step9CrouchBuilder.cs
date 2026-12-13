using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool that does by code the same steps explained in the Step 9 tutorial:
/// - Sets the import settings of the two Mixamo animations (Humanoid rig, loop, root motion baked into the pose).
/// - Adds the "Crouch" parameter and the "Crouch Idle Walk" blend tree state to PlayerArmature.controller,
///   with the transitions to and from "Idle Walk Run Blend".
/// - Adds PlayerCrouch to the player.
/// It can be run again: it removes what it created the last time first.
/// Menu: Tools > FPS TPS > Step 9 - Add Player Crouch
/// </summary>
public static class Step9CrouchBuilder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string ControllerPath = "Assets/Animations/PlayerArmature.controller";
    private const string CrouchIdlePath = "Assets/Mixamo/Crouching Idle.fbx";
    private const string CrouchWalkPath = "Assets/Mixamo/Crouched Walking.fbx";

    private const string CrouchParameter = "Crouch";
    private const string CrouchStateName = "Crouch Idle Walk";
    private const string StandStateName = "Idle Walk Run Blend";

    // Speed (m/s) of the crouch walk animation: the blend tree threshold and the PlayerCrouch speed.
    private const float CrouchWalkSpeed = 1.25f;
    private const float TransitionTime = 0.2f;

    [MenuItem("Tools/FPS TPS/Step 9 - Add Player Crouch")]
    public static void BuildStep9()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // 1. Import settings of the Mixamo animations.
        SetupClip(CrouchIdlePath, "CrouchIdle", false);
        SetupClip(CrouchWalkPath, "CrouchWalk", true);

        // 2. Animator Controller: parameter, state and transitions.
        BuildAnimator();

        // 3. PlayerCrouch on the player.
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ThirdPersonController player = Object.FindAnyObjectByType<ThirdPersonController>();
        if (!player.TryGetComponent(out PlayerCrouch crouch))
        {
            crouch = player.gameObject.AddComponent<PlayerCrouch>();
        }

        var serializedCrouch = new SerializedObject(crouch);
        // The crouched head is 0.4 m lower than the standing head (1.6 m -> 1.2 m), and the capsule still covers it.
        serializedCrouch.FindProperty("crouchHeight").floatValue = 1.4f;
        serializedCrouch.FindProperty("cameraDrop").floatValue = 0.4f;
        serializedCrouch.FindProperty("crouchMoveSpeed").floatValue = CrouchWalkSpeed;
        // The ceiling check must ignore the player itself and the first person weapon.
        int ignoredLayers = LayerMask.GetMask("Player", "FirstPersonWeapon");
        serializedCrouch.FindProperty("ceilingLayers").intValue = Physics.DefaultRaycastLayers & ~ignoredLayers;
        serializedCrouch.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = crouch;
        Debug.Log("Step 9 done: player crouch added to " + ScenePath);
    }

    /// <summary>
    /// Rig and Animation tabs of a Mixamo FBX. The rig is Humanoid, the clip loops, and the root rotation and height
    /// are baked into the pose. The walk keeps its forward motion (Root XZ not baked): the Animator
    /// does not use root motion, so the CharacterController moves the player.
    /// </summary>
    private static void SetupClip(string path, string clipName, bool movesForward)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        // Rig tab: Humanoid, with its own Avatar.
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

        // Animation tab.
        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = clipName;
            clips[i].loopTime = true;
            clips[i].loopPose = true;
            clips[i].lockRootRotation = true;              // Root Transform Rotation: Bake Into Pose
            clips[i].keepOriginalOrientation = false;      // Based Upon: Body Orientation
            clips[i].lockRootHeightY = true;               // Root Transform Position (Y): Bake Into Pose
            clips[i].keepOriginalPositionY = false;
            clips[i].heightFromFeet = true;                // Based Upon: Feet
            clips[i].lockRootPositionXZ = !movesForward;   // Root Transform Position (XZ)
            clips[i].keepOriginalPositionXZ = false;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static void BuildAnimator()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        // Remove the parameter, state and blend tree of a previous run.
        if (controller.parameters.Any(p => p.name == CrouchParameter))
        {
            controller.RemoveParameter(controller.parameters.First(p => p.name == CrouchParameter));
        }

        AnimatorState standState = FindState(stateMachine, StandStateName);
        AnimatorState oldState = FindState(stateMachine, CrouchStateName);
        if (oldState != null)
        {
            foreach (AnimatorStateTransition transition in standState.transitions.Where(t => t.destinationState == oldState).ToArray())
            {
                standState.RemoveTransition(transition);
            }

            if (oldState.motion is BlendTree oldTree)
            {
                AssetDatabase.RemoveObjectFromAsset(oldTree);
            }

            stateMachine.RemoveState(oldState);
        }

        controller.AddParameter(CrouchParameter, AnimatorControllerParameterType.Bool);

        // Blend tree on Speed: 0 = crouch idle, CrouchWalkSpeed = crouch walk.
        var tree = new BlendTree
        {
            name = "Crouch Blend Tree",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false,
            hideFlags = HideFlags.HideInHierarchy
        };
        AssetDatabase.AddObjectToAsset(tree, controller);
        tree.AddChild(LoadClip(CrouchIdlePath), 0f);
        tree.AddChild(LoadClip(CrouchWalkPath), CrouchWalkSpeed);

        // Place the new state in the Animator window, below the stand state.
        Vector3 standPosition = stateMachine.states.First(s => s.state == standState).position;
        AnimatorState crouchState = stateMachine.AddState(CrouchStateName, standPosition + new Vector3(0f, 120f, 0f));
        crouchState.motion = tree;
        // Like the stand state: MotionSpeed (how much the stick is pushed) sets the animation speed.
        crouchState.speedParameterActive = true;
        crouchState.speedParameter = "MotionSpeed";
        // Foot IK: the feet go where they are in the original animation. The Mixamo skeleton has other
        // proportions, and without it the feet of the crouch idle go into the floor.
        crouchState.iKOnFeet = true;

        AddTransition(standState, crouchState, AnimatorConditionMode.If);
        AddTransition(crouchState, standState, AnimatorConditionMode.IfNot);

        EditorUtility.SetDirty(controller);
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;   // change at once, not at the end of the animation
        transition.duration = TransitionTime;
        transition.AddCondition(mode, 0f, CrouchParameter);
    }

    private static AnimatorState FindState(AnimatorStateMachine stateMachine, string stateName)
    {
        return stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
    }

    private static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
    }
}
