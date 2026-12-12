# Step 7 – Armas para recoger, inventario y rifles a dos manos

**Objetivo:** al terminar este paso hay dos armas nuevas en el nivel, una **ametralladora** y un **rifle de francotirador**, flotando y girando en el aire. El jugador las recoge **pasando por encima**. Como en Fortnite, el jugador lleva varias armas (2 huecos por defecto), cambia de arma con las teclas **1, 2, 3** o con la **rueda del ratón**, y suelta el arma de la mano con **G**. Una **barra de huecos** (*hotbar*) abajo a la derecha de la pantalla muestra los huecos. Cada arma tiene sus propias **estadísticas** (daño, cadencia, automática o no, alcance). En tercera persona el personaje sujeta los rifles con **las dos manos**: cruzados sobre el cuerpo al andar, y al hombro con los dos brazos estirados al disparar.

**Qué vas a aprender:**

- Qué es un **ScriptableObject** y cómo usar un asset por arma para guardar sus datos.
- Cómo convertir un objeto de la escena en un **prefab** reutilizable, y crear copias desde código con **`Instantiate`**.
- Cómo un collider **trigger** y **`OnTriggerEnter`** detectan que el jugador pasa por encima de un objeto.
- Cómo guardar una **`List`** de armas con un tamaño máximo, y leer las **teclas numéricas** y la **rueda del ratón** con el Input System.
- Cómo un **evento de C#** (`Action`) avisa a la interfaz de que algo ha cambiado, sin comprobarlo en cada frame.
- Cómo construir una *hotbar* sencilla en **uGUI** con un **Horizontal Layout Group** y una plantilla.
- Cómo sujetar un arma con **dos manos** usando IK humanoide: el script coloca el arma, y las manos van a puntos de **agarre** (*grips*) del arma.

El paso es largo, así que está dividido en cinco partes:

1. Los datos de cada arma (un ScriptableObject por arma).
2. Armas flotando en el nivel, que se recogen al pasar por encima.
3. El inventario: número máximo de huecos, cambiar de arma y soltar un arma.
4. La barra de huecos en pantalla.
5. Tercera persona: poses de rifle con las dos manos.

> **Antes de empezar:** este paso sustituye las pistolas fijas de los Steps 3–6 (`PistolFPS` y `PistolTPS`) por armas creadas desde código. Las herramientas de editor de los Steps 3–6 se escribieron para esas pistolas, así que **no las vuelvas a ejecutar después del Step 7**.

---

## Parte 1 – Los datos de cada arma: WeaponSO

### 1. ¿Por qué un ScriptableObject?

Hasta ahora los datos de la pistola (daño, alcance) estaban escritos en el componente `Weapon` del jugador. Con tres armas necesitamos tres conjuntos de datos, y el jugador tiene que poder cambiar de uno a otro.

Un **ScriptableObject** es una clase cuyos objetos son **assets**: archivos de la ventana Project, como un material o una textura. No viven en una escena y no tienen Transform: solo guardan datos. Creamos **un asset por arma** y rellenamos sus valores en el Inspector. Los scripts que necesitan los datos del arma actual solo reciben una referencia a su asset.

Ventajas:

- Para crear un arma nueva **no se escribe código**: se crea un asset nuevo y se rellenan sus valores.
- Muchos objetos pueden compartir el mismo asset (el arma en la mano, el arma en el suelo, la *hotbar*...).
- Un diseñador puede equilibrar el juego (más daño, menos cadencia) sin tocar los scripts.

### 2. El script WeaponSO

Crea `Assets/Scripts/Weapons/WeaponSO.cs`:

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

Notas:

- **`[CreateAssetMenu]`** añade la opción **Create > FPS TPS > Weapon** al menú de la ventana Project.
- **`WeaponHoldPose`** es un `struct` pequeño con una posición y una rotación. **`[System.Serializable]`** permite que Unity lo guarde y lo muestre en el Inspector como un desplegable con dos campos.
- Los campos son **privados** con **propiedades de solo lectura** (`=>`): los datos del arma se leen durante el juego, y ningún otro script los cambia por error.

> El script todavía no compila: `WeaponModel` y `WeaponPickup` no existen. Los creamos en los siguientes apartados.

### 3. El prefab del modelo del arma: WeaponModel

Cada arma es ahora un **prefab** con la misma estructura que construimos para la pistola en los Steps 3–6:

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

