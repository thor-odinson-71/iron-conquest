using System;
using NUnit.Framework;
using UnityEngine;

namespace IsleOfByte.Localization.Unity.Tests
{
    public sealed class LocalizationContextTests
    {
        [Test]
        public void LanguageAndRegionRemainIndependent()
        {
            var de = new TextAsset("{\"language\":\"de\",\"texts\":{\"amount\":\"Betrag: {0:N2}\"}}");
            var en = new TextAsset("{\"language\":\"en\",\"texts\":{\"amount\":\"Amount: {0:N2}\"}}");
            var root = new GameObject("Localization context test");
            try
            {
                var context = root.AddComponent<LocalizationContext>();
                var service = new AppLocalization(UnityJsonCatalogueLoader.Load(new[] { de, en }),
                    "en", new LocalizationPreferences("en", "en-GB"));
                context.Initialize(service);
                Assert.That(context.Get("amount", 1234.5m), Is.EqualTo("Amount: 1,234.50"));
                context.SetLanguage("de");
                Assert.That(context.Get("amount", 1234.5m), Is.EqualTo("Betrag: 1,234.50"));
                context.SetRegionalCulture("de-DE");
                Assert.That(context.Get("amount", 1234.5m), Is.EqualTo("Betrag: 1.234,50"));
                Assert.That(context.Get("missing"), Is.EqualTo("missing"));
                Assert.Throws<ArgumentException>(() => context.SetLanguage("es"));
                Assert.That(context.Service.Preferences.ApplicationLanguage, Is.EqualTo("de"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(de);
                UnityEngine.Object.DestroyImmediate(en);
            }
        }
    }
}
