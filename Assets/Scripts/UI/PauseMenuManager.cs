using UnityEngine;
using UnityEngine.UI;

public class PauseMenuManager : MonoBehaviour
{
    [Header("Canvases")]
    [SerializeField] private GameObject pauseMenuCanvas;
    [SerializeField] private GameObject settingsMenuCanvas;
    [SerializeField] private GameObject hudCanvas;
    [SerializeField] private Image blurOverlay;

    [Header("Pause Menu Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings Menu")]
    [SerializeField] private Button settingsBackButton;

    [Header("Behavior")]
    [SerializeField] private bool blockPauseAtTable = false;

    private PlayerController playerController;
    private bool isPaused = false;
    private bool wasCursorVisible;
    private CursorLockMode previousCursorLock;

    void Start()
    {
        playerController = FindObjectOfType<PlayerController>();

        if (pauseMenuCanvas    != null) pauseMenuCanvas.SetActive(false);
        if (settingsMenuCanvas != null) settingsMenuCanvas.SetActive(false);

        if (resumeButton       != null) resumeButton.onClick.AddListener(Resume);
        if (settingsButton     != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton         != null) quitButton.onClick.AddListener(QuitToMainMenu);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsMenuCanvas != null && settingsMenuCanvas.activeSelf)
                CloseSettings();
            else if (isPaused)
                Resume();
            else
                Pause();
        }
    }

    public void Pause()
    {
        Debug.Log("PAUSE called");
        if (blockPauseAtTable && playerController != null &&
            (playerController.IsLockedToTable() || playerController.IsLockedToBar()))
            return;

        isPaused = true;
        Time.timeScale = 0f;
        Debug.Log("Game paused");

        previousCursorLock = Cursor.lockState;
        wasCursorVisible   = Cursor.visible;

        if (pauseMenuCanvas != null) pauseMenuCanvas.SetActive(true);
        if (hudCanvas       != null) hudCanvas.SetActive(false);
        if (blurOverlay     != null) blurOverlay.gameObject.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        if (playerController != null)
            playerController.enabled = false;
    }

    public void Resume()
    {
        Debug.Log("RESUME called");
        isPaused = false;
        Time.timeScale = 1f;
        Debug.Log("Game resumed");

        if (pauseMenuCanvas    != null) pauseMenuCanvas.SetActive(false);
        if (settingsMenuCanvas != null) settingsMenuCanvas.SetActive(false);
        if (hudCanvas          != null) hudCanvas.SetActive(true);
        if (blurOverlay        != null) blurOverlay.gameObject.SetActive(false);

        if (playerController != null)
            playerController.enabled = true;

        // Restore cursor based on whether player is at a table/bar
        if (playerController != null &&
            (playerController.IsLockedToTable() || playerController.IsLockedToBar()))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }
    }

    public void OpenSettings()
    {
        Debug.Log("OPEN SETTINGS called");
        if (pauseMenuCanvas    != null) pauseMenuCanvas.SetActive(false);
        if (settingsMenuCanvas != null) settingsMenuCanvas.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsMenuCanvas != null) settingsMenuCanvas.SetActive(false);
        if (pauseMenuCanvas    != null) pauseMenuCanvas.SetActive(true);
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public bool IsPaused() => isPaused;
}
