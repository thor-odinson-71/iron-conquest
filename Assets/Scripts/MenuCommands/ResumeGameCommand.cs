using UnityEngine;
using UnityEngine.UI;

public class MenuCommands : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button backButton;

    private void Awake()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackButtonClicked);
        }
    }

    private void OnBackButtonClicked()
    {
        GameManager.Instance?.ResumeGame();
    }
}
