using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameScreenManager : MonoBehaviour
{
    [Header("Win Screen")]
    [SerializeField] private GameObject winScreen;
    [SerializeField] private TextMeshProUGUI winStatsText;
    [SerializeField] private Button continueButton;
    
    [Header("Lose Screen")]
    [SerializeField] private GameObject loseScreen;
    [SerializeField] private TextMeshProUGUI loseStatsText;
    [SerializeField] private Button restartButton;
    
    private LevelManager levelManager;
    private BettingManager bettingManager;
    private PlayerController playerController;
    private bool screenActive = false;
    
    void Start()
    {
        levelManager = FindObjectOfType<LevelManager>();
        bettingManager = FindObjectOfType<BettingManager>();
        playerController = FindObjectOfType<PlayerController>();
        
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClick);
        }
        
        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClick);
        }
        
        HideAllScreens();
    }
    
    void Update()
    {
        // FORCE cursor to stay unlocked while screen is active
        if (screenActive)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    
    public void ShowWinScreen()
    {
        if (winScreen != null && levelManager != null && bettingManager != null)
        {
            screenActive = true;
            winScreen.SetActive(true);
            
            // COMPLETELY DISABLE PlayerController
            if (playerController != null)
            {
                playerController.enabled = false;
            }
            
            // Unlock cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            
            int currentMoney  = bettingManager.GetCurrentMoney();
            int target        = levelManager.GetTargetMoney();
            int bonusTickets  = levelManager.GetLastWinBonusTickets();
            int totalTickets  = levelManager.GetTickets();

            string ticketLine;
            if (bonusTickets > 0)
                ticketLine = $"Tickets: +1 (win) +{bonusTickets} (unused turns) = +{1 + bonusTickets}";
            else
                ticketLine = "Tickets: +1 (win)";

            if (winStatsText != null)
                winStatsText.text = $"Money: ${currentMoney} carried over!\n{ticketLine}\nTotal Tickets: {totalTickets}";
            
            Debug.Log("Win screen shown - player disabled");
        }
    }
    
    public void ShowLoseScreen()
    {
        if (loseScreen != null && levelManager != null && bettingManager != null)
        {
            screenActive = true;
            loseScreen.SetActive(true);
            
            // COMPLETELY DISABLE PlayerController
            if (playerController != null)
            {
                playerController.enabled = false;
            }
            
            // Unlock cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            
            int currentMoney = bettingManager.GetCurrentMoney();
            int target = levelManager.GetTargetMoney();
            int level = levelManager.GetCurrentLevel();
            
            if (loseStatsText != null)
            {
                loseStatsText.text = $"Money: ${currentMoney} / ${target}\nLevel Reached: {level}";
            }
            
            Debug.Log("Lose screen shown - player disabled");
        }
    }
    
    void HideAllScreens()
    {
        screenActive = false;
        if (winScreen != null) winScreen.SetActive(false);
        if (loseScreen != null) loseScreen.SetActive(false);
    }
    
    void OnContinueClick()
    {
        Debug.Log("CONTINUE BUTTON CLICKED!");
        
        screenActive = false;
        HideAllScreens();
        
        // RE-ENABLE PlayerController
        if (playerController != null)
        {
            playerController.enabled = true;
            playerController.LockMovement(false);
            playerController.LockCamera(false);
        }
        
        // Keep cursor visible for walking around
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        Debug.Log("Continue clicked - player re-enabled");
    }
    
    void OnRestartClick()
    {
        Debug.Log("RESTART BUTTON CLICKED!");

        // Reset all run state NOW — level, money, charms, marks, etc.
        if (levelManager != null)
            levelManager.RestartRun();

        screenActive = false;
        HideAllScreens();

        if (playerController != null)
        {
            playerController.enabled = true;
            playerController.LockMovement(false);
            playerController.LockCamera(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Restart clicked - run reset and player re-enabled");
    }
}