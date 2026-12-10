# Step 2 – NavMesh y un enemigo que patrulla

> Traducción al español. El original en inglés está en [`Docs/`](../Tutorial_FPS_TPS_Step2_NavMesh_y_Enemigo_Patrulla.md). Los nombres de menús, componentes y propiedades se dejan en inglés, tal como aparecen en el Editor de Unity.

**Objetivo:** al final de este paso, `Level1` tiene un **NavMesh** que cubre todo el nivel y un **robot enemigo flotante** con un material que brilla. El robot **patrulla** el nivel y, cuando el jugador se acerca a **menos de 10 metros**, lo **persigue**.

**Qué vas a aprender:**

- Qué es un **NavMesh** y cómo calcularlo (hacer el *Bake*) con el componente **NavMeshSurface** (paquete AI Navigation).
- Cómo excluir objetos del NavMesh con **NavMeshModifier**.
- Cómo configurar un material con **emisión** en URP y cómo hacerlo brillar con **Bloom**.
- Cómo montar el **prefab** de un enemigo con un objeto raíz y un hijo visual.
- Cómo mover un personaje con un **NavMeshAgent**.
- Cómo programar una IA sencilla con una **máquina de estados** (Patrol / Chase).
- (Extra) Cómo conectar partes separadas del NavMesh con un **NavMeshLink** y cruzarlo de forma suave con una **corrutina**.

---

## 1. Instalar el paquete AI Navigation

En Unity 6, las herramientas de NavMesh vienen en un paquete.

1. Abre **Window > Package Manager**.
2. Selecciona **Unity Registry**, busca **AI Navigation** y pulsa **Install**.

Añade los componentes `NavMeshSurface`, `NavMeshModifier`, `NavMeshModifierVolume` y `NavMeshLink`. El componente `NavMeshAgent` forma parte del motor.

---

## 2. Calcular el NavMesh de todo el nivel

Un **NavMesh** (malla de navegación) es un mapa simplificado de las superficies por las que pueden caminar los personajes. Unity lo calcula a partir de la geometría del nivel. Después, un **NavMeshAgent** lo usa para encontrar caminos y rodear obstáculos.

1. Abre `Assets/Scenes/Level1.unity`.
2. Crea un objeto vacío: **GameObject > Create Empty**, llámalo **`NavMesh`** y resetea su Transform.
3. **Add Component > NavMeshSurface**.
4. Revisa sus ajustes:
   - **Agent Type:** `Humanoid` (radio del agente 0.5 m, altura 2 m, pendiente máxima 45°, altura de escalón 0.75 m).
   - **Collect Objects:** `All Game Objects` → usa toda la escena.
   - **Use Geometry:** `Render Meshes` → usa las mallas visibles.
5. Pulsa **Bake**.

La zona por la que se puede caminar aparece en **azul** en la vista Scene. Unity guarda los datos en `Assets/Scenes/Level1/NavMesh-Level1.asset`.

Fíjate en el resultado: el NavMesh no llega hasta las paredes (deja un margen igual al radio del agente) y no cubre pendientes demasiado inclinadas ni sitios demasiado bajos.

> Si no ves la zona azul, abre el overlay **AI Navigation** en la vista Scene (arriba a la derecha) y activa **Show NavMesh**.

> **Recuerda:** el NavMesh se calcula en el Editor. Si mueves paredes o plataformas, tienes que volver a pulsar **Bake**.

---

## 3. Los GDTV Sharp Shooter Assets

La carpeta `Assets/GDTV Sharp Shooter Assets` contiene recursos *low poly* de ciencia ficción que usaremos durante el curso:

| Carpeta | Contenido |
|---------|-----------|
| `Images/` | Sprites de UI: `Crosshair`, `Ammo Icon`, `Shield Bar`, `Shield Icon`, `Zoom Vignette` (para el zoom del francotirador) |
| `Models/Enemies/` | `HoveringRobot02` (nuestro enemigo), `ModularAttachment_Base` + `ModularAttachment_Gun01` (una torreta), `Door_01`, `Door_Frame_02` |
| `Models/Environment/` | `Container_1`, `Container_1_Door`, `Crate_05`, `Generator_Light_02`, plantas, rocas y un vehículo explorador |
| `Models/Kinetic Weapons/` | `Pistol_02_Blue_Team`, `Heavy_machine_gun_01_Blue_Team`, `Sniper_01_Blue` |
| `Models/Pickups/` | `Crate_05_2_Glow` (caja para recoger munición o vida) |
| `Textures & Materials/Sci Fi/` | Material **Colour Palette** + texturas de la paleta (`Palette-Colour-Base`, `Palette-Emission`) |
| `Textures & Materials/Custom/` | Materiales `Gray`, `Teal Glow`, `White Glow` |
| `Scenes/MainLevel.unity` | Nivel de ejemplo del curso original |

