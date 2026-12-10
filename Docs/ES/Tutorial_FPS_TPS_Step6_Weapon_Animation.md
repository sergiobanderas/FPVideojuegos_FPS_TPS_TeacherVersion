# Step 6 – Animación del arma (retroceso) y armas que atraviesan paredes

**Objetivo:** al terminar este paso, la pistola tiene **retroceso** (*kickback*) con cada disparo (se echa hacia atrás y el cañón sube), en primera y en tercera persona. En tercera persona el personaje también mueve el **brazo**: lo lleva encogido al andar, y lo estira y retrocede al disparar. También arreglamos un problema: el arma **atravesaba las paredes** cuando el jugador se pegaba a una.

**Qué vas a aprender:**

- Cómo crear tus propios **Animation Clips** grabando fotogramas clave (*keyframes*) en la ventana **Animation**.
- Cómo usa un **Animator Controller** los estados, y cómo reproducir un estado desde código con **`Animator.Play`**, sin transiciones.
- Por qué animamos un **objeto padre** vacío en vez del arma.
- Cómo el **Camera Stacking** de URP (una cámara **Overlay**) dibuja el arma de primera persona encima del mundo.
- Cómo detectar una pared con **`Physics.SphereCast`** y mezclar dos poses con **`Lerp`**, **`Slerp`** y **`MoveTowards`**.
- Cómo crear un retroceso del brazo y una pose relajada mezclando números de 0 a 1.

---

## Parte 1 – La animación de retroceso

### 1. Un objeto padre para animar: Kickback

Un clip de animación que mueve un Transform escribe valores **absolutos** en su posición y rotación locales. Si animáramos `PistolFPS` directamente, el clip necesitaría su posición exacta delante de la cámara (`0.2, -0.3, 0.5`), y no podríamos reutilizarlo para `PistolTPS`, que tiene otra posición en la mano.

El truco: añadimos un hijo vacío en posición `0` y rotación `0`, y metemos los modelos dentro. El clip mueve este hijo de `0` a un pequeño retroceso y vuelta a `0`, así que **el mismo clip sirve para las dos pistolas**.

```
PistolFPS / PistolTPS     (keeps its position: in front of the camera, or in the hand)
 └ Kickback               (Animator. Starts at position 0, rotation 0: the clip moves it)
    ├ Model
    └ Muzzle              (the muzzle flash and the tracer move with the kick too)
```

Para cada pistola (`FirstPersonCamera > PistolFPS` y `Right_Hand > PistolTPS`):

1. Clic derecho en la pistola > **Create Empty** y llama al nuevo hijo **`Kickback`**. Comprueba que su Position y su Rotation son `0`.
2. Selecciona `Model` y `Muzzle` y arrástralos sobre `Kickback`.

### 2. El Animator Controller y los clips

1. Crea la carpeta `Assets/Animations/Weapon`.
2. Dentro, **clic derecho > Create > Animation > Animator Controller**. Llámalo **`Weapon`**.
3. **Clic derecho > Create > Animation > Animation Clip** dos veces: **`Idle`** y **`Shoot`**.
4. Selecciona `PistolFPS > Kickback`, **Add Component > Animator**, y arrastra `Weapon` a **Controller**. Haz lo mismo en `PistolTPS > Kickback`.
5. Abre **Window > Animation > Animator** con `Kickback` seleccionado, y arrastra `Idle` y después `Shoot` a la ventana. El primer estado que añades es el **estado por defecto** (naranja).

No creamos transiciones entre ellos. Reproduciremos `Shoot` desde código, que es más sencillo que pelearse con transiciones y parámetros.

> `Idle` es un clip vacío. Cada estado tiene **Write Defaults** activado, así que cuando el Animator está en `Idle` (sin curvas), `Kickback` vuelve a sus valores normales: posición `0`, rotación `0`.

### 3. Grabar el clip Shoot

