# Step 8 – Weapon Zoom

**Goal:** At the end of this step the player **zooms** while holding the **right mouse button**, with every weapon:

- **Pistol and machine gun:** a light zoom. In first person the view gets closer. In third person, like in Fortnite, the camera also comes closer to the shoulder and the character keeps the weapon up, ready to shoot.
- **Sniper:** a **scope**. The view zooms a lot and a round **vignette** covers the screen, as if we looked through the scope. In third person, like in Fortnite, the view goes to **first person** while we aim, and back to third person when we release the button.
- While zooming, the **mouse sensitivity** goes down, so small movements are possible when we see far away.
- The zoom is **smooth**: it takes 0.15 s to zoom in and out.

**What you will learn:**

- What the **field of view (FOV)** of a camera is, and how to change it on a **Cinemachine 3** camera (`Lens.FieldOfView`).
- How to blend values smoothly with **`Mathf.MoveTowards`** and **`Mathf.Lerp`**.
- How to show a full screen **UI image** (the scope vignette) and turn it on and off with `SetActive`.
- How to change the mouse sensitivity **without changing the Starter Assets**, with an Input System **binding override** and **processors**.
- How to change the **blend time** of the `CinemachineBrain` from code.

The step has four parts:

1. Zoom data for each weapon (`WeaponSO`).
2. The scope vignette.
3. The `WeaponZoom` script: field of view, third person camera distance, scope and sensitivity.
4. Holding the aim pose in third person while zooming.

---

## Part 1 – Zoom data for each weapon

### 1. Four new values in WeaponSO

Each weapon zooms in a different way, so the zoom values go with the rest of the weapon data, in the ScriptableObject of Step 7. Open `Assets/Scripts/Weapons/WeaponSO.cs` and add, before the **Prefabs** header:

```csharp
[Header("Zoom")]
[Tooltip("Can the player zoom with this weapon (right mouse button held)?")]
[SerializeField] private bool canZoom = true;
[Tooltip("Camera field of view (degrees) when zoomed. The normal one is 40: a smaller value zooms in more")]
[SerializeField] private float zoomFieldOfView = 30f;
[Tooltip("Mouse sensitivity multiplier when zoomed: 1 = normal, 0.3 = much slower, for precise aiming")]
[Range(0.05f, 1f)]
[SerializeField] private float zoomSensitivity = 0.7f;
[Tooltip("Scope: when zoomed, look through the weapon scope (vignette, first person view)")]
[SerializeField] private bool useScope;
```

And their read-only properties, next to the others:

```csharp
public bool CanZoom => canZoom;
public float ZoomFieldOfView => zoomFieldOfView;
public float ZoomSensitivity => zoomSensitivity;
public bool UseScope => useScope;
```

**`[Range(min, max)]`** shows the value as a slider in the Inspector, and does not let it go out of the range.

### 2. What is the field of view?

The **field of view (FOV)** is the angle the camera sees, from the bottom to the top of the screen. Our cameras use **40°**. If we make it **smaller**, the camera sees a smaller part of the world, but it fills the whole screen: everything looks **bigger**, like with binoculars. That is a zoom.

| FOV | Effect |
|---|---|
| 40 | Normal view |
| 30 | Light zoom (×1.3 more or less) |
| 10 | Strong zoom (×4 more or less): a sniper scope |

### 3. Fill in the three weapons

Select each asset in `Assets/ScriptableObjects/Weapons` and fill in the **Zoom** values:

| | Pistol | MachineGun | Sniper |
|---|---|---|---|
| Can Zoom | ✔ | ✔ | ✔ |
| Zoom Field Of View | 30 | 30 | 10 |
| Zoom Sensitivity | 0.7 | 0.7 | 0.3 |
| Use Scope | | | ✔ |

---

## Part 2 – The scope vignette

### 4. A full screen image

The art pack has the image `GDTV Sharp Shooter Assets/Images/Zoom Vignette.png`: black around, and transparent in a circle in the centre. Over the camera image, it looks like the view through a scope.

