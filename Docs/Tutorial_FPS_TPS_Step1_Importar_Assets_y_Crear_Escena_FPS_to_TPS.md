# Step 1 – Import the Starter Assets and Create a FPS ⇄ TPS Scene

**Goal:** At the end of this step we have a new scene, **Level1**, where the player can walk, run and jump, and can switch between **First Person** and **Third Person** view by pressing **M**. The camera moves **smoothly** from one view to the other.

**What you will learn:**

- How to import a package from the Unity Asset Store.
- What the Unity *Starter Assets* include and how their sample scenes are built.
- What **Cinemachine** is: virtual cameras, the **CinemachineBrain**, **Priority** and **Blends**.
- How to read a key with the **Input System** using an `InputAction` in a script.
- How to hide a character's body in first person while keeping its shadow.

---

## 1. Import the Starter Assets

We use the free Unity package **Starter Assets – First Person & Third Person Character Controllers**:
https://assetstore.unity.com/packages/3d/characters/first-person-third-person-character-controllers-196526

1. Open the link, log in with your Unity account and click **Add to My Assets**.
2. In Unity, open **Window > Package Manager**.
3. In the left panel, select **My Assets** and find *Starter Assets*.
4. Click **Download**, then **Import**.
5. In the import window, leave everything selected and click **Import**.
6. If Unity asks to install dependencies (**Input System**, **Cinemachine**) or to enable the new Input System, accept. If it asks to restart the Editor, do it.

When the import finishes, there is a new folder: **`Assets/Starter Assets`**.

### What is inside `Assets/Starter Assets`

```
Starter Assets/
├── Editor/                       # Editor tools of the package (do not touch)
├── Runtime/
│   ├── Common/                   # BasicRigidBodyPush: lets the player push objects
│   ├── FirstPersonController/
│   │   ├── Prefabs/              # PlayerCapsule, MainCamera, PlayerFollowCamera (FPS)
│   │   └── Scripts/              # FirstPersonController.cs
│   ├── ThirdPersonController/
│   │   ├── Character/            # Robot model, animations, materials, sounds
│   │   ├── Prefabs/              # PlayerArmature, MainCamera, PlayerFollowCamera (TPS)
│   │   └── Scripts/              # ThirdPersonController.cs
│   ├── InputSystem/              # StarterAssets.inputactions + StarterAssetsInputs.cs
│   └── Mobile/                   # Touch screen controls
└── Sample/
    ├── Environment/              # Boxes, ramps, stairs, walls... for the playground
    ├── FirstPersonController/Playground.unity   # FPS sample scene
    └── ThirdPersonController/Playground.unity   # TPS sample scene
```

> **Tip:** Do not modify the files inside `Starter Assets`. If you reimport or update the package, your changes would be overwritten. Our own scripts go in `Assets/Scripts`.

---

## 2. Explore the two sample scenes

Open both scenes and press **Play** in each one:

- `Assets/Starter Assets/Sample/FirstPersonController/Playground.unity`
- `Assets/Starter Assets/Sample/ThirdPersonController/Playground.unity`

Controls: **WASD** to move, **mouse** to look, **Space** to jump, **Left Shift** to sprint.

Look at the **Hierarchy** of each scene. Both have the same structure:

| Object | What it does |
|--------|--------------|
| `MainCamera` | The real Unity `Camera`. It has a **CinemachineBrain** component. |
| `PlayerFollowCamera` | A **Cinemachine Camera** (a *virtual camera*) that follows the player. |
| `PlayerCapsule` / `PlayerArmature` | The player: `CharacterController`, `PlayerInput`, `StarterAssetsInputs` and the controller script. |
| `PlayerCameraRoot` (child of the player) | An empty object the Cinemachine camera follows. The controller script rotates it with the mouse. |
| `Environment`, lights, probes... | The level. |

### What is Cinemachine?

Cinemachine is the Unity camera system. The idea is simple:

- There is **one real camera** (`MainCamera`) with a **CinemachineBrain**.
- There can be **many virtual cameras** (`CinemachineCamera` components). Each one describes *where* a camera should be and *what* it should look at. They do not render anything themselves.
- The **Brain** looks at all the virtual cameras and copies the position, rotation and lens of the **one with the highest Priority** onto the real camera.
- When the camera with the highest priority changes, the Brain does not jump: it **blends** (interpolates) from the old camera to the new one during a time we choose. **This is exactly the smooth transition we want.**

### Differences between the FPS and TPS samples

| | FPS sample | TPS sample |
|---|---|---|
| Player | `PlayerCapsule` (a capsule, no model) | `PlayerArmature` (robot with animations) |
| Controller script | `FirstPersonController` | `ThirdPersonController` |
| Body rotation | Always faces where the camera looks | Turns towards the direction it moves |
| `PlayerFollowCamera` | `Third Person Follow` with **Camera Distance = 0** (camera at the eyes) | `Third Person Follow` with **Camera Distance = 4** and a shoulder offset |

Notice that **both cameras use the same component** (`CinemachineThirdPersonFollow`). A first person camera is just a third person camera with distance 0.

---

## 3. Design: how do we mix FPS and TPS?

A first idea would be to put **both** controller scripts (`FirstPersonController` and `ThirdPersonController`) on the player and enable one or the other. This causes problems:

- Each script keeps its own private camera angles (yaw and pitch). When we switch, the new script does not know where the other one was looking, so the **camera jumps**.
- Both scripts move the same `CharacterController` and rotate the same `PlayerCameraRoot`.

So we choose a simpler design:

1. **One player:** `PlayerArmature` from the TPS sample, because it has a visible character with animations (we need it for third person).
2. **One movement script:** `ThirdPersonController`. It already rotates `PlayerCameraRoot` with the mouse, in world space, so the camera direction never jumps when we change view.
3. **Two Cinemachine cameras** following the same `PlayerCameraRoot`:
   - `FirstPersonCamera` → the `PlayerFollowCamera` prefab from the **FPS** sample.
   - `ThirdPersonCamera` → the `PlayerFollowCamera` from the **TPS** sample.
4. **Our own script, `CameraModeSwitcher`,** that, when we press **M**:
   - changes the **Priority** of the two cameras (the Brain blends smoothly),
   - changes some settings of the controller (look limits and speeds),
   - in first person, hides the body and makes it face the camera direction.

---

## 4. Create the Level1 scene

We start from a copy of the TPS sample scene, so we keep the environment, the lights and the player.

1. In the **Project** window, select `Assets/Starter Assets/Sample/ThirdPersonController/Playground.unity`.
2. Press **Ctrl + D** to duplicate it.
3. Drag the copy into the `Assets/Scenes` folder and rename it to **`Level1`**.
4. Double click `Level1` to open it.

---

## 5. Set up the Third Person camera

1. In the **Hierarchy**, select `PlayerFollowCamera`.
2. Rename it to **`ThirdPersonCamera`** (F2).

Look at its **Cinemachine Camera** component: **Tracking Target** is `PlayerCameraRoot`. And at its **Cinemachine Third Person Follow** component: **Shoulder Offset** `(1, 0, 0)`, **Camera Distance** `4`. That is what puts the camera behind the right shoulder.

---

## 6. Add the First Person camera

1. In the **Project** window, go to `Assets/Starter Assets/Runtime/FirstPersonController/Prefabs`.
2. Drag **`PlayerFollowCamera`** into the **Hierarchy**.
3. Rename it to **`FirstPersonCamera`**.
4. In its **Cinemachine Camera** component:
   - **Tracking Target:** drag `PlayerArmature > PlayerCameraRoot` here.
   - **Lens > Near Clip Plane:** `0.1` (so we do not see through walls when we are very close to them).
5. In its **Cinemachine Third Person Follow** component:
   - **Shoulder Offset:** `(0, 0.25, 0)`.

Why the shoulder offset? In the FPS sample, `PlayerCameraRoot` is at the eyes of the capsule. On the robot of the TPS sample it is at chest height (1.375 m), so we raise the camera 0.25 m to put it at the eyes.

---

## 7. Make the transition smooth

