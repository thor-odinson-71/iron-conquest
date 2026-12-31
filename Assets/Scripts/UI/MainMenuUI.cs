using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private Button loadButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button saveButton;

    private Button creditsButton;

    // Use the same authored plate and SpriteSwap states as the other menu items.
    internal Button CreditsStyle => loadButton != null ? loadButton
        : (resumeButton != null ? resumeButton : saveButton);

    internal Sprite CreditsBackIcon => resumeButton != null
        ? resumeButton.transform.Find("innerPanel/Image")?.GetComponent<Image>()?.sprite
        : null;

    void OnEnable() => RefreshButtons();

    private void EnsureCreditsButton()
    {
        if (creditsButton != null) return;
        creditsButton = CreditsPanelUI.CreateMenuButton((RectTransform)transform, CreditsStyle);
        creditsButton.onClick.AddListener(() => GameManager.Instance?.ShowCredits());
    }

    public void RefreshButtons()
    {
        EnsureCreditsButton();
        var manager = GameManager.Instance;
        creditsButton.interactable = manager != null && manager.CanUseMainMenu;
        if (loadButton != null)
            loadButton.interactable = manager != null && manager.CanUseMainMenu && manager.HasSavedGame();
        if (resumeButton != null)
            resumeButton.interactable = manager != null && manager.CanResumeGame;
        if (saveButton != null)
            saveButton.interactable = manager != null && manager.CanSaveGame;
    }
}