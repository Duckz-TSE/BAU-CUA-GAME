using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RollButton : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI resultsText;

    private Button button;
    private DealerManager dealerManager;

    void Start()
    {
        button = GetComponent<Button>();
        dealerManager = FindObjectOfType<DealerManager>();

        button.onClick.AddListener(OnRollClick);

        if (resultsText != null)
            resultsText.text = "";
    }

    void OnRollClick()
    {
        if (dealerManager == null)
        {
            Debug.LogWarning("DealerManager not found — Roll_Button has nothing to signal.");
            return;
        }

        dealerManager.OnRevealPressed();
    }
}