El mismo prefab se usa **dos veces** a la vez: una delante de la cámara de primera persona, y otra en las manos del personaje de tercera persona.

Crea `Assets/Scripts/Weapons/WeaponModel.cs`:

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

Ahora es la propia arma la que sabe reproducir sus efectos. Antes, `Weapon` tenía un fogonazo y un Animator para cada pistola; ahora solo le pide al modelo visible que los reproduzca.

**Construye los tres prefabs en el Editor** (primero la pistola, y después lo mismo con los dos rifles):

1. En una zona vacía de la escena, **Create Empty** con el nombre `Pistol`, en posición `0`. Añade el componente **WeaponModel**.
2. Añade un hijo **`Kickback`** (posición y rotación `0`), con un **Animator** que use `Assets/Animations/Weapon/Weapon.controller` (los rifles usan `WeaponRifle`, un retroceso más suave: mira el apartado 18). Desmarca **Apply Root Motion**.
3. Dentro de `Kickback`, añade un hijo **`Model`** con posición `(0, 0.05, 0.05)` y rotación `(0, 90, 0)`, y arrastra dentro el FBX desde `GDTV Sharp Shooter Assets/Models/Kinetic Weapons`. Los modelos de este paquete apuntan el cañón hacia **-X**; la rotación de `Model` los gira para que el cañón apunte hacia delante (**+Z**), como todos los demás objetos de Unity.
4. Dentro de `Kickback`, añade **`Muzzle`** en la punta del cañón y arrastra dentro el prefab **MuzzleFlash** (Step 5).
5. Dentro de `Kickback`, añade **`RightHandGrip`** en la posición `(-0.006, 0.059, -0.032)` y rotación `(0, 0, -90)`: la empuñadura de los tres modelos está en el origen de su FBX.
6. Solo en los rifles: añade **`LeftHandGrip`** debajo del guardamanos (mira la tabla).
7. Rellena los campos de **WeaponModel** arrastrando los hijos.
8. Arrastra `Pistol` desde la Hierarchy a la carpeta **`Assets/Prefabs/Weapons`** para convertirlo en prefab, y bórralo de la escena.

| Prefab | FBX | Muzzle | LeftHandGrip |
|---|---|---|---|
| `Pistol` | `Pistol_02_Blue_Team` | `(0, 0.11, 0.25)` | — |
| `MachineGun` | `Heavy_machine_gun_01_Blue_Team` | `(0, 0.136, 0.667)` | posición `(-0.04, 0.06, 0.37)`, rotación `(0, 30, 110)` |
| `Sniper` | `Sniper_01_Blue` | `(0, 0.128, 0.872)` | posición `(-0.04, 0.055, 0.27)`, rotación `(0, 30, 110)` |

> **¿Por qué los agarres van dentro de `Kickback`?** Porque se mueven con la animación de retroceso, y las manos los siguen: en tercera persona las manos retroceden con el arma sin hacer nada más.

### 4. Los tres assets de armas

Crea la carpeta `Assets/ScriptableObjects/Weapons` y, dentro, **clic derecho > Create > FPS TPS > Weapon** tres veces: `Pistol`, `MachineGun` y `Sniper`. Rellena sus valores:

| | Pistol | MachineGun | Sniper |
|---|---|---|---|
| Weapon Name | Pistol | Machine Gun | Sniper |
| Damage | 1 | 1 | 3 |
| Fire Rate | 4 | 10 | 1 |
| Is Automatic | no | **sí** | no |
| Range | 100 | 80 | 200 |
| Model Prefab | `Pistol` | `MachineGun` | `Sniper` |
| First Person Pose | `(0.2, -0.3, 0.5)` / `(-5, -8, 0)` | `(0.16, -0.26, 0.3)` / `(0, -4, 0)` | `(0.16, -0.25, 0.3)` / `(0, -4, 0)` |
| Aim Pose | `(0.126, -0.059, 0.532)` / `(0, 0, 0)` | `(-0.06, -0.14, 0.3)` / `(0, 0, 0)` | `(-0.06, -0.14, 0.3)` / `(0, 0, 0)` |
| Guard Pose | `(0.126, -0.302, 0.226)` / `(25, 0, 0)` | `(-0.05, -0.35, 0.25)` / `(25, -60, 0)` | `(-0.05, -0.35, 0.25)` / `(25, -60, 0)` |

