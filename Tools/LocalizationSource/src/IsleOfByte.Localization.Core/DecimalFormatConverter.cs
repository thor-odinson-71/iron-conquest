using System;
using System.Globalization;

namespace IsleOfByte.Localization
{
    public static class DecimalFormatConverter
    {
        // Explicit source culture is mandatory. Never guesses separators, rounds excess digits,
        // parses currency symbols, exponents, or silently accepts malformed thousands grouping.
        public static bool TryParseExact(string? text, CultureInfo sourceCulture, out decimal value)
        {
            if (sourceCulture == null) throw new ArgumentNullException(nameof(sourceCulture));
            value = 0m;
            if (text == null || text.Length > 128) return false;
            var raw = text.Trim();
            if (raw.Length == 0) return false;
            var nf = sourceCulture.NumberFormat;
            bool negative = false;
            if (nf.NegativeSign.Length > 0 && raw.StartsWith(nf.NegativeSign, StringComparison.Ordinal))
            { negative = true; raw = raw.Substring(nf.NegativeSign.Length); }
            else if (nf.PositiveSign.Length > 0 && raw.StartsWith(nf.PositiveSign, StringComparison.Ordinal))
                raw = raw.Substring(nf.PositiveSign.Length);
            if (raw.Length == 0) return false;
            string separator = nf.NumberDecimalSeparator, group = nf.NumberGroupSeparator;
            if (separator.Length == 0 || separator == group) return false;
            var parts = raw.Split(new[] { separator }, StringSplitOptions.None);
            if (parts.Length > 2) return false;
            string whole = parts[0], fraction = parts.Length == 2 ? parts[1] : "";
            if (parts.Length == 2 && !Digits(fraction)) return false;
            if (whole.Length == 0)
            {
                if (fraction.Length == 0) return false;
                whole = "0";
            }
            else if (group.Length > 0 && whole.Contains(group))
            {
                var groups = whole.Split(new[] { group }, StringSplitOptions.None);
                if (!ValidGroups(groups, nf.NumberGroupSizes)) return false;
                whole = string.Concat(groups);
            }
            else if (!Digits(whole)) return false;
            var normalized = (negative ? "-" : "") + whole + (fraction.Length == 0 ? "" : "." + fraction);
            if (!decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var candidate)) return false;
            var canonical = whole.TrimStart('0');
            if (canonical.Length == 0) canonical = "0";
            var significantFraction = fraction.TrimEnd('0');
            if (significantFraction.Length != 0) canonical += "." + significantFraction;
            if (Math.Abs(candidate).ToString("0.############################", CultureInfo.InvariantCulture) != canonical)
                return false; // Decimal.TryParse may round nonrepresentable inputs; reject that.
            value = candidate;
            return true;
        }

        public static bool TryConvertExact(string? text, CultureInfo sourceCulture, CultureInfo targetCulture,
            out string converted, bool grouped = true)
        {
            if (targetCulture == null) throw new ArgumentNullException(nameof(targetCulture));
            converted = string.Empty;
            if (!TryParseExact(text, sourceCulture, out var value)) return false;
            var rendered = NumberFormatter.FormatExactDecimal(value, targetCulture, grouped);
            // Guard against unexpected format or precision changes on any runtime/culture.
            if (!TryParseExact(rendered, targetCulture, out var roundtrip) || roundtrip != value) return false;
            converted = rendered;
            return true;
        }

        private static bool Digits(string text)
        {
            if (text.Length == 0) return false;
            foreach (char c in text) if (c < '0' || c > '9') return false;
            return true;
        }

        private static bool ValidGroups(string[] groups, int[] sizes)
        {
            if (sizes.Length == 0 || sizes[0] <= 0) return false;
            for (int i = groups.Length - 1, position = 0; i >= 0; i--, position++)
            {
                if (!Digits(groups[i])) return false;
                var size = sizes[Math.Min(position, sizes.Length - 1)];
                if (i == 0)
                {
                    if (size > 0 && groups[i].Length > size) return false;
                }
                else if (size <= 0 || groups[i].Length != size) return false;
            }
            return true;
        }
    }
}
