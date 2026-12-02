using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zbiorcze podsumowanie serii (×10) pokazywane graczowi w oknie statuy.
    public class OutcomeSummaryTests
    {
        private static PullOutcome Outcome(int index, string id, Rarity rarity, int amount, bool guaranteed = false)
        {
            return new PullOutcome(index, id, "Nazwa " + id, rarity, amount, guaranteed);
        }

        [Test]
        public void Group_NullOrEmpty_GivesEmptyList()
        {
            Assert.AreEqual(0, OutcomeSummary.Group(null).Count);
            Assert.AreEqual(0, OutcomeSummary.Group(new List<PullOutcome>()).Count);
        }

        [Test]
        public void Group_SumsAmountsAndCountsPullsPerReward()
        {
            var outcomes = new List<PullOutcome>
            {
                Outcome(1, "coin", Rarity.Common, 5),
                Outcome(2, "coin", Rarity.Common, 5),
                Outcome(3, "candy", Rarity.Uncommon, 1),
                Outcome(4, "coin", Rarity.Common, 5)
            };

            List<RewardTally> tallies = OutcomeSummary.Group(outcomes);

            Assert.AreEqual(2, tallies.Count);
            RewardTally coin = tallies.Find(t => t.RewardId == "coin");
            Assert.AreEqual(15, coin.TotalAmount);
            Assert.AreEqual(3, coin.Count);
            Assert.AreEqual("Nazwa coin", coin.RewardName);
            RewardTally candy = tallies.Find(t => t.RewardId == "candy");
            Assert.AreEqual(1, candy.TotalAmount);
            Assert.AreEqual(1, candy.Count);
        }

        [Test]
        public void Group_OrdersByRarityDescending_ThenByFirstAppearance()
        {
            var outcomes = new List<PullOutcome>
            {
                Outcome(1, "coin", Rarity.Common, 5),
                Outcome(2, "dye", Rarity.Rare, 1),
                Outcome(3, "candy", Rarity.Uncommon, 1),
                Outcome(4, "bean", Rarity.Common, 2)
            };

            List<RewardTally> tallies = OutcomeSummary.Group(outcomes);

            Assert.AreEqual("dye", tallies[0].RewardId);
            Assert.AreEqual("candy", tallies[1].RewardId);
            Assert.AreEqual("coin", tallies[2].RewardId, "przy tej samej rzadkości pierwsza wylosowana jest wyżej");
            Assert.AreEqual("bean", tallies[3].RewardId);
        }

        [Test]
        public void Group_CountsGuaranteedPulls()
        {
            var outcomes = new List<PullOutcome>
            {
                Outcome(1, "dye", Rarity.Rare, 1, true),
                Outcome(2, "dye", Rarity.Rare, 1, false),
                Outcome(3, "dye", Rarity.Rare, 1, true)
            };

            RewardTally dye = OutcomeSummary.Group(outcomes)[0];

            Assert.AreEqual(3, dye.Count);
            Assert.AreEqual(2, dye.GuaranteedCount);
        }

        [Test]
        public void Group_DoesNotChangeInput()
        {
            var outcomes = new List<PullOutcome>
            {
                Outcome(1, "coin", Rarity.Common, 5),
                Outcome(2, "dye", Rarity.Rare, 1)
            };

            OutcomeSummary.Group(outcomes);

            Assert.AreEqual("coin", outcomes[0].RewardId);
            Assert.AreEqual("dye", outcomes[1].RewardId);
        }
    }
}