### Cómo funciona un material con paleta de colores

Estos modelos no tienen texturas propias. En su lugar, todos comparten **una textura pequeña con cuadrados de colores** (la paleta). Cada parte del modelo tiene sus UVs colocadas sobre el cuadrado del color que debe tener. Es muy eficiente: muchos modelos pueden compartir un solo material.

El material **Colour Palette** (URP/Lit) usa dos texturas:

- **Base Map:** `Palette-Colour-Base` → el color de cada parte.
- **Emission Map:** `Palette-Emission` → negro donde el modelo no brilla, y de color donde **brilla** (luces, ojos, pantallas...).

> **Nota:** `MainLevel.unity` se hizo con **ProBuilder**, que no está instalado en este proyecto. Si la abres, verás avisos de scripts que faltan. No la necesitamos.

---

## 4. El material del robot con emisión

No modificamos el material original del paquete. Hacemos una copia:

1. Crea la carpeta `Assets/Materials`.
2. Selecciona `GDTV Sharp Shooter Assets/Textures & Materials/Sci Fi/Colour Palette`, pulsa **Ctrl + D**, mueve la copia a `Assets/Materials` y llámala **`HoveringRobot`**.
3. Selecciónala y comprueba en el Inspector:
   - **Shader:** `Universal Render Pipeline/Lit`.
   - **Base Map:** `Palette-Colour-Base`.
   - **Emission:** ✔ activada.
     - **Emission Map:** `Palette-Emission`.
     - **Emission Color:** blanco, con **Intensity 1** (el selector de color HDR). Una intensidad mayor hace que las partes que brillan sean más luminosas.

### Hacer que la emisión brille: Bloom

La emisión hace que una superficie parezca luminosa, pero para ver el **resplandor a su alrededor** necesitamos el efecto de postprocesado **Bloom**:

1. **GameObject > Volume > Global Volume**. Llámalo **`Global Volume`**.
2. En el componente **Volume**, pulsa **New** junto a *Profile* y guárdalo como `Assets/Settings/Level1VolumeProfile`.
3. **Add Override > Post-processing > Bloom**:
   - **Threshold:** ✔ `1` → solo brillan los píxeles con más luminosidad que 1.
   - **Intensity:** ✔ `1`.
4. Selecciona `MainCamera` y, en el componente **Camera**, dentro de **Rendering**, activa **Post Processing**.

---

## 5. Crear el prefab del enemigo

Montamos el robot con **dos niveles**:

```
HoveringRobot            ← raíz: NavMeshAgent, CapsuleCollider, NavMeshModifier, EnemyAI
└── Model                ← el modelo 3D (HoveringRobot02): material + HoverMotion
```

¿Por qué? El **NavMeshAgent** mantiene el objeto raíz **sobre el NavMesh** (en el suelo). El modelo visual es un hijo colocado más arriba, así que el robot parece que **flota**. Y podemos animar el modelo arriba y abajo sin pelearnos con el agente.

1. Crea un objeto vacío: **`HoveringRobot`**, posición `(0, 0, 0)`.
2. Arrastra `GDTV Sharp Shooter Assets/Models/Enemies/HoveringRobot02` sobre `HoveringRobot` para que sea su hijo. Cámbiale el nombre a **`Model`**.
3. Arrastra el material **`HoveringRobot`** sobre el modelo (o asígnalo en la lista **Mesh Renderer > Materials**).
4. Sube `Model` hasta que su parte inferior quede a unos **0.5 m del suelo** (Position Y).
5. Comprueba que el robot mira hacia delante, en la dirección de la **flecha azul (eje Z)** de `HoveringRobot`. El NavMeshAgent gira la raíz hacia donde camina; si el modelo mira hacia otro lado, gira `Model` (no la raíz).

### HoverMotion: flotar arriba y abajo

Añade el script [`HoverMotion`](../../Assets/Scripts/Enemies/HoverMotion.cs) a `Model`. Mueve el modelo arriba y abajo con una onda senoidal:

```csharp
float offsetY = Mathf.Sin((Time.time + timeOffset) * frequency * 2f * Mathf.PI) * amplitude;
transform.localPosition = startLocalPosition + Vector3.up * offsetY;
```

