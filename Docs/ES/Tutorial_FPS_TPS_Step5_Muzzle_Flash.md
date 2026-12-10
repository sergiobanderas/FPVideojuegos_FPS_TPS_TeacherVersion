# Step 5 – Fogonazo del disparo (Muzzle Flash)

**Objetivo:** al terminar este paso, cada disparo muestra un **fogonazo** (*muzzle flash*): una ráfaga corta de partículas amarillas brillantes en la punta del cañón. Funciona con la pistola de primera persona y con la pistola que el personaje lleva en la mano.

**Qué vas a aprender:**

- Cómo importar un paquete gratuito de partículas de la **Unity Asset Store** y reutilizar uno de sus efectos.
- Qué es un **Particle System** y qué hacen sus módulos principales (Main, Emission, Shape, Color over Lifetime, Renderer).
- Por qué hace falta **Scaling Mode = Hierarchy** para escalar un efecto con su Transform.
- Cómo hacer que las partículas **brillen** con un material HDR y el Bloom.
- Cómo reproducir un sistema de partículas desde código con **`ParticleSystem.Play()`**.

---

## 1. Importar Simple FX – Cartoon Particles

No vamos a crear el efecto desde cero. Partimos de un paquete gratuito y ajustamos uno de sus efectos.

1. Abre [Simple FX - Cartoon Particles](https://assetstore.unity.com/packages/vfx/particles/simple-fx-cartoon-particles-67834) en la Asset Store y pulsa **Add to My Assets**.
2. En Unity, abre **Window > Package Manager**, selecciona **My Assets**, busca **Simple FX - Cartoon Particles**, pulsa **Download** y luego **Import**. Importa todo.
3. El paquete queda en `Assets/SimpleFX` (materiales, modelos, prefabs y una escena de demostración).

Puedes abrir `Assets/SimpleFX/Scenes` para ver los efectos (selecciona un efecto y pulsa **Restart** en el panel **Particle Effect** de la vista Scene).

> **Dos notas sobre este paquete:**
> - Unity muestra algunos avisos como *"ModelImporter object at version 18, below the supported minimum"*. El paquete se hizo con una versión antigua de Unity. Son solo avisos, y no usamos esos modelos.
> - La mayoría de sus materiales usan el shader *Standard* del Built-in, así que algunos efectos se ven rosas en URP. Igual que con los otros paquetes importados, **no modificamos `Assets/SimpleFX`**: creamos nuestro propio material en `Assets/Materials` (sección 4). Si alguna vez necesitas uno de sus materiales, cópialo primero y convierte la copia con **Edit > Rendering > Materials > Convert Selected Built-in Materials to URP**.

---

## 2. ¿Qué es un Particle System?

Un **Particle System** es un componente que crea muchas imágenes o mallas pequeñas (**partículas**), las mueve y las destruye pasado un tiempo. El fuego, el humo, las chispas y las explosiones se hacen con sistemas de partículas.

Sus ajustes se agrupan en **módulos**. Estos son los que vamos a tocar:

| Módulo | Qué controla |
|---|---|
| **Main** | Duración, retraso, tiempo de vida, velocidad y tamaño de las partículas, Play On Awake, espacio de simulación y modo de escala |
| **Emission** | Cuántas partículas se crean: a lo largo del tiempo (Rate over Time) o todas de golpe (**Bursts**) |
| **Shape** | Dónde nacen las partículas y en qué dirección salen (esfera, cono, caja...) |
| **Color over Lifetime** | Cómo cambia el color desde que nace cada partícula hasta que muere |
| **Renderer** | Cómo se dibujan las partículas: material, billboard o malla, sombras |

El efecto `FX_Fireworks_Yellow_Small` de Simple FX es una ráfaga de cubitos amarillos. Si lo hacemos más pequeño, más rápido y apuntando hacia delante, sirve como fogonazo de estilo cartoon.

---

## 3. Nuestro prefab MuzzleFlash

1. Arrastra `Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small` a la escena.
2. **Clic derecho > Prefab > Unpack Completely**. Ahora es un objeto normal, sin enlace con el prefab de Simple FX, así que nuestros cambios no tocan el paquete.
3. Cámbiale el nombre a **`MuzzleFlash`**.
4. Crea la carpeta `Assets/Prefabs/Effects` y arrastra `MuzzleFlash` dentro para crear **nuestro propio prefab**.

Ahora abre el prefab y cambia estos valores:

**Módulo Main**

| Propiedad | Valor | Por qué |
|---|---|---|
| Start Delay | `0` | El original espera **0,1 s** antes de empezar. Un fogonazo tiene que aparecer en el mismo momento que el disparo |
| Start Lifetime | `0.33` | Partículas cortas: un fogonazo, no fuegos artificiales |
| Start Speed | `25` | Rápido y seco |
| Scaling Mode | `Hierarchy` | Mira la explicación de abajo |
| Play On Awake | desactivado | `Weapon` lo reproduce cuando disparamos, no al empezar el juego |
| Simulation Space | `Local` | Las partículas se mueven con la pistola |

**Transform:** Scale `(0.05, 0.05, 0.05)`.

> **Scaling Mode.** Por defecto (`Shape`), la escala del Transform solo cambia la forma del emisor: las partículas mantienen su tamaño y su velocidad, así que una escala de 0,05 no cambia nada a la vista. Con **`Hierarchy`**, la escala del objeto (y de sus padres) cambia todo el efecto: tamaño, velocidad y forma. Así hacemos los fuegos artificiales 20 veces más pequeños.

**Módulo Emission**

- Rate over Time: `0` (no queremos partículas a lo largo del tiempo).
- Bursts: deja una ráfaga en Time `0` y pon Count a `30` (el original tiene 150).

Una **ráfaga** (*burst*) crea todas sus partículas de golpe: justo lo que necesita un disparo.

**Módulo Shape**

- Shape: `Cone`, Angle `25`, Rotation `(0, 0, 0)`.

Un cono lanza las partículas a lo largo de su **eje azul (+Z)**. Nuestros puntos `Muzzle` (Step 4) tienen el +Z a lo largo del cañón, así que con rotación 0 el fogonazo sale hacia delante.

**Color over Lifetime**

- De amarillo anaranjado `(255, 153, 25)` a amarillo brillante `(255, 242, 102)`.

---

## 4. Un material que brilla

Para que el fogonazo brille usamos la misma idea que con el trazador del Step 4: un material sin iluminación con un color **HDR** (más luminoso que 1), y el **Bloom** del Global Volume (Step 2).

1. En `Assets/Materials`, **clic derecho > Create > Material**. Llámalo **`MuzzleFlash`**.
2. **Shader:** `Universal Render Pipeline/Particles/Unlit`.
3. Color de **Base Map**: blanco, con **Intensity** de unos `1.6` en el selector de color HDR.
4. En el módulo **Renderer** del prefab `MuzzleFlash`: **Material** = `MuzzleFlash`, **Cast Shadows** = Off, **Receive Shadows** desactivado.

Los shaders de partículas de URP **multiplican** el color del material por el color de la partícula. Así, Color over Lifetime decide el color (amarillo), y el material lo hace más luminoso que 1, para que el Bloom lo haga brillar.

---

## 5. Un fogonazo en cada pistola

Tenemos dos modelos de pistola (Step 3): `PistolFPS` delante de la cámara de primera persona y `PistolTPS` en la mano derecha del personaje. Cada una tiene un punto `Muzzle` en la punta del cañón (Step 4).

1. Arrastra el prefab `MuzzleFlash` sobre `FirstPersonCamera > PistolFPS > Muzzle`. Pon Position y Rotation a `0`.
2. Arrastra otro `MuzzleFlash` sobre `PistolTPS > Muzzle` (dentro del hueso `Right_Hand`). Position y Rotation a `0`, y **Scale `(0.1, 0.1, 0.1)`**.

La cámara de tercera persona está unos 4 m detrás del personaje, así que el fogonazo de la pistola de la mano es el doble de grande. Con el tamaño normal casi no se ve desde ahí.

---

## 6. Reproducirlo desde Weapon

En `Weapon` añadimos una referencia para cada fogonazo:

```csharp
[Tooltip("Particle system played at the muzzle of the first person weapon when we shoot")]
[SerializeField] private ParticleSystem firstPersonMuzzleFlash;
[Tooltip("Particle system played at the muzzle of the third person weapon when we shoot")]
[SerializeField] private ParticleSystem thirdPersonMuzzleFlash;
```

Un método pequeño reproduce el de la pistola que se ve:

```csharp
/// <summary>
/// Plays the muzzle flash of the visible weapon model.
/// Play() also starts the particle systems that are children of this one.
/// </summary>
private void PlayMuzzleFlash()
{
    bool isFirstPerson = firstPersonMuzzle != null && firstPersonMuzzle.gameObject.activeInHierarchy;
    ParticleSystem muzzleFlash = isFirstPerson ? firstPersonMuzzleFlash : thirdPersonMuzzleFlash;

    if (muzzleFlash != null)
    {
        muzzleFlash.Play();
    }
}
```

Y lo llamamos al principio de `Shoot`, **antes** de los raycasts:

```csharp
private void Shoot()
{
    Transform muzzle = GetActiveMuzzle();

    // The muzzle flash plays on every shot, even when we shoot at the sky and hit nothing.
    PlayMuzzleFlash();

    // ... the two raycasts of Step 4 ...
}
```

- Si lo reprodujéramos después del raycast, los disparos al cielo (el `return` cuando no se alcanza nada) no tendrían fogonazo.
- **`Play()` también reproduce los hijos.** Si quieres añadir más efectos al fogonazo (por ejemplo, un poco de humo), ponlos como hijos de `MuzzleFlash`: un solo `Play()` los arranca todos.
- Si haces clic muy rápido, `Play()` añade una ráfaga nueva mientras las partículas anteriores siguen vivas, así que cada disparo tiene su fogonazo.

Por último, selecciona `PlayerArmature` y, en **Weapon**, arrastra `PistolFPS > Muzzle > MuzzleFlash` a **First Person Muzzle Flash** y `PistolTPS > Muzzle > MuzzleFlash` a **Third Person Muzzle Flash**.

---

## 7. Pruébalo

Pulsa **Play**:

- **Primera persona:** dispara. Del cañón sale una ráfaga de partículas amarillas brillantes, junto con el trazador.
- Pulsa **M** y dispara en **tercera persona**: el fogonazo sale de la pistola que el personaje tiene en la mano.
- Dispara al cielo: también hay fogonazo.
- Haz clic muy rápido: cada disparo tiene su fogonazo.

**Consejo:** selecciona `MuzzleFlash` en la Hierarchy y usa el panel **Particle Effect** de la vista Scene (**Restart**) para ver tus cambios sin dar a Play. Prueba otros valores, o añade un hijo con humo: ¡crea tu propio fogonazo de pistola sci-fi!

---

## Atajo para el profesor: montarlo automáticamente

Con **Simple FX - Cartoon Particles** importado, todos los pasos se pueden hacer automáticamente con [`Assets/Scripts/Editor/Step5MuzzleFlashBuilder.cs`](../../Assets/Scripts/Editor/Step5MuzzleFlashBuilder.cs):

**Tools > FPS TPS > Step 5 - Add Muzzle Flash**

Crea el material `MuzzleFlash` y el prefab `MuzzleFlash` (una copia ajustada de `FX_Fireworks_Yellow_Small`), lo coloca en el `Muzzle` de las dos pistolas y los conecta con `Weapon`. Se puede volver a ejecutar sin problemas.

---

## Resumen

| Archivo / Objeto | Función |
|---|---|
| `Assets/SimpleFX/` | Paquete de partículas importado de la Asset Store (sin modificar) |
| `Assets/Prefabs/Effects/MuzzleFlash.prefab` | Nuestro fogonazo: una ráfaga corta y rápida de 30 partículas en cono |
| `Assets/Materials/MuzzleFlash.mat` | Material URP Particles/Unlit con color HDR (brilla con el Bloom) |
| `PistolFPS > Muzzle > MuzzleFlash` | Fogonazo de la pistola de primera persona (escala 0,05) |
| `PistolTPS > Muzzle > MuzzleFlash` | Fogonazo de la pistola de tercera persona (escala 0,1) |
| `Assets/Scripts/Weapons/Weapon.cs` | `PlayMuzzleFlash()` reproduce el fogonazo de la pistola visible en cada disparo |
| `Assets/Scripts/Editor/Step5MuzzleFlashBuilder.cs` | Lo monta todo automáticamente (atajo para el profesor) |

**Ideas clave:** un **Particle System** se configura con módulos; una **ráfaga** (*burst*) crea todas las partículas de golpe; **Scaling Mode = Hierarchy** permite que el Transform escale todo el efecto; un color **HDR** junto con el **Bloom** hace que las cosas brillen; y **`Play()`** arranca un sistema de partículas (y sus hijos) desde código.
