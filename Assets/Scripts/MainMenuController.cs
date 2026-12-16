using System.Collections;
using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private Canvas gameplayHudCanvas;

    [Header("Gameplay References")]
    [SerializeField] private PlayerMovement playerMovement;

    // Names of the canvases that KitchenHUD and Requests build in code at runtime.
    private static readonly string[] RuntimeHudNames = { "Kitchen HUD", "Order Requests" };

    private bool gameStarted;

    public static bool SkipMenuOnNextLoad;

    // True once Begin Game has been clicked in this play session. Any reload after that
    // (Start Over) goes straight into the game instead of back to the title screen.
    private static bool hasBegunThisSession;

    // Reset the flags each time Play is pressed, even if Unity's domain reload is turned off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticFlags()
    {
        SkipMenuOnNextLoad = false;
        hasBegunThisSession = false;
    }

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

        // Hide the runtime-built HUDs (inventory, score, orders, recipes, status/prompt bar)
        SetRuntimeHudVisible(false);
        StartCoroutine(HideRuntimeHudNextFrame());

        // Block player movement input
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        // Start Over: skip the title screen and go straight into the game.
        // This must stay at the END of Start(), after the menu setup above.
        if (SkipMenuOnNextLoad || hasBegunThisSession)
        {
            SkipMenuOnNextLoad = false;
            StartGame();
        }
    }

    public void StartGame()
    {
        gameStarted = true;
        hasBegunThisSession = true;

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

        SetRuntimeHudVisible(true);

        // Unlock player movement
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }
    }

    // The runtime HUDs may be created just after Start, so check again one frame later.
    // (yield return null still works while Time.timeScale is 0.)
    private IEnumerator HideRuntimeHudNextFrame()
    {
        yield return null;

        if (!gameStarted)
            SetRuntimeHudVisible(false);
    }

    private static void SetRuntimeHudVisible(bool visible)
    {
        foreach (string hudName in RuntimeHudNames)
        {
            GameObject hud = GameObject.Find(hudName);
            if (hud == null)
                continue;

            // Disable only the Canvas so the scripts keep running and stay ready.
            Canvas canvas = hud.GetComponent<Canvas>();
            if (canvas != null)
                canvas.enabled = visible;
        }
    }
}