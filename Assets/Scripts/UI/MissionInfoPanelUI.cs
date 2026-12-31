using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionInfoPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI missionInfoText;
    [SerializeField] private Button okButton;

    private void Awake()
    {
        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(Confirm);
        }
    }

    public void Show(Player player, string missionInfo)
    {
        if (playerNameText != null)
        {
            playerNameText.text = player.displayName;
            playerNameText.color = player.color;
        }

        if (missionInfoText != null)
            missionInfoText.text = missionInfo;

        modalRoot.Show("MissionPanel");
    }

    private void Confirm()
    {
        if (!gameObject.activeInHierarchy)
            return;

        modalRoot.HideAll();
    }
}