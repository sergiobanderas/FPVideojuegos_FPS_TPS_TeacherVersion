# Step 10 – Player Health and Enemy Shoot

**Goal:** At the end of this step the robots fight back:

- When a robot chases the player, it **stops at 7 m** and throws a **glowing ball** at the player.
- The ball flies **slowly** in a straight line to the point where the player was: if the player moves, **it can dodge it**.
- The player can also **shoot the ball**: one shot and it disappears.
- The robot can throw a new ball **1 second** after the last one.
- The player starts with **3 lives**, shown as three icons at the bottom left. Every ball that touches the player takes **1 life**: an icon disappears, the screen flashes **red** and the **camera shakes** a little.
- With no lives left, a **Game Over** panel appears with a **Play Again** button that starts the level again.

**What you will learn:**

- How to throw a projectile: **`Instantiate`** a prefab with a **Rigidbody** and give it a **velocity**.
- **Trigger colliders** and **`OnTriggerEnter`**, and how to find a script on the object we touched (`GetComponentInParent`).
- How to check if the enemy can see the player with **`Physics.Linecast`**.
- How to use a new **layer** and the **Layer Collision Matrix** to make a collider that only the raycasts see.
- How to shake the camera with **Cinemachine Impulse** (`CinemachineImpulseSource` + `CinemachineImpulseListener`).
- A **C# event** again (like the hotbar of Step 7) to update the UI.
- A **UI Button** with an **On Click** event, **`Time.timeScale`** to pause the game, and **`SceneManager.LoadScene`** to start it again.

The step has five parts:

1. The glowing ball (material and prefab).
2. The enemy throws balls (`EnemyAttack`).
3. The lives of the player and the camera shake (`PlayerHealth`).
4. The lives on screen and the red flash (`PlayerLivesDisplay`).
5. The Game Over panel (`GameOverScreen`).

---

## Part 1 – The glowing ball

### 1. The material

1. In `Assets/Materials`, **Create > Material** and call it **`EnemyBall`**. The shader is **Universal Render Pipeline/Lit**.
2. **Base Map:** an orange color.
3. Check **Emission**. Click the **Emission** color: choose orange (R 255, G 64, B 0) and set **Intensity** to **1.5**.

The Global Volume of the scene has **Bloom** (Step 2): a color with intensity above 1 (HDR) glows. With more intensity the ball looks almost white: 1.5 keeps the orange.

### 2. The EnemyProjectile script

Create `Assets/Scripts/Enemies/EnemyProjectile.cs`:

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

**Why a trigger?** A normal collider would **push** things (and be pushed): the ball would bounce on the player. A **trigger** collider goes through everything and only **tells** us what it touches, in `OnTriggerEnter`. To get trigger events, one of the two objects must have a **Rigidbody**: the ball has one.

**`linearVelocity`.** We do not move the ball in `Update`: we give the Rigidbody a velocity once, and the physics engine moves it. With **Use Gravity** off, the ball flies in a straight line at a constant speed.

**`GetComponentInParent<PlayerHealth>()`.** It looks for the script on the object we touched and on its parents. The collider of the player is the `CharacterController` of `PlayerArmature`, on the same object as `PlayerHealth`.

**`Destroy(gameObject, lifeTime)`.** The second parameter is a delay: if the ball does not touch anything (it flies into the sky), it is destroyed after 5 seconds, so the scene does not fill up with balls.

### 3. The prefab

1. In the Hierarchy, **Create Empty** and call it **`EnemyBall`**. Add to it:
   - **Rigidbody:** uncheck **Use Gravity**. **Interpolate:** Interpolate. **Collision Detection:** Continuous Dynamic (a fast object does not go through thin walls).
   - **Sphere Collider:** check **Is Trigger**. **Radius:** 0.2.
   - **Enemy Projectile** (the script).
   - **Enemy Health** (the script of the robots, Step 4): **Starting Health** 1. One shot destroys the ball.
2. Right click `EnemyBall` > **3D Object > Sphere**. Call it **`Model`**:
   - **Scale:** 0.35, 0.35, 0.35.
   - **Remove** its **Sphere Collider** (the root already has one).
   - Drag the `EnemyBall` material on it. In the **Mesh Renderer**, **Cast Shadows:** Off.
   - Add **Hover Motion** (the script of the robots, Step 2): **Amplitude** 0.08, **Frequency** 1.5. The ball floats up and down while it flies.