1. Abre **Window > Animation > Animation** y selecciona `PistolFPS > Kickback` (puedes ver la pistola en la vista Game en primera persona). En el desplegable de clips, elige **`Shoot`**.
2. Pulsa el botón de **grabar** (círculo rojo).
3. En el Inspector, **clic derecho en Position > Add Key** y **clic derecho en Rotation > Add Key**: claves en el tiempo `0` con los valores de reposo (todo `0`).
4. Ve al fotograma `3` (`0:03`, 0,05 s a 60 fps) y cambia Kickback: **Position** `(0, 0.01, -0.06)` (hacia atrás y un poco hacia arriba) y **Rotation** `(-12, 0, 0)` (una rotación negativa en X hace que el cañón **suba**). Mientras se graba, las claves se crean solas.
5. Ve al fotograma `18` (`0:18`, 0,3 s), selecciona las claves del tiempo `0`, cópialas (**Ctrl+C**) y pégalas ahí (**Ctrl+V**): el arma vuelve al reposo.
6. Para la grabación y pulsa el botón de **play** de la ventana Animation para verla.
7. Selecciona el clip `Shoot` en la ventana Project y **desmarca Loop Time** en el Inspector. El retroceso tiene que reproducirse una vez, no una y otra vez.

El retroceso es muy rápido (0,05 s) y la vuelta más lenta (0,25 s): eso es lo que hace que parezca un disparo. Puedes hacer toda la animación más rápida o más lenta seleccionando todas las claves (**Ctrl+A**) y arrastrando la barra lateral.

### 4. Reproducirlo desde Weapon

En `Weapon` añadimos una constante con el nombre del estado y una referencia al Animator de cada pistola:

```csharp
// Name of the state in the Weapon Animator Controller. A const avoids typing the same string in many places.
private const string ShootStateName = "Shoot";
```

```csharp
[Tooltip("Animator (with the Weapon controller) on the Kickback object of the first person weapon")]
[SerializeField] private Animator firstPersonWeaponAnimator;
[Tooltip("Animator (with the Weapon controller) on the Kickback object of the third person weapon")]
[SerializeField] private Animator thirdPersonWeaponAnimator;
```

El método que lo reproduce:

```csharp
private void PlayKickback()
{
    Animator weaponAnimator = IsFirstPersonWeaponVisible() ? firstPersonWeaponAnimator : thirdPersonWeaponAnimator;
    if (weaponAnimator == null)
    {
        return;
    }

    // Play(state, layer, normalizedTime): layer 0 is the Base Layer, and time 0 is the start of the clip.
    // Passing time 0 restarts the animation on every shot, even if the previous kickback has not finished.
    weaponAnimator.Play(ShootStateName, 0, 0f);
}
```

- Si solo escribiéramos `Play(ShootStateName)`, el segundo disparo no haría nada: el Animator ya está en el estado `Shoot` y no volvería a empezar. Con el **tiempo normalizado `0`** (0 = inicio, 1 = final), cada disparo reinicia el clip.
- Cuando el clip termina, el Animator se queda en `Shoot` en su último fotograma, que es la pose de reposo. Por eso no necesitamos una transición de vuelta a `Idle`.

Ahora hay tres métodos que necesitan saber qué pistola se ve, así que ponemos esa pregunta en un método pequeño:

```csharp
/// <summary>
/// The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
/// </summary>
private bool IsFirstPersonWeaponVisible()
{
    return firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy;
}
```

`GetActiveMuzzle` y `PlayMuzzleFlash` también lo usan. En `Shoot`, el retroceso se reproduce junto con el fogonazo, antes de los raycasts:

```csharp
// The muzzle flash and the kickback play on every shot, even when we shoot at the sky and hit nothing.
PlayMuzzleFlash();
PlayKickback();
```

Por último, selecciona `PlayerArmature` y, en **Weapon**, arrastra `PistolFPS > Kickback` a **First Person Weapon Animator** y `PistolTPS > Kickback` a **Third Person Weapon Animator**.

---

## Parte 2 – El arma no debe atravesar las paredes

Acércate a una pared: en primera persona la pistola se mete en la pared, y en tercera persona la pistola de la mano la atraviesa. El collider del jugador mantiene el cuerpo fuera de la pared, pero el arma sobresale como medio metro por delante.

### 5. Primera persona: una cámara solo para el arma

Es la solución clásica de los juegos FPS: el arma la dibuja **otra cámara**, **encima** de la imagen del mundo. Haya lo que haya delante del jugador, el arma siempre se ve entera.

URP lo llama **Camera Stacking**: una cámara **Base** dibuja el mundo, y las cámaras **Overlay** dibujan encima de su imagen.

**Una capa para el arma**

