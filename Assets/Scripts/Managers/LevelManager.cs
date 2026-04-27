using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Level Settings")]
    [SerializeField] private int currentLevel = 1;
    [SerializeField] private int targetMoney = 200;
    [SerializeField] private int baseTurns = 5;
    [SerializeField] private int startingMoney = 0;
    
    [Header("Current State")]
    [SerializeField] private int turnsRemaining;
    [SerializeField] private int ticketsEarned = 0;

    private BettingManager bettingManager;
    private PlayerController playerController;
    private bool isLevelActive = false;
    private GameScreenManager screenManager;
    private bool skipLevelAvailable = false;
    private int lastWinBonusTickets = 0;

    // Cached Inspector defaults used when restarting a run
    private int startingLevel;
    private int startingTargetMoney;

    void Start()
    {
        bettingManager = FindObjectOfType<BettingManager>();
        playerController = FindObjectOfType<PlayerController>();
        screenManager = FindObjectOfType<GameScreenManager>();
        turnsRemaining = baseTurns;
        ticketsEarned = 5; // Start with 5 tickets

        startingLevel       = currentLevel;
        startingTargetMoney = targetMoney;
        
        Debug.Log("Level " + currentLevel + " - Target: $" + targetMoney + " - Turns: " + turnsRemaining);
        
        //remove for now StartLevel();
    }
    
    public void StartLevel()
    {
        isLevelActive = true;
        turnsRemaining = baseTurns;
        skipLevelAvailable = false;

        // Only wipe money on the very first level; levels 2+ carry money over
        if (currentLevel == 1 && bettingManager != null)
            bettingManager.ResetMoney(startingMoney);

        Debug.Log($"Level {currentLevel} Started! Target: ${targetMoney}");
    }
    
    public void UseTurn()
    {
        if (!isLevelActive)
        {
            Debug.Log("Level not active!");
            return;
        }

        turnsRemaining--;
        Debug.Log("Turn used. Turns remaining: " + turnsRemaining);

        if (turnsRemaining <= 0)
            isLevelActive = false;
    }

    public void AddTurns(int turns)
    {
        turnsRemaining += turns;
        isLevelActive = true;
        Debug.Log($"Added {turns} turns. Remaining: {turnsRemaining}");
    }
    
    public void CheckLevelComplete()
    {
        int currentMoney = bettingManager.GetCurrentMoney();
        
        if (currentMoney >= targetMoney)
        {
            LevelWin();
        }
        else
        {
            LevelLose();
        }
    }
    
    void LevelWin()
    {
        isLevelActive = false;

        // +1 for winning + 1 per unused turn
        lastWinBonusTickets = turnsRemaining;
        ticketsEarned += 1 + lastWinBonusTickets;
        skipLevelAvailable = true;

        Debug.Log($"=== LEVEL COMPLETE! === +1 win ticket +{lastWinBonusTickets} unused turn tickets");

        if (screenManager != null)
            screenManager.ShowWinScreen();

        if (playerController != null)
            playerController.UnlockFromTable();

        // Advance level counters (money stays)
        currentLevel++;
        targetMoney += 100;

        CharmShop.Instance?.OnRoundComplete();

        Debug.Log($"Next level ready: Level {currentLevel} - Target: ${targetMoney}");
    }
    
    void LevelLose()
    {
        isLevelActive = false;

        Debug.Log("=== LEVEL FAILED! ===");

        BettingButton[] buttons = FindObjectsOfType<BettingButton>();
        foreach (BettingButton btn in buttons)
            btn.ResetVisual();

        if (playerController != null)
            playerController.UnlockFromTable();

        // Show lose screen — RestartRun() is called when player clicks Restart
        if (screenManager != null)
            screenManager.ShowLoseScreen();
    }
    
    public void RestartRun()
    {
        currentLevel = startingLevel;
        targetMoney  = startingTargetMoney;
        ticketsEarned = 5;
        turnsRemaining = baseTurns;
        skipLevelAvailable = false;
        lastWinBonusTickets = 0;

        // Wipe all per-run state
        FindObjectOfType<DiceSystem>()?.ResetAllCharms();
        if (bettingManager != null)
        {
            bettingManager.SetMaxMarks(3);
            bettingManager.ResetMoney(startingMoney);
            bettingManager.ResetMarks();
        }

        CharmShop.Instance?.OnRunReset();

        Debug.Log("Run restarted. Ready for Level 1.");
    }
    
    public void SpendTickets(int amount)
    {
        ticketsEarned -= amount;
        Debug.Log($"Spent {amount} tickets. Remaining: {ticketsEarned}");
    }

    public void AddTickets(int amount)
    {
        ticketsEarned += amount;
        Debug.Log($"Added {amount} tickets. Total: {ticketsEarned}");
    }

    public int GetTurnsRemaining()
    {
        return turnsRemaining;
    }
    
    public int GetTargetMoney()
    {
        return targetMoney;
    }
    
    public bool IsLevelActive()
    {
        return isLevelActive;
    }
    
    public int GetCurrentLevel()
    {
        return currentLevel;
    }
    
    public int GetTickets()
    {
        return ticketsEarned;
    }

    public bool CanSkipLevel()
    {
        if (!skipLevelAvailable) return false;
        // Player must already have enough money to beat the level they'd be skipping
        if (bettingManager != null && bettingManager.GetCurrentMoney() < targetMoney)
            return false;
        return true;
    }

    public int GetLastWinBonusTickets() => lastWinBonusTickets;

    /// <summary>Advance one extra level (skip the current level entirely).</summary>
    public void ApplySkipLevel()
    {
        skipLevelAvailable = false;

        // Award tickets as if the skipped level was won with all turns intact
        lastWinBonusTickets = baseTurns;
        ticketsEarned += 1 + lastWinBonusTickets;

        currentLevel++;
        targetMoney += 100;
        Debug.Log($"Level skipped! +1 win +{lastWinBonusTickets} turn tickets. Now at Level {currentLevel} - Target: ${targetMoney}");
    }
}