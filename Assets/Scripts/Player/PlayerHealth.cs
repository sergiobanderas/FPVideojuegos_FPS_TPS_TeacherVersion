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
