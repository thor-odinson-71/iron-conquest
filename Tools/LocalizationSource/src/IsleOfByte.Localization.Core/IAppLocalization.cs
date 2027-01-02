using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace IsleOfByte.Localization
{
    public interface IAppLocalization : INotifyPropertyChanged
    {
        LocalizationPreferences Preferences { get; }
        CultureInfo AppCulture { get; }
        CultureInfo RegionalCulture { get; }
        IReadOnlyCollection<string> Languages { get; }
        IReadOnlyCollection<string> Keys { get; }
        string this[string key] { get; }
        string Get(string key, params object?[] args);
        string GetForCulture(string key, CultureInfo language, CultureInfo formattingCulture, params object?[] args);
        bool HasExplicitTranslation(string key, CultureInfo language);
        event EventHandler? SettingsChanged;
        event EventHandler? CultureChanged;
    }
}
