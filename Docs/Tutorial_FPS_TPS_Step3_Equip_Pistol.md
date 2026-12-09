# Step 3 – Equip a Pistol (FPS and TPS)

**Goal:** At the end of this step the player holds a **pistol** in both views:

- **First person (FPS):** only the top of the pistol (the barrel) is visible in the bottom right corner of the screen, and there is a **crosshair** in the centre.
- **Third person (TPS):** the character holds the pistol in its right hand, with the **arm raised** and pointing forward. The arm goes up and down with the camera.

**What you will learn:**

- Why a shooter uses **two weapon models**: one for the first person view and one for the character.
- How to organise a weapon: an empty **parent** that we move, and a **Model** child that holds the 3D model.
- What the camera **Near Clip Plane** is, and why the FPS weapon needs a small one.
- How to make a **crosshair** with a **Screen Space - Overlay Canvas**, a **Canvas Scaler** and an **Image**.
- How to attach an object to a **bone** of a humanoid character.
- What **Inverse Kinematics (IK)** is, and how to move a hand with `OnAnimatorIK`.

---

## 1. The assets we use

The **GDTV Sharp Shooter Assets** are already in the project (see Step 2). In this step we use:

| Asset | Path |
|---|---|
| Pistol model | `GDTV Sharp Shooter Assets/Models/Kinetic Weapons/Pistol_02_Blue_Team.fbx` |
| Palette material | `GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette` |
| Crosshair image | `GDTV Sharp Shooter Assets/Images/Crosshair` (already imported as a **Sprite**) |

> Remember: we **use** these assets, but we never modify them. If we need to change a material, we copy it to `Assets/Materials` first.

---

## 2. One player, two weapons

Our player can switch between first and third person with **M**. The weapon must look good in both views, but the two views are very different:

- In **first person**, the body is hidden and the camera is at the eyes. The weapon must be **in front of the camera**, always in the same place of the screen, like in any FPS.
- In **third person**, we see the whole character. The weapon must be **in the character's hand**, and move with the arm.

Many shooters solve this with **two models of the same weapon**:

| Model | Parent | Visible |
|---|---|---|
| `PistolFPS` | `FirstPersonCamera` | Only in first person |
| `PistolTPS` | The right hand bone of the character | Only in third person (its shadow is always visible) |

The shooting logic (next steps) will not depend on the model: the bullets will come from the centre of the screen (the crosshair) in both views.

### The structure of a weapon

Both weapons have the same structure:

```
PistolFPS            ← empty object: the one we move and rotate to place the weapon
└── Model            ← empty object: turns the FBX so the barrel points forward (+Z)
    └── Pistol_02_Blue_Team   ← the FBX model
```

Why the two empty objects?

- The FBX model was made with the barrel pointing to **-X**. The **Model** object turns it (rotation Y = 90) so the barrel points to **+Z**, the forward direction in Unity. It also moves it so the **grip** is at the origin of the weapon.
- So the parent (`PistolFPS`) has a clean "forward": when we rotate it, we rotate the weapon around its grip, like a real hand.
- Later we will have more weapons (machine gun, sniper): each one will have the same structure, and we will just activate one parent or another.

---

## 3. First person: the pistol in front of the camera

1. In the Hierarchy, select **`FirstPersonCamera`** and create an empty child: **right click > Create Empty**. Name it **`PistolFPS`**.
   - **Position** `(0.2, -0.3, 0.5)`: to the right, low and in front of the camera. It is so low that only the top of the pistol (the slide and the barrel) is visible: the grip is below the screen, like in many FPS games.
   - **Rotation** `(-5, -8, 0)`: the barrel points a little up and to the left, towards the crosshair.
2. Inside `PistolFPS`, create another empty child: **`Model`**.
   - **Position** `(0, 0.05, 0.05)`, **Rotation** `(0, 90, 0)`.
