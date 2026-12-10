# Step 4 – Raycast, botón de disparo y vida del enemigo

> Traducción al español. El original en inglés está en [`Docs/`](../Tutorial_FPS_TPS_Step4_Raycast_Shoot_Enemy_Health.md). Los nombres de menús, componentes y propiedades se dejan en inglés, tal como aparecen en el Editor de Unity.

**Objetivo:** al final de este paso el jugador puede **disparar** con el botón izquierdo del ratón. Cada disparo es un rayo invisible que sale del centro de la pantalla. Los robots tienen **vida**: con **3 impactos** se destruyen. Funciona igual en primera y en tercera persona.

**Qué vas a aprender:**

- Qué es un **raycast** y cómo usar `Physics.Raycast` para saber qué hay delante de la cámara.
- Qué significa la palabra clave **`out`** en C#.
- Qué es una **LayerMask** y cómo hacer que un raycast ignore algunos objetos (nuestro propio jugador).
- Cómo leer un botón del ratón con el **Input System** sin modificar los Starter Assets.
- Cómo dar vida a un enemigo con un componente **EnemyHealth** y un método público `TakeDamage`.
- Cómo buscar un componente en el objeto que hemos alcanzado con **`TryGetComponent`**, y por qué el operador `?.` no es seguro con objetos de Unity.
- Cómo dibujar un **trazador** brillante para cada disparo con un **LineRenderer** y una corrutina.
- Cómo apuntan los juegos de disparos en tercera persona como Fortnite: el cuerpo mira hacia la cámara y el disparo tiene **dos fases** (cámara y luego arma).

---

## 1. ¿Qué es un raycast?

Un **raycast** lanza un **rayo invisible** desde un punto en una dirección y nos dice si el rayo choca con algún **collider** por el camino. Si choca, nos da información del impacto: qué collider, el punto exacto, la distancia...

Para un shooter es perfecto:

- **Origen:** la posición de la cámara.
- **Dirección:** el "hacia delante" de la cámara, que apunta al **centro de la pantalla** (donde está la retícula).
- **Resultado:** el primer collider que hay delante: una pared, el suelo o un robot.

Los raycasts son baratos: un juego puede lanzar muchos en cada frame.

### La palabra clave `out`

Un método de C# normalmente devuelve **un** valor. `Physics.Raycast` necesita darnos dos cosas: **si** ha chocado con algo (un `bool`) y **con qué** ha chocado (un `RaycastHit`). Devuelve el `bool`, y escribe el `RaycastHit` en una variable que le pasamos con la palabra clave **`out`**:

```csharp
RaycastHit hit;   // 1. We declare the variable

if (Physics.Raycast(origin, direction, out hit, maxDistance))   // 2. The method fills it
{
    Debug.Log(hit.collider.name);   // 3. We use it
}
```

`out` significa: "este parámetro es de **salida**: el método va a escribir un valor en él". Muchos métodos de Unity usan `out` (ya usamos uno en el Step 2: `NavMesh.SamplePosition(..., out NavMeshHit hit, ...)`).

También puedes declarar la variable dentro de la llamada: `out RaycastHit hit`.

---

## 2. ¿Dónde va el script de disparo?

El script que dispara se llama **`Weapon`**. En nuestro proyecto va en **`PlayerArmature`**, no en un modelo de pistola. ¿Por qué?

- Tenemos **dos modelos de pistola** (Step 3), y son solo **visuales**: `PistolFPS` incluso se **desactiva** en tercera persona. Un script en un objeto desactivado no ejecuta su `Update`.
- El rayo sale de la **cámara principal**, que es la misma en las dos vistas. Así, la lógica de disparo no depende de qué modelo se ve: **un solo script funciona en FPS y en TPS**.

---

## 3. La capa Player

En tercera persona la cámara está **detrás** del personaje. El rayo que va de la cámara a la retícula pasa **muy cerca del cuerpo del personaje**, y podría chocar con nuestro propio collider (el `CharacterController` del jugador). Tenemos que decirle al raycast que **ignore al jugador**.

Cada GameObject tiene una **capa** (*layer*). Una **LayerMask** es una lista de capas (cada capa es un bit de un `int`). `Physics.Raycast` puede recibir una LayerMask, y entonces solo choca con colliders que estén en esas capas.

