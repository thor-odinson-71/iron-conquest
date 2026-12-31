using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoPopupUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI headlineText;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button closeButton;

    private Coroutine closeRoutine;

    private void Awake()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Hide);
        }

        // gameObject.SetActive(false);
    }

    public void Show(Sprite icon, string headline, string message, float duration = 2f)
    {
        if (closeRoutine != null)
        {
            StopCoroutine(closeRoutine);
            closeRoutine = null;
        }

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.gameObject.SetActive(icon != null);
        }
        if (headlineText != null)
        {
            headlineText.text = headline;
        }
        if (messageText != null)
            messageText.text = message;
        // Debug.Log($"InfoPopup activeSelf={gameObject.activeSelf} activeInHierarchy={gameObject.activeInHierarchy}");
        modalRoot.Show("InfoPanel");

        if (duration > 0f)
            closeRoutine = StartCoroutine(AutoHide(duration));
    }

    public void Hide()
    {
        if (closeRoutine != null)
        {
            StopCoroutine(closeRoutine);
            closeRoutine = null;
        }

        modalRoot.Hide("InfoPanel");
    }

    private IEnumerator AutoHide(float duration)
    {
        yield return new WaitForSeconds(duration);
        Hide();
    }
}