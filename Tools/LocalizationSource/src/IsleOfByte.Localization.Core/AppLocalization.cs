using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace IsleOfByte.Localization
{
    // Preference changes are intended to be made by the owning UI thread; reads capture one snapshot.
    // No implicit changes to process/thread culture, no filesystem or UI dependency.
    public sealed class AppLocalization : IAppLocalization
    {
        private readonly ITranslationCatalogue _catalogue;
        private readonly string _fallbackLanguage;
        private LocalizationPreferences _preferences;
        public AppLocalization(ITranslationCatalogue catalogue, string fallbackLanguage, LocalizationPreferences preferences)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _fallbackLanguage = CultureInfo.GetCultureInfo(fallbackLanguage).Name;
            ValidateLanguage(_fallbackLanguage);
            _preferences = Validate(preferences);
        }
        public LocalizationPreferences Preferences => Volatile.Read(ref _preferences);
        public CultureInfo AppCulture => CultureInfo.GetCultureInfo(Preferences.ApplicationLanguage);
        public CultureInfo RegionalCulture => CultureInfo.GetCultureInfo(Preferences.RegionalCulture);
        public IReadOnlyCollection<string> Languages => _catalogue.Languages;
        public string FallbackLanguage => _fallbackLanguage;
        public IReadOnlyCollection<string> Keys => _catalogue.Keys(_fallbackLanguage);
        public string this[string key] => Get(key);

        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler? SettingsChanged;
        public event EventHandler? CultureChanged;

        private void ValidateLanguage(string name)
        {
            if (!_catalogue.Languages.Contains(name, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("Unsupported application language: " + name);
        }
        private LocalizationPreferences Validate(LocalizationPreferences preferences)
        {
            if (preferences == null) throw new ArgumentNullException(nameof(preferences));
            ValidateLanguage(preferences.ApplicationLanguage);
            return preferences;
        }

        public void Apply(LocalizationPreferences preferences)
        {
            var next = Validate(preferences);
            var prior = Preferences;
            if (prior.ApplicationLanguage == next.ApplicationLanguage && prior.RegionalCulture == next.RegionalCulture)
                return;
            Interlocked.Exchange(ref _preferences, next);
            foreach (var name in new[] { nameof(Preferences), nameof(AppCulture), nameof(RegionalCulture), "Item[]", string.Empty })
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            SettingsChanged?.Invoke(this, EventArgs.Empty);
            CultureChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool HasExplicitTranslation(string key, CultureInfo language)
        {
            if (language == null) throw new ArgumentNullException(nameof(language));
            return _catalogue.TryGet(language.Name, key, out _);
        }

        public string Get(string key, params object?[] args)
        {
            var snapshot = Preferences;
            return GetForCulture(key, CultureInfo.GetCultureInfo(snapshot.ApplicationLanguage),
                CultureInfo.GetCultureInfo(snapshot.RegionalCulture), args);
        }

        public string GetForCulture(string key, CultureInfo language, CultureInfo formattingCulture, params object?[] args)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Key required.", nameof(key));
            if (language == null) throw new ArgumentNullException(nameof(language));
            if (formattingCulture == null) throw new ArgumentNullException(nameof(formattingCulture));
            if (args == null) throw new ArgumentNullException(nameof(args));
            for (var candidate = language; candidate.Name.Length != 0; candidate = candidate.Parent)
                if (_catalogue.TryGet(candidate.Name, key, out var text))
                    return args.Length == 0 ? text : string.Format(formattingCulture, text, args);
            if (_catalogue.TryGet(_fallbackLanguage, key, out var fallback))
                return args.Length == 0 ? fallback : string.Format(formattingCulture, fallback, args);
            return key;
        }
    }
}
