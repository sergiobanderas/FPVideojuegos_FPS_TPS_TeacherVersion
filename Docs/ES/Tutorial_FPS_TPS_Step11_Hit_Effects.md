# Step 11 – Efectos de impacto

**Objetivo:** al terminar este paso los disparos y los robots dan respuesta visual:

- **Impacto:** cada disparo que golpea algo (una pared, el suelo, un robot) lanza una pequeña explosión de **chispas** que saltan de la superficie.
- **Explosión del robot:** cuando un robot pierde toda su vida **explota**: fuego naranja, trozos brillantes que salen volando y caen, y humo gris. La **cámara tiembla** un poco, menos cuando la explosión está lejos.
- **Estallido de la bola:** la bola del enemigo estalla en una pequeña explosión de fuego cuando le disparamos o cuando toca algo (el jugador, una pared...).

**Qué vas a aprender:**

- Cómo hacer nuestros propios efectos a partir de un pack de partículas: copiar el efecto, cambiar los **módulos** del **Particle System** (Main, Emission, Shape, Color over Lifetime) y darle **materiales de URP**.
- **Scaling Mode: Hierarchy**, para hacer un efecto entero más grande o más pequeño con la escala del Transform.
- Cómo crear un efecto en un punto y **orientarlo** con la **normal** de la superficie golpeada (`Quaternion.LookRotation(hit.normal)`).
- Un pequeño script reutilizable que destruye un efecto cuando termina (**`OneShotEffect`**).
- Un Cinemachine Impulse **Dissipating**: el temblor de cámara se hace más débil con la distancia.
- Por qué los colores HDR muy brillantes pueden verse **amarillos o blancos**.

El paso tiene cuatro partes:

1. Los materiales de los efectos.
2. Los tres efectos: `ImpactSparks`, `RobotExplosion` y `BallExplosion`.
3. El script `OneShotEffect`.
4. Crear los efectos desde el código: `Weapon`, `EnemyHealth` y `EnemyProjectile`.

---

## Parte 1 – Los materiales

El pack **Simple FX** (`Assets/SimpleFX`) tiene efectos low poly muy bonitos, pero sus materiales usan el shader **Standard** del pipeline Built-in: en URP se ven rosas. Como en el Step 5 (fogonazo del arma), **no cambiamos el pack**: hacemos copias de los efectos con nuestros propios materiales de URP.

En `Assets/Materials`, crea dos materiales con el shader **Universal Render Pipeline/Particles/Unlit**:

| Material | Color del Base Map | Por qué |
|---|---|---|
| **`ExplosionFire`** | blanco, **Intensity 1.5** (HDR) | El fuego y los trozos calientes brillan con el Bloom |
| **`ExplosionSmoke`** | blanco (no HDR) | El humo no brilla |

Las partículas **multiplican** el color del material por su propio color (el degradado **Color over Lifetime** de cada sistema de partículas). El blanco mantiene los colores del degradado; blanco × 1,5 los hace más brillantes que 1, y el Bloom del Global Volume (umbral 1) los hace brillar.

Para las chispas usamos **`MuzzleFlash`**, el material del Step 5: chispas amarillas brillantes.

> **¿Por qué 1,5 y no más?** Nuestra escena **no tiene Tonemapping**. Sin él, la pantalla no puede mostrar valores mayores que 1: cada canal (rojo, verde, azul) se queda en 1. Un naranja como (1; 0,3; 0,05) × 3 = (3; 0,9; 0,15) se ve como (1; 0,9; 0,15): **amarillo**. Con × 1,5 se ve como (1; 0,45; 0,07): naranja. Por eso también el degradado del fuego tiene muy poco verde.

---

## Parte 2 – Los tres efectos

### 1. ImpactSparks

Una copia del mismo efecto que el fogonazo, con otros ajustes:

1. Arrastra `Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small` a la Hierarchy. Clic derecho > **Prefab > Unpack Completely**: ahora es un objeto normal, sin enlace con el pack. Renómbralo **`ImpactSparks`**.
2. **Transform > Scale:** 0.12, 0.12, 0.12.
3. **Particle System**, módulo **Main**:
   - **Looping:** desactivado. **Start Delay:** 0. **Play On Awake:** activado (empieza cuando se crea).
   - **Start Lifetime:** Random Between Two Constants, 0.2 – 0.4.
   - **Start Speed:** Random Between Two Constants, 25 – 50.
   - **Gravity Modifier:** 1 (las chispas caen).
   - **Simulation Space:** World. **Scaling Mode:** **Hierarchy**.
4. **Emission:** **Rate over Time** 0, y un **Burst** en el tiempo 0 con **Count** 20.
5. **Shape:** **Cone**, **Angle** 50, **Rotation** 0, 0, 0. El cono apunta hacia **+Z** del efecto: giraremos el efecto para que +Z sea la normal de la superficie.
6. **Renderer:** **Material** `MuzzleFlash`. **Cast Shadows:** Off.

