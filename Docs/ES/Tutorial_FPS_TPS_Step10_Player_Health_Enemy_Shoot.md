# Step 10 – Vida del jugador y disparo del enemigo

**Objetivo:** al terminar este paso los robots contraatacan:

- Cuando un robot persigue al jugador, **se para a 7 m** y le lanza una **bola brillante**.
- La bola vuela **despacio** en línea recta hacia el punto donde estaba el jugador: si el jugador se mueve, **puede esquivarla**.
- El jugador también puede **disparar a la bola**: un disparo y desaparece.
- El robot puede lanzar una bola nueva **1 segundo** después de la anterior.
- El jugador empieza con **3 vidas**, que se ven como tres iconos abajo a la izquierda. Cada bola que toca al jugador le quita **1 vida**: un icono desaparece, la pantalla parpadea en **rojo** y la **cámara tiembla** un poco.
- Sin vidas, aparece un panel de **Game Over** con un botón **Play Again** que vuelve a empezar el nivel.

**Qué vas a aprender:**

- Cómo lanzar un proyectil: **`Instantiate`** de un prefab con un **Rigidbody** al que damos una **velocidad**.
- Los **colliders trigger** y **`OnTriggerEnter`**, y cómo encontrar un script en el objeto que hemos tocado (`GetComponentInParent`).
- Cómo comprobar si el enemigo ve al jugador con **`Physics.Linecast`**.
- Cómo usar una **capa** (layer) nueva y la **Layer Collision Matrix** para hacer un collider que solo ven los raycasts.
- Cómo hacer temblar la cámara con **Cinemachine Impulse** (`CinemachineImpulseSource` + `CinemachineImpulseListener`).
- Otra vez un **evento de C#** (como la hotbar del Step 7) para actualizar la interfaz.
- Un **botón de UI** con su evento **On Click**, **`Time.timeScale`** para pausar el juego, y **`SceneManager.LoadScene`** para volver a empezarlo.

El paso tiene cinco partes:

1. La bola brillante (material y prefab).
2. El enemigo lanza bolas (`EnemyAttack`).
3. Las vidas del jugador y el temblor de la cámara (`PlayerHealth`).
4. Las vidas en pantalla y el parpadeo rojo (`PlayerLivesDisplay`).
5. El panel de Game Over (`GameOverScreen`).

---

## Parte 1 – La bola brillante

### 1. El material

1. En `Assets/Materials`, **Create > Material** y llámalo **`EnemyBall`**. El shader es **Universal Render Pipeline/Lit**.
2. **Base Map:** un color naranja.
3. Marca **Emission**. Haz clic en el color de **Emission**: elige naranja (R 255, G 64, B 0) y pon **Intensity** a **1.5**.

El Global Volume de la escena tiene **Bloom** (Step 2): un color con intensidad mayor que 1 (HDR) brilla. Con más intensidad la bola se ve casi blanca: 1.5 mantiene el naranja.

### 2. El script EnemyProjectile

