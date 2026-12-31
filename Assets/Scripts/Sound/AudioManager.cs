using System;
using IronConquest.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private List<AudioClip> music = new();

    [Header("Sound Clips")]
    [SerializeField] private List<SoundClip> clips = new();

    private int currentMusicIndex;
    private bool mixerReady;
    private bool settingsDirty;
    private float musicBaseVolume = 1f;
    private float uiBaseVolume = 1f;
    private float sfxBaseVolume = 1f;
    private readonly HashSet<string> reportedMixerFailures = new();

    private float masterVolume = 1f;
    private float musicVolume = 1f;
    private float sfxVolume = 1f;

    private bool masterMuted;
    private bool musicMuted;
    private bool sfxMuted;
    private const string MasterVolumeKey = "Audio.MasterVolume";
    private const string MusicVolumeKey = "Audio.MusicVolume";
    private const string UIVolumeKey = "Audio.UIVolume";
    private const string SFXVolumeKey = "Audio.SFXVolume";

    private const string MasterMutedKey = "Audio.MasterMuted";
    private const string MusicMutedKey = "Audio.MusicMuted";
    private const string UIMutedKey = "Audio.UIMuted";
    private const string SFXMutedKey = "Audio.SFXMuted";
    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float UIVolume => sfxVolume;
    public float SFXVolume => sfxVolume;

    public bool MasterMuted => masterMuted;
    public bool MusicMuted => musicMuted;
    public bool UIMuted => sfxMuted;
    public bool SFXMuted => sfxMuted;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadSettings();
        musicBaseVolume = musicSource != null ? musicSource.volume : 1f;
        uiBaseVolume = uiSource != null ? uiSource.volume : 1f;
        sfxBaseVolume = sfxSource != null ? sfxSource.volume : 1f;
        // Apply source mute immediately, including play-on-awake sources.
        ApplySourceMutes();
    }

    private void Start()
    {
        if (Instance != this) return;
        // Unity does not support reliably setting exposed mixer floats in Awake/OnEnable.
        mixerReady = true;
        ApplyAllAudioSettings();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && Instance == this) FlushSettings();
    }

    private void OnApplicationQuit()
    {
        if (Instance == this) FlushSettings();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        FlushSettings();
        Instance = null;
    }

    private void Update()
    {
        if (!mixerReady || musicSource == null)
            return;

        if (!musicSource.isPlaying)
        {
            PlayBackgroundMusic();
        }
    }
    #region Settings
    private void LoadSettings()
    {
        masterVolume = AudioPreferenceRules.NormalizeVolume(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        musicVolume = AudioPreferenceRules.NormalizeVolume(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
        // There is only one effects control; prefer its existing SFX key.
        sfxVolume = AudioPreferenceRules.NormalizeVolume(PlayerPrefs.GetFloat(SFXVolumeKey,
            PlayerPrefs.GetFloat(UIVolumeKey, 1f)));

        masterMuted = PlayerPrefs.GetInt(MasterMutedKey, 0) == 1;
        musicMuted = PlayerPrefs.GetInt(MusicMutedKey, 0) == 1;
        sfxMuted = PlayerPrefs.GetInt(SFXMutedKey, PlayerPrefs.GetInt(UIMutedKey, 0)) == 1;
    }

    public void FlushSettings()
    {
        if (!settingsDirty) return;
        try
        {
            PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
            PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
            PlayerPrefs.SetFloat(UIVolumeKey, sfxVolume);
            PlayerPrefs.SetFloat(SFXVolumeKey, sfxVolume);

            PlayerPrefs.SetInt(MasterMutedKey, masterMuted ? 1 : 0);
            PlayerPrefs.SetInt(MusicMutedKey, musicMuted ? 1 : 0);
            PlayerPrefs.SetInt(UIMutedKey, sfxMuted ? 1 : 0);
            PlayerPrefs.SetInt(SFXMutedKey, sfxMuted ? 1 : 0);
            PlayerPrefs.Save();
            settingsDirty = false;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Audioeinstellungen konnten nicht gespeichert werden: {ex.Message}");
            // Keep the dirty flag so that confirmation or shutdown can retry.
        }
    }

    private void SettingsChanged()
    {
        settingsDirty = true;
        ApplyAllAudioSettings();
        FlushSettings();
    }

    private void ApplySourceMutes()
    {
        if (musicSource != null)
            musicSource.mute = AudioPreferenceRules.ShouldMute(masterVolume, masterMuted, musicVolume, musicMuted);
        if (uiSource != null)
            uiSource.mute = AudioPreferenceRules.ShouldMute(masterVolume, masterMuted, sfxVolume, sfxMuted);
        if (sfxSource != null)
            sfxSource.mute = AudioPreferenceRules.ShouldMute(masterVolume, masterMuted, sfxVolume, sfxMuted);
    }

    private void ApplyAllAudioSettings()
    {
        ApplySourceMutes();
        if (!mixerReady) return;

        bool masterApplied = SetMixerVolumeOrMute("MasterVolume", masterVolume, masterMuted);
        bool musicApplied = SetMixerVolumeOrMute("MusicVolume", musicVolume, musicMuted);
        bool uiApplied = SetMixerVolumeOrMute("UIVolume", sfxVolume, sfxMuted);
        bool sfxApplied = SetMixerVolumeOrMute("SFXVolume", sfxVolume, sfxMuted);

        // Only compensate for settings that could not be applied to the mixer.
        // Never multiply a successfully applied mixer gain into the source again.
        if (musicSource != null)
            musicSource.volume = AudioPreferenceRules.SourceGain(musicBaseVolume, masterVolume, masterApplied, musicVolume, musicApplied);
        if (uiSource != null)
            uiSource.volume = AudioPreferenceRules.SourceGain(uiBaseVolume, masterVolume, masterApplied, sfxVolume, uiApplied);
        if (sfxSource != null)
            sfxSource.volume = AudioPreferenceRules.SourceGain(sfxBaseVolume, masterVolume, masterApplied, sfxVolume, sfxApplied);
    }

    #endregion
    #region Music

    public void PlayBackgroundMusic()
    {
        if (musicSource == null)
            return;

        if (music == null || music.Count == 0)
            return;

        if (currentMusicIndex >= music.Count)
            currentMusicIndex = 0;

        AudioClip clip = music[currentMusicIndex];

        currentMusicIndex++;

        if (clip == null)
            return;

        musicSource.clip = clip;
        musicSource.loop = false;
        musicSource.Play();
    }

    #endregion

    #region Sound Playback

    public void PlayClip(AudioClip clip, bool isUI = false, float volume = 1f)
    {
        if (clip == null)
            return;

        AudioSource source = isUI ? uiSource : sfxSource;

        if (source == null)
            return;

        source.PlayOneShot(clip, volume);
    }

    public void PlayClip(SoundEffect effect, float volume = 1f)
    {
        if (clips == null || clips.Count == 0)
            return;

        foreach (SoundClip entry in clips)
        {
            if (entry == null)
                continue;

            if (entry.Key != effect)
                continue;

            if (entry.Sound == null)
                return;

            AudioSource source = entry.IsUI ? uiSource : sfxSource;

            if (source == null)
                return;

            source.PlayOneShot(entry.Sound, volume);
            return;
        }

        Debug.LogWarning($"Kein SoundClip für {effect} gefunden.");
    }

    #endregion

    #region Volume and mute

    private void SetVolume(ref float current, float value)
    {
        value = AudioPreferenceRules.NormalizeVolume(value);
        if (current == value) return;
        current = value;
        SettingsChanged();
    }

    private void SetMuted(ref bool current, bool muted)
    {
        if (current == muted) return;
        current = muted;
        SettingsChanged();
    }

    public void SetMasterVolume(float value) => SetVolume(ref masterVolume, value);
    public void SetMusicVolume(float value) => SetVolume(ref musicVolume, value);
    public void SetSFXVolume(float value) => SetVolume(ref sfxVolume, value);
    public void SetUIVolume(float value) => SetSFXVolume(value);

    public void SetMasterMuted(bool muted) => SetMuted(ref masterMuted, muted);
    public void SetMusicMuted(bool muted) => SetMuted(ref musicMuted, muted);
    public void SetSFXMuted(bool muted) => SetMuted(ref sfxMuted, muted);
    public void SetUIMuted(bool muted) => SetSFXMuted(muted);

    #endregion

    private bool SetMixerVolumeOrMute(string parameter, float value, bool muted)
    {
        if (audioMixer != null &&
            audioMixer.SetFloat(parameter, AudioPreferenceRules.ToDecibels(value, muted)))
        {
            reportedMixerFailures.Remove(parameter);
            return true;
        }

        if (reportedMixerFailures.Add(parameter))
            Debug.LogWarning($"AudioMixer: '{parameter}' konnte nicht gesetzt werden. AudioSource-Fallback aktiv.", this);
        return false;
    }
}
