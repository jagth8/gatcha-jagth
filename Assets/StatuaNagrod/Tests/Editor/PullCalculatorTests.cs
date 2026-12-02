using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Kalkulator „ile prób do nagrody”: wzory sprawdzone ręcznie na prostych pulach, także z gwarancją.
    public class PullCalculatorTests
    {
        private static readonly GuaranteeRule Off = GuaranteeRule.Off;

        private static PullConfig Config(GuaranteeRule rule, params PoolEntrySnapshot[] entries)
        {
            return TestData.Make("statue_calc", rule, entries);
        }

        // Pula „zwykła 9 / rzadka 1”, cel to rzadka (wpis 1).
        private static PullConfig CommonRare(GuaranteeRule rule)
        {
            return Config(rule,
                TestData.Entry("reward_common", Rarity.Common, 1, 9),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 1));
        }

        [Test]
        public void NoGuarantee_OnePercentTarget_MatchesGeometricFormulas()
        {
            PullConfig config = Config(Off,
                TestData.Entry("reward_a", Rarity.Common, 1, 99),
                TestData.Entry("reward_b", Rarity.Rare, 1, 1));

            PullCalculation result = PullCalculator.Calculate(config, new[] { 1 });

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(0.01, result.NormalChance, 1e-12);
            Assert.AreEqual(0.0, result.GuaranteedChance, 1e-12);
            Assert.AreEqual(100.0, result.ExpectedPulls, 0.01);
            Assert.IsFalse(result.Truncated);
            Assert.AreEqual(0.01, result.ChanceWithin(1), 1e-12);
            Assert.AreEqual(0.0199, result.ChanceWithin(2), 1e-12);
            Assert.AreEqual(0.0099, result.FirstHitAt(2), 1e-12);
            Assert.AreEqual(69, result.PullsForChance(0.5));
            Assert.AreEqual(459, result.PullsForChance(0.99));
        }

        [Test]
        public void Guarantee_ThresholdTwo_RareIsCertainOnSecondPull()
        {
            PullCalculation result = PullCalculator.Calculate(CommonRare(new GuaranteeRule(true, 2, Rarity.Rare)), new[] { 1 });

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(0.1, result.NormalChance, 1e-12);
            Assert.AreEqual(1.0, result.GuaranteedChance, 1e-12);
            Assert.AreEqual(1.9, result.ExpectedPulls, 1e-9);
            Assert.AreEqual(0.1, result.ChanceWithin(1), 1e-12);
            Assert.AreEqual(1.0, result.ChanceWithin(2), 1e-12);
            Assert.AreEqual(2, result.PullsForChance(1.0));
        }

        [Test]
        public void Guarantee_ThresholdThree_ExpectedValueMatchesHandCalculation()
        {
            PullCalculation result = PullCalculator.Calculate(CommonRare(new GuaranteeRule(true, 3, Rarity.Rare)), new[] { 1 });

            // Trafienie w próbie 1: 0,1, w 2: 0,09, w 3 (gwarancja): 0,81. Średnia = 0,1 + 0,18 + 2,43.
            Assert.AreEqual(2.71, result.ExpectedPulls, 1e-9);
            Assert.AreEqual(1.0, result.ChanceWithin(3), 1e-12);
            Assert.AreEqual(0.81, result.FirstHitAt(3), 1e-12);
        }

        [Test]
        public void Guarantee_TargetBelowMinRarity_IsNotHelpedByGuarantee()
        {
            PullCalculation result = PullCalculator.Calculate(CommonRare(new GuaranteeRule(true, 3, Rarity.Rare)), new[] { 0 });

            Assert.AreEqual(0.9, result.NormalChance, 1e-12);
            Assert.AreEqual(0.0, result.GuaranteedChance, 1e-12);
            Assert.AreEqual(1.0 / 0.9, result.ExpectedPulls, 1e-6);
        }

        [Test]
        public void StartMisses_AtThresholdMinusOne_FirstPullIsGuaranteed()
        {
            PullConfig config = CommonRare(new GuaranteeRule(true, 3, Rarity.Rare));

            PullCalculation exact = PullCalculator.Calculate(config, new[] { 1 }, 2);
            PullCalculation beyond = PullCalculator.Calculate(config, new[] { 1 }, 99);

            Assert.AreEqual(1.0, exact.ChanceWithin(1), 1e-12);
            Assert.AreEqual(1.0, exact.ExpectedPulls, 1e-9);
            Assert.AreEqual(1.0, beyond.ChanceWithin(1), 1e-12);
        }

        [Test]
        public void StartMisses_WithoutGuarantee_IsIgnored()
        {
            PullConfig config = CommonRare(Off);

            PullCalculation fresh = PullCalculator.Calculate(config, new[] { 1 }, 0);
            PullCalculation counted = PullCalculator.Calculate(config, new[] { 1 }, 15);

            Assert.AreEqual(fresh.ExpectedPulls, counted.ExpectedPulls, 1e-12);
        }

        [Test]
        public void MultipleTargets_AddTheirChances()
        {
            PullConfig config = Config(Off,
                TestData.Entry("reward_a", Rarity.Common, 1, 1),
                TestData.Entry("reward_b", Rarity.Common, 1, 1),
                TestData.Entry("reward_c", Rarity.Common, 1, 2));

            PullCalculation result = PullCalculator.Calculate(config, new[] { 0, 1 });

            Assert.AreEqual(0.5, result.NormalChance, 1e-12);
            Assert.AreEqual(2.0, result.ExpectedPulls, 1e-6);
        }

        [Test]
        public void DuplicateAndOutOfRangeTargets_AreIgnored()
        {
            PullCalculation result = PullCalculator.Calculate(CommonRare(Off), new[] { 1, 1, 7, -3 });

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(0.1, result.NormalChance, 1e-12);
        }

        [Test]
        public void UnreachableTarget_ReportsInfinityAndNoChance()
        {
            PullConfig config = Config(Off,
                TestData.Entry("reward_a", Rarity.Common, 1, 5),
                TestData.Entry("reward_b", Rarity.Rare, 1, 0));

            PullCalculation result = PullCalculator.Calculate(config, new[] { 1 });

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.IsFalse(result.Reachable);
            Assert.IsTrue(double.IsPositiveInfinity(result.ExpectedPulls));
            Assert.AreEqual(-1, result.PullsForChance(0.5));
            Assert.AreEqual(0.0, result.ChanceWithin(10), 1e-12);
        }

        [Test]
        public void VerySmallChance_IsMarkedTruncatedButExpectedStaysClose()
        {
            PullConfig config = Config(Off,
                TestData.Entry("reward_a", Rarity.Common, 1, 1000000),
                TestData.Entry("reward_b", Rarity.Rare, 1, 1));

            PullCalculation result = PullCalculator.Calculate(config, new[] { 1 });

            Assert.IsTrue(result.Truncated);
            Assert.AreEqual(1000001.0, result.ExpectedPulls, 10000.0);
        }

        [Test]
        public void NoTargetsEmptyPoolOrZeroWeights_FailWithMessage()
        {
            PullCalculation noTargets = PullCalculator.Calculate(CommonRare(Off), new int[0]);
            PullCalculation nullTargets = PullCalculator.Calculate(CommonRare(Off), null);
            PullCalculation emptyPool = PullCalculator.Calculate(Config(Off), new[] { 0 });
            PullCalculation zeroWeights = PullCalculator.Calculate(
                Config(Off, TestData.Entry("reward_a", Rarity.Common, 1, 0)), new[] { 0 });

            Assert.IsFalse(noTargets.Success);
            Assert.IsFalse(nullTargets.Success);
            Assert.IsFalse(emptyPool.Success);
            Assert.IsFalse(zeroWeights.Success);
            Assert.IsNotEmpty(noTargets.ErrorMessage);
            Assert.IsNotEmpty(zeroWeights.ErrorMessage);
        }

        [Test]
        public void GuaranteeWithNoEligibleReward_Fails()
        {
            PullConfig config = Config(new GuaranteeRule(true, 5, Rarity.Legendary),
                TestData.Entry("reward_a", Rarity.Common, 1, 5),
                TestData.Entry("reward_b", Rarity.Rare, 1, 5));

            PullCalculation result = PullCalculator.Calculate(config, new[] { 1 });

            Assert.IsFalse(result.Success);
        }

        [Test]
        public void CurveIsNonDecreasingAndEndsNearOne()
        {
            PullCalculation result = PullCalculator.Calculate(CommonRare(new GuaranteeRule(true, 20, Rarity.Rare)), new[] { 1 });

            double previous = 0.0;
            for (int pulls = 1; pulls <= result.Horizon; pulls++)
            {
                double chance = result.ChanceWithin(pulls);
                Assert.GreaterOrEqual(chance, previous - 1e-12, "próba " + pulls);
                previous = chance;
            }

            Assert.GreaterOrEqual(previous, 0.999999999);
            Assert.LessOrEqual(result.Horizon, 20);
        }
    }
}
