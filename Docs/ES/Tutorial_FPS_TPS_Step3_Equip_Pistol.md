# Step 3 – Equipar una pistola (FPS y TPS)

> Traducción al español. El original en inglés está en [`Docs/`](../Tutorial_FPS_TPS_Step3_Equip_Pistol.md). Los nombres de menús, componentes y propiedades se dejan en inglés, tal como aparecen en el Editor de Unity.

**Objetivo:** al final de este paso el jugador lleva una **pistola** en las dos vistas:

- **Primera persona (FPS):** solo se ve la parte de arriba de la pistola (el cañón) en la esquina inferior derecha de la pantalla, y hay una **retícula** (*crosshair*) en el centro.
- **Tercera persona (TPS):** el personaje sujeta la pistola con la mano derecha, con el **brazo levantado** y apuntando hacia delante. El brazo sube y baja con la cámara.

**Qué vas a aprender:**

- Por qué un shooter usa **dos modelos del arma**: uno para la vista en primera persona y otro para el personaje.
- Cómo organizar un arma: un **padre** vacío que es el que movemos, y un hijo **Model** que contiene el modelo 3D.
- Qué es el **Near Clip Plane** de la cámara y por qué el arma FPS necesita uno pequeño.
- Cómo hacer una **retícula** con un **Canvas en Screen Space - Overlay**, un **Canvas Scaler** y una **Image**.
- Cómo pegar un objeto a un **hueso** de un personaje humanoide.
- Qué es la **cinemática inversa (IK)** y cómo mover una mano con `OnAnimatorIK`.

---

## 1. Los recursos que usamos

Los **GDTV Sharp Shooter Assets** ya están en el proyecto (mira el Step 2). En este paso usamos:

| Recurso | Ruta |
|---|---|
| Modelo de la pistola | `GDTV Sharp Shooter Assets/Models/Kinetic Weapons/Pistol_02_Blue_Team.fbx` |
| Material de paleta | `GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette` |
| Imagen de la retícula | `GDTV Sharp Shooter Assets/Images/Crosshair` (ya importada como **Sprite**) |

> Recuerda: **usamos** estos recursos, pero nunca los modificamos. Si necesitamos cambiar un material, primero lo copiamos a `Assets/Materials`.

---

## 2. Un jugador, dos armas

Nuestro jugador puede cambiar entre primera y tercera persona con **M**. El arma tiene que verse bien en las dos vistas, pero las dos vistas son muy distintas:

- En **primera persona**, el cuerpo está oculto y la cámara está en los ojos. El arma tiene que estar **delante de la cámara**, siempre en el mismo sitio de la pantalla, como en cualquier FPS.
- En **tercera persona**, vemos al personaje entero. El arma tiene que estar **en la mano del personaje** y moverse con el brazo.

Muchos shooters lo resuelven con **dos modelos de la misma arma**:

| Modelo | Padre | Visible |
|---|---|---|
| `PistolFPS` | `FirstPersonCamera` | Solo en primera persona |
| `PistolTPS` | El hueso de la mano derecha del personaje | Solo en tercera persona (su sombra se ve siempre) |

La lógica de disparo (próximos pasos) no dependerá del modelo: las balas saldrán del centro de la pantalla (la retícula) en las dos vistas.

### La estructura de un arma

Las dos armas tienen la misma estructura:

```
PistolFPS            ← objeto vacío: el que movemos y giramos para colocar el arma
└── Model            ← objeto vacío: gira el FBX para que el cañón apunte hacia delante (+Z)
    └── Pistol_02_Blue_Team   ← el modelo FBX
```

¿Por qué dos objetos vacíos?

