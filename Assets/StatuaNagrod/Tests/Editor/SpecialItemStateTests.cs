using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class SpecialItemStateTests
    {
        [Test]
        public void AddSpecial_SumujeDuplikaty()
        {
            var s = new PlayerState();
            s.AddSpecial("klucz", 2);
            s.AddSpecial("klucz", 3);
            Assert.AreEqual(5, s.GetSpecialAmount("klucz"));
        }

        [Test]
        public void TryRemoveSpecial_OdmawiaPrzyZaMalejIlosciIBezZmian()
        {
            var s = new PlayerState();
            s.AddSpecial("klucz", 1);
            Assert.IsFalse(s.TryRemoveSpecial("klucz", 2));
            Assert.AreEqual(1, s.GetSpecialAmount("klucz"));
            Assert.IsTrue(s.TryRemoveSpecial("klucz", 1));
            Assert.AreEqual(0, s.specialItems.Count);
        }

        [Test]
        public void AddEventKey_BezDuplikatow_WygrywaPozniejszaData()
        {
            var s = new PlayerState();
            Assert.IsTrue(s.AddEventKey(new EventKeyEntry { keyId = "k", bannerId = "b", expiresUtcTicks = 100 }));
            Assert.IsFalse(s.AddEventKey(new EventKeyEntry { keyId = "k", bannerId = "b", expiresUtcTicks = 50 }));
            Assert.IsTrue(s.AddEventKey(new EventKeyEntry { keyId = "k", bannerId = "b", expiresUtcTicks = 200 }));
            Assert.AreEqual(1, s.eventKeys.Count);
            Assert.AreEqual(200, s.eventKeys[0].expiresUtcTicks);
        }

        [Test]
        public void PruneExpired_UsuwaTylkoWygasle()
        {
            var s = new PlayerState();
            s.AddEventKey(new EventKeyEntry { keyId = "a", expiresUtcTicks = 10 });
            s.AddEventKey(new EventKeyEntry { keyId = "b", expiresUtcTicks = 100 });
            Assert.AreEqual(1, s.PruneExpired(50));
            Assert.IsFalse(s.HasActiveEventKey("a", 5 + 50));
            Assert.IsTrue(s.HasActiveEventKey("b", 50));
        }

        [Test]
        public void HasActiveEventKey_PusteIdToFalse()
        {
            Assert.IsFalse(new PlayerState().HasActiveEventKey("", 0));
        }

        [Test]
        public void SanitizeICopy_ZachowujaNowePolaIOdrzucajaSmieci()
        {
            var s = new PlayerState();
            s.specialItems.Add(new SpecialItemEntry { itemId = "", amount = 5 });
            s.specialItems.Add(new SpecialItemEntry { itemId = "x", amount = 2 });
            s.specialItems.Add(null);
            s.eventKeys.Add(new EventKeyEntry { keyId = "k", bannerId = "b", expiresUtcTicks = 9 });
            s.eventKeys.Add(null);
            s.Sanitize();
            Assert.AreEqual(1, s.specialItems.Count);
            Assert.AreEqual(1, s.eventKeys.Count);

            PlayerState copy = s.Clone();
            copy.AddSpecial("x", 1);
            Assert.AreEqual(2, s.GetSpecialAmount("x"));
            Assert.AreEqual(3, copy.GetSpecialAmount("x"));
            Assert.AreEqual("b", copy.eventKeys[0].bannerId);
        }
    }
}
