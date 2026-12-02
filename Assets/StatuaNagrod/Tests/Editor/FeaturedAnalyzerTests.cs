using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Analiza „ile losowań do wyróżnionej”: ten sam PullEngine co gra, więc wyniki muszą zgadzać się z rachunkiem.
    public class FeaturedAnalyzerTests
    {
        private static PullConfig Config(int featuredWeight, int otherWeight, BannerRule banner)
        {
            return new PullConfig("statue_f", "Statua f", "Pula f", "A", 5, 10, GuaranteeRule.Off,
                new[]
                {
                    TestData.Entry("reward_featured", Rarity.Rare, 1, featuredWeight),
                    TestData.Entry("reward_other", Rarity.Common, 1, otherWeight)
                }, null, null, null, banner);
        }

        private static BannerRule Banner(int share = 0)
        {
            return new BannerRule("banner_f", "Baner F", new[] { "reward_featured" }, share, Rarity.Rare, false);
        }

        [Test]
        public void Analyze_FeaturedIsTheWholePool_NeedsOnePull()
        {
            FeaturedDistribution result = FeaturedAnalyzer.Analyze(Config(1, 0, Banner()), 200, 7, 50);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1.0, result.Mean, 1e-9);
            Assert.AreEqual(1, result.PullsForPercent(50));
            Assert.AreEqual(1, result.PullsForPercent(99));
            Assert.AreEqual(0, result.NotReached);
            Assert.AreEqual(100.0, result.PercentWithin(1), 1e-9);
        }

        [Test]
        public void Analyze_OnePercentFeatured_MeanIsAboutOneHundred()
        {
            // Wagi 1 : 99, bez gwarancji: rozkład geometryczny, średnia 100, mediana ok. 69, 90 % ok. 230.
            FeaturedDistribution result = FeaturedAnalyzer.Analyze(Config(1, 99, Banner()), 4000, 11, 2000);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(100.0, result.Mean, 8.0);
            Assert.AreEqual(69, result.PullsForPercent(50), 8);
            Assert.AreEqual(230, result.PullsForPercent(90), 25);
        }

        [Test]
        public void Analyze_IsDeterministicForTheSameSeed()
        {
            FeaturedDistribution a = FeaturedAnalyzer.Analyze(Config(1, 49, Banner()), 500, 3, 500);
            FeaturedDistribution b = FeaturedAnalyzer.Analyze(Config(1, 49, Banner()), 500, 3, 500);

            Assert.AreEqual(a.Mean, b.Mean);
            Assert.AreEqual(a.PullsForPercent(90), b.PullsForPercent(90));
        }

        [Test]
        public void Analyze_LimitTooLow_CountsNotReached()
        {
            FeaturedDistribution result = FeaturedAnalyzer.Analyze(Config(1, 999, Banner()), 300, 5, 3);

            Assert.IsTrue(result.Success);
            Assert.Greater(result.NotReached, 250);
            Assert.AreEqual(-1, result.PullsForPercent(90));
        }

        [Test]
        public void Analyze_WithoutBanner_Fails()
        {
            FeaturedDistribution result = FeaturedAnalyzer.Analyze(Config(1, 9, null), 100, 1, 50);

            Assert.IsFalse(result.Success);
            Assert.IsNotEmpty(result.Message);
        }

        [Test]
        public void Analyze_FeaturedNotInThePool_Fails()
        {
            var banner = new BannerRule("b", "B", new[] { "reward_missing" }, 0, Rarity.Rare, false);

            FeaturedDistribution result = FeaturedAnalyzer.Analyze(Config(1, 9, banner), 100, 1, 50);

            Assert.IsFalse(result.Success);
        }

        [Test]
        public void Analyze_RejectsBadLimits()
        {
            Assert.IsFalse(FeaturedAnalyzer.Analyze(Config(1, 9, Banner()), 0, 1, 50).Success);
            Assert.IsFalse(FeaturedAnalyzer.Analyze(Config(1, 9, Banner()), 10, 1, 0).Success);
            Assert.IsFalse(FeaturedAnalyzer.Analyze(Config(1, 9, Banner()), FeaturedAnalyzer.MaxTrials + 1, 1, 50).Success);
        }

        [Test]
        public void Analyze_BannerShareRaisesTheFeaturedChance()
        {
            // Rzadkie: wyróżniona 1 i inna rzadka 9. Z udziałem 50 % wyróżniona wypada średnio szybciej niż bez niego.
            PoolEntrySnapshot[] pool =
            {
                TestData.Entry("reward_featured", Rarity.Rare, 1, 1),
                TestData.Entry("reward_rare_other", Rarity.Rare, 1, 9),
                TestData.Entry("reward_other", Rarity.Common, 1, 90)
            };
            PullConfig plain = new PullConfig("statue_f", "S", "P", "A", 5, 10, GuaranteeRule.Off, pool, null, null, null,
                Banner(0));
            PullConfig boosted = new PullConfig("statue_f", "S", "P", "A", 5, 10, GuaranteeRule.Off, pool, null, null, null,
                Banner(50));

            FeaturedDistribution a = FeaturedAnalyzer.Analyze(plain, 3000, 21, 3000);
            FeaturedDistribution b = FeaturedAnalyzer.Analyze(boosted, 3000, 21, 3000);

            Assert.Less(b.Mean, a.Mean * 0.6);
        }
    }
}