`Mathf.Sin` devuelve un valor que va suavemente de -1 a 1 y vuelta. Multiplicado por `amplitude` (0.15 m) da un movimiento de flotación suave. El `timeOffset` aleatorio hace que varios robots no floten sincronizados.

### Componentes de la raíz

Selecciona `HoveringRobot` y añade:

1. **Nav Mesh Agent**
   - **Radius** y **Height:** ajústalos al tamaño del modelo (el gizmo del cilindro debe envolver al robot).
   - **Base Offset:** `0` (la raíz se queda en el suelo).
   - **Speed:** `2`, **Angular Speed:** `360`, **Acceleration:** `12`.
2. **Capsule Collider:** envuelve el modelo con él. Lo necesitaremos para que las balas impacten en el robot.
3. **Nav Mesh Modifier** → activa **Ignore From Build**. Así, si volvemos a calcular el NavMesh, el robot no se considera un obstáculo del nivel.
4. **Enemy AI** (nuestro script, siguiente sección).

Por último, crea la carpeta `Assets/Prefabs/Enemies` y arrastra `HoveringRobot` desde la Hierarchy a esa carpeta para crear el **prefab**. Pon el robot dentro de un objeto vacío llamado **`Enemies`** en la escena, a unos 20 m del jugador.

---

## 6. El script EnemyAI: una máquina de estados

El script completo está en [`Assets/Scripts/Enemies/EnemyAI.cs`](../../Assets/Scripts/Enemies/EnemyAI.cs).

### 6.1 Estados

```csharp
public enum EnemyState
{
    Patrol,
    Chase
}
```

Una **máquina de estados** es una forma muy habitual de programar la IA de un juego: el enemigo siempre está en **un estado**, cada estado tiene su propio comportamiento y hay **reglas para pasar** de un estado a otro:

```
       jugador a menos de 10 m
  ┌────────┐ ─────────────────────► ┌───────┐
  │ PATROL │                        │ CHASE │
  └────────┘ ◄───────────────────── └───────┘
       jugador a más de 15 m
```

¿Por qué 10 m para empezar a perseguir pero 15 m para dejarlo? Si las dos distancias fueran 10 m, un jugador quieto justo a 10 m haría que el robot cambiara de estado en cada frame. La diferencia entre los dos valores (llamada **histéresis**) lo evita.

### 6.2 Update: primero decidir, después actuar

```csharp
private void Update()
{
    // 1. Decide the state (transitions).
    float distanceToPlayer = Vector3.Distance(transform.position, player.position);

    if (currentState == EnemyState.Patrol && distanceToPlayer < chaseDistance)
        EnterState(EnemyState.Chase);
    else if (currentState == EnemyState.Chase && distanceToPlayer > loseDistance)
        EnterState(EnemyState.Patrol);

    // 2. Act according to the state.
    switch (currentState)
    {
        case EnemyState.Patrol: UpdatePatrol(); break;
        case EnemyState.Chase:  UpdateChase();  break;
    }
}
```

`EnterState` se ejecuta **una sola vez** cuando cambia el estado. Ajusta la velocidad del agente (lenta al patrullar, rápida al perseguir) y la distancia de parada:

```csharp
case EnemyState.Chase:
    agent.speed = chaseSpeed;                       // 4.5 m/s
    agent.stoppingDistance = chaseStoppingDistance; // stops 2 m from the player
    break;
```

### 6.3 Patrol: puntos aleatorios del NavMesh

```csharp
Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
Vector3 randomPoint = startPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
{
    agent.SetDestination(hit.position);
}
```

- `Random.insideUnitCircle` da un punto aleatorio dentro de un círculo de radio 1; lo escalamos a `patrolRadius` (20 m) alrededor de la posición inicial.
- Ese punto podría caer dentro de una pared o de una caja. `NavMesh.SamplePosition` busca el **punto del NavMesh más cercano** a él.
- `agent.SetDestination` hace que el agente calcule un camino y vaya hasta allí.

Cuando el robot llega, espera `patrolWaitTime` segundos y elige otro punto:

```csharp
bool hasArrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
```

`pathPending` es verdadero mientras el agente todavía está calculando el camino; durante ese tiempo `remainingDistance` aún no es válido.

### 6.4 Chase: seguir al jugador

```csharp
agent.SetDestination(player.position);
```

El jugador se mueve, así que actualizamos el destino **en cada frame**. Cuando el robot está lo bastante cerca se para (`stoppingDistance`), y como un agente parado no gira, lo giramos hacia el jugador con `Quaternion.RotateTowards`.

