using UnityEngine;

public class DrinkItem : MonoBehaviour
{
    public enum Rarity { Common, Uncommon, Rare, Legendary }

    [Header("Drink Info")]
    [SerializeField] private string drinkName;
    [SerializeField] private string description;
    [SerializeField] private int ticketCost;
    [SerializeField] private Rarity rarity = Rarity.Common;

    [Header("Upgrade Effect")]
    [SerializeField] private UpgradeType upgradeType;
    [SerializeField] private DiceSystem.Symbol targetSymbol;
    [SerializeField] private float bonusChance;
    [SerializeField] private int rollsRemaining = -1;
    [SerializeField] private int targetDiceIndex = -1;
    [SerializeField] private int bonusSlots = 1;

    [Header("Trigger")]
    [SerializeField] private DiceSystem.TriggerType triggerType      = DiceSystem.TriggerType.Rolls;
    [SerializeField] private float                  triggerChance    = 0.1f;
    [SerializeField] private int                    triggerCount     = -1;
    [SerializeField] private int                    bonusTurns       = 0;
    [SerializeField] private int                    bonusPayout      = 0;
    [SerializeField] private float                  payoutMultiplier = 2f;
    [SerializeField] private bool                   freezesOthers    = false;

    [Header("Payout Modifier")]
    [SerializeField] private DiceSystem.PayoutModType payoutModType = DiceSystem.PayoutModType.None;
    [SerializeField] private float                    percentBonus  = 0.15f;

    [Header("Marker Boost")]
    [SerializeField] private int   markerBonus         = 1;
    [SerializeField] private float allWeightMultiplier = 1f;
    [SerializeField] private int   slotPenalty         = 0;
    
    [Header("Visual Feedback")]
    [SerializeField] private float hoverBrightness = 1.5f; // Multiply color brightness on hover
    [SerializeField] private float purchasedSaturation = 0.3f; // Reduce saturation when bought
    
    private Renderer drinkRenderer;
    private Material drinkMaterial;
    private Color originalColor;
    private bool isPurchased = false;

    // Shelf state
    private Transform originalParent;
    private Vector3    originalPosition;
    private Quaternion originalRotation;
    private Vector3    originalScale;
    
    public enum UpgradeType
    {
        SymbolBoost,
        ExtraCharmSlot,
        PayoutMod,
        MarkerBoost,
    }
    
    void Start()
    {
        drinkRenderer = GetComponent<Renderer>() ?? GetComponentInChildren<Renderer>();
        if (drinkRenderer == null) { Debug.LogWarning($"[DrinkItem] No Renderer found on {gameObject.name}"); return; }
        drinkMaterial = drinkRenderer.material;
        originalColor = drinkMaterial.color;

        originalParent   = transform.parent;
        originalPosition = transform.position;
        originalRotation = transform.rotation;
        originalScale    = transform.localScale;
    }
    
    void OnMouseEnter()
    {
        PlayerController playerController = FindObjectOfType<PlayerController>();
        if (playerController == null || !playerController.IsLockedToBar())
            return;

        if (!isPurchased)
            drinkMaterial.color = originalColor * hoverBrightness;

        BarUIManager.Instance?.ShowTooltip(drinkName, GetTooltipDescription(), ticketCost, originalColor, rarity);
    }

    string GetTooltipDescription()
    {
        string line1 = GetEffectLine();
        string line2 = GetDurationLine();
        return $"{line1}\n{line2}";
    }