- El modelo FBX se hizo con el cañón apuntando a **-X**. El objeto **Model** lo gira (rotación Y = 90) para que el cañón apunte a **+Z**, la dirección "hacia delante" en Unity. También lo desplaza para que la **empuñadura** quede en el origen del arma.
- Así el padre (`PistolFPS`) tiene un "hacia delante" limpio: cuando lo giramos, el arma gira alrededor de su empuñadura, como en una mano de verdad.
- Más adelante tendremos más armas (ametralladora, francotirador): cada una tendrá la misma estructura y bastará con activar un padre u otro.

---

## 3. Primera persona: la pistola delante de la cámara

1. En la Hierarchy, selecciona **`FirstPersonCamera`** y crea un hijo vacío: **clic derecho > Create Empty**. Llámalo **`PistolFPS`**.
   - **Position** `(0.2, -0.3, 0.5)`: a la derecha, abajo y delante de la cámara. Está tan abajo que solo se ve la parte de arriba de la pistola (la corredera y el cañón): la empuñadura queda por debajo de la pantalla, como en muchos FPS.
   - **Rotation** `(-5, -8, 0)`: el cañón apunta un poco hacia arriba y hacia la izquierda, hacia la retícula.
2. Dentro de `PistolFPS`, crea otro hijo vacío: **`Model`**.
   - **Position** `(0, 0.05, 0.05)`, **Rotation** `(0, 90, 0)`.
3. Arrastra `Pistol_02_Blue_Team.fbx` desde la ventana Project sobre `Model`. Resetea su Transform.
4. Arrastra el material **Colour Palette** sobre la pistola.
5. Selecciona el modelo de la pistola y, en su **Mesh Renderer**, pon **Lighting > Cast Shadows** en **Off**. El arma FPS no está donde está la mano del personaje, así que su sombra flotaría en el aire (con la sombra del arma TPS es suficiente).

¿Por qué es hija de la **cámara**? Un hijo se mueve y gira con su padre. La cámara sigue a la cabeza y gira con el ratón, así que la pistola se queda en el mismo sitio de la pantalla. La pistola no es hija del cuerpo, porque el cuerpo solo gira a izquierda y derecha, no arriba y abajo.

> **Consejo:** para colocar el arma, entra en modo **Play**, selecciona `PistolFPS` y cambia su Position y su Rotation mientras miras la vista **Game**. Después **copia** los valores del Transform (clic derecho en el Transform > Copy), sal del modo Play y **pégalos** (Paste > Component Values): los cambios hechos en modo Play se pierden al parar.

### El Near Clip Plane

Mira arriba y abajo en primera persona: puede que desaparezca parte de la pistola. Una cámara solo dibuja lo que está entre dos distancias: el **Near Clip Plane** y el **Far Clip Plane**. Todo lo que esté más cerca que el plano cercano se corta.

1. Selecciona **`FirstPersonCamera`**.
2. En el componente **CinemachineCamera**, abre **Lens** y pon **Near Clip Plane** a **`0.01`**. No puede ser 0.

La cámara en tercera persona mantiene su valor: está lejos del personaje.

---

## 4. La retícula: un canvas superpuesto

La retícula es una imagen de **UI** en el centro de la pantalla.

1. **Clic derecho en la Hierarchy > UI > Canvas.** Llámalo **`OverlayCanvas`**.
   - Puede que Unity cree también un **EventSystem**. Sirve para hacer clic en elementos de UI, como botones. Nuestra escena ya tiene uno (`UI_EventSystem`, de los Starter Assets), así que borra el nuevo.
2. En el componente **Canvas**, comprueba que **Render Mode** es **Screen Space - Overlay**: el canvas se dibuja por encima del juego y siempre cubre toda la pantalla.
3. En el componente **Canvas Scaler**:
   - **UI Scale Mode:** `Scale With Screen Size` → la UI mantiene el mismo tamaño en proporción a la pantalla, con cualquier resolución.
   - **Reference Resolution:** `1920 x 1080`.
   - **Match:** `0.5` (el ancho y el alto cuentan igual).
