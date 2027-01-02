using TMPro;
using IronConquest.Localization;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class BonusCardUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI territoryNameText;
    [SerializeField] private GameObject selectedFrame;

    private BonusCard card;
    private bool selected;

    public BonusCard Card => card;
    public bool Selected => selected;

    public void Setup(BonusCard bonusCard, Dictionary<BonusCardType, Sprite> iconLookup)
{
    card = bonusCard;

    if (icon != null && iconLookup.TryGetValue(card.type, out var sprite))
        icon.sprite = sprite;

    if (territoryNameText != null)
    {
        if (card.type == BonusCardType.Wildcard)
        {
            territoryNameText.text = GameText.Get("Card.Wild");
        }
        else
        {
            territoryNameText.text = GameText.Territory(card.territoryId, card.territoryName);
        }
    }
    SetSelected(false);
}

    public void ToggleSelected()
    {
        SetSelected(!selected);
    }

    public void SetSelected(bool value)
    {
        selected = value;

        if (selectedFrame != null)
            selectedFrame.SetActive(selected);
    }

}
