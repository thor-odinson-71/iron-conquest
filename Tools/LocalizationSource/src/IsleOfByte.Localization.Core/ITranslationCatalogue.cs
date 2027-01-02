using System.Collections.Generic;

namespace IsleOfByte.Localization
{
    // Providers must perform exact lookups; language fallback is the service's responsibility.
    public interface ITranslationCatalogue
    {
        IReadOnlyCollection<string> Languages { get; }
        IReadOnlyCollection<string> Keys(string language);
        bool TryGet(string language, string key, out string text);
    }
}
