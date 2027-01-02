using System;
using System.Globalization;

namespace IsleOfByte.Localization
{
    public sealed class LocalizationPreferences
    {
        public LocalizationPreferences(string applicationLanguage, string regionalCulture)
        {
            ApplicationLanguage = CultureInfo.GetCultureInfo(applicationLanguage).Name;
            var region = CultureInfo.GetCultureInfo(regionalCulture);
            if (region.IsNeutralCulture || region.Name.Length == 0)
                throw new ArgumentException("A specific named formatting culture is required.", nameof(regionalCulture));
            RegionalCulture = region.Name;
        }
        public string ApplicationLanguage { get; }
        public string RegionalCulture { get; }
    }
}