`PlayerArmature` (de los Starter Assets) ya está en la **capa 8**, pero esa capa no tiene nombre. Vamos a ponérselo:

1. Selecciona `PlayerArmature`. Arriba del Inspector, abre el desplegable **Layer** y elige **Add Layer...**.
2. En **User Layer 8**, escribe **`Player`**.
3. Vuelve a seleccionar `PlayerArmature`: su **Layer** ahora muestra `Player`. No cambiamos nada en el objeto: ya estaba en la capa 8, solo que ahora la capa tiene nombre.

---

## 4. El botón de disparo

Los Starter Assets leen la entrada en `StarterAssetsInputs.cs` con el action map `StarterAssets.inputactions`. Podríamos añadir ahí una acción **Shoot**, pero **no modificamos los Starter Assets** (si actualizamos el paquete, perderíamos los cambios).

En su lugar, hacemos lo mismo que en el Step 1 con la tecla **M**: declaramos una **`InputAction` en nuestro propio script**:

```csharp
[SerializeField] private InputAction shootAction =
    new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");
```

- `"<Mouse>/leftButton"` es el binding por defecto: el **botón izquierdo del ratón**.
- Como el campo está serializado, la acción aparece en el Inspector. Pulsa el **+** de la acción para añadir más bindings, por ejemplo **`<Gamepad>/rightTrigger`** (Path > Gamepad > Right Trigger).
- Las acciones creadas por código están desactivadas por defecto: las activamos en `OnEnable` y las desactivamos en `OnDisable`.

Para disparar **una vez por clic**, usamos `WasPressedThisFrame()`: es `true` solo en el frame en el que se pulsa el botón. Si mantienes el botón pulsado, no vuelve a disparar.

---

## 5. El script Weapon

Crea la carpeta `Assets/Scripts/Weapons` y dentro un nuevo **MonoBehaviour Script** llamado **`Weapon`**. Añádelo a **`PlayerArmature`**.

```csharp
public class Weapon : MonoBehaviour
{
    [Header("Shot")]
    [SerializeField] private int damageAmount = 1;
    [SerializeField] private float range = 100f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Input")]
    [SerializeField] private InputAction shootAction = new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");

    private void OnEnable()  { shootAction.Enable(); }
    private void OnDisable() { shootAction.Disable(); }

    private void Update()
    {
        // WasPressedThisFrame is true only in the frame the button goes down: one click, one shot.
        if (!shootAction.WasPressedThisFrame())
        {
            return;
        }

        Shoot();
    }

    private void Shoot()
    {
        Transform cameraTransform = Camera.main.transform;
        RaycastHit hit;

        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        Debug.Log("Hit: " + hit.collider.name);
        Debug.DrawLine(cameraTransform.position, hit.point, Color.red, 1f);

        if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
        {
            enemyHealth.TakeDamage(damageAmount);
        }
    }
}
```

Veamos las partes importantes:

1. **`Camera.main`** es la cámara con el tag **MainCamera** (nuestra `MainCamera`, controlada por el CinemachineBrain). Unity la guarda en caché, así que llamarla cada vez es barato.
2. **`Physics.Raycast(origin, direction, out hit, range, hitLayers, QueryTriggerInteraction.Ignore)`**:
   - `range`: la distancia máxima del rayo (100 m). Podrías usar `Mathf.Infinity` para "sin límite".
   - `hitLayers`: las capas con las que puede chocar el rayo.
   - `QueryTriggerInteraction.Ignore`: el rayo atraviesa los colliders que son **trigger** (zonas invisibles); solo choca con objetos sólidos.
3. **Ponemos el raycast dentro del `if`.** Cuando disparamos al **cielo** no hay ningún collider: `Physics.Raycast` devuelve `false` y salimos. Si leyéramos `hit.collider.name` sin comprobarlo, tendríamos un **NullReferenceException**: `hit.collider` es `null` cuando no se ha alcanzado nada.
4. **`Debug.DrawLine`** dibuja el disparo en rojo en la vista **Scene** durante 1 segundo. Es solo una ayuda mientras desarrollamos: no se ve en el juego.
5. **Salida temprana:** `if (!...) return;` sale del método al principio. Así el código principal no queda dentro de varios `if` anidados y se lee mejor.

### Configurar las Hit Layers

