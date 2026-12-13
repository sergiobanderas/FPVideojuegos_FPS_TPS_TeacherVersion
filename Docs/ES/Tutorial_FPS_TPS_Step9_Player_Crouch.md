# Step 9 – Agacharse

**Objetivo:** al terminar este paso el jugador se **agacha** con **Ctrl izquierdo**:

- Pulsa **Ctrl izquierdo** una vez para agacharte, y otra vez para levantarte (un *toggle*, como en Fortnite).
- El personaje reproduce dos animaciones nuevas de **Mixamo**: **agachado quieto** y **caminar agachado**.
- La cámara baja, en primera y en tercera persona.
- El jugador es más bajo, así que cabe por debajo de obstáculos bajos, y camina más despacio (sin correr).
- El jugador **no puede levantarse debajo de un techo bajo**.
- **Saltar** primero levanta al jugador. Caer desde un borde también lo levanta.

**Qué vas a aprender:**

- Cómo descargar animaciones de **Mixamo** e importarlas en Unity como animaciones **Humanoid**.
- La pestaña **Animation** de un modelo: **Loop Time**, **Loop Pose** y **Root Transform** (*Bake Into Pose*).
- Cómo añadir un **parámetro**, un **estado** con un **Blend Tree** y **transiciones** a un **Animator Controller**.
- Cómo cambiar desde código la altura del **CharacterController** (y su centro).
- Cómo comprobar si hay sitio alrededor del jugador con **`Physics.CheckCapsule`**.

El paso tiene cuatro partes:

1. Descargar las animaciones de Mixamo.
2. Importarlas en Unity.
3. El Animator Controller: parámetro, Blend Tree y transiciones.
4. El script `PlayerCrouch`.

---

## Parte 1 – Descargar las animaciones de Mixamo

