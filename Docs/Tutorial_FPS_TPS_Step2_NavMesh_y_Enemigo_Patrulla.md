# Step 2 – NavMesh and a Patrolling Enemy

**Goal:** At the end of this step, `Level1` has a **NavMesh** covering the whole level and a **hovering robot enemy** with a glowing material. The robot **patrols** the level, and when the player gets **closer than 10 meters** it **chases** them.

**What you will learn:**

- What a **NavMesh** is and how to bake it with the **NavMeshSurface** component (AI Navigation package).
- How to exclude objects from the NavMesh with **NavMeshModifier**.
- How to set up a material with **emission** in URP, and how to make it glow with **Bloom**.
- How to build an enemy **prefab** with a root object and a visual child.
- How to move a character with a **NavMeshAgent**.
- How to program a simple AI with a **state machine** (Patrol / Chase).
- (Extra) How to connect separate parts of the NavMesh with a **NavMeshLink**, and cross it smoothly with a **coroutine**.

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

## 8. Extra: connect platforms with a NavMeshLink

### The problem: NavMesh islands

The agent can only go where there is NavMesh, and only through areas that are **connected**. Look at the blue area in the Scene view: a platform that is higher than the **Step Height** (0.75 m), or that is separated by a gap, is baked as a separate **island**. The robot never goes there, because there is no path to it.

Can the robot jump? **Not by itself.** The `Humanoid` agent type only climbs steps up to 0.75 m and slopes up to 45°, and that is walking, not jumping. The old Navigation window could generate jump links automatically (*Drop Height* / *Jump Distance*), but the **NavMeshSurface** of the AI Navigation package does not: we add the connections **by hand** with a **NavMeshLink**.

### What a NavMeshLink is

A **NavMeshLink** is a connection between two points of the NavMesh that are not connected. It tells the pathfinding: "from here you can get to there". The agent includes the link when it calculates a path, like a bridge.

### Create the link

We build a small platform that the **player can jump on**, so we can test the link ourselves. The player jumps **1.2 m** (`Jump Height` of the `ThirdPersonController`), and the agent only climbs steps of **0.75 m**. A platform **1 m** high is perfect: the player can jump on it, and the NavMesh bakes its top as a separate island.

**Create the platform:**

1. **GameObject > 3D Object > Cube**. Name it **`JumpPlatform`**.
2. **Position** `(6, 0.5, 0)` (6 m to the right of the player start), **Rotation** `(0, 0, 0)`, **Scale** `(4, 1, 4)`. It is 1 m high, and its bottom is on the floor.
3. Drag the material `GDTV Sharp Shooter Assets/Textures & Materials/Custom/Gray` onto it (optional).
4. Select the `NavMesh` object and click **Bake** again: the level geometry changed. With **Show NavMesh** on, check that the floor and the top of the cube are **two separate blue areas**.

**Create the link:**

1. Select the `NavMesh` object and create an empty child: **right click > Create Empty**. Name it **`NavMeshLink_Platform`**.
2. Set its **Position** to `(4, 0.57, 0)` and its **Rotation** to `(0, 0, 0)`. This is the middle point between the two ends of the link.
3. **Add Component > NavMeshLink**.
4. Set the two ends of the link. The values are **local** to the object, so they are relative to the position of step 2:
   - **Start Point:** `(-0.8, -0.5, 0)` → world `(3.2, 0.07, 0)`: on the floor, in front of the cube.
   - **End Point:** `(0.8, 0.5, 0)` → world `(4.8, 1.07, 0)`: on top of the cube.

   You can also drag the handles of the link in the Scene view. The link is drawn as an **arc** between the two points.
