# Step 7 – Weapon Pickups, Inventory and Two-Handed Rifles

**Goal:** At the end of this step there are two new weapons in the level, a **machine gun** and a **sniper rifle**, floating and turning in the air. The player picks them up by **walking over them**. Like in Fortnite, the player carries a few weapons (2 slots by default), changes weapon with the **1, 2, 3** keys or the **mouse wheel**, and drops the weapon in the hand with **G**. A **hotbar** at the bottom right of the screen shows the slots. Each weapon has its own **stats** (damage, fire rate, automatic or not, range). In third person the character holds the rifles with **both hands**: crossed over the body when walking, and at the shoulder with both arms stretched when shooting.

**What you will learn:**

- What a **ScriptableObject** is, and how to use one asset per weapon to store its data.
- How to turn a scene object into a reusable **prefab**, and create copies of it from code with **`Instantiate`**.
- How a **trigger** collider and **`OnTriggerEnter`** detect the player walking over an object.
- How to keep a **`List`** of weapons with a max size, and read the **number keys** and the **mouse wheel** with the Input System.
- How a **C# event** (`Action`) tells the UI that something changed, without checking it every frame.
- How to build a simple **uGUI** hotbar with a **Horizontal Layout Group** and a template.
- How to hold a weapon with **two hands** using humanoid IK: the script places the weapon, and the hands go to **grip** points on it.

The step is long, so it is split into five parts:

1. The data of each weapon (a ScriptableObject per weapon).
2. Floating weapons in the level, picked up by walking over them.
3. The inventory: max slots, changing weapon and dropping a weapon.
4. The hotbar on the screen.
5. Third person: two-handed rifle poses.

> **Before you start:** this step replaces the fixed pistols of Steps 3–6 (`PistolFPS` and `PistolTPS`) with weapons created from code. The editor tools of Steps 3–6 were written for those pistols, so **do not run them again after Step 7**.

---

## Part 1 – The data of each weapon: WeaponSO

### 1. Why a ScriptableObject?

Until now the pistol data (damage, range) was written in the `Weapon` component of the player. With three weapons we need three sets of data, and the player must be able to change from one to another.

A **ScriptableObject** is a class whose objects are **assets**: files in the Project window, like a material or a texture. They do not live in a scene and they have no Transform: they only store data. We create **one asset per weapon** and fill in its values in the Inspector. The scripts that need the data of the current weapon just receive a reference to its asset.

Advantages:

- To make a new weapon you **do not write code**: you create a new asset and fill in its values.
- Many objects can share the same asset (the weapon in the hand, the weapon on the floor, the hotbar...).
- A designer can balance the game (more damage, less fire rate) without touching the scripts.

### 2. The WeaponSO script

Create `Assets/Scripts/Weapons/WeaponSO.cs`:

```csharp
using UnityEngine;

/// <summary>
/// A position and a rotation of the weapon, relative to something (the camera, or the shoulder).
/// </summary>
[System.Serializable]
public struct WeaponHoldPose
{
    [Tooltip("Position (m)")]
    public Vector3 position;
    [Tooltip("Rotation (degrees)")]
    public Vector3 rotation;

    public WeaponHoldPose(Vector3 position, Vector3 rotation)
    {
        this.position = position;
        this.rotation = rotation;
    }
}

[CreateAssetMenu(fileName = "NewWeapon", menuName = "FPS TPS/Weapon")]
public class WeaponSO : ScriptableObject
{
    [Header("Info")]
    [Tooltip("Name shown in the weapon hotbar")]
    [SerializeField] private string weaponName = "Weapon";

    [Header("Stats")]
    [Tooltip("Damage done to an enemy with each shot")]
    [SerializeField] private int damage = 1;
    [Tooltip("Shots per second")]
    [SerializeField] private float fireRate = 4f;
    [Tooltip("Automatic: keeps shooting while the button is held. Not automatic: one shot per click")]
    [SerializeField] private bool isAutomatic;
    [Tooltip("Max distance (m) a shot can reach")]
    [SerializeField] private float range = 100f;

    [Header("Prefabs")]
    [Tooltip("Model held by the player (used in first and third person)")]
    [SerializeField] private WeaponModel modelPrefab;
    [Tooltip("Floating pickup created in the level when the player drops this weapon")]
    [SerializeField] private WeaponPickup pickupPrefab;

    [Header("First Person")]
    [Tooltip("Position and rotation of the weapon relative to the first person camera")]
    [SerializeField] private WeaponHoldPose firstPersonPose;

    [Header("Third Person")]
    [Tooltip("Pose when shooting, relative to the right shoulder and where the player aims")]
    [SerializeField] private WeaponHoldPose aimPose;
    [Tooltip("Pose when not shooting (guard), relative to the right shoulder and the body")]
    [SerializeField] private WeaponHoldPose guardPose;

    // Read-only properties: other scripts can read the data, but not change it.
    public string WeaponName => weaponName;
    public int Damage => damage;
    public float FireRate => fireRate;
    public bool IsAutomatic => isAutomatic;
    public float Range => range;
    public WeaponModel ModelPrefab => modelPrefab;
    public WeaponPickup PickupPrefab => pickupPrefab;
    public WeaponHoldPose FirstPersonPose => firstPersonPose;
    public WeaponHoldPose AimPose => aimPose;
    public WeaponHoldPose GuardPose => guardPose;
}
```

Notes:

- **`[CreateAssetMenu]`** adds the entry **Create > FPS TPS > Weapon** to the Project window menu.
- **`WeaponHoldPose`** is a small `struct` with a position and a rotation. **`[System.Serializable]`** lets Unity save it and show it in the Inspector as a foldout with two fields.
- The fields are **private** with **read-only properties** (`=>`): the weapon data is read during the game, never changed by mistake from another script.

> The script will not compile yet: `WeaponModel` and `WeaponPickup` do not exist. We create them in the next sections.

### 3. The weapon model prefab: WeaponModel

Each weapon is now a **prefab** with the same structure we built for the pistol in Steps 3–6:

```
Pistol / MachineGun / Sniper   (WeaponModel)
 └ Kickback                    (Animator with the Weapon controller of Step 6)
    ├ Model                    (position (0, 0.05, 0.05), rotation (0, 90, 0))
    │  └ the FBX
    ├ Muzzle                   (end of the barrel)
    │  └ MuzzleFlash           (prefab of Step 5)
    ├ RightHandGrip            (third person: where the right hand holds the weapon)
    └ LeftHandGrip             (only rifles: where the left hand holds the weapon)
```