    string GetEffectLine()
    {
        if (freezesOthers) return "All charms never expire";

        switch (upgradeType)
        {
            case UpgradeType.SymbolBoost:
                string dice = targetDiceIndex < 0 ? "All dice" : $"Die {targetDiceIndex + 1}";
                return $"{dice} • +{bonusChance * 100:0}% {targetSymbol}";

            case UpgradeType.ExtraCharmSlot:
                return $"+{bonusSlots + 1} charm slot{(bonusSlots + 1 > 1 ? "s" : "")}";

            case UpgradeType.MarkerBoost:
                string markerLine = $"+{markerBonus} max marker{(markerBonus > 1 ? "s" : "")}";
                if (slotPenalty > 0)
                    markerLine += $"\n-{slotPenalty} charm slot{(slotPenalty > 1 ? "s" : "")}";
                return markerLine;

            case UpgradeType.PayoutMod:
                switch (payoutModType)
                {
                    case DiceSystem.PayoutModType.FlatPerSymbolHit: return $"+${bonusPayout} per {targetSymbol} die";
                    case DiceSystem.PayoutModType.FlatOnWin:        return $"+${bonusPayout} on any win";
                    case DiceSystem.PayoutModType.MatchingDice2:    return $"+${bonusPayout} when 2 dice match";
                    case DiceSystem.PayoutModType.MatchingDice3:    return $"+${bonusPayout} when all 3 dice match";
                    case DiceSystem.PayoutModType.OddMarkers:       return $"+${bonusPayout} when odd markers win";
                    case DiceSystem.PayoutModType.EvenMarkers:      return $"+${bonusPayout} when even markers win";
                    case DiceSystem.PayoutModType.StackedMarkers:   return $"+${bonusPayout} per stacked marker";
                    case DiceSystem.PayoutModType.ConsecutiveWin:   return $"+{percentBonus * 100:0}% per win streak";
                }
                break;
        }

        switch (triggerType)
        {
            case DiceSystem.TriggerType.OnUse:         return $"+{bonusTurns} turn{(bonusTurns > 1 ? "s" : "")} on purchase";
            case DiceSystem.TriggerType.OnLastTurn:    return $"+{bonusTurns} turn when turns hit 0";
            case DiceSystem.TriggerType.OnZeroPayout:  return $"Next roll x{payoutMultiplier:0} on zero payout";
            case DiceSystem.TriggerType.OnPerfectRoll: return $"+${bonusPayout} on perfect roll";
            case DiceSystem.TriggerType.OnChance:      return $"+{bonusTurns} turn ({triggerChance * 100:0}% / roll)";
        }

        if (freezesOthers) return "All charms never expire";
        return "";
    }

    string GetDurationLine()
    {
        if (triggerType == DiceSystem.TriggerType.OnUse) return "One-time use";
        if (rollsRemaining == 1) return "One-time use";

        string trigger = "";
        switch (triggerType)
        {
            case DiceSystem.TriggerType.OnLastTurn:    trigger = "On last turn"; break;
            case DiceSystem.TriggerType.OnZeroPayout:  trigger = "On zero payout"; break;
            case DiceSystem.TriggerType.OnPerfectRoll: trigger = "On perfect roll"; break;
            case DiceSystem.TriggerType.OnChance:      trigger = "Per roll"; break;
        }

        string uses = triggerCount > 0
            ? $"{triggerCount} use{(triggerCount > 1 ? "s" : "")}"
            : rollsRemaining == -1 ? "Permanent" : $"{rollsRemaining} rolls";

        return string.IsNullOrEmpty(trigger) ? uses : $"{trigger} • {uses}";
    }

    void OnMouseExit()
    {
        if (!isPurchased)
            drinkMaterial.color = originalColor;
        else
            drinkMaterial.color = DesaturateColor(originalColor, purchasedSaturation);

        BarUIManager.Instance?.HideTooltip();
    }
    
    void OnMouseDown()
    {
        // Check if player is locked to bar
        PlayerController playerController = FindObjectOfType<PlayerController>();
        if (playerController == null || !playerController.IsLockedToBar())
        {
            Debug.Log("Must be at the bar to purchase drinks!");
            return;
        }
    
        if (isPurchased)
        {
            Debug.Log("Already purchased!");
            return;
        }
    
        LevelManager levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null) return;
    
        DiceSystem diceSystem = FindObjectOfType<DiceSystem>();

        bool needsSlot = triggerType != DiceSystem.TriggerType.OnUse;
        if (needsSlot && diceSystem != null && !diceSystem.CanAddCharm())
        {
            BarUIManager.Instance?.ShowFeedback("Charm slots full!");
            AudioManager.Instance?.PlayDeny();
            return;
        }