4. **Clic derecho en `OverlayCanvas` > UI > Image.** Llámala **`Crosshair`**.
   - **Rect Transform:** anclaje en el **centro** (el valor por defecto), **Pos X / Pos Y** `0`, **Width / Height** `40`.
   - **Image > Source Image:** arrastra el sprite `Crosshair`.
   - **Raycast Target:** desactivado. La retícula es solo un dibujo: no necesita recibir clics.

La retícula solo se ve en **primera persona** (sección 7). En tercera persona vemos al personaje con la pistola, y en un paso posterior añadiremos un apuntado propio para esa vista.

---

## 5. Tercera persona: la pistola en la mano

### Encontrar el hueso de la mano

El personaje es un modelo **humanoide**: dentro de `PlayerArmature > Skeleton` hay una jerarquía de **huesos** (Hips, Spine, Chest...). Cuando se reproduce una animación, los huesos se mueven y la malla los sigue.

Si hacemos que la pistola sea **hija del hueso de la mano derecha**, se moverá con la mano en todas las animaciones.

1. Despliega `PlayerArmature > Skeleton > Hips > Spine > Chest > UpperChest > Right_Shoulder > Right_UpperArm > Right_LowerArm > Right_Hand`.
2. Crea un hijo vacío de **`Right_Hand`**: **`PistolTPS`**.
   - **Position** `(0.026, -0.038, 0.049)`, **Rotation** `(84.4, 209.8, 356.2)`.
3. Dentro, crea el mismo hijo **`Model`** que en la pistola FPS (Position `(0, 0.05, 0.05)`, Rotation `(0, 90, 0)`), arrastra dentro el FBX de la pistola y ponle el material **Colour Palette**. Deja **Cast Shadows** activado.

Los valores de rotación parecen raros porque los ejes de un hueso no coinciden con los ejes del mundo: cada hueso tiene su propia orientación. Son los valores que colocan la empuñadura **dentro del puño** y el cañón **hacia delante** cuando el brazo está levantado (siguiente sección). Los encontramos probando en modo Play.

Pulsa Play y cambia a tercera persona: la pistola está en la mano, pero el brazo cuelga hacia abajo. Las animaciones de los Starter Assets no tienen una postura de "apuntar". Vamos a levantar el brazo por código.

---

## 6. Levantar el brazo con cinemática inversa (IK)

### ¿Qué es la IK?

- **Cinemática directa** (*Forward Kinematics*, lo que hacen las animaciones): giramos el hombro, luego el codo, luego la muñeca... y la mano acaba en algún sitio.
- **Cinemática inversa** (*Inverse Kinematics*, IK): decimos **dónde tiene que estar la mano**, y Unity calcula cómo doblar el hombro, el codo y la muñeca para llegar allí.

Los personajes humanoides de Unity traen IK incorporada. Solo necesitamos dos cosas:

1. **IK Pass** activado en la capa del **Animator Controller**.
2. Un script con el método **`OnAnimatorIK`**, en el mismo objeto que el **Animator**.

### Activar IK Pass (en una copia del controller)

El Animator de `PlayerArmature` usa `StarterAssetsThirdPerson.controller`, que está dentro de `Starter Assets`. Ese paquete no se modifica, así que usamos una copia:

1. Crea la carpeta **`Assets/Animations`**.
2. Selecciona `Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller` y pulsa **Ctrl + D** para duplicarlo. Mueve la copia a `Assets/Animations` y llámala **`PlayerArmature`**.
3. Haz doble clic en ella para abrir la ventana **Animator**. En la pestaña **Layers**, pulsa el icono del **engranaje** de la **Base Layer** y activa **IK Pass**.
4. Selecciona `PlayerArmature` en la Hierarchy y arrastra el controller nuevo al campo **Controller** de su **Animator**.

### El script WeaponArmIK

Crea `Assets/Scripts/Player/WeaponArmIK.cs` y añádelo a **`PlayerArmature`** (el objeto que tiene el Animator). Arrastra **`PlayerCameraRoot`** a su campo **Aim Source**.