Crea `Assets/Scripts/Enemies/EnemyProjectile.cs`:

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

        // The player, a wall, the floor...: the ball disappears.
        Destroy(gameObject);
    }
}
```

**¿Por qué un trigger?** Un collider normal **empuja** las cosas (y es empujado): la bola rebotaría en el jugador. Un collider **trigger** atraviesa todo y solo nos **avisa** de lo que toca, en `OnTriggerEnter`. Para recibir eventos de trigger, uno de los dos objetos debe tener un **Rigidbody**: la bola tiene uno.

**`linearVelocity`.** No movemos la bola en `Update`: damos una velocidad al Rigidbody una vez, y el motor de física la mueve. Con **Use Gravity** desactivado, la bola vuela en línea recta a velocidad constante.

**`GetComponentInParent<PlayerHealth>()`.** Busca el script en el objeto que hemos tocado y en sus padres. El collider del jugador es el `CharacterController` de `PlayerArmature`, en el mismo objeto que `PlayerHealth`.

**`Destroy(gameObject, lifeTime)`.** El segundo parámetro es un retraso: si la bola no toca nada (se va al cielo), se destruye a los 5 segundos, así la escena no se llena de bolas.

### 3. El prefab

1. En la Hierarchy, **Create Empty** y llámalo **`EnemyBall`**. Añádele:
   - **Rigidbody:** desmarca **Use Gravity**. **Interpolate:** Interpolate. **Collision Detection:** Continuous Dynamic (un objeto rápido no atraviesa paredes finas).
   - **Sphere Collider:** marca **Is Trigger**. **Radius:** 0.2.
   - **Enemy Projectile** (el script).
   - **Enemy Health** (el script de los robots, Step 4): **Starting Health** 1. Un disparo destruye la bola.
2. Clic derecho en `EnemyBall` > **3D Object > Sphere**. Llámala **`Model`**:
   - **Scale:** 0.35, 0.35, 0.35.
   - **Quita** su **Sphere Collider** (la raíz ya tiene uno).
   - Arrastra encima el material `EnemyBall`. En el **Mesh Renderer**, **Cast Shadows:** Off.
   - Añade **Hover Motion** (el script de los robots, Step 2): **Amplitude** 0.08, **Frequency** 1.5. La bola flota arriba y abajo mientras vuela.
3. Clic derecho en `EnemyBall` > **Create Empty**. Llámalo **`Hitbox`**:
   - Añade un **Sphere Collider**, **sin** marcar Is Trigger. **Radius:** 0.2.
   - **Layer:** `EnemyProjectile` (el apartado 3b, justo debajo, explica cómo crearla y por qué).
4. Arrastra `EnemyBall` a `Assets/Prefabs/Enemies` para crear el prefab, y bórralo de la Hierarchy.

### 3b. Disparar a la bola: un Hitbox en su propia capa

Los disparos del jugador son raycasts con **`QueryTriggerInteraction.Ignore`** (Step 4): atraviesan los triggers, así los pickups de armas no paran los disparos. Pero la bola también es un trigger: los disparos la atravesarían. Por eso la bola tiene un segundo collider, **`Hitbox`**, que **no** es trigger.

Un collider normal en un Rigidbody chocaría con las cosas: la bola rebotaría en las paredes y empujaría a los robots. No queremos eso: queremos un collider que **solo vean los raycasts**. Para eso usamos una **capa** (layer) y la **Layer Collision Matrix**:

1. **Edit > Project Settings > Tags and Layers:** en la primera **User Layer** vacía (la capa 10), escribe **`EnemyProjectile`**.
2. **Edit > Project Settings > Physics > Settings > Layer Collision Matrix** (la cuadrícula de casillas): desmarca toda la fila de **EnemyProjectile**. Dos colliders solo chocan si la casilla de sus dos capas está marcada: el `Hitbox` no choca con nada. Los raycasts no usan esta matriz: usan su propia máscara de capas.
3. Selecciona `PlayerArmature`, y en **Weapon > Hit Layers** marca **EnemyProjectile**: los disparos del jugador pueden darle.
4. En el prefab `HoveringRobot` (paso 5), desmarca **EnemyProjectile** en **Sight Blocking Layers**: una bola en el aire no tapa la vista del robot.

El arma busca el `EnemyHealth` de lo que golpea. El collider que golpeamos es `Hitbox`, un **hijo** de la bola, y `EnemyHealth` está en la bola (el padre). Por eso en `Weapon.cs` (Step 4) cambiamos `TryGetComponent` por **`GetComponentInParent`**, que también busca en los padres:

```csharp
        // If what we hit has an EnemyHealth component, it takes damage. GetComponentInParent also looks in the parents:
        // the collider of the enemy ball (Step 10) is a child of the object with EnemyHealth.
        EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(currentWeapon.Damage);
        }
```

Los robots siguen funcionando igual: su collider y su `EnemyHealth` están en el mismo objeto, y `GetComponentInParent` empieza buscando en el propio objeto.

---

## Parte 2 – El enemigo lanza bolas

### 4. El script EnemyAttack

Crea `Assets/Scripts/Enemies/EnemyAttack.cs`:

```csharp
using UnityEngine;

