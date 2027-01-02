using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace IsleOfByte.Localization.Unity.Tests
{
    public sealed class LocalizedTextTests
    {
        [UnityTest]
        public IEnumerator BindingUpdatesAndResubscribes()
        {
            var de = new TextAsset("{\"language\":\"de\",\"texts\":{\"amount\":\"Betrag: {0:N2}\",\"done\":\"Fertig\"}}");
            var en = new TextAsset("{\"language\":\"en\",\"texts\":{\"amount\":\"Amount: {0:N2}\",\"done\":\"Done\"}}");
            var root = new GameObject("Localization test canvas", typeof(Canvas));
            root.SetActive(false);

            try
            {
                var context = root.AddComponent<LocalizationContext>();
                context.Initialize(new AppLocalization(UnityJsonCatalogueLoader.Load(new[] { de, en }),
                    "en", new LocalizationPreferences("en", "en-GB")));

                var child = new GameObject("Text", typeof(RectTransform));
                child.transform.SetParent(root.transform, false);
                var target = child.AddComponent<TextMeshProUGUI>();
                var binding = child.AddComponent<LocalizedText>();
                binding.Bind(context, target, "amount", 1234.5m);
                root.SetActive(true);
                yield return null;

                Assert.That(target.text, Is.EqualTo("Amount: 1,234.50"));
                context.SetLanguage("de");
                Assert.That(target.text, Is.EqualTo("Betrag: 1,234.50"));
                context.SetRegionalCulture("de-DE");
                Assert.That(target.text, Is.EqualTo("Betrag: 1.234,50"));
                binding.SetArguments(2.5m);
                Assert.That(target.text, Is.EqualTo("Betrag: 2,50"));

                child.SetActive(false);
                context.SetLanguage("en");
                Assert.That(target.text, Is.EqualTo("Betrag: 2,50"));
                child.SetActive(true);
                Assert.That(target.text, Is.EqualTo("Amount: 2,50"));
                binding.SetMessage("done");
                Assert.That(target.text, Is.EqualTo("Done"));

                UnityEngine.Object.Destroy(child);
                yield return null;
                context.SetLanguage("de");
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(de);
                UnityEngine.Object.Destroy(en);
            }
        }
    }
}
