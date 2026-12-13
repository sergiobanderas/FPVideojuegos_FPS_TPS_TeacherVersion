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