/// <summary>
/// The enemy throws glowing balls (EnemyProjectile) at the player.
///
/// It attacks when all of this is true:
/// - It is chasing the player (EnemyAI in the Chase state) and the player is closer than attackDistance.
/// - It is facing the player (EnemyAI turns it when it stops).
/// - It can see the player: no wall between them (Physics.Linecast).
/// - attackCooldown seconds have passed since the last ball.
///
/// The ball flies to the point where the player is when it is thrown: if the player moves, it can dodge it.
/// </summary>
[RequireComponent(typeof(EnemyAI))]
public class EnemyAttack : MonoBehaviour
{
    [Header("Projectile")]
    [Tooltip("The ball prefab (with EnemyProjectile)")]
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("Point in front of the robot where the balls are created")]
    [SerializeField] private Transform firePoint;

    [Header("Attack")]
    [Tooltip("The enemy attacks when the player is closer than this distance (m). A bit more than the Chase Stopping Distance of EnemyAI")]
    [SerializeField] private float attackDistance = 8f;
    [Tooltip("Seconds between two balls")]
    [SerializeField] private float attackCooldown = 1f;
    [Tooltip("The enemy only attacks if the player is inside this angle (degrees) in front of it")]
    [SerializeField] private float maxAttackAngle = 20f;
    [Tooltip("Layers that block the view of the enemy (walls). Uncheck 'Player' and 'FirstPersonWeapon'")]
    [SerializeField] private LayerMask sightBlockingLayers = ~0;

    private EnemyAI enemyAI;
    private Transform player;
    private CharacterController playerController;
    private float nextAttackTime;

    private void Awake()
    {
        enemyAI = GetComponent<EnemyAI>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerController = playerObject.GetComponent<CharacterController>();
        }

        // The first ball comes one cooldown after the enemy sees the player, not at once.
        nextAttackTime = Time.time + attackCooldown;
    }

    private void Update()
    {
        if (player == null || enemyAI.CurrentState != EnemyState.Chase)
        {
            return;
        }

        if (Time.time >= nextAttackTime && CanAttack())
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    /// <summary>
    /// The center of the player's body. bounds.center is the center of the CharacterController capsule,
    /// so it is also right when the player crouches.
    /// </summary>
    private Vector3 GetTargetPoint()
    {
        return playerController != null ? playerController.bounds.center : player.position + Vector3.up;
    }

    private bool CanAttack()
    {
        Vector3 target = GetTargetPoint();
        Vector3 toPlayer = target - transform.position;

        if (toPlayer.magnitude > attackDistance)
        {
            return false;
        }

        // Only on the horizontal plane: the robot turns left and right, not up and down.
        Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
        if (Vector3.Angle(transform.forward, flatToPlayer) > maxAttackAngle)
        {
            return false;
        }

        // Linecast: is there a collider between the fire point and the player? Triggers do not block the view.
        return !Physics.Linecast(firePoint.position, target, sightBlockingLayers, QueryTriggerInteraction.Ignore);
    }

    private void Attack()
    {
        // The ball is created looking at the player: EnemyProjectile flies forward.
        Quaternion lookAtPlayer = Quaternion.LookRotation(GetTargetPoint() - firePoint.position);
        Instantiate(projectilePrefab, firePoint.position, lookAtPlayer);
    }

    // Draws the attack distance in the Scene view when the enemy is selected.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }
}
```

**`EnemyAttack` usa `EnemyAI`.** No decide cuándo perseguir ni adónde ir: eso lo hace `EnemyAI` (Step 2). `EnemyAttack` solo lee su estado (`CurrentState`). Cada script tiene una sola tarea.

**`Time.time >= nextAttackTime`: un cooldown (tiempo de espera).** `Time.time` es el número de segundos desde que empezó el juego. Después de cada bola, guardamos el momento del siguiente ataque permitido: ahora + 1 segundo.

**`Vector3.Angle`.** El ángulo entre donde mira el robot (`transform.forward`) y la dirección hacia el jugador. `EnemyAI` gira el robot hacia el jugador cuando se para: hasta que lo mira (menos de 20°), no lanza.

**`Physics.Linecast`.** Como un raycast, pero entre dos puntos: true si hay un collider entre ellos. Si hay una pared entre el robot y el jugador, el robot no ve al jugador y no lanza. La capa `Player` no está en `sightBlockingLayers`: el propio jugador no tapa la vista.

**`Instantiate(prefab, posición, rotación)`.** Crea una copia del prefab en la escena. `Quaternion.LookRotation(dirección)` es la rotación que mira en esa dirección: la bola se crea mirando al jugador, y vuela hacia delante.

**`playerController.bounds.center`.** El centro de la cápsula del CharacterController: la mitad del cuerpo del jugador. Cuando el jugador se agacha (Step 9) la cápsula es más baja, y la bola va más baja.

### 5. Configura el prefab del robot

1. Abre el prefab `HoveringRobot` (doble clic en `Assets/Prefabs/Enemies`).
2. **Enemy AI > Chase Stopping Distance:** **7** (era 2.5). El robot se para más lejos: la bola necesita tiempo para volar, así el jugador puede esquivarla.
3. Clic derecho en `Model` > **Create Empty**, llámalo **`FirePoint`**. **Position:** 0, 0, 0.75: delante del robot, fuera de su collider. Es hijo de `Model`, así flota con el robot.
4. Selecciona la raíz `HoveringRobot` y **Add Component > Enemy Attack**:
   - **Projectile Prefab:** el prefab `EnemyBall`.
   - **Fire Point:** el hijo `FirePoint`.
   - **Attack Distance:** 8 (un poco más que la distancia a la que se para). **Attack Cooldown:** 1.
   - **Sight Blocking Layers:** desmarca **Player**, **FirstPersonWeapon** y **EnemyProjectile**.
5. Guarda el prefab. Los tres robots de la escena son instancias del prefab: cambian todos.

---

## Parte 3 – Las vidas del jugador y el temblor de la cámara

### 6. El script PlayerHealth

Crea `Assets/Scripts/Player/PlayerHealth.cs`:

```csharp
using System;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// The lives of the player.
///
/// - The player starts with startingLives. Other scripts (like EnemyProjectile) call TakeDamage.
/// - Every hit shakes the camera with a Cinemachine Impulse: the CinemachineImpulseSource on the player
///   sends a "shake signal", and the CinemachineImpulseListener on each camera receives it and shakes.
/// - The LivesChanged event tells the UI (PlayerLivesDisplay) to update, like InventoryChanged in Step 7.
/// - With no lives left the player is dead: its scripts are disabled and the Game Over screen is shown.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Tooltip("Lives of the player when the game starts")]
    [SerializeField] private int startingLives = 3;

    [Header("Feedback")]
    [Tooltip("Sends the camera shake when the player is hit")]
    [SerializeField] private CinemachineImpulseSource impulseSource;

    [Header("Death")]
    [Tooltip("Scripts disabled when the player dies: movement, input, weapons...")]
    [SerializeField] private Behaviour[] disableOnDeath;
    [Tooltip("The Game Over panel")]
    [SerializeField] private GameOverScreen gameOverScreen;

    private int currentLives;

    /// <summary>
    /// Called when the lives change. The parameter is the number of lives left.
    /// </summary>
    public event Action<int> LivesChanged;

    public int CurrentLives => currentLives;
    public int StartingLives => startingLives;
    public bool IsDead => currentLives <= 0;

    private void Awake()
    {
        currentLives = startingLives;
    }

    /// <summary>
    /// Public, so other scripts can hurt the player. The lives stay private: nobody can change them
    /// without going through this method.
    /// </summary>
    public void TakeDamage(int amount)
    {
        // A dead player can not be hurt again (balls still flying when the player dies).
        if (IsDead)
        {
            return;
        }

        currentLives = Mathf.Max(currentLives - amount, 0);

        // GenerateImpulse uses the Default Velocity of the source: the direction and strength of the shake.
        impulseSource.GenerateImpulse();
        LivesChanged?.Invoke(currentLives);

        if (IsDead)
        {
            Die();
        }
    }

    private void Die()
    {
        // Disabling a script stops its Update, and OnDisable turns off its input actions:
        // the player can not move, look around, shoot, zoom, crouch or change the weapon.
        foreach (Behaviour behaviour in disableOnDeath)
        {
            behaviour.enabled = false;
        }

        // The Animator keeps the last Speed value: set it to 0, so the character does not walk in place.
        GetComponent<Animator>().SetFloat("Speed", 0f);

        gameOverScreen.Show();
    }
}
```

**Como `EnemyHealth`.** Las vidas son **privadas**, y la única forma de cambiarlas es el método público `TakeDamage`. `Mathf.Max(..., 0)` evita que bajen de 0.

**`event Action<int> LivesChanged`.** Como `InventoryChanged` en el Step 7: `PlayerHealth` dice "las vidas han cambiado" y no le importa quién escucha. La interfaz se suscribe. `?.Invoke` llama al evento solo si hay alguien suscrito.

**`Behaviour[] disableOnDeath`.** Un array de componentes que desactivamos cuando el jugador muere. `Behaviour` es la clase base de todos los scripts y componentes que se pueden activar o desactivar (la casilla del Inspector). Desactivar un script para su `Update`, y su `OnDisable` apaga sus input actions: el jugador no puede moverse, mirar, disparar, hacer zoom, agacharse ni cambiar de arma.

### 7. Temblor de cámara con Cinemachine Impulse

Cinemachine tiene un sistema ya hecho para hacer temblar las cámaras, **Impulse**:

- Un **`CinemachineImpulseSource`** envía una **señal** de temblor cuando llamamos a `GenerateImpulse()`.
- Un **`CinemachineImpulseListener`** en una cámara de Cinemachine **recibe** la señal y mueve la cámara con ella.

Tenemos dos cámaras (primera y tercera persona), así que las dos llevan un listener: el temblor funciona en las dos vistas.

1. Selecciona `PlayerArmature` y **Add Component > Cinemachine Impulse Source**:
   - **Impulse Channel:** 1 (el valor por defecto).
   - **Impulse Shape:** **Explosion**: una señal que va y viene y se apaga. Eso es un temblor.
   - **Impulse Duration:** 0.3.
   - **Impulse Type:** Uniform (todos los listeners notan el mismo temblor, a cualquier distancia).
   - **Default Velocity:** -0.06, -0.06, 0. La dirección y la **fuerza** del temblor: unos 0,1 m, un temblor pequeño.
2. Selecciona `FirstPersonCamera` y **Add Extension > CinemachineImpulseListener** (abajo del componente CinemachineCamera, o con **Add Component**). Los valores por defecto están bien: **Channel Mask** 1, **Gain** 1, **Use Camera Space** activado.
3. Haz lo mismo con `ThirdPersonCamera`.

> Los **Reaction Settings** del listener pueden añadir un temblor aleatorio extra (un perfil de ruido, como *6D Shake*). No lo necesitamos: la forma Explosion ya tiembla.

### 8. Añade PlayerHealth al jugador

Selecciona `PlayerArmature`, **Add Component > Player Health**:

- **Starting Lives:** 3.
- **Impulse Source:** el `CinemachineImpulseSource` del jugador.
- **Disable On Death:** 7 elementos: `ThirdPersonController`, `PlayerInput`, `CameraModeSwitcher`, `Weapon`, `WeaponInventory`, `WeaponZoom` y `PlayerCrouch` (arrastra cada componente desde el Inspector del jugador a un elemento).
- **Game Over Screen:** más tarde, en la Parte 5.

---

## Parte 4 – Las vidas en pantalla y el parpadeo rojo

### 9. El script PlayerLivesDisplay

Crea `Assets/Scripts/UI/PlayerLivesDisplay.cs`:

```csharp
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the lives of the player at the bottom left of the screen: one icon per life.
/// When the player is hit, an icon disappears and a red image covers the screen for a moment (damage flash).
///
/// It listens to the LivesChanged event of PlayerHealth: PlayerHealth does not need to know the UI exists.
/// </summary>
public class PlayerLivesDisplay : MonoBehaviour
{
    [Tooltip("Health of the player")]
    [SerializeField] private PlayerHealth playerHealth;
    [Tooltip("One icon per life, from left to right")]
    [SerializeField] private Image[] lifeIcons;