The same prefab is used **twice** at the same time: once in front of the first person camera, and once in the hands of the third person character.

Create `Assets/Scripts/Weapons/WeaponModel.cs`:

```csharp
using UnityEngine;

public class WeaponModel : MonoBehaviour
{
    // Name of the state in the Weapon Animator Controller (Step 6).
    private const string ShootStateName = "Shoot";

    [Tooltip("End of the barrel: the bullet and the tracer start here")]
    [SerializeField] private Transform muzzle;
    [Tooltip("Particle system played on every shot")]
    [SerializeField] private ParticleSystem muzzleFlash;
    [Tooltip("Animator of the Kickback object, with the Weapon controller")]
    [SerializeField] private Animator kickbackAnimator;
    [Tooltip("Target of the right hand IK (third person)")]
    [SerializeField] private Transform rightHandGrip;
    [Tooltip("Target of the left hand IK (third person). Empty for one-handed weapons")]
    [SerializeField] private Transform leftHandGrip;

    public Transform Muzzle => muzzle;
    public ParticleSystem MuzzleFlash => muzzleFlash;
    public Transform RightHandGrip => rightHandGrip;
    public Transform LeftHandGrip => leftHandGrip;

    /// <summary>
    /// The muzzle flash and the kickback animation of one shot.
    /// </summary>
    public void PlayShootEffects()
    {
        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

        if (kickbackAnimator != null)
        {
            // Play(state, layer, normalizedTime): time 0 restarts the kickback on every shot.
            kickbackAnimator.Play(ShootStateName, 0, 0f);
        }
    }
}
```

The weapon itself now knows how to play its effects. Before, `Weapon` had one flash and one Animator for each pistol; now it just asks the visible model to play them.

**Build the three prefabs in the Editor** (Pistol first, then the same for the two rifles):

1. In an empty part of the scene, **Create Empty** named `Pistol`, at position `0`. Add the **WeaponModel** component.
2. Add a child **`Kickback`** (position and rotation `0`), with an **Animator** using `Assets/Animations/Weapon/Weapon.controller` (the rifles use `WeaponRifle`, a softer kick: see section 18). Uncheck **Apply Root Motion**.
3. Inside `Kickback`, add a child **`Model`** with position `(0, 0.05, 0.05)` and rotation `(0, 90, 0)`, and drag the FBX inside it from `GDTV Sharp Shooter Assets/Models/Kinetic Weapons`. The models of this pack point their barrel to **-X**; the rotation of `Model` turns them so the barrel points forward (**+Z**), like all the other objects in Unity.
4. Inside `Kickback`, add **`Muzzle`** at the end of the barrel and drag the **MuzzleFlash** prefab (Step 5) inside it.
5. Inside `Kickback`, add **`RightHandGrip`** at position `(-0.006, 0.059, -0.032)` and rotation `(0, 0, -90)`: the grip of the three models is at the origin of their FBX.
6. Only for the rifles: add **`LeftHandGrip`** under the handguard (see the table).
7. Fill in the fields of **WeaponModel** by dragging the children.
8. Drag `Pistol` from the Hierarchy to the folder **`Assets/Prefabs/Weapons`** to make it a prefab, and delete it from the scene.

| Prefab | FBX | Muzzle | LeftHandGrip |
|---|---|---|---|
| `Pistol` | `Pistol_02_Blue_Team` | `(0, 0.11, 0.25)` | — |
| `MachineGun` | `Heavy_machine_gun_01_Blue_Team` | `(0, 0.136, 0.667)` | position `(-0.04, 0.06, 0.37)`, rotation `(0, 30, 110)` |
| `Sniper` | `Sniper_01_Blue` | `(0, 0.128, 0.872)` | position `(-0.04, 0.055, 0.27)`, rotation `(0, 30, 110)` |

> **Why put the grips inside `Kickback`?** Because they move with the kickback animation, and the hands follow them: in third person the hands kick back with the weapon for free.

### 4. The three weapon assets

Create the folder `Assets/ScriptableObjects/Weapons` and, inside it, **right click > Create > FPS TPS > Weapon** three times: `Pistol`, `MachineGun` and `Sniper`. Fill in their values:

| | Pistol | MachineGun | Sniper |
|---|---|---|---|
| Weapon Name | Pistol | Machine Gun | Sniper |
| Damage | 1 | 1 | 3 |
| Fire Rate | 4 | 10 | 1 |
| Is Automatic | no | **yes** | no |
| Range | 100 | 80 | 200 |
| Model Prefab | `Pistol` | `MachineGun` | `Sniper` |
| First Person Pose | `(0.2, -0.3, 0.5)` / `(-5, -8, 0)` | `(0.16, -0.26, 0.3)` / `(0, -4, 0)` | `(0.16, -0.25, 0.3)` / `(0, -4, 0)` |
| Aim Pose | `(0.126, -0.059, 0.532)` / `(0, 0, 0)` | `(-0.06, -0.14, 0.3)` / `(0, 0, 0)` | `(-0.06, -0.14, 0.3)` / `(0, 0, 0)` |
| Guard Pose | `(0.126, -0.302, 0.226)` / `(25, 0, 0)` | `(-0.05, -0.35, 0.25)` / `(25, -60, 0)` | `(-0.05, -0.35, 0.25)` / `(25, -60, 0)` |

The robots have 3 health points: the pistol and the machine gun need 3 hits, and the sniper only one. The machine gun compensates with its fire rate: it shoots 10 bullets per second while the button is held. We leave **Pickup Prefab** empty for now (Part 2).

The poses of Part 5 are explained there. The First Person Pose is the position of the weapon in front of the camera: the rifles are bigger than the pistol, so they go a bit closer and lower.

### 5. Weapon reads the stats of the current weapon

Open `Assets/Scripts/Weapons/Weapon.cs`. The old fields `damageAmount`, `range`, the two muzzles, the two flashes and the two Animators are gone. Now `Weapon` receives the current weapon from the inventory:

```csharp
private WeaponSO currentWeapon;
private WeaponModel firstPersonModel;
private WeaponModel thirdPersonModel;

// Time.time when the weapon can shoot again (fire rate).
private float nextShotTime;

/// <summary>
/// Called by WeaponInventory: the weapon data and its two models (first and third person).
/// </summary>
public void Equip(WeaponSO weapon, WeaponModel firstPerson, WeaponModel thirdPerson)
{
    currentWeapon = weapon;
    firstPersonModel = firstPerson;
    thirdPersonModel = thirdPerson;
}
```