3. Right click `EnemyBall` > **Create Empty**. Call it **`Hitbox`**:
   - Add a **Sphere Collider**, **not** a trigger. **Radius:** 0.2.
   - **Layer:** `EnemyProjectile` (section 3b, just below, explains how to create it and why).
4. Drag `EnemyBall` to `Assets/Prefabs/Enemies` to create the prefab, and delete it from the Hierarchy.

### 3b. Shooting the ball: a Hitbox on its own layer

The shots of the player are raycasts with **`QueryTriggerInteraction.Ignore`** (Step 4): they go through triggers, so the weapon pickups do not stop the shots. But the ball is a trigger too: the shots would go through it. That is why the ball has a second collider, **`Hitbox`**, that is **not** a trigger.

A normal collider on a Rigidbody would collide with things: the ball would bounce on walls and push the robots. We do not want that: we want a collider that **only the raycasts see**. For that we use a **layer** and the **Layer Collision Matrix**:

1. **Edit > Project Settings > Tags and Layers:** in the first empty **User Layer** (layer 10), write **`EnemyProjectile`**.
2. **Edit > Project Settings > Physics > Settings > Layer Collision Matrix** (the grid of checkboxes): uncheck the whole **EnemyProjectile** row. Two colliders only collide if the box of their two layers is checked: the `Hitbox` collides with nothing. Raycasts do not use this matrix: they use their own layer mask.
3. Select `PlayerArmature`, and in **Weapon > Hit Layers** check **EnemyProjectile**: the shots of the player can hit it.
4. In the `HoveringRobot` prefab (step 5), uncheck **EnemyProjectile** in **Sight Blocking Layers**: a ball in the air does not block the view of the robot.

The weapon finds the `EnemyHealth` of what it hits. The collider we hit is `Hitbox`, a **child** of the ball, and `EnemyHealth` is on the ball (the parent). So in `Weapon.cs` (Step 4) we change `TryGetComponent` to **`GetComponentInParent`**, which also looks in the parents:

```csharp
        // If what we hit has an EnemyHealth component, it takes damage. GetComponentInParent also looks in the parents:
        // the collider of the enemy ball (Step 10) is a child of the object with EnemyHealth.
        EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(currentWeapon.Damage);
        }
```

The robots still work the same: their collider and their `EnemyHealth` are on the same object, and `GetComponentInParent` starts looking on the object itself.

---

## Part 2 – The enemy throws balls

### 4. The EnemyAttack script

Create `Assets/Scripts/Enemies/EnemyAttack.cs`:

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

**`EnemyAttack` uses `EnemyAI`.** It does not decide when to chase or where to go: `EnemyAI` (Step 2) does it. `EnemyAttack` only reads its state (`CurrentState`). Each script has one job.

**`Time.time >= nextAttackTime`: a cooldown.** `Time.time` is the number of seconds since the game started. After each ball, we save the time of the next allowed attack: now + 1 second.

**`Vector3.Angle`.** The angle between where the robot looks (`transform.forward`) and the direction to the player. `EnemyAI` turns the robot to the player when it stops: until it looks at the player (less than 20°), it does not throw.

**`Physics.Linecast`.** Like a raycast, but between two points: true if there is a collider between them. If a wall is between the robot and the player, the robot can not see the player and does not throw. The `Player` layer is not in `sightBlockingLayers`: the player itself does not block the view.

**`Instantiate(prefab, position, rotation)`.** It creates a copy of the prefab in the scene. `Quaternion.LookRotation(direction)` is the rotation that looks in that direction: the ball is created looking at the player, and it flies forward.

**`playerController.bounds.center`.** The center of the CharacterController capsule: the middle of the player's body. When the player crouches (Step 9) the capsule is shorter, and the ball goes lower.

### 5. Set up the robot prefab

1. Open the `HoveringRobot` prefab (double click in `Assets/Prefabs/Enemies`).
2. **Enemy AI > Chase Stopping Distance:** **7** (it was 2.5). The robot stops farther away: the ball needs time to fly, so the player can dodge it.
3. Right click `Model` > **Create Empty**, call it **`FirePoint`**. **Position:** 0, 0, 0.75: in front of the robot, outside its collider. It is a child of `Model`, so it floats with the robot.
4. Select the root `HoveringRobot` and **Add Component > Enemy Attack**:
   - **Projectile Prefab:** the `EnemyBall` prefab.
   - **Fire Point:** the `FirePoint` child.
   - **Attack Distance:** 8 (a bit more than the stopping distance). **Attack Cooldown:** 1.
   - **Sight Blocking Layers:** uncheck **Player**, **FirstPersonWeapon** and **EnemyProjectile**.
