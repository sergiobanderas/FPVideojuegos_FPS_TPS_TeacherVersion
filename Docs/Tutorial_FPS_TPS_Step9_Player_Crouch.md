# Step 9 – Player Crouch

**Goal:** At the end of this step the player **crouches** with **Left Ctrl**:

- Press **Left Ctrl** once to crouch, and press it again to stand up (a *toggle*, like in Fortnite).
- The character plays two new animations from **Mixamo**: **crouch idle** (not moving) and **crouch walk** (moving).
- The camera goes down, in first and in third person.
- The player is shorter, so it fits under low obstacles, and it walks slower (no sprint).
- The player **can not stand up under a low ceiling**.
- **Jumping** stands the player up first. Falling from a ledge also stands the player up.

**What you will learn:**

- How to download animations from **Mixamo** and import them in Unity as **Humanoid** animations.
- The **Animation** tab of a model: **Loop Time**, **Loop Pose** and **Root Transform** (*Bake Into Pose*).
- How to add a **parameter**, a **state** with a **Blend Tree** and **transitions** to an **Animator Controller**.
- How to change the **CharacterController** height (and its center) from code.
- How to check if there is room around the player with **`Physics.CheckCapsule`**.

The step has four parts:

1. Download the animations from Mixamo.
2. Import them in Unity.
3. The Animator Controller: parameter, Blend Tree and transitions.
4. The `PlayerCrouch` script.

---

## Part 1 – Download the animations from Mixamo

