# Step 8 – Zoom del arma

**Objetivo:** al terminar este paso el jugador hace **zoom** mientras mantiene pulsado el **botón derecho del ratón**, con todas las armas:

- **Pistola y ametralladora:** un zoom suave. En primera persona la vista se acerca. En tercera persona, como en Fortnite, la cámara además se acerca al hombro y el personaje mantiene el arma levantada, lista para disparar.
- **Francotirador:** una **mira telescópica**. La vista se acerca mucho y una **viñeta** redonda cubre la pantalla, como si miráramos por la mira. En tercera persona, como en Fortnite, la vista pasa a **primera persona** mientras apuntamos, y vuelve a tercera persona al soltar el botón.
- Durante el zoom, la **sensibilidad del ratón** baja, para poder hacer movimientos pequeños cuando vemos lejos.
- El zoom es **suave**: tarda 0,15 s en entrar y en salir.

**Qué vas a aprender:**

- Qué es el **campo de visión (FOV, *field of view*)** de una cámara, y cómo cambiarlo en una cámara de **Cinemachine 3** (`Lens.FieldOfView`).
- Cómo mezclar valores suavemente con **`Mathf.MoveTowards`** y **`Mathf.Lerp`**.
- Cómo mostrar una **imagen de interfaz** a pantalla completa (la viñeta de la mira) y activarla y desactivarla con `SetActive`.
- Cómo cambiar la sensibilidad del ratón **sin modificar los Starter Assets**, con un ***binding override*** y los **procesadores** del Input System.
- Cómo cambiar desde código el **tiempo de transición** del `CinemachineBrain`.

El paso tiene cuatro partes:

1. Datos de zoom de cada arma (`WeaponSO`).
2. La viñeta de la mira telescópica.
3. El script `WeaponZoom`: campo de visión, distancia de la cámara de tercera persona, mira telescópica y sensibilidad.
4. Mantener la pose de apuntar en tercera persona durante el zoom.

---

## Parte 1 – Datos de zoom de cada arma

### 1. Cuatro valores nuevos en WeaponSO

Cada arma hace zoom de una forma distinta, así que los valores del zoom van con el resto de datos del arma, en el ScriptableObject del Step 7. Abre `Assets/Scripts/Weapons/WeaponSO.cs` y añade, antes de la cabecera **Prefabs**:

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

Y sus propiedades de solo lectura, junto a las demás:

```csharp
public bool CanZoom => canZoom;
public float ZoomFieldOfView => zoomFieldOfView;
public float ZoomSensitivity => zoomSensitivity;
public bool UseScope => useScope;
```

**`[Range(min, max)]`** muestra el valor como un deslizador en el Inspector, y no deja que se salga del rango.

### 2. ¿Qué es el campo de visión?

El **campo de visión (FOV)** es el ángulo que ve la cámara, desde abajo hasta arriba de la pantalla. Nuestras cámaras usan **40°**. Si lo hacemos **más pequeño**, la cámara ve una parte más pequeña del mundo, pero llena toda la pantalla: todo se ve **más grande**, como con unos prismáticos. Eso es un zoom.

| FOV | Efecto |
|---|---|
| 40 | Vista normal |
| 30 | Zoom suave (×1,3 más o menos) |
| 10 | Zoom fuerte (×4 más o menos): una mira de francotirador |

### 3. Rellena las tres armas

Selecciona cada asset de `Assets/ScriptableObjects/Weapons` y rellena los valores de **Zoom**:

| | Pistol | MachineGun | Sniper |
|---|---|---|---|
| Can Zoom | ✔ | ✔ | ✔ |
| Zoom Field Of View | 30 | 30 | 10 |
| Zoom Sensitivity | 0.7 | 0.7 | 0.3 |
| Use Scope | | | ✔ |

---

## Parte 2 – La viñeta de la mira telescópica

### 4. Una imagen a pantalla completa

