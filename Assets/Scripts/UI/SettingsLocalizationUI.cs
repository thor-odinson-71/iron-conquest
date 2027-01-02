using System;
using IsleOfByte.Localization;
using IsleOfByte.Localization.Unity;
using TMPro;
using UnityEngine;

namespace IronConquest.Localization
{
    // Extends the authored settings panel without replacing any scene or prefab.
    [DisallowMultipleComponent]
    public sealed class SettingsLocalizationUI : MonoBehaviour
    {
        private static readonly string[] VictoryKeys =
        {
            "Settings.Victory.Missions", "Settings.Victory.WorldDomination"
        };
        private static readonly string[] DifficultyKeys =
        {
            "Settings.Difficulty.Easy", "Settings.Difficulty.Normal",
            "Settings.Difficulty.Hard", "Settings.Difficulty.Random"
        };

        private TMP_Dropdown victory;
        private TMP_Dropdown difficulty;
        private IAppLocalization subscription;
        private bool initialized;

        internal static void Install(SettiongsUI panel, TMP_Dropdown victory, TMP_Dropdown difficulty,
            UnityEngine.UI.Toggle masterMute, UnityEngine.UI.Toggle musicMute, UnityEngine.UI.Toggle effectsMute)
        {
            if (panel.GetComponent<SettingsLocalizationUI>() != null) return;
            try
            {
                var root = (RectTransform)panel.transform;
                var template = difficulty != null ? difficulty.transform.parent as RectTransform : null;
                if (template == null || template.parent != root || victory == null ||
                    victory.options.Count != VictoryKeys.Length ||
                    difficulty.options.Count != DifficultyKeys.Length)
                    throw new InvalidOperationException("The settings dropdown layout has changed.");

                var header = RequireText(root, "HeadlineText");
                var victoryLabel = RequireText(root, "ItemLine/GameGoalText");
                var difficultyLabel = RequireText(root, "ItemLine2/DificultyText");
                var masterLabel = RequireText(root, "MasterVolumeLine/MasterVolumeText");
                var musicLabel = RequireText(root, "MusicVolumeLine/MusicVolumeText");
                var effectsLabel = RequireText(root, "SfxVolumeLine/SfxVolumeText");
                var masterMuteLabel = RequireMuteLabel(masterMute);
                var musicMuteLabel = RequireMuteLabel(musicMute);
                var effectsMuteLabel = RequireMuteLabel(effectsMute);
                var audioRow = root.Find("SfxVolumeLine") as RectTransform;
                if (audioRow == null) throw new InvalidOperationException("The audio row is missing.");

                var service = GameLocalization.Service;
                var context = panel.gameObject.GetComponent<LocalizationContext>();
                if (context == null) context = panel.gameObject.AddComponent<LocalizationContext>();
                context.Initialize(service);

                // Clone only the authored dropdown row before attaching any localization binding.
                var row = Instantiate(template, root, false);
                row.gameObject.SetActive(false);
                row.name = "LanguageLine";
                row.anchoredPosition = new Vector2(template.anchoredPosition.x,
                    audioRow.anchoredPosition.y - 50f);
                var dropdown = row.GetComponentInChildren<TMP_Dropdown>(true);
                dropdown.name = "LanguageDropdown";
                // Discard all inherited UnityEvent listeners, including persistent listeners.
                dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
                dropdown.interactable = true;
                var navigation = dropdown.navigation;
                navigation.mode = UnityEngine.UI.Navigation.Mode.Automatic;
                dropdown.navigation = navigation;
                dropdown.gameObject.AddComponent<LanguageDropdown>();

                var languageLabel = RequireText(row, "DificultyText");
                languageLabel.name = "LanguageText";
                Bind(context, languageLabel, "Settings.Language");
                Bind(context, header, "Settings.Title");
                Bind(context, victoryLabel, "Settings.Victory");
                Bind(context, difficultyLabel, "Settings.Difficulty");
                Bind(context, masterLabel, "Settings.Audio.Master");
                Bind(context, musicLabel, "Settings.Audio.Music");
                Bind(context, effectsLabel, "Settings.Audio.Effects");
                Bind(context, masterMuteLabel, "Settings.Audio.Mute");
                Bind(context, musicMuteLabel, "Settings.Audio.Mute");
                Bind(context, effectsMuteLabel, "Settings.Audio.Mute");

                // Existing rows use top anchors; the confirmation button uses a bottom anchor.
                root.sizeDelta += new Vector2(0f, 60f);
                var behavior = panel.gameObject.AddComponent<SettingsLocalizationUI>();
                behavior.victory = victory;
                behavior.difficulty = difficulty;
                behavior.initialized = true;
                if (behavior.isActiveAndEnabled) behavior.Subscribe();
                row.gameObject.SetActive(true);
            }
            catch (Exception ex)
            {
                Debug.LogError("Settings localization could not be installed: " + ex.Message, panel);
            }
        }

        private static TMP_Text RequireMuteLabel(UnityEngine.UI.Toggle toggle)
        {
            if (toggle == null) throw new InvalidOperationException("Missing mute toggle.");
            var label = toggle.GetComponentInChildren<TMP_Text>(true);
            if (label == null) throw new InvalidOperationException("Missing mute label: " + toggle.name);
            return label;
        }

        private static TMP_Text RequireText(Transform root, string path)
        {
            var text = root.Find(path)?.GetComponent<TMP_Text>();
            if (text == null) throw new InvalidOperationException("Missing settings label: " + path);
            return text;
        }

        private static void Bind(LocalizationContext context, TMP_Text target, string key)
        {
            // Retain original typeface, ink color, alignment and authored dimensions.
            target.fontSizeMax = target.fontSize;
            target.fontSizeMin = Mathf.Min(target.fontSize, 12f);
            target.enableAutoSizing = true;
            var binding = target.GetComponent<LocalizedText>();
            if (binding == null) binding = target.gameObject.AddComponent<LocalizedText>();
            binding.Bind(context, target, key);
        }

        private void OnEnable()
        {
            if (initialized) Subscribe();
        }

        private void OnDisable()
        {
            if (subscription != null) subscription.SettingsChanged -= Refresh;
            subscription = null;
        }

        private void Subscribe()
        {
            if (subscription != null) subscription.SettingsChanged -= Refresh;
            subscription = GameLocalization.Service;
            subscription.SettingsChanged += Refresh;
            Refresh(this, EventArgs.Empty);
        }

        private void Refresh(object sender, EventArgs args)
        {
            UpdateOptions(victory, VictoryKeys);
            UpdateOptions(difficulty, DifficultyKeys);
        }

        private void UpdateOptions(TMP_Dropdown control, string[] keys)
        {
            // Change display strings only. Leave selection, ordering and enum values intact.
            for (int i = 0; i < keys.Length; i++)
                control.options[i].text = subscription.Get(keys[i]);
            control.RefreshShownValue();
        }
    }
}