1. **Layers > Edit Layers** y pon el nombre **`FirstPersonWeapon`** a la capa 9.
2. Selecciona `PistolFPS` y pon su Layer en `FirstPersonWeapon`. Unity pregunta si quieres cambiar también los hijos: **Yes, change children** (el modelo, Kickback, Muzzle y el MuzzleFlash).

**La Main Camera no dibuja esa capa**

3. Selecciona la `Main Camera` y, en **Rendering > Culling Mask**, desmarca `FirstPersonWeapon`.

**La cámara del arma**

4. Clic derecho en `Main Camera` > **Camera**, y llama a la nueva cámara **`FirstPersonWeaponCamera`**. Como es hija de la Main Camera en posición `0`, siempre mira desde el mismo sitio. Quítale el **Audio Listener** si tiene uno (en la escena solo puede haber uno).
5. En su componente Camera:
   - **Render Type:** `Overlay`.
   - **Rendering > Culling Mask:** solo `FirstPersonWeapon`.
   - **Rendering > Post Processing:** marcado (mira la nota de abajo). **Shadows:** desmarcado.
   - **Projection > Field of View:** `40`, el mismo que el **Lens** de `FirstPersonCamera`. Si es distinto, el arma se dibuja en otro sitio que el trazador.
   - **Clipping Planes > Near:** `0.01`.
6. Selecciona la `Main Camera`, busca **Stack** y pulsa **+** para añadir `FirstPersonWeaponCamera`.

La cámara overlay borra la profundidad antes de dibujar: para ella las paredes no existen, así que el arma siempre se dibuja entera por encima.

> **Post Processing en la cámara overlay:** en un stack de cámaras, URP aplica el post-procesado (Bloom, tonemapping) al final, con la última cámara. Si lo desmarcas en `FirstPersonWeaponCamera`, el fogonazo se ve como cubos blancos planos, sin brillo.

Como la Main Camera no ve la capa `FirstPersonWeapon`, también la desmarcamos en **Hit Layers** de `Weapon` (junto con `Player`). La pistola no tiene colliders, pero así nos aseguramos de que los disparos nunca chocan con nuestra propia arma.

### 6. Tercera persona: levantar el arma junto a una pared

En tercera persona el arma forma parte del mundo: la cámara tiene que ver al personaje y su arma en su sitio real. Así que usamos otra solución, muy habitual en los juegos en tercera persona: cuando hay una pared delante, el personaje **levanta el arma** y la sujeta pegada al cuerpo.

Lo añadimos a `WeaponArmIK` (Step 3), que ya coloca la mano con IK:

```csharp
[Header("Walls")]
[Tooltip("Layers that block the weapon. Uncheck 'Player', so our own body does not block it")]
[SerializeField] private LayerMask obstacleLayers = ~0;
[Tooltip("Length (m) of the weapon in front of the hand")]
[SerializeField] private float weaponLength = 0.35f;
[Tooltip("Distance (m) from the shoulder to the hand when the weapon is raised next to a wall")]
[SerializeField] private float raisedArmReach = 0.25f;
[Tooltip("Degrees the weapon turns up when it is raised next to a wall")]
[SerializeField] private float raisedPitch = -70f;
[Tooltip("How fast (per second) the weapon goes up and down: 1 / speed = seconds")]
[SerializeField] private float raiseSpeed = 6f;
```

```csharp
// 0 = weapon pointing forward, 1 = weapon raised (a wall is in front).
private float raisedAmount;
```

**¿Hay una pared?** Un **sphere cast** es como un raycast, pero mueve una pequeña esfera a lo largo del rayo: es más "grueso", así que no se le escapa el borde de una pared. Lo lanzamos desde el hombro, en la dirección de apuntado, con la longitud del brazo más la del arma:

```csharp
private void UpdateRaisedAmount(Quaternion aimRotation)
{
    Vector3 direction = aimRotation * Vector3.forward;
    float distance = armReach + weaponLength;
    bool isBlocked = Physics.SphereCast(rightShoulder.position, 0.05f, direction, out _, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

    // MoveTowards changes the value a little every frame, so the weapon goes up and down smoothly.
    float target = isBlocked ? 1f : 0f;
    raisedAmount = Mathf.MoveTowards(raisedAmount, target, raiseSpeed * Time.deltaTime);
}
```

