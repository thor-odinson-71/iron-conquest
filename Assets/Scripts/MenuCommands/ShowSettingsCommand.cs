using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ShowMSettingsCommand : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button button;

    private void Awake()
    {
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnButtonClicked);
        }
    }

    private void OnButtonClicked()
    {
        GameManager.Instance.ToggleSettingsPanel();
    }
    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
        }
    }
}
