using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TerritoryArmyBadgeUI : MonoBehaviour
{
    [SerializeField] private Image armyIcon;
    [SerializeField] private TextMeshProUGUI armyText;

    [Header("Map contrast")]
    [SerializeField] private Material lightOutlineMaterial;
    [SerializeField] private Material darkOutlineMaterial;
    [SerializeField] private Outline armyIconOutline;
    private bool adaptiveContrastApplied;

    public void ApplyMapContrast(MapContrastService service)
    {
        if (service == null || lightOutlineMaterial == null || darkOutlineMaterial == null) return;
        adaptiveContrastApplied = true;
        service.ApplyText(armyText, lightOutlineMaterial, darkOutlineMaterial);
        service.ApplyIcon(armyIcon, armyIconOutline);
    }

    private void Awake()
    {
        if (armyText != null)
            ApplyContrast(armyText.color);
    }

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
        // The icon remains player-colored; adaptive digits represent the count,
        // not ownership. Map refresh will choose their contrast from the background.
        if (!adaptiveContrastApplied)
        {
            if (armyText != null) armyText.color = color;
            ApplyContrast(color);
        }
    }

    private void ApplyContrast(Color color)
    {
        // Use the luminance of the unmodified player color, not the map texture.
        Color linear = color.linear;
        float luminance = .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
        Material preset = luminance < .17f ? lightOutlineMaterial : darkOutlineMaterial;
        if (preset == null) return;

        if (armyText != null && armyText.fontSharedMaterial != preset)
        {
            armyText.fontSharedMaterial = preset;
            armyText.UpdateMeshPadding();
        }

        if (armyIconOutline != null)
        {
            Color outline = preset.GetColor("_OutlineColor");
            if (armyIconOutline.effectColor != outline)
                armyIconOutline.effectColor = outline;
        }
    }
}