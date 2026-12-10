# Step 4 – Raycast, Shoot Input and Enemy Health

**Goal:** At the end of this step the player can **shoot** with the left mouse button. Each shot is an invisible ray from the centre of the screen. The robots have **health**: after **3 hits** they are destroyed. It works the same in first and third person.

**What you will learn:**

- What a **raycast** is, and how to use `Physics.Raycast` to know what is in front of the camera.
- What the **`out`** keyword means in C#.
- What a **LayerMask** is, and how to make a raycast ignore some objects (our own player).
- How to read a mouse button with the **Input System** without modifying the Starter Assets.
- How to give health to an enemy with an **EnemyHealth** component and a public `TakeDamage` method.
- How to find a component on the object we hit with **`TryGetComponent`**, and why the `?.` operator is not safe with Unity objects.
- How to draw a glowing **tracer** for each shot with a **LineRenderer** and a coroutine.
- How third person shooters like Fortnite aim: the body faces the camera and the shot has **two phases** (camera, then weapon).

---

## 1. What is a raycast?

A **raycast** sends an **invisible ray** from a point in a direction, and tells us if the ray hits a **collider** on its way. If it does, it gives us information about the hit: which collider, the exact point, the distance...

For a shooter it is perfect:

- **Origin:** the position of the camera.
- **Direction:** the forward direction of the camera, which points to the **centre of the screen** (where the crosshair is).
- **Result:** the first collider in front of us: a wall, the floor or a robot.

Raycasts are cheap: a game can send many of them every frame.

### The `out` keyword

A C# method normally returns **one** value. `Physics.Raycast` needs to give us two things: **whether** it hit something (a `bool`), and **what** it hit (a `RaycastHit`). It returns the `bool`, and writes the `RaycastHit` in a variable that we pass with the keyword **`out`**:

```csharp
RaycastHit hit;   // 1. We declare the variable

if (Physics.Raycast(origin, direction, out hit, maxDistance))   // 2. The method fills it
{
    Debug.Log(hit.collider.name);   // 3. We use it
}
```

`out` means: "this parameter is an **output**: the method will write a value in it". Many Unity methods use `out` (we already used one in Step 2: `NavMesh.SamplePosition(..., out NavMeshHit hit, ...)`).

You can also declare the variable inside the call: `out RaycastHit hit`.

---

## 2. Where does the shooting script go?

The script that shoots is called **`Weapon`**. In our project it goes on **`PlayerArmature`**, not on a pistol model. Why?

- We have **two pistol models** (Step 3), and they are only **visual**: `PistolFPS` is even **deactivated** in third person. A script on a deactivated object does not run its `Update`.
- The ray starts at the **main camera**, which is the same in both views. So the shooting logic does not depend on which model is visible: **one script works in FPS and in TPS**.

---

## 3. The Player layer

In third person the camera is **behind** the character. The ray from the camera to the crosshair passes **very close to the character's body**, and could hit our own collider (the `CharacterController` of the player). We must tell the raycast to **ignore the player**.

Every GameObject has a **layer**. A **LayerMask** is a list of layers (each layer is one bit of an `int`). `Physics.Raycast` can receive a LayerMask and then it only hits colliders on those layers.

`PlayerArmature` (from the Starter Assets) is already on **layer 8**, but that layer has no name. Let's give it one:

1. Select `PlayerArmature`. In the top of the Inspector, open the **Layer** drop-down and choose **Add Layer...**.
2. In **User Layer 8**, write **`Player`**.
3. Select `PlayerArmature` again: its **Layer** now shows `Player`. We do not change anything on the object: it was already on layer 8, now the layer has a name.

---

## 4. The shoot input

The Starter Assets read the input in `StarterAssetsInputs.cs` with the action map `StarterAssets.inputactions`. We could add a **Shoot** action there, but **we do not modify the Starter Assets** (if we update the package, our changes are lost).

Instead, we do the same as in Step 1 with the **M** key: we declare an **`InputAction` in our own script**:

```csharp
[SerializeField] private InputAction shootAction =
    new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");
```

