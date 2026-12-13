# Step 11 – Hit Effects

**Goal:** At the end of this step the shots and the robots give visual feedback:

- **Impact:** every shot that hits something (a wall, the floor, a robot) throws a small burst of **sparks** that jump out of the surface.
- **Robot explosion:** when a robot loses all its health it **explodes**: orange fire, glowing pieces that fly and fall, and grey smoke. The **camera shakes** a little, less when the explosion is far away.
- **Ball burst:** the enemy ball bursts in a small explosion of fire when we shoot it or when it touches something (the player, a wall...).

**What you will learn:**

- How to make our own effects from a particle pack: copy the effect, change the **modules** of the **Particle System** (Main, Emission, Shape, Color over Lifetime) and give it **URP materials**.
- **Scaling Mode: Hierarchy**, to make a whole effect bigger or smaller with the Transform scale.
- How to create an effect at a point and **orient it** with the **normal** of the surface we hit (`Quaternion.LookRotation(hit.normal)`).
- A small reusable script that destroys an effect when it ends (**`OneShotEffect`**).
- A **Dissipating** Cinemachine Impulse: the camera shake gets weaker with the distance.
- Why bright HDR colors can look **yellow or white**.

The step has four parts:

1. Our effect materials.
2. The three effects: `ImpactSparks`, `RobotExplosion` and `BallExplosion`.
3. The `OneShotEffect` script.
4. Creating the effects from code: `Weapon`, `EnemyHealth` and `EnemyProjectile`.

---

## Part 1 – The materials

The **Simple FX** pack (`Assets/SimpleFX`) has nice low poly effects, but its materials use the **Standard** shader of the Built-in pipeline: in URP they look pink. Like in Step 5 (muzzle flash), we **do not change the pack**: we make copies of the effects with our own URP materials.

In `Assets/Materials`, create two materials with the shader **Universal Render Pipeline/Particles/Unlit**:

| Material | Base Map color | Why |
|---|---|---|
| **`ExplosionFire`** | white, **Intensity 1.5** (HDR) | The fire and the hot pieces glow with the Bloom |
| **`ExplosionSmoke`** | white (not HDR) | The smoke does not glow |

The particles **multiply** the color of the material by their own color (the **Color over Lifetime** gradient of each particle system). White keeps the colors of the gradient; white × 1.5 makes them brighter than 1, and the Bloom of the Global Volume (threshold 1) makes them glow.

For the sparks we use **`MuzzleFlash`**, the material of Step 5: bright yellow sparks.

> **Why 1.5 and not more?** Our scene has **no Tonemapping**. Without it, the screen can not show values above 1: each channel (red, green, blue) stops at 1. An orange like (1, 0.3, 0.05) × 3 = (3, 0.9, 0.15) is shown as (1, 0.9, 0.15): **yellow**. With × 1.5 it is shown as (1, 0.45, 0.07): orange. That is also why the fire gradient has very little green.

---

## Part 2 – The three effects

### 1. ImpactSparks

A copy of the same effect as the muzzle flash, with other settings:

1. Drag `Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small` to the Hierarchy. Right click it > **Prefab > Unpack Completely**: now it is a normal object, not linked to the pack. Rename it **`ImpactSparks`**.
2. **Transform > Scale:** 0.12, 0.12, 0.12.
3. **Particle System**, module **Main**:
   - **Looping:** off. **Start Delay:** 0. **Play On Awake:** on (it starts when it is created).
   - **Start Lifetime:** Random Between Two Constants, 0.2 – 0.4.
   - **Start Speed:** Random Between Two Constants, 25 – 50.
   - **Gravity Modifier:** 1 (the sparks fall).
   - **Simulation Space:** World. **Scaling Mode:** **Hierarchy**.
4. **Emission:** **Rate over Time** 0, and one **Burst** at time 0 with **Count** 20.
5. **Shape:** **Cone**, **Angle** 50, **Rotation** 0, 0, 0. The cone points to **+Z** of the effect: we will turn the effect so +Z is the normal of the surface.
6. **Renderer:** **Material** `MuzzleFlash`. **Cast Shadows:** Off.

**Scaling Mode: Hierarchy.** With *Hierarchy*, the scale of the Transform (and of its parents) changes **everything**: the size of the particles, the shape and the speed. With scale 0.12, a speed of 25 – 50 is really 3 – 6 m/s. One number makes the whole effect bigger or smaller.

