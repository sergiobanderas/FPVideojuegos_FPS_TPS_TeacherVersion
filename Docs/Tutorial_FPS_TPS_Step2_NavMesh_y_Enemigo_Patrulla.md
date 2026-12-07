# Step 2 – NavMesh and a Patrolling Enemy

**Goal:** At the end of this step, `Level1` has a **NavMesh** covering the whole level and a **hovering robot enemy** with a glowing material. The robot **patrols** the level, and when the player gets **closer than 10 meters** it **chases** them.

**What you will learn:**

- What a **NavMesh** is and how to bake it with the **NavMeshSurface** component (AI Navigation package).
- How to exclude objects from the NavMesh with **NavMeshModifier**.
- How to set up a material with **emission** in URP, and how to make it glow with **Bloom**.
- How to build an enemy **prefab** with a root object and a visual child.
- How to move a character with a **NavMeshAgent**.
- How to program a simple AI with a **state machine** (Patrol / Chase).

---

## 1. Install the AI Navigation package

In Unity 6, the NavMesh tools come in a package.

1. Open **Window > Package Manager**.
2. Select **Unity Registry**, search for **AI Navigation** and click **Install**.

It adds the components `NavMeshSurface`, `NavMeshModifier`, `NavMeshModifierVolume` and `NavMeshLink`. The `NavMeshAgent` component is part of the engine.

---

## 2. Bake the NavMesh for the whole level

A **NavMesh** (navigation mesh) is a simplified map of the surfaces where characters can walk. Unity calculates it from the level geometry. Then, a **NavMeshAgent** uses it to find paths and walk around obstacles.

1. Open `Assets/Scenes/Level1.unity`.
2. Create an empty object: **GameObject > Create Empty**, name it **`NavMesh`** and reset its Transform.
3. **Add Component > NavMeshSurface**.
4. Check its settings:
   - **Agent Type:** `Humanoid` (agent radius 0.5 m, height 2 m, max slope 45°, step height 0.75 m).
   - **Collect Objects:** `All Game Objects` → it uses the whole scene.
   - **Use Geometry:** `Render Meshes` → it uses the visible meshes.
5. Click **Bake**.

The walkable area appears in **blue** in the Scene view. Unity saves the data in `Assets/Scenes/Level1/NavMesh-Level1.asset`.

Look at the result: the NavMesh does not reach the walls (it keeps a margin equal to the agent radius) and it does not cover slopes that are too steep or places that are too low.

> If you cannot see the blue area, open the **AI Navigation** overlay in the Scene view (top right) and enable **Show NavMesh**.

> **Remember:** the NavMesh is baked in the Editor. If you move walls or platforms, you must **Bake again**.

---

## 3. The GDTV Sharp Shooter Assets

The folder `Assets/GDTV Sharp Shooter Assets` contains low poly sci-fi assets that we will use during the course:

| Folder | Content |
|--------|---------|
| `Images/` | UI sprites: `Crosshair`, `Ammo Icon`, `Shield Bar`, `Shield Icon`, `Zoom Vignette` (for the sniper zoom) |
| `Models/Enemies/` | `HoveringRobot02` (our enemy), `ModularAttachment_Base` + `ModularAttachment_Gun01` (a turret), `Door_01`, `Door_Frame_02` |
| `Models/Environment/` | `Container_1`, `Container_1_Door`, `Crate_05`, `Generator_Light_02`, plants, rocks and a rover |
| `Models/Kinetic Weapons/` | `Pistol_02_Blue_Team`, `Heavy_machine_gun_01_Blue_Team`, `Sniper_01_Blue` |
| `Models/Pickups/` | `Crate_05_2_Glow` (ammo/health pickup crate) |
| `Textures & Materials/Sci Fi/` | **Colour Palette** material + palette textures (`Palette-Colour-Base`, `Palette-Emission`) |
| `Textures & Materials/Custom/` | `Gray`, `Teal Glow`, `White Glow` materials |
| `Scenes/MainLevel.unity` | Example level of the original course |

### How a colour palette material works

These models do not have their own textures. Instead, all of them share **one small texture with squares of colours** (the palette). Each part of the model has its UVs placed on the square of the colour it should have. This is very efficient: many models can share one material.

The **Colour Palette** material (URP/Lit) uses two textures:

- **Base Map:** `Palette-Colour-Base` → the colour of each part.
- **Emission Map:** `Palette-Emission` → black where the model does not glow, and coloured where it **glows** (lights, eyes, screens...).

> **Note:** `MainLevel.unity` was built with **ProBuilder**, which is not installed in this project. If you open it you will see warnings about missing scripts. We do not need it.

---

## 4. The robot material with emission