- `"<Mouse>/leftButton"` is the default binding: the **left mouse button**.
- Because the field is serialized, the action appears in the Inspector. Click the **+** of the action to add more bindings, for example **`<Gamepad>/rightTrigger`** (Path > Gamepad > Right Trigger).
- Actions created in code are disabled by default: we enable them in `OnEnable` and disable them in `OnDisable`.

To shoot **once per click**, we use `WasPressedThisFrame()`: it is `true` only in the frame when the button goes down. If you keep the button pressed, it does not shoot again.

---

## 5. The Weapon script

Create the folder `Assets/Scripts/Weapons` and inside it a new **MonoBehaviour Script** called **`Weapon`**. Add it to **`PlayerArmature`**.

```csharp
public class Weapon : MonoBehaviour
{
    [Header("Shot")]
    [SerializeField] private int damageAmount = 1;
    [SerializeField] private float range = 100f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Input")]
    [SerializeField] private InputAction shootAction = new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");

    private void OnEnable()  { shootAction.Enable(); }
    private void OnDisable() { shootAction.Disable(); }

    private void Update()
    {
        // WasPressedThisFrame is true only in the frame the button goes down: one click, one shot.
        if (!shootAction.WasPressedThisFrame())
        {
            return;
        }

        Shoot();
    }

    private void Shoot()
    {
        Transform cameraTransform = Camera.main.transform;
        RaycastHit hit;

        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        Debug.Log("Hit: " + hit.collider.name);
        Debug.DrawLine(cameraTransform.position, hit.point, Color.red, 1f);

        if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
        {
            enemyHealth.TakeDamage(damageAmount);
        }
    }
}
```

Let's look at the important parts:

1. **`Camera.main`** is the camera with the tag **MainCamera** (our `MainCamera`, controlled by the CinemachineBrain). Unity caches it, so calling it every time is cheap.
2. **`Physics.Raycast(origin, direction, out hit, range, hitLayers, QueryTriggerInteraction.Ignore)`**:
   - `range`: the max distance of the ray (100 m). You could use `Mathf.Infinity` for "no limit".
   - `hitLayers`: the layers the ray can hit.
   - `QueryTriggerInteraction.Ignore`: the ray goes through **trigger** colliders (invisible zones), it only hits solid objects.
3. **We put the raycast inside the `if`.** When we shoot at the **sky**, there is no collider, `Physics.Raycast` returns `false` and we return. If we read `hit.collider.name` without checking, we would get a **NullReferenceException**: `hit.collider` is `null` when nothing was hit.
4. **`Debug.DrawLine`** draws the shot in red in the **Scene** view for 1 second. It is only a help while we develop: it is not visible in the game.
5. **Early return:** `if (!...) return;` exits the method at the start. This way the main code is not inside several nested `if` blocks, and it is easier to read.

### Configure the Hit Layers

Select `PlayerArmature`, and in the **Weapon** component open **Hit Layers**: select **Everything**, and then **uncheck `Player`**. Now the shots hit everything except our own body.

### Try it

Open the **Console** (Window > General > Console) and press **Play**. Click on the floor, the walls, the boxes, the robot: the Console shows the name of each collider you hit. Click on the sky: nothing happens, and there is no error.

> The robot already has a **Capsule Collider** on its root (we added it in Step 2): the ray hits it. The **NavMeshAgent** is not a collider for raycasts.

---

## 6. Enemy health

Create `Assets/Scripts/Enemies/EnemyHealth.cs`:

```csharp
public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int startingHealth = 3;

    private int currentHealth;

    private void Awake()
    {
        currentHealth = startingHealth;
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}
```

- **`startingHealth`** is the health we choose in the Inspector (3). **`currentHealth`** is the health during the game: it starts with the value of `startingHealth` in `Awake`.
- **`TakeDamage`** is **public**, so other scripts (the `Weapon`) can call it. But `currentHealth` is **private**: nobody can change the health without going through `TakeDamage`. This is called **encapsulation**.
- We use `<= 0` and not `== 0`: if a weapon does 2 damage to an enemy with 1 health, the health becomes -1, and the enemy must die too.
- **`Destroy(gameObject)`** removes the robot from the scene.

Open the prefab **`Assets/Prefabs/Enemies/HoveringRobot`** (double click) and add **Enemy Health** to its **root** (the object with the Capsule Collider). All the robots in the scene get it.

### From the hit to the damage: TryGetComponent