Selecciona `PlayerArmature` y, en el componente **Weapon**, abre **Hit Layers**: selecciona **Everything** y después **desmarca `Player`**. Ahora los disparos chocan con todo menos con nuestro propio cuerpo.

### Pruébalo

Abre la **Console** (Window > General > Console) y pulsa **Play**. Haz clic en el suelo, en las paredes, en las cajas, en el robot: la Console muestra el nombre de cada collider que alcanzas. Haz clic en el cielo: no pasa nada, y no hay ningún error.

> El robot ya tiene un **Capsule Collider** en su raíz (lo añadimos en el Step 2): el rayo choca con él. El **NavMeshAgent** no es un collider para los raycasts.

---

## 6. La vida del enemigo

Crea `Assets/Scripts/Enemies/EnemyHealth.cs`:

```csharp
public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int startingHealth = 3;

    private int currentHealth;

    private void Awake()
    {
        currentHealth = startingHealth;
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}
```

- **`startingHealth`** es la vida que elegimos en el Inspector (3). **`currentHealth`** es la vida durante la partida: empieza con el valor de `startingHealth` en `Awake`.
- **`TakeDamage`** es **público**, para que otros scripts (el `Weapon`) puedan llamarlo. Pero `currentHealth` es **privado**: nadie puede cambiar la vida sin pasar por `TakeDamage`. Esto se llama **encapsulación**.
- Usamos `<= 0` y no `== 0`: si un arma hace 2 de daño a un enemigo con 1 de vida, la vida pasa a -1, y el enemigo también tiene que morir.
- **`Destroy(gameObject)`** quita el robot de la escena.

Abre el prefab **`Assets/Prefabs/Enemies/HoveringRobot`** (doble clic) y añade **Enemy Health** a su **raíz** (el objeto que tiene el Capsule Collider). Todos los robots de la escena lo reciben.

### Del impacto al daño: TryGetComponent

En `Weapon.Shoot`, después del raycast:

```csharp
if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
{
    enemyHealth.TakeDamage(damageAmount);
}
```

**`TryGetComponent`** busca un componente en el objeto alcanzado. Devuelve `true` si lo encuentra y nos lo da con **`out`** (¡otra vez!). Si hemos dado a una pared, no hay `EnemyHealth`: devuelve `false` y no hacemos nada.

> **¿Por qué no `enemyHealth?.TakeDamage(...)`?** En C# normal, el **operador condicional nulo** `?.` llama al método solo si el objeto no es `null`. Pero los objetos de Unity pueden ser "**falsos null**": un objeto destruido, o (en el Editor) el resultado de un `GetComponent` que no ha encontrado nada, son `== null` para Unity, pero **no** para el operador `?.`. Así que `?.` puede llamar a un método de un objeto que no existe, y saltaría una excepción. Con objetos de Unity, usa `TryGetComponent`, o `if (x != null)`.

`damageAmount` es un campo serializado (1): más adelante, cada arma podrá hacer un daño distinto (un francotirador podría hacer 3).

---

## 7. Más robots a los que disparar

Para probarlo mejor, añade más robots a partir del prefab: arrastra `HoveringRobot` desde `Assets/Prefabs/Enemies` al objeto `Enemies` de la escena. Por ejemplo:

- Uno en el suelo, en `(-8, 0, 15)`.
- Uno encima de la **JumpPlatform** del Step 2, en `(6.5, 1.07, 0.5)`.

> Los robots se paran a **2 m** del jugador cuando lo persiguen (**Chase Stopping Distance** de `EnemyAI`, Step 2), así que no nos empujan.

---

## 8. Un trazador visual: ver dónde disparas

El rayo es invisible, y `Debug.DrawLine` solo se ve en la vista Scene. Vamos a añadir un **trazador** (*tracer*): una línea corta y brillante que va de la **boca del cañón** (*muzzle*) del arma al punto de impacto, y que desaparece en una fracción de segundo.

```
Rayo (invisible):   cámara ──────────────────► punto de impacto   (decide A QUÉ damos)
Trazador (visual):  cañón  ──────────────────► punto de impacto   (solo muestra el disparo)
```

El rayo sigue saliendo de la cámara (la retícula decide adónde va el disparo), pero el trazador sale del arma, así parece que la bala sale del cañón.

### Los puntos Muzzle

Cada pistola necesita un punto en la punta del cañón:

1. Selecciona `FirstPersonCamera > PistolFPS` y crea un hijo vacío: **`Muzzle`**, **Position** `(0, 0.11, 0.25)`. En el espacio del arma, +Z es la dirección del cañón (Step 3), así que este punto queda delante del cañón.
2. Haz lo mismo en `Right_Hand > PistolTPS`: otro **`Muzzle`** con la misma Position.

### El material del trazador

El trazador tiene que brillar, sin luces ni sombras:

1. En `Assets/Materials`, **clic derecho > Create > Material**. Llámalo **`ShotTracer`**.
2. **Shader:** `Universal Render Pipeline/Unlit` (no le afectan las luces).
3. Color de **Base Map**: naranja, y en el selector de color HDR pon la **Intensity** a unos **2** (un valor más luminoso que 1). El **Bloom** del Step 2 (umbral 1) lo hace brillar.

### El script ShotTracer

1. Crea un objeto vacío en la raíz de la escena: **`ShotTracer`**.
2. **Add Component > Line Renderer**. Un **LineRenderer** dibuja una línea que pasa por una lista de puntos.
   - **Materials:** `ShotTracer`.
   - **Cast Shadows:** Off, **Receive Shadows:** desactivado.
   - Desactiva el componente (desmárcalo): el script lo activa solo cuando disparamos.
3. Crea `Assets/Scripts/Weapons/ShotTracer.cs` y añádelo al mismo objeto:

```csharp
[RequireComponent(typeof(LineRenderer))]
public class ShotTracer : MonoBehaviour
{
    [SerializeField] private float duration = 0.08f;
    [SerializeField] private float startWidth = 0.02f;

    private LineRenderer line;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;   // the two points are world positions
        line.positionCount = 2;
        line.enabled = false;
    }

    public void Show(Vector3 start, Vector3 end)
    {
        // A new shot replaces the previous tracer.
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(Fade(start, end));
    }

    private IEnumerator Fade(Vector3 start, Vector3 end)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.enabled = true;

        float time = 0f;
        while (time < duration)
        {
            // From startWidth to 0: the line gets thinner every frame.
            line.widthMultiplier = Mathf.Lerp(startWidth, 0f, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        line.enabled = false;
        fadeCoroutine = null;
    }
}
```

- `Show` coloca los dos puntos de la línea y arranca una **corrutina** (las vimos en el Step 2) que hace la línea más fina en cada frame con `Mathf.Lerp`, y la oculta pasados `duration` segundos (0.08 s: un destello).
- Si volvemos a disparar antes de que desaparezca el trazador, `StopCoroutine` para la corrutina anterior y el nuevo disparo arranca la suya.

### Weapon: mostrar el trazador

En `Weapon` añadimos tres referencias y un método pequeño:

```csharp
[Header("Visual")]
[SerializeField] private ShotTracer shotTracer;
[SerializeField] private Transform firstPersonMuzzle;
[SerializeField] private Transform thirdPersonMuzzle;
```

```csharp
private void ShowTracer(Vector3 endPoint)
{
    if (shotTracer == null)
    {
        return;
    }

    // The first person weapon is only active in first person (CameraModeSwitcher), so it tells us which model is visible.
    Transform muzzle = firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy
        ? firstPersonMuzzle
        : thirdPersonMuzzle;

    if (muzzle != null)
    {
        shotTracer.Show(muzzle.position, endPoint);
    }
}
```

Y en `Shoot` lo llamamos en los dos casos, así también vemos los disparos que no alcanzan nada:

```csharp
if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, range, hitLayers, QueryTriggerInteraction.Ignore))
{
    // Nothing hit (the sky): the tracer goes to the max range of the weapon.
    ShowTracer(cameraTransform.position + cameraTransform.forward * range);
    return;
}

ShowTracer(hit.point);
```

Ahora que vemos los disparos en el juego, quitamos la línea de `Debug.DrawLine`.

Por último, selecciona `PlayerArmature` y, en **Weapon**, arrastra: `ShotTracer` a **Shot Tracer**, `PistolFPS > Muzzle` a **First Person Muzzle** y `PistolTPS > Muzzle` a **Third Person Muzzle**.

---

## 9. Apuntar en tercera persona como en Fortnite

