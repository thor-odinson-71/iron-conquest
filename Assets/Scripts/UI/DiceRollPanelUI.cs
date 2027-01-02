using System;
using IronConquest.Localization;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiceRollPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Image[] attackerDiceImages;
    [SerializeField] private Image[] defenderDiceImages;

    [SerializeField] private Sprite[] redDiceSprites;   // Index 0 = Würfel 1
    [SerializeField] private Sprite[] blueDiceSprites;  // Index 0 = Würfel 1
    [SerializeField] private TextMeshProUGUI resultText;
    [SerializeField] private Button okButton;

    [SerializeField] private float rollDuration = 1.5f;
    [SerializeField] private float tickInterval = 0.08f;

    [SerializeField] private RectTransform panelRect;
    [SerializeField] private CanvasGroup canvasGroup;

    [SerializeField] private Vector2 humanAnchoredPosition = Vector2.zero;
    [SerializeField] private Vector2 aiAnchoredPosition = new Vector2(220f, -220f);

    private bool isClosing;
    private Action onFinished;

    private void Awake()
    {
        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(Confirm);
        }

        gameObject.SetActive(false);
    }
    private void OnEnable()
    {
        isClosing = false;
    }
    private void SetDiceImages(Image[] images, Sprite[] sprites, int[] values)
    {
        for (int i = 0; i < images.Length; i++)
        {
            bool active = i < values.Length;
            images[i].gameObject.SetActive(active);

            if (!active)
                continue;

            int value = Mathf.Clamp(values[i], 1, 6);
            images[i].sprite = sprites[value - 1];
        }
    }
    private IEnumerator RollRoutine(int[] finalAttackDice, int[] finalDefenseDice, string resultMessage, SoundEffect resultSound)
    {
        float elapsed = 0f;
        AudioManager.Instance.PlayClip(SoundEffect.RollDice);
        while (elapsed < rollDuration)
        {
            SetDiceImages(attackerDiceImages, redDiceSprites, RandomDice(finalAttackDice.Length));
            SetDiceImages(defenderDiceImages, blueDiceSprites, RandomDice(finalDefenseDice.Length));

            elapsed += tickInterval;
            yield return new WaitForSeconds(tickInterval);
        }

        SetDiceImages(attackerDiceImages, redDiceSprites, finalAttackDice);
        SetDiceImages(defenderDiceImages, blueDiceSprites, finalDefenseDice);

        resultText.text = resultMessage;
        AudioManager.Instance.PlayClip(resultSound);
        if (GameHelper.IsAIPlayer())
        {
            StartCoroutine(AutoCloseRoutine(1f));
        }
        okButton.gameObject.SetActive(true);
    }
    private int[] RandomDice(int count)
    {
        int[] values = new int[count];

        for (int i = 0; i < count; i++)
            values[i] = UnityEngine.Random.Range(1, 7);

        return values;
    }
    public void Show(
        string attackerName,
        string defenderName,
        int[] finalAttackDice,
        int[] finalDefenseDice,
        string resultMessage,
        SoundEffect resultsound,
        Action finishedCallback)
    {
        onFinished = finishedCallback;

        gameObject.SetActive(true);
        ApplyLayoutForCurrentPlayer();

        if (okButton != null)
            okButton.gameObject.SetActive(false);

        if (titleText != null)
            titleText.text = GameText.Get("Combat.Title", attackerName, defenderName);

        if (resultText != null)
            resultText.text = "";

        StartCoroutine(RollRoutine(finalAttackDice, finalDefenseDice, resultMessage, resultsound));
    }
    private IEnumerator AutoCloseRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);

        Confirm();
    }
    private void Confirm()
    {
        if (isClosing)
            return;

        isClosing = true;
        modalRoot.HideAll();
        onFinished?.Invoke();
    }
    private void ApplyLayoutForCurrentPlayer()
    {
        bool isAI = GameHelper.IsAIPlayer();

        if (panelRect == null)
            panelRect = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (panelRect != null)
        {
            if (isAI)
            {
                panelRect.anchorMin = new Vector2(0f, 0f);
                panelRect.anchorMax = new Vector2(0f, 0f);
                panelRect.pivot = new Vector2(0f, 0f);

                panelRect.anchoredPosition = new Vector2(50f, 50f);
                panelRect.localScale = Vector3.one * 0.5f;
            }
            else
            {
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);

                panelRect.anchoredPosition = Vector2.zero;
                panelRect.localScale = Vector3.one;
            }
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = isAI ? 0.65f : 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }
}