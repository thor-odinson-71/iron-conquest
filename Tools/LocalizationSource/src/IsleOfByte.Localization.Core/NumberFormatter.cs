using System;
using System.Globalization;

namespace IsleOfByte.Localization
{
    public static class NumberFormatter
    {
        public const string EmptyDisplay = "—";
        private static CultureInfo Culture(CultureInfo? culture) => culture ?? L.FormattingCulture;
        private static void ValidatePlaces(int minimum, int maximum)
        {
            if (minimum < 0 || minimum > 28) throw new ArgumentOutOfRangeException(nameof(minimum));
            if (maximum < minimum || maximum > 28) throw new ArgumentOutOfRangeException(nameof(maximum));
        }
        private static string Pattern(int minimum, int maximum, bool grouped)
        {
            ValidatePlaces(minimum, maximum);
            return (grouped ? "#,##0" : "0") + (maximum == 0 ? "" : "." + new string('0', minimum) + new string('#', maximum - minimum));
        }
        public static string FormatDecimal(decimal? value, int decimalPlaces = 2, CultureInfo? culture = null)
        {
            ValidatePlaces(decimalPlaces, decimalPlaces);
            return value?.ToString("N" + decimalPlaces.ToString(CultureInfo.InvariantCulture), Culture(culture)) ?? EmptyDisplay;
        }
        public static string FormatFixedDecimal(decimal? value, int decimalPlaces = 2, CultureInfo? culture = null)
        {
            ValidatePlaces(decimalPlaces, decimalPlaces);
            return value?.ToString("F" + decimalPlaces.ToString(CultureInfo.InvariantCulture), Culture(culture)) ?? EmptyDisplay;
        }
        public static string FormatInteger(long? value, CultureInfo? culture = null) =>
            value?.ToString("N0", Culture(culture)) ?? EmptyDisplay;
        public static string FormatExactDecimal(decimal? value, CultureInfo? culture = null, bool grouped = true) =>
            value?.ToString(Pattern(0, 28, grouped), Culture(culture)) ?? EmptyDisplay;
        public static string FormatAdaptiveDecimal(decimal? value, int minimumPlaces = 2,
            int maximumPlaces = 8, bool grouped = true, CultureInfo? culture = null) =>
            value?.ToString(Pattern(minimumPlaces, maximumPlaces, grouped), Culture(culture)) ?? ValidateEmpty(minimumPlaces, maximumPlaces);
        private static string ValidateEmpty(int min, int max) { ValidatePlaces(min, max); return EmptyDisplay; }
        public static string FormatSignedDecimal(decimal? value, int minimumPlaces = 2,
            int maximumPlaces = 8, CultureInfo? culture = null)
        {
            var pattern = Pattern(minimumPlaces, maximumPlaces, true);
            return value?.ToString("+" + pattern + ";-" + pattern + ";" + pattern, Culture(culture)) ?? EmptyDisplay;
        }
        // Percentage points: 2.5 = 2.5%, not a ratio. Rendering never rescales the decimal.
        public static string FormatPercentPoints(decimal? value, int minimumPlaces = 2,
            int maximumPlaces = 2, bool grouped = true, CultureInfo? culture = null)
        {
            var pattern = Pattern(minimumPlaces, maximumPlaces, grouped);
            if (!value.HasValue) return EmptyDisplay;
            var n = Culture(culture).NumberFormat;
            var f = (NumberFormatInfo)n.Clone();
            f.NumberDecimalSeparator = n.PercentDecimalSeparator;
            f.NumberGroupSeparator = n.PercentGroupSeparator;
            f.NumberGroupSizes = n.PercentGroupSizes;
            string amount = Math.Abs(value.Value).ToString(pattern, f);
            string symbol = n.PercentSymbol, sign = n.NegativeSign;
            if (value.Value >= 0)
            {
                switch (n.PercentPositivePattern)
                {
                    case 0: return amount + " " + symbol;
                    case 1: return amount + symbol;
                    case 2: return symbol + amount;
                    case 3: return symbol + " " + amount;
                    default: throw new InvalidOperationException("Unknown percent pattern.");
                }
            }
            switch (n.PercentNegativePattern)
            {
                case 0: return sign + amount + " " + symbol;
                case 1: return sign + amount + symbol;
                case 2: return sign + symbol + amount;
                case 3: return symbol + sign + amount;
                case 4: return symbol + amount + sign;
                case 5: return amount + sign + symbol;
                case 6: return amount + symbol + sign;
                case 7: return sign + symbol + " " + amount;
                case 8: return amount + " " + symbol + sign;
                case 9: return symbol + " " + amount + sign;
                case 10: return symbol + " " + sign + amount;
                case 11: return amount + sign + " " + symbol;
                default: throw new InvalidOperationException("Unknown percent pattern.");
            }
        }
        // Ratio: 0.025 = 2.5%. Separate API makes the unit explicit.
        public static string FormatRatioPercent(decimal? ratio, int decimalPlaces = 2, CultureInfo? culture = null)
        {
            ValidatePlaces(decimalPlaces, decimalPlaces);
            return ratio?.ToString("P" + decimalPlaces.ToString(CultureInfo.InvariantCulture), Culture(culture)) ?? EmptyDisplay;
        }
    }
}