Si ahora juegas en tercera persona, encontrarás un problema. `ThirdPersonController` gira al personaje hacia donde se **mueve**, y la cámara puede orbitar libremente a su alrededor. Quédate quieto, gira la cámara hacia un lado y dispara: el rayo va a la retícula, pero el personaje mira hacia otro sitio. La bala sale de la pistola de lado, o incluso hacia atrás.

Los juegos de disparos en tercera persona como **Fortnite** lo resuelven con tres ideas:

1. **El personaje siempre mira hacia donde mira la cámara.** Si te mueves de lado o hacia atrás, el personaje no se gira: sigue mirando al frente.
2. **También hay retícula en tercera persona**, en el centro de la pantalla.
3. **El disparo tiene dos fases:**

```
Fase 1 – Apuntar:  cámara ──────────────────────► punto bajo la retícula   (¿A QUÉ apuntamos?)
Fase 2 – Bala:             arma ────────────────► ese punto                 (el disparo real)
```

Si hay algo entre el arma y el objetivo (una esquina, una caja), la bala choca con eso, aunque la cámara vea el objetivo por encima. Sin la fase 2 podríamos disparar a través de paredes que tapan el arma pero no la cámara.

> **Un inconveniente:** el robot de Starter Assets solo tiene animaciones de andar y correr hacia delante (no tiene animaciones *strafe*). Cuando te mueves de lado o hacia atrás, parece que se desliza. Para nuestro juego está bien. Más adelante se podrían añadir animaciones strafe (por ejemplo, de Mixamo).

### El cuerpo mira hacia la cámara

`CameraModeSwitcher` ya gira el cuerpo hacia la cámara en primera persona (Step 1). Añadimos una opción para hacerlo también en tercera persona:

```csharp
[Header("Third Person")]
[Tooltip("Third person: the body always faces the camera direction (like Fortnite), so the weapon points at the crosshair")]
[SerializeField] private bool faceCameraInThirdPerson = true;
```


```csharp
// In third person this is a design choice: with the body always facing the camera, the shots go
// where the weapon points. Side and back movement look like sliding (no strafe animations).
if (currentMode == CameraMode.FirstPerson || faceCameraInThirdPerson)
{
    FaceCameraDirection();
}
```


Recuerda que `CameraModeSwitcher` tiene `[DefaultExecutionOrder(100)]`: se ejecuta después de `ThirdPersonController`, así que nuestra rotación es la que se queda. El movimiento no cambia: `ThirdPersonController` sigue moviendo al personaje en la dirección de las teclas, relativa a la cámara. El IK del brazo del Step 3 apunta el brazo hacia delante desde el cuerpo, así que ahora la pistola también apunta a la retícula.

### La retícula en las dos vistas

En el Step 3 la retícula estaba en la lista **First Person Only Objects** de `CameraModeSwitcher`, así que se ocultaba en tercera persona. Selecciona `PlayerArmature`, quita `Crosshair` de esa lista y comprueba que el objeto `Crosshair` está **activo** (la casilla de arriba del Inspector).

### Weapon: disparar en dos fases

Cambiamos `Shoot` y lo dividimos en métodos pequeños:

```csharp
private void Shoot()
{
    Transform muzzle = GetActiveMuzzle();

    // Without a muzzle (not set in the Inspector) we shoot from the camera, as before.
    Vector3 origin = muzzle != null ? muzzle.position : Camera.main.transform.position;
    Vector3 targetPoint = GetAimPoint(origin);
    Vector3 toTarget = targetPoint - origin;

    // The bullet ray goes a little further than the target point, so it reaches the surface we aimed at.
    float distance = toTarget.magnitude + 0.1f;
    Vector3 direction = toTarget.normalized;

    RaycastHit hit;
    if (!Physics.Raycast(origin, direction, out hit, distance, hitLayers, QueryTriggerInteraction.Ignore))
    {
        ShowTracer(origin, targetPoint);
        return;
    }

    ShowTracer(origin, hit.point);
    Debug.Log("Hit: " + hit.collider.name);

    // If what we hit has an EnemyHealth component, it takes damage.
    if (hit.collider.TryGetComponent(out EnemyHealth enemyHealth))
    {
        enemyHealth.TakeDamage(damageAmount);
    }
}
```


