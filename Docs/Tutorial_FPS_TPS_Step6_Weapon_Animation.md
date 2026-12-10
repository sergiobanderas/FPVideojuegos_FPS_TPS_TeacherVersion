# Step 6 – Weapon Animation (Kickback) and Weapons Through Walls

**Goal:** At the end of this step the pistol **kicks back** with every shot (it moves back and its barrel turns up), in first and third person. In third person the character also moves the **arm**: it is bent while walking, and it stretches and kicks back when shooting. We also fix a problem: the weapon **went through walls** when the player stood next to one.

**What you will learn:**

- How to create your own **Animation Clips** by recording keyframes in the **Animation** window.
- How an **Animator Controller** uses states, and how to play a state from code with **`Animator.Play`**, without transitions.
- Why we animate an empty **parent object** instead of the weapon itself.
- How **URP Camera Stacking** (an **Overlay** camera) draws the first person weapon on top of the world.
- How to detect a wall with **`Physics.SphereCast`** and blend between two poses with **`Lerp`**, **`Slerp`** and **`MoveTowards`**.
- How to build an arm recoil and a relaxed pose by blending numbers from 0 to 1.

---

## Part 1 – The kickback animation

### 1. A parent object to animate: Kickback

An animation clip that moves a Transform writes **absolute** values in its local position and rotation. If we animated `PistolFPS` directly, the clip would need its exact position in front of the camera (`0.2, -0.3, 0.5`), and it could not be reused for `PistolTPS`, which has another position in the hand.

The trick: add an empty child at position `0` and rotation `0`, and put the models inside it. The clip moves this child from `0` to a small kick and back to `0`, so **the same clip works for both pistols**.

```
PistolFPS / PistolTPS     (keeps its position: in front of the camera, or in the hand)
 └ Kickback               (Animator. Starts at position 0, rotation 0: the clip moves it)
    ├ Model
    └ Muzzle              (the muzzle flash and the tracer move with the kick too)
```

For each pistol (`FirstPersonCamera > PistolFPS` and `Right_Hand > PistolTPS`):

1. Right click the pistol > **Create Empty** and name the new child **`Kickback`**. Check that its Position and Rotation are `0`.
2. Select `Model` and `Muzzle` and drag them onto `Kickback`.

### 2. The Animator Controller and the clips

1. Create the folder `Assets/Animations/Weapon`.
2. Inside it, **right click > Create > Animation > Animator Controller**. Name it **`Weapon`**.
3. **Right click > Create > Animation > Animation Clip** twice: **`Idle`** and **`Shoot`**.
4. Select `PistolFPS > Kickback`, **Add Component > Animator**, and drag `Weapon` to **Controller**. Do the same on `PistolTPS > Kickback`.
5. Open **Window > Animation > Animator** with `Kickback` selected, and drag `Idle` and then `Shoot` into the window. The first state you add is the **default state** (orange).

We do not create transitions between them. We will play `Shoot` from code, which is simpler than dealing with transitions and parameters.

> `Idle` is an empty clip. Each state has **Write Defaults** enabled, so when the Animator is in `Idle` (with no curves), `Kickback` goes back to its normal values: position `0`, rotation `0`.

### 3. Record the Shoot clip

1. Open **Window > Animation > Animation** and select `PistolFPS > Kickback` (you can see the pistol in the Game view in first person). In the clip drop-down, choose **`Shoot`**.
2. Click the **record** button (red circle).
3. In the Inspector, **right click Position > Add Key** and **right click Rotation > Add Key**: keys at time `0` with the rest values (all `0`).
4. Go to frame `3` (`0:03`, 0.05 s at 60 fps) and change Kickback: **Position** `(0, 0.01, -0.06)` (back and a bit up) and **Rotation** `(-12, 0, 0)` (a negative X rotation turns the barrel **up**). The keys are created automatically while recording.
5. Go to frame `18` (`0:18`, 0.3 s), select the keys of time `0`, copy them (**Ctrl+C**) and paste them there (**Ctrl+V**): the weapon goes back to rest.
6. Stop recording and press the **play** button of the Animation window to preview it.
7. Select the `Shoot` clip in the Project window and **uncheck Loop Time** in the Inspector. The kick must play once, not again and again.

The kick is very fast (0.05 s) and the return is slower (0.25 s): this is what makes it feel like a shot. You can make the whole animation faster or slower by selecting all the keys (**Ctrl+A**) and dragging the side bar.

### 4. Play it from Weapon

In `Weapon` we add a constant for the state name and one Animator reference for each pistol:

```csharp
// Name of the state in the Weapon Animator Controller. A const avoids typing the same string in many places.
private const string ShootStateName = "Shoot";
```

```csharp
[Tooltip("Animator (with the Weapon controller) on the Kickback object of the first person weapon")]
[SerializeField] private Animator firstPersonWeaponAnimator;
[Tooltip("Animator (with the Weapon controller) on the Kickback object of the third person weapon")]
[SerializeField] private Animator thirdPersonWeaponAnimator;
```

The method that plays it:

```csharp
private void PlayKickback()
{
    Animator weaponAnimator = IsFirstPersonWeaponVisible() ? firstPersonWeaponAnimator : thirdPersonWeaponAnimator;
    if (weaponAnimator == null)
    {
        return;
    }

    // Play(state, layer, normalizedTime): layer 0 is the Base Layer, and time 0 is the start of the clip.
    // Passing time 0 restarts the animation on every shot, even if the previous kickback has not finished.
    weaponAnimator.Play(ShootStateName, 0, 0f);
}
```

- If we only wrote `Play(ShootStateName)`, the second shot would do nothing: the Animator is already in the `Shoot` state, and it would not start again. With **normalized time `0`** (0 = start, 1 = end) every shot restarts the clip.
- After the clip ends, the Animator stays in `Shoot` on its last frame, which is the rest pose. That is why we do not need a transition back to `Idle`.

Three methods now need to know which pistol is visible, so we put that question in a small method:

```csharp
/// <summary>
/// The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
/// </summary>
private bool IsFirstPersonWeaponVisible()
{
    return firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy;
}
```

`GetActiveMuzzle` and `PlayMuzzleFlash` use it too. In `Shoot`, the kickback plays together with the muzzle flash, before the raycasts:

```csharp
// The muzzle flash and the kickback play on every shot, even when we shoot at the sky and hit nothing.
PlayMuzzleFlash();
PlayKickback();
```

Finally, select `PlayerArmature` and in **Weapon** drag `PistolFPS > Kickback` to **First Person Weapon Animator** and `PistolTPS > Kickback` to **Third Person Weapon Animator**.

---

## Part 2 – The weapon must not go through walls

Walk up to a wall: in first person the pistol goes into the wall, and in third person the pistol in the hand goes through it. The player's collider keeps the body out of the wall, but the weapon sticks out about half a metre in front of it.

### 5. First person: a camera only for the weapon

This is the classic solution of FPS games: the weapon is drawn by **another camera**, **on top** of the image of the world. Whatever is in front of the player, the weapon is always visible and complete.

URP calls this **Camera Stacking**: a **Base** camera draws the world, and **Overlay** cameras draw on top of its image.

**A layer for the weapon**

1. **Layers > Edit Layers** and name layer 9 **`FirstPersonWeapon`**.
2. Select `PistolFPS` and set its Layer to `FirstPersonWeapon`. Unity asks if you want to change the children too: **Yes, change children** (the model, Kickback, Muzzle and the MuzzleFlash).

**The Main Camera does not draw that layer**

3. Select the `Main Camera` and, in **Rendering > Culling Mask**, uncheck `FirstPersonWeapon`.

**The weapon camera**

4. Right click `Main Camera` > **Camera**, and name the new camera **`FirstPersonWeaponCamera`**. As a child of the Main Camera at position `0`, it always looks from the same place. Remove its **Audio Listener** if it has one (only one is allowed in the scene).
5. In its Camera component:
   - **Render Type:** `Overlay`.
   - **Rendering > Culling Mask:** only `FirstPersonWeapon`.
   - **Rendering > Post Processing:** checked (see below). **Shadows:** unchecked.
   - **Projection > Field of View:** `40`, the same as the **Lens** of `FirstPersonCamera`. If it is different, the weapon is drawn at another place than the tracer.
   - **Clipping Planes > Near:** `0.01`.
6. Select the `Main Camera`, find **Stack** and click **+** to add `FirstPersonWeaponCamera`.

The overlay camera clears the depth before drawing: the walls do not exist for it, so the weapon is always drawn complete on top.

> **Post Processing on the overlay camera:** in a camera stack, URP applies the post-processing (Bloom, tonemapping) at the end, with the last camera. If you uncheck it on `FirstPersonWeaponCamera`, the muzzle flash looks like flat white cubes, without glow.

Since the Main Camera does not see the `FirstPersonWeapon` layer, we also uncheck it in **Hit Layers** of `Weapon` (together with `Player`). The pistol has no colliders, but this way we are sure that the shots never hit our own weapon.