We do not modify the original material of the pack. We make a copy:

1. Create the folder `Assets/Materials`.
2. Select `GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette`, press **Ctrl + D**, move the copy to `Assets/Materials` and name it **`HoveringRobot`**.
3. Select it and check in the Inspector:
   - **Shader:** `Universal Render Pipeline/Lit`.
   - **Base Map:** `Palette-Colour-Base`.
   - **Emission:** ✔ enabled.
     - **Emission Map:** `Palette-Emission`.
     - **Emission Color:** white, with **Intensity 1** (the HDR colour picker). A higher intensity makes the glowing parts brighter.

### Make the emission glow: Bloom

Emission makes a surface look bright, but to see the **glow around it** we need the **Bloom** post-processing effect:

1. **GameObject > Volume > Global Volume**. Name it **`Global Volume`**.
2. In the **Volume** component, click **New** next to *Profile* and save it as `Assets/Settings/Level1VolumeProfile`.
3. **Add Override > Post-processing > Bloom**:
   - **Threshold:** ✔ `1` → only pixels brighter than 1 glow.
   - **Intensity:** ✔ `1`.
4. Select `MainCamera` and, in the **Camera** component, under **Rendering**, enable **Post Processing**.

---

## 5. Create the enemy prefab

We build the robot with **two levels**:

```
HoveringRobot            ← root: NavMeshAgent, CapsuleCollider, NavMeshModifier, EnemyAI
└── Model                ← the 3D model (HoveringRobot02): material + HoverMotion
```

Why? The **NavMeshAgent** keeps the root object **on the NavMesh** (on the ground). The visual model is a child placed higher, so the robot looks like it is **floating**. And we can animate the model up and down without fighting with the agent.

1. Create an empty object: **`HoveringRobot`**, position `(0, 0, 0)`.
2. Drag `GDTV Sharp Shooter Assets/Models/Enemies/HoveringRobot02` onto `HoveringRobot` to make it a child. Rename it to **`Model`**.
3. Drag the **`HoveringRobot`** material onto the model (or assign it in the **Mesh Renderer > Materials** list).
4. Move `Model` up so its bottom is about **0.5 m above the ground** (Position Y).
5. Check that the robot looks forward along the **blue arrow (Z axis)** of `HoveringRobot`. The NavMeshAgent turns the root towards where it walks; if the model looks to another side, rotate `Model` (not the root).

### HoverMotion: floating up and down

Add the script [`HoverMotion`](../Assets/Scripts/Enemies/HoverMotion.cs) to `Model`. It moves the model up and down with a sine wave:

```csharp
float offsetY = Mathf.Sin((Time.time + timeOffset) * frequency * 2f * Mathf.PI) * amplitude;
transform.localPosition = startLocalPosition + Vector3.up * offsetY;
```

`Mathf.Sin` returns a value that goes smoothly from -1 to 1 and back. Multiplied by `amplitude` (0.15 m) it gives a soft floating movement. The random `timeOffset` makes several robots float out of sync.

### Components of the root

Select `HoveringRobot` and add:

1. **Nav Mesh Agent**
   - **Radius** and **Height:** adjust them to the size of the model (the cylinder gizmo should wrap the robot).
   - **Base Offset:** `0` (the root stays on the ground).
   - **Speed:** `2`, **Angular Speed:** `360`, **Acceleration:** `12`.
2. **Capsule Collider:** wrap the model with it. We will need it to hit the robot with bullets.
3. **Nav Mesh Modifier** → enable **Ignore From Build**. This way, if we bake the NavMesh again, the robot is not considered an obstacle of the level.
4. **Enemy AI** (our script, next section).

Finally, create the folder `Assets/Prefabs/Enemies` and drag `HoveringRobot` from the Hierarchy into it to create the **prefab**. Put the robot inside an empty object called **`Enemies`** in the scene, about 20 m away from the player.

---

## 6. The EnemyAI script: a state machine

The full script is in [`Assets/Scripts/Enemies/EnemyAI.cs`](../Assets/Scripts/Enemies/EnemyAI.cs).

### 6.1 States

```csharp
public enum EnemyState
{
    Patrol,
    Chase
}
```

A **state machine** is a very common way to program game AI: the enemy is always in **one state**, each state has its own behaviour, and there are **rules to change** from one state to another:

```
            player closer than 10 m
  ┌────────┐ ─────────────────────► ┌───────┐
  │ PATROL │                        │ CHASE │
  └────────┘ ◄───────────────────── └───────┘
            player farther than 15 m
```

Why 10 m to start chasing but 15 m to stop? If both distances were 10 m, a player standing at exactly 10 m would make the robot switch state every frame. The gap between both values (called **hysteresis**) avoids that.

