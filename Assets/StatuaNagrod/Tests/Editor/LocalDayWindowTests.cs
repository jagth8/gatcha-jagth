using System;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class LocalDayWindowTests
    {
        private static TimeZoneInfo Zone(int hours)
        {
            return TimeZoneInfo.CreateCustomTimeZone("test" + hours, TimeSpan.FromHours(hours), "t", "t");
        }

        private static long Utc(int y, int m, int d, int h, int min = 0, int sec = 0)
        {
            return new DateTime(y, m, d, h, min, sec, DateTimeKind.Utc).Ticks;
        }

        [Test]
        public void Puste_NieMaOkna_ANieBlad()
        {
            bool invalid;
            DateWindow w = LocalDayWindow.Create("", 7, 7, Zone(1), out invalid);
            Assert.IsFalse(invalid);
            Assert.IsFalse(w.HasStart);
        }

        [Test]
        public void ZlaData_Niepoprawna()
        {
            bool invalid;
            LocalDayWindow.Create("2026/12/01", 7, 7, Zone(1), out invalid);
            Assert.IsTrue(invalid);
        }

        [Test]
        public void StrefaPlus1_Start7Lokalnie_To6Utc()
        {
            bool invalid;
            DateWindow w = LocalDayWindow.Create("2026-12-01", 7, 7, Zone(1), out invalid);
            Assert.AreEqual(Utc(2026, 12, 1, 6), w.StartTicks);
            // 7 dni: koniec sekundę przed 2026-12-08 07:00 lokalnie = 05:59:59 UTC.
            Assert.AreEqual(Utc(2026, 12, 8, 5, 59, 59), w.EndTicks);
        }

        [Test]
        public void RoznaStrefa_DajeInnaChwileUtc()
        {
            bool invalid;
            DateWindow tokyo = LocalDayWindow.Create("2026-12-01", 1, 7, Zone(9), out invalid);
            DateWindow ny = LocalDayWindow.Create("2026-12-01", 1, 7, Zone(-5), out invalid);
            Assert.AreEqual(Utc(2026, 11, 30, 22), tokyo.StartTicks);
            Assert.AreEqual(Utc(2026, 12, 1, 12), ny.StartTicks);
        }

        [Test]
        public void ZeroDni_BezKonca()
        {
            bool invalid;
            DateWindow w = LocalDayWindow.Create("2026-12-01", 0, 7, Zone(0), out invalid);
            Assert.IsTrue(w.HasStart);
            Assert.IsFalse(w.HasEnd);
        }

        [Test]
        public void Okno_OtwarteTylkoWTrakcieTrwania()
        {
            bool invalid;
            DateWindow w = LocalDayWindow.Create("2026-12-01", 7, 7, Zone(1), out invalid);
            Assert.IsFalse(w.IsOpenAt(Utc(2026, 12, 1, 5, 59, 59)));
            Assert.IsTrue(w.IsOpenAt(Utc(2026, 12, 1, 6)));
            Assert.IsTrue(w.IsOpenAt(Utc(2026, 12, 8, 5, 59, 59)));
            Assert.IsFalse(w.IsOpenAt(Utc(2026, 12, 8, 6)));
        }

        [Test]
        public void GodzinaPozaZakresem_JestObcinana()
        {
            bool invalid;
            DateWindow w = LocalDayWindow.Create("2026-12-01", 1, 99, Zone(0), out invalid);
            Assert.AreEqual(Utc(2026, 12, 1, 23), w.StartTicks);
        }
    }
}