        if (levelManager.GetTickets() >= ticketCost)
        {
            levelManager.SpendTickets(ticketCost);
            ApplyUpgrade();
            AudioManager.Instance?.PlayBuyDrink();
            isPurchased = true;

            Color desaturated = DesaturateColor(originalColor, purchasedSaturation);
            drinkMaterial.color = desaturated;

            Debug.Log($"Purchased: {drinkName}!");
        }
        else
        {
            BarUIManager.Instance?.ShowFeedback("Not enough tickets!");
            AudioManager.Instance?.PlayDeny();
            Debug.Log("Not enough tickets!");
        }
    }
    
    Color DesaturateColor(Color color, float saturation)
    {
        // Mix with grey to keep color tint
        Color grey = new Color(0.5f, 0.5f, 0.5f);
        return Color.Lerp(color, grey, 0.7f); // 70% grey, 30% original color
    }
    
    void ApplyUpgrade()
    {
        DiceSystem diceSystem = FindObjectOfType<DiceSystem>();
        if (diceSystem == null) { Debug.LogError("DiceSystem not found!"); return; }

        // OnUse: fires immediately, never occupies a charm slot
        if (triggerType == DiceSystem.TriggerType.OnUse)
        {
            LevelManager lm = FindObjectOfType<LevelManager>();
            if (lm != null && bonusTurns > 0) lm.AddTurns(bonusTurns);
            Debug.Log($"[Charm] {drinkName}: OnUse — +{bonusTurns} turn(s)");
            return;
        }

        // ExtraCharmSlot: gives bonusSlots+1 (the +1 compensates for the slot it occupies itself)
        if (upgradeType == UpgradeType.ExtraCharmSlot)
        {
            diceSystem.AddCharmSlots(bonusSlots + 1);
            var slotCharm = new DiceSystem.Charm(drinkName, targetSymbol, 0f, null, -1)
            {
                ticketCost  = ticketCost,
                isExtraSlot = true,
            };
            diceSystem.AddCharm(slotCharm);
            ShelfManager.Instance?.RegisterCharm(slotCharm, this);
            Debug.Log($"[Charm] {drinkName}: +{bonusSlots + 1} slot(s) (includes self-compensation)");
            return;
        }

        // All other charms: build and register
        System.Collections.Generic.List<int> targetDice = null;
        if (targetDiceIndex >= 0)
            targetDice = new System.Collections.Generic.List<int> { targetDiceIndex };

        var charm = new DiceSystem.Charm(drinkName, targetSymbol, bonusChance, targetDice, rollsRemaining)
        {
            triggerType         = triggerType,
            triggerChance       = triggerChance,
            triggerCount        = triggerCount,
            bonusTurns          = bonusTurns,
            bonusPayout         = bonusPayout,
            payoutMultiplier    = payoutMultiplier,
            freezesOthers       = freezesOthers,
            payoutModType       = payoutModType,
            percentBonus        = percentBonus,
            markerBonus         = upgradeType == UpgradeType.MarkerBoost ? markerBonus : 0,
            allWeightMultiplier = upgradeType == UpgradeType.MarkerBoost ? allWeightMultiplier : 1f,
            slotPenalty         = upgradeType == UpgradeType.MarkerBoost ? slotPenalty : 0,
            ticketCost          = ticketCost,
        };
        diceSystem.AddCharm(charm);
        ShelfManager.Instance?.RegisterCharm(charm, this);
    }
    
    public bool IsPurchased() => isPurchased;
    public Rarity GetRarity() => rarity;

    // Called by ShelfManager — moves object to a shelf slot and attaches ShelfCharmDisplay
    public void MoveToShelf(Transform slot, int slotIndex)
    {
        transform.position   = slot.position;
        transform.rotation   = slot.rotation;
        transform.localScale = originalScale;
    }

    // Called when sold from shelf — returns to original bar position
    public void MoveBackToBar()
    {
        transform.position   = originalPosition;
        transform.rotation   = originalRotation;
        transform.localScale = originalScale;
        ResetPurchase();
    }

    public void ResetPurchase()
    {
        isPurchased = false;
        if (drinkMaterial != null)
            drinkMaterial.color = originalColor;
    }
}