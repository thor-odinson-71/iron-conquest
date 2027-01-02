using System;
using IronConquest.Localization;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BonusCardRewardPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private Button closeButton;
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI territoryNameText;

    private Action onClosed;
    private Coroutine autoCloseRoutine;
    private bool isClosing;

    private void Awake()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Hide);
        }
    }

    public void Show(BonusCard card, Action closedCallback = null, float autoCloseSeconds = 0f)
    {
        if (card == null)
            return;

        onClosed = closedCallback;
        isClosing = false;

        if (autoCloseRoutine != null)
        {
            StopCoroutine(autoCloseRoutine);
            autoCloseRoutine = null;
        }

        modalRoot.Show("BonusCardRewardPanel");

        if (territoryNameText != null)
            territoryNameText.text = card.type == BonusCardType.Wildcard ? GameText.Get("Card.Wild") : GameText.Territory(card.territoryId, card.territoryName);

        if (icon != null && GameManager.Instance.bonusCardIconLookup.TryGetValue(card.type, out Sprite sprite))
            icon.sprite = sprite;

        if (autoCloseSeconds > 0f)
            autoCloseRoutine = StartCoroutine(AutoClose(autoCloseSeconds));
    }

    private IEnumerator AutoClose(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        Hide();
    }

    public void Hide()
    {
        if (isClosing)
            return;

        isClosing = true;

        if (autoCloseRoutine != null)
        {
            StopCoroutine(autoCloseRoutine);
            autoCloseRoutine = null;
        }

        modalRoot.HideAll();

        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }
}