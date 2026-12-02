using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class BannerSeasonRulesTests
    {
        [Test]
        public void BanerBezPrzypisania_ZawszeWidoczny()
        {
            var map = new SeasonBannerMap();
            map.Add("ZIMA", "inny");
            Assert.IsTrue(BannerSeasonRules.IsVisible("wolny", "LATO", map));
            Assert.IsTrue(BannerSeasonRules.IsVisible("wolny", "", map));
        }

        [Test]
        public void BanerPrzypisany_TylkoWSwojejPorze()
        {
            var map = new SeasonBannerMap();
            map.Add("ZIMA", "b1");
            Assert.IsTrue(BannerSeasonRules.IsVisible("b1", "ZIMA", map));
            Assert.IsFalse(BannerSeasonRules.IsVisible("b1", "LATO", map));
            Assert.IsFalse(BannerSeasonRules.IsVisible("b1", "", map));
        }

        [Test]
        public void BanerWDwochPorach_WidocznyWObu()
        {
            var map = new SeasonBannerMap();
            map.Add("ZIMA", "b1");
            map.Add("LATO", "b1");
            Assert.IsTrue(BannerSeasonRules.IsVisible("b1", "ZIMA", map));
            Assert.IsTrue(BannerSeasonRules.IsVisible("b1", "LATO", map));
            Assert.IsFalse(BannerSeasonRules.IsVisible("b1", "WIOSNA", map));
        }

        [Test]
        public void NullMapa_Widoczny()
        {
            Assert.IsTrue(BannerSeasonRules.IsVisible("b1", "ZIMA", null));
        }

        [Test]
        public void PustePrzypisania_Ignorowane()
        {
            var map = new SeasonBannerMap();
            map.Add("", "b1");
            map.Add("ZIMA", "");
            Assert.IsTrue(BannerSeasonRules.IsVisible("b1", "LATO", map));
        }
    }
}