- `out _` es un **descarte** (*discard*): `SphereCast` devuelve un `RaycastHit`, pero solo necesitamos saber si ha chocado con algo.
- `raisedAmount` no salta de 0 a 1: `MoveTowards` lo mueve `raiseSpeed × deltaTime` en cada frame, así que tarda unos 0,17 s.

**Mezclar las dos poses** en `OnAnimatorIK`:

```csharp
Quaternion aimRotation = GetAimRotation();
UpdateRaisedAmount(aimRotation);

// Next to a wall the weapon turns up and the hand gets closer to the shoulder, so the weapon does not go through the wall.
// Slerp (rotations) and Lerp (numbers) blend between the two poses: raisedAmount goes smoothly from 0 to 1.
aimRotation = Quaternion.Slerp(aimRotation, aimRotation * Quaternion.Euler(raisedPitch, 0f, 0f), raisedAmount);
float reach = Mathf.Lerp(armReach, raisedArmReach, raisedAmount);

// The hand goes in front of the shoulder, in the aim direction.
Vector3 handPosition = rightShoulder.position + aimRotation * new Vector3(handSideOffset, 0f, reach);
```

- `Mathf.Lerp(a, b, t)` da `a` cuando `t = 0`, `b` cuando `t = 1`, y los valores intermedios entre medias. `Quaternion.Slerp` hace lo mismo con rotaciones.
- Multiplicar `aimRotation * Quaternion.Euler(-70, 0, 0)` gira el apuntado **70° hacia arriba**, respecto a donde mira el jugador.

Selecciona `PlayerArmature` y, en **Weapon Arm IK > Obstacle Layers**, desmarca `Player` y `FirstPersonWeapon`. Si te olvidas de `Player`, el sphere cast choca con nuestro propio collider y el arma está siempre levantada.

---

## Parte 3 – Tercera persona: brazo relajado y retroceso al disparar

Hasta ahora, en tercera persona el personaje siempre anda con el brazo estirado hacia delante, como un robot. Queda más natural si:

- Cuando el jugador **no dispara**, el brazo va **encogido** (la mano más cerca del cuerpo, un poco más baja, y el arma apuntando un poco hacia abajo).
- Cuando el jugador **dispara**, el brazo se **estira** rápido y cada disparo le da un **retroceso**: la mano se echa hacia atrás y el arma sube.
- Si el jugador **sigue disparando**, el brazo se queda estirado. Si no, pasado un segundo se vuelve a encoger.

La vista en primera persona no cambia: ahí el cuerpo está oculto, y basta con la animación de retroceso de la Parte 1.

### 7. Tres poses mezcladas con números de 0 a 1

`WeaponArmIK` ya coloca la mano con IK. Le damos nuevos ajustes en el Inspector:

```csharp
[Header("Relaxed Pose")]
[Tooltip("Distance (m) from the shoulder to the hand when the player is not shooting (arm bent)")]
[SerializeField] private float relaxedArmReach = 0.3f;
[Tooltip("Height (m) of the hand in the relaxed pose: negative = lower than the shoulder line")]
[SerializeField] private float relaxedHandHeight = -0.12f;
[Tooltip("Degrees the weapon points down in the relaxed pose")]
[SerializeField] private float relaxedPitch = 25f;
[Tooltip("Seconds the arm stays stretched after the last shot")]
[SerializeField] private float aimHoldTime = 1f;
[Tooltip("How fast (per second) the arm stretches and bends: 1 / speed = seconds")]
[SerializeField] private float aimSpeed = 8f;

[Header("Recoil")]
[Tooltip("Distance (m) the hand moves back with each shot")]
[SerializeField] private float recoilDistance = 0.08f;
[Tooltip("Degrees the weapon turns up with each shot (negative = up)")]
[SerializeField] private float recoilPitch = -15f;
[Tooltip("How fast (per second) the arm comes back after the recoil: 1 / speed = seconds")]
[SerializeField] private float recoilRecoverSpeed = 5f;

```

Y tres números de 0 a 1 que indican cuánto usamos de cada pose:

```csharp
// Each value goes from 0 to 1 and tells how much of each pose we use.
private float aimAmount;     // 0 = relaxed, 1 = aiming (arm stretched)
private float recoilAmount;  // 1 just after a shot, then back to 0
private float raisedAmount;  // 0 = weapon pointing forward, 1 = weapon raised (a wall is in front)

private float lastShotTime = Mathf.NegativeInfinity;

```