Los robots tienen 3 puntos de vida: la pistola y la ametralladora necesitan 3 impactos, y el francotirador solo uno. La ametralladora lo compensa con su cadencia: dispara 10 balas por segundo mientras se mantiene pulsado el botón. Dejamos **Pickup Prefab** vacío de momento (Parte 2).

Las poses de la Parte 5 se explican allí. La First Person Pose es la posición del arma delante de la cámara: los rifles son más grandes que la pistola, así que van un poco más cerca y más bajos.

### 5. Weapon lee las estadísticas del arma actual

Abre `Assets/Scripts/Weapons/Weapon.cs`. Los campos antiguos `damageAmount`, `range`, las dos bocas de cañón, los dos fogonazos y los dos Animators desaparecen. Ahora `Weapon` recibe el arma actual desde el inventario:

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

**Armas automáticas y cadencia.** Ahora `Update` decide cuándo disparar:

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

- **`IsPressed()`** es verdadero en **todos** los frames mientras el botón está pulsado: perfecto para un arma automática.
- **`WasPressedThisFrame()`** solo es verdadero en el **primer** frame: un clic, un disparo.
- **`nextShotTime`** guarda *cuándo* puede volver a disparar el arma. Compararlo con `Time.time` es una forma sencilla y habitual de hacer un tiempo de espera (*cooldown*).

En `Shoot`, el modelo visible reproduce los efectos, y el alcance y el daño vienen del asset del arma:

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

Y `GetAimPoint` usa `currentWeapon.Range` en lugar del antiguo campo `range`. El resto del disparo en dos fases del Step 4 no cambia.

---

## Parte 2 – Armas flotando en el nivel

### 6. El objeto recogible: un trigger y OnTriggerEnter

Un **trigger** es un collider con **Is Trigger** marcado. No bloquea nada (el jugador lo atraviesa), pero Unity nos avisa cuando otro collider entra en él, llamando a **`OnTriggerEnter(Collider other)`** en los scripts del objeto. El **CharacterController** del jugador cuenta como collider, así que basta con pasar por encima del arma.

Crea `Assets/Scripts/Weapons/WeaponPickup.cs`:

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

- **`[RequireComponent(typeof(Collider))]`** nos recuerda que este script necesita un collider.
- **`TryGetComponent`** responde dos preguntas a la vez: ¿es el jugador (tiene un `WeaponInventory`)? Y si lo es, nos da el componente.
- El objeto recogible solo se destruye cuando el inventario **ha aceptado** el arma.
- **`pickupDelay`**: cuando el jugador suelta un arma (Parte 3), aparece justo delante de él. Sin este retardo, podría volver a cogerla en el mismo instante.

### 7. Que flote: HoverMotion y SpinMotion

Para que se vea que el arma se puede recoger (y que no es parte de la decoración), flota arriba y abajo y gira. Para el movimiento arriba y abajo reutilizamos **`HoverMotion`**, el script de los robots flotantes del Step 2. Para el giro, crea `Assets/Scripts/Weapons/SpinMotion.cs`:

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

Multiplicar por **`Time.deltaTime`** hace que la velocidad sea "grados por **segundo**" en lugar de "grados por frame", así que es la misma en un ordenador lento y en uno rápido.

### 8. Los prefabs de las armas recogibles

Para cada arma, construye este objeto y arrástralo a **`Assets/Prefabs/Pickups`**:

```
MachineGunPickup     (WeaponPickup + Sphere Collider: Is Trigger, radius 0.7, center (0, 0.9, 0))
 └ Visual            (position (0, 0.9, 0). HoverMotion + SpinMotion)
    └ the FBX        (scale 1.3, so it is easy to see)
```

- La raíz se queda en el suelo; solo se mueve **`Visual`**. Como en los robots del Step 2, los scripts que mueven van en un hijo, así que la raíz (y su trigger) se queda quieta.
- En **WeaponPickup**, arrastra el asset del arma (por ejemplo `MachineGun`) a **Weapon**.
- El trigger es grande (0,7 m): basta con acercarse, no hace falta pisar exactamente el arma.

Ahora abre otra vez cada asset de arma y arrastra su prefab recogible a **Pickup Prefab**. El asset del arma y el prefab recogible se apuntan el uno al otro: el recogible dice qué arma da, y el arma dice qué recogible crear cuando se suelta.