- `targetPoint - origin` es el **vector** que va del arma al objetivo. Su `magnitude` es la distancia, y `normalized` es la dirección (de longitud 1), que es lo que necesita `Physics.Raycast`.

**Fase 1**, el punto bajo la retícula:

```csharp
private Vector3 GetAimPoint(Vector3 weaponPosition)
{
    Transform cameraTransform = Camera.main.transform;

    // In third person the camera is behind the player. We start the aim ray at the depth of the weapon,
    // so an enemy between the camera and the weapon is not chosen as the target (the bullet would go backwards).
    // Vector3.Dot gives how far the weapon is from the camera along the camera's forward direction.
    float weaponDepth = Mathf.Max(0f, Vector3.Dot(weaponPosition - cameraTransform.position, cameraTransform.forward));
    Vector3 aimStart = cameraTransform.position + cameraTransform.forward * weaponDepth;

    if (Physics.Raycast(aimStart, cameraTransform.forward, out RaycastHit aimHit, range, hitLayers, QueryTriggerInteraction.Ignore))
    {
        return aimHit.point;
    }

    // Aiming at the sky: a point far away, at the max range of the weapon.
    return aimStart + cameraTransform.forward * range;
}
```


¿Por qué no empezamos el rayo de apuntado en la cámara? En tercera persona la cámara está unos 4 m detrás del jugador. Un robot que se acerca por el lado del jugador puede quedar **entre la cámara y el arma**: el rayo de la cámara lo elegiría, y la bala saldría de la pistola hacia atrás. Por eso el rayo de apuntado empieza a la misma profundidad que el arma: solo buscamos objetivos delante de ella.

```
cámara              profundidad del arma
  ● - - - - - - - - - - |─────────────────► rayo de apuntado (solo cuenta esta parte)
       un robot aquí    |
       se ignora       arma
```

`Vector3.Dot(a, b)`, con `b` de longitud 1, da la longitud de `a` medida a lo largo de `b`. Aquí: cuánto está el arma por delante de la cámara.

`out RaycastHit aimHit` declara la variable en la misma línea donde se usa: es lo mismo que declarar `RaycastHit aimHit;` antes.

Los otros dos métodos son pequeños:

```csharp
private Transform GetActiveMuzzle()
{
    if (firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy)
    {
        return firstPersonMuzzle;
    }

    return thirdPersonMuzzle;
}

private void ShowTracer(Vector3 start, Vector3 end)
{
    if (shotTracer != null)
    {
        shotTracer.Show(start, end);
    }
}
```


Ahora el trazador sigue a la **bala real**: va de la boca del cañón al punto al que llegó la bala.

En primera persona, en la práctica, no cambia nada: la cámara y el arma están casi en el mismo sitio, así que los dos rayos van en la misma dirección.

---

## 10. El enemigo mantiene la distancia

Cuando un robot te persigue y se para a tu lado, tu mano y la pistola se meten dentro de él. En el Step 2 le dimos una distancia de parada de 2 m (`chaseStoppingDistance`), así que ¿por qué se acerca tanto?

El `NavMeshAgent` solo **empieza a frenar** cuando llega a su distancia de parada. Cuando persigue a 4,5 m/s con una aceleración de 12, necesita casi 1 m para frenar (velocidad² / (2 × aceleración) = 4,5² / 24 ≈ 0,84 m). Por eso se para a unos 1,15 m del jugador, y no a 2 m.

Lo arreglamos en `EnemyAI` de dos formas:

1. **Paramos el agente nosotros** cuando está lo bastante cerca.
2. Hacemos la distancia un poco mayor: **Chase Stopping Distance = 2.5** (en el script y en el prefab `HoveringRobot`).

```csharp
private void UpdateChase()
{
    float distanceToPlayer = Vector3.Distance(transform.position, player.position);

    // We stop the agent ourselves. The NavMeshAgent only starts to brake when it reaches its stopping distance,
    // and at chase speed it needs almost 1 m to brake: it would end up stuck to the player.
    if (distanceToPlayer <= chaseStoppingDistance)
    {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        // A stopped agent does not rotate by itself: face the player.
        FacePlayer();
        return;
    }

    // The player moves, so we update the destination every frame.
    agent.isStopped = false;
    agent.SetDestination(player.position);
}
```