1. Select `MainCamera`.
2. In the **Cinemachine Brain** component, find **Default Blend**:
   - Style: **Ease In Out** (starts slow, speeds up, ends slow).
   - Time: **0.6** seconds.

From now on, every time the active camera changes, the Brain will take 0.6 seconds to move from one to the other.

> Try other styles (**Linear**, **Hard In**, **Cut**...) and times later to feel the difference.

---

## 8. The CameraModeSwitcher script

Create the folder `Assets/Scripts/Player` and inside it a new **MonoBehaviour Script** called **`CameraModeSwitcher`**.

The full script is in [`Assets/Scripts/Player/CameraModeSwitcher.cs`](../Assets/Scripts/Player/CameraModeSwitcher.cs). Let's see its important parts.

### 8.1 The camera modes

```csharp
public enum CameraMode
{
    FirstPerson,
    ThirdPerson
}
```

An `enum` gives names to a fixed list of options. It is clearer than using a `bool isFirstPerson` and lets us add more modes in the future.

### 8.2 References and settings in the Inspector

```csharp
[SerializeField] private ThirdPersonController playerController;
[SerializeField] private CinemachineCamera firstPersonCamera;
[SerializeField] private CinemachineCamera thirdPersonCamera;
[SerializeField] private Renderer[] bodyRenderers;
```

`[SerializeField] private` shows a private field in the Inspector. This way other scripts cannot change it by accident, but we can still assign it in the Editor.

Each mode has its own settings, grouped in a small `struct`:

```csharp
[System.Serializable]
public struct ModeSettings
{
    public float topClamp;     // how far down the camera can look
    public float bottomClamp;  // how far up the camera can look
    public float moveSpeed;
    public float sprintSpeed;
}
```

- In **first person** we can look almost straight up and down (±89°) and we walk faster (4 m/s), like in the FPS sample.
- In **third person** we use the values of the TPS sample (70° / -30°, 2 m/s).

### 8.3 Reading the M key with the Input System

```csharp
[SerializeField] private InputAction switchModeAction =
    new InputAction("SwitchMode", InputActionType.Button, "<Keyboard>/m");

private void OnEnable()  { switchModeAction.Enable(); }
private void OnDisable() { switchModeAction.Disable(); }
```

An `InputAction` declared in a script appears in the Inspector, where you can add more bindings (for example a gamepad button) without touching the code. The `"<Keyboard>/m"` string is the default binding: the **M** key.

Actions created this way are **disabled by default**, so we enable them in `OnEnable` and disable them in `OnDisable`.

In `Update` we check if the key was pressed **this frame**:

```csharp
if (switchModeAction.WasPressedThisFrame())
{
    ToggleMode();
}
```

### 8.4 Changing the camera: Priority

```csharp
private const int ActivePriority = 20;
private const int InactivePriority = 10;

public void SetMode(CameraMode mode)
{
    currentMode = mode;
    bool isFirstPerson = mode == CameraMode.FirstPerson;

    firstPersonCamera.Priority = isFirstPerson ? ActivePriority : InactivePriority;
    thirdPersonCamera.Priority = isFirstPerson ? InactivePriority : ActivePriority;

    ApplySettings(isFirstPerson ? firstPersonSettings : thirdPersonSettings);
}
```

This is the key of the whole step. We **do not move the camera ourselves**: we only say which virtual camera is more important. The **CinemachineBrain** notices the change and does the smooth blend we configured in section 7.

`condition ? a : b` is the *ternary operator*: if the condition is true it returns `a`, otherwise `b`.

`ApplySettings` copies the mode settings to the public fields of `ThirdPersonController` (`TopClamp`, `BottomClamp`, `MoveSpeed`, `SprintSpeed`).

### 8.5 In first person, the body faces the camera

`ThirdPersonController` turns the character towards the direction it moves. In a FPS we want the body to always look where the camera looks, so every frame we copy the horizontal angle (*yaw*) of `PlayerCameraRoot` to the player:

```csharp
private void FaceCameraDirection()
{
    float cameraYaw = playerController.CinemachineCameraTarget.transform.eulerAngles.y;
    transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
}
```

To make sure our rotation is applied **after** the one of `ThirdPersonController`, the class has this attribute:

```csharp
[DefaultExecutionOrder(100)]
public class CameraModeSwitcher : MonoBehaviour
```

Scripts run in order of their execution order (default is 0). With 100, our `Update` runs after the controller's `Update`.

### 8.6 Hide the body in first person (but keep the shadow)

If the camera is inside the robot's head, we would see the inside of the model. So in first person we hide the body:

```csharp
ShadowCastingMode shadowMode = isBodyVisible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
foreach (Renderer bodyRenderer in bodyRenderers)
{
    bodyRenderer.shadowCastingMode = shadowMode;
}
```

`ShadowCastingMode.ShadowsOnly` makes a renderer invisible but **it still casts its shadow**: when you look at the ground you see your own shadow, which feels more real.

We do not hide the body as soon as we press M. We wait until the camera is **close to the eyes** (less than `hideBodyDistance`, 0.5 m). This way, during the blend from third to first person, the player sees the camera fly towards the character's head:

```csharp
bool cameraIsAtEyes = Vector3.Distance(mainCamera.position, firstPersonCamera.transform.position) < hideBodyDistance;
bool shouldBeVisible = currentMode == CameraMode.ThirdPerson || !cameraIsAtEyes;
```

---

## 9. Add the script to the player

1. Select `PlayerArmature` in the **Hierarchy**.
2. Click **Add Component** and add **Camera Mode Switcher**.
   - **Player Controller** and **Body Renderers** are filled in automatically by the `Reset()` method of the script. If they are empty, drag `PlayerArmature` to *Player Controller*, and the `Armature_Mesh` object (inside `Geometry`) to *Body Renderers*.
3. Drag `FirstPersonCamera` to **First Person Camera**.
4. Drag `ThirdPersonCamera` to **Third Person Camera**.
5. **Start Mode:** `First Person`.
6. Save the scene (**Ctrl + S**).

Finally, add the scene to the build: **File > Build Profiles > Scene List > Add Open Scenes**.

---

## 10. Try it

Press **Play** in `Level1`:

- The game starts in **first person**. Move with **WASD**, look with the **mouse**, **Space** jumps, **Shift** sprints. Look down: you see your shadow.
- Press **M**: the camera moves back smoothly behind the robot's shoulder (**third person**). The robot is visible and turns towards where it walks.
- Press **M** again: the camera flies back into the head and the body disappears when it arrives.

Experiment in Play mode: change **Default Blend** on `MainCamera`, or the **Mode Settings** of `CameraModeSwitcher`, and see what happens.

---

## Shortcut for the teacher: build the scene automatically

Sections 4 to 9 can also be done automatically with the editor script [`Assets/Scripts/Editor/Level1SceneBuilder.cs`](../Assets/Scripts/Editor/Level1SceneBuilder.cs):

**Tools > FPS TPS > Create Level1 Scene**

It duplicates the TPS sample scene, adds and configures the cameras, sets the blend, adds `CameraModeSwitcher` to the player, saves `Assets/Scenes/Level1.unity` and adds it to the build scene list. Scripts inside a folder called `Editor` only run in the Unity Editor and are not included in the game build.

---

## Known limitations (we will fix them in later steps)

- In first person, if you walk sideways or backwards, the shadow shows the robot running forward: the robot only has a "run forward" animation. We will add strafe animations when we work on aiming.
- There is no weapon yet: that comes in the next steps.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Starter Assets/` | Imported Unity package: controllers, robot, sample scenes |
| `Assets/Scenes/Level1.unity` | Our scene, based on the TPS sample |
| `FirstPersonCamera` | Cinemachine camera at the eyes (from the FPS sample) |
| `ThirdPersonCamera` | Cinemachine camera behind the shoulder (from the TPS sample) |
| `MainCamera` → `CinemachineBrain` | Shows the camera with the highest priority and blends between them |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | Toggles the mode with **M** |
| `Assets/Scripts/Editor/Level1SceneBuilder.cs` | Builds the scene automatically (teacher shortcut) |

**Key idea:** with Cinemachine we never move the camera by hand. We create one virtual camera per point of view and change their **Priority**; the **Brain** does the smooth transition for us.
