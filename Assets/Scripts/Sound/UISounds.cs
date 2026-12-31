using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UISounds : MonoBehaviour,
    IPointerEnterHandler,
    IPointerClickHandler
{
    [SerializeField] private bool playHover = true;
    [SerializeField] private bool playClick = true;
    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!playHover)
            return;

        if (AudioManager.Instance == null)
            return;
        if (selectable != null && !selectable.interactable)
            return;

        AudioManager.Instance.PlayClip(SoundEffect.Hover);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!playClick)
            return;

        if (AudioManager.Instance == null)
            return;
        if (selectable != null && !selectable.interactable)
            return;

        AudioManager.Instance.PlayClip(SoundEffect.Click);
    }
}