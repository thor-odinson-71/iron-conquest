using UnityEngine;
using UnityEngine.UI;
public class QuitCommand : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button quitButton;

    void Awake()
    {
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitButtonClicked);
        }   
    }
    void OnQuitButtonClicked()
    {
        if (GameManager.Instance == null || !GameManager.Instance.CanUseMainMenu)
            return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
