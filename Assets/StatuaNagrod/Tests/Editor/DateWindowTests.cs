using System;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class DateWindowTests
    {
        private static long T(int y, int m, int d, int h = 0, int min = 0, int s = 0)
        {
            return new DateTime(y, m, d, h, min, s, DateTimeKind.Utc).Ticks;
        }

        [Test]
        public void PusteDaty_ZawszeOtwarte()
        {
            bool invalid;
            DateWindow w = DateWindow.Parse("", null, out invalid);
            Assert.IsFalse(invalid);
            Assert.IsTrue(w.IsOpenAt(T(2000, 1, 1)));
            Assert.IsTrue(w.IsOpenAt(T(2100, 1, 1)));
        }

        [Test]
        public void TylkoStart_PrzedZamkniete_PoOtwarte()
        {
            bool invalid;
            DateWindow w = DateWindow.Parse("2026-12-01T00:00:00Z", "", out invalid);
            Assert.IsFalse(w.IsOpenAt(T(2026, 11, 30, 23, 59, 59)));
            Assert.IsTrue(w.IsOpenAt(T(2026, 12, 1)));
        }

        [Test]
        public void TylkoKoniec_DoOtwarte_PoZamkniete()
        {
            bool invalid;
            DateWindow w = DateWindow.Parse(null, "2026-12-31T23:59:59Z", out invalid);
            Assert.IsTrue(w.IsOpenAt(T(2026, 12, 31, 23, 59, 59)));
            Assert.IsFalse(w.IsOpenAt(T(2027, 1, 1)));
        }

        [Test]
        public void OdDo_TylkoWewnatrz()
        {
            bool invalid;
            DateWindow w = DateWindow.Parse("2026-12-01T00:00:00Z", "2026-12-08T00:00:00Z", out invalid);
            Assert.IsFalse(invalid);
            Assert.IsFalse(w.IsOpenAt(T(2026, 11, 30)));
            Assert.IsTrue(w.IsOpenAt(T(2026, 12, 4)));
            Assert.IsFalse(w.IsOpenAt(T(2026, 12, 9)));
        }

        [Test]
        public void ZlyTekst_NieprawidloweIOtwarte()
        {
            bool invalid;
            DateWindow w = DateWindow.Parse("jutro", "", out invalid);
            Assert.IsTrue(invalid);
            Assert.IsTrue(w.IsOpenAt(T(2026, 1, 1)));
        }

        [Test]
        public void KoniecPrzedPoczatkiem_NieprawidloweIOtwarte()
        {
            bool invalid;
            DateWindow w = DateWindow.Parse("2026-12-08T00:00:00Z", "2026-12-01T00:00:00Z", out invalid);
            Assert.IsTrue(invalid);
            Assert.IsTrue(w.IsOpenAt(T(2026, 12, 4)));
        }

        [Test]
        public void ToText_TryParseTicks_Odwracalne()
        {
            long ticks = T(2026, 12, 2, 10, 30, 0);
            long back;
            Assert.IsTrue(DateWindow.TryParseTicks(DateWindow.ToText(ticks), out back));
            Assert.AreEqual(ticks, back);
        }
    }
}