Por último, crea un objeto vacío **`Pickups`** en la escena y coloca dentro un `MachineGunPickup` en `(2.5, 0, 5)` y un `SniperPickup` en `(-2.5, 0, 5)`.

---

## Parte 3 – El inventario: huecos, cambiar y soltar armas

### 9. Cómo lo hace Fortnite

En Fortnite las armas van en una **barra de huecos** abajo a la derecha de la pantalla. Las teclas numéricas (**1, 2, 3...**) seleccionan un hueco, y la **rueda del ratón** pasa al siguiente o al anterior. Cuando los huecos están llenos, hay que **soltar** un arma para coger otra. Nosotros hacemos lo mismo:

- **Máximo de armas:** 2 por defecto (un campo en el Inspector).
- **Pasar por encima de un arma:** va al primer hueco libre, directamente a la mano. Si el inventario está lleno, el arma se queda en el suelo y la Console lo indica. No se puede llevar la misma arma dos veces.
- **1, 2, 3 / rueda del ratón:** cambiar de arma.
- **G:** soltar el arma de la mano. Aparece delante del jugador, flotando. No se puede soltar la última arma.

### 10. Los soportes de las armas

Los modelos de las armas ahora se crean y se destruyen durante el juego, así que necesitamos un sitio fijo donde ponerlos:

1. Borra **`PistolFPS`** (debajo de `FirstPersonCamera`) y **`PistolTPS`** (debajo de `Right_Hand`).
2. Debajo de **`FirstPersonCamera`**, crea un objeto vacío **`WeaponMountFPS`** con posición y rotación `0`, en la capa **`FirstPersonWeapon`** (Step 6). El modelo de primera persona va dentro, en la First Person Pose del arma.
3. Debajo de **`PlayerArmature`** (¡la raíz, no la mano!), crea un objeto vacío **`WeaponMountTPS`**. En tercera persona `WeaponArmIK` mueve este objeto en cada frame, y las manos siguen al arma (Parte 5).
4. En **CameraModeSwitcher**: **First Person Only Objects** = `WeaponMountFPS`, **Body Renderers** = solo las mallas del robot (los dos Skinned Mesh Renderers), y el nuevo campo **Third Person Weapon Mount** = `WeaponMountTPS`.
5. En **WeaponArmIK**: **Weapon Mount** = `WeaponMountTPS`.

**CameraModeSwitcher** oculta el cuerpo en primera persona (solo proyecta sombra). El arma de tercera persona tiene que ocultarse igual, pero sus renderers no existen hasta que se crea un arma. Por eso los buscamos al ocultar o mostrar el cuerpo, y el inventario llama a `RefreshWeaponVisibility()` después de crear un arma nueva:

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

### 11. El script WeaponInventory

Crea `Assets/Scripts/Weapons/WeaponInventory.cs` y añádelo a **`PlayerArmature`**:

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

Las armas son una **`List<WeaponSO>`**: una lista que puede crecer y encogerse (un array tiene tamaño fijo). `currentIndex` es el hueco que está en la mano. `GetComponent` en `Awake` busca los demás scripts del jugador una sola vez, al empezar.

**Añadir un arma** (lo llama `WeaponPickup`):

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

El nombre **`Try...`** con un resultado `bool` es una convención de C# (como `TryGetComponent`): el método puede fallar, y nos dice si ha funcionado.

**Cambiar de arma** con las teclas numéricas y la rueda del ratón:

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

- **`Keyboard.current[Key.Digit1 + i]`** lee una tecla directamente. Un **enum** es una lista de números con nombre, y las teclas de los dígitos son consecutivas, así que podemos sumar `i`.
- La rueda del ratón es una acción de tipo **Value**: `ReadValue<float>()` da `0` cuando la rueda no se mueve, un número positivo cuando sube y uno negativo cuando baja.
- **El truco del `%`:** con 2 armas, desde el hueco 1 "siguiente" es `(1 + 1 + 2) % 2 = 0`, otra vez el primer hueco. Sumamos `weapons.Count` para que el número nunca sea negativo al retroceder desde el hueco 0.
- **`InventoryChanged?.Invoke()`** lanza el evento. El `?.` significa "solo si hay alguien suscrito".

**Soltar el arma de la mano:**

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

