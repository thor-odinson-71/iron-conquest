using System;
using IronConquest.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettiongsUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private Button okButton;
    [SerializeField] private TMP_Dropdown victoryModeDropdown;
    [SerializeField] private TMP_Dropdown aiDifficultyDropdown;

    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    [SerializeField] private Toggle masterMuteToggle;
    [SerializeField] private Toggle musicMuteToggle;
    [SerializeField] private Toggle sfxMuteToggle;


    private Action onConfirmed;

    private void Awake()
    {
        if (okButton != null)
        {
            okButton.onClick.RemoveAllListeners();
            okButton.onClick.AddListener(Confirm);
        }
        BindEvents();
        SettingsLocalizationUI.Install(this, victoryModeDropdown, aiDifficultyDropdown,
            masterMuteToggle, musicMuteToggle, sfxMuteToggle);
    }

    private void OnEnable()
    {
        LoadValuesIntoUI();
    }

    public void Show(Action confirmCallback = null)
    {
        onConfirmed = confirmCallback;
        modalRoot.Show("SettingsPanel");
        LoadValuesIntoUI();
    }

    private void LoadValuesIntoUI()
    {
        // Reading the model must never trigger writes to it.
        var audio = AudioManager.Instance;
        if (audio != null)
        {
            masterVolumeSlider?.SetValueWithoutNotify(audio.MasterVolume);
            musicVolumeSlider?.SetValueWithoutNotify(audio.MusicVolume);
            sfxVolumeSlider?.SetValueWithoutNotify(audio.SFXVolume);
            masterMuteToggle?.SetIsOnWithoutNotify(audio.MasterMuted);
            musicMuteToggle?.SetIsOnWithoutNotify(audio.MusicMuted);
            sfxMuteToggle?.SetIsOnWithoutNotify(audio.SFXMuted);
        }

        var game = GameManager.Instance;
        if (game != null)
        {
            victoryModeDropdown?.SetValueWithoutNotify((int)game.VictoryMode);
            aiDifficultyDropdown?.SetValueWithoutNotify((int)game.DefaultAIDifficultyMode);
        }
        if (victoryModeDropdown != null)
            victoryModeDropdown.interactable = game != null && !game.IsGameRunning;
        if (aiDifficultyDropdown != null)
            aiDifficultyDropdown.interactable = game != null && !game.IsGameRunning;
    }

    private void BindEvents()
    {
        masterVolumeSlider?.onValueChanged.AddListener(value => AudioManager.Instance?.SetMasterVolume(value));
        musicVolumeSlider?.onValueChanged.AddListener(value => AudioManager.Instance?.SetMusicVolume(value));
        sfxVolumeSlider?.onValueChanged.AddListener(value => AudioManager.Instance?.SetSFXVolume(value));

        masterMuteToggle?.onValueChanged.AddListener(value => AudioManager.Instance?.SetMasterMuted(value));
        musicMuteToggle?.onValueChanged.AddListener(value => AudioManager.Instance?.SetMusicMuted(value));
        sfxMuteToggle?.onValueChanged.AddListener(value => AudioManager.Instance?.SetSFXMuted(value));

        victoryModeDropdown?.onValueChanged.AddListener(value =>
        {
            var game = GameManager.Instance;
            if (game != null && !game.IsGameRunning)
                game.SetVictoryMode((VictoryMode)value);
        });

        aiDifficultyDropdown?.onValueChanged.AddListener(value =>
        {
            var game = GameManager.Instance;
            if (game != null && !game.IsGameRunning)
                game.SetDefaultAIDifficultyMode((AIDifficultyMode)value);
        });
    }

    private void Confirm()
    {
        AudioManager.Instance?.FlushSettings();
        GameLocalization.FlushSettings();
        GameManager.Instance?.ToggleSettingsPanel();
        onConfirmed?.Invoke();
    }
}
