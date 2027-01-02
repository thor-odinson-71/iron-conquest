using System;
using IronConquest.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class WinAndLostPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private TextMeshProUGUI headlineText;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private Button okButton;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite wonBackground;
    [SerializeField] private Sprite lostBackground;

    private Action onConfirmed;
    private bool revealLayout;
    private bool oldAutoSize;
    private float oldMin, oldMax, oldFontSize;

    private void Awake()
    {
        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(Confirm);
        }

    }

    public void Show(Player player, string info, Action confirmCallback = null)
    {
        if (player == null)
            return;

        RestoreInfoLayout();
        onConfirmed = confirmCallback;

        bool hasWon = player.HasState(PlayerState.Won);
        bool isDefeated = player.HasState(PlayerState.Defeated);

        if (headlineText != null)
        {
            if (hasWon)
                headlineText.text = GameText.Get("Panel.Won");
            else if (isDefeated)
                headlineText.text = GameText.Get("Panel.Lost");
            else
                headlineText.text = GameText.Get("Panel.Status");
        }

        if (backgroundImage != null)
        {
            if (hasWon && wonBackground != null)
                backgroundImage.sprite = wonBackground;
            else if (isDefeated && lostBackground != null)
                backgroundImage.sprite = lostBackground;
        }

        if (playerNameText != null)
        {
            playerNameText.text = player.displayName;
            playerNameText.color = player.color;
        }

        if (infoText != null)
            infoText.text = info;

        modalRoot.Show("LoseAndWinPanel");
    }

    public void ShowOpponents(string reveal, Action confirmCallback)
    {
        RestoreInfoLayout();
        onConfirmed = confirmCallback;
        if (headlineText != null) headlineText.text = GameText.Get("Panel.Opponents");
        if (playerNameText != null) playerNameText.text = "";
        if (infoText != null)
        {
            revealLayout = true;
            oldAutoSize = infoText.enableAutoSizing;
            oldMin = infoText.fontSizeMin;
            oldMax = infoText.fontSizeMax;
            oldFontSize = infoText.fontSize;
            infoText.fontSizeMin = 14;
            infoText.fontSizeMax = 30;
            infoText.enableAutoSizing = true;
            infoText.text = reveal;
        }
        modalRoot.Show("LoseAndWinPanel");
    }

    private void RestoreInfoLayout()
    {
        if (!revealLayout || infoText == null) return;
        infoText.enableAutoSizing = oldAutoSize;
        infoText.fontSizeMin = oldMin;
        infoText.fontSizeMax = oldMax;
        infoText.fontSize = oldFontSize;
        revealLayout = false;
    }

    private void Confirm()
    {
        modalRoot.HideAll();

        Action callback = onConfirmed;
        onConfirmed = null;

        callback?.Invoke();
    }
}