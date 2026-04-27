using UnityEngine;
using UnityEngine.UI;

public class BarExitButton : MonoBehaviour
{
    private Button button;
    private PlayerController playerController;
    
    void Start()
    {
        button = GetComponent<Button>();
        playerController = FindObjectOfType<PlayerController>();
        
        button.onClick.AddListener(OnExitClick);
    }
    
    void OnExitClick()
    {
        if (playerController != null)
        {
            playerController.UnlockFromTable(); // Uses same unlock function
        }
    }
}