**Automatic weapons and fire rate.** `Update` now decides when to shoot:

```csharp
private void Update()
{
    if (currentWeapon == null)
    {
        return;
    }

    // Automatic weapons shoot while the button is held (IsPressed).
    // The others shoot once per click: WasPressedThisFrame is true only in the frame the button goes down.
    bool wantsToShoot = currentWeapon.IsAutomatic ? shootAction.IsPressed() : shootAction.WasPressedThisFrame();

    // Fire rate: after a shot we wait 1 / fireRate seconds. With 10 shots per second, 0.1 s.
    if (!wantsToShoot || Time.time < nextShotTime)
    {
        return;
    }

    nextShotTime = Time.time + 1f / currentWeapon.FireRate;
    Shoot();
}
```

- **`IsPressed()`** is true in **every** frame while the button is down: perfect for an automatic weapon.
- **`WasPressedThisFrame()`** is true only in the **first** frame: one click, one shot.
- **`nextShotTime`** stores *when* the weapon can shoot again. Comparing it with `Time.time` is a simple and common way to make a cooldown.

In `Shoot`, the visible model plays the effects, and the range and damage come from the weapon asset:

```csharp
WeaponModel model = GetVisibleModel();
model.PlayShootEffects();
...
Vector3 origin = model.Muzzle.position;
...
enemyHealth.TakeDamage(currentWeapon.Damage);
```

```csharp
/// <summary>
/// The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
/// </summary>
private WeaponModel GetVisibleModel()
{
    bool isFirstPerson = firstPersonModel != null && firstPersonModel.gameObject.activeInHierarchy;
    return isFirstPerson ? firstPersonModel : thirdPersonModel;
}
```

And `GetAimPoint` uses `currentWeapon.Range` instead of the old `range` field. The rest of the two-phase shot of Step 4 does not change.

---

## Part 2 – Floating weapons in the level

### 6. The pickup: a trigger and OnTriggerEnter

A **trigger** is a collider with **Is Trigger** checked. It does not block anything (the player walks through it), but Unity tells us when another collider goes inside it, by calling **`OnTriggerEnter(Collider other)`** on the scripts of the object. The player's **CharacterController** counts as a collider, so walking over the pickup is enough.

Create `Assets/Scripts/Weapons/WeaponPickup.cs`:

```csharp
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [Tooltip("The weapon this pickup gives to the player")]
    [SerializeField] private WeaponSO weapon;
    [Tooltip("Seconds after appearing before it can be picked up (so a dropped weapon is not picked up again at once)")]
    [SerializeField] private float pickupDelay = 1f;

    private float spawnTime;

    private void Start()
    {
        spawnTime = Time.time;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < spawnTime + pickupDelay)
        {
            return;
        }

        // Only the player has a WeaponInventory. TryAddWeapon says no when the inventory is full,
        // or when the player already has this weapon: then the pickup stays in the level.
        if (other.TryGetComponent(out WeaponInventory inventory) && inventory.TryAddWeapon(weapon))
        {
            Destroy(gameObject);
        }
    }
}
```

- **`[RequireComponent(typeof(Collider))]`** reminds us that this script needs a collider.
- **`TryGetComponent`** answers two questions at once: is this the player (does it have a `WeaponInventory`)? And if so, it gives us the component.
- The pickup is destroyed only when the inventory **accepted** the weapon.
- **`pickupDelay`**: when the player drops a weapon (Part 3), it appears just in front of them. Without the delay, they could pick it up again in the same instant.

### 7. Make it float: HoverMotion and SpinMotion

To show that the weapon is a pickup (and not part of the decoration), it floats up and down and turns. For the up and down movement we reuse **`HoverMotion`**, the script of the floating robots of Step 2. For the turn, create `Assets/Scripts/Weapons/SpinMotion.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Turns an object around the vertical axis all the time. Together with HoverMotion (up and down),
/// it makes a pickup float in the air, so the player knows it can be picked up.
/// </summary>
public class SpinMotion : MonoBehaviour
{
    [Tooltip("Degrees per second")]
    [SerializeField] private float speed = 90f;

    private void Update()
    {
        // Space.World: turn around the world's up axis, even if the object is tilted.
        transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.World);
    }
}
```

Multiplying by **`Time.deltaTime`** makes the speed "degrees per **second**" instead of "degrees per frame", so it is the same on a slow and a fast computer.

### 8. The pickup prefabs

For each weapon, build this object and drag it to **`Assets/Prefabs/Pickups`**:

```
MachineGunPickup     (WeaponPickup + Sphere Collider: Is Trigger, radius 0.7, center (0, 0.9, 0))
 └ Visual            (position (0, 0.9, 0). HoverMotion + SpinMotion)
    └ the FBX        (scale 1.3, so it is easy to see)
```

- The root stays on the floor; only **`Visual`** moves. Like the robots of Step 2, the moving scripts go on a child, so the root (and its trigger) stays still.
- In **WeaponPickup**, drag the weapon asset (for example `MachineGun`) to **Weapon**.
- The trigger is big (0.7 m): getting close is enough, you do not have to step exactly on the weapon.

Now open each weapon asset again and drag its pickup prefab to **Pickup Prefab**. The weapon asset and the pickup prefab point to each other: the pickup says which weapon it gives, and the weapon says which pickup to create when it is dropped.

Finally, create an empty object **`Pickups`** in the scene and put a `MachineGunPickup` at `(2.5, 0, 5)` and a `SniperPickup` at `(-2.5, 0, 5)` inside it.

---

## Part 3 – The inventory: slots, changing and dropping weapons

### 9. How Fortnite does it

In Fortnite the weapons go in a **hotbar** of slots at the bottom right of the screen. The number keys (**1, 2, 3...**) select a slot, and the **mouse wheel** goes to the next or the previous one. When the slots are full, you must **drop** a weapon to pick up another. We do the same:

- **Max weapons:** 2 by default (a field in the Inspector).
- **Walking over a weapon:** it goes to the first empty slot, straight to the hand. If the inventory is full, the weapon stays on the floor and the Console says so. You cannot carry the same weapon twice.
- **1, 2, 3 / mouse wheel:** change weapon.
- **G:** drop the weapon in the hand. It appears in front of the player, floating. You cannot drop your last weapon.