1. Right click **`OverlayCanvas`** > **UI > Image**, and name it **`ZoomVignette`**.
2. Drag `Zoom Vignette` to **Source Image**. Uncheck **Raycast Target** (it does not need clicks).
3. In the **Rect Transform**, open the anchor presets and choose **stretch / stretch** (bottom right corner of the grid) holding **Alt**: the image fills the whole screen, at any size.
4. Drag `ZoomVignette` to be the **first child** of `OverlayCanvas`. In a Canvas, the children are drawn **in order**: the first one is drawn first, and the next ones on top of it. So the **crosshair** is drawn on top of the vignette, and it is the reticle of the scope.
5. **Uncheck** the object (top left of the Inspector): it is inactive by default. `WeaponZoom` turns it on only when we look through the scope.

---

## Part 3 – The WeaponZoom script

### 5. What WeaponZoom does

`WeaponZoom` goes on **`PlayerArmature`**, next to `WeaponInventory`. Every frame:

1. It reads the **right mouse button** (held) and the **current weapon** of the inventory.
2. When the zoom starts: lower sensitivity, aim pose, and, if the weapon has a scope and we are in third person, go to first person.
3. When the zoom stops: everything back to normal.
4. **`zoomAmount`** goes smoothly from 0 to 1 (or back) and every value is blended with it: the FOV of both cameras and the third person camera distance.
5. When the zoom is complete and we are in first person with a scope: vignette on, first person weapon off.

Create `Assets/Scripts/Weapons/WeaponZoom.cs`:

```csharp
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Zooms while the right mouse button is held. Each weapon (WeaponSO) says how much.
///
/// - Normal zoom (pistol, machine gun): the camera field of view gets smaller, so we see a smaller part of the
///   world, bigger. In third person the camera also comes closer to the shoulder, like aiming in Fortnite.
/// - Scope (sniper): the view goes to first person (also when we play in third person, like in Fortnite),
///   the field of view gets very small, and a vignette image shows the round scope. The first person weapon
///   is hidden, so it does not cover the scope. The crosshair stays: it is the reticle of the scope.
/// - In both cases the mouse sensitivity goes down, so small movements are possible when we see far away.
///
/// The zoom changes smoothly: zoomAmount goes from 0 (no zoom) to 1 (full zoom) in zoomTime seconds,
/// and every value (field of view, camera distance) is blended with Lerp.
/// </summary>
// Run after CameraModeSwitcher (100): when a scope changes the view, this script has the last word.
[DefaultExecutionOrder(110)]
public class WeaponZoom : MonoBehaviour
{
    [Header("Cameras")]
    [Tooltip("Cinemachine camera of the first person view")]
    [SerializeField] private CinemachineCamera firstPersonCamera;
    [Tooltip("Cinemachine camera of the third person view")]
    [SerializeField] private CinemachineCamera thirdPersonCamera;
    [Tooltip("Overlay camera that draws the first person weapon (Step 6): it is turned off while looking through a scope")]
    [SerializeField] private Camera firstPersonWeaponCamera;

    [Header("UI")]
    [Tooltip("Full screen image of the scope, inactive by default")]
    [SerializeField] private GameObject zoomVignette;

    [Header("Zoom")]
    [Tooltip("Seconds to zoom in or out")]
    [SerializeField] private float zoomTime = 0.15f;
    [Tooltip("Third person normal zoom: distance (m) from the camera to the shoulder, closer than the normal one")]
    [SerializeField] private float thirdPersonZoomDistance = 2f;
    [Tooltip("Seconds of the camera blend when a scope changes the view between third and first person")]
    [SerializeField] private float scopeBlendTime = 0.15f;

    [Header("Input")]
    [Tooltip("Action that zooms while it is held")]
    [SerializeField] private InputAction zoomAction = new InputAction("Zoom", InputActionType.Button, "<Mouse>/rightButton");

    private WeaponInventory inventory;
    private WeaponArmIK armIK;
    private CameraModeSwitcher cameraModeSwitcher;
    private InputAction lookAction;
    private CinemachineBrain brain;
    private CinemachineThirdPersonFollow thirdPersonFollow;

    // Values at the start of the game, to go back to them.
    private float defaultFirstPersonFieldOfView;
    private float defaultThirdPersonFieldOfView;
    private float defaultThirdPersonDistance;
    private CinemachineBlendDefinition defaultBlend;

    // The weapon we are zooming with (it keeps its values while we zoom out).
    private WeaponSO zoomWeapon;
    private bool isZooming;
    private float zoomAmount;            // 0 = no zoom, 1 = full zoom
    private bool scopeFromThirdPerson;   // The scope changed the view from third to first person
    private bool waitForButtonRelease;   // After a weapon or view change, the button must be pressed again
    private CameraMode zoomMode;         // View used while zooming

    private void Awake()
    {
        inventory = GetComponent<WeaponInventory>();
        armIK = GetComponent<WeaponArmIK>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();

        // The look action of the Starter Assets input (mouse delta and gamepad stick).
        lookAction = GetComponent<PlayerInput>().actions["Look"];
        thirdPersonFollow = thirdPersonCamera.GetComponent<CinemachineThirdPersonFollow>();

        defaultFirstPersonFieldOfView = firstPersonCamera.Lens.FieldOfView;
        defaultThirdPersonFieldOfView = thirdPersonCamera.Lens.FieldOfView;
        defaultThirdPersonDistance = thirdPersonFollow.CameraDistance;
    }

    private void Start()
    {
        brain = Camera.main.GetComponent<CinemachineBrain>();
        defaultBlend = brain.DefaultBlend;
        zoomVignette.SetActive(false);
    }

    private void OnEnable()
    {
        zoomAction.Enable();
        inventory.InventoryChanged += OnInventoryChanged;
    }

    private void OnDisable()
    {
        zoomAction.Disable();
        inventory.InventoryChanged -= OnInventoryChanged;
    }

    private void Update()
    {
        if (!zoomAction.IsPressed())
        {
            waitForButtonRelease = false;
        }

        WeaponSO weapon = inventory.CurrentWeapon;
        bool wantsToZoom = zoomAction.IsPressed() && !waitForButtonRelease && weapon != null && weapon.CanZoom;

        if (wantsToZoom && !isZooming)
        {
            StartZoom(weapon);
        }
        else if (!wantsToZoom && isZooming)
        {
            StopZoom();
        }

        // The player pressed M while zooming: stop the zoom (without changing the view again).
        if (isZooming && cameraModeSwitcher.CurrentMode != zoomMode)
        {
            scopeFromThirdPerson = false;
            StopZoom();
            waitForButtonRelease = true;
        }

        // MoveTowards: zoomAmount goes to 1 (zooming) or 0 at a constant speed: zoomTime seconds for the whole change.
        zoomAmount = Mathf.MoveTowards(zoomAmount, isZooming ? 1f : 0f, Time.deltaTime / zoomTime);
        ApplyZoom();
        UpdateScopeView();
    }

    private void StartZoom(WeaponSO weapon)
    {
        isZooming = true;
        zoomWeapon = weapon;
        SetLookSensitivity(weapon.ZoomSensitivity);
        armIK.SetAiming(true);

        // Like Fortnite: a scope in third person goes to the first person view while we aim.
        if (weapon.UseScope && cameraModeSwitcher.CurrentMode == CameraMode.ThirdPerson)
        {
            scopeFromThirdPerson = true;
            SetBlendTime(scopeBlendTime);
            cameraModeSwitcher.SetMode(CameraMode.FirstPerson);
        }

        zoomMode = cameraModeSwitcher.CurrentMode;
    }

    private void StopZoom()
    {
        isZooming = false;
        SetLookSensitivity(1f);
        armIK.SetAiming(false);

        if (scopeFromThirdPerson)
        {
            scopeFromThirdPerson = false;
            SetBlendTime(scopeBlendTime);
            cameraModeSwitcher.SetMode(CameraMode.ThirdPerson);
        }
    }

    /// <summary>
    /// Changing, picking up or dropping a weapon stops the zoom. To zoom with the new weapon,
    /// the player releases the button and presses it again.
    /// </summary>
    private void OnInventoryChanged()
    {
        if (isZooming)
        {
            StopZoom();
            waitForButtonRelease = true;
        }
    }

    /// <summary>
    /// Blends the field of view of both cameras (and the third person distance) by zoomAmount.
    /// </summary>
    private void ApplyZoom()
    {
        if (zoomWeapon == null)
        {
            return;
        }

        float zoomFieldOfView = zoomWeapon.ZoomFieldOfView;
        firstPersonCamera.Lens.FieldOfView = Mathf.Lerp(defaultFirstPersonFieldOfView, zoomFieldOfView, zoomAmount);
        thirdPersonCamera.Lens.FieldOfView = Mathf.Lerp(defaultThirdPersonFieldOfView, zoomFieldOfView, zoomAmount);

        // Third person: the camera also comes closer to the shoulder (not with a scope: then the view is first person).
        float zoomDistance = zoomWeapon.UseScope ? defaultThirdPersonDistance : thirdPersonZoomDistance;
        thirdPersonFollow.CameraDistance = Mathf.Lerp(defaultThirdPersonDistance, zoomDistance, zoomAmount);
    }

    /// <summary>
    /// Looking through the scope: vignette on, first person weapon off.
    /// We wait until the zoom is complete and the camera blend has finished, so the scope appears at the eyes.
    /// </summary>
    private void UpdateScopeView()
    {
        bool isInScope = isZooming && zoomWeapon.UseScope && zoomAmount >= 1f
            && cameraModeSwitcher.CurrentMode == CameraMode.FirstPerson && !brain.IsBlending;

        if (zoomVignette.activeSelf != isInScope)
        {
            zoomVignette.SetActive(isInScope);
            firstPersonWeaponCamera.enabled = !isInScope;
        }

        // The fast scope blend is only for the scope: go back to the normal blend when it has finished.
        if (!scopeFromThirdPerson && !brain.IsBlending)
        {
            brain.DefaultBlend = defaultBlend;
        }
    }

    private void SetBlendTime(float seconds)
    {
        brain.DefaultBlend = new CinemachineBlendDefinition(defaultBlend.Style, seconds);
    }

    /// <summary>
    /// Mouse sensitivity without changing the Starter Assets: each binding of the Look action has processors
    /// (for the mouse: ScaleVector2(x=0.05,y=0.05)). A binding override adds one more ScaleVector2 at the end,
    /// which multiplies the movement again. RemoveBindingOverride goes back to the original processors.
    /// </summary>
    private void SetLookSensitivity(float multiplier)
    {
        for (int i = 0; i < lookAction.bindings.Count; i++)
        {
            if (Mathf.Approximately(multiplier, 1f))
            {
                lookAction.RemoveBindingOverride(i);
                continue;
            }

            string scale = multiplier.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string processors = lookAction.bindings[i].processors;
            string extraProcessor = "ScaleVector2(x=" + scale + ",y=" + scale + ")";
            lookAction.ApplyBindingOverride(i, new InputBinding
            {
                overrideProcessors = string.IsNullOrEmpty(processors) ? extraProcessor : processors + "," + extraProcessor
            });
        }
    }
}
```