El jugador se encuentra automáticamente por su **tag**: `PlayerArmature` tiene el tag `Player`.

### 6.5 Gizmos

```csharp
private void OnDrawGizmosSelected()
{
    Gizmos.color = Color.cyan;   Gizmos.DrawWireSphere(center, patrolRadius);
    Gizmos.color = Color.red;    Gizmos.DrawWireSphere(transform.position, chaseDistance);
    Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, loseDistance);
}
```

Selecciona el robot en la vista Scene para ver su zona de patrulla (cian), su distancia de persecución (rojo) y su distancia para perder al jugador (amarillo).

---

## 7. Pruébalo

Pulsa **Play** en `Level1`:

- El robot flota arriba y abajo y va de un punto a otro, esperando un poco en cada uno. Sus luces brillan.
- Camina hacia él: cuando estés a **menos de 10 m**, viene a por ti más rápido y se para a 2 m de ti, mirándote.
- Aléjate corriendo: cuando estés a **más de 15 m**, vuelve a patrullar.

**Consejo:** mientras juegas, selecciona el robot en la Hierarchy y mira la vista **Scene**: puedes ver el camino del agente y los gizmos. Cambia los valores de **Enemy AI** en el Inspector y observa cómo cambia el comportamiento.

---

## 8. Extra: conectar plataformas con un NavMeshLink

### El problema: islas de NavMesh

El agente solo puede ir donde hay NavMesh, y solo por zonas que estén **conectadas**. Mira la zona azul en la vista Scene: una plataforma más alta que el **Step Height** (0.75 m), o separada por un hueco, se calcula como una **isla** aparte. El robot nunca va allí, porque no hay ningún camino hasta ella.

¿Puede saltar el robot? **No por sí solo.** El tipo de agente `Humanoid` solo sube escalones de hasta 0.75 m y pendientes de hasta 45°, y eso es caminar, no saltar. La antigua ventana *Navigation* podía generar enlaces de salto automáticamente (*Drop Height* / *Jump Distance*), pero el **NavMeshSurface** del paquete AI Navigation no lo hace: añadimos las conexiones **a mano** con un **NavMeshLink**.

### Qué es un NavMeshLink

Un **NavMeshLink** es una conexión entre dos puntos del NavMesh que no están conectados. Le dice al cálculo de caminos: "desde aquí se puede llegar hasta allí". El agente tiene en cuenta el link cuando calcula un camino, como si fuera un puente.

### Crear el link

Construimos una pequeña plataforma a la que **el jugador pueda subirse de un salto**, para poder probar el link nosotros mismos. El jugador salta **1.2 m** (`Jump Height` del `ThirdPersonController`) y el agente solo sube escalones de **0.75 m**. Una plataforma de **1 m** de altura es perfecta: el jugador puede subirse de un salto y el NavMesh calcula su parte de arriba como una isla aparte.

**Crear la plataforma:**

1. **GameObject > 3D Object > Cube**. Llámalo **`JumpPlatform`**.
2. **Position** `(6, 0.5, 0)` (6 m a la derecha de donde empieza el jugador), **Rotation** `(0, 0, 0)`, **Scale** `(4, 1, 4)`. Mide 1 m de alto y su base está en el suelo.
3. Arrastra encima el material `GDTV Sharp Shooter Assets/Textures & Materials/Custom/Gray` (opcional).
4. Selecciona el objeto `NavMesh` y vuelve a pulsar **Bake**: la geometría del nivel ha cambiado. Con **Show NavMesh** activado, comprueba que el suelo y la parte de arriba del cubo son **dos zonas azules separadas**.

**Crear el link:**

1. Selecciona el objeto `NavMesh` y crea un hijo vacío: **clic derecho > Create Empty**. Llámalo **`NavMeshLink_Platform`**.
2. Pon su **Position** en `(4, 0.57, 0)` y su **Rotation** en `(0, 0, 0)`. Es el punto medio entre los dos extremos del link.
3. **Add Component > NavMeshLink**.
4. Coloca los dos extremos del link. Los valores son **locales** al objeto, así que son relativos a la posición del paso 2:
   - **Start Point:** `(-0.8, -0.5, 0)` → en el mundo `(3.2, 0.07, 0)`: en el suelo, delante del cubo.
   - **End Point:** `(0.8, 0.5, 0)` → en el mundo `(4.8, 1.07, 0)`: encima del cubo.

   También puedes arrastrar los tiradores del link en la vista Scene. El link se dibuja como un **arco** entre los dos puntos.