5. Save the prefab. The three robots of the scene are instances of the prefab: they all change.

---

## Part 3 – The lives of the player and the camera shake

### 6. The PlayerHealth script

Create `Assets/Scripts/Player/PlayerHealth.cs`:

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

**Like `EnemyHealth`.** The lives are **private**, and the only way to change them is the public method `TakeDamage`. `Mathf.Max(..., 0)` keeps them from going below 0.

**`event Action<int> LivesChanged`.** Like `InventoryChanged` in Step 7: `PlayerHealth` says "the lives changed" and does not care who listens. The UI subscribes to it. `?.Invoke` calls the event only if someone is subscribed.

**`Behaviour[] disableOnDeath`.** An array of components we disable when the player dies. `Behaviour` is the base class of every script and component that can be enabled or disabled (the checkbox in the Inspector). Disabling a script stops its `Update`, and its `OnDisable` turns off its input actions: the player can not move, look, shoot, zoom, crouch or change the weapon.

### 7. Camera shake with Cinemachine Impulse

Cinemachine has a ready-made system to shake cameras, **Impulse**:

- A **`CinemachineImpulseSource`** sends a shake **signal** when we call `GenerateImpulse()`.
- A **`CinemachineImpulseListener`** on a Cinemachine camera **receives** the signal and moves the camera with it.

We have two cameras (first and third person), so both get a listener: the shake works in both views.

1. Select `PlayerArmature` and **Add Component > Cinemachine Impulse Source**:
   - **Impulse Channel:** 1 (the default).
   - **Impulse Shape:** **Explosion**: a signal that goes back and forth and fades out. That is a shake.
   - **Impulse Duration:** 0.3.
   - **Impulse Type:** Uniform (all the listeners feel the same shake, at any distance).
   - **Default Velocity:** -0.06, -0.06, 0. The direction and the **strength** of the shake: about 0.1 m, a small shake.
2. Select `FirstPersonCamera` and **Add Extension > CinemachineImpulseListener** (at the bottom of the CinemachineCamera component, or **Add Component**). The default values are fine: **Channel Mask** 1, **Gain** 1, **Use Camera Space** on.
3. Do the same with `ThirdPersonCamera`.

> **Reaction Settings** of the listener can add an extra random shake (a noise profile, like *6D Shake*). We do not need it: the Explosion shape already shakes.

### 8. Add PlayerHealth to the player

Select `PlayerArmature`, **Add Component > Player Health**:

- **Starting Lives:** 3.
- **Impulse Source:** the `CinemachineImpulseSource` of the player.
- **Disable On Death:** 7 elements: `ThirdPersonController`, `PlayerInput`, `CameraModeSwitcher`, `Weapon`, `WeaponInventory`, `WeaponZoom` and `PlayerCrouch` (drag each component from the Inspector of the player to an element).
- **Game Over Screen:** later, in Part 5.

---

## Part 4 – The lives on screen and the red flash

### 9. The PlayerLivesDisplay script

Create `Assets/Scripts/UI/PlayerLivesDisplay.cs`:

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

**`OnEnable` / `OnDisable`.** We subscribe to the event in `OnEnable` and **unsubscribe** in `OnDisable`. If we forgot, the event of the player could call a method of a destroyed object.

**`Image.enabled = false`** hides the icon, but its place in the Horizontal Layout Group stays: the other icons do not move.

**The red flash.** A red image over the whole screen with alpha (transparency) 0. When the player is hit, its alpha goes up to 0.35, and `Mathf.MoveTowards` takes it back to 0 in 0.4 s. We use **`Time.unscaledDeltaTime`**: it does not stop when we pause the game with `Time.timeScale` (Part 5).

### 10. The UI objects

The overlay canvas (`OverlayCanvas`) already has the crosshair, the scope vignette and the hotbar.

1. **DamageFlash:** right click `OverlayCanvas` > **UI > Image**. Call it `DamageFlash`:
   - Anchors: **stretch** in both directions (Alt + click the bottom right preset of the **Anchor Presets**), so it fills the screen.
   - **Color:** red, **alpha 0**. Uncheck **Raycast Target** (it must not block the mouse).
   - Drag it to be the **second child** of the canvas, after `ZoomVignette`: it is drawn under the crosshair and the hotbar.
