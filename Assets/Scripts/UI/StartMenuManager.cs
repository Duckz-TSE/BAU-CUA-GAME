using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StartMenuManager : MonoBehaviour
{
    [Header("Start Menu (World Space Canvas)")]
    [SerializeField] private Canvas startMenuCanvas;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    [Header("HUD")]
    [SerializeField] private Canvas hudCanvas;

    [Header("Camera Points")]
    [SerializeField] private Transform menuCameraPoint;
    [SerializeField] private Transform playerStartPoint;

    [Header("Camera Sway")]
    [SerializeField] private float swayAmount = 2f;
    [SerializeField] private float swaySmoothing = 3f;

    [Header("Zoom Transition")]
    [SerializeField] private float zoomDuration = 2f;
    [SerializeField] private AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Fade Transition")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 0.5f;

    private PlayerController playerController;
    private Camera mainCamera;
    private CharacterController characterController;
    private Quaternion menuRotation;
    private bool menuActive = true;

    void Start()
    {
        playerController = FindObjectOfType<PlayerController>();
        mainCamera = Camera.main;

        if (playerController != null)
        {
            characterController = playerController.GetComponent<CharacterController>();
        }

        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayClick);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitClick);
        }

        ShowMenu();
    }

    void Update()
    {
        if (menuActive)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            MenuCameraSway();
        }
    }

    void MenuCameraSway()
    {
        if (mainCamera == null) return;

        float mouseX = (Input.mousePosition.x / Screen.width - 0.5f) * 2f;
        float mouseY = (Input.mousePosition.y / Screen.height - 0.5f) * 2f;

        float targetYaw = mouseX * swayAmount;
        float targetPitch = -mouseY * swayAmount;

        Quaternion targetRotation = menuRotation * Quaternion.Euler(targetPitch, targetYaw, 0f);

        mainCamera.transform.rotation = Quaternion.Slerp(
            mainCamera.transform.rotation,
            targetRotation,
            Time.deltaTime * swaySmoothing
        );
    }

    void ShowMenu()
    {
        menuActive = true;

        if (startMenuCanvas != null)
        {
            startMenuCanvas.gameObject.SetActive(true);
        }

        if (hudCanvas != null)
        {
            hudCanvas.gameObject.SetActive(false);
        }

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        // Move player to menu camera position
        if (menuCameraPoint != null && characterController != null)
        {
            characterController.enabled = false;
            playerController.transform.position = menuCameraPoint.position;
            playerController.transform.rotation = menuCameraPoint.rotation;
            characterController.enabled = true;
        }

        // Store the menu rotation for sway
        if (mainCamera != null)
        {
            menuRotation = mainCamera.transform.rotation;
        }

        if (fadeImage != null)
        {
            fadeImage.color = new Color(0, 0, 0, 0);
            fadeImage.gameObject.SetActive(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnPlayClick()
    {
        if (!menuActive) return;
        menuActive = false;

        StartCoroutine(PlayTransition());
    }

    IEnumerator PlayTransition()
    {
        // Hide the start menu
        if (startMenuCanvas != null)
            startMenuCanvas.gameObject.SetActive(false);

        // 1. Fade TO black
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            fadeImage.color = new Color(0, 0, 0, 0);
            yield return StartCoroutine(Fade(0f, 1f));
        }

        // 2. Behind black — move player, snap camera, show HUD
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (characterController != null && playerStartPoint != null)
        {
            characterController.enabled = false;
            playerController.transform.position = playerStartPoint.position;
            playerController.transform.rotation = playerStartPoint.rotation;
            characterController.enabled = true;
        }

        if (playerController != null)
            playerController.InitializeCamera();

        if (hudCanvas != null)
            hudCanvas.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.2f);

        // 3. Fade FROM black — reveal gameplay
        if (fadeImage != null)
        {
            yield return StartCoroutine(Fade(1f, 0f));
            fadeImage.gameObject.SetActive(false);
        }

        // 4. Enable player
        if (playerController != null)
            playerController.enabled = true;

        Debug.Log("Game started!");
    }

    IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            fadeImage.color = new Color(0, 0, 0, alpha);
            yield return null;
        }

        fadeImage.color = new Color(0, 0, 0, to);
    }

    void OnQuitClick()
    {
        Debug.Log("Quitting game...");

        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
