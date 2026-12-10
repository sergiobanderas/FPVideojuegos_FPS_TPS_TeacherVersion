# Step 5 – Muzzle Flash

**Goal:** At the end of this step each shot shows a **muzzle flash**: a short burst of glowing yellow particles at the end of the barrel. It works with the first person pistol and with the pistol in the character's hand.

**What you will learn:**

- How to import a free particle pack from the **Unity Asset Store** and reuse one of its effects.
- What a **Particle System** is, and what its main modules do (Main, Emission, Shape, Color over Lifetime, Renderer).
- Why **Scaling Mode = Hierarchy** is needed to scale an effect with its Transform.
- How to make particles **glow** with an HDR material and Bloom.
- How to play a particle system from code with **`ParticleSystem.Play()`**.

---

## 1. Import Simple FX – Cartoon Particles

We will not build the effect from zero. We start from a free pack and tweak one of its effects.

1. Open [Simple FX - Cartoon Particles](https://assetstore.unity.com/packages/vfx/particles/simple-fx-cartoon-particles-67834) in the Asset Store and click **Add to My Assets**.
2. In Unity, open **Window > Package Manager**, select **My Assets**, find **Simple FX - Cartoon Particles**, click **Download** and then **Import**. Import everything.
3. The pack is in `Assets/SimpleFX` (materials, models, prefabs and a demo scene).

You can open `Assets/SimpleFX/Scenes` to preview the effects (select an effect and click **Restart** in the **Particle Effect** panel of the Scene view).

> **Two notes about this pack:**
> - Unity shows a few warnings like *"ModelImporter object at version 18, below the supported minimum"*. The pack was made with an old Unity version. They are only warnings, and we do not use those models.
> - Most of its materials use the Built-in *Standard* shader, so some effects look pink in URP. As with the other imported packages, **we do not modify `Assets/SimpleFX`**: we make our own material in `Assets/Materials` (section 4). If you ever need one of its materials, copy it first and convert the copy with **Edit > Rendering > Materials > Convert Selected Built-in Materials to URP**.

---

## 2. What is a Particle System?

A **Particle System** is a component that creates many small images or meshes (**particles**), moves them and destroys them after a while. Fire, smoke, sparks and explosions are made with particle systems.

Its settings are grouped in **modules**. These are the ones we will touch:

| Module | What it controls |
|---|---|
| **Main** | Duration, delay, lifetime, speed and size of the particles, Play On Awake, simulation space and scaling mode |
| **Emission** | How many particles are created: over time (Rate over Time) or all at once (**Bursts**) |
| **Shape** | Where the particles are born and in which direction they go (sphere, cone, box...) |
| **Color over Lifetime** | How the colour changes from the birth to the death of each particle |
| **Renderer** | How the particles are drawn: material, billboard or mesh, shadows |

The `FX_Fireworks_Yellow_Small` effect from Simple FX is a burst of small yellow cubes. Made smaller, faster and pointing forward, it makes a good cartoon muzzle flash.

---

## 3. Our MuzzleFlash prefab

1. Drag `Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small` into the scene.
2. **Right click > Prefab > Unpack Completely**. Now it is a normal object, not linked to the Simple FX prefab, so our changes do not touch the pack.
3. Rename it **`MuzzleFlash`**.
4. Create the folder `Assets/Prefabs/Effects` and drag `MuzzleFlash` into it to make **our own prefab**.

Now open the prefab and change these values:

**Main module**

| Property | Value | Why |
|---|---|---|
| Start Delay | `0` | The original waits **0.1 s** before it starts. A muzzle flash must appear at the same moment as the shot |
| Start Lifetime | `0.33` | Short particles: a flash, not fireworks |
| Start Speed | `25` | Fast and snappy |
| Scaling Mode | `Hierarchy` | See below |
| Play On Awake | off | `Weapon` plays it when we shoot, not when the game starts |
| Simulation Space | `Local` | The particles move with the pistol |

**Transform:** Scale `(0.05, 0.05, 0.05)`.

> **Scaling Mode.** By default (`Shape`), the Transform scale only changes the shape of the emitter: the particles keep their size and speed, so a scale of 0.05 does nothing visible. With **`Hierarchy`**, the scale of the object (and of its parents) changes the whole effect: size, speed and shape. This is how we make the fireworks 20 times smaller.

**Emission module**

- Rate over Time: `0` (we do not want particles over time).
- Bursts: keep one burst at Time `0` and set Count to `30` (the original has 150).

A **burst** creates all its particles at once: exactly what a shot needs.

**Shape module**

- Shape: `Cone`, Angle `25`, Rotation `(0, 0, 0)`.

A cone throws the particles along its **blue axis (+Z)**. Our `Muzzle` points (Step 4) have +Z along the barrel, so with rotation 0 the flash goes forward.

**Color over Lifetime**

- From orange-yellow `(255, 153, 25)` to bright yellow `(255, 242, 102)`.

---

## 4. A glowing material

To make the flash glow, we use the same idea as the tracer of Step 4: an unlit material with an **HDR** colour (brighter than 1), and the **Bloom** of the Global Volume (Step 2).

1. In `Assets/Materials`, **right click > Create > Material**. Name it **`MuzzleFlash`**.
2. **Shader:** `Universal Render Pipeline/Particles/Unlit`.
3. **Base Map** colour: white, with **Intensity** about `1.6` in the HDR colour picker.
4. In the **Renderer** module of the `MuzzleFlash` prefab: **Material** = `MuzzleFlash`, **Cast Shadows** = Off, **Receive Shadows** off.

The particle shaders of URP **multiply** the material colour by the particle colour. So Color over Lifetime decides the colour (yellow), and the material makes it brighter than 1, so Bloom makes it glow.

---

## 5. A muzzle flash on each pistol

We have two pistol models (Step 3): `PistolFPS` in front of the first person camera and `PistolTPS` in the character's right hand. Each one has a `Muzzle` point at the end of the barrel (Step 4).

1. Drag the `MuzzleFlash` prefab onto `FirstPersonCamera > PistolFPS > Muzzle`. Set Position and Rotation to `0`.
2. Drag another `MuzzleFlash` onto `PistolTPS > Muzzle` (inside the `Right_Hand` bone). Position and Rotation `0`, and **Scale `(0.1, 0.1, 0.1)`**.

The third person camera is about 4 m behind the character, so the flash on the hand pistol is twice as big. With the normal size it is almost invisible from there.

---

## 6. Play it from Weapon

In `Weapon` we add one reference for each muzzle flash:

```csharp
[Tooltip("Particle system played at the muzzle of the first person weapon when we shoot")]
[SerializeField] private ParticleSystem firstPersonMuzzleFlash;
[Tooltip("Particle system played at the muzzle of the third person weapon when we shoot")]
[SerializeField] private ParticleSystem thirdPersonMuzzleFlash;
```

A small method plays the one of the visible pistol:

```csharp
/// <summary>
/// Plays the muzzle flash of the visible weapon model.
/// Play() also starts the particle systems that are children of this one.
/// </summary>
private void PlayMuzzleFlash()
{
    bool isFirstPerson = firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy;
    ParticleSystem muzzleFlash = isFirstPerson ? firstPersonMuzzleFlash : thirdPersonMuzzleFlash;

    if (muzzleFlash != null)
    {
        muzzleFlash.Play();
    }
}
```

And we call it at the start of `Shoot`, **before** the raycasts:

```csharp
private void Shoot()
{
    Transform muzzle = GetActiveMuzzle();

    // The muzzle flash plays on every shot, even when we shoot at the sky and hit nothing.
    PlayMuzzleFlash();

    // ... the two raycasts of Step 4 ...
}
```

- If we played it after the raycast, the shots at the sky (`return` when nothing is hit) would have no flash.
- **`Play()` also plays the children.** If you want to add more effects to the flash (for example a bit of smoke), make them children of `MuzzleFlash`: one `Play()` starts all of them.
- If you click very fast, `Play()` adds a new burst while the old particles are still alive, so every shot has its flash.

Finally, select `PlayerArmature` and in **Weapon** drag `PistolFPS > Muzzle > MuzzleFlash` to **First Person Muzzle Flash** and `PistolTPS > Muzzle > MuzzleFlash` to **Third Person Muzzle Flash**.

---

## 7. Try it

Press **Play**:

- **First person:** shoot. A burst of yellow glowing particles comes out of the barrel, together with the tracer.
- Press **M** and shoot in **third person**: the flash comes out of the pistol in the character's hand.
- Shoot at the sky: there is a flash too.
- Click very fast: every shot has its flash.

**Tip:** select `MuzzleFlash` in the Hierarchy and use the **Particle Effect** panel of the Scene view (**Restart**) to preview your changes without playing. Try other values, or add a child with smoke: create your own sci-fi muzzle flash!

---

## Shortcut for the teacher: build it automatically

With **Simple FX - Cartoon Particles** imported, all the steps can be done automatically with [`Assets/Scripts/Editor/Step5MuzzleFlashBuilder.cs`](../Assets/Scripts/Editor/Step5MuzzleFlashBuilder.cs):

**Tools > FPS TPS > Step 5 - Add Muzzle Flash**

It creates the `MuzzleFlash` material, the `MuzzleFlash` prefab (a tweaked copy of `FX_Fireworks_Yellow_Small`), places it on the `Muzzle` of both pistols and connects them to `Weapon`. It can be run again safely.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/SimpleFX/` | Imported particle pack from the Asset Store (not modified) |
| `Assets/Prefabs/Effects/MuzzleFlash.prefab` | Our muzzle flash: a short, fast burst of 30 particles in a cone |
| `Assets/Materials/MuzzleFlash.mat` | URP Particles/Unlit material with an HDR colour (glows with Bloom) |
| `PistolFPS > Muzzle > MuzzleFlash` | Flash of the first person pistol (scale 0.05) |
| `PistolTPS > Muzzle > MuzzleFlash` | Flash of the third person pistol (scale 0.1) |
| `Assets/Scripts/Weapons/Weapon.cs` | `PlayMuzzleFlash()` plays the flash of the visible pistol on every shot |
| `Assets/Scripts/Editor/Step5MuzzleFlashBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** a **Particle System** is configured with modules; a **burst** creates all the particles at once; **Scaling Mode = Hierarchy** lets the Transform scale the whole effect; an **HDR** colour plus **Bloom** makes things glow; and **`Play()`** starts a particle system (and its children) from code.