3. Drag `Pistol_02_Blue_Team.fbx` from the Project window onto `Model`. Reset its Transform.
4. Drag the **Colour Palette** material onto the pistol.
5. Select the pistol model and, in its **Mesh Renderer**, set **Lighting > Cast Shadows** to **Off**. The FPS weapon is not where the character's hand is, so its shadow would float in the air (the shadow of the TPS weapon is enough).

Why is it a child of the **camera**? A child moves and rotates with its parent. The camera follows the head and turns with the mouse, so the pistol stays in the same place of the screen. The pistol is not a child of the body, because the body only turns left and right, not up and down.

> **Tip:** to place the weapon, enter **Play** mode, select `PistolFPS` and change its Position and Rotation while you look at the **Game** view. Then **copy** the Transform values (right click on the Transform > Copy), exit Play mode and **paste** them (Paste > Component Values): changes made in Play mode are lost when you stop.

### The Near Clip Plane

Look up and down in first person: part of the pistol may disappear. A camera only draws what is between two distances: the **Near Clip Plane** and the **Far Clip Plane**. Anything closer than the near plane is cut.

1. Select **`FirstPersonCamera`**.
2. In the **CinemachineCamera** component, open **Lens** and set **Near Clip Plane** to **`0.01`**. It can not be 0.

The third person camera keeps its value: it is far from the character.

---

## 4. The crosshair: an overlay canvas

The crosshair is a **UI** image in the centre of the screen.

1. **Right click in the Hierarchy > UI > Canvas.** Name it **`OverlayCanvas`**.
   - Unity may also create an **EventSystem**. It is used to click UI elements, like buttons. Our scene already has one (`UI_EventSystem`, from the Starter Assets), so delete the new one.
2. In the **Canvas** component, check that **Render Mode** is **Screen Space - Overlay**: the canvas is drawn on top of the game, always covering the whole screen.
3. In the **Canvas Scaler** component:
   - **UI Scale Mode:** `Scale With Screen Size` → the UI keeps the same size relative to the screen, at any resolution.
   - **Reference Resolution:** `1920 x 1080`.
   - **Match:** `0.5` (width and height count the same).
4. **Right click on `OverlayCanvas` > UI > Image.** Name it **`Crosshair`**.
   - **Rect Transform:** anchor in the **centre** (the default), **Pos X / Pos Y** `0`, **Width / Height** `40`.
   - **Image > Source Image:** drag the `Crosshair` sprite.
   - **Raycast Target:** off. The crosshair is only a picture: it does not need to receive clicks.

The crosshair is only visible in **first person** (section 7). In third person we see the character holding the pistol, and in a later step we will add a proper aim for that view.

---

## 5. Third person: the pistol in the hand

### Find the hand bone

The character is a **humanoid** model: inside `PlayerArmature > Skeleton` there is a hierarchy of **bones** (Hips, Spine, Chest...). When an animation plays, the bones move, and the mesh follows them.

If we make the pistol a **child of the right hand bone**, it moves with the hand in every animation.

1. Open `PlayerArmature > Skeleton > Hips > Spine > Chest > UpperChest > Right_Shoulder > Right_UpperArm > Right_LowerArm > Right_Hand`.
2. Create an empty child of **`Right_Hand`**: **`PistolTPS`**.
   - **Position** `(0.026, -0.038, 0.049)`, **Rotation** `(84.4, 209.8, 356.2)`.
3. Inside it, create the same **`Model`** child as in the FPS pistol (Position `(0, 0.05, 0.05)`, Rotation `(0, 90, 0)`), drag the pistol FBX into it and give it the **Colour Palette** material. Leave **Cast Shadows** on.

The rotation values look strange because the axes of a bone do not match the world axes: each bone has its own orientation. They are the values that put the grip **inside the fist** and the barrel **forward** when the arm is raised (next section). We found them by testing in Play mode.

Press Play and switch to third person: the pistol is in the hand, but the arm hangs down. The Starter Assets animations do not have an "aim" pose. We will raise the arm by code.

---

## 6. Raise the arm with Inverse Kinematics (IK)

### What is IK?