**`Instantiate(prefab, position, rotation)`** crea una copia de un prefab en la escena. Por eso cada asset de arma conoce su prefab recogible.

**Equipar:** crear los modelos del arma actual en los dos soportes.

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

- **`Instantiate(prefab, parent)`** crea la copia como hija de `parent`.
- El prefab está en la capa Default. La copia de primera persona tiene que estar en la capa **FirstPersonWeapon** (también todos sus hijos), para que solo la dibuje la cámara overlay del Step 6.
- El inventario es el **coordinador**: avisa a `Weapon` (estadísticas y boca del cañón), a `WeaponArmIK` (poses y agarres) y a `CameraModeSwitcher` (visibilidad). Cada uno de esos scripts mantiene una sola responsabilidad.

**En el Inspector de `PlayerArmature > WeaponInventory`:** Max Weapons `2`, Starting Weapon = el asset `Pistol`, First Person Mount = `WeaponMountFPS`, Third Person Mount = `WeaponMountTPS`.

---

## Parte 4 – La barra de huecos en pantalla

### 12. Los objetos de la interfaz

Usamos **uGUI** (el sistema de Canvas), como la mira del Step 3. Debajo de **`OverlayCanvas`**:

```
OverlayCanvas
 └ WeaponHotbar            (Horizontal Layout Group + Content Size Fitter + WeaponHotbar)
    └ SlotTemplate         (Image + Layout Element: preferred width 160, height 44)
       └ Label             (Text: size 20, centred, white)
```

1. Clic derecho en `OverlayCanvas` > **Create Empty**, con el nombre **`WeaponHotbar`**. En su **Rect Transform**, abre los *anchor presets* y elige **abajo a la derecha** manteniendo **Shift + Alt** (así también se mueve el pivote a la esquina). Pon **Pos X** `-30` y **Pos Y** `30`.
2. Añade un **Horizontal Layout Group** (Spacing `8`, marca **Control Child Size** en ancho y alto, desmarca **Child Force Expand**). Coloca sus hijos en fila, uno detrás de otro.
3. Añade un **Content Size Fitter** con **Preferred Size** en las dos direcciones: la barra crece con sus huecos.
4. Debajo, **UI > Image** con el nombre **`SlotTemplate`**, con un **Layout Element** (Preferred Width `160`, Preferred Height `44`). Desmarca **Raycast Target**: la barra no necesita clics.
5. Debajo de `SlotTemplate`, **UI > Legacy > Text** con el nombre **`Label`**: estíralo para que llene el hueco (*anchor preset* **stretch/stretch** con Alt), tamaño de letra `20`, alineación centrada, color blanco.

> **Anclajes (*anchors*):** un anclaje abajo a la derecha mantiene la barra en la esquina sea cual sea el tamaño de la pantalla.

### 13. El script WeaponHotbar

Crea `Assets/Scripts/UI/WeaponHotbar.cs` y añádelo a `WeaponHotbar`:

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

- **La plantilla:** diseñamos un hueco a mano y el script hace tantas copias como huecos tenga el inventario. Si cambias Max Weapons a 3, la barra tiene 3 huecos sin tocar la interfaz.
- **El evento:** `inventory.InventoryChanged += Refresh` significa "cuando cambie el inventario, llama a mi método `Refresh`". La barra no hace nada en los frames en los que no cambia nada. Es el patrón **observador** (*observer*): el inventario no sabe que la barra existe; solo anuncia los cambios.
- **Cancela siempre la suscripción** (`-=`) en `OnDisable`. Si no, el inventario seguiría llamando a una barra que quizá ya no existe.

Arrastra `PlayerArmature` a **Inventory** y `SlotTemplate` a **Slot Template**.

---

## Parte 5 – Tercera persona: sujetar rifles con dos manos

### 14. Un cambio de idea: el script coloca el arma, las manos la siguen

En el Step 3 la pistola era **hija de la mano derecha**: el IK movía la mano, y la pistola iba con ella. Eso funciona con un arma de una mano, pero un rifle necesita **dos** manos, y la mano izquierda tiene que estar exactamente sobre el arma. Si el arma sigue a la mano derecha, la mano izquierda tiene que perseguir un objetivo que se mueve.

Así que ahora le damos la vuelta:

1. **`WeaponArmIK` coloca el arma.** Mueve `WeaponMountTPS` (hijo de la raíz del jugador) a una posición delante del hombro derecho, usando las poses del arma actual.
2. **Las manos siguen al arma.** Cada arma tiene puntos de agarre (`RightHandGrip`, `LeftHandGrip`), y el IK lleva **las dos manos** allí. La pistola solo tiene agarre derecho, así que su mano izquierda mantiene la animación.

Las poses son ahora **datos de cada arma** (en el `WeaponSO`), no valores del script:

- **Guard Pose** (sin disparar), relativa al hombro derecho y a la dirección del **cuerpo**. La pistola va baja delante del cuerpo. Los rifles van **cruzados sobre el cuerpo**: la empuñadura junto a la cadera derecha y el cañón apuntando abajo a la izquierda (rotación `(25, -60, 0)`: 25° hacia abajo y 60° a la izquierda), con la mano izquierda en el guardamanos.
- **Aim Pose** (disparando), relativa al hombro derecho y a **donde mira el jugador**. Los rifles van al hombro (6 cm hacia el pecho, 14 cm más abajo para que la culata se apoye en el hombro, 30 cm hacia delante), el cañón apunta a la mira, con **los dos brazos semiestirados**.

### 15. WeaponArmIK

Abre `Assets/Scripts/Player/WeaponArmIK.cs`. Los campos antiguos de la mano (`armReach`, `handSideOffset`, `handRotationOffset`, los valores de **Relaxed Pose**, `weaponLength` y el alcance y la inclinación al levantar el arma) se sustituyen por un campo **Weapon Mount** y una **Raised Pose** (`WeaponHoldPose`), y el script recibe el arma desde el inventario:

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

`weaponLength` (del pivote a la boca del cañón) lo usa la comprobación de paredes del Step 6: un francotirador es mucho más largo que una pistola, así que tiene que levantarse antes cuando nos acercamos a una pared.

En **`OnAnimatorIK`**, primero colocamos el arma y después mandamos las manos a sus agarres:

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

**`PlaceWeapon`** usa las mismas tres mezclas del Step 6 (guardia ⇄ apuntar, retroceso, levantada junto a una pared), pero ahora mueve el **arma** en lugar de la mano:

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

**Cómo leer `shoulder + rotation * offset`:** multiplicar una rotación por un vector **gira** el vector. `aimRotation * (-0.06, -0.14, 0.3)` significa "16 cm hacia abajo y 26 cm hacia delante, *en la dirección en la que mira el jugador*". Sumarlo a la posición del hombro da un punto del mundo. Cuando el jugador mira hacia arriba, el vector también gira hacia arriba, y el arma lo sigue.

El resto del script (`UpdateAimAndRecoil`, `UpdateRaisedAmount`, `GetAimRotation`) funciona como en el Step 6. El único cambio en la comprobación de paredes es la distancia: `weapon.AimPose.position.z + weaponLength`.

> **Recuerda:** **IK Pass** tiene que estar activado en la Base Layer de `PlayerArmature.controller` (Step 3), o nunca se llama a `OnAnimatorIK`.

### 16. El cañón apunta a la mira

La cámara de tercera persona está **sobre el hombro derecho**, no detrás del arma. Si el arma apunta recto hacia delante, la bala (que va de la boca del cañón al punto bajo la mira, Step 4) sale del cañón **en diagonal**, y la trazadora parece salir por un lado del arma. Con un rifle largo se nota mucho.

La solución, como en Fortnite: al apuntar, **girar el arma para que su cañón apunte al punto que hay bajo la mira**. Así la bala, la trazadora y el cañón están en la misma línea.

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

En `PlaceWeapon`, **`Quaternion.LookRotation(direction, up)`** construye la rotación que hace que el eje hacia delante (Z, el cañón) apunte en `direction`. El vector `up` indica hacia dónde está arriba, para que el arma no gire sobre sí misma.

### 17. Pistas para los codos (*IK hints*): sitio para la culata

La primera versión de la pose del rifle metía la culata de la ametralladora **dentro del brazo derecho**: el brazo colgaba del hombro justo donde estaba la culata. Un tirador real **levanta el codo derecho** hacia el lado, y la culata queda entre el brazo y el pecho.

El IK humanoide nos deja elegir cómo se dobla una articulación con una **pista** (*IK hint*). La mano va a su objetivo (el agarre), y el codo se dobla **hacia la pista**:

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

