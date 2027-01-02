using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IsleOfByte.Localization
{
    public sealed class MemoryCatalogue : ITranslationCatalogue
    {
        private readonly Dictionary<string, Dictionary<string, string>> _languages =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        public MemoryCatalogue(IEnumerable<KeyValuePair<string, IReadOnlyDictionary<string, string>>> languages)
        {
            if (languages == null) throw new ArgumentNullException(nameof(languages));
            foreach (var language in languages)
            {
                var name = CultureInfo.GetCultureInfo(language.Key).Name;
                if (name.Length == 0) throw new ArgumentException("Language must be named.");
                var entries = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var pair in language.Value)
                {
                    if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null)
                        throw new ArgumentException("Invalid translation entry.");
                    entries.Add(pair.Key, pair.Value);
                }
                _languages.Add(name, entries);
            }
            if (_languages.Count == 0) throw new ArgumentException("Catalogue is empty.");
            Languages = Array.AsReadOnly(_languages.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray());
        }
        public IReadOnlyCollection<string> Languages { get; }
        public IReadOnlyCollection<string> Keys(string language) =>
            _languages.TryGetValue(language, out var entries)
                ? Array.AsReadOnly(entries.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray())
                : Array.Empty<string>();
        public bool TryGet(string language, string key, out string text)
        {
            if (_languages.TryGetValue(language, out var entries) && entries.TryGetValue(key, out var found))
            { text = found; return true; }
            text = string.Empty;
            return false;
        }
    }
}
