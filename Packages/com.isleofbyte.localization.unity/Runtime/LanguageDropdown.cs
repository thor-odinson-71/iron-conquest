using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;

namespace IsleOfByte.Localization.Unity
{
    [DisallowMultipleComponent]
    public sealed class LanguageDropdown : MonoBehaviour
    {
        [SerializeField] private LocalizationContext context;
        [SerializeField] private TMP_Dropdown dropdown;

        private IAppLocalization subscription;
        private string[] languages = Array.Empty<string>();

        private void OnEnable()
        {
            if (dropdown == null) dropdown = GetComponent<TMP_Dropdown>();
            if (context == null) context = GetComponentInParent<LocalizationContext>(true);
            if (context == null || dropdown == null)
            {
                Debug.LogError("LanguageDropdown needs a context and a TMP_Dropdown.", this);
                return;
            }

            subscription = context.Service;
            languages = subscription.Languages.ToArray();
            var labels = new List<string>(languages.Length);
            foreach (var language in languages)
                labels.Add(CultureInfo.GetCultureInfo(language).NativeName);

            dropdown.ClearOptions();
            dropdown.AddOptions(labels);
            Synchronize();
            dropdown.onValueChanged.AddListener(OnSelectionChanged);
            subscription.SettingsChanged += OnSettingsChanged;
        }

        private void OnDisable()
        {
            if (dropdown != null) dropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (subscription != null) subscription.SettingsChanged -= OnSettingsChanged;
            subscription = null;
        }

        private void OnSelectionChanged(int index)
        {
            if (subscription != null && index >= 0 && index < languages.Length)
                context.SetLanguage(languages[index]);
        }

        private void OnSettingsChanged(object sender, EventArgs args)
        {
            Synchronize();
        }

        private void Synchronize()
        {
            if (subscription == null || dropdown == null) return;
            var index = Array.FindIndex(languages, language =>
                string.Equals(language, subscription.Preferences.ApplicationLanguage,
                    StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                dropdown.SetValueWithoutNotify(index);
                dropdown.RefreshShownValue();
            }
        }
    }
}
