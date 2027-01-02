using System;
using NUnit.Framework;
using UnityEngine;

namespace IsleOfByte.Localization.Unity.Tests
{
    public sealed class CatalogueLoaderTests
    {
        [Test]
        public void PreservesEmptyAndUnicode()
        {
            var asset = new TextAsset("{\"language\":\"de\",\"texts\":{\"x\":\"Grüße\",\"empty\":\"\"}}");
            try
            {
                var catalogue = UnityJsonCatalogueLoader.Load(new[] { asset });
                Assert.That(catalogue.TryGet("de", "x", out var value), Is.True);
                Assert.That(value, Is.EqualTo("Grüße"));
                Assert.That(catalogue.TryGet("de", "empty", out value), Is.True);
                Assert.That(value, Is.Empty);
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [TestCase("{\"language\":\"de\",\"texts\":{\"x\":\"a\",\"x\":\"b\"}}")]
        [TestCase("{\"language\":\"de\",\"texts\":{\"x\":null}}")]
        [TestCase("{\"language\":\"de\",\"texts\":{\"x\":42}}")]
        [TestCase("{\"language\":\"de\",\"texts\":[]}")]
        [TestCase("{\"texts\":{}}")]
        public void RejectsInvalidCatalogue(string json)
        {
            var asset = new TextAsset(json);
            try
            {
                Assert.Throws<FormatException>(() => UnityJsonCatalogueLoader.Load(new[] { asset }));
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void RejectsDuplicateLanguage()
        {
            var asset = new TextAsset("{\"language\":\"de\",\"texts\":{}}");
            try
            {
                Assert.Throws<ArgumentException>(() => UnityJsonCatalogueLoader.Load(new[] { asset, asset }));
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }
    }
}