### 6. The important ideas, one by one

**The cameras' field of view.** In Cinemachine 3 the lens of a `CinemachineCamera` is in its **`Lens`** field: `firstPersonCamera.Lens.FieldOfView = 30f;`. We store the start values in `Awake` (`defaultFirstPersonFieldOfView`...), so we can go back to them, whatever values the cameras have in the Inspector.

**A smooth zoom.** `zoomAmount` is a number from 0 to 1:

```csharp
zoomAmount = Mathf.MoveTowards(zoomAmount, isZooming ? 1f : 0f, Time.deltaTime / zoomTime);
```

`MoveTowards` moves the value towards its target, but never more than the last parameter. With `Time.deltaTime / zoomTime`, it needs exactly `zoomTime` seconds (0.15 s) to go from 0 to 1. Then **`Mathf.Lerp(a, b, t)`** gives the value between `a` (t = 0) and `b` (t = 1):

```csharp
firstPersonCamera.Lens.FieldOfView = Mathf.Lerp(defaultFirstPersonFieldOfView, zoomFieldOfView, zoomAmount);
```

This is the same idea as the weapon poses of Steps 6 and 7: **one number from 0 to 1 controls the whole blend**.

**Third person, like Fortnite.** With the pistol and the machine gun, the third person camera also comes closer to the shoulder. The distance is a value of the **`CinemachineThirdPersonFollow`** component of `ThirdPersonCamera` (**Camera Distance**, 4 m), and we blend it to `thirdPersonZoomDistance` (2 m).

