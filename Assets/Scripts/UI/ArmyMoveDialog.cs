using System;
using IronConquest.Localization;
using IronConquest.Core;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArmyMoveDialog : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private TextMeshProUGUI armyCountText;
    [SerializeField] private Slider armySlider;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button okButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI minText;
    [SerializeField] private TextMeshProUGUI maxText;
    [SerializeField] private TextMeshProUGUI sourceText;
    [SerializeField] private TextMeshProUGUI targetText;

    [SerializeField] private Vector2 humanAnchoredPosition = Vector2.zero;
    [SerializeField] private Vector2 aiAnchoredPosition = new Vector2(220f, -220f);

    // [SerializeField] private float humanScale = 1f;
    // [SerializeField] private float aiScale = 0.5f;

    // [SerializeField] private float humanAlpha = 1f;
    // [SerializeField] private float aiAlpha = 0.65f;

    private TerritoryData source;
    private TerritoryData target;
    private Action<TerritoryData, TerritoryData, int> onConfirmed;

    private int minArmies;
    private int maxArmies;
    private int currentArmies;
    private bool initializingSlider;
    public bool IsOpen => gameObject.activeInHierarchy;

    private void Awake()
    {
        // gameObject.SetActive(false);

        minusButton.onClick.AddListener(Decrease);
        plusButton.onClick.AddListener(Increase);
        okButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(Cancel);
        armySlider.onValueChanged.AddListener(OnSliderChanged);
    }

    public void Show(
    TerritoryData sourceTerritory,
    TerritoryData targetTerritory,
    int min,
    int max,
    int initialValue,
    bool allowInput,
    Action<TerritoryData, TerritoryData, int> confirmCallback)
    {
        armySlider.interactable = allowInput;
        minusButton.gameObject.SetActive(allowInput);
        plusButton.gameObject.SetActive(allowInput);
        cancelButton.gameObject.SetActive(allowInput);
        source = sourceTerritory;
        target = targetTerritory;
        onConfirmed = confirmCallback;

        minArmies = Mathf.Max(0, min);
        maxArmies = Mathf.Max(minArmies, max);
        initializingSlider = true;
        currentArmies = ArmyMoveRules.ClampRequested(initialValue, minArmies, maxArmies);

        armySlider.wholeNumbers = true;
        armySlider.minValue = minArmies;
        armySlider.maxValue = maxArmies;
        armySlider.SetValueWithoutNotify(currentArmies);
        initializingSlider = false;

        sourceText.text = GameText.Territory(source);
        targetText.text = GameText.Territory(target);
        minText.text = minArmies.ToString();
        maxText.text = maxArmies.ToString();

        modalRoot.Show("ArmyMovePanel");
        ApplyLayoutForCurrentPlayer();
        if (GameHelper.IsAIPlayer())
        {
            StartCoroutine(AutoConfirmRoutine(2.0f));
        }
        RefreshUI();

    }
    private void Increase()
    {
        SetCurrentArmies(currentArmies + 1);
    }

    private void Decrease()
    {
        SetCurrentArmies(currentArmies - 1);
    }

    private void OnSliderChanged(float value)
    {
        if (!initializingSlider)
            SetCurrentArmies(Mathf.RoundToInt(value), false);
    }

    private void SetCurrentArmies(int value, bool updateSlider = true)
    {
        currentArmies = Mathf.Clamp(value, minArmies, maxArmies);

        if (updateSlider)
            armySlider.SetValueWithoutNotify(currentArmies);

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (armyCountText != null)
            armyCountText.text = currentArmies.ToString();

        if (minusButton != null)
            minusButton.interactable = currentArmies > minArmies;

        if (plusButton != null)
            plusButton.interactable = currentArmies < maxArmies;

        if (okButton != null)
            okButton.interactable = maxArmies >= minArmies;
    }

    private void Confirm()
    {
        var callback = onConfirmed;
        if (callback == null)
            return;
        onConfirmed = null;
        modalRoot.HideAll();
        callback.Invoke(source, target, currentArmies);
    }
    private void Cancel()
    {
        if (GameManager.Instance.HasGameState(GameState.Regrouping))
        {
            Debug.Log("Regrouping: No armies moved.");
            onConfirmed = null;
            modalRoot.HideAll();
            return;
        }

        currentArmies = minArmies;
        Confirm();
    }
    private IEnumerator AutoConfirmRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        Confirm();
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