    [Header("Damage Flash")]
    [Tooltip("Full screen red image. Its alpha goes up when the player is hit, then fades out")]
    [SerializeField] private Image damageFlash;
    [Tooltip("Alpha (0 to 1) of the red image just after a hit")]
    [SerializeField] private float flashAlpha = 0.35f;
    [Tooltip("Seconds the red image takes to fade out")]
    [SerializeField] private float flashFadeTime = 0.4f;

    private void OnEnable()
    {
        playerHealth.LivesChanged += OnLivesChanged;
    }

    private void OnDisable()
    {
        // Always unsubscribe from the events you subscribe to.
        playerHealth.LivesChanged -= OnLivesChanged;
    }

    private void Start()
    {
        ShowLives(playerHealth.CurrentLives);
        SetFlashAlpha(0f);
    }

    private void Update()
    {
        // Fade the red image out. unscaledDeltaTime: it keeps fading when the game is paused (Game Over).
        Color color = damageFlash.color;
        if (color.a > 0f)
        {
            SetFlashAlpha(Mathf.MoveTowards(color.a, 0f, flashAlpha / flashFadeTime * Time.unscaledDeltaTime));
        }
    }

    private void OnLivesChanged(int lives)
    {
        ShowLives(lives);
        SetFlashAlpha(flashAlpha);
    }

