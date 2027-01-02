using System;
using UnityEngine;

namespace IsleOfByte.Localization.Unity
{
    // One instance per UI scope. Initialization is lazy, so script execution order is irrelevant.
    [DisallowMultipleComponent]
    public sealed class LocalizationContext : MonoBehaviour
    {
        [SerializeField] private TextAsset[] catalogues = Array.Empty<TextAsset>();
        [SerializeField] private string fallbackLanguage = "en";
        [SerializeField] private string initialLanguage = "en";
        [SerializeField] private string initialRegionalCulture = "en-GB";

        private AppLocalization service;

        public AppLocalization Service
        {
            get
            {
                if (service == null)
                {
                    service = new AppLocalization(UnityJsonCatalogueLoader.Load(catalogues),
                        fallbackLanguage, new LocalizationPreferences(initialLanguage, initialRegionalCulture));
                }

                return service;
            }
        }

        // Hosts using an external provider can inject an instance before the first binding is enabled.
        public void Initialize(AppLocalization localization)
        {
            if (localization == null) throw new ArgumentNullException(nameof(localization));
            if (service != null && !ReferenceEquals(service, localization))
                throw new InvalidOperationException("The context is already initialized.");
            service = localization;
        }

        public void Apply(string language, string regionalCulture)
        {
            Service.Apply(new LocalizationPreferences(language, regionalCulture));
        }

        public void SetLanguage(string language)
        {
            Apply(language, Service.Preferences.RegionalCulture);
        }

        public void SetRegionalCulture(string regionalCulture)
        {
            Apply(Service.Preferences.ApplicationLanguage, regionalCulture);
        }

        public string Get(string key, params object[] arguments)
        {
            return Service.Get(key, arguments);
        }
    }
}
