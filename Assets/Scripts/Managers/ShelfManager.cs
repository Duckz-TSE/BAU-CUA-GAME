using UnityEngine;
using System.Collections.Generic;

public class ShelfManager : MonoBehaviour
{
    public static ShelfManager Instance;

    [Header("Shelf Slots")]
    [Tooltip("Child Transforms on the shelf — one per max charm slot")]
    [SerializeField] private Transform[] slots;

    [Header("Settings")]
    [SerializeField] private int refundPercent = 50;

    // charm → (DrinkItem, slotIndex)
    private Dictionary<DiceSystem.Charm, (DrinkItem item, int slot)> registry
        = new Dictionary<DiceSystem.Charm, (DrinkItem, int)>();

    void Awake() => Instance = this;

    public bool RegisterCharm(DiceSystem.Charm charm, DrinkItem item)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            bool slotFree = true;
            foreach (var v in registry.Values)
                if (v.slot == i) { slotFree = false; break; }

            if (slotFree)
            {
                registry[charm] = (item, i);
                item.MoveToShelf(slots[i], i);

                // Attach hover/click handler to the shelf object
                ShelfCharmDisplay display = item.gameObject.AddComponent<ShelfCharmDisplay>();
                display.Setup(charm, GetRefundAmount(charm.ticketCost));

                return true;
            }
        }
        return false;
    }

    public void UnregisterCharm(DiceSystem.Charm charm)
    {
        if (registry.TryGetValue(charm, out var entry))
        {
            ShelfCharmDisplay display = entry.item.GetComponent<ShelfCharmDisplay>();
            if (display != null) Destroy(display);

            // Reset purchase state so CharmShop can re-roll it, then hide until restocked
            entry.item.ResetPurchase();
            entry.item.gameObject.SetActive(false);
            registry.Remove(charm);
        }
    }

    // Called on full run reset
    public void Refresh()
    {
        foreach (var entry in registry.Values)
            entry.item.MoveBackToBar();
        registry.Clear();
        ShelfUIManager.Instance?.RefreshCharmList();
    }

    public int GetRefundAmount(int ticketCost)
        => Mathf.FloorToInt(ticketCost * refundPercent / 100f);
}
