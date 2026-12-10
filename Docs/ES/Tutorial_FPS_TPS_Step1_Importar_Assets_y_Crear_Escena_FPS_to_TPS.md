# Step 1 – Importar los Starter Assets y crear una escena FPS ⇄ TPS

> Traducción al español. El original en inglés está en [`Docs/`](../Tutorial_FPS_TPS_Step1_Importar_Assets_y_Crear_Escena_FPS_to_TPS.md). Los nombres de menús, componentes y propiedades se dejan en inglés, tal como aparecen en el Editor de Unity.

**Objetivo:** al final de este paso tenemos una escena nueva, **Level1**, donde el jugador puede andar, correr y saltar, y cambiar entre la vista en **primera persona** y en **tercera persona** pulsando **M**. La cámara pasa de una vista a la otra de forma **suave**.

**Qué vas a aprender:**

- Cómo importar un paquete de la Unity Asset Store.
- Qué incluyen los *Starter Assets* de Unity y cómo están montadas sus escenas de ejemplo.
- Qué es **Cinemachine**: cámaras virtuales, el **CinemachineBrain**, la **Priority** y los **Blends**.
- Cómo leer una tecla con el **Input System** usando una `InputAction` en un script.
- Cómo ocultar el cuerpo de un personaje en primera persona sin perder su sombra.

---

## 1. Importar los Starter Assets

Usamos el paquete gratuito de Unity **Starter Assets – First Person & Third Person Character Controllers**:
https://assetstore.unity.com/packages/3d/characters/first-person-third-person-character-controllers-196526

1. Abre el enlace, inicia sesión con tu cuenta de Unity y pulsa **Add to My Assets**.
2. En Unity, abre **Window > Package Manager**.
3. En el panel de la izquierda, selecciona **My Assets** y busca *Starter Assets*.
4. Pulsa **Download** y después **Import**.
5. En la ventana de importación, deja todo seleccionado y pulsa **Import**.
6. Si Unity pide instalar dependencias (**Input System**, **Cinemachine**) o activar el nuevo Input System, acepta. Si pide reiniciar el Editor, hazlo.

Cuando termina la importación, aparece una carpeta nueva: **`Assets/Starter Assets`**.

### Qué hay dentro de `Assets/Starter Assets`

```
Starter Assets/
├── Editor/                       # Herramientas de editor del paquete (no tocar)
├── Runtime/
│   ├── Common/                   # BasicRigidBodyPush: permite al jugador empujar objetos
│   ├── FirstPersonController/
│   │   ├── Prefabs/              # PlayerCapsule, MainCamera, PlayerFollowCamera (FPS)
│   │   └── Scripts/              # FirstPersonController.cs
│   ├── ThirdPersonController/
│   │   ├── Character/            # Modelo del robot, animaciones, materiales, sonidos
│   │   ├── Prefabs/              # PlayerArmature, MainCamera, PlayerFollowCamera (TPS)
│   │   └── Scripts/              # ThirdPersonController.cs
│   ├── InputSystem/              # StarterAssets.inputactions + StarterAssetsInputs.cs
│   └── Mobile/                   # Controles táctiles
└── Sample/
    ├── Environment/              # Cajas, rampas, escaleras, paredes... del escenario de pruebas
    ├── FirstPersonController/Playground.unity   # Escena de ejemplo FPS
    └── ThirdPersonController/Playground.unity   # Escena de ejemplo TPS
```

> **Consejo:** no modifiques los archivos de `Starter Assets`. Si vuelves a importar o actualizas el paquete, tus cambios se perderían. Nuestros scripts van en `Assets/Scripts`.

---

## 2. Explorar las dos escenas de ejemplo

Abre las dos escenas y pulsa **Play** en cada una:

- `Assets/Starter Assets/Sample/FirstPersonController/Playground.unity`
- `Assets/Starter Assets/Sample/ThirdPersonController/Playground.unity`

Controles: **WASD** para moverse, **ratón** para mirar, **Espacio** para saltar, **Shift izquierdo** para correr.

