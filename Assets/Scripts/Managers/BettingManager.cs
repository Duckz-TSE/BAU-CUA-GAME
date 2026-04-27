using UnityEngine;
using System.Collections.Generic;

public class BettingManager : MonoBehaviour
{
    [Header("Betting Settings")]
    [SerializeField] private int baseMaxMarks = 3;

    [Header("UI")]
    [SerializeField] private GameObject bettingUI;

    private int currentMoney = 0;
    private int marksUsed = 0;
    private Dictionary<DiceSystem.Symbol, int> currentBets = new Dictionary<DiceSystem.Symbol, int>();
    private DiceSystem diceSystem;

    void Start()
    {
        diceSystem = FindObjectOfType<DiceSystem>();
        InitializeBets();

        Debug.Log("Available marks: " + GetMaxMarks());

        if (bettingUI != null)
        {
            bettingUI.SetActive(true);
        }
    }

    void InitializeBets()
    {
        currentBets.Clear();
        foreach (DiceSystem.Symbol symbol in System.Enum.GetValues(typeof(DiceSystem.Symbol)))
        {
            currentBets[symbol] = 0;
        }
    }

    public bool CanPlaceBet()
    {
        int max = GetMaxMarks();
        if (marksUsed >= max)
        {
            Debug.Log("No marks left! Used: " + marksUsed + "/" + max);
            return false;
        }
        return true;
    }

    public bool PlaceBet(DiceSystem.Symbol symbol)
    {
        if (!CanPlaceBet())
            return false;

        marksUsed++;
        currentBets[symbol]++;

        Debug.Log("Mark placed on " + symbol + " (Marks on " + symbol + ": " + currentBets[symbol] + ")");
        Debug.Log("Marks left: " + (GetMaxMarks() - marksUsed));

        return true;
    }
    
    public void RemoveBet(DiceSystem.Symbol symbol)
    {
        if (currentBets[symbol] <= 0 || marksUsed <= 0) return;

        currentBets[symbol]--;
        marksUsed--;

        Debug.Log("Mark removed from " + symbol + ". Marks left: " + (GetMaxMarks() - marksUsed));
    }

    public void ResetMarks()
    {
        marksUsed = 0;
        InitializeBets(); // Clear bets for next turn
        Debug.Log("Marks reset! Available: " + GetMaxMarks());
    }
    
    public int GetCurrentMoney()
    {
        return currentMoney;
    }
    
    public void AddMoney(int amount)
    {
        currentMoney += amount;
        Debug.Log("Money added! Total: $" + currentMoney);
    }
    
    public Dictionary<DiceSystem.Symbol, int> GetCurrentBets()
    {
        return new Dictionary<DiceSystem.Symbol, int>(currentBets); // Return a copy
    }
    
    public void SetBettingActive(bool active)
    {
        // UI stays visible always; this just logs the betting phase state
        if (active)
        {
            Debug.Log("Betting phase active");
        }
        else
        {
            Debug.Log("Betting phase ended");
        }
    }

    public void ResetMoney(int amount)
    {
        currentMoney = amount;
        Debug.Log("Money reset to: $" + currentMoney);
    }

    public void AddMaxMarks(int amount)
    {
        baseMaxMarks += amount;
        Debug.Log($"Base max marks changed by {amount}. Base: {baseMaxMarks}, Total: {GetMaxMarks()}");
    }

    public void SetMaxMarks(int amount)
    {
        baseMaxMarks = Mathf.Max(1, amount);
        Debug.Log($"Base max marks set to: {baseMaxMarks}, Total: {GetMaxMarks()}");
    }

    public int GetMaxMarks()
    {
        int bonus = diceSystem != null ? diceSystem.GetTotalMarkerBonus() : 0;
        return baseMaxMarks + bonus;
    }
}