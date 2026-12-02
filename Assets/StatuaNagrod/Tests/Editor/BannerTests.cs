using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Baner: wyróżnione nagrody dostają docelowy udział w szansie na „rzadką lub lepszą”, a po przegranej działa 50/50.
    // Pula: zwykła (80), wyróżniona rzadka (5), inna rzadka (15). Szansa na rzadkie: 20 %, wyróżnione mają naturalnie 25 % z nich.
    public class BannerTests
    {
        private const string Common = "reward_common";
        private const string Featured = "reward_featured";
        private const string Other = "reward_other";

        private static PoolEntrySnapshot[] Pool(int featuredWeight = 5, int otherWeight = 15)
        {
            return new[]
            {
                TestData.Entry(Common, Rarity.Common, 1, 80),
                TestData.Entry(Featured, Rarity.Rare, 1, featuredWeight),
                TestData.Entry(Other, Rarity.Rare, 1, otherWeight)
            };
        }

        private static BannerRule Rule(int share = 50, bool guarantee = true)
        {
            return new BannerRule("banner_a", "Baner A", new[] { Featured }, share, Rarity.Rare, guarantee);
        }

        private static long[] WeightsOf(PoolEntrySnapshot[] entries)
        {
            var weights = new long[entries.Length];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = entries[i].Weight;
            return weights;
        }

        private static PullConfig ConfigWith(BannerRule rule, GuaranteeRule guarantee, params PoolEntrySnapshot[] entries)
        {
            return new PullConfig("statue_b", "Statua b", "Pula b", "A", 1, 10, guarantee, entries, null, null, null, rule);
        }

        [Test]
        public void Weights_RaisesFeaturedToTheShare_KeepingTheTopTierTotal()
        {
            PoolEntrySnapshot[] pool = Pool();

            long[] weights = BannerMath.Weights(pool, WeightsOf(pool), Rule(50), false);

            Assert.AreEqual(new long[] { 240, 30, 30 }, weights);
        }

        [Test]
        public void Weights_FeaturedAlreadyAboveTheShare_AreLeftAlone()
        {
            PoolEntrySnapshot[] pool = Pool(15, 5);

            long[] weights = BannerMath.Weights(pool, WeightsOf(pool), Rule(50), false);

            Assert.AreEqual(new long[] { 80, 15, 5 }, weights);
        }

        [Test]
        public void Weights_LostFeatured_GivesTheWholeTopTierToFeatured()
        {
            PoolEntrySnapshot[] pool = Pool();

            long[] weights = BannerMath.Weights(pool, WeightsOf(pool), Rule(50, true), true);

            Assert.AreEqual(new long[] { 80, 20, 0 }, weights);
        }

        [Test]
        public void Weights_LostFeaturedWithoutGuarantee_UsesTheNormalShare()
        {
            PoolEntrySnapshot[] pool = Pool();

            long[] weights = BannerMath.Weights(pool, WeightsOf(pool), Rule(50, false), true);

            Assert.AreEqual(new long[] { 240, 30, 30 }, weights);
        }

        [Test]
        public void Weights_ZeroShareOrNoRule_ChangeNothing()
        {
            PoolEntrySnapshot[] pool = Pool();

            Assert.AreEqual(new long[] { 80, 5, 15 }, BannerMath.Weights(pool, WeightsOf(pool), Rule(0), false));
            Assert.AreEqual(new long[] { 80, 5, 15 }, BannerMath.Weights(pool, WeightsOf(pool), null, false));
        }

        [Test]
        public void Weights_NoFeaturedInThePool_ChangeNothing()
        {
            PoolEntrySnapshot[] pool =
            {
                TestData.Entry(Common, Rarity.Common, 1, 80),
                TestData.Entry(Other, Rarity.Rare, 1, 20)
            };

            long[] weights = BannerMath.Weights(pool, WeightsOf(pool), Rule(50), true);

            Assert.AreEqual(new long[] { 80, 20 }, weights);
        }

        [Test]
        public void Pull_NotFeaturedRareHit_MakesTheNextRareFeatured()
        {
            PullConfig config = ConfigWith(Rule(50), GuaranteeRule.Off, Pool());
            PlayerState state = TestData.Funded(100);
            // Wagi po skróceniu: 8, 1, 1 (razem 10). Rzut 9 = inna rzadka. Potem wagi 4, 1, 0 (razem 5). Rzut 4 = wyróżniona.
            var rng = new ScriptedRandom(9, 4);

            PullResult first = PullEngine.Pull(state, config, 1, rng);
            Assert.AreEqual(Other, first.Outcomes[0].RewardId);
            Assert.IsFalse(first.Outcomes[0].Featured);
            Assert.IsTrue(state.GetLostFeatured("statue_b"));

            PullResult second = PullEngine.Pull(state, config, 1, rng);
            Assert.AreEqual(Featured, second.Outcomes[0].RewardId);
            Assert.IsTrue(second.Outcomes[0].Featured);
            Assert.IsFalse(state.GetLostFeatured("statue_b"));
        }

        [Test]
        public void Pull_CommonHit_DoesNotChangeTheGuarantee()
        {
            PullConfig config = ConfigWith(Rule(50), GuaranteeRule.Off, Pool());
            PlayerState state = TestData.Funded(100);
            state.SetLostFeatured("statue_b", true);

            PullEngine.Pull(state, config, 1, new ScriptedRandom(0));

            Assert.IsTrue(state.GetLostFeatured("statue_b"), "zwykła nagroda nie zużywa gwarancji 50/50");
        }

        [Test]
        public void Pull_WithoutBanner_NeverTouchesTheFlag()
        {
            PullConfig config = ConfigWith(null, GuaranteeRule.Off, Pool());
            PlayerState state = TestData.Funded(100);

            // Wagi 80, 5, 15 skracają się do 16, 1, 3 (razem 20), więc rzuty muszą mieścić się w 0..19.
            PullEngine.Pull(state, config, 3, new ScriptedRandom(19, 10, 0));

            Assert.IsFalse(state.GetLostFeatured("statue_b"));
            Assert.AreEqual(0, state.progress.Count);
        }

        [Test]
        public void Pull_OneRollPerTry_AlsoWithABanner()
        {
            PullConfig config = ConfigWith(Rule(50), new GuaranteeRule(true, 30, Rarity.Rare, 5, 500), Pool());
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom();

            PullEngine.Pull(state, config, 10, rng);

            Assert.AreEqual(10, rng.Calls);
        }

        [Test]
        public void Pull_LongRun_FeaturedShareMatchesTheSetting()
        {
            // Bez 50/50 udział wyróżnionych wśród rzadkich ma wyjść blisko ustawionych 50 %.
            PullConfig config = ConfigWith(Rule(50, false), GuaranteeRule.Off, Pool());
            PlayerState state = TestData.Funded(100000);

            PullResult result = PullEngine.Pull(state, config, 60000, new SplitMix64Random(12345));

            int featured = 0;
            int rare = 0;
            foreach (PullOutcome outcome in result.Outcomes)
            {
                if (outcome.Rarity != Rarity.Rare)
                    continue;
                rare++;
                if (outcome.Featured)
                    featured++;
            }

            Assert.AreEqual(0.20, rare / 60000.0, 0.01, "szansa na rzadką nagrodę się nie zmienia");
            Assert.AreEqual(0.50, featured / (double)rare, 0.03);
        }

        [Test]
        public void PlayerState_CloneAndSanitize_KeepBannerData()
        {
            var state = new PlayerState { activeBannerId = "banner_a" };
            state.SetLostFeatured("statue_b", true);

            PlayerState copy = state.Clone();
            copy.Sanitize();

            Assert.AreEqual("banner_a", copy.activeBannerId);
            Assert.IsTrue(copy.GetLostFeatured("statue_b"));
        }

        [Test]
        public void BannerRule_ClampsShareAndIgnoresDuplicateIds()
        {
            var rule = new BannerRule("a", "A", new[] { "x", "x", "", null, "y" }, 250, Rarity.Rare, true);

            Assert.AreEqual(100, rule.SharePercent);
            Assert.AreEqual(2, rule.FeaturedRewardIds.Count);
            Assert.IsTrue(rule.IsFeatured("y"));
            Assert.IsFalse(rule.IsFeatured("z"));
        }
    }
}
