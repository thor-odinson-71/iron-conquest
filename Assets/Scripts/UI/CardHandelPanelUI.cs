using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class CardHandelPanelUI : MonoBehaviour
{
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private Button okButton;
    [SerializeField] private Button cancelButton;

    [SerializeField] private RectTransform cardContainer;
    [SerializeField] private BonusCardUI cardPrefab;
    [SerializeField] private float cardSpacing = 2f;

    private Player currentPlayer;
    private System.Action<List<BonusCard>> onConfirm;

    private List<BonusCardUI> cardUIs = new();
    private void Awake()
    {
        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(OnOkButtonClicked);
        }
        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveAllListeners();
            cancelButton.onClick.AddListener(OnCancelButtonClicked);
        }
    }
    public void Show(Player player, System.Action<List<BonusCard>> confirmCallback)
    {
        currentPlayer = player;
        onConfirm = confirmCallback;

        modalRoot.Show("CardHandPanel");
        // okButton.interactable = GameManager.Instance.HasGameState(GameState.AllocatingArmies | GameState.PlacingArmies);
        BuildCardUI();
    }
    private void BuildCardUI()
    {
        // alte Karten löschen
        foreach (Transform child in cardContainer)
        {
            Destroy(child.gameObject);
        }

        cardUIs.Clear();

        foreach (var card in currentPlayer.bonusCards)
        {
            BonusCardUI instance = Instantiate(cardPrefab, cardContainer);

            instance.Setup(card, GameManager.Instance.bonusCardIconLookup);

            Button btn = instance.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    instance.ToggleSelected();
                    UpdateSelectionState(instance);
                });
            }

            cardUIs.Add(instance);
        }

        UpdateCardLayout(cardUIs.Count);
        UpdateSelectionState();
    }
    private void UpdateCardLayout(int cardCount)
    {
        if (cardCount == 0)
            return;

        float containerWidth = cardContainer.rect.width - 60;

        float totalSpacing = cardSpacing * (cardCount - 1);

        float availableWidth = containerWidth - totalSpacing;

        float targetWidth = availableWidth / cardCount;

        float defaultWidth = 120f;
        float defaultHeight = 180f;

        float scale = Mathf.Min(1f, targetWidth / defaultWidth);

        float finalWidth = defaultWidth * scale;
        float finalHeight = defaultHeight * scale;

        foreach (Transform child in cardContainer)
        {
            RectTransform rect = child as RectTransform;

            if (rect == null)
                continue;

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, finalWidth);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, finalHeight);
        }
    }
    private bool IsValidCardSet(List<BonusCard> cards)
    {
        return GameManager.Instance != null && GameManager.Instance.CanTradeCardsForCurrentPlayer(cards);
    }
    private void OnOkButtonClicked()
    {
        var selectedCards = GetSelectedCards();

        if (!IsValidCardSet(selectedCards))
            return;

        onConfirm?.Invoke(selectedCards);
        modalRoot.HideAll();
    }
    private void OnCancelButtonClicked()
    {
        // Implement logic for canceling card exchange
        modalRoot.HideAll();
    }
    private void UpdateSelectionState(BonusCardUI justSelected = null)
    {
        List<BonusCard> selected = GetSelectedCards();

        // maximal 3 auswählen
        if (selected.Count > 3)
        {
            // letzte Auswahl zurücknehmen
            if (justSelected != null)
                justSelected.SetSelected(false);
            selected = GetSelectedCards();
        }

        // OK Button nur aktiv wenn gültig
        okButton.interactable = IsValidCardSet(selected);
    }
    // Helper-Methode um ausgewählte Karten zu bekommen
    private List<BonusCard> GetSelectedCards()
    {
        List<BonusCard> selected = new();

        foreach (var ui in cardUIs)
        {
            if (ui.Selected)
                selected.Add(ui.Card);
        }

        return selected;
    }
}