2. **LivesDisplay:** right click `OverlayCanvas` > **Create Empty**. Call it `LivesDisplay`:
   - **Anchor Presets:** bottom left (with **Shift + Alt** for the pivot too). **Pos X** 30, **Pos Y** 30.
   - **Add Component > Horizontal Layout Group:** **Spacing** 10, check **Control Child Size** Width and Height, uncheck **Child Force Expand**.
   - **Add Component > Content Size Fitter:** **Horizontal Fit** and **Vertical Fit**: Preferred Size.
3. Inside `LivesDisplay`, create 3 images (**UI > Image**) called `Life1`, `Life2`, `Life3`:
   - **Source Image:** `Shield Icon` (`Assets/GDTV Sharp Shooter Assets/Images`). Check **Preserve Aspect**. Uncheck **Raycast Target**.
   - **Add Component > Layout Element:** **Preferred Width** 56, **Preferred Height** 56.
4. Select `LivesDisplay`, **Add Component > Player Lives Display**:
   - **Player Health:** `PlayerArmature`.
   - **Life Icons:** `Life1`, `Life2`, `Life3`.
   - **Damage Flash:** `DamageFlash`.

---

## Part 5 – The Game Over panel

### 11. The GameOverScreen script

Create `Assets/Scripts/UI/GameOverScreen.cs`:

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

**We can call methods of inactive objects.** The panel starts inactive (hidden), but `PlayerHealth` can still call `Show()`. What does **not** work on an inactive object is a coroutine: that is why `Show` activates the panel first.

**The cursor.** The Starter Assets lock the mouse cursor in the center of the screen and hide it (to look around). To click a button we need it free: `Cursor.lockState = CursorLockMode.None` and `Cursor.visible = true`. `StarterAssetsInputs` locks it again when the game window gets the focus, if its `cursorLocked` is true: we set it to false.

**`Time.timeScale`.** The speed of time in the game: 1 is normal, 0 is paused. With 0, `Time.deltaTime` is 0: the robots, the balls and the physics stop. The UI still works. We wait **0.5 s** before pausing (a **coroutine** with `WaitForSeconds`), so the camera shake of the last hit can finish.

**Careful: `Time.timeScale` is not part of the scene.** When we load the scene again, it keeps its value. If we did not set it back to 1 in `PlayAgain`, the new game would start paused!

**`SceneManager.LoadScene`.** It loads a scene, and everything starts from the beginning: lives, robots, weapons... It can only load scenes that are in the **scene list** of the build: **File > Build Profiles > Scene List**. Check that `Level1` is in the list (add it with **Add Open Scenes** if it is not).

### 12. The panel and the button

1. Right click `OverlayCanvas` > **UI > Panel**. Call it **`GameOverPanel`**. It must be the **last child** of the canvas (drawn on top of everything). **Color:** black, alpha about 190 (0.75).
2. Inside the panel, **UI > Legacy > Text**, called `Title`: text **GAME OVER**, **Font Size** 110, **Bold**, centered, red. **Width** 900, **Height** 140, **Pos Y** 90.
3. Inside the panel, **UI > Legacy > Button**, called `PlayAgainButton`: **Width** 340, **Height** 80, **Pos Y** -70, an orange color. Its child text: **PLAY AGAIN**, **Font Size** 40, **Bold**, black.
4. Select `GameOverPanel`, **Add Component > Game Over Screen**. **Player Inputs:** `PlayerArmature`.
5. Select `PlayAgainButton`. In the **Button** component, **On Click ()**: click **+**, drag `GameOverPanel` to the object field, and choose **GameOverScreen > PlayAgain ()**.
6. **Uncheck** `GameOverPanel` (top left of the Inspector): the panel starts hidden.
7. Select `PlayerArmature`, and in **Player Health > Game Over Screen** drag `GameOverPanel`.

**A canvas needs a Graphic Raycaster to click buttons.** It finds the UI element under the mouse. Our `OverlayCanvas` did not have one (until now nothing was clicked): select it and **Add Component > Graphic Raycaster**. The scene already has an **EventSystem** (`UI_EventSystem`, with the Input System UI module), which sends the clicks to the UI.

---

## 13. Try it