Mira la **Hierarchy** de cada escena. Las dos tienen la misma estructura:

| Objeto | Qué hace |
|--------|----------|
| `MainCamera` | La `Camera` real de Unity. Tiene un componente **CinemachineBrain**. |
| `PlayerFollowCamera` | Una **Cinemachine Camera** (una *cámara virtual*) que sigue al jugador. |
| `PlayerCapsule` / `PlayerArmature` | El jugador: `CharacterController`, `PlayerInput`, `StarterAssetsInputs` y el script del controlador. |
| `PlayerCameraRoot` (hijo del jugador) | Un objeto vacío al que sigue la cámara de Cinemachine. El script del controlador lo gira con el ratón. |
| `Environment`, luces, probes... | El nivel. |

### ¿Qué es Cinemachine?

Cinemachine es el sistema de cámaras de Unity. La idea es sencilla:

- Hay **una cámara real** (`MainCamera`) con un **CinemachineBrain**.
- Puede haber **muchas cámaras virtuales** (componentes `CinemachineCamera`). Cada una describe *dónde* debería estar una cámara y *qué* debería mirar. Ellas no dibujan nada.
- El **Brain** mira todas las cámaras virtuales y copia en la cámara real la posición, la rotación y la lente de **la que tiene la Priority más alta**.
- Cuando cambia la cámara con más prioridad, el Brain no da un salto: hace un **blend** (interpola) de la cámara antigua a la nueva durante el tiempo que elijamos. **Esta es justo la transición suave que queremos.**

### Diferencias entre los ejemplos FPS y TPS

| | Ejemplo FPS | Ejemplo TPS |
|---|---|---|
| Jugador | `PlayerCapsule` (una cápsula, sin modelo) | `PlayerArmature` (robot con animaciones) |
| Script del controlador | `FirstPersonController` | `ThirdPersonController` |
| Rotación del cuerpo | Siempre mira hacia donde mira la cámara | Gira hacia la dirección en la que se mueve |
| `PlayerFollowCamera` | `Third Person Follow` con **Camera Distance = 0** (cámara en los ojos) | `Third Person Follow` con **Camera Distance = 4** y un desplazamiento al hombro |

Fíjate en que **las dos cámaras usan el mismo componente** (`CinemachineThirdPersonFollow`). Una cámara en primera persona no es más que una cámara en tercera persona con distancia 0.

---

## 3. Diseño: ¿cómo mezclamos FPS y TPS?

Una primera idea sería poner **los dos** scripts de controlador (`FirstPersonController` y `ThirdPersonController`) en el jugador y activar uno u otro. Esto da problemas:

- Cada script guarda sus propios ángulos de cámara privados (yaw y pitch). Al cambiar, el script nuevo no sabe hacia dónde miraba el otro, así que **la cámara da un salto**.
- Los dos scripts mueven el mismo `CharacterController` y giran el mismo `PlayerCameraRoot`.

Así que elegimos un diseño más sencillo:

1. **Un solo jugador:** `PlayerArmature` del ejemplo TPS, porque tiene un personaje visible con animaciones (lo necesitamos para la tercera persona).
2. **Un solo script de movimiento:** `ThirdPersonController`. Ya gira `PlayerCameraRoot` con el ratón, en coordenadas del mundo, así que la dirección de la cámara nunca salta al cambiar de vista.
3. **Dos cámaras de Cinemachine** que siguen al mismo `PlayerCameraRoot`:
   - `FirstPersonCamera` → el prefab `PlayerFollowCamera` del ejemplo **FPS**.
   - `ThirdPersonCamera` → la `PlayerFollowCamera` del ejemplo **TPS**.
4. **Un script nuestro, `CameraModeSwitcher`,** que, al pulsar **M**:
   - cambia la **Priority** de las dos cámaras (el Brain hace el blend suave),
   - cambia algunos ajustes del controlador (límites de la mirada y velocidades),
   - en primera persona, oculta el cuerpo y hace que mire en la dirección de la cámara.

