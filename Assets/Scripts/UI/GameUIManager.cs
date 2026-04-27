using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GameUIManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI moneyText;
    [SerializeField] private TextMeshProUGUI turnsText;
    [SerializeField] private TextMeshProUGUI targetText;
    [SerializeField] private TextMeshProUGUI charmsText; // NEW
    [SerializeField] private TextMeshProUGUI interactPromptText;

    
    private BettingManager bettingManager;
    private LevelManager levelManager;
    private DiceSystem diceSystem; // NEW
    private PlayerController playerController;
    
    void Start()
    {
        bettingManager = FindObjectOfType<BettingManager>();
        levelManager = FindObjectOfType<LevelManager>();
        diceSystem = FindObjectOfType<DiceSystem>(); // NEW
        playerController = FindObjectOfType<PlayerController>();
    }
    
    void Update()
    {
        UpdateUI();
    }
    
    void UpdateUI()
    {
        if (bettingManager != null && moneyText != null)
        {
            moneyText.text = "Money: $" + bettingManager.GetCurrentMoney();
        }
        
        if (levelManager != null)
        {
            if (turnsText != null)
            {
                turnsText.text = "Turns: " + levelManager.GetTurnsRemaining();
            }
            
            if (targetText != null)
            {
                targetText.text = "Target: $" + levelManager.GetTargetMoney();
            }
        }
        
        // NEW: Display active charms
        if (diceSystem != null && charmsText != null)
        {
            UpdateCharmsDisplay();
        }

        UpdateInteractPrompt();
    }
    
    void UpdateInteractPrompt()
    {
        if (interactPromptText == null || playerController == null) return;

        if (playerController.GetCanInteract())
        {
            interactPromptText.gameObject.SetActive(true);
            interactPromptText.text = playerController.GetInteractText();
        }
        else
        {
            interactPromptText.gameObject.SetActive(false);
        }
    }

    void UpdateCharmsDisplay()
    {
        if (diceSystem.activeCharms.Count == 0)
        {
            charmsText.text = "";
            return;
        }
        
        int streak = diceSystem.GetConsecutiveWins();
        string charmsList = "Active Charms:\n";
        foreach (var charm in diceSystem.activeCharms)
            charmsList += $"• {charm.name} — {charm.GetShortDescription(streak)}\n";

        charmsText.text = charmsList;
    }
}