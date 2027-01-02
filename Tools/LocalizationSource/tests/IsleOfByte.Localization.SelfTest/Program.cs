using System.Globalization;
using IsleOfByte.Localization;

int passed = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new Exception("FAIL " + description);
    Console.WriteLine("PASS " + description);
    passed++;
}
void Throws<T>(Action action, string description) where T : Exception
{
    try { action(); }
    catch (T) { Check(true, description); return; }
    throw new Exception("FAIL " + description);
}
CultureInfo de = CultureInfo.GetCultureInfo("de-DE");
CultureInfo en = CultureInfo.GetCultureInfo("en-GB");
CultureInfo es = CultureInfo.GetCultureInfo("es-ES");
var enEntries = new Dictionary<string, string> {
    ["Greeting"] = "Hello {0:N2}", ["Fallback"] = "Fallback", ["Empty"] = "",
    ["Enum.TestState.Active"] = "Active", ["Number"] = "{0:N2}"
};
var catalogue = new MemoryCatalogue(new Dictionary<string, IReadOnlyDictionary<string, string>> {
    ["en"] = enEntries,
    ["de"] = new Dictionary<string, string> { ["Greeting"] = "Hallo {0:N2}", ["Enum.TestState.Active"] = "Aktiv" },
    ["es"] = new Dictionary<string, string> { ["Greeting"] = "Hola {0:N2}" },
    ["de-AT"] = new Dictionary<string, string> { ["Greeting"] = "Servus {0:N2}" }
});
enEntries["Fallback"] = "Changed external dictionary";
var ambient = CultureInfo.CurrentCulture;
var ambientUi = CultureInfo.CurrentUICulture;
var loc = new AppLocalization(catalogue, "en", new LocalizationPreferences("de", "en-GB"));
Check(loc.Get("Greeting", 1234.56m) == "Hallo 1,234.56", "text language and regional format independent");
Check(loc.Get("Fallback") == "Fallback", "fallback and immutable catalogue");
Check(loc.Get("Empty") == "", "explicit empty translation is not missing");
Check(loc.Get("Missing", 17) == "Missing", "missing key remains visible");
Check(loc.GetForCulture("Greeting", de, en, 1234.56m) == "Hallo 1,234.56", "explicit parent language lookup");
Check(loc.GetForCulture("Greeting", CultureInfo.GetCultureInfo("de-AT"), en, 1m) == "Servus 1.00", "exact language before parent");
Check(!loc.HasExplicitTranslation("Greeting", de) && loc.HasExplicitTranslation("Greeting", CultureInfo.GetCultureInfo("de")), "explicit QA lookup without fallback");
Check(loc.GetForCulture("Fallback", CultureInfo.GetCultureInfo("fr-FR"), es) == "Fallback", "no system language fallback");
int events = 0, cultureEvents = 0, indexEvents = 0;
loc.SettingsChanged += (_, _) => events++;
loc.CultureChanged += (_, _) => cultureEvents++;
loc.PropertyChanged += (_, e) => { if (e.PropertyName == "Item[]") indexEvents++; };
loc.Apply(new LocalizationPreferences("de", "en-GB"));
Check(events == 0, "unchanged preferences do not notify");
loc.Apply(new LocalizationPreferences("es", "de-DE"));
Check(events == 1 && cultureEvents == 1 && indexEvents == 1, "one change signal per settings change");
Check(loc.Get("Greeting", 1234.56m) == "Hola 1.234,56", "new snapshot formats immediately");
Check(CultureInfo.CurrentCulture == ambient && CultureInfo.CurrentUICulture == ambientUi, "ambient cultures untouched");
Throws<ArgumentException>(() => loc.Apply(new LocalizationPreferences("fr", "de-DE")), "unsupported language rejected");
Throws<ArgumentException>(() => new LocalizationPreferences("de", "de"), "neutral formatting region rejected");
L.Configure(loc);
long rev = L.ChangeSignal.Revision;
loc.Apply(new LocalizationPreferences("de", "de-DE"));
Check(L.ChangeSignal.Revision == rev + 1, "facade change signal");
Check(EnumText.Format(TestState.Active) == "Aktiv", "enum lookup");
Check(EnumText.Format(TestState.Inactive, fallbackProvider: _ => "Custom") == "Custom", "enum fallback adapter");
var other = new AppLocalization(catalogue, "en", new LocalizationPreferences("en", "en-GB"));
L.Configure(other);
rev = L.ChangeSignal.Revision;
loc.Apply(new LocalizationPreferences("de", "en-GB"));
Check(L.ChangeSignal.Revision == rev, "old service unsubscribed");
Check(NumberFormatter.FormatDecimal(1234.56m) == "1,234.56", "formatter uses configured region");
Check(NumberFormatter.FormatFixedDecimal(1234.56m, 2, de) == "1234,56", "fixed without grouping");
Check(NumberFormatter.FormatInteger(1234, de) == "1.234", "integer");
Check(NumberFormatter.FormatAdaptiveDecimal(1.230000m, 2, 8, culture: en) == "1.23", "adaptive precision");
Check(NumberFormatter.FormatAdaptiveDecimal(1.00001234m, 2, 8, culture: en) == "1.00001234", "adaptive BTC-like precision");
Check(NumberFormatter.FormatSignedDecimal(12.5m, culture: en) == "+12.50", "signed amount");
Check(NumberFormatter.FormatDecimal(null, culture: de) == "—", "empty display");
Throws<ArgumentOutOfRangeException>(() => NumberFormatter.FormatAdaptiveDecimal(null, 9, 8), "invalid precision rejected on null");
var testPercent = (CultureInfo)en.Clone();
testPercent.NumberFormat.PercentPositivePattern = 1;
testPercent.NumberFormat.PercentNegativePattern = 1;
Check(NumberFormatter.FormatPercentPoints(2.5m, culture: testPercent) == "2.50%", "percentage points do not rescale");
Check(NumberFormatter.FormatPercentPoints(-2.5m, culture: testPercent) == "-2.50%", "negative percentage points");
Check(NumberFormatter.FormatRatioPercent(0.025m, culture: testPercent) == "2.50%", "ratio explicitly scales");
Check(DecimalFormatConverter.TryConvertExact("1.234,56", de, en, out string converted) && converted == "1,234.56", "de to en exact conversion");
Check(DecimalFormatConverter.TryParseExact("1.234", de, out var a) && a == 1234m, "source culture interprets grouping");
Check(DecimalFormatConverter.TryParseExact("1.234", en, out var b) && b == 1.234m, "source culture interprets decimal");
Check(!DecimalFormatConverter.TryParseExact("1,23", en, out _), "malformed grouping rejected");
Check(!DecimalFormatConverter.TryParseExact("1.234,5.6", de, out _), "misplaced separator rejected");
Check(!DecimalFormatConverter.TryParseExact("1e3", en, out _), "exponent not accepted");
Check(!DecimalFormatConverter.TryParseExact("1.000 EUR", de, out _), "currency text not accepted as number");
Check(DecimalFormatConverter.TryParseExact("-,125", de, out var c) && c == -0.125m, "leading decimal and sign");
Check(!DecimalFormatConverter.TryParseExact("1.00000000000000000000000000001", en, out _), "precision loss rejected");
Check(!DecimalFormatConverter.TryParseExact("79228162514264337593543950336", en, out _), "overflow rejected");
Check(DecimalFormatConverter.TryParseExact("0.0000000000000000000000000001", en, out var tiny) && tiny == 0.0000000000000000000000000001m, "smallest decimal scale accepted");
foreach (var value in new[] { decimal.MaxValue, decimal.MinValue, 0m, -1234.56789m, 0.0000000000000000000000000001m })
{
    string input = value.ToString("0.############################", CultureInfo.InvariantCulture);
    Check(DecimalFormatConverter.TryConvertExact(input, CultureInfo.InvariantCulture, de, out var localized)
        && DecimalFormatConverter.TryParseExact(localized, de, out var actual) && actual == value, "exact round-trip: " + input);
}
var indian = (CultureInfo)en.Clone();
indian.NumberFormat.NumberGroupSizes = new[] { 3, 2 };
Check(DecimalFormatConverter.TryParseExact("12,34,567.89", indian, out var indianValue) && indianValue == 1234567.89m, "nonuniform group sizes");
Check(!DecimalFormatConverter.TryParseExact("1,234,567.89", indian, out _), "nonuniform group validation");
Console.WriteLine($"LOC-01/02: {passed} checks passed.");