**Mixamo** ([mixamo.com](https://www.mixamo.com)) is a free Adobe website with hundreds of character animations made with motion capture. Our robot (`PlayerArmature`) is a **Humanoid** character, so it can use any Mixamo animation: Unity **retargets** the animation (it copies it from the Mixamo skeleton to our skeleton).

### 1. Sign in

1. Go to [mixamo.com](https://www.mixamo.com) and sign in with an **Adobe account** (free; create one if you do not have one).
2. The default character on the right is fine (**Y Bot**). We only want the animation, not the character.

### 2. Find the two animations

1. Click the **Animations** tab at the top left.
2. Search for **crouching idle** and choose **Crouching Idle**: the character crouches and does not move.
3. Search for **crouched walking** and choose **Crouched Walking**: the character walks forward crouched.

On the right you can change some sliders (*Overdrive* is the speed, *Character Arm-Space* opens or closes the arms). Leave the default values.

> **In Place:** some walk animations have an **In Place** checkbox: the character walks without moving forward. **Crouched Walking does not have it**, and that is fine: in Unity we will decide what to do with that forward motion (see step 5).

### 3. Download each animation

Click **Download** and choose:

| Setting | Value | Why |
|---|---|---|
| **Format** | FBX for Unity (.fbx) | The format Unity imports |
| **Skin** | **Without Skin** | We only want the animation, not the Y Bot model: the file is smaller |
| **Frames per Second** | 30 | Enough for a game |
| **Keyframe Reduction** | none | Keep all the keys of the motion capture |

Download both animations: you get `Crouching Idle.fbx` and `Crouched Walking.fbx`.

> **License:** Mixamo animations are free to use in your games and projects, also commercial ones. We put the two FBX files in our project, but they are not ours: you should not sell them or share them as an animation pack.

---

## Part 2 – Import the animations in Unity

### 4. Copy the files and set the Rig

1. In the **Project** window, create the folder `Assets/Mixamo`.
2. Drag the two `.fbx` files into it.
3. Select `Crouching Idle.fbx`. In the **Inspector**, open the **Rig** tab:
   - **Animation Type:** **Humanoid**.
   - **Avatar Definition:** **Create From This Model**.
   - Click **Apply**.
4. Do the same with `Crouched Walking.fbx`.

**Why Humanoid?** A *Humanoid* animation does not move bones by name. It moves "the left arm", "the right knee"... of a standard human skeleton (the **Avatar**). This is why an animation made for the Y Bot works on our robot: both have a humanoid Avatar.

### 5. The Animation tab

Select `Crouching Idle.fbx` and open the **Animation** tab. The list at the top has one clip, called `mixamo.com`.

1. Change its name to **`CrouchIdle`** (the name field below the list).
2. Check **Loop Time**: the animation starts again when it ends.
3. Check **Loop Pose**: Unity blends the last frame with the first one, so the loop has no jump.
4. **Root Transform Rotation:** check **Bake Into Pose**, *Based Upon* **Body Orientation**.
5. **Root Transform Position (Y):** check **Bake Into Pose**, *Based Upon* **Feet**.
6. **Root Transform Position (XZ):** check **Bake Into Pose**.
7. Click **Apply**.

Now `Crouched Walking.fbx`, the same way, with these changes:

1. The name is **`CrouchWalk`**.
2. **Root Transform Position (XZ):** **not** checked (see below).
3. Click **Apply**.

**What is the Root Transform?** The *root* is the point of the character that moves it through the world. A motion capture animation moves the root: the actor turns a bit, goes up and down, walks forward. *Bake Into Pose* means "this motion is part of the pose, do not move the character with it":

- **Rotation** and **Y** baked: the character does not turn or go up or down because of the animation.
- **XZ**: in the idle the actor moves a bit on the floor, so we bake it and the character stays still. In the walk the actor moves **forward**: if we baked it, the body would walk forward and jump back at the end of every loop. Not baked, the forward motion stays in the *root motion*.

**And where does the root motion go?** Nowhere: the `Animator` of `PlayerArmature` has **Apply Root Motion** off. The root motion is thrown away and the **CharacterController** moves the player (the `ThirdPersonController` script). The animation only moves the legs.

**The speed of the walk:** select the `CrouchWalk` clip and look at the preview at the bottom of the Inspector: the **Average Velocity** is about **1.25 m/s** (the length of the vector). If the player moves at that speed when it walks crouched, the feet do not slide on the floor. We use **1.25** in the Blend Tree and in the script.

---

## Part 3 – The Animator Controller

Open `Assets/Animations/PlayerArmature.controller` (double click): the **Animator** window. The **Base Layer** has the states of the Starter Assets: `Idle Walk Run Blend` (orange, the default state), `JumpStart`, `InAir` and `JumpLand`.

### 6. A new parameter

In the **Parameters** tab (top left), click **+ > Bool** and call it **`Crouch`**. The script will set it to true when the player crouches.

### 7. A state with a Blend Tree

`Idle Walk Run Blend` is a **Blend Tree**: one state that mixes animations (idle, walk, run) with a number, the `Speed` parameter that `ThirdPersonController` sets every frame. We do the same for the crouch:

1. Right click on an empty place of the grid: **Create State > From New Blend Tree**. Rename the state to **`Crouch Idle Walk`**.
2. With the state selected, in the Inspector: check **Speed > Multiplier > Parameter** and choose **`MotionSpeed`** (like the stand state: the animation goes slower if the gamepad stick is pushed only a bit).
   Check **Foot IK** too (see below).
3. Double click the state to open the Blend Tree. Select the **Blend Tree** node:
   - **Blend Type:** 1D. **Parameter:** **`Speed`**.
   - In **Motion**, click **+ > Add Motion Field** two times.
   - First field: the **`CrouchIdle`** clip. Second field: the **`CrouchWalk`** clip.
   - Uncheck **Automate Thresholds** and write the thresholds: **0** for `CrouchIdle` and **1.25** for `CrouchWalk`.
4. Click **Base Layer** at the top of the window to go back.

When `Speed` is 0 the robot plays the crouch idle; when it is 1.25 (the crouch walk speed) it plays the crouch walk; in between, a mix of both.

**Why Foot IK?** The Mixamo animation was made for the Y Bot, and its legs are not exactly like the legs of our robot. When Unity copies the animation to our skeleton (retargeting), the knees bend the same, but the feet do not end in the same place: in the crouch idle the right foot goes about 13 cm **into the floor**. With **Foot IK** on, the Animator uses IK (like the arms in Step 3) to put each foot where it is in the original animation, so the feet stay on the floor.

### 8. The transitions

1. Right click `Idle Walk Run Blend` > **Make Transition**, and click `Crouch Idle Walk`.
2. Select the arrow. In the Inspector:
   - Uncheck **Has Exit Time**: the transition happens at once, not when the animation ends.
   - **Settings > Transition Duration:** **0.2** (the time to blend from standing to crouched).
   - **Conditions:** click **+**, choose `Crouch` and **true**.
3. Make another transition from `Crouch Idle Walk` back to `Idle Walk Run Blend`, the same way, with the condition `Crouch` **false**.

We do not need transitions from the crouch to `JumpStart` or `InAir`: the script stands the player up before a jump or a fall, and `Idle Walk Run Blend` already has those transitions.

---

## Part 4 – The PlayerCrouch script

### 9. What PlayerCrouch does

Create `Assets/Scripts/Player/PlayerCrouch.cs`:

```csharp
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Crouch with Left Ctrl, like in Fortnite: press it once to crouch, and again to stand up.
///
/// When the player crouches:
/// - The Animator plays the crouch animations (Mixamo): the "Crouch" bool parameter of PlayerArmature.controller.
/// - The CharacterController gets shorter, so the player fits under low obstacles.
/// - The camera target (PlayerCameraRoot) goes down: the view is lower in first and third person.
/// - The player walks slower and can not sprint.
///
/// The player can not stand up under a low ceiling, and jumping or falling makes the player stand up.
/// The height and the camera change smoothly: crouchAmount goes from 0 (standing) to 1 (crouched).
/// </summary>
// Run before ThirdPersonController (order 0): the speed and the jump input are ready when it moves the player.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(CharacterController))]
public class PlayerCrouch : MonoBehaviour
{
    // Name of the bool parameter in the Animator Controller.
    private static readonly int CrouchParameter = Animator.StringToHash("Crouch");

    [Header("Crouch")]
    [Tooltip("Height (m) of the CharacterController when crouched. Standing, it is the height set in the CharacterController")]
    [SerializeField] private float crouchHeight = 1.4f;
    [Tooltip("Meters the camera goes down when crouched")]
    [SerializeField] private float cameraDrop = 0.4f;
    [Tooltip("Walk speed (m/s) when crouched. 1.25 is the speed of the CrouchWalk animation, so the feet do not slide")]
    [SerializeField] private float crouchMoveSpeed = 1.25f;
    [Tooltip("Seconds to crouch or stand up")]
    [SerializeField] private float crouchTime = 0.2f;

    [Header("Ceiling")]
    [Tooltip("Layers that can block the player when standing up. Uncheck 'Player' and 'FirstPersonWeapon'")]
    [SerializeField] private LayerMask ceilingLayers = ~0;

    [Header("Input")]
    [Tooltip("Action that toggles crouch")]
    [SerializeField] private InputAction crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");

    private CharacterController characterController;
    private ThirdPersonController playerController;
    private StarterAssetsInputs input;
    private Animator animator;
    private CameraModeSwitcher cameraModeSwitcher;
    private Transform cameraTarget;

    // Standing values, read at the start.
    private float standHeight;
    private float standCenterY;
    private float standCameraY;

    private bool isCrouching;
    private float crouchAmount;   // 0 = standing, 1 = crouched

    public bool IsCrouching => isCrouching;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<ThirdPersonController>();
        input = GetComponent<StarterAssetsInputs>();
        animator = GetComponent<Animator>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();
        cameraTarget = playerController.CinemachineCameraTarget.transform;

        standHeight = characterController.height;
        standCenterY = characterController.center.y;
        standCameraY = cameraTarget.localPosition.y;
    }

    private void OnEnable()
    {
        crouchAction.Enable();
    }

    private void OnDisable()
    {
        crouchAction.Disable();
    }

    private void Update()
    {
        if (crouchAction.WasPressedThisFrame())
        {
            if (isCrouching)
            {
                TryStandUp();
            }
            else if (playerController.Grounded)
            {
                SetCrouching(true);
            }
        }

        if (isCrouching)
        {
            HandleJumpAndFall();
        }

        // While crouched the player is slow, also after CameraModeSwitcher changes the speeds (key M).
        // It is set every frame, because pressing M sets the walk speeds of the new view again.
        if (isCrouching)
        {
            playerController.MoveSpeed = crouchMoveSpeed;
            playerController.SprintSpeed = crouchMoveSpeed;
        }

        // MoveTowards: crouchAmount reaches 0 or 1 in crouchTime seconds, so the change is smooth.
        crouchAmount = Mathf.MoveTowards(crouchAmount, isCrouching ? 1f : 0f, Time.deltaTime / crouchTime);
        ApplyHeight();
    }

    /// <summary>
    /// Jumping stands the player up (and then the jump happens). If the player can not stand up, there is no jump.
    /// Falling from a ledge also stands the player up.
    /// </summary>
    private void HandleJumpAndFall()
    {
        if (input.jump && !TryStandUp())
        {
            // The ThirdPersonController reads input.jump after this script: false = no jump.
            input.jump = false;
        }

        if (!playerController.Grounded)
        {
            SetCrouching(false);
        }
    }

    private bool TryStandUp()
    {
        if (IsCeilingAbove())
        {
            return false;
        }

        SetCrouching(false);
        return true;
    }

    private void SetCrouching(bool crouching)
    {
        isCrouching = crouching;
        animator.SetBool(CrouchParameter, crouching);

        if (!crouching)
        {
            // Back to the walk and sprint speeds of the current view (first or third person).
            cameraModeSwitcher.RefreshModeSettings();
        }
    }

    /// <summary>
    /// Is there room to stand up? A capsule as tall as the standing player: if it touches something, a ceiling is above.
    /// The bottom sphere starts a bit above the ground, so the floor does not count.
    /// </summary>
    private bool IsCeilingAbove()
    {
        float radius = characterController.radius * 0.9f;
        Vector3 bottom = transform.position + Vector3.up * (radius + 0.1f);
        Vector3 top = transform.position + Vector3.up * (standHeight - radius);
        return Physics.CheckCapsule(bottom, top, radius, ceilingLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Blends the height of the CharacterController and the camera target between standing and crouched.
    /// The center goes down with the height, so the feet stay on the ground.
    /// </summary>
    private void ApplyHeight()
    {
        float height = Mathf.Lerp(standHeight, crouchHeight, crouchAmount);
        characterController.height = height;
        characterController.center = new Vector3(0f, standCenterY - (standHeight - height) / 2f, 0f);

        Vector3 cameraPosition = cameraTarget.localPosition;
        cameraPosition.y = standCameraY - cameraDrop * crouchAmount;
        cameraTarget.localPosition = cameraPosition;
    }
}
```

### 10. The important ideas, one by one

**A toggle with an `InputAction` created in code.** Like the **M** key of `CameraModeSwitcher`, the action is a field with a default binding (`<Keyboard>/leftCtrl`), so we do not touch the Starter Assets input actions. `WasPressedThisFrame()` is true only in the frame the key goes down: one press, one change.

**`[DefaultExecutionOrder(-10)]`.** Unity calls `Update` of the scripts with a lower order first. `ThirdPersonController` has order 0, so our script runs **before** it in every frame: when it moves the player, the crouch speed is already set, and if we cancelled the jump (`input.jump = false`), it does not see the jump.

**The height of the CharacterController.** The capsule of the `CharacterController` is defined by `height` and `center` (the center is measured from the feet of the player, the `transform.position`). If we only made `height` smaller, the capsule would shrink towards its center and the feet would float above the floor. So the center goes down **half** of what the height goes down:

```
center.y = standCenterY - (standHeight - height) / 2
```

Standing: height 1.8, center 0.93. Crouched: height 1.4, center 0.73. The bottom of the capsule stays on the floor.

**Why 1.4 m?** Standing, the base of the head of the robot is at 1.6 m; in the Mixamo crouch it is at 1.2 m. With a 1.4 m capsule the head is still inside it, so the head does not go through a low ceiling. For the same reason the camera goes down **0.4 m** (`cameraDrop`).

**The camera goes down.** Both Cinemachine cameras follow `PlayerCameraRoot` (Step 1). If we move that object down, **both** views go down: we do not need to change the cameras.

**`crouchAmount`: one number from 0 to 1.** Like the zoom of Step 8, `Mathf.MoveTowards` moves it to 1 (crouched) or 0 (standing) in `crouchTime` seconds, and `Mathf.Lerp` uses it to blend the height and the camera. The Animator blends the animations by itself, with the 0.2 s transition.

**The speed.** `CameraModeSwitcher` sets `MoveSpeed` and `SprintSpeed` when the view changes (first person 4 m/s, third person 2 m/s). While crouched we set both to **1.25** every frame, so the player can not sprint and pressing **M** while crouched does not make it fast again. When the player stands up, `cameraModeSwitcher.RefreshModeSettings()` sets the speeds of the current view again. Add this method to `CameraModeSwitcher`, above `ApplySettings`:

```csharp
    /// <summary>
    /// Applies again the settings of the current mode. PlayerCrouch calls it when the player stands up,
    /// to get back the walk and sprint speeds.
    /// </summary>
    public void RefreshModeSettings()
    {
        ApplySettings(currentMode == CameraMode.FirstPerson ? firstPersonSettings : thirdPersonSettings);
    }
```

**Can I stand up? `Physics.CheckCapsule`.** It returns true if a capsule (two spheres and the cylinder between them) touches any collider. We test a capsule as tall as the **standing** player:

- The bottom sphere starts 0.1 m above the floor, so the floor does not count.
- The radius is a bit smaller than the radius of the player (90 %), so a wall next to the player does not count.
- **`ceilingLayers`** must not include the `Player` layer (the player's own collider!) and `FirstPersonWeapon`.
- `QueryTriggerInteraction.Ignore`: triggers (like the weapon pickups) do not block.

If the capsule touches something, `TryStandUp` returns false and the player stays crouched.

**Jump and fall.** The jump of the Starter Assets is the `jump` bool of `StarterAssetsInputs`. If it is true while crouched, we try to stand up: if we can, the player stands up and jumps in the same frame; if not, we set `jump` to false and there is no jump. If the player is not `Grounded` (it walked off a ledge), it stands up: the Animator goes back to `Idle Walk Run Blend`, which has the transition to `InAir`.

### 11. Set it up in the Inspector

1. Select `PlayerArmature` in the Hierarchy and click **Add Component > Player Crouch**.
2. **Ceiling Layers:** click the list and uncheck **Player** and **FirstPersonWeapon** (leave the others checked; *Ignore Raycast* can be unchecked too).
3. The other values are fine: **Crouch Height** 1.4, **Camera Drop** 0.4, **Crouch Move Speed** 1.25, **Crouch Time** 0.2.
4. Save the scene.

---

## 12. Try it

- **First person:** press **Left Ctrl**. The view goes down smoothly. Walk with **W**: the player is slow, and **Shift** does not sprint. Press **Left Ctrl** again: the view goes up and the speed is normal again.
- Press **M** for **third person**: the robot crouches, and when it walks it plays the crouch walk; when it stops, the crouch idle. The weapons still work: aim, shoot and zoom while crouched.
- Press **M** while crouched: the player is still crouched and slow.
- Crouched, press **Space**: the player stands up and jumps.
- **Low ceiling:** place a cube in the scene as a low roof (its bottom at about 1.5 m from the floor). Crouch, walk under it and press **Left Ctrl** or **Space**: the player can not stand up. Walk out and press **Left Ctrl**: now it stands up.

---

## Shortcut for the teacher: build it automatically

After you download the two FBX files to `Assets/Mixamo` (Part 1), all the other steps can be done automatically with [`Assets/Scripts/Editor/Step9CrouchBuilder.cs`](../Assets/Scripts/Editor/Step9CrouchBuilder.cs):

**Tools > FPS TPS > Step 9 - Add Player Crouch**

It sets the import settings of both FBX files (Rig **Humanoid**, and in the Animation tab the clip names, loop and root transform), adds the `Crouch` parameter, the `Crouch Idle Walk` Blend Tree state (with Foot IK) and its two transitions to `PlayerArmature.controller`, and adds `PlayerCrouch` to `PlayerArmature` with its values and the ceiling layers. It can be run again safely. Run it after the Step 8 tool.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Mixamo/Crouching Idle.fbx` | Mixamo animation, Humanoid, clip `CrouchIdle` (loop, root baked) |
| `Assets/Mixamo/Crouched Walking.fbx` | Mixamo animation, Humanoid, clip `CrouchWalk` (loop, forward motion not baked) |
| `Assets/Animations/PlayerArmature.controller` | `Crouch` bool parameter, `Crouch Idle Walk` Blend Tree on `Speed` (0 / 1.25, Foot IK) and the transitions with the stand state |
| `Assets/Scripts/Player/PlayerCrouch.cs` | Left Ctrl toggle: Animator parameter, shorter CharacterController, lower camera, slow speed, ceiling check, stand up to jump or when falling |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | `RefreshModeSettings()`: the speeds of the current view, when the player stands up |
| `Assets/Scripts/Editor/Step9CrouchBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** Mixamo animations work on any **Humanoid** character thanks to the **Avatar**; **Bake Into Pose** keeps the motion of the root inside the animation; a **Blend Tree** mixes animations with a number (`Speed`); **transitions** with a **bool** condition and no exit time change the state at once; the **CharacterController** gets shorter by changing `height` **and** `center`; and **`Physics.CheckCapsule`** tells us if there is room to stand up.
