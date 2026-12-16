using UnityEngine;
using UnityEngine.SceneManagement;

// Pause button (bottom-right) that opens a small menu with Resume and Start Over.
// Also shows a "score too low" screen with a Start Over button when the score drops to 0 or below.
// Put this on the Gameplay HUD canvas and hook the buttons' On Click () to Pause, Resume and StartOver.
public class PauseMenuController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject pauseButton;   // the pause image button
    [SerializeField] private GameObject pauseMenu;     // the panel holding Resume and Start Over
    [SerializeField] private GameObject gameOverMenu;  // the "Sushi Score Too Low!" panel with its Start Over button

    [Header("Gameplay References")]
    [SerializeField] private PlayerMovement playerMovement; // optional: found automatically if empty

    [Header("Options")]
    [SerializeField] private bool escapeTogglesPause = true;
    [SerializeField] private int gameOverScore = 0; // game over when the score is at or below this

    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }

    private Requests requests;

    private void Start()
    {
        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (gameOverMenu != null)
            gameOverMenu.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);
    }

    private void Update()
    {
        CheckForGameOver();

        if (IsGameOver)
            return;

        if (!escapeTogglesPause || !Input.GetKeyDown(KeyCode.Escape))
            return;

        if (IsPaused)
            Resume();
        else if (Time.timeScale > 0f) // don't pause from the main menu (it already freezes time)
            Pause();
    }

    public void Pause()
    {
        if (IsPaused || IsGameOver)
            return;

        IsPaused = true;
        Time.timeScale = 0f;

        if (pauseMenu != null)
            pauseMenu.SetActive(true);

        if (pauseButton != null)
            pauseButton.SetActive(false);

        SetPlayerControl(false);
    }

    public void Resume()
    {
        if (!IsPaused || IsGameOver)
            return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);

        SetPlayerControl(true);
    }

    // Reloads the scene and skips the title screen, so the game starts fresh as if Begin Game was just clicked.
    public void StartOver()
    {
        IsPaused = false;
        IsGameOver = false;
        MainMenuController.SkipMenuOnNextLoad = true;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
            SceneManager.LoadScene(scene.buildIndex);
        else
            SceneManager.LoadScene(scene.name);
    }

    // Watches the score kept by Requests. Only checks while the game is actually running.
    private void CheckForGameOver()
    {
        if (IsGameOver || IsPaused || Time.timeScale <= 0f)
            return;

        if (requests == null)
            requests = FindAnyObjectByType<Requests>();

        if (requests != null && requests.Score <= gameOverScore)
            ShowGameOver();
    }

    private void ShowGameOver()
    {
        IsGameOver = true;
        Time.timeScale = 0f;

        if (gameOverMenu != null)
            gameOverMenu.SetActive(true);
        else
            Debug.LogWarning("Score too low, but no Game Over Menu is assigned on PauseMenuController.");

        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(false);

        SetPlayerControl(false);
    }

    // Stops walking and stops E / Q from working while paused.
    private void SetPlayerControl(bool enabled)
    {
        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        if (playerMovement == null)
            return;

        playerMovement.enabled = enabled;

        PlayerInteractor interactor = playerMovement.GetComponent<PlayerInteractor>();
        if (interactor != null)
            interactor.enabled = enabled;
    }
}