    private void ShowLives(int lives)
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            // enabled = false hides the Image, but keeps its place in the layout.
            lifeIcons[i].enabled = i < lives;
        }
    }

    private void SetFlashAlpha(float alpha)
    {
        Color color = damageFlash.color;
        color.a = alpha;
        damageFlash.color = color;
    }
}
```

**`OnEnable` / `OnDisable`.** Nos suscribimos al evento en `OnEnable` y **cancelamos la suscripción** en `OnDisable`. Si se nos olvidara, el evento del jugador podría llamar a un método de un objeto destruido.

**`Image.enabled = false`** oculta el icono, pero su sitio en el Horizontal Layout Group se mantiene: los otros iconos no se mueven.

**El parpadeo rojo.** Una imagen roja sobre toda la pantalla con alfa (transparencia) 0. Cuando golpean al jugador, su alfa sube a 0,35, y `Mathf.MoveTowards` la devuelve a 0 en 0,4 s. Usamos **`Time.unscaledDeltaTime`**: no se para cuando pausamos el juego con `Time.timeScale` (Parte 5).

### 10. Los objetos de la interfaz

El canvas de overlay (`OverlayCanvas`) ya tiene la mira, la viñeta del francotirador y la hotbar.

1. **DamageFlash:** clic derecho en `OverlayCanvas` > **UI > Image**. Llámala `DamageFlash`:
   - Anclas: **stretch** en las dos direcciones (Alt + clic en el preset de abajo a la derecha de los **Anchor Presets**), así llena la pantalla.
   - **Color:** rojo, **alfa 0**. Desmarca **Raycast Target** (no debe bloquear el ratón).
   - Arrástrala para que sea el **segundo hijo** del canvas, después de `ZoomVignette`: se dibuja debajo de la mira y de la hotbar.
2. **LivesDisplay:** clic derecho en `OverlayCanvas` > **Create Empty**. Llámalo `LivesDisplay`:
   - **Anchor Presets:** abajo a la izquierda (con **Shift + Alt** para el pivote también). **Pos X** 30, **Pos Y** 30.
   - **Add Component > Horizontal Layout Group:** **Spacing** 10, marca **Control Child Size** Width y Height, desmarca **Child Force Expand**.
   - **Add Component > Content Size Fitter:** **Horizontal Fit** y **Vertical Fit**: Preferred Size.
3. Dentro de `LivesDisplay`, crea 3 imágenes (**UI > Image**) llamadas `Life1`, `Life2`, `Life3`:
   - **Source Image:** `Shield Icon` (`Assets/GDTV Sharp Shooter Assets/Images`). Marca **Preserve Aspect**. Desmarca **Raycast Target**.
   - **Add Component > Layout Element:** **Preferred Width** 56, **Preferred Height** 56.
4. Selecciona `LivesDisplay`, **Add Component > Player Lives Display**:
   - **Player Health:** `PlayerArmature`.
   - **Life Icons:** `Life1`, `Life2`, `Life3`.
   - **Damage Flash:** `DamageFlash`.

---

## Parte 5 – El panel de Game Over

### 11. El script GameOverScreen

Crea `Assets/Scripts/UI/GameOverScreen.cs`:

```csharp
using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The Game Over panel: a dark panel with the text "GAME OVER" and a "Play Again" button.
///
/// - The panel starts inactive. PlayerHealth calls Show when the player has no lives left.
/// - Show frees the mouse cursor (so we can click the button) and pauses the game with Time.timeScale = 0,
///   after a short delay so the camera shake of the last hit can finish.
/// - The button calls PlayAgain (in its On Click list): it loads the level again from the start.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    [Tooltip("Input of the player: its cursorLocked value decides if the cursor is locked when the game window gets the focus")]
    [SerializeField] private StarterAssetsInputs playerInputs;
    [Tooltip("Seconds before the game is paused, so the last camera shake can finish")]
    [SerializeField] private float pauseDelay = 0.5f;

    /// <summary>
    /// Shows the panel. It works even if the panel is inactive: we can call methods of inactive objects.
    /// </summary>
    public void Show()
    {
        gameObject.SetActive(true);

        // Free the mouse to click the button. Without cursorLocked = false, StarterAssetsInputs would lock it
        // again when the game window gets the focus.
        playerInputs.cursorLocked = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // A coroutine can only run on an active object: that is why we activate the panel first.
        StartCoroutine(PauseAfterDelay());
    }

    private IEnumerator PauseAfterDelay()
    {
        yield return new WaitForSeconds(pauseDelay);

        // timeScale 0: Time.deltaTime is 0, so the enemies, the balls and the physics stop. The UI still works.
        Time.timeScale = 0f;
    }

    /// <summary>
    /// Called by the Play Again button. Public, so it appears in the On Click list of the Button.
    /// </summary>
    public void PlayAgain()
    {
        // Time.timeScale is not part of the scene: it keeps its value when a scene is loaded. Set it back to 1!
        Time.timeScale = 1f;

        // Lock the cursor again for the new game.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Load the current scene again: everything starts from the beginning. The scene must be in the Build Profiles scene list.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
```

**Podemos llamar a métodos de objetos inactivos.** El panel empieza inactivo (oculto), pero `PlayerHealth` puede llamar a `Show()`. Lo que **no** funciona en un objeto inactivo es una corrutina: por eso `Show` primero activa el panel.

**El cursor.** Los Starter Assets bloquean el cursor del ratón en el centro de la pantalla y lo ocultan (para mirar alrededor). Para hacer clic en un botón lo necesitamos libre: `Cursor.lockState = CursorLockMode.None` y `Cursor.visible = true`. `StarterAssetsInputs` lo vuelve a bloquear cuando la ventana del juego recibe el foco, si su `cursorLocked` es true: lo ponemos a false.

**`Time.timeScale`.** La velocidad del tiempo en el juego: 1 es normal, 0 es pausa. Con 0, `Time.deltaTime` vale 0: los robots, las bolas y la física se paran. La interfaz sigue funcionando. Esperamos **0,5 s** antes de pausar (una **corrutina** con `WaitForSeconds`), así termina el temblor de cámara del último golpe.

**Cuidado: `Time.timeScale` no es parte de la escena.** Cuando cargamos la escena otra vez, mantiene su valor. Si no lo volviéramos a poner a 1 en `PlayAgain`, ¡la nueva partida empezaría pausada!

**`SceneManager.LoadScene`.** Carga una escena, y todo empieza desde el principio: vidas, robots, armas... Solo puede cargar escenas que estén en la **lista de escenas** del build: **File > Build Profiles > Scene List**. Comprueba que `Level1` está en la lista (añádela con **Add Open Scenes** si no está).

### 12. El panel y el botón

1. Clic derecho en `OverlayCanvas` > **UI > Panel**. Llámalo **`GameOverPanel`**. Debe ser el **último hijo** del canvas (se dibuja encima de todo). **Color:** negro, alfa sobre 190 (0,75).
2. Dentro del panel, **UI > Legacy > Text**, llamado `Title`: texto **GAME OVER**, **Font Size** 110, **Bold**, centrado, rojo. **Width** 900, **Height** 140, **Pos Y** 90.
3. Dentro del panel, **UI > Legacy > Button**, llamado `PlayAgainButton`: **Width** 340, **Height** 80, **Pos Y** -70, un color naranja. Su texto hijo: **PLAY AGAIN**, **Font Size** 40, **Bold**, negro.
4. Selecciona `GameOverPanel`, **Add Component > Game Over Screen**. **Player Inputs:** `PlayerArmature`.
5. Selecciona `PlayAgainButton`. En el componente **Button**, **On Click ()**: haz clic en **+**, arrastra `GameOverPanel` al campo del objeto, y elige **GameOverScreen > PlayAgain ()**.
6. **Desmarca** `GameOverPanel` (arriba a la izquierda del Inspector): el panel empieza oculto.
7. Selecciona `PlayerArmature`, y en **Player Health > Game Over Screen** arrastra `GameOverPanel`.

**Un canvas necesita un Graphic Raycaster para poder hacer clic en botones.** Encuentra el elemento de la interfaz que está bajo el ratón. Nuestro `OverlayCanvas` no tenía (hasta ahora no se hacía clic en nada): selecciónalo y **Add Component > Graphic Raycaster**. La escena ya tiene un **EventSystem** (`UI_EventSystem`, con el módulo de UI del Input System), que envía los clics a la interfaz.

---

## 13. Pruébalo

- Camina hacia un robot. Cuando te ve te persigue, se para a unos 7 m, se gira hacia ti y lanza una bola naranja brillante. Una bola por segundo.
- **Quédate quieto:** la bola te toca. Un icono desaparece, la pantalla parpadea en rojo y la cámara tiembla. Pruébalo en primera y en tercera persona (**M**).
- **Muévete de lado** cuando llega una bola: pasa de largo.
- **Dispara a una bola** en el aire: desaparece, y no te hace daño.
- **Agáchate** (Step 9): las bolas van más bajas, al centro de tu cuerpo.
- Escóndete detrás de una pared: el robot deja de lanzar.
- Pierde las 3 vidas: aparece el panel de Game Over, el juego se para y el cursor queda libre. Haz clic en **Play Again**: el nivel vuelve a empezar, con 3 vidas.

> **Consejo:** si el juego es demasiado difícil, sube el **Attack Cooldown** del prefab del robot, o baja la **Speed** del prefab de la bola.

---

## Atajo para el profesor: construirlo automáticamente

Todos los pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step10PlayerHealthBuilder.cs`](../../Assets/Scripts/Editor/Step10PlayerHealthBuilder.cs):

