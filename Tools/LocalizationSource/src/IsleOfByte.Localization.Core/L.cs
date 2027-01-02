using System;
using System.Globalization;
using System.Threading;

namespace IsleOfByte.Localization
{
    // Optional facade for a single application host; services can also be used independently.
    public static class L
    {
        private static IAppLocalization? _current;
        private static readonly object ConfigurationLock = new object();
        public static IAppLocalization Current => Volatile.Read(ref _current)
            ?? throw new InvalidOperationException("Configure the localizer before use.");
        public static CultureInfo FormattingCulture => Volatile.Read(ref _current)?.RegionalCulture
            ?? CultureInfo.CurrentCulture;
        public static LocalizationChangeSignal ChangeSignal { get; } = new LocalizationChangeSignal();
        public static event EventHandler? SettingsChanged;

        public static void Configure(IAppLocalization localization)
        {
            if (localization == null) throw new ArgumentNullException(nameof(localization));
            lock (ConfigurationLock)
            {
                if (ReferenceEquals(_current, localization)) return;
                if (_current != null) _current.SettingsChanged -= Forward;
                localization.SettingsChanged += Forward;
                Volatile.Write(ref _current, localization);
            }
            Publish(localization);
        }
        private static void Forward(object? sender, EventArgs args) => Publish(sender);
        private static void Publish(object? sender)
        {
            ChangeSignal.Increment();
            SettingsChanged?.Invoke(sender, EventArgs.Empty);
        }
        public static string Get(string key, params object?[] args) => Current.Get(key, args);
        public static string GetOrDefault(string key, string defaultText)
        {
            var value = Get(key);
            return value == key ? defaultText : value;
        }
    }
}
