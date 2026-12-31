using TMPro;
using UnityEngine;

public class TerritoryNameLabelUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;

    private void Awake()
    {
        if (nameText != null)
            nameText.raycastTarget = false;
    }
    public void SetName(string territoryName)
    {
        
        if (nameText != null)
            nameText.text = territoryName;
    }
}