### 6. Third person: raise the weapon next to a wall

In third person the weapon is part of the world: the camera must see the character and its weapon in their real place. So we use another solution, very common in third person games: when there is a wall in front, the character **raises the weapon** and holds it close to the body.

We add it to `WeaponArmIK` (Step 3), which already places the hand with IK:

```csharp
[Header("Walls")]
[Tooltip("Layers that block the weapon. Uncheck 'Player', so our own body does not block it")]
[SerializeField] private LayerMask obstacleLayers = ~0;
[Tooltip("Length (m) of the weapon in front of the hand")]
[SerializeField] private float weaponLength = 0.35f;
[Tooltip("Distance (m) from the shoulder to the hand when the weapon is raised next to a wall")]
[SerializeField] private float raisedArmReach = 0.25f;
[Tooltip("Degrees the weapon turns up when it is raised next to a wall")]
[SerializeField] private float raisedPitch = -70f;
[Tooltip("How fast (per second) the weapon goes up and down: 1 / speed = seconds")]
[SerializeField] private float raiseSpeed = 6f;
```

```csharp
// 0 = weapon pointing forward, 1 = weapon raised (a wall is in front).
private float raisedAmount;
```

**Is there a wall?** A **sphere cast** is like a raycast, but it moves a small sphere along the ray: it is "thicker", so it does not miss the edge of a wall. We cast it from the shoulder, in the aim direction, as long as the arm plus the weapon:

```csharp
private void UpdateRaisedAmount(Quaternion aimRotation)
{
    Vector3 direction = aimRotation * Vector3.forward;
    float distance = armReach + weaponLength;
    bool isBlocked = Physics.SphereCast(rightShoulder.position, 0.05f, direction, out _, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

    // MoveTowards changes the value a little every frame, so the weapon goes up and down smoothly.
    float target = isBlocked ? 1f : 0f;
    raisedAmount = Mathf.MoveTowards(raisedAmount, target, raiseSpeed * Time.deltaTime);
}
```

- `out _` is a **discard**: `SphereCast` gives back a `RaycastHit`, but we only need to know if it hit something.
- `raisedAmount` does not jump from 0 to 1: `MoveTowards` moves it `raiseSpeed × deltaTime` every frame, so it takes about 0.17 s.

**Blend the two poses** in `OnAnimatorIK`:

```csharp
Quaternion aimRotation = GetAimRotation();
UpdateRaisedAmount(aimRotation);

// Next to a wall the weapon turns up and the hand gets closer to the shoulder, so the weapon does not go through the wall.
// Slerp (rotations) and Lerp (numbers) blend between the two poses: raisedAmount goes smoothly from 0 to 1.
aimRotation = Quaternion.Slerp(aimRotation, aimRotation * Quaternion.Euler(raisedPitch, 0f, 0f), raisedAmount);
float reach = Mathf.Lerp(armReach, raisedArmReach, raisedAmount);

// The hand goes in front of the shoulder, in the aim direction.
Vector3 handPosition = rightShoulder.position + aimRotation * new Vector3(handSideOffset, 0f, reach);
```

- `Mathf.Lerp(a, b, t)` gives `a` when `t = 0`, `b` when `t = 1`, and the values in between. `Quaternion.Slerp` does the same with rotations.
- Multiplying `aimRotation * Quaternion.Euler(-70, 0, 0)` turns the aim **70° up**, relative to where the player looks.

Select `PlayerArmature` and, in **Weapon Arm IK > Obstacle Layers**, uncheck `Player` and `FirstPersonWeapon`. If you forget `Player`, the sphere cast hits our own collider and the weapon is always raised.

---

## Part 3 – Third person: a relaxed arm, and recoil when shooting

Until now, in third person the character always walks with the arm stretched forward, like a robot. It looks more natural if:

- When the player is **not shooting**, the arm is **bent** (the hand closer to the body, a bit lower, and the weapon pointing a bit down).
- When the player **shoots**, the arm **stretches** quickly and each shot gives it a **recoil**: the hand goes back and the weapon turns up.
- If the player **keeps shooting**, the arm stays stretched. If not, after one second it bends again.

The first person view does not change: there the body is hidden, and the kickback animation of Part 1 is enough.

### 7. Three poses blended with numbers from 0 to 1

`WeaponArmIK` already places the hand with IK. We give it new settings in the Inspector:

```csharp
[Header("Relaxed Pose")]
[Tooltip("Distance (m) from the shoulder to the hand when the player is not shooting (arm bent)")]
[SerializeField] private float relaxedArmReach = 0.3f;
[Tooltip("Height (m) of the hand in the relaxed pose: negative = lower than the shoulder line")]
[SerializeField] private float relaxedHandHeight = -0.12f;
[Tooltip("Degrees the weapon points down in the relaxed pose")]
[SerializeField] private float relaxedPitch = 25f;
[Tooltip("Seconds the arm stays stretched after the last shot")]
[SerializeField] private float aimHoldTime = 1f;
[Tooltip("How fast (per second) the arm stretches and bends: 1 / speed = seconds")]
[SerializeField] private float aimSpeed = 8f;

[Header("Recoil")]
[Tooltip("Distance (m) the hand moves back with each shot")]
[SerializeField] private float recoilDistance = 0.08f;
[Tooltip("Degrees the weapon turns up with each shot (negative = up)")]
[SerializeField] private float recoilPitch = -15f;
[Tooltip("How fast (per second) the arm comes back after the recoil: 1 / speed = seconds")]
[SerializeField] private float recoilRecoverSpeed = 5f;

```

And three numbers from 0 to 1 that tell how much of each pose we use:

```csharp
// Each value goes from 0 to 1 and tells how much of each pose we use.
private float aimAmount;     // 0 = relaxed, 1 = aiming (arm stretched)
private float recoilAmount;  // 1 just after a shot, then back to 0
private float raisedAmount;  // 0 = weapon pointing forward, 1 = weapon raised (a wall is in front)

private float lastShotTime = Mathf.NegativeInfinity;

```

`Mathf.NegativeInfinity` means "we never shot", so the arm starts relaxed.

**Weapon tells the arm when we shoot.** We add a public method to `WeaponArmIK`:

```csharp
/// <summary>
/// Called by Weapon on every shot: the arm stretches (if it was relaxed) and kicks back.
/// </summary>
public void OnShoot()
{
    lastShotTime = Time.time;
    recoilAmount = 1f;
}

```

In `Weapon` we add a reference to it (drag `PlayerArmature` itself to the **Arm IK** field):

```csharp
[Tooltip("Arm IK of the character: in third person the arm stretches and kicks back when we shoot")]
[SerializeField] private WeaponArmIK armIK;

```

And we call it in `Shoot`, together with the muzzle flash and the kickback:

```csharp
PlayMuzzleFlash();
PlayKickback();

// The arm IK only changes what we see in third person (in first person the body is hidden).
if (armIK != null)
{
    armIK.OnShoot();
}

```

**The numbers move towards their targets** every frame:

```csharp
private void UpdateAimAndRecoil()
{
    bool isAiming = Time.time - lastShotTime < aimHoldTime;
    aimAmount = Mathf.MoveTowards(aimAmount, isAiming ? 1f : 0f, aimSpeed * Time.deltaTime);

    recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, recoilRecoverSpeed * Time.deltaTime);
}

```

- `aimAmount` goes to 1 while the last shot was less than `aimHoldTime` (1 s) ago. Every new shot updates `lastShotTime`, so if you keep shooting the arm never bends.
- `recoilAmount` is set to 1 by `OnShoot` and goes back to 0 in 0.2 s (`1 / recoilRecoverSpeed`): a fast kick and a smooth return.

**`OnAnimatorIK` blends the poses**, step by step:

```csharp
private void OnAnimatorIK(int layerIndex)
{
    Quaternion aimRotation = GetAimRotation();
    UpdateAimAndRecoil();
    UpdateRaisedAmount(aimRotation);

    // 1. From relaxed to aiming. Lerp (numbers) blends two values: aimAmount 0 gives the first one, 1 gives the second one.
    float reach = Mathf.Lerp(relaxedArmReach, armReach, aimAmount);
    float height = Mathf.Lerp(relaxedHandHeight, 0f, aimAmount);
    float pitch = Mathf.Lerp(relaxedPitch, 0f, aimAmount);

    // 2. Recoil: the hand goes back and the weapon turns up. recoilAmount goes back to 0, and the arm with it.
    reach -= recoilDistance * recoilAmount;
    pitch += recoilPitch * recoilAmount;
    Quaternion poseRotation = aimRotation * Quaternion.Euler(pitch, 0f, 0f);

    // 3. Next to a wall the weapon turns up and the hand gets closer to the shoulder, so the weapon does not go through the wall.
    // Slerp does the same as Lerp, with rotations.
    poseRotation = Quaternion.Slerp(poseRotation, aimRotation * Quaternion.Euler(raisedPitch, 0f, 0f), raisedAmount);
    reach = Mathf.Lerp(reach, raisedArmReach, raisedAmount);
    height = Mathf.Lerp(height, 0f, raisedAmount);

    // The hand goes in front of the shoulder, in the direction of the pose.
    Vector3 handPosition = rightShoulder.position + poseRotation * new Vector3(handSideOffset, height, reach);
    Quaternion handRotation = poseRotation * Quaternion.Euler(handRotationOffset);

    animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
    animator.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
    animator.SetIKPosition(AvatarIKGoal.RightHand, handPosition);
    animator.SetIKRotation(AvatarIKGoal.RightHand, handRotation);
}

```