In `Weapon.Shoot`, after the raycast:

```csharp
if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
{
    enemyHealth.TakeDamage(damageAmount);
}
```

**`TryGetComponent`** looks for a component on the object we hit. It returns `true` if it finds it, and gives it to us with **`out`** (again!). If we hit a wall, there is no `EnemyHealth`, it returns `false` and we do nothing.

> **Why not `enemyHealth?.TakeDamage(...)`?** In plain C#, the **null-conditional operator** `?.` calls the method only if the object is not `null`. But Unity objects can be "**fake null**": a destroyed object, or (in the Editor) the result of a `GetComponent` that found nothing, are `== null` for Unity, but **not** for the `?.` operator. So `?.` can call a method on an object that does not exist, and we get an exception. With Unity objects, use `TryGetComponent`, or `if (x != null)`.

`damageAmount` is a serialized field (1): later, each weapon can do a different damage (a sniper could do 3).

---

## 7. More robots to shoot

To test it better, add more robots from the prefab: drag `HoveringRobot` from `Assets/Prefabs/Enemies` into the `Enemies` object of the scene. For example:

- One on the floor at `(-8, 0, 15)`.
- One on top of the **JumpPlatform** of Step 2, at `(6.5, 1.07, 0.5)`.

> The robots stop **2 m** from the player while chasing (**Chase Stopping Distance** of `EnemyAI`, Step 2), so they do not push us.

---

## 8. A visual tracer: see where you shoot

The ray is invisible, and `Debug.DrawLine` is only visible in the Scene view. Let's add a **tracer**: a short glowing line from the **muzzle** of the weapon to the hit point, that disappears in a fraction of a second.

```
Ray (invisible):  camera ──────────────────► hit point     (decides WHAT we hit)
Tracer (visual):  muzzle ──────────────────► hit point     (only shows the shot)
```

The ray still starts at the camera (the crosshair decides where the shot goes), but the tracer starts at the weapon, so it looks like the bullet leaves the barrel.

### The muzzle points

Each pistol needs a point at the end of its barrel:

1. Select `FirstPersonCamera > PistolFPS` and create an empty child: **`Muzzle`**, **Position** `(0, 0.11, 0.25)`. In weapon space +Z is the barrel direction (Step 3), so this point is in front of the barrel.
2. Do the same in `Right_Hand > PistolTPS`: another **`Muzzle`** with the same Position.

### The tracer material

The tracer must glow, without lights or shadows:

1. In `Assets/Materials`, **right click > Create > Material**. Name it **`ShotTracer`**.
2. **Shader:** `Universal Render Pipeline/Unlit` (it is not affected by lights).
3. **Base Map** colour: orange, and in the HDR colour picker set the **Intensity** to about **2** (a value brighter than 1). The **Bloom** of Step 2 (threshold 1) makes it glow.

### The ShotTracer script

1. Create an empty object in the scene root: **`ShotTracer`**.
2. **Add Component > Line Renderer**. A **LineRenderer** draws a line through a list of points.
   - **Materials:** `ShotTracer`.
   - **Cast Shadows:** Off, **Receive Shadows:** off.
   - Disable the component (uncheck it): the script enables it only when we shoot.
3. Create `Assets/Scripts/Weapons/ShotTracer.cs` and add it to the same object:

```csharp
[RequireComponent(typeof(LineRenderer))]
public class ShotTracer : MonoBehaviour
{
    [SerializeField] private float duration = 0.08f;
    [SerializeField] private float startWidth = 0.02f;

    private LineRenderer line;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;   // the two points are world positions
        line.positionCount = 2;
        line.enabled = false;
    }

    public void Show(Vector3 start, Vector3 end)
    {
        // A new shot replaces the previous tracer.
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(Fade(start, end));
    }

    private IEnumerator Fade(Vector3 start, Vector3 end)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.enabled = true;

        float time = 0f;
        while (time < duration)
        {
            // From startWidth to 0: the line gets thinner every frame.
            line.widthMultiplier = Mathf.Lerp(startWidth, 0f, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        line.enabled = false;
        fadeCoroutine = null;
    }
}
```

