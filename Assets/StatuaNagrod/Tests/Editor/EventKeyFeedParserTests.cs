using System;
using System.Text;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class EventKeyFeedParserTests
    {
        private static readonly long Now = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc).Ticks;

        private const string Good =
            "{\"version\":1,\"serverTimeUtc\":\"2026-12-02T10:00:00Z\",\"keys\":[" +
            "{\"id\":\"zima\",\"name\":\"Klucz zimy\",\"bannerId\":\"b_zima\",\"expiresUtc\":\"2026-12-31T23:59:59Z\"}]}";

        [Test]
        public void Parse_PoprawnyFeed()
        {
            EventKeyFeedResult r = EventKeyFeedParser.Parse(Good, Now);
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(1, r.Keys.Count);
            Assert.AreEqual("zima", r.Keys[0].keyId);
            Assert.AreEqual("b_zima", r.Keys[0].bannerId);
            Assert.AreEqual(new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc).Ticks, r.Keys[0].expiresUtcTicks);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("to nie json")]
        [TestCase("{\"version\":2,\"keys\":[]}")]
        [TestCase("{}")]
        public void Parse_ZlyPlik_NieOkIBezWyjatku(string json)
        {
            EventKeyFeedResult r = EventKeyFeedParser.Parse(json, Now);
            Assert.IsFalse(r.Ok);
            Assert.IsNotEmpty(r.Message);
            Assert.AreEqual(0, r.Keys.Count);
        }

        [Test]
        public void Parse_ZaDuzyPlik_Odrzucony()
        {
            string big = "{\"version\":1,\"keys\":[],\"pad\":\"" + new string('x', 70 * 1024) + "\"}";
            Assert.IsFalse(EventKeyFeedParser.Parse(big, Now).Ok);
        }

        [Test]
        public void Parse_PonadLimitKluczy_UcinaDo200()
        {
            var sb = new StringBuilder("{\"version\":1,\"keys\":[");
            for (int i = 0; i < 250; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("{\"id\":\"k").Append(i).Append("\",\"expiresUtc\":\"2030-01-01T00:00:00Z\"}");
            }
            sb.Append("]}");
            EventKeyFeedResult r = EventKeyFeedParser.Parse(sb.ToString(), Now);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(200, r.Keys.Count);
            Assert.IsNotEmpty(r.Warnings);
        }

        [Test]
        public void Parse_PomijaKluczeBezIdZPrzeszloscIZlaData()
        {
            string json = "{\"version\":1,\"keys\":[" +
                "{\"id\":\"\",\"expiresUtc\":\"2030-01-01T00:00:00Z\"}," +
                "{\"id\":\"stary\",\"expiresUtc\":\"2020-01-01T00:00:00Z\"}," +
                "{\"id\":\"zly\",\"expiresUtc\":\"jutro\"}," +
                "{\"id\":\"ok\",\"expiresUtc\":\"2030-01-01T00:00:00Z\"}]}";
            EventKeyFeedResult r = EventKeyFeedParser.Parse(json, Now);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(1, r.Keys.Count);
            Assert.AreEqual("ok", r.Keys[0].keyId);
            Assert.AreEqual(3, r.Warnings.Count);
        }

        [Test]
        public void Parse_KalibrujeZegarWgSerwera()
        {
            // Zegar urządzenia chodzi 2 godziny do przodu względem serwera.
            long localNow = Now + TimeSpan.FromHours(2).Ticks;
            EventKeyFeedResult r = EventKeyFeedParser.Parse(Good, localNow);
            long serverExpiry = new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc).Ticks;
            Assert.AreEqual(serverExpiry + TimeSpan.FromHours(2).Ticks, r.Keys[0].expiresUtcTicks);
        }

        [Test]
        public void Parse_KluczWygasajacyWChwiliSerweraJestPomijany()
        {
            string json = "{\"version\":1,\"serverTimeUtc\":\"2026-12-02T10:00:00Z\",\"keys\":[" +
                "{\"id\":\"k\",\"expiresUtc\":\"2026-12-02T10:00:00Z\"}]}";
            Assert.AreEqual(0, EventKeyFeedParser.Parse(json, Now).Keys.Count);
        }
    }
}