### 10. The weapon mounts

The weapon models are now created and destroyed during the game, so we need a fixed place to put them:

1. Delete **`PistolFPS`** (under `FirstPersonCamera`) and **`PistolTPS`** (under `Right_Hand`).
2. Under **`FirstPersonCamera`**, create an empty **`WeaponMountFPS`** at position and rotation `0`, on the layer **`FirstPersonWeapon`** (Step 6). The first person model goes inside it, at the First Person Pose of the weapon.
3. Under **`PlayerArmature`** (the root, not the hand!), create an empty **`WeaponMountTPS`**. In third person `WeaponArmIK` moves this object every frame, and the hands follow the weapon (Part 5).
4. In **CameraModeSwitcher**: **First Person Only Objects** = `WeaponMountFPS`, **Body Renderers** = only the robot meshes (the two Skinned Mesh Renderers), and the new field **Third Person Weapon Mount** = `WeaponMountTPS`.
5. In **WeaponArmIK**: **Weapon Mount** = `WeaponMountTPS`.

**CameraModeSwitcher** hides the body in first person (it only casts shadows). The third person weapon must be hidden in the same way, but its renderers do not exist until a weapon is created. So we search them when we hide or show the body, and the inventory calls `RefreshWeaponVisibility()` after creating a new weapon:

```csharp
[Tooltip("Third person weapon mount: the weapon inside it is hidden like the body in first person")]
[SerializeField] private Transform thirdPersonWeaponMount;
```

```csharp
/// <summary>
/// Called by WeaponInventory after it creates a new weapon model: hides the third person weapon if we are in first person.
/// </summary>
public void RefreshWeaponVisibility()
{
    SetBodyVisible(isBodyVisible);
}
```

```csharp
// Inside SetBodyVisible, after the body renderers:
// The third person weapon is created when the player changes the weapon, so we look for its renderers now.
if (thirdPersonWeaponMount != null)
{
    foreach (Renderer weaponRenderer in thirdPersonWeaponMount.GetComponentsInChildren<Renderer>())
    {
        weaponRenderer.shadowCastingMode = shadowMode;
    }
}
```

### 11. The WeaponInventory script

Create `Assets/Scripts/Weapons/WeaponInventory.cs` and add it to **`PlayerArmature`**:

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponInventory : MonoBehaviour
{
    [Header("Inventory")]
    [Tooltip("Max number of weapons the player can carry")]
    [SerializeField] private int maxWeapons = 2;
    [Tooltip("Weapon the player has at the start")]
    [SerializeField] private WeaponSO startingWeapon;

    [Header("Weapon Mounts")]
    [Tooltip("Empty object in front of the first person camera: the first person model goes inside it")]
    [SerializeField] private Transform firstPersonMount;
    [Tooltip("Empty child of the player, moved by WeaponArmIK: the third person model goes inside it")]
    [SerializeField] private Transform thirdPersonMount;

    [Header("Drop")]
    [Tooltip("Distance (m) in front of the player where a dropped weapon appears")]
    [SerializeField] private float dropDistance = 1.5f;

    [Header("Input")]
    [Tooltip("Action that drops the weapon in the hand")]
    [SerializeField] private InputAction dropAction = new InputAction("Drop", InputActionType.Button, "<Keyboard>/g");
    [Tooltip("Action that reads the mouse wheel: positive = up (previous weapon), negative = down (next weapon)")]
    [SerializeField] private InputAction scrollAction = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll/y");

    // Event: other scripts (the hotbar) subscribe to know when the inventory changes, without checking every frame.
    public event Action InventoryChanged;

    private readonly List<WeaponSO> weapons = new List<WeaponSO>();
    private int currentIndex;

    private Weapon weaponShooter;
    private WeaponArmIK armIK;
    private CameraModeSwitcher cameraModeSwitcher;
    private WeaponModel firstPersonModel;
    private WeaponModel thirdPersonModel;

    public int MaxWeapons => maxWeapons;
    public int WeaponCount => weapons.Count;
    public int CurrentIndex => currentIndex;

    private void Awake()
    {
        weaponShooter = GetComponent<Weapon>();
        armIK = GetComponent<WeaponArmIK>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();
    }

    private void OnEnable()
    {
        dropAction.Enable();
        scrollAction.Enable();
    }

    private void OnDisable()
    {
        dropAction.Disable();
        scrollAction.Disable();
    }

    private void Start()
    {
        if (startingWeapon != null)
        {
            TryAddWeapon(startingWeapon);
        }
    }

    private void Update()
    {
        ReadSlotKeys();
        ReadMouseWheel();

        if (dropAction.WasPressedThisFrame())
        {
            DropCurrentWeapon();
        }
    }

    /// <summary>
    /// The weapon in a slot, or null if the slot is empty.
    /// </summary>
    public WeaponSO GetWeapon(int index)
    {
        return index < weapons.Count ? weapons[index] : null;
    }
```

The weapons are a **`List<WeaponSO>`**: a list that can grow and shrink (an array has a fixed size). `currentIndex` is the slot in the hand. `GetComponent` in `Awake` finds the other scripts of the player once, at the start.

**Adding a weapon** (called by `WeaponPickup`):

```csharp
    /// <summary>
    /// Called by WeaponPickup. Returns false if the player can not take the weapon:
    /// the inventory is full, or the player already has that weapon.
    /// </summary>
    public bool TryAddWeapon(WeaponSO weapon)
    {
        if (weapons.Contains(weapon))
        {
            return false;
        }

        if (weapons.Count >= maxWeapons)
        {
            Debug.Log("Inventory full: drop a weapon with G to pick up the " + weapon.WeaponName);
            return false;
        }

        // The new weapon goes to the hand, like in most shooters.
        weapons.Add(weapon);
        SelectWeapon(weapons.Count - 1);
        return true;
    }
```

The name **`Try...`** with a `bool` result is a C# convention (like `TryGetComponent`): the method may fail, and it tells us if it worked.

**Changing weapon** with the number keys and the mouse wheel:

```csharp
    private void ReadSlotKeys()
    {
        // Key.Digit1, Key.Digit2... are consecutive values of the Key enum, so Digit1 + i is the key of slot i.
        for (int i = 0; i < maxWeapons && i < 9; i++)
        {
            if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame)
            {
                SelectWeapon(i);
            }
        }
    }

    private void ReadMouseWheel()
    {
        float scroll = scrollAction.ReadValue<float>();
        if (scroll == 0f || weapons.Count < 2)
        {
            return;
        }

        // Wheel down = next slot, wheel up = previous slot. The % (remainder) goes back to the first slot after the last one.
        int step = scroll < 0f ? 1 : -1;
        int newIndex = (currentIndex + step + weapons.Count) % weapons.Count;
        SelectWeapon(newIndex);
    }

    private void SelectWeapon(int index)
    {
        // Ignore empty slots, and the slot that is already in the hand (unless there is no model yet).
        bool isSameWeapon = index == currentIndex && firstPersonModel != null;
        if (index >= weapons.Count || isSameWeapon)
        {
            return;
        }

        currentIndex = index;
        EquipCurrentWeapon();
        InventoryChanged?.Invoke();
    }