---

## 4. Crear la escena Level1

Partimos de una copia de la escena de ejemplo TPS, así conservamos el escenario, las luces y el jugador.

1. En la ventana **Project**, selecciona `Assets/Starter Assets/Sample/ThirdPersonController/Playground.unity`.
2. Pulsa **Ctrl + D** para duplicarla.
3. Arrastra la copia a la carpeta `Assets/Scenes` y cámbiale el nombre a **`Level1`**.
4. Haz doble clic en `Level1` para abrirla.

---

## 5. Configurar la cámara en tercera persona

1. En la **Hierarchy**, selecciona `PlayerFollowCamera`.
2. Cámbiale el nombre a **`ThirdPersonCamera`** (F2).

Mira su componente **Cinemachine Camera**: el **Tracking Target** es `PlayerCameraRoot`. Y su componente **Cinemachine Third Person Follow**: **Shoulder Offset** `(1, 0, 0)`, **Camera Distance** `4`. Eso es lo que coloca la cámara detrás del hombro derecho.

---

## 6. Añadir la cámara en primera persona

1. En la ventana **Project**, ve a `Assets/Starter Assets/Runtime/FirstPersonController/Prefabs`.
2. Arrastra **`PlayerFollowCamera`** a la **Hierarchy**.
3. Cámbiale el nombre a **`FirstPersonCamera`**.
4. En su componente **Cinemachine Camera**:
   - **Tracking Target:** arrastra aquí `PlayerArmature > PlayerCameraRoot`.
   - **Lens > Near Clip Plane:** `0.1` (para no ver a través de las paredes cuando estamos muy cerca de ellas).
5. En su componente **Cinemachine Third Person Follow**:
   - **Shoulder Offset:** `(0, 0.25, 0)`.

¿Por qué ese Shoulder Offset? En el ejemplo FPS, `PlayerCameraRoot` está a la altura de los ojos de la cápsula. En el robot del ejemplo TPS está a la altura del pecho (1.375 m), así que subimos la cámara 0.25 m para ponerla en los ojos.

---

## 7. Hacer suave la transición

1. Selecciona `MainCamera`.
2. En el componente **Cinemachine Brain**, busca **Default Blend**:
   - Style: **Ease In Out** (empieza despacio, acelera y termina despacio).
   - Time: **0.6** segundos.

A partir de ahora, cada vez que cambie la cámara activa, el Brain tardará 0.6 segundos en pasar de una a otra.

> Más adelante, prueba otros estilos (**Linear**, **Hard In**, **Cut**...) y otros tiempos para notar la diferencia.

---

## 8. El script CameraModeSwitcher

Crea la carpeta `Assets/Scripts/Player` y dentro un nuevo **MonoBehaviour Script** llamado **`CameraModeSwitcher`**.

El script completo está en [`Assets/Scripts/Player/CameraModeSwitcher.cs`](../../Assets/Scripts/Player/CameraModeSwitcher.cs). Veamos sus partes importantes.

### 8.1 Los modos de cámara

```csharp
public enum CameraMode
{
    FirstPerson,
    ThirdPerson
}
```

Un `enum` da nombre a una lista fija de opciones. Es más claro que usar un `bool isFirstPerson` y nos permite añadir más modos en el futuro.

### 8.2 Referencias y ajustes en el Inspector

```csharp
[SerializeField] private ThirdPersonController playerController;
[SerializeField] private CinemachineCamera firstPersonCamera;
[SerializeField] private CinemachineCamera thirdPersonCamera;
[SerializeField] private Renderer[] bodyRenderers;
```

`[SerializeField] private` muestra un campo privado en el Inspector. Así otros scripts no pueden cambiarlo por error, pero nosotros podemos asignarlo en el Editor.

Cada modo tiene sus propios ajustes, agrupados en un pequeño `struct`:

```csharp
[System.Serializable]
public struct ModeSettings
{
    public float topClamp;     // how far down the camera can look
    public float bottomClamp;  // how far up the camera can look
    public float moveSpeed;
    public float sprintSpeed;
}
```