```csharp
[RequireComponent(typeof(Animator))]
public class WeaponArmIK : MonoBehaviour
{
    [SerializeField] private Transform aimSource;      // PlayerCameraRoot
    [SerializeField] private float maxAimPitch = 60f;
    [Range(0f, 1f)]
    [SerializeField] private float weight = 1f;
    [SerializeField] private float armReach = 0.5f;
    [SerializeField] private float handSideOffset = 0.12f;
    [SerializeField] private Vector3 handRotationOffset = new Vector3(0f, 0f, -90f);

    private Animator animator;
    private Transform rightShoulder;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        // A humanoid Animator knows the bones by their role, whatever their names are.
        rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        Quaternion aimRotation = GetAimRotation();

        // The hand goes in front of the shoulder, in the aim direction.
        Vector3 handPosition = rightShoulder.position + aimRotation * new Vector3(handSideOffset, 0f, armReach);
        Quaternion handRotation = aimRotation * Quaternion.Euler(handRotationOffset);

        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, handPosition);
        animator.SetIKRotation(AvatarIKGoal.RightHand, handRotation);
    }

    private Quaternion GetAimRotation()
    {
        float pitch = 0f;
        if (aimSource != null)
        {
            // eulerAngles.x goes from 0 to 360: DeltaAngle turns it into -180..180.
            pitch = Mathf.DeltaAngle(0f, aimSource.eulerAngles.x);
            pitch = Mathf.Clamp(pitch, -maxAimPitch, maxAimPitch);
        }

        return Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);
    }
}
```

Cómo funciona:

1. El Animator llama a **`OnAnimatorIK`** en cada frame, **después** de calcular la animación y **antes** de aplicarla. Es el momento justo para cambiar la postura.
2. **`GetAimRotation`** construye la dirección de apuntado: el **yaw** (izquierda/derecha) del cuerpo y el **pitch** (arriba/abajo) de `PlayerCameraRoot`, que es el objeto que gira la cámara cuando mueves el ratón. Así, cuando miras hacia arriba, el brazo sube.
3. La **posición de la mano** está delante del hombro: `armReach` metros hacia delante y `handSideOffset` metros hacia la derecha. `aimRotation * vector` gira el vector hacia la dirección de apuntado.
4. La **rotación de la mano** es la rotación de apuntado más `handRotationOffset`. **Z = -90** gira la palma hacia un lado, con el pulgar hacia arriba: como se sujeta una pistola.
5. **`SetIKPositionWeight` / `SetIKRotationWeight`** indican cuánto gana la IK frente a la animación: `0` = solo la animación, `1` = solo la IK. Prueba `0.5` en el Inspector durante el Play.

> El resto del cuerpo mantiene su animación: el personaje sigue andando, corriendo y saltando, pero con el brazo levantado.

### Llevar la cámara en tercera persona al hombro

Con la cámara justo detrás del personaje, el cuerpo tapa el brazo. Muévela un poco más hacia el hombro derecho:

1. Selecciona **`ThirdPersonCamera`**.
2. En **CinemachineThirdPersonFollow**, pon **Camera Side** a **`0.8`** (0 = hombro izquierdo, 0.5 = centro, 1 = hombro derecho).

Esta vista "por encima del hombro" es la vista clásica de los shooters en tercera persona.

---

## 7. Mostrar cada arma en su vista: CameraModeSwitcher

`CameraModeSwitcher` (Step 1) ya oculta el cuerpo en primera persona (solo se dibuja su sombra). Lo usamos también para las armas:

- La **pistola TPS** forma parte del personaje, así que añadimos su renderer a **Body Renderers**: se oculta junto con el cuerpo y su sombra se mantiene.
- La **pistola FPS** y la **retícula** son lo contrario: tienen que verse **solo** en primera persona. Añadimos una lista nueva, **First Person Only Objects**.