### 6.2 Update: decide, then act

```csharp
private void Update()
{
    // 1. Decide the state (transitions).
    float distanceToPlayer = Vector3.Distance(transform.position, player.position);

    if (currentState == EnemyState.Patrol && distanceToPlayer < chaseDistance)
        EnterState(EnemyState.Chase);
    else if (currentState == EnemyState.Chase && distanceToPlayer > loseDistance)
        EnterState(EnemyState.Patrol);

    // 2. Act according to the state.
    switch (currentState)
    {
        case EnemyState.Patrol: UpdatePatrol(); break;
        case EnemyState.Chase:  UpdateChase();  break;
    }
}
```

`EnterState` runs **once** when the state changes. It sets the agent speed (slow when patrolling, fast when chasing) and the stopping distance:

```csharp
case EnemyState.Chase:
    agent.speed = chaseSpeed;                       // 4.5 m/s
    agent.stoppingDistance = chaseStoppingDistance; // stops 2 m from the player
    break;
```

### 6.3 Patrol: random points on the NavMesh

```csharp
Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
Vector3 randomPoint = startPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
{
    agent.SetDestination(hit.position);
}
```

- `Random.insideUnitCircle` gives a random point inside a circle of radius 1; we scale it to `patrolRadius` (20 m) around the start position.
- That point could be inside a wall or a box. `NavMesh.SamplePosition` finds the **closest point of the NavMesh** to it.
- `agent.SetDestination` makes the agent calculate a path and walk there.

When the robot arrives, it waits `patrolWaitTime` seconds and picks another point:

```csharp
bool hasArrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
```

`pathPending` is true while the agent is still calculating the path; during that time `remainingDistance` is not valid yet.

### 6.4 Chase: follow the player

```csharp
agent.SetDestination(player.position);
```

The player moves, so we update the destination **every frame**. When the robot is close enough it stops (`stoppingDistance`), and since a stopped agent does not rotate, we turn it to face the player with `Quaternion.RotateTowards`.

The player is found automatically by its **tag**: `PlayerArmature` has the tag `Player`.

### 6.5 Gizmos

```csharp
private void OnDrawGizmosSelected()
{
    Gizmos.color = Color.cyan;   Gizmos.DrawWireSphere(center, patrolRadius);
    Gizmos.color = Color.red;    Gizmos.DrawWireSphere(transform.position, chaseDistance);
    Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, loseDistance);
}
```

Select the robot in the Scene view to see its patrol area (cyan), its chase distance (red) and its lose distance (yellow).

---

## 7. Try it

Press **Play** in `Level1`:

- The robot floats up and down and walks from point to point, waiting a little at each one. Its lights glow.
- Walk towards it: when you are **closer than 10 m**, it comes after you faster and stops 2 m from you, looking at you.
- Sprint away: when you are **farther than 15 m**, it goes back to patrolling.

**Tip:** while playing, select the robot in the Hierarchy and look at the **Scene** view: you can see the path of the agent and the gizmos. Change the values of **Enemy AI** in the Inspector and watch the behaviour change.

---

## Shortcut for the teacher: build it automatically

Sections 2, 4 and 5 can be done automatically with [`Assets/Scripts/Editor/Step2EnemyBuilder.cs`](../Assets/Scripts/Editor/Step2EnemyBuilder.cs):

**Tools > FPS TPS > Step 2 - Add NavMesh and Enemy**

It bakes the NavMesh, creates the `HoveringRobot` material (with emission), the Bloom volume, the `HoveringRobot` prefab (sized automatically from the model) and places one robot in front of the player. It can be run again safely.

---

## Summary

| File / Object | Role |
|---|---|
| `NavMesh` (NavMeshSurface) | Bakes the walkable area of the whole level |
| `Assets/Scenes/Level1/NavMesh-Level1.asset` | Baked NavMesh data |
| `Assets/Materials/HoveringRobot.mat` | Palette material with emission for the robot |
| `Global Volume` + `Assets/Settings/Level1VolumeProfile.asset` | Bloom, so emissive parts glow |
| `Assets/Prefabs/Enemies/HoveringRobot.prefab` | The enemy: NavMeshAgent + collider + NavMeshModifier + EnemyAI |
| `Assets/Scripts/Enemies/EnemyAI.cs` | State machine: Patrol / Chase |
| `Assets/Scripts/Enemies/HoverMotion.cs` | Floating animation of the model |
| `Assets/Scripts/Editor/Step2EnemyBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** the **NavMesh** is the map, the **NavMeshAgent** is the driver that follows it, and the **state machine** is the brain that decides where to go.
