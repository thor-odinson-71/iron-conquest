using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ShowMissionCommand : MonoBehaviour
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
        GameManager.Instance.ToggleMissionPanel();

    }
    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
        }
    }
}