- `Show` puts the two points of the line and starts a **coroutine** (we saw them in Step 2) that makes the line thinner every frame with `Mathf.Lerp`, and hides it after `duration` seconds (0.08 s: a flash).
- If we shoot again before the tracer disappears, `StopCoroutine` stops the old one, and the new shot starts its own.

### Weapon: show the tracer

In `Weapon` we add three references and a small method:

```csharp
[Header("Visual")]
[SerializeField] private ShotTracer shotTracer;
[SerializeField] private Transform firstPersonMuzzle;
[SerializeField] private Transform thirdPersonMuzzle;
```

```csharp
private void ShowTracer(Vector3 endPoint)
{
    if (shotTracer == null)
    {
        return;
    }

    // The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
    Transform muzzle = firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy
        ? firstPersonMuzzle
        : thirdPersonMuzzle;

    if (muzzle != null)
    {
        shotTracer.Show(muzzle.position, endPoint);
    }
}
```

And in `Shoot` we call it in both cases, so we also see the shots that hit nothing:

```csharp
if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, range, hitLayers, QueryTriggerInteraction.Ignore))
{
    // Nothing hit (the sky): the tracer goes to the max range of the weapon.
    ShowTracer(cameraTransform.position + cameraTransform.forward * range);
    return;
}

ShowTracer(hit.point);
```

Now that we can see the shots in the game, we remove the `Debug.DrawLine` line.

Finally, select `PlayerArmature` and in **Weapon** drag: `ShotTracer` to **Shot Tracer**, `PistolFPS > Muzzle` to **First Person Muzzle** and `PistolTPS > Muzzle` to **Third Person Muzzle**.

---

## 9. Third person aiming like Fortnite

If you play in third person now, you find a problem. `ThirdPersonController` turns the character towards the direction it **moves**, and the camera can orbit freely around it. Stand still, turn the camera to the side and shoot: the ray goes to the crosshair, but the character is looking somewhere else. The bullet leaves the pistol sideways, or even backwards.

Third person shooters like **Fortnite** solve it with three ideas:

1. **The character always faces where the camera looks.** When you move to the side or backwards, the character does not turn: it keeps looking forward.
2. **There is a crosshair in third person too**, in the centre of the screen.
3. **The shot has two phases:**

```
Phase 1 – Aim:     camera ──────────────────────► point under the crosshair   (WHAT do we aim at?)
Phase 2 – Bullet:          weapon ──────────────► that point                   (the real shot)
```

If something is between the weapon and the target (a corner, a box), the bullet hits it, even if the camera can see the target over it. Without phase 2 we could shoot through walls that cover the weapon but not the camera.

> **A trade-off:** the robot of the Starter Assets only has forward walk and run animations (no *strafe* animations). When you move to the side or backwards, it looks like it slides. It is fine for our game. A later improvement could add strafe animations (for example from Mixamo).

### The body faces the camera

`CameraModeSwitcher` already turns the body towards the camera in first person (Step 1). We add an option to do it in third person too:

```csharp
[Header("Third Person")]
[Tooltip("Third person: the body always faces the camera direction (like Fortnite), so the weapon points at the crosshair")]
[SerializeField] private bool faceCameraInThirdPerson = true;
```

```csharp
// In third person this is a design choice: with the body always facing the camera, the shots go
// where the weapon points. Side and back movement look like sliding (no strafe animations).
if (currentMode == CameraMode.FirstPerson || faceCameraInThirdPerson)
{
    FaceCameraDirection();
}
```

Remember that `CameraModeSwitcher` has `[DefaultExecutionOrder(100)]`: it runs after `ThirdPersonController`, so our rotation wins. The movement does not change: `ThirdPersonController` still moves the character in the direction of the keys, relative to the camera. The arm IK of Step 3 points the arm forward from the body, so now the pistol also points at the crosshair.

### The crosshair in both views

In Step 3 the crosshair was in the **First Person Only Objects** list of `CameraModeSwitcher`, so it was hidden in third person. Select `PlayerArmature`, remove `Crosshair` from that list, and make sure the `Crosshair` object is **active** (checkbox at the top of the Inspector).

### Weapon: shoot in two phases

We change `Shoot` and split it into small methods:

```csharp
private void Shoot()
{
    Transform muzzle = GetActiveMuzzle();

    // Without a muzzle (not set in the Inspector) we shoot from the camera, as before.
    Vector3 origin = muzzle != null ? muzzle.position : Camera.main.transform.position;
    Vector3 targetPoint = GetAimPoint(origin);
    Vector3 toTarget = targetPoint - origin;

    // The bullet ray goes a little further than the target point, so it reaches the surface we aimed at.
    float distance = toTarget.magnitude + 0.1f;
    Vector3 direction = toTarget.normalized;

    RaycastHit hit;
    if (!Physics.Raycast(origin, direction, out hit, distance, hitLayers, QueryTriggerInteraction.Ignore))
    {
        ShowTracer(origin, targetPoint);
        return;
    }

    ShowTracer(origin, hit.point);
    Debug.Log("Hit: " + hit.collider.name);

    // If what we hit has an EnemyHealth component, it takes damage.
    if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
    {
        enemyHealth.TakeDamage(damageAmount);
    }
}
```

- `targetPoint - origin` is the **vector** from the weapon to the target. Its `magnitude` is the distance, and `normalized` is the direction (length 1), which is what `Physics.Raycast` needs.

**Phase 1**, the point under the crosshair:

```csharp
private Vector3 GetAimPoint(Vector3 weaponPosition)
{
    Transform cameraTransform = Camera.main.transform;

    // In third person the camera is behind the player. We start the aim ray at the depth of the weapon,
    // so an enemy between the camera and the weapon is not chosen as the target (the bullet would go backwards).
    // Vector3.Dot gives how far the weapon is from the camera along the camera's forward direction.
    float weaponDepth = Mathf.Max(0f, Vector3.Dot(weaponPosition - cameraTransform.position, cameraTransform.forward));
    Vector3 aimStart = cameraTransform.position + cameraTransform.forward * weaponDepth;

    if (Physics.Raycast(aimStart, cameraTransform.forward, out RaycastHit aimHit, range, hitLayers, QueryTriggerInteraction.Ignore))
    {
        return aimHit.point;
    }

    // Aiming at the sky: a point far away, at the max range of the weapon.
    return aimStart + cameraTransform.forward * range;
}
```

Why not start the aim ray at the camera? In third person the camera is about 4 m behind the player. A robot that comes close to the player's side can be **between the camera and the weapon**: the camera ray would choose it, and the bullet would go backwards from the pistol. So the aim ray starts at the same depth as the weapon: we only look for targets in front of it.

```
camera              weapon depth
  ● - - - - - - - - - - |─────────────────► aim ray (only this part counts)
          robot here    |
          is ignored   weapon
```

`Vector3.Dot(a, b)` with `b` of length 1 gives the length of `a` measured along `b`. Here: how far in front of the camera the weapon is.

`out RaycastHit aimHit` declares the variable in the same line where it is used: it is the same as declaring `RaycastHit aimHit;` before.

The other two methods are small:

```csharp
private Transform GetActiveMuzzle()
{
    if (firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy)
    {
        return firstPersonMuzzle;
    }

    return thirdPersonMuzzle;
}

private void ShowTracer(Vector3 start, Vector3 end)
{
    if (shotTracer != null)
    {
        shotTracer.Show(start, end);
    }
}
```

The tracer now follows the **real bullet**: from the muzzle to the point the bullet reached.

In first person nothing changes in practice: the camera and the weapon are almost in the same place, so both rays go the same way.

---

## 10. The enemy keeps its distance

When a robot chases you and stops next to you, your hand and pistol go inside it. In Step 2 we gave it a stopping distance of 2 m (`chaseStoppingDistance`), so why does it get so close?

The `NavMeshAgent` only **starts to brake** when it reaches its stopping distance. When it chases at 4.5 m/s with an acceleration of 12, it needs almost 1 m to brake (speed² / (2 × acceleration) = 4.5² / 24 ≈ 0.84 m). So it stops at about 1.15 m from the player, not 2 m.

We fix it in `EnemyAI` in two ways:

1. We **stop the agent ourselves** when it is close enough.
2. We make the distance a bit bigger: **Chase Stopping Distance = 2.5** (in the script and in the `HoveringRobot` prefab).