`OnAnimatorIK` llama a `SetElbowHints(aimRotation)` después de los dos `SetHandIK`. La pista derecha solo actúa al apuntar (`aimAmount`), y no junto a una pared (`1 - raisedAmount`). Con la pistola los dos pesos son 0. Además movimos la pose de apuntar de los rifles 6 cm hacia el pecho (`x = -0.06`), para que la culata se apoye delante del hombro.

### 18. Un retroceso más suave para los rifles: Animator Override Controller

El clip de retroceso del Step 6 gira el arma **12° hacia arriba**. En la pistola la boca del cañón sube unos 5 cm, pero en un rifle de 0,7 m sube unos **14 cm**. Y la ametralladora dispara cada 0,1 s, así que estaba **siempre** levantada, y los disparos salían de una boca muy por encima de la línea de tiro.

No necesitamos un Animator Controller nuevo: un **Animator Override Controller** usa los estados de otro controller y **sustituye algunos de sus clips**.

1. En `Assets/Animations/Weapon`, duplica `Shoot` (**Ctrl+D**) y llámalo **`ShootRifle`**. Ábrelo en la ventana Animation y cambia la clave del retroceso: Position `(0, 0.005, -0.05)`, Rotation `(-3, 0, 0)`, en `0.04` s, y mueve la última clave a `0.15` s (un retroceso corto, para que vuelva antes del siguiente disparo).
2. **Clic derecho > Create > Animation > Animator Override Controller**, con el nombre **`WeaponRifle`**. Arrastra `Weapon` a su campo **Controller**: la lista muestra los clips originales. Junto a `Shoot`, arrastra **`ShootRifle`**.
3. En los prefabs `MachineGun` y `Sniper`, selecciona `Kickback` y arrastra `WeaponRifle` al **Controller** de su Animator.

`WeaponModel` sigue llamando a `Animator.Play("Shoot", 0, 0f)`: el estado es el mismo, solo cambia el clip.

El retroceso de `WeaponArmIK` tiene el mismo problema, así que `PlaceWeapon` levanta menos las armas largas (mira `recoilReferenceLength` en el código de arriba): su boca sube más o menos lo mismo que la de la pistola.

### 19. Cómo encontrar buenas poses y agarres

Los valores de las tablas se encontraron probando. Para ajustar los tuyos:

1. Pulsa **Play**, coge un rifle y pulsa **M** para pasar a tercera persona.
2. Selecciona el asset del arma (por ejemplo `MachineGun`) y cambia **Guard Pose** y **Aim Pose** mientras juegas: el personaje cambia al momento, porque `WeaponArmIK` lee el asset en cada frame. Para ver la pose de apuntar, sigue disparando.
3. Para mover una mano, selecciona `WeaponMountTPS > MachineGun(Clone) > Kickback > LeftHandGrip` y muévelo en la vista Scene: la mano izquierda lo sigue.
4. **Los cambios en un asset se conservan al salir del modo Play** (es un archivo, no un objeto de la escena). Los cambios en los objetos `(Clone)` se pierden: copia los valores finales del agarre en el prefab.

Consejos: si un brazo está totalmente estirado y la mano no llega a su agarre, el arma está demasiado lejos del hombro; acerca la pose (una `z` más pequeña). La mano izquierda tiene que llegar al guardamanos, así que mantén el rifle cerca del cuerpo.

---

## 20. Pruébalo

Pulsa **Play**:

- Empiezas con la **pistola**. La barra muestra `1 Pistol` (resaltado) y un hueco vacío `2`.
- Camina hasta la **ametralladora** flotante: va al hueco 2 y a tus manos. En tercera persona (**M**) el personaje la sujeta con las dos manos, cruzada sobre el cuerpo.
- Mantén pulsado el botón izquierdo del ratón: la ametralladora **sigue disparando** (10 disparos por segundo) y el personaje se la pone al hombro con los dos brazos estirados. Un robot cae tras 3 impactos.
- Pulsa **1** y **2**, o mueve la **rueda del ratón**: el arma cambia y la barra lo muestra.
- Camina hasta el **francotirador**: el inventario está lleno, así que no pasa nada y la Console dice *"Inventory full: drop a weapon with G..."*.
- Pulsa **G**: el arma de tu mano aparece flotando delante de ti. Ahora camina hasta el francotirador y cógelo. Un disparo basta para destruir un robot.
- Suelta armas hasta quedarte con una: **G** no hace nada, siempre conservas un arma.
- En primera persona, comprueba que cada arma se ve bien delante de la cámara, y en tercera persona acércate a una pared con el francotirador: lo levanta antes de tocar la pared.