- Walk to a robot. When it sees you it chases you, stops at about 7 m, turns to you and throws an orange glowing ball. One ball per second.
- **Stand still:** the ball touches you. An icon disappears, the screen flashes red and the camera shakes. Try it in first and third person (**M**).
- **Move sideways** when a ball comes: it goes past you.
- **Shoot a ball** in the air: it disappears, and it does not hurt you.
- **Crouch** (Step 9): the balls go lower, to the center of your body.
- Hide behind a wall: the robot stops throwing.
- Lose the 3 lives: the Game Over panel appears, the game stops and the cursor is free. Click **Play Again**: the level starts again, with 3 lives.

> **Tip:** if the game is too hard, raise **Attack Cooldown** of the robot prefab, or lower the **Speed** of the ball prefab.

---

## Shortcut for the teacher: build it automatically

All the steps can be done automatically with [`Assets/Scripts/Editor/Step10PlayerHealthBuilder.cs`](../Assets/Scripts/Editor/Step10PlayerHealthBuilder.cs):

**Tools > FPS TPS > Step 10 - Add Player Health and Enemy Attack**

It creates the `EnemyProjectile` layer (colliding with nothing) and adds it to the Hit Layers of the weapon; creates the `EnemyBall` material and prefab (with `EnemyHealth` and the `Hitbox`); sets up the `HoveringRobot` prefab (stopping distance 7, `FirePoint`, `EnemyAttack`); adds `PlayerHealth` and the `CinemachineImpulseSource` to the player and a `CinemachineImpulseListener` to both cameras; creates `DamageFlash`, `LivesDisplay` and `GameOverPanel` (with the button event) in `OverlayCanvas`, with a Graphic Raycaster; and adds `Level1` to the scene list of the build if it is not there. It can be run again safely. Run it after the Step 9 tool.

---

## Summary

| File / Object | Role |
|---|---|
| `Assets/Materials/EnemyBall.mat` | Orange URP Lit material with HDR emission (glows with Bloom) |
| `Assets/Prefabs/Enemies/EnemyBall.prefab` | The ball: Rigidbody without gravity, trigger Sphere Collider, `EnemyProjectile`, `EnemyHealth` (1), `Hitbox` (layer `EnemyProjectile`), floating `Model` |
| Layer `EnemyProjectile` | User layer 10; collides with nothing in the Layer Collision Matrix, only the raycasts of the weapon see it |
| `Assets/Scripts/Weapons/Weapon.cs` | `GetComponentInParent<EnemyHealth>()`: the shots also hurt an `EnemyHealth` on the parent (the ball) |
| `Assets/Scripts/Enemies/EnemyProjectile.cs` | Flies forward at a constant speed; hurts the player and disappears when it touches something solid |
| `Assets/Scripts/Enemies/EnemyAttack.cs` | When chasing, close, facing and seeing the player: throws a ball every second from `FirePoint` |
| `HoveringRobot` prefab | Stops at 7 m; `FirePoint` and `EnemyAttack` |
| `Assets/Scripts/Player/PlayerHealth.cs` | 3 lives, `TakeDamage`, camera shake, `LivesChanged` event, death: disables the player and shows Game Over |
| `CinemachineImpulseSource` / `CinemachineImpulseListener` | The camera shake: the source on the player, a listener on each camera |
| `Assets/Scripts/UI/PlayerLivesDisplay.cs` | One icon per life and the red damage flash |
| `Assets/Scripts/UI/GameOverScreen.cs` | Shows the panel, frees the cursor, pauses the game; Play Again loads the level again |
| `OverlayCanvas` | New: `DamageFlash`, `LivesDisplay`, `GameOverPanel` and a Graphic Raycaster |
| `Assets/Scripts/Editor/Step10PlayerHealthBuilder.cs` | Builds everything automatically (teacher shortcut) |

**Key ideas:** a projectile is a prefab created with **`Instantiate`** and moved by the **velocity** of its Rigidbody; a **trigger** detects without pushing (`OnTriggerEnter`); a **layer** that collides with nothing in the **Layer Collision Matrix** makes a collider only the raycasts see; **`Physics.Linecast`** checks the line of sight; a **cooldown** compares `Time.time` with a saved time; **Cinemachine Impulse** shakes the cameras with a source and listeners; a **C# event** keeps the UI separated from the game logic; and **`Time.timeScale`** pauses the game, but it must be set back to 1 before **`SceneManager.LoadScene`**.
