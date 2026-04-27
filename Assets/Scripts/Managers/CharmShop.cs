using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class CharmShop : MonoBehaviour
{
    public static CharmShop Instance { get; private set; }

    [Header("All 28 DrinkItems — drag every charm here")]
    [SerializeField] private DrinkItem[] allCharms;

    [Header("3 display positions on the bar counter")]
    [SerializeField] private Transform[] displaySlots;

    // Cost tiers as % of round goal: 1%, 10%, 30%, 50%, 70%, 150%, then doubles each time
    private static readonly float[] PaidCostTiers = { 0.01f, 0.10f, 0.30f, 0.50f, 0.70f, 1.50f };

    private int freeRerollsRemaining = 1;
    private int paidRerollCount      = 0;

    private LevelManager   levelManager;
    private BettingManager bettingManager;
    private DrinkItem[]    currentDisplay = new DrinkItem[3];

    void Awake() => Instance = this;

    void Start()
    {
        levelManager   = FindObjectOfType<LevelManager>();
        bettingManager = FindObjectOfType<BettingManager>();

        foreach (var charm in allCharms)
            if (charm != null) charm.gameObject.SetActive(false);

        Refresh();
    }

    public void Refresh()
    {
        foreach (var item in currentDisplay)
            if (item != null && !item.IsPurchased()) item.gameObject.SetActive(false);

        var available = allCharms.Where(c => c != null && !c.IsPurchased()).ToList();
        currentDisplay = PickByRarity(available, displaySlots.Length);

        for (int i = 0; i < currentDisplay.Length; i++)
        {
            if (currentDisplay[i] == null) continue;
            currentDisplay[i].transform.SetPositionAndRotation(
                displaySlots[i].position,
                displaySlots[i].rotation
            );
            currentDisplay[i].gameObject.SetActive(true);
        }

        BarUIManager.Instance?.UpdateRerollDisplay(freeRerollsRemaining);
        BarUIManager.Instance?.UpdatePaidRerollDisplay(GetNextPaidRerollCost());
    }

    // ── Free reroll ──────────────────────────────────────────────────────────
    public void TryReroll()
    {
        if (freeRerollsRemaining <= 0)
        {
            BarUIManager.Instance?.ShowFeedback("No free rerolls left!");
            return;
        }
        freeRerollsRemaining--;
        AudioManager.Instance?.PlayBuyDrink();
        Refresh();
    }

    // ── Paid reroll ──────────────────────────────────────────────────────────
    public void TryPaidReroll()
    {
        int cost = GetNextPaidRerollCost();
        if (bettingManager == null || bettingManager.GetCurrentMoney() < cost)
        {
            BarUIManager.Instance?.ShowFeedback($"Need ${cost} to reroll!");
            AudioManager.Instance?.PlayDeny();
            return;
        }
        bettingManager.AddMoney(-cost);
        paidRerollCount++;
        AudioManager.Instance?.PlayBuyDrink();
        Refresh();
    }

    public int GetNextPaidRerollCost()
    {
        if (levelManager == null) return 0;
        int   goal = levelManager.GetTargetMoney();
        float pct;
        if (paidRerollCount < PaidCostTiers.Length)
            pct = PaidCostTiers[paidRerollCount];
        else
            pct = PaidCostTiers[PaidCostTiers.Length - 1]
                  * Mathf.Pow(2f, paidRerollCount - (PaidCostTiers.Length - 1));

        return Mathf.Max(1, Mathf.RoundToInt(goal * pct));
    }

    // ── Round / run hooks ────────────────────────────────────────────────────
    public void OnRoundComplete()
    {
        freeRerollsRemaining = 1;
        paidRerollCount      = 0;
        Refresh();
    }

    public void OnRunReset()
    {
        foreach (var charm in allCharms)
            if (charm != null) charm.ResetPurchase();

        freeRerollsRemaining = 1;
        paidRerollCount      = 0;
        Refresh();
    }

    // ── Cheat menu helpers ───────────────────────────────────────────────────
    public void AddRerolls(int amount)
    {
        freeRerollsRemaining += amount;
        BarUIManager.Instance?.UpdateRerollDisplay(freeRerollsRemaining);
    }

    public int GetRerollsRemaining() => freeRerollsRemaining;

    // ── Internal ─────────────────────────────────────────────────────────────
    DrinkItem[] PickByRarity(List<DrinkItem> pool, int count)
    {
        var result    = new List<DrinkItem>();
        var remaining = new List<DrinkItem>(pool);

        for (int i = 0; i < count && remaining.Count > 0; i++)
        {
            float total      = remaining.Sum(c => RarityWeight(c.GetRarity()));
            float roll       = Random.Range(0f, total);
            float cumulative = 0f;

            foreach (var charm in remaining)
            {
                cumulative += RarityWeight(charm.GetRarity());
                if (roll <= cumulative)
                {
                    result.Add(charm);
                    remaining.Remove(charm);
                    break;
                }
            }
        }

        while (result.Count < count) result.Add(null);
        return result.ToArray();
    }

    float RarityWeight(DrinkItem.Rarity rarity)
    {
        switch (rarity)
        {
            case DrinkItem.Rarity.Common:    return 50f;
            case DrinkItem.Rarity.Uncommon:  return 25f;
            case DrinkItem.Rarity.Rare:      return 15f;
            case DrinkItem.Rarity.Legendary: return 10f;
            default:                         return 50f;
        }
    }
}