**Mixamo** ([mixamo.com](https://www.mixamo.com)) es una web gratuita de Adobe con cientos de animaciones de personajes hechas con captura de movimiento. Nuestro robot (`PlayerArmature`) es un personaje **Humanoid**, así que puede usar cualquier animación de Mixamo: Unity hace **retargeting** de la animación (la copia del esqueleto de Mixamo a nuestro esqueleto).

### 1. Inicia sesión

1. Ve a [mixamo.com](https://www.mixamo.com) e inicia sesión con una **cuenta de Adobe** (gratuita; créala si no tienes).
2. El personaje que aparece por defecto a la derecha nos sirve (**Y Bot**). Solo queremos la animación, no el personaje.

### 2. Busca las dos animaciones

1. Haz clic en la pestaña **Animations**, arriba a la izquierda.
2. Busca **crouching idle** y elige **Crouching Idle**: el personaje está agachado y no se mueve.
3. Busca **crouched walking** y elige **Crouched Walking**: el personaje camina agachado hacia delante.

A la derecha puedes cambiar algunos deslizadores (*Overdrive* es la velocidad, *Character Arm-Space* abre o cierra los brazos). Deja los valores por defecto.

> **In Place:** algunas animaciones de caminar tienen la casilla **In Place**: el personaje camina sin avanzar. **Crouched Walking no la tiene**, y no pasa nada: en Unity decidiremos qué hacer con ese avance (mira el paso 5).

### 3. Descarga cada animación

Haz clic en **Download** y elige:

| Opción | Valor | Por qué |
|---|---|---|
| **Format** | FBX for Unity (.fbx) | El formato que importa Unity |
| **Skin** | **Without Skin** | Solo queremos la animación, no el modelo Y Bot: el archivo es más pequeño |
| **Frames per Second** | 30 | Suficiente para un juego |
| **Keyframe Reduction** | none | Conserva todas las claves de la captura de movimiento |

Descarga las dos animaciones: obtienes `Crouching Idle.fbx` y `Crouched Walking.fbx`.

> **Licencia:** las animaciones de Mixamo se pueden usar gratis en tus juegos y proyectos, también comerciales. Ponemos los dos archivos FBX en nuestro proyecto, pero no son nuestros: no debes venderlos ni compartirlos como un pack de animaciones.

---

## Parte 2 – Importar las animaciones en Unity

### 4. Copia los archivos y configura el Rig

1. En la ventana **Project**, crea la carpeta `Assets/Mixamo`.
2. Arrastra dentro los dos archivos `.fbx`.
3. Selecciona `Crouching Idle.fbx`. En el **Inspector**, abre la pestaña **Rig**:
   - **Animation Type:** **Humanoid**.
   - **Avatar Definition:** **Create From This Model**.
   - Haz clic en **Apply**.
4. Haz lo mismo con `Crouched Walking.fbx`.

**¿Por qué Humanoid?** Una animación *Humanoid* no mueve los huesos por su nombre. Mueve "el brazo izquierdo", "la rodilla derecha"... de un esqueleto humano estándar (el **Avatar**). Por eso una animación hecha para el Y Bot funciona en nuestro robot: los dos tienen un Avatar humanoide.

### 5. La pestaña Animation

Selecciona `Crouching Idle.fbx` y abre la pestaña **Animation**. La lista de arriba tiene un clip, llamado `mixamo.com`.

1. Cambia su nombre a **`CrouchIdle`** (el campo del nombre, debajo de la lista).
2. Marca **Loop Time**: la animación vuelve a empezar cuando termina.
3. Marca **Loop Pose**: Unity mezcla el último fotograma con el primero, así el bucle no da saltos.
4. **Root Transform Rotation:** marca **Bake Into Pose**, *Based Upon* **Body Orientation**.
5. **Root Transform Position (Y):** marca **Bake Into Pose**, *Based Upon* **Feet**.
6. **Root Transform Position (XZ):** marca **Bake Into Pose**.
7. Haz clic en **Apply**.

Ahora `Crouched Walking.fbx`, igual, con estos cambios:

1. El nombre es **`CrouchWalk`**.
2. **Root Transform Position (XZ):** **sin** marcar (mira abajo).
3. Haz clic en **Apply**.

**¿Qué es el Root Transform?** El *root* (raíz) es el punto del personaje que lo mueve por el mundo. Una animación de captura de movimiento mueve la raíz: el actor gira un poco, sube y baja, camina hacia delante. *Bake Into Pose* significa "este movimiento es parte de la pose, no muevas el personaje con él":

- **Rotation** e **Y** integrados: el personaje no gira ni sube o baja por culpa de la animación.
- **XZ**: en el idle el actor se mueve un poco por el suelo, así que lo integramos y el personaje se queda quieto. En el caminar el actor **avanza**: si lo integráramos, el cuerpo avanzaría y volvería atrás de golpe al final de cada bucle. Sin integrar, el avance se queda en el *root motion*.

**¿Y adónde va el root motion?** A ningún sitio: el `Animator` de `PlayerArmature` tiene **Apply Root Motion** desactivado. El root motion se descarta y es el **CharacterController** el que mueve al jugador (el script `ThirdPersonController`). La animación solo mueve las piernas.

**La velocidad del caminar:** selecciona el clip `CrouchWalk` y mira la vista previa abajo del Inspector: la **Average Velocity** es de unos **1,25 m/s** (la longitud del vector). Si el jugador se mueve a esa velocidad cuando camina agachado, los pies no resbalan por el suelo. Usamos **1.25** en el Blend Tree y en el script.

---

## Parte 3 – El Animator Controller

Abre `Assets/Animations/PlayerArmature.controller` (doble clic): la ventana **Animator**. La **Base Layer** tiene los estados de los Starter Assets: `Idle Walk Run Blend` (naranja, el estado por defecto), `JumpStart`, `InAir` y `JumpLand`.

### 6. Un parámetro nuevo

En la pestaña **Parameters** (arriba a la izquierda), haz clic en **+ > Bool** y llámalo **`Crouch`**. El script lo pondrá a true cuando el jugador se agache.

### 7. Un estado con un Blend Tree

`Idle Walk Run Blend` es un **Blend Tree**: un estado que mezcla animaciones (quieto, caminar, correr) con un número, el parámetro `Speed` que `ThirdPersonController` actualiza en cada frame. Hacemos lo mismo para agacharse:

1. Clic derecho en un sitio vacío de la cuadrícula: **Create State > From New Blend Tree**. Renombra el estado a **`Crouch Idle Walk`**.
2. Con el estado seleccionado, en el Inspector: marca **Speed > Multiplier > Parameter** y elige **`MotionSpeed`** (como el estado de pie: la animación va más lenta si el joystick del mando está poco inclinado).
   Marca también **Foot IK** (mira abajo).
3. Doble clic en el estado para abrir el Blend Tree. Selecciona el nodo **Blend Tree**:
   - **Blend Type:** 1D. **Parameter:** **`Speed`**.
   - En **Motion**, haz clic dos veces en **+ > Add Motion Field**.
   - Primer campo: el clip **`CrouchIdle`**. Segundo campo: el clip **`CrouchWalk`**.
   - Desmarca **Automate Thresholds** y escribe los umbrales: **0** para `CrouchIdle` y **1.25** para `CrouchWalk`.
4. Haz clic en **Base Layer**, arriba de la ventana, para volver.

Cuando `Speed` vale 0 el robot reproduce el agachado quieto; cuando vale 1.25 (la velocidad de caminar agachado) reproduce el caminar agachado; entre medias, una mezcla de los dos.

**¿Por qué Foot IK?** La animación de Mixamo se hizo para el Y Bot, y sus piernas no son exactamente como las de nuestro robot. Cuando Unity copia la animación a nuestro esqueleto (retargeting), las rodillas se doblan igual, pero los pies no acaban en el mismo sitio: en el agachado quieto el pie derecho se **hunde** unos 13 cm en el suelo. Con **Foot IK** activado, el Animator usa IK (como los brazos del Step 3) para poner cada pie donde está en la animación original, así los pies se quedan sobre el suelo.

### 8. Las transiciones

1. Clic derecho en `Idle Walk Run Blend` > **Make Transition**, y haz clic en `Crouch Idle Walk`.
2. Selecciona la flecha. En el Inspector:
   - Desmarca **Has Exit Time**: la transición ocurre al momento, no cuando termina la animación.
   - **Settings > Transition Duration:** **0.2** (el tiempo para mezclar de pie a agachado).
   - **Conditions:** haz clic en **+**, elige `Crouch` y **true**.
3. Haz otra transición desde `Crouch Idle Walk` de vuelta a `Idle Walk Run Blend`, igual, con la condición `Crouch` **false**.

No necesitamos transiciones desde el agachado a `JumpStart` o `InAir`: el script levanta al jugador antes de un salto o de una caída, y `Idle Walk Run Blend` ya tiene esas transiciones.

---

## Parte 4 – El script PlayerCrouch

### 9. Qué hace PlayerCrouch

Crea `Assets/Scripts/Player/PlayerCrouch.cs`:

```csharp
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Crouch with Left Ctrl, like in Fortnite: press it once to crouch, and again to stand up.
///
/// When the player crouches:
/// - The Animator plays the crouch animations (Mixamo): the "Crouch" bool parameter of PlayerArmature.controller.
/// - The CharacterController gets shorter, so the player fits under low obstacles.
/// - The camera target (PlayerCameraRoot) goes down: the view is lower in first and third person.
/// - The player walks slower and can not sprint.
///
/// The player can not stand up under a low ceiling, and jumping or falling makes the player stand up.
/// The height and the camera change smoothly: crouchAmount goes from 0 (standing) to 1 (crouched).
/// </summary>
// Run before ThirdPersonController (order 0): the speed and the jump input are ready when it moves the player.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(CharacterController))]
public class PlayerCrouch : MonoBehaviour
{
    // Name of the bool parameter in the Animator Controller.
    private static readonly int CrouchParameter = Animator.StringToHash("Crouch");

    [Header("Crouch")]
    [Tooltip("Height (m) of the CharacterController when crouched. Standing, it is the height set in the CharacterController")]
    [SerializeField] private float crouchHeight = 1.4f;
    [Tooltip("Meters the camera goes down when crouched")]
    [SerializeField] private float cameraDrop = 0.4f;
    [Tooltip("Walk speed (m/s) when crouched. 1.25 is the speed of the CrouchWalk animation, so the feet do not slide")]
    [SerializeField] private float crouchMoveSpeed = 1.25f;
    [Tooltip("Seconds to crouch or stand up")]
    [SerializeField] private float crouchTime = 0.2f;

    [Header("Ceiling")]
    [Tooltip("Layers that can block the player when standing up. Uncheck 'Player' and 'FirstPersonWeapon'")]
    [SerializeField] private LayerMask ceilingLayers = ~0;

    [Header("Input")]
    [Tooltip("Action that toggles crouch")]
    [SerializeField] private InputAction crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");

    private CharacterController characterController;
    private ThirdPersonController playerController;
    private StarterAssetsInputs input;
    private Animator animator;
    private CameraModeSwitcher cameraModeSwitcher;
    private Transform cameraTarget;

    // Standing values, read at the start.
    private float standHeight;
    private float standCenterY;
    private float standCameraY;

    private bool isCrouching;
    private float crouchAmount;   // 0 = standing, 1 = crouched

    public bool IsCrouching => isCrouching;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<ThirdPersonController>();
        input = GetComponent<StarterAssetsInputs>();
        animator = GetComponent<Animator>();
        cameraModeSwitcher = GetComponent<CameraModeSwitcher>();
        cameraTarget = playerController.CinemachineCameraTarget.transform;

        standHeight = characterController.height;
        standCenterY = characterController.center.y;
        standCameraY = cameraTarget.localPosition.y;
    }

    private void OnEnable()
    {
        crouchAction.Enable();
    }

    private void OnDisable()
    {
        crouchAction.Disable();
    }

    private void Update()
    {
        if (crouchAction.WasPressedThisFrame())
        {
            if (isCrouching)
            {
                TryStandUp();
            }
            else if (playerController.Grounded)
            {
                SetCrouching(true);
            }
        }

        if (isCrouching)
        {
            HandleJumpAndFall();
        }

        // While crouched the player is slow, also after CameraModeSwitcher changes the speeds (key M).
        // It is set every frame, because pressing M sets the walk speeds of the new view again.
        if (isCrouching)
        {
            playerController.MoveSpeed = crouchMoveSpeed;
            playerController.SprintSpeed = crouchMoveSpeed;
        }

        // MoveTowards: crouchAmount reaches 0 or 1 in crouchTime seconds, so the change is smooth.
        crouchAmount = Mathf.MoveTowards(crouchAmount, isCrouching ? 1f : 0f, Time.deltaTime / crouchTime);
        ApplyHeight();
    }

    /// <summary>
    /// Jumping stands the player up (and then the jump happens). If the player can not stand up, there is no jump.
    /// Falling from a ledge also stands the player up.
    /// </summary>
    private void HandleJumpAndFall()
    {
        if (input.jump && !TryStandUp())
        {
            // The ThirdPersonController reads input.jump after this script: false = no jump.
            input.jump = false;
        }

        if (!playerController.Grounded)
        {
            SetCrouching(false);
        }
    }

    private bool TryStandUp()
    {
        if (IsCeilingAbove())
        {
            return false;
        }

        SetCrouching(false);
        return true;
    }

    private void SetCrouching(bool crouching)
    {
        isCrouching = crouching;
        animator.SetBool(CrouchParameter, crouching);

        if (!crouching)
        {
            // Back to the walk and sprint speeds of the current view (first or third person).
            cameraModeSwitcher.RefreshModeSettings();
        }
    }

    /// <summary>
    /// Is there room to stand up? A capsule as tall as the standing player: if it touches something, a ceiling is above.
    /// The bottom sphere starts a bit above the ground, so the floor does not count.
    /// </summary>
    private bool IsCeilingAbove()
    {
        float radius = characterController.radius * 0.9f;
        Vector3 bottom = transform.position + Vector3.up * (radius + 0.1f);
        Vector3 top = transform.position + Vector3.up * (standHeight - radius);
        return Physics.CheckCapsule(bottom, top, radius, ceilingLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Blends the height of the CharacterController and the camera target between standing and crouched.
    /// The center goes down with the height, so the feet stay on the ground.
    /// </summary>
    private void ApplyHeight()
    {
        float height = Mathf.Lerp(standHeight, crouchHeight, crouchAmount);
        characterController.height = height;
        characterController.center = new Vector3(0f, standCenterY - (standHeight - height) / 2f, 0f);

        Vector3 cameraPosition = cameraTarget.localPosition;
        cameraPosition.y = standCameraY - cameraDrop * crouchAmount;
        cameraTarget.localPosition = cameraPosition;
    }
}
```

### 10. Las ideas importantes, una a una

**Un toggle con una `InputAction` creada en código.** Como la tecla **M** de `CameraModeSwitcher`, la acción es un campo con un binding por defecto (`<Keyboard>/leftCtrl`), así no tocamos las input actions de los Starter Assets. `WasPressedThisFrame()` solo es true en el frame en que se pulsa la tecla: una pulsación, un cambio.

**`[DefaultExecutionOrder(-10)]`.** Unity llama primero al `Update` de los scripts con un orden más bajo. `ThirdPersonController` tiene orden 0, así que nuestro script se ejecuta **antes** en cada frame: cuando mueve al jugador, la velocidad de agachado ya está puesta, y si hemos cancelado el salto (`input.jump = false`), no ve el salto.

**La altura del CharacterController.** La cápsula del `CharacterController` se define con `height` y `center` (el centro se mide desde los pies del jugador, el `transform.position`). Si solo hiciéramos más pequeño `height`, la cápsula se encogería hacia su centro y los pies flotarían sobre el suelo. Por eso el centro baja la **mitad** de lo que baja la altura:

```
center.y = standCenterY - (standHeight - height) / 2
```

De pie: altura 1,8, centro 0,93. Agachado: altura 1,4, centro 0,73. La parte de abajo de la cápsula se queda en el suelo.

**¿Por qué 1,4 m?** De pie, la base de la cabeza del robot está a 1,6 m; en el agachado de Mixamo está a 1,2 m. Con una cápsula de 1,4 m la cabeza sigue dentro, así que la cabeza no atraviesa un techo bajo. Por la misma razón la cámara baja **0,4 m** (`cameraDrop`).

**La cámara baja.** Las dos cámaras de Cinemachine siguen a `PlayerCameraRoot` (Step 1). Si bajamos ese objeto, bajan **las dos** vistas: no hace falta cambiar las cámaras.

**`crouchAmount`: un número de 0 a 1.** Como el zoom del Step 8, `Mathf.MoveTowards` lo lleva a 1 (agachado) o a 0 (de pie) en `crouchTime` segundos, y `Mathf.Lerp` lo usa para mezclar la altura y la cámara. El Animator mezcla las animaciones él solo, con la transición de 0,2 s.

**La velocidad.** `CameraModeSwitcher` pone `MoveSpeed` y `SprintSpeed` cuando cambia la vista (primera persona 4 m/s, tercera persona 2 m/s). Mientras estamos agachados ponemos las dos a **1.25** en cada frame, así el jugador no puede correr y pulsar **M** agachado no lo vuelve rápido. Cuando el jugador se levanta, `cameraModeSwitcher.RefreshModeSettings()` vuelve a poner las velocidades de la vista actual. Añade este método a `CameraModeSwitcher`, encima de `ApplySettings`:

```csharp
    /// <summary>
    /// Applies again the settings of the current mode. PlayerCrouch calls it when the player stands up,
    /// to get back the walk and sprint speeds.
    /// </summary>
    public void RefreshModeSettings()
    {
        ApplySettings(currentMode == CameraMode.FirstPerson ? firstPersonSettings : thirdPersonSettings);
    }
```

**¿Puedo levantarme? `Physics.CheckCapsule`.** Devuelve true si una cápsula (dos esferas y el cilindro entre ellas) toca algún collider. Probamos una cápsula tan alta como el jugador **de pie**:

- La esfera de abajo empieza 0,1 m por encima del suelo, así el suelo no cuenta.
- El radio es un poco más pequeño que el radio del jugador (90 %), así una pared al lado del jugador no cuenta.
- **`ceilingLayers`** no debe incluir la capa `Player` (¡el propio collider del jugador!) ni `FirstPersonWeapon`.
- `QueryTriggerInteraction.Ignore`: los triggers (como los pickups de armas) no bloquean.

Si la cápsula toca algo, `TryStandUp` devuelve false y el jugador sigue agachado.

**Saltar y caer.** El salto de los Starter Assets es el bool `jump` de `StarterAssetsInputs`. Si es true mientras estamos agachados, intentamos levantarnos: si podemos, el jugador se levanta y salta en el mismo frame; si no, ponemos `jump` a false y no hay salto. Si el jugador no está `Grounded` (ha caminado fuera de un borde), se levanta: el Animator vuelve a `Idle Walk Run Blend`, que tiene la transición a `InAir`.

### 11. Configúralo en el Inspector

1. Selecciona `PlayerArmature` en la Hierarchy y haz clic en **Add Component > Player Crouch**.
2. **Ceiling Layers:** haz clic en la lista y desmarca **Player** y **FirstPersonWeapon** (deja las demás marcadas; *Ignore Raycast* también se puede desmarcar).
3. Los demás valores están bien: **Crouch Height** 1.4, **Camera Drop** 0.4, **Crouch Move Speed** 1.25, **Crouch Time** 0.2.
4. Guarda la escena.

---

## 12. Pruébalo

- **Primera persona:** pulsa **Ctrl izquierdo**. La vista baja suavemente. Camina con **W**: el jugador va despacio, y **Shift** no corre. Pulsa **Ctrl izquierdo** otra vez: la vista sube y la velocidad vuelve a ser normal.
- Pulsa **M** para **tercera persona**: el robot se agacha, y cuando camina reproduce el caminar agachado; cuando se para, el agachado quieto. Las armas siguen funcionando: apunta, dispara y haz zoom agachado.
- Pulsa **M** agachado: el jugador sigue agachado y lento.
- Agachado, pulsa **Espacio**: el jugador se levanta y salta.
- **Techo bajo:** pon un cubo en la escena como techo bajo (su parte de abajo a unos 1,5 m del suelo). Agáchate, camina por debajo y pulsa **Ctrl izquierdo** o **Espacio**: el jugador no puede levantarse. Sal de debajo y pulsa **Ctrl izquierdo**: ahora se levanta.

---

## Atajo para el profesor: construirlo automáticamente

Después de descargar los dos archivos FBX en `Assets/Mixamo` (Parte 1), todos los demás pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step9CrouchBuilder.cs`](../../Assets/Scripts/Editor/Step9CrouchBuilder.cs):

**Tools > FPS TPS > Step 9 - Add Player Crouch**

Configura la importación de los dos FBX (Rig **Humanoid**, y en la pestaña Animation los nombres de los clips, el bucle y el root transform), añade el parámetro `Crouch`, el estado Blend Tree `Crouch Idle Walk` (con Foot IK) y sus dos transiciones a `PlayerArmature.controller`, y añade `PlayerCrouch` a `PlayerArmature` con sus valores y las capas del techo. Se puede ejecutar otra vez sin problemas. Ejecútalo después de la herramienta del Step 8.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Mixamo/Crouching Idle.fbx` | Animación de Mixamo, Humanoid, clip `CrouchIdle` (bucle, raíz integrada) |
| `Assets/Mixamo/Crouched Walking.fbx` | Animación de Mixamo, Humanoid, clip `CrouchWalk` (bucle, avance sin integrar) |
| `Assets/Animations/PlayerArmature.controller` | Parámetro bool `Crouch`, Blend Tree `Crouch Idle Walk` sobre `Speed` (0 / 1.25, Foot IK) y las transiciones con el estado de pie |
| `Assets/Scripts/Player/PlayerCrouch.cs` | Toggle con Ctrl izquierdo: parámetro del Animator, CharacterController más bajo, cámara más baja, velocidad lenta, comprobación del techo, levantarse para saltar o al caer |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | `RefreshModeSettings()`: las velocidades de la vista actual, cuando el jugador se levanta |
| `Assets/Scripts/Editor/Step9CrouchBuilder.cs` | Lo construye todo automáticamente (atajo del profesor) |

**Ideas clave:** las animaciones de Mixamo funcionan en cualquier personaje **Humanoid** gracias al **Avatar**; **Bake Into Pose** deja el movimiento de la raíz dentro de la animación; un **Blend Tree** mezcla animaciones con un número (`Speed`); las **transiciones** con una condición **bool** y sin exit time cambian de estado al momento; el **CharacterController** se hace más bajo cambiando `height` **y** `center`; y **`Physics.CheckCapsule`** nos dice si hay sitio para levantarse.