```

- **`Keyboard.current[Key.Digit1 + i]`** reads a key directly. An **enum** is a list of named numbers, and the digit keys are consecutive, so we can add `i`.
- The mouse wheel is an action of type **Value**: `ReadValue<float>()` gives `0` when the wheel does not move, a positive number when it goes up and a negative one when it goes down.
- **The `%` trick:** with 2 weapons, from slot 1 "next" is `(1 + 1 + 2) % 2 = 0`, the first slot again. We add `weapons.Count` so the number is never negative when we go back from slot 0.
- **`InventoryChanged?.Invoke()`** fires the event. The `?.` means "only if somebody is subscribed".

**Dropping the weapon in the hand:**

```csharp
    private void DropCurrentWeapon()
    {
        // The player always keeps at least one weapon.
        if (weapons.Count <= 1)
        {
            return;
        }

        WeaponSO droppedWeapon = weapons[currentIndex];
        Vector3 dropPosition = transform.position + transform.forward * dropDistance;
        Instantiate(droppedWeapon.PickupPrefab, dropPosition, Quaternion.identity);

        weapons.RemoveAt(currentIndex);

        // Select the weapon that is now in the same slot (or the last one).
        currentIndex = Mathf.Min(currentIndex, weapons.Count - 1);
        EquipCurrentWeapon();
        InventoryChanged?.Invoke();
    }
```

**`Instantiate(prefab, position, rotation)`** creates a copy of a prefab in the scene. This is why each weapon asset knows its pickup prefab.

**Equipping:** create the models of the current weapon in the two mounts.

```csharp
    /// <summary>
    /// Replaces the models in the mounts with the models of the current weapon.
    /// </summary>
    private void EquipCurrentWeapon()
    {
        if (firstPersonModel != null)
        {
            Destroy(firstPersonModel.gameObject);
            Destroy(thirdPersonModel.gameObject);
        }

        WeaponSO weapon = weapons[currentIndex];

        // First person: in front of the camera, at the pose of this weapon, on the FirstPersonWeapon layer (Step 6).
        firstPersonModel = Instantiate(weapon.ModelPrefab, firstPersonMount);
        firstPersonModel.transform.localPosition = weapon.FirstPersonPose.position;
        firstPersonModel.transform.localRotation = Quaternion.Euler(weapon.FirstPersonPose.rotation);
        SetLayer(firstPersonModel.gameObject, firstPersonMount.gameObject.layer);

        // Third person: at position 0 in its mount. WeaponArmIK moves the mount.
        thirdPersonModel = Instantiate(weapon.ModelPrefab, thirdPersonMount);
        // The third person camera is far away: a bigger muzzle flash, so it can be seen (Step 5).
        thirdPersonModel.MuzzleFlash.transform.localScale *= 2f;

        weaponShooter.Equip(weapon, firstPersonModel, thirdPersonModel);
        armIK.SetWeapon(weapon, thirdPersonModel);
        cameraModeSwitcher.RefreshWeaponVisibility();
    }

    private static void SetLayer(GameObject root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = layer;
        }
    }
}
```

- **`Instantiate(prefab, parent)`** creates the copy as a child of `parent`.
- The prefab is on the Default layer. The first person copy must be on the **FirstPersonWeapon** layer (all its children too), so only the overlay camera of Step 6 draws it.
- The inventory is the **coordinator**: it tells `Weapon` (stats and muzzle), `WeaponArmIK` (poses and grips) and `CameraModeSwitcher` (visibility). Each of those scripts keeps only one job.

**In the Inspector of `PlayerArmature > WeaponInventory`:** Max Weapons `2`, Starting Weapon = the `Pistol` asset, First Person Mount = `WeaponMountFPS`, Third Person Mount = `WeaponMountTPS`.

---

## Part 4 – The hotbar on the screen

### 12. The UI objects

We use **uGUI** (the Canvas system), like the crosshair of Step 3. Under **`OverlayCanvas`**:

```
OverlayCanvas
 └ WeaponHotbar            (Horizontal Layout Group + Content Size Fitter + WeaponHotbar)
    └ SlotTemplate         (Image + Layout Element: preferred width 160, height 44)
       └ Label             (Text: size 20, centred, white)
