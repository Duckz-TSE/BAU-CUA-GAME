using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BarUIManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject barUI;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private TextMeshProUGUI ticketsText;
    [SerializeField] private TextMeshProUGUI charmSlotsText;

    [Header("Charm Tooltip")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private TextMeshProUGUI tooltipNameText;
    [SerializeField] private TextMeshProUGUI tooltipRarityText;
    [SerializeField] private TextMeshProUGUI tooltipDescriptionText;
    [SerializeField] private TextMeshProUGUI tooltipCostText;

    [Header("Reroll Buttons")]
    [SerializeField] private TextMeshProUGUI rerollText;
    [SerializeField] private TextMeshProUGUI paidRerollText;

    private BettingManager bettingManager;

    [Header("Dialogue")]
    [SerializeField] private string greetingText = "Welcome to the bar! What drinks would you like today?";

    private LevelManager levelManager;
    private DiceSystem   diceSystem;

    public static BarUIManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        levelManager   = FindObjectOfType<LevelManager>();
        diceSystem     = FindObjectOfType<DiceSystem>();
        bettingManager = FindObjectOfType<BettingManager>();

        if (barUI != null)
            barUI.SetActive(false);

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    void Update()
    {
        UpdateTicketsDisplay();
        UpdateCharmSlotsDisplay();
        UpdatePaidRerollColor();
    }

    public void SetBarActive(bool active)
    {
        if (barUI != null)
            barUI.SetActive(active);

        if (!active && tooltipPanel != null)
            tooltipPanel.SetActive(false);

        if (active)
        {
            if (dialogueText != null)
                dialogueText.text = greetingText;
            Debug.Log("Bar UI activated");
        }
        else
        {
            Debug.Log("Bar UI deactivated");
        }
    }

    public void ShowTooltip(string charmName, string description, int cost, Color charmColor, DrinkItem.Rarity rarity)
    {
        if (tooltipPanel == null) return;

        if (tooltipNameText != null)
        {
            tooltipNameText.text  = charmName;
            tooltipNameText.color = charmColor;
        }

        if (tooltipRarityText != null)
        {
            tooltipRarityText.text  = rarity.ToString();
            tooltipRarityText.color = GetRarityColor(rarity);
        }

        if (tooltipDescriptionText != null)
            tooltipDescriptionText.text = description;

        if (tooltipCostText != null)
        {
            tooltipCostText.text  = $"{cost} Tickets";
            tooltipCostText.color = new Color(0.2f, 0.85f, 0.2f);
        }

        tooltipPanel.SetActive(true);
    }

    Color GetRarityColor(DrinkItem.Rarity rarity)
    {
        switch (rarity)
        {
            case DrinkItem.Rarity.Common:    return new Color(0.75f, 0.75f, 0.75f); // grey
            case DrinkItem.Rarity.Uncommon:  return new Color(0.25f, 0.85f, 0.25f); // green
            case DrinkItem.Rarity.Rare:      return new Color(0.35f, 0.55f, 1.00f); // blue
            case DrinkItem.Rarity.Legendary: return new Color(1.00f, 0.75f, 0.10f); // gold
            default:                         return Color.white;
        }
    }

    public void HideTooltip()
    {
        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    public void ShowFeedback(string message, float duration = 2f)
    {
        if (dialogueText != null)
            StartCoroutine(FeedbackRoutine(message, duration));
    }

    IEnumerator FeedbackRoutine(string message, float duration)
    {
        dialogueText.text = message;
        yield return new WaitForSeconds(duration);
        dialogueText.text = greetingText;
    }

    void UpdateTicketsDisplay()
    {
        if (ticketsText != null && levelManager != null && barUI != null && barUI.activeSelf)
            ticketsText.text = "Tickets: " + levelManager.GetTickets();
    }

    void UpdateCharmSlotsDisplay()
    {
        if (charmSlotsText != null && diceSystem != null && barUI != null && barUI.activeSelf)
            charmSlotsText.text = $"Charms: {diceSystem.GetCharmCount()}/{diceSystem.GetMaxCharmSlots()}";
    }

    public void UpdateRerollDisplay(int remaining)
    {
        if (rerollText == null) return;
        rerollText.text = remaining > 0 ? "Reroll (Free)" : "No Rerolls Left";
    }

    // Wire to free reroll button OnClick
    public void OnRerollButtonClicked()
    {
        CharmShop.Instance?.TryReroll();
    }

    // Wire to paid reroll button OnClick
    public void OnPaidRerollButtonClicked()
    {
        CharmShop.Instance?.TryPaidReroll();
    }

    public void UpdatePaidRerollDisplay(int cost)
    {
        if (paidRerollText == null) return;
        paidRerollText.text = $"Reroll  ${cost}";
    }

    // Tints the paid reroll text red when player can't afford it
    void UpdatePaidRerollColor()
    {
        if (paidRerollText == null || bettingManager == null || barUI == null || !barUI.activeSelf) return;
        int cost = CharmShop.Instance != null ? CharmShop.Instance.GetNextPaidRerollCost() : 0;
        bool canAfford = bettingManager.GetCurrentMoney() >= cost;
        paidRerollText.color = canAfford ? new Color(0.2f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.35f);
    }
}