```csharp
private void UpdateChase()
{
    float distanceToPlayer = Vector3.Distance(transform.position, player.position);

    // We stop the agent ourselves. The NavMeshAgent only starts to brake when it reaches its stopping distance,
    // and at chase speed it needs almost 1 m to brake: it would end up stuck to the player.
    if (distanceToPlayer <= chaseStoppingDistance)
    {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        // A stopped agent does not rotate by itself: face the player.
        FacePlayer();
        return;
    }

    // The player moves, so we update the destination every frame.
    agent.isStopped = false;
    agent.SetDestination(player.position);
}
```

- `agent.isStopped = true` stops the agent on its path, and `agent.velocity = Vector3.zero` removes the speed it had, so it does not slide.
- When the player moves away, `isStopped = false` lets it chase again.
- In `EnterState`, the Patrol state sets `agent.isStopped = false`, so the robot does not stay frozen when it goes back to patrolling.

---

## 11. Try it

Press **Play**:

- **First person:** aim at a robot with the crosshair and click 3 times: a glowing line goes from the pistol to the crosshair with each shot, and the robot disappears. The Console shows `Hit: HoveringRobot` for each shot.
- Press **M** and play in **third person**: turn the camera to the side, or behind you, and the character turns with it. The crosshair is in the centre of the screen and the line leaves the pistol in the character's hand towards it. The shots never hit your own body.
- Hide a robot behind a box, so that the camera can see it but the pistol cannot: the bullet hits the box.
- Shoot at the sky: the line goes far away, nothing is hit, and there are no errors.
- Keep the button pressed: only one shot. Each click is one shot.
- Let a robot chase you and stand still: it stops about 2.5 m away, and your pistol does not go inside it.

**Tip:** to look at the tracer slowly, select `ShotTracer` while playing and set **Duration** to `1`.

---

## Shortcut for the teacher: build it automatically

All the scene steps can be done automatically with [`Assets/Scripts/Editor/Step4ShootingBuilder.cs`](../Assets/Scripts/Editor/Step4ShootingBuilder.cs):

**Tools > FPS TPS > Step 4 - Add Shooting and Enemy Health**

It names layer 8 `Player`, adds `Weapon` to `PlayerArmature` (with the `Player` layer unchecked in Hit Layers), creates the tracer (`Muzzle` points, `ShotTracer` material and object), shows the crosshair in both views, adds `EnemyHealth` to the `HoveringRobot` prefab and places two more robots. It can be run again safely.

---

## Summary

| File / Object | Role |
|---|---|
| Layer 8 `Player` | Layer of `PlayerArmature`, ignored by the shots |
| `Assets/Scripts/Weapons/Weapon.cs` | Reads the shoot button and shoots in two phases: the point under the crosshair (from the camera), then a ray from the muzzle to that point; damages the enemy it hits |
| `Assets/Scripts/Enemies/EnemyHealth.cs` | Health of an enemy: `TakeDamage`, and `Destroy` when it reaches 0 |
| `PlayerArmature` → `Weapon` | The shooting logic lives on the player, so it works in both views |
| `HoveringRobot` prefab → `EnemyHealth` | Each robot has 3 health |
| `Assets/Scripts/Weapons/ShotTracer.cs` + `ShotTracer` object | Glowing line (LineRenderer) from the muzzle to the hit point |
| `Assets/Materials/ShotTracer.mat` | Unlit HDR material of the tracer (glows with Bloom) |
| `PistolFPS > Muzzle`, `PistolTPS > Muzzle` | End of the barrel of each pistol model: where the tracer starts |
| `CameraModeSwitcher` → Face Camera In Third Person | The body always faces the camera in third person (like Fortnite) |
| `Crosshair` | Now visible in both views (removed from First Person Only Objects) |
| `Assets/Scripts/Enemies/EnemyAI.cs` | The robot stops by itself at 2.5 m (Chase Stopping Distance) instead of sliding into the player |
| `Assets/Scripts/Editor/Step4ShootingBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** a **raycast** answers the question "what is in front of me?"; **`out`** lets a method give back more than one value; a **LayerMask** chooses what the ray can hit; and a public method like **`TakeDamage`** is the door other scripts use to change an enemy's private health. In third person, the **two-phase shot** (the camera decides the target, the weapon fires the bullet) makes every shot make sense.
