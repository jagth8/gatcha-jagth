using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    public class BannerUnlockTests
    {
        private static PlayerStateHolder_Stub NewHolder()
        {
            return new PlayerStateHolder_Stub();
        }

        // Logika odblokowania leży w PlayerState (HasActiveEventKey); holder tylko ją wywołuje.
        private sealed class PlayerStateHolder_Stub
        {
            public readonly PlayerState State = new PlayerState();

            public bool IsUnlocked(string requiredKey, long now)
            {
                return string.IsNullOrEmpty(requiredKey) || State.HasActiveEventKey(requiredKey, now);
            }
        }

        [Test]
        public void BanerBezWymaganegoKlucza_JestZawszeDostepny()
        {
            Assert.IsTrue(NewHolder().IsUnlocked("", 0));
        }

        [Test]
        public void BanerZKluczem_ZablokowanyBezKlucza_OdblokowanyZKluczem_ZablokowanyPoWygasnieciu()
        {
            var h = NewHolder();
            Assert.IsFalse(h.IsUnlocked("zima", 100));
            h.State.AddEventKey(new EventKeyEntry { keyId = "zima", expiresUtcTicks = 200 });
            Assert.IsTrue(h.IsUnlocked("zima", 100));
            Assert.IsFalse(h.IsUnlocked("zima", 200));
        }

        [Test]
        public void BannerDefinition_DomyslnieBezWymaganegoKlucza()
        {
            var banner = ScriptableObject.CreateInstance<BannerDefinition>();
            try
            {
                Assert.AreEqual(string.Empty, banner.RequiredEventKeyId);
            }
            finally
            {
                Object.DestroyImmediate(banner);
            }
        }
    }
}