1. **Relaxed → aiming:** `Lerp` mixes the relaxed values (reach 0.3 m, hand 12 cm lower, weapon 25° down) with the aiming values (reach 0.5 m, height 0, pitch 0).
2. **Recoil:** we subtract a bit of reach (the hand goes back 8 cm) and add a bit of pitch (the weapon turns 15° up), multiplied by `recoilAmount`. When `recoilAmount` returns to 0, the arm returns too.
3. **Walls:** the raised pose of Part 2 has the last word, so near a wall the weapon is always raised.

> Each pose is just a few numbers (reach, height, pitch), and `Lerp` mixes them. This is a simple and powerful idea: you can add more poses (crouching, reloading...) in the same way.

Select `PlayerArmature` and try other values in **Relaxed Pose** and **Recoil** while playing.

---

## 8. Try it

Press **Play**:

- **First person:** shoot. The pistol kicks back with every shot, together with the muzzle flash. Click fast: every shot restarts the kick.
- Walk up to a wall: the pistol is always complete, it never goes into the wall.
- Press **M** for **third person** and walk: the arm is bent and the pistol a bit lower.
- Shoot: the arm stretches and kicks back with every shot, together with the pistol. Keep shooting: the arm stays stretched. Stop: after one second it bends again.
- Walk up to a wall: the character raises the pistol, and lowers it again when you move away.

**Tip:** open the **Animator** window, select `PistolFPS > Kickback` while playing, and shoot: you can see the `Shoot` state restart with every shot.

---

## Shortcut for the teacher: build it automatically

All the steps can be done automatically with [`Assets/Scripts/Editor/Step6WeaponAnimationBuilder.cs`](../Assets/Scripts/Editor/Step6WeaponAnimationBuilder.cs):

**Tools > FPS TPS > Step 6 - Add Weapon Animation**

It creates the `Weapon` controller with the `Idle` and `Shoot` clips, adds `Kickback` (with its Animator) to both pistols, names layer 9 `FirstPersonWeapon`, sets up the `FirstPersonWeaponCamera` overlay camera and the Main Camera stack, sets the layers of `Weapon` and `WeaponArmIK`, and connects `WeaponArmIK` to `Weapon` (arm recoil). It can be run again safely.

> Run it after the tools of Steps 3, 4 and 5: they look for `Muzzle` directly under each pistol, and after Step 6 it is inside `Kickback`.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Animations/Weapon/Weapon.controller` | Animator Controller with the `Idle` (default) and `Shoot` states, no transitions |
| `Assets/Animations/Weapon/Idle.anim`, `Shoot.anim` | Empty rest clip, and the kickback clip (0.05 s back and up, 0.25 s return) |
| `PistolFPS > Kickback`, `PistolTPS > Kickback` | Animated parent of the model and the muzzle (Animator with the `Weapon` controller) |
| `Assets/Scripts/Weapons/Weapon.cs` | `PlayKickback()` plays `Shoot` from the start with `Animator.Play(state, 0, 0f)` |
| Layer 9 `FirstPersonWeapon` | Layer of the first person weapon: the Main Camera does not draw it |
| `Main Camera > FirstPersonWeaponCamera` | URP Overlay camera in the Main Camera stack: draws the weapon on top of the world |
| `Assets/Scripts/Player/WeaponArmIK.cs` | Third person: relaxed arm when not shooting, stretched arm and recoil when shooting (`OnShoot`), and raised weapon when a sphere cast finds a wall in front |
| `Assets/Scripts/Editor/Step6WeaponAnimationBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** an **Animation Clip** records keyframes; animating an empty **parent** at position 0 lets one clip work for many objects; **`Animator.Play(state, 0, 0f)`** restarts a state from code without transitions; an **Overlay camera** draws the first person weapon on top of everything; and in third person, a **sphere cast** plus **`Lerp`/`Slerp`** raises the weapon smoothly next to walls, and the same blending gives the arm its relaxed pose and its recoil.
