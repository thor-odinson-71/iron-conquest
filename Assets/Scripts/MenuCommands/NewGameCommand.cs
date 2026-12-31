using UnityEngine;
using UnityEngine.UI;
public class NewGameCommand : MonoBehaviour
{
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private Button newGameButton;
    void Awake()
    {
        if (newGameButton != null)
        {
            newGameButton.onClick.RemoveAllListeners();
            newGameButton.onClick.AddListener(NewGame);
        }
    }
    public void NewGame()
    {
        if (GameManager.Instance == null || !GameManager.Instance.CanUseMainMenu)
            return;

        if (modalRoot == null)
        {
            Debug.LogError("ModalRoot fehlt.");
            return;
        }

        PlayerSetupPanelUI setup = modalRoot.GetComponentInChildren<PlayerSetupPanelUI>(true);

        if (setup != null)
        {
            setup.Show(GameManager.Instance.Players);
        }
    }

}