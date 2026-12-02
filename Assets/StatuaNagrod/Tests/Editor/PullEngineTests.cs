using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class PullEngineTests
    {
        [Test]
        public void Pull_One_SpendsOneToken_AndAddsReward()
        {
            PlayerState state = TestData.Funded(5);

            PullResult result = PullEngine.Pull(state, TestData.Standard(), 1, new ScriptedRandom(0));

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, result.TokensSpent);
            Assert.AreEqual(4, result.TokensLeft);
            Assert.AreEqual(4, state.tokens);
            Assert.AreEqual(5, state.GetAmount("reward_coin"));
            Assert.AreEqual(1, state.history.Count);
            Assert.AreEqual(1, state.totalPulls);
        }

        // Pula 70/25/5 po skróceniu daje wagi 14/5/1 (razem 20): rzuty 0-13 moneta, 14-18 cukierek, 19 barwnik.
        [TestCase(0, "reward_coin")]
        [TestCase(13, "reward_coin")]
        [TestCase(14, "reward_candy")]
        [TestCase(18, "reward_candy")]
        [TestCase(19, "reward_rare_dye")]
        public void Pull_PicksRewardAccordingToWeights(int roll, string expectedRewardId)
        {
            PlayerState state = TestData.Funded(1);

            PullResult result = PullEngine.Pull(state, TestData.Standard(), 1, new ScriptedRandom(roll));

            Assert.IsTrue(result.Success);
            Assert.AreEqual(expectedRewardId, result.Outcomes[0].RewardId);
            Assert.AreEqual(1, state.GetAmount(expectedRewardId) > 0 ? 1 : 0);
        }

        [Test]
        public void Pull_Duplicates_IncreaseAmountInInventory()
        {
            PlayerState state = TestData.Funded(5);
            var rng = new ScriptedRandom();

            PullEngine.Pull(state, TestData.Standard(), 1, rng);
            PullEngine.Pull(state, TestData.Standard(), 1, rng);

            Assert.AreEqual(10, state.GetAmount("reward_coin"));
            Assert.AreEqual(1, state.inventory.Count);
        }

        [Test]
        public void Pull_WithoutTokens_FailsAndChangesNothing()
        {
            PlayerState state = TestData.Funded(0);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            PullResult result = PullEngine.Pull(state, TestData.Standard(), 1, rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.NotEnoughTokens, result.Error);
            Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage));
            Assert.AreEqual(0, result.TokensSpent);
            Assert.AreEqual(0, rng.Calls, "przy odrzuceniu nie wolno losować");
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Pull_Ten_WithNineTokens_FailsAndChangesNothing()
        {
            PlayerState state = TestData.Funded(9);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            PullResult result = PullEngine.Pull(state, TestData.Standard(), 10, rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.NotEnoughTokens, result.Error);
            Assert.AreEqual(0, rng.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Pull_Ten_SpendsTenTokens_AndDrawsTenTimes()
        {
            PlayerState state = TestData.Funded(25);

            PullResult result = PullEngine.Pull(state, TestData.Standard(), 10, new SplitMix64Random(5));

            Assert.IsTrue(result.Success);
            Assert.AreEqual(10, result.TokensSpent);
            Assert.AreEqual(15, state.tokens);
            Assert.AreEqual(10, result.Outcomes.Count);
            Assert.AreEqual(10, state.history.Count);
            Assert.AreEqual(10, state.totalPulls);
        }

        [TestCase(1, false)]
        [TestCase(42, false)]
        [TestCase(2024, false)]
        [TestCase(1, true)]
        [TestCase(42, true)]
        [TestCase(2024, true)]
        public void Pull_Ten_GivesSameResultsAsTenSinglePulls(int seed, bool guaranteeOn)
        {
            // Niski próg N = 4, żeby w dziesięciu próbach gwarancja miała szansę zadziałać.
            var rule = new GuaranteeRule(guaranteeOn, 4, Rarity.Rare);
            PullConfig config = TestData.Make("statue_test", rule, TestData.Coin(), TestData.Candy(), TestData.Dye());

            PlayerState batchState = TestData.Funded(100);
            PlayerState singleState = TestData.Funded(100);

            PullResult batch = PullEngine.Pull(batchState, config, 10, new SplitMix64Random(seed));

            var singleRng = new SplitMix64Random(seed);
            var singles = new List<PullOutcome>();
            for (int i = 0; i < 10; i++)
            {
                PullResult single = PullEngine.Pull(singleState, config, 1, singleRng);
                Assert.IsTrue(single.Success);
                singles.AddRange(single.Outcomes);
            }

            Assert.AreEqual(10, batch.Outcomes.Count);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(singles[i].RewardId, batch.Outcomes[i].RewardId, "próba " + (i + 1));
                Assert.AreEqual(singles[i].Amount, batch.Outcomes[i].Amount, "próba " + (i + 1));
                Assert.AreEqual(singles[i].Guaranteed, batch.Outcomes[i].Guaranteed, "próba " + (i + 1));
            }
            TestData.AssertSameState(batchState, singleState);
        }

        [Test]
        public void Pull_SameSeedAndState_GiveSameResults()
        {
            PlayerState first = TestData.Funded(100);
            PlayerState second = TestData.Funded(100);

            PullEngine.Pull(first, TestData.Standard(), 10, new SplitMix64Random(777));
            PullEngine.Pull(second, TestData.Standard(), 10, new SplitMix64Random(777));

            TestData.AssertSameState(first, second);
        }

        [Test]
        public void Pull_ScaledWeights_GiveSameResultsForSameSeed()
        {
            PullConfig small = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(7), TestData.Candy(2), TestData.Dye(1));
            PullConfig large = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(70), TestData.Candy(20), TestData.Dye(10));

            PlayerState smallState = TestData.Funded(1000);
            PlayerState largeState = TestData.Funded(1000);
            PullResult smallResult = PullEngine.Pull(smallState, small, 200, new SplitMix64Random(31));
            PullResult largeResult = PullEngine.Pull(largeState, large, 200, new SplitMix64Random(31));

            for (int i = 0; i < 200; i++)
                Assert.AreEqual(smallResult.Outcomes[i].RewardId, largeResult.Outcomes[i].RewardId, "próba " + (i + 1));
        }

        [Test]
        public void Pull_InvalidPool_FailsBeforeChargingAnything()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Entry("", Rarity.Common, 1, 10), TestData.Coin());
            PlayerState state = TestData.Funded(10);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            PullResult result = PullEngine.Pull(state, config, 1, rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.InvalidPool, result.Error);
            Assert.IsTrue(TestData.Has(result.Issues, IssueCode.MissingRewardId, IssueSeverity.Error));
            StringAssert.Contains("Statua statue_test", result.ErrorMessage);
            StringAssert.Contains("Pula statue_test", result.ErrorMessage);
            Assert.AreEqual(0, rng.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Pull_ZeroCount_IsRejected()
        {
            PlayerState state = TestData.Funded(10);
            PlayerState before = state.Clone();

            PullResult result = PullEngine.Pull(state, TestData.Standard(), 0, new ScriptedRandom());

            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.InvalidRequest, result.Error);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Pull_History_KeepsOnlyLast50Results()
        {
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom();

            for (int i = 0; i < 60; i++)
                PullEngine.Pull(state, TestData.Standard(), 1, rng);

            Assert.AreEqual(50, state.history.Count);
            Assert.AreEqual(11, state.history[0].number);
            Assert.AreEqual(60, state.history[49].number);
            Assert.AreEqual(60, state.totalPulls);
        }

        [Test]
        public void Pull_ZeroWeightEntry_NeverDrops()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(10), TestData.Dye(0));
            PlayerState state = TestData.Funded(2000);

            PullEngine.Pull(state, config, 2000, new SplitMix64Random(8));

            Assert.AreEqual(0, state.GetAmount("reward_rare_dye"));
            Assert.Greater(state.GetAmount("reward_coin"), 0);
        }
    }
}