`Mathf.NegativeInfinity` significa "nunca hemos disparado", así que el brazo empieza relajado.

**Weapon avisa al brazo cuando disparamos.** Añadimos un método público a `WeaponArmIK`:

```csharp
/// <summary>
/// Called by Weapon on every shot: the arm stretches (if it was relaxed) and kicks back.
/// </summary>
public void OnShoot()
{
    lastShotTime = Time.time;
    recoilAmount = 1f;
}

```

En `Weapon` añadimos una referencia a él (arrastra el propio `PlayerArmature` al campo **Arm IK**):

```csharp
[Tooltip("Arm IK of the character: in third person the arm stretches and kicks back when we shoot")]
[SerializeField] private WeaponArmIK armIK;

```

Y lo llamamos en `Shoot`, junto con el fogonazo y el retroceso del arma:

```csharp
PlayMuzzleFlash();
PlayKickback();

// The arm IK only changes what we see in third person (in first person the body is hidden).
if (armIK != null)
{
    armIK.OnShoot();
}

```

**Los números se mueven hacia su objetivo** en cada frame:

```csharp
private void UpdateAimAndRecoil()
{
    bool isAiming = Time.time - lastShotTime < aimHoldTime;
    aimAmount = Mathf.MoveTowards(aimAmount, isAiming ? 1f : 0f, aimSpeed * Time.deltaTime);

    recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, recoilRecoverSpeed * Time.deltaTime);
}

```

- `aimAmount` va hacia 1 mientras el último disparo fue hace menos de `aimHoldTime` (1 s). Cada disparo nuevo actualiza `lastShotTime`, así que si sigues disparando el brazo nunca se encoge.
- `OnShoot` pone `recoilAmount` a 1, y vuelve a 0 en 0,2 s (`1 / recoilRecoverSpeed`): un golpe rápido y una vuelta suave.

**`OnAnimatorIK` mezcla las poses**, paso a paso:

```csharp
private void OnAnimatorIK(int layerIndex)
{
    Quaternion aimRotation = GetAimRotation();
    UpdateAimAndRecoil();
    UpdateRaisedAmount(aimRotation);

    // 1. From relaxed to aiming. Lerp (numbers) blends two values: aimAmount 0 gives the first one, 1 gives the second one.
    float reach = Mathf.Lerp(relaxedArmReach, armReach, aimAmount);
    float height = Mathf.Lerp(relaxedHandHeight, 0f, aimAmount);
    float pitch = Mathf.Lerp(relaxedPitch, 0f, aimAmount);

    // 2. Recoil: the hand goes back and the weapon turns up. recoilAmount goes back to 0, and the arm with it.
    reach -= recoilDistance * recoilAmount;
    pitch += recoilPitch * recoilAmount;
    Quaternion poseRotation = aimRotation * Quaternion.Euler(pitch, 0f, 0f);

    // 3. Next to a wall the weapon turns up and the hand gets closer to the shoulder, so the weapon does not go through the wall.
    // Slerp does the same as Lerp, with rotations.
    poseRotation = Quaternion.Slerp(poseRotation, aimRotation * Quaternion.Euler(raisedPitch, 0f, 0f), raisedAmount);
    reach = Mathf.Lerp(reach, raisedArmReach, raisedAmount);
    height = Mathf.Lerp(height, 0f, raisedAmount);

    // The hand goes in front of the shoulder, in the direction of the pose.
    Vector3 handPosition = rightShoulder.position + poseRotation * new Vector3(handSideOffset, height, reach);
    Quaternion handRotation = poseRotation * Quaternion.Euler(handRotationOffset);

    animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
    animator.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
    animator.SetIKPosition(AvatarIKGoal.RightHand, handPosition);
    animator.SetIKRotation(AvatarIKGoal.RightHand, handRotation);
}

```

1. **Relajado → apuntando:** `Lerp` mezcla los valores relajados (alcance 0,3 m, mano 12 cm más baja, arma 25° hacia abajo) con los de apuntar (alcance 0,5 m, altura 0, inclinación 0).
2. **Retroceso:** restamos un poco de alcance (la mano se echa 8 cm hacia atrás) y sumamos un poco de inclinación (el arma sube 15°), multiplicado por `recoilAmount`. Cuando `recoilAmount` vuelve a 0, el brazo también vuelve.
3. **Paredes:** la pose levantada de la Parte 2 tiene la última palabra, así que junto a una pared el arma siempre está levantada.