El paquete de arte tiene la imagen `GDTV Sharp Shooter Assets/Images/Zoom Vignette.png`: negra alrededor, y transparente en un círculo en el centro. Encima de la imagen de la cámara, parece la vista a través de una mira.

1. Clic derecho en **`OverlayCanvas`** > **UI > Image**, y llámala **`ZoomVignette`**.
2. Arrastra `Zoom Vignette` a **Source Image**. Desmarca **Raycast Target** (no necesita clics).
3. En el **Rect Transform**, abre los *anchor presets* y elige **stretch / stretch** (la esquina de abajo a la derecha de la cuadrícula) manteniendo **Alt**: la imagen llena toda la pantalla, sea cual sea su tamaño.
4. Arrastra `ZoomVignette` para que sea el **primer hijo** de `OverlayCanvas`. En un Canvas, los hijos se dibujan **en orden**: el primero se dibuja primero, y los siguientes encima. Así la **mira** (*crosshair*) se dibuja encima de la viñeta, y hace de retícula de la mira telescópica.
5. **Desmarca** el objeto (arriba a la izquierda del Inspector): está inactivo por defecto. `WeaponZoom` solo lo activa cuando miramos por la mira telescópica.

---

## Parte 3 – El script WeaponZoom

### 5. Qué hace WeaponZoom

`WeaponZoom` va en **`PlayerArmature`**, junto a `WeaponInventory`. En cada frame:

1. Lee el **botón derecho del ratón** (mantenido) y el **arma actual** del inventario.
2. Cuando empieza el zoom: baja la sensibilidad, pone la pose de apuntar y, si el arma tiene mira telescópica y estamos en tercera persona, pasa a primera persona.
3. Cuando termina el zoom: todo vuelve a la normalidad.
4. **`zoomAmount`** va suavemente de 0 a 1 (o al revés) y todos los valores se mezclan con él: el FOV de las dos cámaras y la distancia de la cámara de tercera persona.
5. Cuando el zoom está completo y estamos en primera persona con mira telescópica: viñeta activada y arma de primera persona oculta.

Crea `Assets/Scripts/Weapons/WeaponZoom.cs`:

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

### 6. Las ideas importantes, una a una

**El campo de visión de las cámaras.** En Cinemachine 3 la lente de una `CinemachineCamera` está en su campo **`Lens`**: `firstPersonCamera.Lens.FieldOfView = 30f;`. Guardamos los valores iniciales en `Awake` (`defaultFirstPersonFieldOfView`...), para poder volver a ellos, tengan las cámaras los valores que tengan en el Inspector.

**Un zoom suave.** `zoomAmount` es un número de 0 a 1:

```csharp
zoomAmount = Mathf.MoveTowards(zoomAmount, isZooming ? 1f : 0f, Time.deltaTime / zoomTime);
```

`MoveTowards` acerca el valor a su objetivo, pero nunca más de lo que indica el último parámetro. Con `Time.deltaTime / zoomTime`, tarda exactamente `zoomTime` segundos (0,15 s) en ir de 0 a 1. Después, **`Mathf.Lerp(a, b, t)`** da el valor entre `a` (t = 0) y `b` (t = 1):

```csharp
firstPersonCamera.Lens.FieldOfView = Mathf.Lerp(defaultFirstPersonFieldOfView, zoomFieldOfView, zoomAmount);
```

Es la misma idea que las poses del arma de los Steps 6 y 7: **un número de 0 a 1 controla toda la mezcla**.

**Tercera persona, como en Fortnite.** Con la pistola y la ametralladora, la cámara de tercera persona además se acerca al hombro. La distancia es un valor del componente **`CinemachineThirdPersonFollow`** de `ThirdPersonCamera` (**Camera Distance**, 4 m), y la mezclamos hasta `thirdPersonZoomDistance` (2 m).

