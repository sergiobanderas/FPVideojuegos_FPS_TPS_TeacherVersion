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