**The scope in third person.** Like in Fortnite, the sniper scope is always seen in first person. `StartZoom` calls **`cameraModeSwitcher.SetMode(CameraMode.FirstPerson)`** (Step 1) and remembers it in `scopeFromThirdPerson`; `StopZoom` goes back to third person. The `CinemachineBrain` blends between the cameras in **0.6 s** (Step 1), too slow for a scope, so for these two changes we use a **faster blend** (`scopeBlendTime`, 0.15 s) and go back to the normal blend when it has finished (`brain.IsBlending` is false).

**The vignette appears at the right moment.** `UpdateScopeView` waits until the zoom is complete (`zoomAmount >= 1`), the view is first person and the camera blend has finished. Then it turns on the vignette and turns **off the overlay camera of the first person weapon** (`FirstPersonWeaponCamera`, Step 6), so the weapon does not cover the scope. The crosshair stays: it is the reticle.

**Changing the weapon or the view stops the zoom.** `WeaponZoom` subscribes to the **`InventoryChanged`** event of Step 7: when the player changes, picks up or drops a weapon, the zoom stops. If the player presses **M** while zooming, it stops too. In both cases the button must be released and pressed again (`waitForButtonRelease`), so we do not jump into a scope by surprise.

**`[DefaultExecutionOrder(110)]`** makes this script run after `CameraModeSwitcher` (100): when the scope changes the view, `WeaponZoom` has the last word in the frame.

### 7. Mouse sensitivity without touching the Starter Assets

In the course, the zoom sensitivity is changed with a new method in the Starter Assets controller. We do not modify the Starter Assets, and our `ThirdPersonController` does not have a sensitivity value, so we use the **Input System**.

Open `Assets/Starter Assets/Runtime/InputSystem/StarterAssets.inputactions` and select the **Look** action, binding **Delta [Pointer]**. It has two **processors**: they change the value of the input before any script reads it.

- `InvertVector2(invertX=false)`: inverts the Y axis.
- `ScaleVector2(x=0.05, y=0.05)`: multiplies the mouse movement by 0.05. **This is the sensitivity.**

A **binding override** replaces some data of a binding **while the game runs**, without changing the asset. `SetLookSensitivity` gives every binding of Look its own processors plus **one more `ScaleVector2`** at the end. The processors are applied one after the other, so the movement is multiplied again:

```
InvertVector2(invertX=false),ScaleVector2(x=0.05,y=0.05),ScaleVector2(x=0.3,y=0.3)
```

`RemoveBindingOverride` removes the override, and the binding goes back to its own processors. It works for the mouse and for the gamepad stick, and we did not change any file of the Starter Assets.

> We read the Look action from the **`PlayerInput`** component of the player (Starter Assets): `GetComponent<PlayerInput>().actions["Look"]`.

### 8. Set it up in the Inspector

Add **WeaponZoom** to `PlayerArmature` and fill in:

| Field | Value |
|---|---|
| First Person Camera | `FirstPersonCamera` |
| Third Person Camera | `ThirdPersonCamera` |
| First Person Weapon Camera | `Main Camera > FirstPersonWeaponCamera` |
| Zoom Vignette | `OverlayCanvas > ZoomVignette` |
| Zoom Time | 0.15 |
| Third Person Zoom Distance | 2 |
| Scope Blend Time | 0.15 |

---

## Part 4 – Holding the aim pose while zooming

In third person the character only raised the weapon when shooting (Step 6), and lowered it after 1 second. While zooming, the weapon must stay up, ready to shoot. In `Assets/Scripts/Player/WeaponArmIK.cs`:

```csharp
// True while the player zooms (WeaponZoom): the weapon stays in the aim pose without shooting.
private bool isHoldingAim;
```

```csharp
/// <summary>
/// Called by WeaponZoom: while zooming, the weapon stays in the aim pose, like aiming down sights in Fortnite.
/// </summary>
public void SetAiming(bool aiming)
{
    isHoldingAim = aiming;
}
```

And in `UpdateAimAndRecoil`, the weapon aims while we hold the aim **or** while we shot less than `aimHoldTime` seconds ago:

```csharp
bool isAiming = isHoldingAim || Time.time - lastShotTime < aimHoldTime;
```

Finally, `WeaponZoom` needs the weapon in the hand. In `WeaponInventory`, add a property:

```csharp
// The weapon in the hand, or null before the first weapon is added.
public WeaponSO CurrentWeapon => GetWeapon(currentIndex);
```

---

## 9. Try it

Press **Play**:

- **First person, pistol:** hold the **right mouse button**. The view zooms in smoothly, and the mouse moves a bit slower. Release it: the view goes back.
- Pick up the **sniper** and hold the right button: the view zooms a lot and the round **scope** appears, with the crosshair in the centre. The first person weapon is hidden. The mouse is much slower: aim at a robot far away and shoot.
- Press **M** for **third person**, with the machine gun or the pistol: hold the right button. The camera comes closer to the shoulder, and the character raises the weapon and keeps it up.
- In third person with the **sniper**: hold the right button. The view goes to first person and the scope appears. Release it: you are in third person again.
- Change the weapon (**1**, **2**, wheel) while zooming: the zoom stops. Release the button and press it again to zoom with the new weapon.

---

## Shortcut for the teacher: build it automatically

All the steps can be done automatically with [`Assets/Scripts/Editor/Step8WeaponZoomBuilder.cs`](../Assets/Scripts/Editor/Step8WeaponZoomBuilder.cs):

**Tools > FPS TPS > Step 8 - Add Weapon Zoom**

It fills in the zoom values of the three weapon assets, creates `ZoomVignette` (full screen, first child of `OverlayCanvas`, inactive), and adds and connects `WeaponZoom` on `PlayerArmature`. It can be run again safely. Run it after the Step 7 tool.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Scripts/Weapons/WeaponSO.cs` | New zoom values of each weapon: `canZoom`, `zoomFieldOfView`, `zoomSensitivity`, `useScope` |
| `Assets/Scripts/Weapons/WeaponZoom.cs` | Right button held: smooth FOV zoom, closer third person camera, scope (first person view, vignette, weapon camera off) and lower mouse sensitivity |
| `OverlayCanvas > ZoomVignette` | Full screen scope image, inactive by default, drawn under the crosshair |
| `Assets/Scripts/Player/WeaponArmIK.cs` | `SetAiming(bool)`: the third person weapon stays in the aim pose while zooming |
| `Assets/Scripts/Weapons/WeaponInventory.cs` | `CurrentWeapon` property |
| `Assets/Scripts/Editor/Step8WeaponZoomBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** a smaller **field of view** is a zoom; **`MoveTowards`** and **`Lerp`** make it smooth with one number from 0 to 1; a full screen **UI image** turned on with `SetActive` simulates a scope; the order of the children of a Canvas decides what is drawn on top; and a **binding override** with an extra **`ScaleVector2` processor** changes the mouse sensitivity without touching the Starter Assets.