**Tools > FPS TPS > Step 10 - Add Player Health and Enemy Attack**

Crea la capa `EnemyProjectile` (que no choca con nada) y la añade a los Hit Layers del arma; crea el material y el prefab `EnemyBall` (con `EnemyHealth` y el `Hitbox`); configura el prefab `HoveringRobot` (distancia de parada 7, `FirePoint`, `EnemyAttack`); añade `PlayerHealth` y el `CinemachineImpulseSource` al jugador y un `CinemachineImpulseListener` a las dos cámaras; crea `DamageFlash`, `LivesDisplay` y `GameOverPanel` (con el evento del botón) en `OverlayCanvas`, con un Graphic Raycaster; y añade `Level1` a la lista de escenas del build si no está. Se puede ejecutar otra vez sin problemas. Ejecútalo después de la herramienta del Step 9.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Materials/EnemyBall.mat` | Material URP Lit naranja con emisión HDR (brilla con el Bloom) |
| `Assets/Prefabs/Enemies/EnemyBall.prefab` | La bola: Rigidbody sin gravedad, Sphere Collider trigger, `EnemyProjectile`, `EnemyHealth` (1), `Hitbox` (capa `EnemyProjectile`), `Model` que flota |
| Capa `EnemyProjectile` | User layer 10; no choca con nada en la Layer Collision Matrix, solo la ven los raycasts del arma |
| `Assets/Scripts/Weapons/Weapon.cs` | `GetComponentInParent<EnemyHealth>()`: los disparos también dañan un `EnemyHealth` en el padre (la bola) |
| `Assets/Scripts/Enemies/EnemyProjectile.cs` | Vuela hacia delante a velocidad constante; hace daño al jugador y desaparece al tocar algo sólido |
| `Assets/Scripts/Enemies/EnemyAttack.cs` | Persiguiendo, cerca, de cara y viendo al jugador: lanza una bola cada segundo desde `FirePoint` |
| Prefab `HoveringRobot` | Se para a 7 m; `FirePoint` y `EnemyAttack` |
| `Assets/Scripts/Player/PlayerHealth.cs` | 3 vidas, `TakeDamage`, temblor de cámara, evento `LivesChanged`, muerte: desactiva al jugador y muestra el Game Over |
| `CinemachineImpulseSource` / `CinemachineImpulseListener` | El temblor de cámara: la fuente en el jugador, un listener en cada cámara |
| `Assets/Scripts/UI/PlayerLivesDisplay.cs` | Un icono por vida y el parpadeo rojo de daño |
| `Assets/Scripts/UI/GameOverScreen.cs` | Muestra el panel, libera el cursor, pausa el juego; Play Again carga el nivel otra vez |
| `OverlayCanvas` | Nuevo: `DamageFlash`, `LivesDisplay`, `GameOverPanel` y un Graphic Raycaster |
| `Assets/Scripts/Editor/Step10PlayerHealthBuilder.cs` | Lo construye todo automáticamente (atajo del profesor) |

**Ideas clave:** un proyectil es un prefab creado con **`Instantiate`** y movido por la **velocidad** de su Rigidbody; un **trigger** detecta sin empujar (`OnTriggerEnter`); una **capa** que no choca con nada en la **Layer Collision Matrix** hace un collider que solo ven los raycasts; **`Physics.Linecast`** comprueba la línea de visión; un **cooldown** compara `Time.time` con un momento guardado; **Cinemachine Impulse** hace temblar las cámaras con una fuente y listeners; un **evento de C#** separa la interfaz de la lógica del juego; y **`Time.timeScale`** pausa el juego, pero hay que volver a ponerlo a 1 antes de **`SceneManager.LoadScene`**.