**La mira telescópica en tercera persona.** Como en Fortnite, la mira del francotirador siempre se ve en primera persona. `StartZoom` llama a **`cameraModeSwitcher.SetMode(CameraMode.FirstPerson)`** (Step 1) y lo recuerda en `scopeFromThirdPerson`; `StopZoom` vuelve a tercera persona. El `CinemachineBrain` hace la transición entre cámaras en **0,6 s** (Step 1), demasiado lento para una mira, así que para estos dos cambios usamos una **transición más rápida** (`scopeBlendTime`, 0,15 s) y volvemos a la normal cuando ha terminado (`brain.IsBlending` es falso).

**La viñeta aparece en el momento justo.** `UpdateScopeView` espera a que el zoom esté completo (`zoomAmount >= 1`), la vista sea de primera persona y la transición de cámaras haya terminado. Entonces activa la viñeta y **desactiva la cámara overlay del arma de primera persona** (`FirstPersonWeaponCamera`, Step 6), para que el arma no tape la mira. La mira normal se queda: es la retícula.

**Cambiar de arma o de vista detiene el zoom.** `WeaponZoom` se suscribe al evento **`InventoryChanged`** del Step 7: cuando el jugador cambia, coge o suelta un arma, el zoom se detiene. Si el jugador pulsa **M** durante el zoom, también se detiene. En los dos casos hay que soltar el botón y volver a pulsarlo (`waitForButtonRelease`), para no entrar en una mira por sorpresa.

**`[DefaultExecutionOrder(110)]`** hace que este script se ejecute después de `CameraModeSwitcher` (100): cuando la mira cambia la vista, `WeaponZoom` tiene la última palabra en el frame.

### 7. La sensibilidad del ratón sin tocar los Starter Assets

En el curso, la sensibilidad del zoom se cambia con un método nuevo en el controlador de los Starter Assets. Nosotros no modificamos los Starter Assets, y nuestro `ThirdPersonController` no tiene un valor de sensibilidad, así que usamos el **Input System**.

Abre `Assets/Starter Assets/Runtime/InputSystem/StarterAssets.inputactions` y selecciona la acción **Look**, binding **Delta [Pointer]**. Tiene dos **procesadores** (*processors*): cambian el valor de la entrada antes de que lo lea ningún script.

- `InvertVector2(invertX=false)`: invierte el eje Y.
- `ScaleVector2(x=0.05, y=0.05)`: multiplica el movimiento del ratón por 0,05. **Esto es la sensibilidad.**

Un ***binding override*** sustituye algunos datos de un binding **mientras el juego se ejecuta**, sin cambiar el asset. `SetLookSensitivity` le da a cada binding de Look sus propios procesadores más **un `ScaleVector2` más** al final. Los procesadores se aplican uno detrás de otro, así que el movimiento se vuelve a multiplicar:

```
InvertVector2(invertX=false),ScaleVector2(x=0.05,y=0.05),ScaleVector2(x=0.3,y=0.3)
```

`RemoveBindingOverride` quita el override, y el binding vuelve a sus propios procesadores. Funciona para el ratón y para el stick del mando, y no hemos cambiado ningún archivo de los Starter Assets.

> Leemos la acción Look del componente **`PlayerInput`** del jugador (Starter Assets): `GetComponent<PlayerInput>().actions["Look"]`.

### 8. Configúralo en el Inspector

Añade **WeaponZoom** a `PlayerArmature` y rellena:

| Campo | Valor |
|---|---|
| First Person Camera | `FirstPersonCamera` |
| Third Person Camera | `ThirdPersonCamera` |
| First Person Weapon Camera | `Main Camera > FirstPersonWeaponCamera` |
| Zoom Vignette | `OverlayCanvas > ZoomVignette` |
| Zoom Time | 0.15 |
| Third Person Zoom Distance | 2 |
| Scope Blend Time | 0.15 |

---

## Parte 4 – Mantener la pose de apuntar durante el zoom

