# FPS / TPS Step by Step

A step-by-step Unity project that builds a **First Person Shooter (FPS)** from scratch, designed so the player can **switch to a Third Person Shooter (TPS)** view at any time.

Each step adds one feature and explains *what* we are building, *why* we build it that way, and *how* it works in Unity. The goal is to learn game development by building a complete, working shooter one small piece at a time.

## Requirements

| Tool | Version |
|------|---------|
| Unity Editor | 6000.6.9f1 (Unity 6) |
| Render pipeline | Universal Render Pipeline (URP) 17.6 |
| Input | Input System 1.20 |
| Cameras | Cinemachine 3 |
| Navigation | AI Navigation 2.0 (NavMeshSurface) |
| Character controllers | [Starter Assets – First Person & Third Person Character Controllers](https://assetstore.unity.com/packages/3d/characters/first-person-third-person-character-controllers-196526) (Unity Asset Store) |
| Art assets | GDTV Sharp Shooter Assets (low poly sci-fi models, materials and UI images) |
| Particle effects | [Simple FX - Cartoon Particles](https://assetstore.unity.com/packages/vfx/particles/simple-fx-cartoon-particles-67834) (Unity Asset Store) |
| IDE | Visual Studio Code (or any C# IDE) |

## Getting Started

1. Clone this repository.
2. Open the project folder with **Unity Hub** using the Unity version listed above.
3. Open the scene `Assets/Scenes/Level1.unity`.
4. Press **Play**. Press **M** to switch between first and third person.

## Project Structure

```
Docs/                                # Detailed tutorial of each step (Markdown)
Assets/
├── Scenes/                          # Game scenes (Level1 is the main one)
├── Scripts/                         # Our C# scripts
│   ├── Player/                      # Player scripts (CameraModeSwitcher, WeaponArmIK...)
│   ├── Enemies/                     # Enemy scripts (EnemyAI, HoverMotion, EnemyHealth...)
│   ├── Weapons/                     # Weapon scripts (Weapon, WeaponSO, WeaponInventory, WeaponPickup...)
│   ├── UI/                          # UI scripts (WeaponHotbar...)
│   └── Editor/                      # Editor-only tools (scene builder...)
├── Animations/                      # Our Animator Controllers (PlayerArmature with IK Pass, Weapon kickback)
├── Materials/                       # Our materials (HoveringRobot...)
├── Prefabs/                         # Our prefabs (Enemies, Effects, Weapons, Pickups...)
├── ScriptableObjects/               # Our data assets (Weapons: Pistol, MachineGun, Sniper)
├── Settings/                        # URP render pipeline assets and volume profiles
├── Starter Assets/                  # Imported Asset Store package (do not modify)
├── GDTV Sharp Shooter Assets/       # Imported art package (do not modify)
├── SimpleFX/                        # Imported particle pack from the Asset Store (do not modify)
└── InputSystem_Actions.inputactions # Input actions (move, look, jump, attack...)
```

### Starter Assets

The `Assets/Starter Assets` folder is created when importing the Unity package **Starter Assets – First Person & Third Person Character Controllers** from the Asset Store. It contains the first and third person controller scripts, the robot character with its animations, the Cinemachine camera prefabs and two sample scenes (`Sample/FirstPersonController/Playground.unity` and `Sample/ThirdPersonController/Playground.unity`).

We do not modify the files in this folder: our own code goes in `Assets/Scripts`, so the package can be updated or reimported safely.

## Steps

The project is built in small steps. Each step has a **detailed tutorial** in the [`Docs/`](Docs/) folder that explains, step by step, what to do in the Unity Editor and how the code works. A Spanish translation of each tutorial is in [`Docs/ES/`](Docs/ES/).

| Step | Summary | Tutorial |
|------|---------|----------|
| 0 – Project Setup | Unity 6 URP project with the new Input System, under Git version control. | – |
| 1 – Import Assets and FPS ⇄ TPS Scene | Import the **Starter Assets** package and create the `Level1` scene, where the player walks, sprints and jumps, and switches between first and third person with **M** using a smooth Cinemachine camera blend. | [Step 1](Docs/Tutorial_FPS_TPS_Step1_Importar_Assets_y_Crear_Escena_FPS_to_TPS.md) |
| 2 – NavMesh and Patrolling Enemy | Bake a **NavMesh** for the whole level and add a hovering robot enemy (palette material with emission + Bloom) that **patrols** with a **NavMeshAgent** and **chases** the player when closer than 10 m. Extra: connect NavMesh islands with a **NavMeshLink**. | [Step 2](Docs/Tutorial_FPS_TPS_Step2_NavMesh_y_Enemigo_Patrulla.md) |
| 3 – Equip a Pistol | Equip a pistol in both views: in **first person** it is in front of the camera with a **crosshair** in an overlay canvas; in **third person** it is in the character's hand, with the arm raised by **humanoid IK** (`OnAnimatorIK`) and following the camera pitch. | [Step 3](Docs/Tutorial_FPS_TPS_Step3_Equip_Pistol.md) |
| 4 – Raycast, Shoot Input and Enemy Health | Shoot with the left mouse button: a **raycast** from the centre of the screen (works in both views, ignoring the `Player` layer). Robots get an **EnemyHealth** component and are destroyed after 3 hits. A glowing **tracer** (LineRenderer) shows each shot from the gun muzzle to the hit point. In third person the body faces the camera and the shot has two phases (camera aim, then muzzle ray), like Fortnite. | [Step 4](Docs/Tutorial_FPS_TPS_Step4_Raycast_Shoot_Enemy_Health.md) |
| 5 – Muzzle Flash | A **particle system** (tweaked copy of a Simple FX effect) bursts at the muzzle of the visible pistol on every shot. HDR material + Bloom make it glow. | [Step 5](Docs/Tutorial_FPS_TPS_Step5_Muzzle_Flash.md) |
| 6 – Weapon Animation | The pistol **kicks back** on every shot: an **Animator** on a `Kickback` parent plays a recorded clip from code (`Animator.Play`), in both views. The weapon no longer goes through walls: an **overlay camera** draws the FPS weapon on top, and in TPS the arm IK **raises the weapon** next to walls. In TPS the arm is bent while walking, and stretches with a **recoil** when shooting. | [Step 6](Docs/Tutorial_FPS_TPS_Step6_Weapon_Animation.md) |
| 7 – Weapon Pickups and Inventory | Two new weapons (**machine gun** and **sniper**) float in the level and are picked up by **walking over them** (trigger + `OnTriggerEnter`). Each weapon is a **ScriptableObject** with its stats (damage, fire rate, automatic, range) and poses. Like Fortnite, an **inventory** with a max number of slots, keys **1/2/3** and the **mouse wheel** to change weapon, **G** to drop it, and a **hotbar** at the bottom right (uGUI + C# event). In TPS the IK places the weapon and takes **both hands** to its grips: rifles crossed over the body in guard, and at the shoulder when shooting. | [Step 7](Docs/Tutorial_FPS_TPS_Step7_Weapon_Pickups_Inventory.md) |
| 8 – Weapon Zoom | Hold the **right mouse button** to zoom: the camera **field of view** (Cinemachine `Lens.FieldOfView`) changes smoothly with `MoveTowards` + `Lerp`, with values per weapon in the `WeaponSO`. In TPS the camera comes closer to the shoulder and the character keeps the aim pose, like Fortnite. The **sniper** uses a **scope**: first person view (also from TPS), a full screen **vignette** and the weapon hidden. Lower mouse sensitivity with an Input System **binding override** (extra `ScaleVector2` processor), without touching the Starter Assets. | [Step 8](Docs/Tutorial_FPS_TPS_Step8_Weapon_Zoom.md) |
| 9 – Player Crouch | Press **Left Ctrl** to crouch and again to stand up. Two **Mixamo** animations (crouch idle and crouch walk) imported as **Humanoid** clips (loop, root motion *Bake Into Pose*) and mixed in a new **Blend Tree** state of the Animator Controller, with a `Crouch` **bool** parameter. The **CharacterController** gets shorter (`height` and `center`), the camera goes down in both views and the player is slower. **`Physics.CheckCapsule`** stops the player from standing up under a low ceiling, and jumping stands it up first. | [Step 9](Docs/Tutorial_FPS_TPS_Step9_Player_Crouch.md) |
| 10 – Player Health and Enemy Shoot | The robots stop at 7 m and throw a slow **glowing ball** (prefab with a **Rigidbody** velocity and a **trigger** collider, `Instantiate`) every second when they can see the player (**`Physics.Linecast`**); the player can dodge it or **shoot it** (a `Hitbox` on a layer that collides with nothing in the **Layer Collision Matrix**). The player has **3 lives** (icons at the bottom left, C# event); every hit takes one, flashes the screen red and **shakes the camera** (**Cinemachine Impulse**). With no lives left, a **Game Over** panel with a **Play Again** button (`Time.timeScale`, `SceneManager.LoadScene`). | [Step 10](Docs/Tutorial_FPS_TPS_Step10_Player_Health_Enemy_Shoot.md) |
| 11 – Hit Effects | Every shot throws **sparks** at the hit point, oriented with the surface **normal**; the robots **explode** (fire, glowing rubble and smoke) with a **Dissipating** Cinemachine Impulse camera shake, and the enemy ball bursts in fire. Our own copies of **Simple FX** effects with URP particle materials, **Scaling Mode: Hierarchy**, and a small **`OneShotEffect`** script that destroys each effect when it ends. | [Step 11](Docs/Tutorial_FPS_TPS_Step11_Hit_Effects.md) |

## Roadmap

A tentative plan of the upcoming steps (it may change as we go):

- [x] Step 0 – Project setup
- [x] Step 1 – Starter Assets: movement, jump, mouse look and FPS ⇄ TPS camera switch
- [x] Step 2 – NavMesh and patrolling enemy (Patrol / Chase)
- [x] Step 3 – Equip a pistol (FPS view and TPS arm IK) and crosshair
- [x] Step 4 – Raycast shooting, shoot input and enemy health
- [x] Step 5 – Muzzle flash (particle system)
- [x] Step 6 – Weapon kickback animation and weapons not going through walls
- [x] Step 7 – Weapon pickups, inventory (slots, switch, drop), hotbar and two-handed rifles
- [x] Step 8 – Weapon zoom (FPS and Fortnite-style TPS) and sniper scope
- [x] Step 9 – Player crouch (Mixamo animations, Left Ctrl toggle)
- [x] Step 10 – Player health (lives, camera shake, Game Over) and enemies attacking the player
- [x] Step 11 – Hit effects (impact sparks, robot explosion, ball burst)
- [ ] Aiming in third person and strafe animations
- [ ] HUD: ammo and health
- [ ] Audio and visual effects
- [ ] Game loop: menus, win and lose conditions

## License

Educational project for the Video Game Development vocational training course (FP Videojuegos).