### 2. RobotExplosion

`FX_Explosion_Rubble` has three particle systems: the root throws **rubble** (low poly pieces), its child **`FX_Explosion_Fire`** throws fire cubes and its child **`FX_Explosion_Smoke`** throws smoke cubes.

1. Drag `Assets/SimpleFX/Prefabs/FX_Explosion_Rubble` to the Hierarchy, **Unpack Completely** and rename it **`RobotExplosion`**. **Scale:** 0.25.
2. In the **three** particle systems:
   - **Main:** **Looping** off, **Play On Awake** on, **Scaling Mode** **Hierarchy**.
   - **Start Delay:** 0 (the original waits 0.1 s, and the smoke 1 s: an explosion must start at once). In the smoke: 0.1.
   - **Renderer:** **Material** `ExplosionSmoke` for the smoke, `ExplosionFire` for the other two. **Cast Shadows:** Off.
   - **Color over Lifetime:** a new gradient with three colors (at 0 %, 40 % and 100 %):
     - Fire and rubble: (255, 77, 13) → (255, 31, 0) → (102, 5, 0). Orange, red, dark red: the pieces cool down.
     - Smoke: dark grey (51) → grey (115) → light grey (153).
3. Root (rubble), **Start Lifetime:** 0.8 – 1.6 (the original lives up to 15 s!). Smoke, **Start Lifetime:** 1 – 2.

### 3. BallExplosion

The same explosion, small and only with the fire:

1. Make another copy of `FX_Explosion_Rubble` with the same changes, and rename it **`BallExplosion`**. **Scale:** 0.06.
2. Root (rubble): uncheck the **Emission** module: no rubble.
3. Delete the `FX_Explosion_Smoke` child: no smoke.

---

## Part 3 – The OneShotEffect script

An effect is created with `Instantiate`, plays once and must be **destroyed** when it ends; if not, the scene fills up with finished effects. Instead of doing it in every script that creates effects, the effect destroys itself.

Create `Assets/Scripts/Effects/OneShotEffect.cs`:

```csharp
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// An effect that plays once and then removes itself: the impact sparks, the explosions...
///
/// - The particle systems of the prefab have Play On Awake: they start when the effect is created (Instantiate).
/// - After lifeTime seconds the whole effect is destroyed, so the scene does not fill up with finished effects.
///   lifeTime must be longer than the longest particle of the effect.
/// - Optional: a CinemachineImpulseSource on the effect shakes the camera when it starts (a big explosion).
///
/// The scripts that create effects (Weapon, EnemyHealth, EnemyProjectile) only call Instantiate:
/// they do not need to know how long the effect lasts.
/// </summary>
public class OneShotEffect : MonoBehaviour
{
    [Tooltip("Seconds until the effect is destroyed. Longer than its longest particle")]
    [SerializeField] private float lifeTime = 2f;
    [Tooltip("Optional: shakes the camera when the effect starts")]
    [SerializeField] private CinemachineImpulseSource impulseSource;

    private void Start()
    {
        if (impulseSource != null)
        {
            // The impulse starts at the position of the effect: with a Dissipating impulse, far explosions shake less.
            impulseSource.GenerateImpulse();
        }

        Destroy(gameObject, lifeTime);
    }
}
```

Add **One Shot Effect** to the root of each effect:

| Effect | Life Time | Impulse Source |
|---|---|---|
| `ImpactSparks` | 1 | none |
| `RobotExplosion` | 3 | its own `CinemachineImpulseSource` (below) |
| `BallExplosion` | 1.5 | none |

**The explosion shakes the camera.** Add a **Cinemachine Impulse Source** to the root of `RobotExplosion`, and drag it to **Impulse Source** of `OneShotEffect`:

- **Impulse Shape:** Explosion. **Impulse Duration:** 0.4.
- **Impulse Type:** **Dissipating**. **Dissipation Distance:** 20. **Dissipation Rate:** 0.25.
- **Default Velocity:** 0, -0.08, 0.

In Step 10 the impulse of the player was **Uniform**: the same at any distance (the player is always at the camera). An explosion can be close or far: with **Dissipating**, the shake gets weaker with the distance between the explosion and the camera, and at 20 m it is gone. The listeners of the two cameras (Step 10) receive it: nothing else to do.

