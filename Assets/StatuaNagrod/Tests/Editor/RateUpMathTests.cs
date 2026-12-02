using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zwiększona szansa nagród (rate-up) i mnożnik ilości: sama matematyka, bez assetów.
    // Pula wzorcowa: moneta 70, cukierek 25, rzadki barwnik 5. Liczby policzone ręcznie, np. poziom 1, barwnik +100 % na poziom:
    // wagi razy 100 dają 7000 / 2500 / 5 * 200 = 1000, wspólny dzielnik 500, wynik 14 / 5 / 2.
    public class RateUpMathTests
    {
        private const string Dye = "reward_rare_dye";
        private const string Candy = "reward_candy";

        private static PoolEntrySnapshot[] Pool()
        {
            return new[] { TestData.Coin(), TestData.Candy(), TestData.Dye() };
        }

        private static RateUpRuleSnapshot[] Rules(params RateUpRuleSnapshot[] rules)
        {
            return rules;
        }

        private static RateUpRuleSnapshot Rule(string rewardId, int percent)
        {
            return new RateUpRuleSnapshot(rewardId, percent);
        }

        private static int[] Weights(IReadOnlyList<PoolEntrySnapshot> entries)
        {
            var result = new int[entries.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = entries[i].Weight;
            return result;
        }

        private static IReadOnlyList<PoolEntrySnapshot> Apply(PoolEntrySnapshot[] pool, RateUpRuleSnapshot[] rules,
            int level, int maxLevel, out List<AppliedRateUp> applied)
        {
            return RateUpMath.Apply(pool, rules, level, maxLevel, out applied);
        }

        // ------------------------------------------------------------------ poziom i procent

        [TestCase(-5, 5, 0)]
        [TestCase(0, 5, 0)]
        [TestCase(3, 5, 3)]
        [TestCase(5, 5, 5)]
        [TestCase(9, 5, 5)]
        [TestCase(9, 0, 9)]
        [TestCase(9, -1, 9)]
        public void EffectiveLevel_IsClampedToZeroAndMaxLevel(int level, int maxLevel, int expected)
        {
            Assert.AreEqual(expected, RateUpMath.EffectiveLevel(level, maxLevel));
        }

        [TestCase(10, 3, 0, 30)]
        [TestCase(10, 5, 2, 20)]
        [TestCase(-5, 3, 0, 0)]
        [TestCase(10, 0, 0, 0)]
        [TestCase(int.MaxValue, 100, 0, int.MaxValue)]
        public void BonusPercent_MultipliesPercentByEffectiveLevel(int percentPerLevel, int level, int maxLevel, int expected)
        {
            Assert.AreEqual(expected, RateUpMath.BonusPercent(percentPerLevel, level, maxLevel));
        }

        // ------------------------------------------------------------------ Apply: wagi

        [Test]
        public void Apply_LevelOne_BoostsTheRuleReward()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Dye, 100)), 1, 0, out applied);

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(result));
        }

        [Test]
        public void Apply_LevelTwo_GivesBiggerBoost()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Dye, 100)), 2, 0, out applied);

            CollectionAssert.AreEqual(new[] { 14, 5, 3 }, Weights(result));
        }

        [Test]
        public void Apply_PercentTimesLevel_GivesTheSameAsOneBigPercent()
        {
            List<AppliedRateUp> a;
            List<AppliedRateUp> b;

            IReadOnlyList<PoolEntrySnapshot> tenTimesTen = Apply(Pool(), Rules(Rule(Dye, 10)), 10, 0, out a);
            IReadOnlyList<PoolEntrySnapshot> oneTimesHundred = Apply(Pool(), Rules(Rule(Dye, 100)), 1, 0, out b);

            CollectionAssert.AreEqual(Weights(oneTimesHundred), Weights(tenTimesTen));
            Assert.AreEqual(100, a[0].BonusPercent);
            Assert.AreEqual(100, b[0].BonusPercent);
        }

        [Test]
        public void Apply_TwoRules_BoostBothRewards()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Candy, 20), Rule(Dye, 100)), 1, 0, out applied);

            // 7000 / 25*120 = 3000 / 5*200 = 1000, dzielnik 1000.
            CollectionAssert.AreEqual(new[] { 7, 3, 1 }, Weights(result));
        }

        [Test]
        public void Apply_ReportsAppliedRewardsInPoolOrder_WithNamesAndBonus()
        {
            List<AppliedRateUp> applied;

            Apply(Pool(), Rules(Rule(Dye, 100), Rule(Candy, 20)), 1, 0, out applied);

            Assert.AreEqual(2, applied.Count);
            Assert.AreEqual(Candy, applied[0].RewardId);
            Assert.AreEqual("Nazwa " + Candy, applied[0].RewardName);
            Assert.AreEqual(20, applied[0].BonusPercent);
            Assert.AreEqual(Dye, applied[1].RewardId);
            Assert.AreEqual(100, applied[1].BonusPercent);
        }

        [Test]
        public void Apply_KeepsOrderAmountsRaritiesAndNames()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), 1, 0, out applied);

            Assert.AreEqual(pool.Length, result.Count);
            for (int i = 0; i < pool.Length; i++)
            {
                Assert.AreEqual(pool[i].RewardId, result[i].RewardId);
                Assert.AreEqual(pool[i].RewardName, result[i].RewardName);
                Assert.AreEqual(pool[i].Rarity, result[i].Rarity);
                Assert.AreEqual(pool[i].Amount, result[i].Amount);
            }
        }

        [Test]
        public void Apply_DoesNotChangeTheInputEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            Apply(pool, Rules(Rule(Dye, 100)), 3, 0, out applied);

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(pool));
        }

        [Test]
        public void Apply_BoostedRewardGetsHigherChance_OthersDropButSumStaysHundred()
        {
            List<AppliedRateUp> applied;
            PullConfig before = TestData.Make("s", GuaranteeRule.Off, Pool());
            PullConfig after = TestData.Make("s", GuaranteeRule.Off,
                new List<PoolEntrySnapshot>(Apply(Pool(), Rules(Rule(Dye, 100)), 1, 0, out applied)).ToArray());

            double[] chancesBefore = PoolChances.ForNormalPull(before);
            double[] chancesAfter = PoolChances.ForNormalPull(after);

            Assert.AreEqual(5.0, chancesBefore[2], 1e-9);
            Assert.AreEqual(100.0 * 2 / 21, chancesAfter[2], 1e-9);
            Assert.Less(chancesAfter[0], chancesBefore[0]);
            Assert.Less(chancesAfter[1], chancesBefore[1]);
            Assert.AreEqual(100.0, chancesAfter[0] + chancesAfter[1] + chancesAfter[2], 1e-9);
        }

        // ------------------------------------------------------------------ Apply: limit poziomu

        [Test]
        public void Apply_LevelAboveMax_UsesMaxLevel()
        {
            List<AppliedRateUp> capped;
            List<AppliedRateUp> exact;

            IReadOnlyList<PoolEntrySnapshot> high = Apply(Pool(), Rules(Rule(Dye, 50)), 10, 3, out capped);
            IReadOnlyList<PoolEntrySnapshot> atMax = Apply(Pool(), Rules(Rule(Dye, 50)), 3, 0, out exact);

            // Poziom 3 i 50 % daje +150 %: 7000 / 2500 / 1250, dzielnik 250.
            CollectionAssert.AreEqual(new[] { 28, 10, 5 }, Weights(high));
            CollectionAssert.AreEqual(Weights(atMax), Weights(high));
            Assert.AreEqual(150, capped[0].BonusPercent);
        }

        [Test]
        public void Apply_MaxLevelZero_MeansNoLimit()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Dye, 10)), 30, 0, out applied);

            // Poziom 30 i 10 % daje +300 %: 7000 / 2500 / 5 * 400 = 2000, dzielnik 500.
            Assert.AreEqual(300, applied[0].BonusPercent);
            CollectionAssert.AreEqual(new[] { 14, 5, 4 }, Weights(result));
        }

        // ------------------------------------------------------------------ Apply: przypadki bez zmian

        [Test]
        public void Apply_LevelZero_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), 0, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_NegativeLevel_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), -4, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_NullRules_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = RateUpMath.Apply(pool, null, 5, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.IsNotNull(applied);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_NoRules_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(), 5, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_RuleForRewardNotInPool_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule("reward_nie_ma", 100)), 5, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [TestCase(0)]
        [TestCase(-10)]
        public void Apply_RuleWithZeroOrNegativePercent_IsIgnored(int percent)
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, percent)), 5, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_NullAndEmptyIdRules_AreIgnored()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(null, Rule("", 100), Rule(null, 100)), 5, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_RewardIdIsCaseSensitive()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule("Reward_Rare_Dye", 100)), 5, 0, out applied);

            Assert.AreSame(pool, result);
        }

        [Test]
        public void Apply_BadRulesAreSkipped_ButGoodRuleStillWorks()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(null, Rule("", 50), Rule(Dye, 0), Rule(Dye, 100)), 1, 0, out applied);

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(result));
            Assert.AreEqual(1, applied.Count);
        }

        // ------------------------------------------------------------------ Apply: powtórzone reguły

        [Test]
        public void Apply_TwoRulesForTheSameReward_FirstWins()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Dye, 100), Rule(Dye, 900)), 1, 0, out applied);

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(result));
            Assert.AreEqual(1, applied.Count);
            Assert.AreEqual(100, applied[0].BonusPercent);
        }

        [Test]
        public void Apply_FirstRuleWithZeroPercent_DoesNotBlockTheSecond()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Dye, 0), Rule(Dye, 100)), 1, 0, out applied);

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(result));
        }

        // ------------------------------------------------------------------ Apply: wagi zerowe i gwarancja

        [Test]
        public void Apply_RewardWithZeroWeight_StaysDisabled()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool =
            {
                TestData.Coin(),
                TestData.Entry(Candy, Rarity.Uncommon, 1, 0),
                TestData.Dye()
            };

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Candy, 100), Rule(Dye, 100)), 1, 0, out applied);

            // 7000 / 0 / 1000, dzielnik 1000.
            CollectionAssert.AreEqual(new[] { 7, 0, 1 }, Weights(result));
            Assert.AreEqual(1, applied.Count);
            Assert.AreEqual(Dye, applied[0].RewardId);
        }

        [Test]
        public void Apply_OnlyZeroWeightRewardHasRule_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool =
            {
                TestData.Coin(),
                TestData.Entry(Candy, Rarity.Uncommon, 1, 0),
                TestData.Dye()
            };

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Candy, 100)), 1, 0, out applied);

            Assert.AreSame(pool, result);
        }

        [Test]
        public void Apply_CustomGuaranteeWeight_IsScaledTogetherWithTheRest()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool =
            {
                TestData.Coin(),
                TestData.Candy(),
                TestData.Entry(Dye, Rarity.Rare, 1, 5, 7)
            };

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), 1, 0, out applied);

            // Wagi 7000 / 2500 / 1000 i gwarancja barwnika 7 * 100 = 700: wspólny dzielnik 100.
            CollectionAssert.AreEqual(new[] { 70, 25, 10 }, Weights(result));
            Assert.AreEqual(7, result[2].GuaranteeWeight);
            Assert.IsTrue(result[2].HasCustomGuaranteeWeight);
            Assert.IsFalse(result[0].HasCustomGuaranteeWeight);
            Assert.IsFalse(result[1].HasCustomGuaranteeWeight);
        }

        [Test]
        public void Apply_CustomGuaranteeWeightZero_StaysZero()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool =
            {
                TestData.Coin(),
                TestData.Candy(),
                TestData.Entry(Dye, Rarity.Rare, 1, 5, 0)
            };

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), 1, 0, out applied);

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(result));
            Assert.AreEqual(0, result[2].GuaranteeWeight);
            Assert.IsTrue(result[2].HasCustomGuaranteeWeight);
        }

        [Test]
        public void Apply_RewardWithoutCustomGuaranteeWeight_UsesBoostedWeightInGuaranteedPull()
        {
            List<AppliedRateUp> applied;

            IReadOnlyList<PoolEntrySnapshot> result = Apply(Pool(), Rules(Rule(Dye, 100)), 1, 0, out applied);

            Assert.AreEqual(2, result[2].EffectiveGuaranteeWeight);
        }

        // ------------------------------------------------------------------ Apply: przepełnienie i błędy

        [Test]
        public void Apply_WeightsWouldOverflow_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool =
            {
                TestData.Entry("reward_a", Rarity.Common, 1, 1999999999),
                TestData.Entry(Dye, Rarity.Rare, 1, 2000000000)
            };

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), 1, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_HugePercent_ReturnsTheSameEntriesInsteadOfOverflowing()
        {
            List<AppliedRateUp> applied;
            PoolEntrySnapshot[] pool = Pool();

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, int.MaxValue)), 1000, 0, out applied);

            Assert.AreSame(pool, result);
            Assert.AreEqual(0, applied.Count);
        }

        [Test]
        public void Apply_NullEntries_Throws()
        {
            List<AppliedRateUp> applied;

            Assert.Throws<ArgumentNullException>(() => RateUpMath.Apply(null, Rules(Rule(Dye, 10)), 1, 0, out applied));
        }

        [Test]
        public void Apply_EmptyPool_ReturnsTheSameEntries()
        {
            List<AppliedRateUp> applied;
            var pool = new PoolEntrySnapshot[0];

            IReadOnlyList<PoolEntrySnapshot> result = Apply(pool, Rules(Rule(Dye, 100)), 1, 0, out applied);

            Assert.AreSame(pool, result);
        }

        // ------------------------------------------------------------------ mnożnik ilości

        [TestCase(5, 10, 50)]
        [TestCase(5, 1, 5)]
        [TestCase(5, 0, 5)]
        [TestCase(5, -3, 5)]
        [TestCase(0, 10, 0)]
        [TestCase(-3, 10, -3)]
        [TestCase(1000000000, 10, int.MaxValue)]
        [TestCase(int.MaxValue, 2, int.MaxValue)]
        [TestCase(int.MaxValue, 1, int.MaxValue)]
        [TestCase(1, int.MaxValue, int.MaxValue)]
        public void ScaleAmount_MultipliesAndClamps(int amount, int multiplier, int expected)
        {
            Assert.AreEqual(expected, RateUpMath.ScaleAmount(amount, multiplier));
        }

        [Test]
        public void ScaleAmounts_MultiplierOne_ReturnsTheSameEntries()
        {
            PoolEntrySnapshot[] pool = Pool();

            Assert.AreSame(pool, RateUpMath.ScaleAmounts(pool, 1));
            Assert.AreSame(pool, RateUpMath.ScaleAmounts(pool, 0));
        }

        [Test]
        public void ScaleAmounts_MultipliesAmountsOnly()
        {
            PoolEntrySnapshot[] pool =
            {
                TestData.Coin(),
                TestData.Candy(),
                TestData.Entry(Dye, Rarity.Rare, 2, 5, 9)
            };

            IReadOnlyList<PoolEntrySnapshot> result = RateUpMath.ScaleAmounts(pool, 10);

            Assert.AreEqual(50, result[0].Amount);
            Assert.AreEqual(10, result[1].Amount);
            Assert.AreEqual(20, result[2].Amount);
            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(result));
            Assert.AreEqual(9, result[2].GuaranteeWeight);
            Assert.AreEqual(Rarity.Rare, result[2].Rarity);
            Assert.AreEqual(Dye, result[2].RewardId);
        }

        [Test]
        public void ScaleAmounts_DoesNotChangeTheInputEntries()
        {
            PoolEntrySnapshot[] pool = Pool();

            RateUpMath.ScaleAmounts(pool, 10);

            Assert.AreEqual(5, pool[0].Amount);
            Assert.AreEqual(1, pool[1].Amount);
        }

        [Test]
        public void ScaleAmounts_NullEntries_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RateUpMath.ScaleAmounts(null, 10));
        }
    }

    // Modyfikatory losowania od gry i to, jak PullConfig je przechowuje.
    public class PullModifiersTests
    {
        [Test]
        public void None_HasNoEffect()
        {
            Assert.AreEqual(0, PullModifiers.None.OgnikLevel);
            Assert.AreEqual(1, PullModifiers.None.QuantityMultiplier);
            Assert.IsTrue(PullModifiers.None.IsNone);
        }

        [TestCase(-3, 0)]
        [TestCase(0, 0)]
        [TestCase(7, 7)]
        public void Constructor_ClampsNegativeLevelToZero(int level, int expected)
        {
            Assert.AreEqual(expected, new PullModifiers(level).OgnikLevel);
        }

        [TestCase(-2, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(10, 10)]
        public void Constructor_ClampsMultiplierToAtLeastOne(int multiplier, int expected)
        {
            Assert.AreEqual(expected, new PullModifiers(0, multiplier).QuantityMultiplier);
        }

        [Test]
        public void IsNone_IsFalse_WhenLevelOrMultiplierIsSet()
        {
            Assert.IsFalse(new PullModifiers(1).IsNone);
            Assert.IsFalse(new PullModifiers(0, 10).IsNone);
            Assert.IsFalse(new PullModifiers(3, 10).IsNone);
        }

        [Test]
        public void IsNone_IsTrue_ForClampedValues()
        {
            Assert.IsTrue(new PullModifiers(-5, 0).IsNone);
        }

        [Test]
        public void PullConfig_WithoutModifiers_UsesNoneAndNoRateUps()
        {
            PullConfig config = TestData.Standard();

            Assert.AreSame(PullModifiers.None, config.Modifiers);
            Assert.AreEqual(0, config.RateUps.Count);
        }

        [Test]
        public void PullConfig_KeepsModifiersAndCopiesRateUps()
        {
            var rateUps = new List<AppliedRateUp> { new AppliedRateUp("reward_rare_dye", "Barwnik", 40), null };
            var modifiers = new PullModifiers(2, 10);

            var config = new PullConfig("s", "S", "P", "A", 1, 10, GuaranteeRule.Off,
                new[] { TestData.Coin() }, modifiers, rateUps);
            rateUps.Clear();

            Assert.AreSame(modifiers, config.Modifiers);
            Assert.AreEqual(1, config.RateUps.Count);
            Assert.AreEqual("reward_rare_dye", config.RateUps[0].RewardId);
            Assert.AreEqual(40, config.RateUps[0].BonusPercent);
        }

        [Test]
        public void AppliedRateUp_NullTexts_BecomeEmpty()
        {
            var rateUp = new AppliedRateUp(null, null, 10);

            Assert.AreEqual(string.Empty, rateUp.RewardId);
            Assert.AreEqual(string.Empty, rateUp.RewardName);
        }

        [Test]
        public void RateUpRuleSnapshot_NullId_BecomesEmpty()
        {
            Assert.AreEqual(string.Empty, new RateUpRuleSnapshot(null, 10).RewardId);
        }
    }
}
