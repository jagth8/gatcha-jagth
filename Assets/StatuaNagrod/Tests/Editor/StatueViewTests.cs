using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Widok statuy: to, co okno gracza pokazuje przed losowaniem. Samo zbudowanie widoku niczego nie zmienia.
    public class StatueViewTests
    {
        [Test]
        public void Create_ShowsNameBalanceCostAndChances()
        {
            PullConfig config = TestData.Standard();
            PlayerState state = TestData.Funded(100);

            StatueView view = StatueView.Create(state, config);

            Assert.AreEqual("statue_test", view.StatueId);
            Assert.AreEqual("Statua statue_test", view.StatueName);
            Assert.AreEqual("Pula statue_test", view.PoolName);
            Assert.AreEqual(100, view.Tokens);
            Assert.AreEqual(1, view.CostSingle);
            Assert.AreEqual(10, view.MultiCount);
            Assert.AreEqual(10, view.CostMulti);
            Assert.IsTrue(view.PoolValid);
            Assert.AreEqual(string.Empty, view.PoolMessage);

            Assert.AreEqual(3, view.Rows.Count);
            Assert.AreEqual("Nazwa reward_coin", view.Rows[0].RewardName);
            Assert.AreEqual(5, view.Rows[0].Amount);
            Assert.AreEqual(70.0, view.Rows[0].NormalPercent, 1e-9);
            Assert.AreEqual("70,00 %", view.Rows[0].NormalPercentText);
            Assert.AreEqual(25.0, view.Rows[1].NormalPercent, 1e-9);
            Assert.AreEqual(5.0, view.Rows[2].NormalPercent, 1e-9);
            Assert.AreEqual(Rarity.Rare, view.Rows[2].Rarity);
        }

        [Test]
        public void Create_RowChances_UseTheSameRuleAsPoolChances()
        {
            // Wagi 7, 2, 1 mają dać te same procenty co 70, 20, 10.
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(7), TestData.Candy(2), TestData.Dye(1));

            StatueView view = StatueView.Create(TestData.Funded(10), config);

            Assert.AreEqual(70.0, view.Rows[0].NormalPercent, 1e-9);
            Assert.AreEqual(20.0, view.Rows[1].NormalPercent, 1e-9);
            Assert.AreEqual(10.0, view.Rows[2].NormalPercent, 1e-9);
        }

        [Test]
        public void Create_WithEnoughTokens_AllowsBothButtons()
        {
            StatueView view = StatueView.Create(TestData.Funded(10), TestData.Standard());

            Assert.IsTrue(view.CanPullSingle);
            Assert.IsTrue(view.CanPullMulti);
            Assert.AreEqual(string.Empty, view.SingleBlockedReason);
            Assert.AreEqual(string.Empty, view.MultiBlockedReason);
        }

        [Test]
        public void Create_WithTooFewTokensForMulti_BlocksOnlyMulti()
        {
            StatueView view = StatueView.Create(TestData.Funded(5), TestData.Standard());

            Assert.IsTrue(view.CanPullSingle);
            Assert.IsFalse(view.CanPullMulti);
            Assert.That(view.MultiBlockedReason, Does.Contain("brakuje 5"));
            Assert.That(view.MultiBlockedReason, Does.Contain("koszt 10"));
        }

        [Test]
        public void Create_WithNoTokens_BlocksBothButtons()
        {
            StatueView view = StatueView.Create(TestData.Funded(0), TestData.Standard());

            Assert.IsFalse(view.CanPullSingle);
            Assert.IsFalse(view.CanPullMulti);
            Assert.That(view.SingleBlockedReason, Does.Contain("brakuje 1"));
        }

        [Test]
        public void Create_WithInvalidPool_BlocksPullingAndNamesStatueAndPool()
        {
            PullConfig config = TestData.Make("statue_zepsuta", GuaranteeRule.Off);

            StatueView view = StatueView.Create(TestData.Funded(100), config);

            Assert.IsFalse(view.PoolValid);
            Assert.IsFalse(view.CanPullSingle);
            Assert.IsFalse(view.CanPullMulti);
            Assert.That(view.PoolMessage, Does.Contain("statue_zepsuta"));
            Assert.That(view.PoolMessage, Does.Contain("Pula statue_zepsuta"));
            Assert.AreEqual(view.PoolMessage, view.SingleBlockedReason);
            Assert.AreEqual(view.PoolMessage, view.MultiBlockedReason);
        }

        [Test]
        public void Create_DoesNotChangeThePlayerState()
        {
            PlayerState state = TestData.Funded(50);
            state.AddReward("reward_coin", 5);
            state.SetMisses("statue_test", 3);
            PlayerState before = state.Clone();

            StatueView.Create(state, TestData.Standard());

            TestData.AssertSameState(before, state);
        }

        // --- Gwarancja ---

        [Test]
        public void Guarantee_Disabled_ShowsNothingAndIgnoresTheCounter()
        {
            PlayerState state = TestData.Funded(10);
            state.SetMisses("statue_test", 19);

            StatueView view = StatueView.Create(state, TestData.Standard());

            Assert.IsFalse(view.GuaranteeEnabled);
            Assert.IsFalse(view.NextPullGuaranteed);
            Assert.IsFalse(view.MultiMayTriggerGuarantee);
            Assert.AreEqual(string.Empty, view.GuaranteeText);
        }

        [Test]
        public void Guarantee_Fresh_CountsPullsUntilTheGuaranteedOne()
        {
            PullConfig config = TestData.Guarded("statue_g", 20);

            StatueView view = StatueView.Create(TestData.Funded(10), config);

            Assert.IsTrue(view.GuaranteeEnabled);
            Assert.AreEqual(20, view.GuaranteeThreshold);
            Assert.AreEqual(0, view.Misses);
            Assert.AreEqual(20, view.PullsUntilGuarantee);
            Assert.IsFalse(view.NextPullGuaranteed);
            Assert.IsFalse(view.MultiMayTriggerGuarantee, "seria ×10 kończy się przed 20. próbą");
            Assert.That(view.GuaranteeText, Does.Contain("20."));
            Assert.That(view.GuaranteeText, Does.Not.Contain("aktywna"));
        }

        [Test]
        public void Guarantee_After12Misses_Shows8PullsAndMultiMayTrigger()
        {
            PullConfig config = TestData.Guarded("statue_g", 20);
            PlayerState state = TestData.Funded(10);
            state.SetMisses("statue_g", 12);

            StatueView view = StatueView.Create(state, config);

            Assert.AreEqual(12, view.Misses);
            Assert.AreEqual(8, view.PullsUntilGuarantee);
            Assert.IsFalse(view.NextPullGuaranteed);
            Assert.IsTrue(view.MultiMayTriggerGuarantee);
            Assert.That(view.GuaranteeText, Does.Contain("8."));
            Assert.That(view.GuaranteeText, Does.Contain("×10"));
        }

        [Test]
        public void Guarantee_After19Misses_NextPullIsGuaranteed_AndRowsShowGuaranteedChances()
        {
            PullConfig config = TestData.Guarded("statue_g", 20);
            PlayerState state = TestData.Funded(10);
            state.SetMisses("statue_g", 19);

            StatueView view = StatueView.Create(state, config);

            Assert.IsTrue(view.NextPullGuaranteed);
            Assert.AreEqual(1, view.PullsUntilGuarantee);
            Assert.That(view.GuaranteeText, Does.Contain("aktywna"));

            // Zwykła nagroda nie może teraz wypaść, rzadka wypada na pewno.
            StatueRowView common = view.Rows[0];
            StatueRowView rare = view.Rows[1];
            Assert.IsFalse(common.EligibleForGuarantee);
            Assert.IsTrue(rare.EligibleForGuarantee);
            Assert.AreEqual(0.0, common.CurrentPercent, 1e-9);
            Assert.AreEqual(100.0, rare.CurrentPercent, 1e-9);
            Assert.AreEqual("100,00 %", rare.CurrentPercentText);
            Assert.AreEqual(100.0, rare.GuaranteedPercent, 1e-9);
            // Szansa w zwykłej próbie pozostaje widoczna obok.
            Assert.AreEqual(100.0 * 100 / 101, common.NormalPercent, 1e-9);
        }

        [Test]
        public void Guarantee_WithoutActiveCounter_CurrentPercentEqualsNormalPercent()
        {
            PullConfig config = TestData.Guarded("statue_g", 20);

            StatueView view = StatueView.Create(TestData.Funded(10), config);

            Assert.AreEqual(view.Rows[0].NormalPercent, view.Rows[0].CurrentPercent, 1e-9);
            Assert.AreEqual(view.Rows[1].NormalPercent, view.Rows[1].CurrentPercent, 1e-9);
        }

        [Test]
        public void Guarantee_CounterOfAnotherStatue_IsNotUsed()
        {
            PullConfig config = TestData.Guarded("statue_g", 20);
            PlayerState state = TestData.Funded(10);
            state.SetMisses("inna_statua", 19);

            StatueView view = StatueView.Create(state, config);

            Assert.AreEqual(0, view.Misses);
            Assert.IsFalse(view.NextPullGuaranteed);
        }

        [Test]
        public void Guarantee_SamePoolDifferentSeason_UsesTheSameStatueCounter()
        {
            // Licznik jest osobny dla statuy i przechodzi między porami.
            PlayerState state = TestData.Funded(10);
            state.SetMisses("statue_g", 19);

            StatueView seasonA = StatueView.Create(state, TestData.Guarded("statue_g", 20, "A"));
            StatueView seasonB = StatueView.Create(state, TestData.Guarded("statue_g", 20, "B"));

            Assert.IsTrue(seasonA.NextPullGuaranteed);
            Assert.IsTrue(seasonB.NextPullGuaranteed);
            Assert.AreEqual("B", seasonB.SeasonId);
        }

        [Test]
        public void RarityLabels_AreDefinedForEveryRarity()
        {
            Assert.AreEqual("zwykła", RarityLabels.Polish(Rarity.Common));
            Assert.AreEqual("niezwykła", RarityLabels.Polish(Rarity.Uncommon));
            Assert.AreEqual("rzadka", RarityLabels.Polish(Rarity.Rare));
            Assert.AreEqual("legendarna", RarityLabels.Polish(Rarity.Legendary));
        }
    }
}