- En **primera persona** podemos mirar casi en vertical hacia arriba y hacia abajo (±89°) y andamos más rápido (4 m/s), como en el ejemplo FPS.
- En **tercera persona** usamos los valores del ejemplo TPS (70° / -30°, 2 m/s).

### 8.3 Leer la tecla M con el Input System

```csharp
[SerializeField] private InputAction switchModeAction =
    new InputAction("SwitchMode", InputActionType.Button, "<Keyboard>/m");

private void OnEnable()  { switchModeAction.Enable(); }
private void OnDisable() { switchModeAction.Disable(); }
```

Una `InputAction` declarada en un script aparece en el Inspector, donde puedes añadir más *bindings* (por ejemplo, un botón del mando) sin tocar el código. El texto `"<Keyboard>/m"` es el binding por defecto: la tecla **M**.

Las acciones creadas así están **desactivadas por defecto**, así que las activamos en `OnEnable` y las desactivamos en `OnDisable`.

En `Update` comprobamos si la tecla se ha pulsado **en este frame**:

```csharp
if (switchModeAction.WasPressedThisFrame())
{
    ToggleMode();
}
```

### 8.4 Cambiar de cámara: la Priority

```csharp
private const int ActivePriority = 20;
private const int InactivePriority = 10;

public void SetMode(CameraMode mode)
{
    currentMode = mode;
    bool isFirstPerson = mode == CameraMode.FirstPerson;

    firstPersonCamera.Priority = isFirstPerson ? ActivePriority : InactivePriority;
    thirdPersonCamera.Priority = isFirstPerson ? InactivePriority : ActivePriority;

    ApplySettings(isFirstPerson ? firstPersonSettings : thirdPersonSettings);
}
```

Esta es la clave de todo el paso. **No movemos la cámara nosotros**: solo decimos qué cámara virtual es más importante. El **CinemachineBrain** detecta el cambio y hace el blend suave que configuramos en la sección 7.

`condición ? a : b` es el *operador ternario*: si la condición es verdadera devuelve `a`; si no, `b`.

`ApplySettings` copia los ajustes del modo en los campos públicos de `ThirdPersonController` (`TopClamp`, `BottomClamp`, `MoveSpeed`, `SprintSpeed`).

### 8.5 En primera persona, el cuerpo mira hacia donde mira la cámara

`ThirdPersonController` gira al personaje hacia la dirección en la que se mueve. En un FPS queremos que el cuerpo mire siempre hacia donde mira la cámara, así que en cada frame copiamos el ángulo horizontal (*yaw*) de `PlayerCameraRoot` al jugador:

```csharp
private void FaceCameraDirection()
{
    float cameraYaw = playerController.CinemachineCameraTarget.transform.eulerAngles.y;
    transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
}
```

Para asegurarnos de que nuestra rotación se aplica **después** de la de `ThirdPersonController`, la clase tiene este atributo:

```csharp
[DefaultExecutionOrder(100)]
public class CameraModeSwitcher : MonoBehaviour
```

Los scripts se ejecutan según su orden de ejecución (por defecto 0). Con 100, nuestro `Update` se ejecuta después del `Update` del controlador.

### 8.6 Ocultar el cuerpo en primera persona (pero mantener la sombra)

Si la cámara está dentro de la cabeza del robot, veríamos el interior del modelo. Por eso, en primera persona ocultamos el cuerpo:

```csharp
ShadowCastingMode shadowMode = isBodyVisible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
foreach (Renderer bodyRenderer in bodyRenderers)
{
    bodyRenderer.shadowCastingMode = shadowMode;
}
```

`ShadowCastingMode.ShadowsOnly` hace invisible un renderer, pero **sigue proyectando su sombra**: al mirar al suelo ves tu propia sombra, y eso da más realismo.

