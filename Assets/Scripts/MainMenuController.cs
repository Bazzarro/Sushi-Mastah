using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private Canvas gameplayHudCanvas;

    [Header("Gameplay References")]
    [SerializeField] private PlayerMovement playerMovement;

    private void Start()
    {
        // Freeze physics, timers, and animations
        Time.timeScale = 0f;

        // Show the main menu
        if (mainMenuCanvas != null)
        {
            mainMenuCanvas.SetActive(true);
        }

        // Hide the gameplay HUD visually while letting its child scripts still initialize
        if (gameplayHudCanvas != null)
        {
            gameplayHudCanvas.enabled = false;
        }

        // Block player movement input
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }
    }

    public void StartGame()
    {
        // Resume normal game speed
        Time.timeScale = 1f;

        // Hide the main menu canvas completely
        if (mainMenuCanvas != null)
        {
            mainMenuCanvas.SetActive(false);
        }

        // Reveal the gameplay HUD (including any runtime-generated elements)
        if (gameplayHudCanvas != null)
        {
            gameplayHudCanvas.enabled = true;
        }

        // Unlock player movement
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }
    }
}