- `agent.isStopped = true` para el agente en su camino, y `agent.velocity = Vector3.zero` le quita la velocidad que llevaba, así no se desliza.
- Cuando el jugador se aleja, `isStopped = false` le deja volver a perseguir.
- En `EnterState`, el estado Patrol pone `agent.isStopped = false`, para que el robot no se quede congelado cuando vuelve a patrullar.

---

## 11. Pruébalo

Pulsa **Play**:

- **Primera persona:** apunta a un robot con la retícula y haz 3 clics: con cada disparo, una línea brillante va de la pistola a la retícula, y el robot desaparece. La Console muestra `Hit: HoveringRobot` con cada disparo.
- Pulsa **M** y juega en **tercera persona**: gira la cámara hacia un lado, o hacia atrás, y el personaje se gira con ella. La retícula está en el centro de la pantalla y la línea sale hacia ella desde la pistola que el personaje tiene en la mano. Los disparos nunca chocan con tu propio cuerpo.
- Esconde un robot detrás de una caja, de forma que la cámara lo vea pero la pistola no: la bala choca con la caja.
- Dispara al cielo: la línea se va muy lejos, no se alcanza nada y no hay errores.
- Mantén el botón pulsado: solo sale un disparo. Cada clic es un disparo.
- Deja que un robot te persiga y quédate quieto: se para a unos 2,5 m, y tu pistola no se mete dentro de él.

**Consejo:** para ver el trazador despacio, selecciona `ShotTracer` mientras juegas y pon **Duration** a `1`.

---

## Atajo para el profesor: montarlo automáticamente

Todos los pasos de la escena se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step4ShootingBuilder.cs`](../../Assets/Scripts/Editor/Step4ShootingBuilder.cs):

**Tools > FPS TPS > Step 4 - Add Shooting and Enemy Health**

Pone el nombre `Player` a la capa 8, añade `Weapon` a `PlayerArmature` (con la capa `Player` desmarcada en Hit Layers), crea el trazador (puntos `Muzzle`, material y objeto `ShotTracer`), muestra la retícula en las dos vistas, añade `EnemyHealth` al prefab `HoveringRobot` y coloca dos robots más. Se puede volver a ejecutar sin problemas.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| Capa 8 `Player` | Capa de `PlayerArmature`, ignorada por los disparos |
| `Assets/Scripts/Weapons/Weapon.cs` | Lee el botón de disparo y dispara en dos fases: el punto bajo la retícula (desde la cámara) y luego un rayo desde la boca del cañón hasta ese punto; hace daño al enemigo que alcanza |
| `Assets/Scripts/Enemies/EnemyHealth.cs` | Vida de un enemigo: `TakeDamage`, y `Destroy` cuando llega a 0 |
| `PlayerArmature` → `Weapon` | La lógica de disparo está en el jugador, así funciona en las dos vistas |
| Prefab `HoveringRobot` → `EnemyHealth` | Cada robot tiene 3 de vida |
| `Assets/Scripts/Weapons/ShotTracer.cs` + objeto `ShotTracer` | Línea brillante (LineRenderer) de la boca del cañón al punto de impacto |
| `Assets/Materials/ShotTracer.mat` | Material Unlit HDR del trazador (brilla con el Bloom) |
| `PistolFPS > Muzzle`, `PistolTPS > Muzzle` | Punta del cañón de cada modelo de pistola: de ahí sale el trazador |
| `CameraModeSwitcher` → Face Camera In Third Person | En tercera persona el cuerpo siempre mira hacia la cámara (como en Fortnite) |
| `Crosshair` | Ahora se ve en las dos vistas (fuera de First Person Only Objects) |
| `Assets/Scripts/Enemies/EnemyAI.cs` | El robot se para él solo a 2,5 m (Chase Stopping Distance) en vez de deslizarse hasta el jugador |
| `Assets/Scripts/Editor/Step4ShootingBuilder.cs` | Monta todo automáticamente (atajo para el profesor) |

**Ideas clave:** un **raycast** responde a la pregunta "¿qué hay delante de mí?"; **`out`** permite que un método devuelva más de un valor; una **LayerMask** elige con qué puede chocar el rayo; y un método público como **`TakeDamage`** es la puerta que usan otros scripts para cambiar la vida privada de un enemigo. En tercera persona, el **disparo en dos fases** (la cámara decide el objetivo y el arma dispara la bala) hace que cada disparo tenga sentido.