No ocultamos el cuerpo nada más pulsar M. Esperamos a que la cámara esté **cerca de los ojos** (a menos de `hideBodyDistance`, 0.5 m). Así, durante el blend de tercera a primera persona, el jugador ve cómo la cámara vuela hacia la cabeza del personaje:

```csharp
bool cameraIsAtEyes = Vector3.Distance(mainCamera.position, firstPersonCamera.transform.position) < hideBodyDistance;
bool shouldBeVisible = currentMode == CameraMode.ThirdPerson || !cameraIsAtEyes;
```

---

## 9. Añadir el script al jugador

1. Selecciona `PlayerArmature` en la **Hierarchy**.
2. Pulsa **Add Component** y añade **Camera Mode Switcher**.
   - **Player Controller** y **Body Renderers** se rellenan solos gracias al método `Reset()` del script. Si están vacíos, arrastra `PlayerArmature` a *Player Controller*, y el objeto `Armature_Mesh` (dentro de `Geometry`) a *Body Renderers*.
3. Arrastra `FirstPersonCamera` a **First Person Camera**.
4. Arrastra `ThirdPersonCamera` a **Third Person Camera**.
5. **Start Mode:** `First Person`.
6. Guarda la escena (**Ctrl + S**).

Por último, añade la escena a la build: **File > Build Profiles > Scene List > Add Open Scenes**.

---

## 10. Pruébalo

Pulsa **Play** en `Level1`:

- El juego empieza en **primera persona**. Muévete con **WASD**, mira con el **ratón**; **Espacio** salta y **Shift** corre. Mira al suelo: ves tu sombra.
- Pulsa **M**: la cámara se aleja suavemente hasta detrás del hombro del robot (**tercera persona**). El robot se ve y gira hacia donde camina.
- Vuelve a pulsar **M**: la cámara vuela de nuevo a la cabeza y el cuerpo desaparece cuando llega.

Experimenta en modo Play: cambia el **Default Blend** de `MainCamera`, o los **Mode Settings** de `CameraModeSwitcher`, y mira qué pasa.

---

## Atajo para el profesor: crear la escena automáticamente

Las secciones 4 a 9 también se pueden hacer automáticamente con el script de editor [`Assets/Scripts/Editor/Level1SceneBuilder.cs`](../../Assets/Scripts/Editor/Level1SceneBuilder.cs):

**Tools > FPS TPS > Create Level1 Scene**

Duplica la escena de ejemplo TPS, añade y configura las cámaras, ajusta el blend, añade `CameraModeSwitcher` al jugador, guarda `Assets/Scenes/Level1.unity` y la añade a la lista de escenas de la build. Los scripts que están dentro de una carpeta llamada `Editor` solo se ejecutan en el Editor de Unity y no se incluyen en la build del juego.

---

## Limitaciones conocidas (las arreglaremos en próximos pasos)

- En primera persona, si andas de lado o hacia atrás, la sombra muestra al robot corriendo hacia delante: el robot solo tiene una animación de "correr hacia delante". Añadiremos animaciones de movimiento lateral (*strafe*) cuando trabajemos el apuntado.
- Todavía no hay arma: llega en los próximos pasos.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Starter Assets/` | Paquete de Unity importado: controladores, robot, escenas de ejemplo |
| `Assets/Scenes/Level1.unity` | Nuestra escena, basada en el ejemplo TPS |
| `FirstPersonCamera` | Cámara de Cinemachine en los ojos (del ejemplo FPS) |
| `ThirdPersonCamera` | Cámara de Cinemachine detrás del hombro (del ejemplo TPS) |
| `MainCamera` → `CinemachineBrain` | Muestra la cámara con más prioridad y hace el blend entre ellas |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | Cambia el modo con **M** |
| `Assets/Scripts/Editor/Level1SceneBuilder.cs` | Crea la escena automáticamente (atajo para el profesor) |

**Idea clave:** con Cinemachine nunca movemos la cámara a mano. Creamos una cámara virtual por cada punto de vista y cambiamos su **Priority**; el **Brain** hace la transición suave por nosotros.