Los cambios en `CameraModeSwitcher.cs`:

```csharp
[Tooltip("Objects shown only in first person, like the first person weapon and the crosshair")]
[SerializeField] private GameObject[] firstPersonOnlyObjects;
```

```csharp
private void SetBodyVisible(bool visible)
{
    isBodyVisible = visible;

    // ShadowsOnly: the body is invisible but still casts its shadow on the ground.
    ShadowCastingMode shadowMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
    foreach (Renderer bodyRenderer in bodyRenderers)
    {
        bodyRenderer.shadowCastingMode = shadowMode;
    }

    // The first person objects (the FPS weapon, the crosshair) are the opposite: only visible when the body is hidden.
    foreach (GameObject firstPersonObject in firstPersonOnlyObjects)
    {
        firstPersonObject.SetActive(!visible);
    }
}
```

`UpdateBodyVisibility` llama a `SetBodyVisible` cuando cambia la visibilidad, y `Start` llama a `SetBodyVisible(true)` para que todo empiece en el estado correcto.

Recuerda que el cuerpo solo se oculta cuando la cámara **llega** a los ojos. Así, durante el blend de la cámara, el jugador ve la pistola TPS en la mano, y la pistola FPS aparece cuando la cámara está en los ojos.

En el Inspector de `PlayerArmature > CameraModeSwitcher`:

1. **Body Renderers:** añade el modelo de la pistola que está dentro de `PistolTPS`.
2. **First Person Only Objects:** añade `PistolFPS` y `OverlayCanvas > Crosshair`.

---

## 8. Pruébalo

Pulsa **Play**:

- **Primera persona:** el cañón de la pistola está en la esquina inferior derecha y la retícula en el centro. Mira arriba y abajo: la pistola se queda en el mismo sitio de la pantalla y nunca se corta.
- Pulsa **M**: la retícula desaparece, la cámara se aleja y ves al personaje con el **brazo levantado**, sujetando la pistola. Mueve el ratón arriba y abajo: el brazo lo sigue. Anda, corre y salta: las piernas mantienen sus animaciones.
- Vuelve a pulsar **M**: cuando la cámara llega a los ojos, aparecen la pistola FPS y la retícula.

---

## Atajo para el profesor: montarlo automáticamente

Todas las secciones de este paso se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step3WeaponBuilder.cs`](../../Assets/Scripts/Editor/Step3WeaponBuilder.cs):

**Tools > FPS TPS > Step 3 - Equip Pistol**

Crea las dos pistolas, el Animator Controller `PlayerArmature` con IK Pass, el componente `WeaponArmIK` y el canvas con la retícula, y ajusta los valores de las cámaras y las listas de `CameraModeSwitcher`. Se puede volver a ejecutar sin problemas.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `FirstPersonCamera > PistolFPS` | Pistola delante de la cámara, solo visible en primera persona |
| `Right_Hand > PistolTPS` | Pistola en la mano del personaje, oculta junto con el cuerpo en primera persona |
| `OverlayCanvas > Crosshair` | Retícula en el centro de la pantalla (solo en primera persona) |
| `Assets/Animations/PlayerArmature.controller` | Copia del controller de los Starter Assets, con **IK Pass** activado |
| `Assets/Scripts/Player/WeaponArmIK.cs` | Levanta el brazo derecho con IK, apuntando hacia donde mira la cámara |
| `Assets/Scripts/Player/CameraModeSwitcher.cs` | Ahora también muestra el arma FPS y la retícula solo en primera persona |
| `Assets/Scripts/Editor/Step3WeaponBuilder.cs` | Monta todo automáticamente (atajo para el profesor) |

**Ideas clave:** un shooter puede usar **un modelo por cada vista**; un **hijo** sigue a su padre (la cámara o un hueso); y la **IK** nos deja decidir dónde va una mano, mientras el Animator mueve el resto del cuerpo.
