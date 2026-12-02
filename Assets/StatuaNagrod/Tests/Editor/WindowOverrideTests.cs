using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class WindowOverrideTests
    {
        private static readonly long Now = new System.DateTime(2026, 12, 2, 10, 0, 0, System.DateTimeKind.Utc).Ticks;

        private const string Header = "{\"version\":1,\"serverTimeUtc\":\"2026-12-02T10:00:00Z\",\"keys\":[],";

        [Test]
        public void Feed_CzytaOknaPorIBanerow()
        {
            string json = Header +
                "\"seasons\":[{\"id\":\"zima\",\"startUtc\":\"2026-12-01T00:00:00Z\",\"endUtc\":\"2026-12-08T23:59:59Z\"}]," +
                "\"banners\":[{\"id\":\"b1\",\"startUtc\":\"\",\"endUtc\":\"2026-12-31T23:59:59Z\"}]}";

            EventKeyFeedResult r = EventKeyFeedParser.Parse(json, Now);

            Assert.IsTrue(r.Ok);
            Assert.AreEqual(1, r.SeasonWindows.Count);
            Assert.AreEqual("zima", r.SeasonWindows[0].id);
            Assert.AreEqual("2026-12-01T00:00:00Z", r.SeasonWindows[0].startUtc);
            Assert.AreEqual(1, r.BannerWindows.Count);
            Assert.AreEqual(string.Empty, r.BannerWindows[0].startUtc);
        }

        [Test]
        public void Feed_BezOkien_DajePusteListy()
        {
            EventKeyFeedResult r = EventKeyFeedParser.Parse(Header.TrimEnd(',') + "}", Now);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(0, r.SeasonWindows.Count);
            Assert.AreEqual(0, r.BannerWindows.Count);
        }

        [Test]
        public void Feed_ZlyWpis_JestPomijanyZOstrzezeniem()
        {
            string json = Header +
                "\"seasons\":[{\"id\":\"\",\"startUtc\":\"\",\"endUtc\":\"\"},{\"id\":\"a\",\"startUtc\":\"zle\",\"endUtc\":\"\"}," +
                "{\"id\":\"b\",\"startUtc\":\"2026-12-09T00:00:00Z\",\"endUtc\":\"2026-12-01T00:00:00Z\"},{\"id\":\"ok\",\"startUtc\":\"\",\"endUtc\":\"\"}]}";

            EventKeyFeedResult r = EventKeyFeedParser.Parse(json, Now);

            Assert.IsTrue(r.Ok);
            Assert.AreEqual(1, r.SeasonWindows.Count);
            Assert.AreEqual("ok", r.SeasonWindows[0].id);
            Assert.GreaterOrEqual(r.Warnings.Count, 3);
        }

        [Test]
        public void Feed_PrzesuwaDatyORoznicheZegarow()
        {
            // Serwer: 10:00, urządzenie: 11:00 (różnica -1 h), więc okno od 12:00 serwera = 13:00 urządzenia.
            long deviceNow = Now + System.TimeSpan.FromHours(1).Ticks;
            string json = Header + "\"seasons\":[{\"id\":\"z\",\"startUtc\":\"2026-12-02T12:00:00Z\",\"endUtc\":\"\"}]}";

            EventKeyFeedResult r = EventKeyFeedParser.Parse(json, deviceNow);

            Assert.AreEqual("2026-12-02T13:00:00Z", r.SeasonWindows[0].startUtc);
        }

        [Test]
        public void Stan_SetNadpisujeIstniejace_ISanitizeOdrzucaZle()
        {
            var state = new PlayerState();
            state.SetSeasonOverride("z", "2026-12-01T00:00:00Z", "");
            state.SetSeasonOverride("z", "2026-12-02T00:00:00Z", "");
            Assert.AreEqual(1, state.seasonOverrides.Count);
            Assert.AreEqual("2026-12-02T00:00:00Z", state.FindSeasonOverride("z").startUtc);

            state.bannerOverrides.Add(new WindowOverrideEntry { id = "zly", startUtc = "bzdura", endUtc = "" });
            state.Sanitize();
            Assert.AreEqual(1, state.seasonOverrides.Count);
            Assert.AreEqual(0, state.bannerOverrides.Count);
        }

        [Test]
        public void Stan_CloneKopiujeNadpisania()
        {
            var state = new PlayerState();
            state.SetBannerOverride("b", "", "2026-12-31T00:00:00Z");
            PlayerState copy = state.Clone();
            state.bannerOverrides[0].endUtc = "";
            Assert.AreEqual("2026-12-31T00:00:00Z", copy.FindBannerOverride("b").endUtc);
        }
    }
}
