using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShelfUIManager : MonoBehaviour
{
    public static ShelfUIManager Instance;

    [Header("UI")]
    [SerializeField] private GameObject shelfUI;
    [SerializeField] private Button leaveButton;
    [SerializeField] private TextMeshProUGUI hoverText;   // shows "Sell for X tickets" on hover

    void Awake() => Instance = this;

    void Start()
    {
        leaveButton?.onClick.AddListener(OnLeaveClicked);
        SetShelfActive(false);
    }

    public void SetShelfActive(bool active)
    {
        if (shelfUI != null) shelfUI.SetActive(active);
        if (!active) HideHoverText();
    }

    public void ShowHoverText(string text)
    {
        if (hoverText == null) return;
        hoverText.gameObject.SetActive(true);
        hoverText.text = text;
    }

    public void HideHoverText()
    {
        if (hoverText != null) hoverText.gameObject.SetActive(false);
    }

    public void RefreshCharmList() { }   // kept so ShelfManager compiles

    void OnLeaveClicked()
    {
        FindObjectOfType<PlayerController>()?.UnlockFromShelf();
        AudioManager.Instance?.PlayButtonClick();
    }
}