- **Forward Kinematics** (what animations do): we rotate the shoulder, then the elbow, then the wrist... and the hand ends up somewhere.
- **Inverse Kinematics (IK)**: we say **where the hand must be**, and Unity calculates how to bend the shoulder, the elbow and the wrist to get there.

Humanoid characters in Unity have IK built in. We only need two things:

1. **IK Pass** enabled in the layer of the **Animator Controller**.
2. A script with the method **`OnAnimatorIK`**, on the same object as the **Animator**.

### Enable IK Pass (in a copy of the controller)

The Animator of `PlayerArmature` uses `StarterAssetsThirdPerson.controller`, inside `Starter Assets`. We do not modify that package, so we use a copy:

1. Create the folder **`Assets/Animations`**.
2. Select `Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller` and press **Ctrl + D** to duplicate it. Move the copy to `Assets/Animations` and name it **`PlayerArmature`**.
3. Double click it to open the **Animator** window. In the **Layers** tab, click the **gear** icon of the **Base Layer** and enable **IK Pass**.
4. Select `PlayerArmature` in the Hierarchy and drag the new controller to the **Controller** field of its **Animator**.

### The WeaponArmIK script

Create `Assets/Scripts/Player/WeaponArmIK.cs` and add it to **`PlayerArmature`** (the object with the Animator). Drag **`PlayerCameraRoot`** to its **Aim Source** field.

```csharp
[RequireComponent(typeof(Animator))]
public class WeaponArmIK : MonoBehaviour
{
    [SerializeField] private Transform aimSource;      // PlayerCameraRoot
    [SerializeField] private float maxAimPitch = 60f;
    [Range(0f, 1f)]
    [SerializeField] private float weight = 1f;
    [SerializeField] private float armReach = 0.5f;
    [SerializeField] private float handSideOffset = 0.12f;
    [SerializeField] private Vector3 handRotationOffset = new Vector3(0f, 0f, -90f);

    private Animator animator;
    private Transform rightShoulder;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        // A humanoid Animator knows the bones by their role, whatever their names are.
        rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        Quaternion aimRotation = GetAimRotation();

        // The hand goes in front of the shoulder, in the aim direction.
        Vector3 handPosition = rightShoulder.position + aimRotation * new Vector3(handSideOffset, 0f, armReach);
        Quaternion handRotation = aimRotation * Quaternion.Euler(handRotationOffset);

        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, handPosition);
        animator.SetIKRotation(AvatarIKGoal.RightHand, handRotation);
    }

    private Quaternion GetAimRotation()
    {
        float pitch = 0f;
        if (aimSource != null)
        {
            // eulerAngles.x goes from 0 to 360: DeltaAngle turns it into -180..180.
            pitch = Mathf.DeltaAngle(0f, aimSource.eulerAngles.x);
            pitch = Mathf.Clamp(pitch, -maxAimPitch, maxAimPitch);
        }

        return Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);
    }
}
```

How it works:

1. **`OnAnimatorIK`** is called by the Animator every frame, **after** the animation is calculated and **before** it is applied. It is the right moment to change the pose.
2. **`GetAimRotation`** builds the aim direction: the **yaw** (left/right) of the body, and the **pitch** (up/down) of `PlayerCameraRoot`, which is the object the camera turns when you move the mouse. So when you look up, the arm goes up.
3. The **hand position** is in front of the shoulder: `armReach` meters forward and `handSideOffset` meters to the right. `aimRotation * vector` turns the vector to the aim direction.
4. The **hand rotation** is the aim rotation plus `handRotationOffset`. **Z = -90** turns the palm to the side, with the thumb up: the way we hold a pistol.
5. **`SetIKPositionWeight` / `SetIKRotationWeight`** say how much the IK wins against the animation: `0` = only the animation, `1` = only the IK. Try `0.5` in the Inspector during Play.

> The other parts of the body keep their animation: the character still walks, runs and jumps, but with the arm raised.

### Move the third person camera to the shoulder

With the camera right behind the character, the body hides the arm. Move it a bit more to the right shoulder:

1. Select **`ThirdPersonCamera`**.
2. In **CinemachineThirdPersonFollow**, set **Camera Side** to **`0.8`** (0 = left shoulder, 0.5 = centre, 1 = right shoulder).

This "over the shoulder" view is the classic view of third person shooters.

---

## 7. Show each weapon in its view: CameraModeSwitcher

`CameraModeSwitcher` (Step 1) already hides the body in first person (only its shadow is drawn). We use it for the weapons too:

- The **TPS pistol** is part of the character, so we add its renderer to **Body Renderers**: it is hidden with the body, and its shadow stays.
- The **FPS pistol** and the **crosshair** are the opposite: they must be visible **only** in first person. We add a new list, **First Person Only Objects**.

The changes in `CameraModeSwitcher.cs`:

```csharp
[Tooltip("Objects shown only in first person, like the first person weapon")]
[SerializeField] private GameObject[] firstPersonOnlyObjects;   // the FPS weapon and the crosshair
```

```csharp
private void SetBodyVisible(bool visible)
{
    isBodyVisible = visible;

    // ShadowsOnly: the body is invisible but still casts its shadow on the ground.
    ShadowCastingMode shadowMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
    foreach (Renderer bodyRenderer in bodyRenderers)
    {
        bodyRenderer.shadowCastingMode = shadowMode;
    }

    // The first person objects (the FPS weapon, the crosshair) are the opposite: only visible when the body is hidden.
    foreach (GameObject firstPersonObject in firstPersonOnlyObjects)
    {
        firstPersonObject.SetActive(!visible);
    }
}
```

`UpdateBodyVisibility` calls `SetBodyVisible` when the visibility changes, and `Start` calls `SetBodyVisible(true)` so everything starts in the right state.

Remember that the body is hidden only when the camera **arrives** at the eyes. So, during the camera blend, the player sees the TPS pistol in the hand, and the FPS pistol appears when the camera is at the eyes.

In the Inspector of `PlayerArmature > CameraModeSwitcher`:

1. **Body Renderers:** add the pistol model inside `PistolTPS`.
2. **First Person Only Objects:** add `PistolFPS` and `OverlayCanvas > Crosshair`.

---

## 8. Try it

Press **Play**:

- **First person:** the barrel of the pistol is in the bottom right corner and the crosshair in the centre. Look up and down: the pistol stays in the same place of the screen, and it is never cut.
- Press **M**: the crosshair disappears, the camera moves back and you see the character with the **arm raised**, holding the pistol. Move the mouse up and down: the arm follows. Walk, run and jump: the legs keep their animations.
- Press **M** again: when the camera reaches the eyes, the FPS pistol and the crosshair appear.

---

## Shortcut for the teacher: build it automatically

All the sections of this step can be done automatically with [`Assets/Scripts/Editor/Step3WeaponBuilder.cs`](../Assets/Scripts/Editor/Step3WeaponBuilder.cs):

**Tools > FPS TPS > Step 3 - Equip Pistol**

It creates both pistols, the `PlayerArmature` Animator Controller with IK Pass, the `WeaponArmIK` component, the crosshair canvas, and sets the camera values and the `CameraModeSwitcher` lists. It can be run again safely.

---

## Summary

| File / Object | Role |
|---|---|
| `FirstPersonCamera > PistolFPS` | Pistol in front of the camera, only visible in first person |
| `Right_Hand > PistolTPS` | Pistol in the character's hand, hidden with the body in first person |
| `OverlayCanvas > Crosshair` | Crosshair in the centre of the screen (only in first person) |
| `Assets/Animations/PlayerArmature.controller` | Copy of the Starter Assets controller, with **IK Pass** enabled |
| `Assets/Scripts/Player/WeaponArmIK.cs` | Raises the right arm with IK, aiming where the camera looks |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | Now also shows the FPS weapon and the crosshair only in first person |
| `Assets/Scripts/Editor/Step3WeaponBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** a shooter can use **one model per view**; a **child** follows its parent (the camera, or a bone); and **IK** lets us decide where a hand goes, while the Animator moves the rest of the body.