**Scaling Mode: Hierarchy.** Con *Hierarchy*, la escala del Transform (y de sus padres) cambia **todo**: el tamaño de las partículas, la forma y la velocidad. Con escala 0,12, una velocidad de 25 – 50 es en realidad 3 – 6 m/s. Un solo número hace el efecto entero más grande o más pequeño.

### 2. RobotExplosion

`FX_Explosion_Rubble` tiene tres sistemas de partículas: la raíz lanza **escombros** (trozos low poly), su hijo **`FX_Explosion_Fire`** lanza cubos de fuego y su hijo **`FX_Explosion_Smoke`** lanza cubos de humo.

1. Arrastra `Assets/SimpleFX/Prefabs/FX_Explosion_Rubble` a la Hierarchy, **Unpack Completely** y renómbralo **`RobotExplosion`**. **Scale:** 0.25.
2. En los **tres** sistemas de partículas:
   - **Main:** **Looping** desactivado, **Play On Awake** activado, **Scaling Mode** **Hierarchy**.
   - **Start Delay:** 0 (el original espera 0,1 s, y el humo 1 s: una explosión debe empezar al momento). En el humo: 0.1.
   - **Renderer:** **Material** `ExplosionSmoke` para el humo, `ExplosionFire` para los otros dos. **Cast Shadows:** Off.
   - **Color over Lifetime:** un degradado nuevo con tres colores (al 0 %, 40 % y 100 %):
     - Fuego y escombros: (255, 77, 13) → (255, 31, 0) → (102, 5, 0). Naranja, rojo, rojo oscuro: los trozos se enfrían.
     - Humo: gris oscuro (51) → gris (115) → gris claro (153).
3. Raíz (escombros), **Start Lifetime:** 0.8 – 1.6 (¡el original dura hasta 15 s!). Humo, **Start Lifetime:** 1 – 2.

### 3. BallExplosion

La misma explosión, pequeña y solo con el fuego:

1. Haz otra copia de `FX_Explosion_Rubble` con los mismos cambios, y renómbrala **`BallExplosion`**. **Scale:** 0.06.
2. Raíz (escombros): desmarca el módulo **Emission**: sin escombros.
3. Borra el hijo `FX_Explosion_Smoke`: sin humo.

---

## Parte 3 – El script OneShotEffect

Un efecto se crea con `Instantiate`, se reproduce una vez y hay que **destruirlo** cuando termina; si no, la escena se llena de efectos terminados. En lugar de hacerlo en cada script que crea efectos, el efecto se destruye a sí mismo.

Crea `Assets/Scripts/Effects/OneShotEffect.cs`:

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

Añade **One Shot Effect** a la raíz de cada efecto:

| Efecto | Life Time | Impulse Source |
|---|---|---|
| `ImpactSparks` | 1 | ninguno |
| `RobotExplosion` | 3 | su propio `CinemachineImpulseSource` (abajo) |
| `BallExplosion` | 1.5 | ninguno |

**La explosión hace temblar la cámara.** Añade un **Cinemachine Impulse Source** a la raíz de `RobotExplosion`, y arrástralo a **Impulse Source** de `OneShotEffect`:

- **Impulse Shape:** Explosion. **Impulse Duration:** 0.4.
- **Impulse Type:** **Dissipating**. **Dissipation Distance:** 20. **Dissipation Rate:** 0.25.
- **Default Velocity:** 0, -0.08, 0.

En el Step 10 el impulso del jugador era **Uniform**: igual a cualquier distancia (el jugador siempre está en la cámara). Una explosión puede estar cerca o lejos: con **Dissipating**, el temblor se hace más débil con la distancia entre la explosión y la cámara, y a 20 m desaparece. Los listeners de las dos cámaras (Step 10) lo reciben: no hay que hacer nada más.

Arrastra los tres efectos a `Assets/Prefabs/Effects` para crear los prefabs, y bórralos de la Hierarchy.

---

## Parte 4 – Crear los efectos desde el código

### 4. Weapon: chispas donde golpea el disparo

En `Assets/Scripts/Weapons/Weapon.cs`, añade un campo debajo de `armIK`:

```csharp
    [Tooltip("Effect created where a shot hits something (sparks). It looks along the normal of the surface")]
    [SerializeField] private GameObject impactEffect;
```

Y en `Shoot`, después de `ShowTracer(origin, hit.point);`:

```csharp
        // The impact effect looks along the normal: the direction that points out of the surface we hit,
        // so the sparks jump out of the wall, not into it.
        if (impactEffect != null)
        {
            Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
        }
```

**La normal.** `hit.normal` es la dirección que apunta **hacia fuera** de la superficie en el punto del impacto: en un suelo apunta hacia arriba, en una pared apunta hacia nosotros. `Quaternion.LookRotation(hit.normal)` gira el efecto para que su **+Z** (la dirección del cono) sea la normal: las chispas saltan hacia fuera de la superficie.

Selecciona `PlayerArmature` y arrastra el prefab `ImpactSparks` a **Weapon > Impact Effect**.

