using UnityEngine;

// Added to a DrinkItem when it moves to the shelf.
public class ShelfCharmDisplay : MonoBehaviour
{
    private DiceSystem.Charm charm;
    private int refundAmount;
    private Renderer displayRenderer;
    private Color originalColor;
    private MaterialPropertyBlock propBlock;

    public void Setup(DiceSystem.Charm c, int refund)
    {
        charm         = c;
        refundAmount  = refund;
        displayRenderer = GetComponent<Renderer>() ?? GetComponentInChildren<Renderer>();
        propBlock     = new MaterialPropertyBlock();
        if (displayRenderer != null)
            originalColor = displayRenderer.sharedMaterial.color;
    }

    void OnMouseEnter()
    {
        if (!IsShelfActive()) return;
        SetTint(new Color(1f, 0.25f, 0.25f));   // red highlight

        string label = refundAmount > 0
            ? $"Sell — +{refundAmount} ticket{(refundAmount > 1 ? "s" : "")}"
            : $"Remove — {charm.name}";
        ShelfUIManager.Instance?.ShowHoverText(label);
    }

    void OnMouseExit()
    {
        SetTint(originalColor);
        ShelfUIManager.Instance?.HideHoverText();
    }

    void OnMouseDown()
    {
        if (!IsShelfActive()) return;

        SetTint(originalColor);
        ShelfUIManager.Instance?.HideHoverText();

        if (refundAmount > 0)
            FindObjectOfType<LevelManager>()?.AddTickets(refundAmount);

        FindObjectOfType<DiceSystem>()?.RemoveCharm(charm);
        // RemoveCharm → UnregisterCharm → MoveBackToBar (removes this component too)

        AudioManager.Instance?.PlayButtonClick();
    }

    void SetTint(Color c)
    {
        if (displayRenderer == null) return;
        displayRenderer.GetPropertyBlock(propBlock);
        propBlock.SetColor("_Color", c);
        displayRenderer.SetPropertyBlock(propBlock);
    }

    bool IsShelfActive()
    {
        PlayerController p = FindObjectOfType<PlayerController>();
        return p != null && p.IsLockedToShelf();
    }
}