5. Revisa sus ajustes:
   - **Agent Type:** `Humanoid` (el mismo que el del NavMeshSurface y el del NavMeshAgent del robot).
   - **Width:** `0` crea un link de punto a punto. Un valor mayor (por ejemplo `2`) crea un link ancho, como el borde de una plataforma, para que el agente pueda cruzarlo por distintos sitios.
   - **Bidirectional:** marcado → el agente puede subir **y** bajar. Desmarcado → solo de Start a End (útil para una caída por la que no se puede volver a subir).
   - **Cost Override:** déjalo desactivado. Si lo activas, un coste mayor hace que el agente prefiera otros caminos cuando pueda.
   - **Area Type:** `Walkable`.

> **Importante:** cada extremo tiene que estar **sobre el NavMesh** (sobre la zona azul, no en el margen junto a las paredes). Si un extremo está fuera del NavMesh, el link no conecta nada y el agente lo ignora.

> Un NavMeshLink **no** necesita Bake: se añade a la navegación cuando empieza el juego. Si mueves el objeto del link durante el juego, activa **Auto Update Positions**.

### Pruébalo

1. Pulsa **Play**. Camina hacia el robot hasta que empiece a perseguirte (a menos de 10 m).
2. Vuelve corriendo al cubo y **súbete de un salto** (Espacio).
3. El robot te sigue **por el link**: va al inicio del link, sube flotando hasta lo alto del cubo y se para a tu lado.
4. Bájate de un salto por el otro lado: el robot vuelve a bajar por el link (es **Bidirectional**).
5. Mientras juegas, selecciona el robot: en la vista Scene puedes ver cómo su camino pasa por el link.

> **Pruébalo sin el link:** desactiva el componente `NavMeshLink` y vuelve a pulsar Play. Cuando estás encima del cubo, el robot no encuentra un camino hasta ti: se queda en el suelo, lo más cerca que puede.

### Cómo cruza el link el agente

Por defecto, el NavMeshAgent cruza un link por sí solo (`autoTraverseOffMeshLink = true`): se mueve en **línea recta** de Start a End a **velocidad constante** (4.5 m/s cuando persigue). Pruébalo: el robot salta al cubo de una forma muy **brusca**.

Podemos mover nosotros al agente por el link, con un arco suave. Lo hacemos en un script nuevo y pequeño, para que `EnemyAI` siga siendo el "cerebro" (decide **adónde** ir) y el script nuevo solo decida **cómo** cruzar un link.

#### El script AgentLinkMover

Crea `Assets/Scripts/Enemies/AgentLinkMover.cs` y añádelo a la **raíz** del prefab `HoveringRobot` (junto a `EnemyAI`):

```csharp
[RequireComponent(typeof(NavMeshAgent))]
public class AgentLinkMover : MonoBehaviour
{
    [SerializeField] private float linkDuration = 0.8f;  // seconds to cross a link
    [SerializeField] private float arcHeight = 0.5f;     // extra height in the middle
    [SerializeField] private float turnSpeed = 360f;

    private NavMeshAgent agent;
    private bool isCrossingLink;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.autoTraverseOffMeshLink = false;   // we move it across links ourselves
    }

    private void Update()
    {
        if (agent.isOnOffMeshLink && !isCrossingLink)
        {
            StartCoroutine(CrossLink());
        }
    }
    ...
}
```

1. **`autoTraverseOffMeshLink = false`**: cuando el agente llega a un link, se **para** allí y espera.
2. **`agent.isOnOffMeshLink`** pasa a ser `true`: en `Update` arrancamos una **corrutina** que mueve el robot.
3. La corrutina lee el final del link en **`agent.currentOffMeshLinkData.endPos`** y lleva el robot hasta allí en `linkDuration` segundos:

```csharp
private IEnumerator CrossLink()
{
    isCrossingLink = true;

    OffMeshLinkData linkData = agent.currentOffMeshLinkData;
    Vector3 startPosition = transform.position;
    Vector3 endPosition = linkData.endPos + Vector3.up * agent.baseOffset;

    float time = 0f;
    while (time < linkDuration)
    {
        float t = time / linkDuration;

        // SmoothStep: starts slowly, goes faster in the middle and slows down at the end.
        float easedT = Mathf.SmoothStep(0f, 1f, t);
        Vector3 position = Vector3.Lerp(startPosition, endPosition, easedT);

        // Sin(t * PI) is 0 at the start, 1 in the middle and 0 at the end: a small arc.
        position.y += arcHeight * Mathf.Sin(t * Mathf.PI);
        transform.position = position;

        FaceDirection(endPosition - startPosition);

        time += Time.deltaTime;
        yield return null;   // wait until the next frame
    }

    transform.position = endPosition;
    agent.CompleteOffMeshLink();   // the link is done: continue along the path
    isCrossingLink = false;
}
```