5. Check its settings:
   - **Agent Type:** `Humanoid` (the same as the NavMeshSurface and the robot's NavMeshAgent).
   - **Width:** `0` makes a link from point to point. A bigger value (for example `2`) makes a wide link, like the edge of a platform, so the agent can cross it at different places.
   - **Bidirectional:** checked → the agent can go up **and** down. Unchecked → only from Start to End (useful for a drop that you cannot climb back).
   - **Cost Override:** leave it off. If you turn it on, a bigger cost makes the agent prefer other paths when it can.
   - **Area Type:** `Walkable`.

> **Important:** each end must be **on the NavMesh** (on the blue area, not on the margin next to the walls). If an end is outside the NavMesh, the link does not connect anything and the agent ignores it.

> A NavMeshLink does **not** need a Bake: it is added to the navigation when the game starts. If you move the link object during the game, turn on **Auto Update Positions**.

### Try it

1. Press **Play**. Walk towards the robot until it starts chasing you (closer than 10 m).
2. Run back to the cube and **jump on it** (Space).
3. The robot follows you **through the link**: it goes to the start of the link, floats up to the top of the cube and stops next to you.
4. Jump down on the other side: the robot goes back down through the link (it is **Bidirectional**).
5. While playing, select the robot: in the Scene view you can see its path go through the link.

> **Test it without the link:** disable the `NavMeshLink` component and press Play again. When you are on the cube, the robot can not find a path to you: it stays on the floor, as close as it can get.

### How the agent crosses the link

By default, the NavMeshAgent crosses a link by itself (`autoTraverseOffMeshLink = true`): it moves in a **straight line** from Start to End at **constant speed** (4.5 m/s while chasing). Try it: the robot jumps onto the cube in a very **abrupt** way.

We can move the agent across the link ourselves, with a smooth arc. We do it in a new small script, so `EnemyAI` stays the "brain" (it decides **where** to go) and the new script only decides **how** to cross a link.

#### The AgentLinkMover script

Create `Assets/Scripts/Enemies/AgentLinkMover.cs` and add it to the **root** of the `HoveringRobot` prefab (next to `EnemyAI`):

```csharp
[RequireComponent(typeof(NavMeshAgent))]
public class AgentLinkMover : MonoBehaviour
{
    [SerializeField] private float linkDuration = 0.8f;  // seconds to cross a link
    [SerializeField] private float arcHeight = 0.5f;     // extra height in the middle
    [SerializeField] private float turnSpeed = 360f;

    private NavMeshAgent agent;
    private bool isCrossingLink;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.autoTraverseOffMeshLink = false;   // we move it across links ourselves
    }

    private void Update()
    {
        if (agent.isOnOffMeshLink && !isCrossingLink)
        {
            StartCoroutine(CrossLink());
        }
    }
    ...
}
```

1. **`autoTraverseOffMeshLink = false`**: when the agent reaches a link, it **stops** there and waits.
2. **`agent.isOnOffMeshLink`** becomes `true`: in `Update` we start a **coroutine** that moves the robot.
3. The coroutine reads the end of the link from **`agent.currentOffMeshLinkData.endPos`** and moves the robot there in `linkDuration` seconds:

```csharp
private IEnumerator CrossLink()
{
    isCrossingLink = true;

    OffMeshLinkData linkData = agent.currentOffMeshLinkData;
    Vector3 startPosition = transform.position;
    Vector3 endPosition = linkData.endPos + Vector3.up * agent.baseOffset;

    float time = 0f;
    while (time < linkDuration)
    {
        float t = time / linkDuration;

        // SmoothStep: starts slowly, goes faster in the middle and slows down at the end.
        float easedT = Mathf.SmoothStep(0f, 1f, t);
        Vector3 position = Vector3.Lerp(startPosition, endPosition, easedT);

        // Sin(t * PI) is 0 at the start, 1 in the middle and 0 at the end: a small arc.
        position.y += arcHeight * Mathf.Sin(t * Mathf.PI);
        transform.position = position;

        FaceDirection(endPosition - startPosition);

        time += Time.deltaTime;
        yield return null;   // wait until the next frame
    }

    transform.position = endPosition;
    agent.CompleteOffMeshLink();   // the link is done: continue along the path
    isCrossingLink = false;
}
```

4. At the end, **`agent.CompleteOffMeshLink()`** tells the agent that the link is done, and it continues along its path.

Key ideas:

- A **coroutine** (`IEnumerator` + `StartCoroutine`) is a method that runs a little every frame: each `yield return null` waits until the next frame. It is perfect for movements that last some time.
- **`Mathf.SmoothStep`** turns a linear value from 0 to 1 into a smooth one: no sudden start or stop.
- **`Mathf.Sin(t * Mathf.PI)`** draws half a wave: a simple way to make an **arc**.

See the full script (with `FaceDirection`, which turns the robot towards the end of the link) in [`AgentLinkMover.cs`](../Assets/Scripts/Enemies/AgentLinkMover.cs). Press **Play** again: now the robot floats up to the cube with a smooth arc. Change **Link Duration** and **Arc Height** in the Inspector to see the difference.

---

## Shortcut for the teacher: build it automatically

Sections 2, 4 and 5 can be done automatically with [`Assets/Scripts/Editor/Step2EnemyBuilder.cs`](../Assets/Scripts/Editor/Step2EnemyBuilder.cs):

**Tools > FPS TPS > Step 2 - Add NavMesh and Enemy**

It bakes the NavMesh, creates the `HoveringRobot` material (with emission), the Bloom volume, the `HoveringRobot` prefab (sized automatically from the model) and places one robot in front of the player. It can be run again safely.

The extra section 8 can be done automatically with [`Assets/Scripts/Editor/Step2NavMeshLinkBuilder.cs`](../Assets/Scripts/Editor/Step2NavMeshLinkBuilder.cs):

**Tools > FPS TPS > Step 2 Extra - Add Jump Platform with NavMeshLink**

It creates the `JumpPlatform` cube, bakes the NavMesh again and creates `NavMeshLink_Platform` under the `NavMesh` object, with both ends snapped to the closest NavMesh point (`NavMesh.SamplePosition`). Run the Step 2 tool first, because it needs the `NavMesh` object. It can be run again safely.

---

## Summary

| File / Object | Role |
|---|---|
| `NavMesh` (NavMeshSurface) | Bakes the walkable area of the whole level |
| `Assets/Scenes/Level1/NavMesh-Level1.asset` | Baked NavMesh data |
| `Assets/Materials/HoveringRobot.mat` | Palette material with emission for the robot |
| `Global Volume` + `Assets/Settings/Level1VolumeProfile.asset` | Bloom, so emissive parts glow |
| `Assets/Prefabs/Enemies/HoveringRobot.prefab` | The enemy: NavMeshAgent + collider + NavMeshModifier + EnemyAI + AgentLinkMover |
| `Assets/Scripts/Enemies/EnemyAI.cs` | State machine: Patrol / Chase |
| `Assets/Scripts/Enemies/HoverMotion.cs` | Floating animation of the model |
| `Assets/Scripts/Enemies/AgentLinkMover.cs` | (Extra) Crosses NavMeshLinks with a smooth arc |
| `JumpPlatform` (Cube) | (Extra) A 1 m high platform the player can jump on |
| `NavMeshLink_Platform` (NavMeshLink) | (Extra) Connects the floor with the top of `JumpPlatform` |
| `Assets/Scripts/Editor/Step2EnemyBuilder.cs` | Builds everything automatically (teacher shortcut) |
| `Assets/Scripts/Editor/Step2NavMeshLinkBuilder.cs` | (Extra) Creates the NavMeshLink automatically (teacher shortcut) |

**Key ideas:** the **NavMesh** is the map, the **NavMeshAgent** is the driver that follows it, and the **state machine** is the brain that decides where to go. A **NavMeshLink** is a bridge between two parts of the map that are not connected.
