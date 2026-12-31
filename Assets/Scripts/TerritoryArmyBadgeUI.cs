using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TerritoryArmyBadgeUI : MonoBehaviour
{
    [SerializeField] private Image armyIcon;
    [SerializeField] private TextMeshProUGUI armyText;

    public void SetArmyCount(int value)
    {
        if (armyText != null)
            armyText.text = value.ToString();
    }

    public void SetIcon(Sprite sprite)
    {
        if (armyIcon != null)
            armyIcon.sprite = sprite;
    }

    public void SetColor(Color color)
    {
        if (armyIcon != null)
            armyIcon.color = color;
        if (armyText != null)
            armyText.color = color;
    }
}