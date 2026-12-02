using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    public class BannerScheduleTests
    {
        private BannerDefinition banner;

        [SetUp]
        public void SetUp()
        {
            banner = ScriptableObject.CreateInstance<BannerDefinition>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(banner);
        }

        private void Set(string start, string end)
        {
            var so = new SerializedObject(banner);
            so.FindProperty("startUtc").stringValue = start;
            so.FindProperty("endUtc").stringValue = end;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static long T(int y, int m, int d)
        {
            return new DateTime(y, m, d, 12, 0, 0, DateTimeKind.Utc).Ticks;
        }

        [Test]
        public void BezDat_ZawszeAktywny()
        {
            Assert.IsTrue(banner.IsInWindow(T(2026, 1, 1)));
        }

        [Test]
        public void PrzedStartem_Nieaktywny()
        {
            Set("2026-12-10T00:00:00Z", "2026-12-20T23:59:59Z");
            Assert.IsFalse(banner.IsInWindow(T(2026, 12, 5)));
        }

        [Test]
        public void Wewnatrz_Aktywny()
        {
            Set("2026-12-10T00:00:00Z", "2026-12-20T23:59:59Z");
            Assert.IsTrue(banner.IsInWindow(T(2026, 12, 15)));
        }

        [Test]
        public void PoKoncu_Nieaktywny()
        {
            Set("2026-12-10T00:00:00Z", "2026-12-20T23:59:59Z");
            Assert.IsFalse(banner.IsInWindow(T(2026, 12, 25)));
        }

        [Test]
        public void ZleDaty_BanerZostajeAktywny()
        {
            Set("kiedys", "");
            Assert.IsTrue(banner.IsInWindow(T(2026, 12, 25)));
        }
    }
}