```

1. Right click `OverlayCanvas` > **Create Empty**, named **`WeaponHotbar`**. In its **Rect Transform**, open the anchor presets and choose **bottom right** holding **Shift + Alt** (this also moves the pivot to the corner). Set **Pos X** `-30` and **Pos Y** `30`.
2. Add a **Horizontal Layout Group** (Spacing `8`, check **Control Child Size** width and height, uncheck **Child Force Expand**). It puts its children in a row, one after the other.
3. Add a **Content Size Fitter** with **Preferred Size** in both directions: the hotbar grows with its slots.
4. Under it, **UI > Image** named **`SlotTemplate`**, with a **Layout Element** (Preferred Width `160`, Preferred Height `44`). Uncheck **Raycast Target**: the hotbar does not need clicks.
5. Under `SlotTemplate`, **UI > Legacy > Text** named **`Label`**: stretch it to fill the slot (anchor preset **stretch/stretch** with Alt), font size `20`, alignment centred, colour white.

> **Anchors:** a bottom right anchor keeps the hotbar in the corner whatever the screen size is.

### 13. The WeaponHotbar script

Create `Assets/Scripts/UI/WeaponHotbar.cs` and add it to `WeaponHotbar`:

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WeaponHotbar : MonoBehaviour
{
    [Tooltip("The player's inventory")]
    [SerializeField] private WeaponInventory inventory;
    [Tooltip("Hidden slot used as a template: an Image with a Text child")]
    [SerializeField] private Image slotTemplate;

    [Header("Colours")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.75f, 0.3f, 0.9f);
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.5f);
    [SerializeField] private Color emptyColor = new Color(0f, 0f, 0f, 0.25f);

    private readonly List<Image> slotImages = new List<Image>();
    private readonly List<Text> slotTexts = new List<Text>();

    private void Awake()
    {
        // One copy of the template per slot. The Horizontal Layout Group of this object puts them in a row.
        for (int i = 0; i < inventory.MaxWeapons; i++)
        {
            Image slot = Instantiate(slotTemplate, transform);
            slot.gameObject.SetActive(true);
            slotImages.Add(slot);
            slotTexts.Add(slot.GetComponentInChildren<Text>());
        }

        slotTemplate.gameObject.SetActive(false);
    }

    // Subscribe in OnEnable and unsubscribe in OnDisable: a destroyed object must not keep receiving events.
    private void OnEnable()
    {
        inventory.InventoryChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        inventory.InventoryChanged -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < slotImages.Count; i++)
        {
            WeaponSO weapon = inventory.GetWeapon(i);
            bool isSelected = weapon != null && i == inventory.CurrentIndex;

            // "1  Pistol", or only "2" when the slot is empty.
            slotTexts[i].text = weapon != null ? (i + 1) + "  " + weapon.WeaponName : (i + 1).ToString();

            if (isSelected)
            {
                slotImages[i].color = selectedColor;
            }
            else
            {
                slotImages[i].color = weapon != null ? normalColor : emptyColor;
            }
        }
    }
}
```

- **The template:** we design one slot by hand and the script makes as many copies as the inventory has slots. If you change Max Weapons to 3, the hotbar has 3 slots without touching the UI.
- **The event:** `inventory.InventoryChanged += Refresh` means "when the inventory changes, call my `Refresh` method". The hotbar does nothing in the frames where nothing changes. This is the **observer** pattern: the inventory does not know the hotbar exists; it just announces changes.
- **Always unsubscribe** (`-=`) in `OnDisable`. If not, the inventory would keep calling a hotbar that may no longer exist.

Drag `PlayerArmature` to **Inventory** and `SlotTemplate` to **Slot Template**.

---

## Part 5 – Third person: holding rifles with two hands

### 14. A change of idea: the script places the weapon, the hands follow it

In Step 3 the pistol was a **child of the right hand**: the IK moved the hand, and the pistol went with it. That is fine for a one-handed weapon, but a rifle needs **two** hands, and the left hand must be exactly on the weapon. If the weapon follows the right hand, the left hand must chase a moving target.

So now we turn it around:

1. **`WeaponArmIK` places the weapon.** It moves `WeaponMountTPS` (a child of the player root) to a position in front of the right shoulder, using the poses of the current weapon.
2. **The hands follow the weapon.** Each weapon has grip points (`RightHandGrip`, `LeftHandGrip`), and the IK takes **both hands** there. The pistol has only a right grip, so its left hand keeps the animation.

The poses are now **data of each weapon** (in the `WeaponSO`), not values of the script:

- **Guard Pose** (not shooting), relative to the right shoulder and the **body** direction. The pistol is low in front of the body. The rifles are **crossed over the body**: grip next to the right hip, muzzle pointing down to the left (rotation `(25, -60, 0)`: 25° down and 60° to the left), with the left hand on the handguard.
- **Aim Pose** (shooting), relative to the right shoulder and **where the player looks**. The rifles go to the shoulder (6 cm towards the chest, 14 cm lower so the stock rests against the shoulder, 30 cm forward), the barrel points at the crosshair, with **both arms half stretched**.

### 15. WeaponArmIK

Open `Assets/Scripts/Player/WeaponArmIK.cs`. The old hand fields (`armReach`, `handSideOffset`, `handRotationOffset`, the **Relaxed Pose** values, `weaponLength` and the raised reach and pitch) are replaced by a **Weapon Mount** field and a **Raised Pose** (`WeaponHoldPose`), and the script receives the weapon from the inventory:

```csharp
[Tooltip("Third person weapon mount: an empty child of the player. This script moves it, and the weapon model is inside it")]
[SerializeField] private Transform weaponMount;
```

```csharp
/// <summary>
/// Called by WeaponInventory when the player changes the weapon.
/// </summary>
public void SetWeapon(WeaponSO newWeapon, WeaponModel newModel)
{
    weapon = newWeapon;
    model = newModel;
    weaponLength = newModel.Muzzle.localPosition.magnitude;
}
```

`weaponLength` (from the pivot to the muzzle) is used by the wall check of Step 6: a sniper is much longer than a pistol, so it must raise sooner when we walk to a wall.

In **`OnAnimatorIK`**, we first place the weapon and then send the hands to its grips:

```csharp
private void OnAnimatorIK(int layerIndex)
{
    if (weapon == null || model == null)
    {
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
        return;
    }

    Quaternion aimRotation = GetAimRotation();
    UpdateAimAndRecoil();
    UpdateRaisedAmount(aimRotation);

    PlaceWeapon(aimRotation);

    // The hands go to the grips of the weapon. The grips are children of the weapon,
    // so they have already moved with it (and with its kickback animation).
    SetHandIK(AvatarIKGoal.RightHand, model.RightHandGrip);
    SetHandIK(AvatarIKGoal.LeftHand, model.LeftHandGrip);
}

private void SetHandIK(AvatarIKGoal hand, Transform grip)
{
    // No grip (the left hand of a pistol): weight 0, the hand keeps the animation.
    float handWeight = grip != null ? weight : 0f;
    animator.SetIKPositionWeight(hand, handWeight);
    animator.SetIKRotationWeight(hand, handWeight);

    if (grip != null)
    {
        animator.SetIKPosition(hand, grip.position);
        animator.SetIKRotation(hand, grip.rotation);
    }
}
```

**`PlaceWeapon`** uses the same three blends of Step 6 (guard ⇄ aim, recoil, raised next to a wall), but now it moves the **weapon** instead of the hand:

```csharp
private void PlaceWeapon(Quaternion aimRotation)
{
    Vector3 shoulder = rightShoulder.position;

    // The guard pose follows the body (only its horizontal rotation), the aim pose follows where the player looks.
    Quaternion bodyRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    Vector3 guardPosition = shoulder + bodyRotation * weapon.GuardPose.position;
    Quaternion guardRotation = bodyRotation * Quaternion.Euler(weapon.GuardPose.rotation);
    Vector3 aimPosition = shoulder + aimRotation * weapon.AimPose.position;
    // When aiming, the barrel points at the target under the crosshair (see section 16).
    Quaternion barrelRotation = Quaternion.LookRotation(GetCrosshairTarget() - aimPosition, aimRotation * Vector3.up);
    Quaternion aimPoseRotation = barrelRotation * Quaternion.Euler(weapon.AimPose.rotation);

    // 1. From guard to aim. Lerp blends two positions and Slerp two rotations: aimAmount 0 = guard, 1 = aim.
    Vector3 position = Vector3.Lerp(guardPosition, aimPosition, aimAmount);
    Quaternion rotation = Quaternion.Slerp(guardRotation, aimPoseRotation, aimAmount);

    // 2. Recoil: the weapon goes back along its barrel and turns up. recoilAmount goes back to 0, and the weapon with it.
    position -= rotation * Vector3.forward * (recoilDistance * recoilAmount);
    // Long weapons turn up less, so their muzzle rises about as much as the pistol's (recoilReferenceLength = 0.27 m).
    float pitch = recoilPitch * Mathf.Min(1f, recoilReferenceLength / weaponLength);
    rotation *= Quaternion.Euler(pitch * recoilAmount, 0f, 0f);

    // 3. Next to a wall the weapon turns up, close to the shoulder, so it does not go through the wall.
    Quaternion raisedRotation = aimRotation * Quaternion.Euler(raisedPose.rotation);
    Vector3 raisedPosition = shoulder + raisedRotation * raisedPose.position;
    position = Vector3.Lerp(position, raisedPosition, raisedAmount);
    rotation = Quaternion.Slerp(rotation, raisedRotation, raisedAmount);

    weaponMount.SetPositionAndRotation(position, rotation);
}
```

**How to read `shoulder + rotation * offset`:** multiplying a rotation by a vector **turns** the vector. `aimRotation * (-0.06, -0.14, 0.3)` means "16 cm down and 26 cm forward, *in the direction the player looks*". Adding it to the shoulder position gives a point in the world. When the player looks up, the vector turns up too, and the weapon follows.

The rest of the script (`UpdateAimAndRecoil`, `UpdateRaisedAmount`, `GetAimRotation`) works as in Step 6. The only change in the wall check is the distance: `weapon.AimPose.position.z + weaponLength`.

> **Remember:** **IK Pass** must be enabled in the Base Layer of `PlayerArmature.controller` (Step 3), or `OnAnimatorIK` is never called.

### 16. The barrel points at the crosshair

The third person camera is **over the right shoulder**, not behind the weapon. If the weapon points straight forward, the bullet (which goes from the muzzle to the point under the crosshair, Step 4) leaves the barrel **at an angle**, and the tracer looks like it comes out of the side of the weapon. With a long rifle this is very visible.

The fix, like in Fortnite: when aiming, **turn the weapon so its barrel points at the point under the crosshair**. Then the bullet, the tracer and the barrel are on the same line.

```csharp
[Tooltip("When aiming, the barrel points at the target under the crosshair, at least this far (m), so a very close target does not turn the weapon too much")]
[SerializeField] private float minAimDistance = 4f;
[Tooltip("Distance (m) used when the crosshair is on the sky")]
[SerializeField] private float maxAimDistance = 100f;
```

```csharp
/// <summary>
/// The point under the crosshair (centre of the screen), like phase 1 of the shot in Weapon:
/// a ray from the camera forward. It is never closer than minAimDistance.
/// </summary>
private Vector3 GetCrosshairTarget()
{
    Transform cameraTransform = Camera.main.transform;
    float distance = maxAimDistance;
    if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, maxAimDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
    {
        distance = Mathf.Max(hit.distance, minAimDistance);
    }

    return cameraTransform.position + cameraTransform.forward * distance;
}
```

In `PlaceWeapon`, **`Quaternion.LookRotation(direction, up)`** builds the rotation that makes the forward axis (Z, the barrel) point in `direction`. The `up` vector says which way is up, so the weapon does not roll.

### 17. Elbow hints: room for the stock

The first version of the rifle pose put the stock of the machine gun **through the right arm**: the arm hung down from the shoulder, exactly where the stock was. A real shooter **raises the right elbow** to the side, and the stock fits between the arm and the chest.

Humanoid IK lets us choose how a joint bends with an **IK hint**. The hand goes to its target (the grip), and the elbow bends **towards the hint**:

```csharp
[Header("Two-Handed Weapons")]
[Tooltip("Where the right elbow points when aiming a rifle, relative to the right shoulder: up and out, so the arm leaves room for the stock")]
[SerializeField] private Vector3 rightElbowHint = new Vector3(0.4f, -0.25f, -0.1f);
[Tooltip("Where the left elbow points when holding a rifle, relative to the left shoulder: down, under the weapon")]
[SerializeField] private Vector3 leftElbowHint = new Vector3(0f, -0.45f, 0.2f);
```

```csharp
private void SetElbowHints(Quaternion aimRotation)
{
    bool isTwoHanded = model.LeftHandGrip != null;
    float rightWeight = isTwoHanded ? weight * aimAmount * (1f - raisedAmount) : 0f;
    float leftWeight = isTwoHanded ? weight : 0f;

    animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, rightWeight);
    animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightShoulder.position + aimRotation * rightElbowHint);
    animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, leftWeight);
    animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftShoulder.position + aimRotation * leftElbowHint);
}
```

`OnAnimatorIK` calls `SetElbowHints(aimRotation)` after the two `SetHandIK`. The right hint only works while aiming (`aimAmount`), and not next to a wall (`1 - raisedAmount`). With a pistol both weights are 0. We also moved the rifle aim pose 6 cm towards the chest (`x = -0.06`), so the stock rests in front of the shoulder.

### 18. A softer kick for rifles: Animator Override Controller

The kickback clip of Step 6 turns the weapon **12° up**. On the pistol the muzzle rises about 5 cm, but on a rifle of 0.7 m it rises about **14 cm**. And the machine gun shoots every 0.1 s, so it was **always** raised, and the shots came out of a muzzle far above the aim line.

We do not need a new Animator Controller: an **Animator Override Controller** uses the states of another controller and **replaces some of its clips**.

