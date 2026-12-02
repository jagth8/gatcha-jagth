using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class SeasonSchedulerTests
    {
        private static long T(string utc)
        {
            long ticks;
            Assert.IsTrue(DateWindow.TryParseTicks(utc, out ticks));
            return ticks;
        }

        private static SeasonWindow W(string id, string start, string end)
        {
            bool invalid;
            return new SeasonWindow(id, DateWindow.Parse(start, end, out invalid));
        }

        [Test]
        public void BezOkien_ZwracaCykl()
        {
            var list = new List<SeasonWindow> { W("A", "", ""), W("B", "", "") };
            Assert.AreEqual("B", SeasonScheduler.Resolve(list, "B", T("2026-12-02T00:00:00Z")));
        }

        [Test]
        public void NullLista_ZwracaCykl()
        {
            Assert.AreEqual("A", SeasonScheduler.Resolve(null, "A", 0));
            Assert.AreEqual(string.Empty, SeasonScheduler.Resolve(null, null, 0));
        }

        [Test]
        public void OtwarteOkno_WygrywaZCyklem()
        {
            var list = new List<SeasonWindow> { W("ZIMA", "2026-12-01T00:00:00Z", "2026-12-08T00:00:00Z") };
            Assert.AreEqual("ZIMA", SeasonScheduler.Resolve(list, "LATO", T("2026-12-02T00:00:00Z")));
        }

        [Test]
        public void ZamknieteOkno_WracaDoCyklu()
        {
            var list = new List<SeasonWindow> { W("ZIMA", "2026-12-01T00:00:00Z", "2026-12-08T00:00:00Z") };
            Assert.AreEqual("LATO", SeasonScheduler.Resolve(list, "LATO", T("2026-12-09T00:00:00Z")));
            Assert.AreEqual("LATO", SeasonScheduler.Resolve(list, "LATO", T("2026-11-30T23:59:59Z")));
        }

        [Test]
        public void DwaOtwarte_WygrywaPozniejszyPoczatek()
        {
            var list = new List<SeasonWindow>
            {
                W("A", "2026-12-01T00:00:00Z", "2026-12-31T00:00:00Z"),
                W("B", "2026-12-10T00:00:00Z", "2026-12-31T00:00:00Z")
            };
            Assert.AreEqual("B", SeasonScheduler.Resolve(list, "", T("2026-12-15T00:00:00Z")));
            Assert.AreEqual("A", SeasonScheduler.Resolve(list, "", T("2026-12-05T00:00:00Z")));
        }

        [Test]
        public void RemisPoczatku_WygrywaPierwszaZListy()
        {
            var list = new List<SeasonWindow>
            {
                W("A", "2026-12-01T00:00:00Z", ""),
                W("B", "2026-12-01T00:00:00Z", "")
            };
            Assert.AreEqual("A", SeasonScheduler.Resolve(list, "", T("2026-12-02T00:00:00Z")));
        }

        [Test]
        public void OknoBezPoczatku_JestNajslabsze()
        {
            var list = new List<SeasonWindow>
            {
                W("A", "", "2026-12-31T00:00:00Z"),
                W("B", "2026-12-01T00:00:00Z", "")
            };
            Assert.AreEqual("B", SeasonScheduler.Resolve(list, "", T("2026-12-02T00:00:00Z")));
        }

        [Test]
        public void NiepoprawnaData_TraktowanaJakBrakKalendarza()
        {
            var list = new List<SeasonWindow> { W("A", "zle", "2026-12-31T00:00:00Z") };
            Assert.AreEqual("LATO", SeasonScheduler.Resolve(list, "LATO", T("2026-12-02T00:00:00Z")));
        }
    }
}
