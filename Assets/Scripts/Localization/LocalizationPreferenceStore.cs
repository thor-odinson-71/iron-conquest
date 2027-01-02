using System;
using System.Globalization;
using System.Linq;
using IsleOfByte.Localization;
using UnityEngine;

namespace IronConquest.Localization
{
    internal static class LocalizationPreferenceStore
    {
        internal const string LanguageKey = "Localization.Language";
        internal const string RegionKey = "Localization.Region";
        internal const string DefaultLanguage = "de";
        internal const string DefaultRegion = "de-DE";

        internal static LocalizationPreferences Load(ITranslationCatalogue catalogue)
        {
            string savedLanguage = PlayerPrefs.GetString(LanguageKey, DefaultLanguage);
            string language = catalogue.Languages.FirstOrDefault(value =>
                string.Equals(value, savedLanguage, StringComparison.OrdinalIgnoreCase))
                ?? DefaultLanguage;
            string region = PlayerPrefs.GetString(RegionKey, DefaultRegion);
            try
            {
                return new LocalizationPreferences(language, region);
            }
            catch (ArgumentException)
            {
                return new LocalizationPreferences(language, DefaultRegion);
            }
        }

        internal static void Save(LocalizationPreferences preferences)
        {
            PlayerPrefs.SetString(LanguageKey, preferences.ApplicationLanguage);
            PlayerPrefs.SetString(RegionKey, preferences.RegionalCulture);
            PlayerPrefs.Save();
        }
    }
}