### 5. EnemyHealth: la explosión cuando muere un enemigo

Cambia `Assets/Scripts/Enemies/EnemyHealth.cs`:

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

- **`deathEffect`** es opcional: si está vacío, el enemigo solo desaparece, como antes.
- **`GetCenter()`.** El `transform.position` del robot está en sus pies (sobre el NavMesh). `Collider.bounds.center` es el centro de su cápsula: la explosión sale en el centro del robot.
- **`if (currentHealth <= 0) return;`.** `Destroy` no destruye el objeto al momento, sino al final del frame. Con la ametralladora, dos disparos en el mismo frame podrían llamar a `Die` dos veces: dos explosiones. Ahora el segundo disparo no hace nada.

En el prefab `HoveringRobot`, arrastra `RobotExplosion` a **Enemy Health > Death Effect**.

### 6. EnemyProjectile: la bola estalla

La bola (Step 10) se destruye de dos formas: cuando el jugador le dispara (su `EnemyHealth`), o cuando toca algo (`EnemyProjectile`). Las dos dejan el mismo estallido.

Cambia `Assets/Scripts/Enemies/EnemyProjectile.cs`:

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

En el prefab `EnemyBall`, arrastra `BallExplosion` a **Enemy Health > Death Effect** y a **Enemy Projectile > Hit Effect**.

---

## 7. Pruébalo

- **Dispara a una pared** o al suelo: chispas amarillas saltan de la superficie y caen. Pruébalo en primera y en tercera persona (**M**).
- **Dispara a un robot:** chispas en el robot en cada impacto, y al tercer impacto explota: fuego naranja, trozos brillantes que salen volando y caen, y humo gris. La cámara tiembla un poco.
- Haz explotar un robot **lejos**: la cámara tiembla menos, o nada.
- **Dispara a una bola** en el aire: estalla en una pequeña explosión de fuego. Deja que una bola toque una pared o a ti: también estalla.
- Mira la **Hierarchy** mientras juegas: los efectos (`ImpactSparks(Clone)`, `RobotExplosion(Clone)`...) aparecen y desaparecen a los pocos segundos.

---

## Atajo para el profesor: construirlo automáticamente

Todos los pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step11HitEffectsBuilder.cs`](../../Assets/Scripts/Editor/Step11HitEffectsBuilder.cs):

**Tools > FPS TPS > Step 11 - Add Hit Effects**

Crea los materiales `ExplosionFire` y `ExplosionSmoke`; los prefabs `ImpactSparks`, `RobotExplosion` (con su Cinemachine Impulse Source) y `BallExplosion` en `Assets/Prefabs/Effects`, con `OneShotEffect`; y los conecta a `Weapon` (escena), `HoveringRobot` y `EnemyBall` (prefabs). Se puede ejecutar otra vez sin problemas. Ejecútalo después de la herramienta del Step 10 (la herramienta del Step 10 vuelve a crear el prefab `EnemyBall`: ejecuta la del Step 11 después).

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/Materials/ExplosionFire.mat` / `ExplosionSmoke.mat` | Materiales URP Particles/Unlit: blanco HDR (brilla) y blanco |
| `Assets/Prefabs/Effects/ImpactSparks.prefab` | Copia de `FX_Fireworks_Yellow_Small`: chispas que caen, lanzadas en un cono (+Z) |
| `Assets/Prefabs/Effects/RobotExplosion.prefab` | Copia de `FX_Explosion_Rubble`: escombros, fuego y humo, escala 0,25, temblor de cámara Dissipating |
| `Assets/Prefabs/Effects/BallExplosion.prefab` | La misma explosión, escala 0,06, solo el fuego |
| `Assets/Scripts/Effects/OneShotEffect.cs` | Destruye el efecto después de `lifeTime`; temblor de cámara opcional al empezar |
| `Assets/Scripts/Weapons/Weapon.cs` | `impactEffect` en el punto del impacto, orientado con `hit.normal` |
| `Assets/Scripts/Enemies/EnemyHealth.cs` | `deathEffect` en el centro del collider cuando el enemigo muere; sin muerte doble |
| `Assets/Scripts/Enemies/EnemyProjectile.cs` | `hitEffect` donde la bola toca algo |
| `Assets/Scripts/Editor/Step11HitEffectsBuilder.cs` | Lo construye todo automáticamente (atajo del profesor) |

**Ideas clave:** **copiamos y desempaquetamos** los efectos de un pack y cambiamos sus **módulos** en lugar de cambiar el pack; **Scaling Mode: Hierarchy** escala un efecto entero con el Transform; la **normal** de un impacto orienta el efecto (`Quaternion.LookRotation(hit.normal)`); un efecto que **se destruye a sí mismo** (`OneShotEffect`) mantiene simple el código que lo crea; un impulso **Dissipating** tiembla menos con la distancia; y sin Tonemapping, los colores mayores que 1 se cortan por canal, así que un naranja brillante puede verse amarillo.