> Cada pose son solo unos pocos números (alcance, altura, inclinación), y `Lerp` los mezcla. Es una idea sencilla y potente: puedes añadir más poses (agachado, recargando...) de la misma forma.

Selecciona `PlayerArmature` y prueba otros valores en **Relaxed Pose** y **Recoil** mientras juegas.

---

## 8. Pruébalo

Pulsa **Play**:

- **Primera persona:** dispara. La pistola retrocede con cada disparo, junto con el fogonazo. Haz clic rápido: cada disparo reinicia el retroceso.
- Acércate a una pared: la pistola siempre se ve entera, nunca se mete en la pared.
- Pulsa **M** para pasar a **tercera persona** y anda: el brazo va encogido y la pistola un poco más baja.
- Dispara: el brazo se estira y retrocede con cada disparo, junto con la pistola. Sigue disparando: el brazo se queda estirado. Para: pasado un segundo se vuelve a encoger.
- Acércate a una pared: el personaje levanta la pistola, y la vuelve a bajar cuando te alejas.

**Consejo:** abre la ventana **Animator**, selecciona `PistolFPS > Kickback` mientras juegas y dispara: verás cómo el estado `Shoot` se reinicia con cada disparo.

---

## Atajo para el profesor: montarlo automáticamente

Todos los pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step6WeaponAnimationBuilder.cs`](../../Assets/Scripts/Editor/Step6WeaponAnimationBuilder.cs):

**Tools > FPS TPS > Step 6 - Add Weapon Animation**

Crea el controller `Weapon` con los clips `Idle` y `Shoot`, añade `Kickback` (con su Animator) a las dos pistolas, pone el nombre `FirstPersonWeapon` a la capa 9, prepara la cámara overlay `FirstPersonWeaponCamera` y el stack de la Main Camera, configura las capas de `Weapon` y `WeaponArmIK`, y conecta `WeaponArmIK` con `Weapon` (retroceso del brazo). Se puede volver a ejecutar sin problemas.

> Ejecútalo después de las herramientas de los Steps 3, 4 y 5: esas buscan `Muzzle` directamente debajo de cada pistola, y después del Step 6 está dentro de `Kickback`.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Animations/Weapon/Weapon.controller` | Animator Controller con los estados `Idle` (por defecto) y `Shoot`, sin transiciones |
| `Assets/Animations/Weapon/Idle.anim`, `Shoot.anim` | Clip de reposo vacío, y el clip de retroceso (0,05 s hacia atrás y arriba, 0,25 s de vuelta) |
| `PistolFPS > Kickback`, `PistolTPS > Kickback` | Padre animado del modelo y del muzzle (Animator con el controller `Weapon`) |
| `Assets/Scripts/Weapons/Weapon.cs` | `PlayKickback()` reproduce `Shoot` desde el principio con `Animator.Play(state, 0, 0f)` |
| Capa 9 `FirstPersonWeapon` | Capa del arma de primera persona: la Main Camera no la dibuja |
| `Main Camera > FirstPersonWeaponCamera` | Cámara Overlay de URP en el stack de la Main Camera: dibuja el arma encima del mundo |
| `Assets/Scripts/Player/WeaponArmIK.cs` | Tercera persona: brazo relajado cuando no dispara, brazo estirado y retroceso al disparar (`OnShoot`), y arma levantada cuando un sphere cast encuentra una pared delante |
| `Assets/Scripts/Editor/Step6WeaponAnimationBuilder.cs` | Lo monta todo automáticamente (atajo para el profesor) |

**Ideas clave:** un **Animation Clip** graba fotogramas clave; animar un **padre** vacío en posición 0 permite que un mismo clip sirva para muchos objetos; **`Animator.Play(state, 0, 0f)`** reinicia un estado desde código sin transiciones; una **cámara Overlay** dibuja el arma de primera persona encima de todo; y en tercera persona, un **sphere cast** junto con **`Lerp`/`Slerp`** levanta el arma suavemente junto a las paredes, y la misma mezcla da al brazo su pose relajada y su retroceso.
