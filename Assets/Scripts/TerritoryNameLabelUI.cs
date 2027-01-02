using TMPro;
using UnityEngine;

public class TerritoryNameLabelUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Material lightOutlineMaterial;
    [SerializeField] private Material darkOutlineMaterial;

    public void ApplyMapContrast(MapContrastService service)
    {
        if (service != null && nameText != null && nameText.isActiveAndEnabled)
            service.ApplyText(nameText, lightOutlineMaterial, darkOutlineMaterial);
    }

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