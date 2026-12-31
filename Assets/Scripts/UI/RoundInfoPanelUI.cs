using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoundInfoPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI armyInfoText;
    [SerializeField] private Button okButton;

    private Action onConfirmed;

    private void Awake()
    {
        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(Confirm);
        }
    }

    public void Show(Player player, string armyInfo, Action confirmCallback)
    {
        onConfirmed = confirmCallback;

        if (playerNameText != null)
        {
            playerNameText.text = player.displayName;
            playerNameText.color = player.color;
        }

        if (armyInfoText != null)
            armyInfoText.text = armyInfo;

        modalRoot.Show("RoundInfoPanel");
    }

    public void ConfirmForMenu()
    {
        if (GameHelper.IsAIPlayer())
            Confirm();
    }

    private void Confirm()
    {
        if (!gameObject.activeInHierarchy || onConfirmed == null)
            return;

        Action callback = onConfirmed;
        onConfirmed = null;
        modalRoot.HideAll();
        callback?.Invoke();
    }
}