4. Al final, **`agent.CompleteOffMeshLink()`** le dice al agente que el link ha terminado, y sigue su camino.

Ideas clave:

- Una **corrutina** (`IEnumerator` + `StartCoroutine`) es un método que avanza un poco en cada frame: cada `yield return null` espera hasta el frame siguiente. Es perfecta para movimientos que duran un tiempo.
- **`Mathf.SmoothStep`** convierte un valor lineal de 0 a 1 en uno suave: sin arranques ni paradas bruscas.
- **`Mathf.Sin(t * Mathf.PI)`** dibuja media onda: una forma sencilla de hacer un **arco**.

Mira el script completo (con `FaceDirection`, que gira el robot hacia el final del link) en [`AgentLinkMover.cs`](../../Assets/Scripts/Enemies/AgentLinkMover.cs). Vuelve a pulsar **Play**: ahora el robot sube flotando al cubo con un arco suave. Cambia **Link Duration** y **Arc Height** en el Inspector para ver la diferencia.

---

## Atajo para el profesor: montarlo automáticamente

Las secciones 2, 4 y 5 se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step2EnemyBuilder.cs`](../../Assets/Scripts/Editor/Step2EnemyBuilder.cs):

**Tools > FPS TPS > Step 2 - Add NavMesh and Enemy**

Calcula el NavMesh, crea el material `HoveringRobot` (con emisión), el volumen con Bloom, el prefab `HoveringRobot` (con su tamaño calculado a partir del modelo) y coloca un robot delante del jugador. Se puede volver a ejecutar sin problemas.

La sección extra 8 se puede hacer automáticamente con [`Assets/Scripts/Editor/Step2NavMeshLinkBuilder.cs`](../../Assets/Scripts/Editor/Step2NavMeshLinkBuilder.cs):

**Tools > FPS TPS > Step 2 Extra - Add Jump Platform with NavMeshLink**

Crea el cubo `JumpPlatform`, vuelve a calcular el NavMesh y crea `NavMeshLink_Platform` dentro del objeto `NavMesh`, con los dos extremos ajustados al punto del NavMesh más cercano (`NavMesh.SamplePosition`). Ejecuta antes la herramienta del Step 2, porque necesita el objeto `NavMesh`. Se puede volver a ejecutar sin problemas.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `NavMesh` (NavMeshSurface) | Calcula la zona por la que se puede caminar en todo el nivel |
| `Assets/Scenes/Level1/NavMesh-Level1.asset` | Datos del NavMesh calculado |
| `Assets/Materials/HoveringRobot.mat` | Material de paleta con emisión para el robot |
| `Global Volume` + `Assets/Settings/Level1VolumeProfile.asset` | Bloom, para que brillen las partes con emisión |
| `Assets/Prefabs/Enemies/HoveringRobot.prefab` | El enemigo: NavMeshAgent + collider + NavMeshModifier + EnemyAI + AgentLinkMover |
| `Assets/Scripts/Enemies/EnemyAI.cs` | Máquina de estados: Patrol / Chase |
| `Assets/Scripts/Enemies/HoverMotion.cs` | Animación de flotación del modelo |
| `Assets/Scripts/Enemies/AgentLinkMover.cs` | (Extra) Cruza los NavMeshLinks con un arco suave |
| `JumpPlatform` (Cube) | (Extra) Una plataforma de 1 m de altura a la que el jugador puede subirse de un salto |
| `NavMeshLink_Platform` (NavMeshLink) | (Extra) Conecta el suelo con lo alto de `JumpPlatform` |
| `Assets/Scripts/Editor/Step2EnemyBuilder.cs` | Monta todo automáticamente (atajo para el profesor) |
| `Assets/Scripts/Editor/Step2NavMeshLinkBuilder.cs` | (Extra) Crea el NavMeshLink automáticamente (atajo para el profesor) |

**Ideas clave:** el **NavMesh** es el mapa, el **NavMeshAgent** es el conductor que lo sigue y la **máquina de estados** es el cerebro que decide adónde ir. Un **NavMeshLink** es un puente entre dos partes del mapa que no están conectadas.
