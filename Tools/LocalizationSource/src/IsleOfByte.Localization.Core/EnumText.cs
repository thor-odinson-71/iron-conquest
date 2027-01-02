using System;

namespace IsleOfByte.Localization
{
    public static class EnumText
    {
        public static string Format(object? value, IAppLocalization? localization = null, Func<Enum, string?>? fallbackProvider = null)
        {
            if (!(value is Enum enumValue)) return value?.ToString() ?? string.Empty;
            var fallback = fallbackProvider?.Invoke(enumValue) ?? enumValue.ToString();
            var key = "Enum." + enumValue.GetType().Name + "." + enumValue;
            var text = (localization ?? L.Current).Get(key);
            return text == key ? fallback : text;
        }
    }
}
