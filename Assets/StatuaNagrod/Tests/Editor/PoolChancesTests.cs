using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Szanse pokazywane w oknie edytora i w raporcie symulatora liczy ta sama reguła co losowanie w grze.
    public class PoolChancesTests
    {
        [Test]
        public void ForNormalPull_ReturnsWeightShares()
        {
            double[] chances = PoolChances.ForNormalPull(TestData.Standard());

            Assert.AreEqual(70.0, chances[0], 1e-9);
            Assert.AreEqual(25.0, chances[1], 1e-9);
            Assert.AreEqual(5.0, chances[2], 1e-9);
        }

        [Test]
        public void ForNormalPull_ScaledWeights_GiveTheSamePercentages()
        {
            PullConfig tens = TestData.Make("statue_t", GuaranteeRule.Off,
                TestData.Coin(70), TestData.Candy(20), TestData.Dye(10));
            PullConfig units = TestData.Make("statue_t", GuaranteeRule.Off,
                TestData.Coin(7), TestData.Candy(2), TestData.Dye(1));

            double[] a = PoolChances.ForNormalPull(tens);
            double[] b = PoolChances.ForNormalPull(units);

            for (int i = 0; i < a.Length; i++)
                Assert.AreEqual(a[i], b[i], 1e-9, "wpis " + i);
        }

        [Test]
        public void ForNormalPull_ZeroWeightEntry_HasZeroChance()
        {
            PullConfig config = TestData.Make("statue_t", GuaranteeRule.Off,
                TestData.Coin(10), TestData.Dye(0));

            double[] chances = PoolChances.ForNormalPull(config);

            Assert.AreEqual(100.0, chances[0], 1e-9);
            Assert.AreEqual(0.0, chances[1], 1e-9);
        }

        [Test]
        public void ForGuaranteedPull_IsAllZeros_WhenGuaranteeIsOff()
        {
            double[] chances = PoolChances.ForGuaranteedPull(TestData.Standard());

            foreach (double chance in chances)
                Assert.AreEqual(0.0, chance, 1e-9);
        }

        [Test]
        public void ForGuaranteedPull_OnlyEligibleRewardsShareTheWholeChance()
        {
            // Uprawnione do gwarancji (Rare lub lepsza, waga > 0): barwnik (5) i legenda (15). Barwnik z wagą 0 się nie liczy.
            PullConfig config = TestData.Make("statue_t", new GuaranteeRule(true, 20, Rarity.Rare),
                TestData.Coin(70), TestData.Candy(25), TestData.Dye(5),
                TestData.Entry("reward_legend", Rarity.Legendary, 1, 15),
                TestData.Entry("reward_rare_unused", Rarity.Rare, 1, 0));

            double[] chances = PoolChances.ForGuaranteedPull(config);

            Assert.AreEqual(0.0, chances[0], 1e-9);
            Assert.AreEqual(0.0, chances[1], 1e-9);
            Assert.AreEqual(25.0, chances[2], 1e-9);
            Assert.AreEqual(75.0, chances[3], 1e-9);
            Assert.AreEqual(0.0, chances[4], 1e-9);
        }

        [Test]
        public void FormatPercent_UsesCommaAndTwoDecimals()
        {
            Assert.AreEqual("70,00 %", PoolChances.FormatPercent(70.0));
            Assert.AreEqual("5,49 %", PoolChances.FormatPercent(5.4867));
            Assert.AreEqual("0,00 %", PoolChances.FormatPercent(0.0));
        }
    }
}
