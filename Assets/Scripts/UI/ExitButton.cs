using UnityEngine;
using UnityEngine.UI;

public class ExitButton : MonoBehaviour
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
            playerController.UnlockFromTable();
        }
    }
}