En tercera persona el personaje solo levantaba el arma al disparar (Step 6), y la bajaba al cabo de 1 segundo. Durante el zoom, el arma tiene que quedarse levantada, lista para disparar. En `Assets/Scripts/Player/WeaponArmIK.cs`:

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

Y en `UpdateAimAndRecoil`, el arma apunta mientras mantenemos el zoom **o** mientras hayamos disparado hace menos de `aimHoldTime` segundos:

```csharp
bool isAiming = isHoldingAim || Time.time - lastShotTime < aimHoldTime;
```

Por último, `WeaponZoom` necesita el arma de la mano. En `WeaponInventory`, añade una propiedad:

```csharp
// The weapon in the hand, or null before the first weapon is added.
public WeaponSO CurrentWeapon => GetWeapon(currentIndex);
```

---

## 9. Pruébalo

Pulsa **Play**:

- **Primera persona, pistola:** mantén el **botón derecho del ratón**. La vista se acerca suavemente, y el ratón se mueve un poco más lento. Suéltalo: la vista vuelve.
- Coge el **francotirador** y mantén el botón derecho: la vista se acerca mucho y aparece la **mira telescópica** redonda, con la mira en el centro. El arma de primera persona se oculta. El ratón va mucho más lento: apunta a un robot lejano y dispara.
- Pulsa **M** para pasar a **tercera persona**, con la ametralladora o la pistola: mantén el botón derecho. La cámara se acerca al hombro, y el personaje levanta el arma y la mantiene arriba.
- En tercera persona con el **francotirador**: mantén el botón derecho. La vista pasa a primera persona y aparece la mira telescópica. Suéltalo: vuelves a estar en tercera persona.
- Cambia de arma (**1**, **2**, rueda) durante el zoom: el zoom se detiene. Suelta el botón y vuelve a pulsarlo para hacer zoom con la nueva arma.

---

## Atajo para el profesor: construirlo automáticamente

Todos los pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step8WeaponZoomBuilder.cs`](../../Assets/Scripts/Editor/Step8WeaponZoomBuilder.cs):

**Tools > FPS TPS > Step 8 - Add Weapon Zoom**

Rellena los valores de zoom de los tres assets de armas, crea `ZoomVignette` (a pantalla completa, primer hijo de `OverlayCanvas`, inactiva), y añade y conecta `WeaponZoom` en `PlayerArmature`. Se puede volver a ejecutar sin problemas. Ejecútalo después de la herramienta del Step 7.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Scripts/Weapons/WeaponSO.cs` | Valores nuevos de zoom de cada arma: `canZoom`, `zoomFieldOfView`, `zoomSensitivity`, `useScope` |
| `Assets/Scripts/Weapons/WeaponZoom.cs` | Botón derecho mantenido: zoom suave del FOV, cámara de tercera persona más cerca, mira telescópica (vista de primera persona, viñeta, cámara del arma apagada) y menos sensibilidad del ratón |
| `OverlayCanvas > ZoomVignette` | Imagen de la mira telescópica a pantalla completa, inactiva por defecto, dibujada debajo de la mira |
| `Assets/Scripts/Player/WeaponArmIK.cs` | `SetAiming(bool)`: el arma de tercera persona se queda en la pose de apuntar durante el zoom |
| `Assets/Scripts/Weapons/WeaponInventory.cs` | Propiedad `CurrentWeapon` |
| `Assets/Scripts/Editor/Step8WeaponZoomBuilder.cs` | Lo construye todo automáticamente (atajo para el profesor) |

**Ideas clave:** un **campo de visión** más pequeño es un zoom; **`MoveTowards`** y **`Lerp`** lo hacen suave con un número de 0 a 1; una **imagen de interfaz** a pantalla completa que se activa con `SetActive` simula una mira telescópica; el orden de los hijos de un Canvas decide qué se dibuja encima; y un ***binding override*** con un **procesador `ScaleVector2`** extra cambia la sensibilidad del ratón sin tocar los Starter Assets.