---

## Atajo para el profesor: construirlo automáticamente

Todos los pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step7WeaponsBuilder.cs`](../../Assets/Scripts/Editor/Step7WeaponsBuilder.cs):

**Tools > FPS TPS > Step 7 - Add Weapon Pickups and Inventory**

Crea los tres assets de armas (`Assets/ScriptableObjects/Weapons`), los tres prefabs de armas (`Assets/Prefabs/Weapons`) y los tres prefabs recogibles (`Assets/Prefabs/Pickups`). En la escena borra `PistolFPS` y `PistolTPS`, crea `WeaponMountFPS` y `WeaponMountTPS`, añade y rellena `WeaponInventory`, conecta `CameraModeSwitcher` y `WeaponArmIK`, construye la barra de huecos debajo de `OverlayCanvas`, y coloca la ametralladora y el francotirador en el nivel dentro de `Pickups`. Se puede volver a ejecutar sin problemas.

> Ejecútalo después de las herramientas de los Steps 3–6. Después del Step 7, no vuelvas a ejecutar las herramientas de los Steps 3–6: buscan `PistolFPS` y `PistolTPS`, que ya no existen.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Scripts/Weapons/WeaponSO.cs` | ScriptableObject con los datos de un arma: estadísticas, prefabs y poses (`WeaponHoldPose`) |
| `Assets/ScriptableObjects/Weapons/*.asset` | Un asset por arma: `Pistol`, `MachineGun`, `Sniper` |
| `Assets/Scripts/Weapons/WeaponModel.cs` | Raíz de cada prefab de arma: boca del cañón, fogonazo, Animator del retroceso y agarres de las manos; `PlayShootEffects()` |
| `Assets/Prefabs/Weapons/*.prefab` | Los modelos de las armas, usados en primera y tercera persona |
| `Assets/Scripts/Weapons/WeaponPickup.cs` | Trigger que da su arma al jugador (`OnTriggerEnter` + `TryAddWeapon`) |
| `Assets/Scripts/Weapons/SpinMotion.cs` | Hace girar el arma recogible; con `HoverMotion` (Step 2) flota |
| `Assets/Prefabs/Pickups/*.prefab` | Las armas flotantes del nivel |
| `Assets/Scripts/Weapons/WeaponInventory.cs` | Lista de armas con huecos máximos, teclas 1/2/3, rueda del ratón, soltar con G, y creación de los modelos; evento `InventoryChanged` |
| `Assets/Scripts/UI/WeaponHotbar.cs` | Barra de huecos abajo a la derecha, construida desde una plantilla y actualizada por el evento |
| `Assets/Scripts/Weapons/Weapon.cs` | Estadísticas del `WeaponSO` actual: daño, alcance, cadencia y disparo automático |
| `Assets/Scripts/Player/WeaponArmIK.cs` | Coloca el arma de tercera persona (guardia, apuntar con el cañón hacia la mira, retroceso, levantada), lleva las dos manos a sus agarres y dobla los codos con pistas de IK |
| `Assets/Animations/Weapon/ShootRifle.anim`, `WeaponRifle.overrideController` | Retroceso más suave para los rifles: un Animator Override Controller que sustituye el clip `Shoot` |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | También oculta el arma de tercera persona en primera persona (`RefreshWeaponVisibility`) |
| `WeaponMountFPS`, `WeaponMountTPS` | Objetos vacíos donde se crean los modelos de las armas |
| `Assets/Scripts/Editor/Step7WeaponsBuilder.cs` | Lo construye todo automáticamente (atajo para el profesor) |

**Ideas clave:** un **ScriptableObject** guarda los datos de cada arma como un asset, así que las armas nuevas no necesitan código; los **prefabs** e **`Instantiate`** crean las armas durante el juego; un **trigger** con **`OnTriggerEnter`** detecta al jugador; una **`List`** con tamaño máximo y el operador **`%`** forman el inventario y la rueda; un **evento de C#** avisa a la interfaz de cuándo actualizarse; y en tercera persona el script **coloca el arma** y el **IK lleva las dos manos a sus agarres**, así que un mismo sistema sirve para pistolas y rifles.
