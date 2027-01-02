using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace IsleOfByte.Localization.Unity
{
    public static class UnityJsonCatalogueLoader
    {
        public static MemoryCatalogue Load(IEnumerable<TextAsset> assets)
        {
            if (assets == null) throw new ArgumentNullException(nameof(assets));

            var languages = new List<KeyValuePair<string, IReadOnlyDictionary<string, string>>>();
            foreach (var asset in assets)
            {
                if (asset == null) throw new ArgumentException("Missing catalogue asset.", nameof(assets));
                try
                {
                    var document = JObject.Parse(asset.text, new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });
                    var languageToken = document["language"];
                    if (languageToken == null || languageToken.Type != JTokenType.String ||
                        string.IsNullOrWhiteSpace((string)languageToken))
                        throw new FormatException("A language code is required.");

                    if (!(document["texts"] is JObject translations))
                        throw new FormatException("A texts object is required.");

                    var entries = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (var property in translations.Properties())
                    {
                        if (string.IsNullOrWhiteSpace(property.Name) ||
                            property.Value.Type != JTokenType.String)
                            throw new FormatException("Invalid translation: " + property.Name);
                        entries.Add(property.Name, (string)property.Value);
                    }

                    languages.Add(new KeyValuePair<string, IReadOnlyDictionary<string, string>>(
                        (string)languageToken, entries));
                }
                catch (Exception ex) when (ex is Newtonsoft.Json.JsonException ||
                    ex is ArgumentException || ex is FormatException)
                {
                    throw new FormatException("Invalid catalogue '" + asset.name + "': " + ex.Message, ex);
                }
            }

            return new MemoryCatalogue(languages);
        }
    }
}