1. In `Assets/Animations/Weapon`, duplicate `Shoot` (**Ctrl+D**) and name it **`ShootRifle`**. Open it in the Animation window and change the kick key: Position `(0, 0.005, -0.05)`, Rotation `(-3, 0, 0)`, at `0.04` s, and move the last key to `0.15` s (a short kick, so it is back before the next shot).
2. **Right click > Create > Animation > Animator Override Controller**, named **`WeaponRifle`**. Drag `Weapon` to its **Controller** field: the list shows the original clips. Next to `Shoot`, drag **`ShootRifle`**.
3. In the `MachineGun` and `Sniper` prefabs, select `Kickback` and drag `WeaponRifle` to the **Controller** of its Animator.

`WeaponModel` still calls `Animator.Play("Shoot", 0, 0f)`: the state is the same, only the clip changes.

The recoil of `WeaponArmIK` has the same problem, so `PlaceWeapon` turns long weapons up less (see `recoilReferenceLength` in the code above): their muzzle rises about as much as the pistol's.

### 19. How to find good poses and grips

The values in the tables were found by testing. To tune your own:

1. Press **Play**, pick up a rifle, press **M** for third person.
2. Select the weapon asset (for example `MachineGun`) and change **Guard Pose** and **Aim Pose** while playing: the character changes at once, because `WeaponArmIK` reads the asset every frame. To see the aim pose, keep shooting.
3. To move a hand, select `WeaponMountTPS > MachineGun(Clone) > Kickback > LeftHandGrip` and move it in the Scene view: the left hand follows it.
4. **Changes to an asset are kept after Play mode** (it is a file, not a scene object). Changes to the `(Clone)` objects are lost: copy the final grip values into the prefab.

Tips: if an arm is completely stretched and the hand does not reach its grip, the weapon is too far from the shoulder; bring the pose closer (smaller `z`). The left hand needs to reach the handguard, so keep the rifle near the body.

---

## 20. Try it

Press **Play**:

- You start with the **pistol**. The hotbar shows `1 Pistol` (highlighted) and an empty slot `2`.
- Walk to the floating **machine gun**: it goes to slot 2 and to your hands. In third person (**M**) the character holds it with both hands, crossed over the body.
- Hold the left mouse button: the machine gun **keeps shooting** (10 shots per second) and the character puts it on the shoulder with both arms stretched. A robot falls after 3 hits.
- Press **1** and **2**, or move the **mouse wheel**: the weapon changes and the hotbar shows it.
- Walk to the **sniper**: the inventory is full, so nothing happens and the Console says *"Inventory full: drop a weapon with G..."*.
- Press **G**: the weapon in your hand appears floating in front of you. Now walk to the sniper and pick it up. One shot is enough to destroy a robot.
- Drop weapons until you have one: **G** does nothing, you always keep one weapon.
- In first person, check that each weapon looks good in front of the camera, and walk to a wall with the sniper in third person: it raises before touching the wall.

---

## Shortcut for the teacher: build it automatically

All the steps can be done automatically with [`Assets/Scripts/Editor/Step7WeaponsBuilder.cs`](../Assets/Scripts/Editor/Step7WeaponsBuilder.cs):

**Tools > FPS TPS > Step 7 - Add Weapon Pickups and Inventory**

It creates the three weapon assets (`Assets/ScriptableObjects/Weapons`), the three weapon prefabs (`Assets/Prefabs/Weapons`) and the three pickup prefabs (`Assets/Prefabs/Pickups`). In the scene it deletes `PistolFPS` and `PistolTPS`, creates `WeaponMountFPS` and `WeaponMountTPS`, adds and fills in `WeaponInventory`, connects `CameraModeSwitcher` and `WeaponArmIK`, builds the hotbar under `OverlayCanvas`, and places the machine gun and the sniper in the level under `Pickups`. It can be run again safely.

> Run it after the tools of Steps 3–6. After Step 7, do not run the tools of Steps 3–6 again: they look for `PistolFPS` and `PistolTPS`, which no longer exist.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Scripts/Weapons/WeaponSO.cs` | ScriptableObject with the data of a weapon: stats, prefabs and poses (`WeaponHoldPose`) |
| `Assets/ScriptableObjects/Weapons/*.asset` | One asset per weapon: `Pistol`, `MachineGun`, `Sniper` |
| `Assets/Scripts/Weapons/WeaponModel.cs` | Root of each weapon prefab: muzzle, flash, kickback Animator and hand grips; `PlayShootEffects()` |
| `Assets/Prefabs/Weapons/*.prefab` | The weapon models, used in first and third person |
| `Assets/Scripts/Weapons/WeaponPickup.cs` | Trigger that gives its weapon to the player (`OnTriggerEnter` + `TryAddWeapon`) |
| `Assets/Scripts/Weapons/SpinMotion.cs` | Turns the pickup; with `HoverMotion` (Step 2) it floats |
| `Assets/Prefabs/Pickups/*.prefab` | The floating weapons of the level |
| `Assets/Scripts/Weapons/WeaponInventory.cs` | List of weapons with max slots, keys 1/2/3, mouse wheel, drop with G, and creation of the models; `InventoryChanged` event |
| `Assets/Scripts/UI/WeaponHotbar.cs` | Hotbar at the bottom right, built from a template and updated by the event |
| `Assets/Scripts/Weapons/Weapon.cs` | Stats from the current `WeaponSO`: damage, range, fire rate and automatic fire |
| `Assets/Scripts/Player/WeaponArmIK.cs` | Places the third person weapon (guard, aim with the barrel at the crosshair, recoil, raised), takes both hands to its grips and bends the elbows with IK hints |
| `Assets/Animations/Weapon/ShootRifle.anim`, `WeaponRifle.overrideController` | Softer kickback for the rifles: an Animator Override Controller that replaces the `Shoot` clip |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | Also hides the third person weapon in first person (`RefreshWeaponVisibility`) |
| `WeaponMountFPS`, `WeaponMountTPS` | Empty objects where the weapon models are created |
| `Assets/Scripts/Editor/Step7WeaponsBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** a **ScriptableObject** stores the data of each weapon as an asset, so new weapons need no code; **prefabs** and **`Instantiate`** create the weapons during the game; a **trigger** with **`OnTriggerEnter`** detects the player; a **`List`** with a max size and the **`%`** operator make the inventory and the wheel; a **C# event** tells the UI when to update; and in third person the script **places the weapon** and the **IK takes both hands to its grips**, so one system works for pistols and rifles.