Drag the three effects to `Assets/Prefabs/Effects` to create the prefabs, and delete them from the Hierarchy.

---

## Part 4 – Creating the effects from code

### 4. Weapon: sparks where the shot hits

In `Assets/Scripts/Weapons/Weapon.cs`, add a field below `armIK`:

```csharp
    [Tooltip("Effect created where a shot hits something (sparks). It looks along the normal of the surface")]
    [SerializeField] private GameObject impactEffect;
```

And in `Shoot`, after `ShowTracer(origin, hit.point);`:

```csharp
        // The impact effect looks along the normal: the direction that points out of the surface we hit,
        // so the sparks jump out of the wall, not into it.
        if (impactEffect != null)
        {
            Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
        }
```

**The normal.** `hit.normal` is the direction that points **out** of the surface at the hit point: on a floor it points up, on a wall it points to us. `Quaternion.LookRotation(hit.normal)` turns the effect so its **+Z** (the direction of the cone) is the normal: the sparks jump out of the surface.

Select `PlayerArmature` and drag the `ImpactSparks` prefab to **Weapon > Impact Effect**.

### 5. EnemyHealth: the explosion when an enemy dies

Change `Assets/Scripts/Enemies/EnemyHealth.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Health of an enemy. Other scripts (like Weapon) call TakeDamage,
/// and the enemy is destroyed when its health reaches zero.
/// When it is destroyed, it can leave an effect in its place (an explosion).
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Tooltip("Health of the enemy when the game starts")]
    [SerializeField] private int startingHealth = 3;
    [Tooltip("Optional: effect created where the enemy is destroyed (an explosion)")]
    [SerializeField] private GameObject deathEffect;

    private int currentHealth;

    private void Awake()
    {
        currentHealth = startingHealth;
    }

    /// <summary>
    /// Public, so other scripts can damage the enemy. The health itself stays private:
    /// nobody can change it without going through this method.
    /// </summary>
    public void TakeDamage(int amount)
    {
        // Already destroyed in this frame (two shots in the same frame): do nothing.
        if (currentHealth <= 0)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (deathEffect != null)
        {
            Instantiate(deathEffect, GetCenter(), Quaternion.identity);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// The center of the enemy's collider: the middle of its body (transform.position is at its feet).
    /// </summary>
    private Vector3 GetCenter()
    {
        Collider enemyCollider = GetComponent<Collider>();
        return enemyCollider != null ? enemyCollider.bounds.center : transform.position;
    }
}
```

- **`deathEffect`** is optional: if it is empty, the enemy only disappears, like before.
- **`GetCenter()`.** `transform.position` of the robot is at its feet (on the NavMesh). `Collider.bounds.center` is the center of its capsule: the explosion is in the middle of the robot.
- **`if (currentHealth <= 0) return;`.** `Destroy` does not destroy the object at once, but at the end of the frame. With the machine gun, two shots in the same frame could call `Die` twice: two explosions. Now the second shot does nothing.

In the `HoveringRobot` prefab, drag `RobotExplosion` to **Enemy Health > Death Effect**.

### 6. EnemyProjectile: the ball bursts

The ball (Step 10) is destroyed in two ways: shot by the player (its `EnemyHealth`), or when it touches something (`EnemyProjectile`). Both leave the same burst.

Change `Assets/Scripts/Enemies/EnemyProjectile.cs`:

```csharp
using UnityEngine;

/// <summary>
/// The glowing ball the enemy throws at the player.
///
/// - It flies in a straight line at a constant speed, so the player can see it coming and dodge it.
/// - The Rigidbody moves it (velocity, no gravity) and its collider is a trigger: it does not push anything,
///   it only tells us what it touches in OnTriggerEnter.
/// - If it touches the player, the player loses lives. It is destroyed when it touches anything solid,
///   or after lifeTime seconds if it touches nothing.
/// - The player can shoot it: the ball has an EnemyHealth with 1 health, and a Hitbox child collider
///   (not a trigger) that the shots of the player can hit.
/// - When it touches something it leaves a small burst (hitEffect). When it is shot, its EnemyHealth leaves the same burst.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EnemyProjectile : MonoBehaviour
{
    [Tooltip("Speed of the ball (m/s). Slow enough to dodge it")]
    [SerializeField] private float speed = 5f;
    [Tooltip("Lives the player loses when the ball touches it")]
    [SerializeField] private int damage = 1;
    [Tooltip("Seconds until the ball is destroyed if it touches nothing")]
    [SerializeField] private float lifeTime = 5f;
    [Tooltip("Optional: effect created where the ball touches something (a small burst)")]
    [SerializeField] private GameObject hitEffect;

    private void Start()
    {
        // The enemy creates the ball looking at the player: forward is the direction to fly.
        GetComponent<Rigidbody>().linearVelocity = transform.forward * speed;

        // Destroy with a delay: the ball disappears by itself if it flies away.
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Other triggers (like the weapon pickups) and the enemies (also the one that threw the ball, and the other balls,
        // which have EnemyHealth too) do not stop it.
        if (other.isTrigger || other.GetComponentInParent<EnemyHealth>() != null)
        {
            return;
        }

        // The collider of the player is its CharacterController, on the same object as PlayerHealth.
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
        }

        // The player, a wall, the floor...: the ball bursts and disappears.
        if (hitEffect != null)
        {
            Instantiate(hitEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
```

In the `EnemyBall` prefab, drag `BallExplosion` to **Enemy Health > Death Effect** and to **Enemy Projectile > Hit Effect**.

---

## 7. Try it

- **Shoot a wall** or the floor: yellow sparks jump out of the surface and fall. Try it in first and third person (**M**).
- **Shoot a robot:** sparks on the robot on every hit, and after 3 hits it explodes: orange fire, glowing pieces flying and falling, and grey smoke. The camera shakes a little.
- Explode a robot **far away**: the camera shakes less, or nothing.
- **Shoot a ball** in the air: it bursts in a small fire explosion. Let a ball touch a wall or you: it bursts too.
- Select the **Hierarchy** while you play: the effects (`ImpactSparks(Clone)`, `RobotExplosion(Clone)`...) appear and disappear after a few seconds.

---

## Shortcut for the teacher: build it automatically

All the steps can be done automatically with [`Assets/Scripts/Editor/Step11HitEffectsBuilder.cs`](../Assets/Scripts/Editor/Step11HitEffectsBuilder.cs):

**Tools > FPS TPS > Step 11 - Add Hit Effects**

It creates the `ExplosionFire` and `ExplosionSmoke` materials; the `ImpactSparks`, `RobotExplosion` (with its Cinemachine Impulse Source) and `BallExplosion` prefabs in `Assets/Prefabs/Effects`, with `OneShotEffect`; and connects them to `Weapon` (scene), `HoveringRobot` and `EnemyBall` (prefabs). It can be run again safely. Run it after the Step 10 tool (the Step 10 tool creates the `EnemyBall` prefab again: run the Step 11 tool after it).

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Materials/ExplosionFire.mat` / `ExplosionSmoke.mat` | URP Particles/Unlit materials: HDR white (glows) and white |
| `Assets/Prefabs/Effects/ImpactSparks.prefab` | Copy of `FX_Fireworks_Yellow_Small`: a burst of falling sparks in a cone (+Z) |
| `Assets/Prefabs/Effects/RobotExplosion.prefab` | Copy of `FX_Explosion_Rubble`: rubble, fire and smoke, scale 0.25, Dissipating camera shake |
| `Assets/Prefabs/Effects/BallExplosion.prefab` | The same explosion, scale 0.06, only the fire |
| `Assets/Scripts/Effects/OneShotEffect.cs` | Destroys the effect after `lifeTime`; optional camera shake at the start |
| `Assets/Scripts/Weapons/Weapon.cs` | `impactEffect` at the hit point, oriented with `hit.normal` |
| `Assets/Scripts/Enemies/EnemyHealth.cs` | `deathEffect` at the center of the collider when the enemy dies; no double death |
| `Assets/Scripts/Enemies/EnemyProjectile.cs` | `hitEffect` where the ball touches something |
| `Assets/Scripts/Editor/Step11HitEffectsBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** we **copy and unpack** the effects of a pack and change their **modules** instead of changing the pack; **Scaling Mode: Hierarchy** scales a whole effect with the Transform; the **normal** of a hit orients the effect (`Quaternion.LookRotation(hit.normal)`); an effect that **destroys itself** (`OneShotEffect`) keeps the code that creates it simple; a **Dissipating** impulse shakes less with the distance; and without Tonemapping, colors above 1 are cut per channel, so bright orange can look yellow.
