using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Pula "Guarded": wpis 0 to zwykła nagroda (waga 100), wpis 1 to rzadka (waga 1).
    // Bez zaprogramowanych rzutów ScriptedRandom zawsze rzuca 0, czyli wybiera zwykłą nagrodę.
    public class GuaranteeTests
    {
        [Test]
        public void Guarantee_Triggers_OnTwentiethPull_NotBefore()
        {
            PullConfig config = TestData.Guarded("statue_a", 20);
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom();

            for (int pull = 1; pull <= 19; pull++)
            {
                PullResult result = PullEngine.Pull(state, config, 1, rng);
                Assert.IsFalse(result.Outcomes[0].Guaranteed, "próba " + pull);
                Assert.AreEqual("reward_common", result.Outcomes[0].RewardId, "próba " + pull);
            }
            Assert.AreEqual(19, state.GetMisses("statue_a"));

            PullResult twentieth = PullEngine.Pull(state, config, 1, rng);

            Assert.IsTrue(twentieth.Outcomes[0].Guaranteed);
            Assert.AreEqual("reward_rare", twentieth.Outcomes[0].RewardId);
            Assert.AreEqual(1, twentieth.GuaranteesTriggered);
            Assert.AreEqual(0, state.GetMisses("statue_a"), "licznik po gwarancji wraca do 0");
        }

        [Test]
        public void Guarantee_NaturalRareHit_ResetsCounter()
        {
            PullConfig config = TestData.Guarded("statue_a", 20);
            PlayerState state = TestData.Funded(100);
            // Cztery zwykłe wyniki, potem rzut 100 trafia rzadką nagrodę (wagi 100 i 1, razem 101).
            var rng = new ScriptedRandom(0, 0, 0, 0, 100);

            for (int pull = 1; pull <= 4; pull++)
                PullEngine.Pull(state, config, 1, rng);
            Assert.AreEqual(4, state.GetMisses("statue_a"));

            PullResult fifth = PullEngine.Pull(state, config, 1, rng);
            Assert.AreEqual("reward_rare", fifth.Outcomes[0].RewardId);
            Assert.IsFalse(fifth.Outcomes[0].Guaranteed, "to trafienie naturalne, nie gwarancja");
            Assert.AreEqual(0, state.GetMisses("statue_a"));

            // Od tej chwili liczymy od nowa: próby 6-24 to 19 nietrafień, gwarancja dopiero w próbie 25.
            for (int pull = 6; pull <= 24; pull++)
            {
                PullResult result = PullEngine.Pull(state, config, 1, rng);
                Assert.IsFalse(result.Outcomes[0].Guaranteed, "próba " + pull);
            }
            PullResult guaranteed = PullEngine.Pull(state, config, 1, rng);
            Assert.IsTrue(guaranteed.Outcomes[0].Guaranteed);
            Assert.AreEqual("reward_rare", guaranteed.Outcomes[0].RewardId);
        }

        [Test]
        public void Guarantee_WithThresholdTwo_TriggersOnSecondPull()
        {
            PullConfig config = TestData.Guarded("statue_a", 2);
            PlayerState state = TestData.Funded(10);
            var rng = new ScriptedRandom();

            PullResult first = PullEngine.Pull(state, config, 1, rng);
            PullResult second = PullEngine.Pull(state, config, 1, rng);

            Assert.IsFalse(first.Outcomes[0].Guaranteed);
            Assert.IsTrue(second.Outcomes[0].Guaranteed);
        }

        [Test]
        public void Guarantee_Disabled_NeverTriggers_AndKeepsNoCounter()
        {
            PullConfig config = TestData.MakeInSeason("statue_a", "A", GuaranteeRule.Off,
                TestData.Entry("reward_common", Rarity.Common, 1, 100),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 1));
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom();

            PullResult result = PullEngine.Pull(state, config, 100, rng);

            Assert.AreEqual(0, result.GuaranteesTriggered);
            Assert.AreEqual(100, state.GetAmount("reward_common"));
            Assert.AreEqual(0, state.GetAmount("reward_rare"));
            Assert.AreEqual(0, state.progress.Count);
        }

        [Test]
        public void Guarantee_CounterIsSeparatePerStatue()
        {
            PullConfig statueA = TestData.Guarded("statue_a", 20);
            PullConfig statueB = TestData.Guarded("statue_b", 20);
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom();

            PullEngine.Pull(state, statueA, 19, rng);
            PullResult firstOnB = PullEngine.Pull(state, statueB, 1, rng);

            Assert.IsFalse(firstOnB.Outcomes[0].Guaranteed);
            Assert.AreEqual(19, state.GetMisses("statue_a"));
            Assert.AreEqual(1, state.GetMisses("statue_b"));

            PullResult twentiethOnA = PullEngine.Pull(state, statueA, 1, rng);
            Assert.IsTrue(twentiethOnA.Outcomes[0].Guaranteed);
        }

        [Test]
        public void Guarantee_CounterCarriesOverBetweenSeasons()
        {
            PullConfig seasonA = TestData.Guarded("statue_a", 20, "A", "common_a", "rare_a");
            PullConfig seasonB = TestData.Guarded("statue_a", 20, "B", "common_b", "rare_b");
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom();

            PullEngine.Pull(state, seasonA, 10, rng);
            PullEngine.Pull(state, seasonB, 9, rng);
            Assert.AreEqual(19, state.GetMisses("statue_a"));

            PullResult next = PullEngine.Pull(state, seasonB, 1, rng);

            Assert.IsTrue(next.Outcomes[0].Guaranteed);
            Assert.AreEqual("rare_b", next.Outcomes[0].RewardId, "gwarancja losuje z puli bieżącej pory");
        }

        // Pula: zwykła (100), rzadka (3), legendarna (1). Gwarancja od "Rare" losuje tylko z dwóch ostatnich,
        // więc razem 4 wagi: rzuty 0-2 to rzadka, rzut 3 to legendarna.
        [TestCase(0, "reward_rare")]
        [TestCase(2, "reward_rare")]
        [TestCase(3, "reward_legendary")]
        public void Guarantee_DrawsProportionallyToEligibleWeights(int roll, string expectedRewardId)
        {
            PullConfig config = MakeThreeTierConfig();
            PlayerState state = TestData.Funded(5);
            state.SetMisses("statue_a", 19);

            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom(roll));

            Assert.IsTrue(result.Outcomes[0].Guaranteed);
            Assert.AreEqual(expectedRewardId, result.Outcomes[0].RewardId);
        }

        [Test]
        public void Guarantee_LegendaryHit_AlsoResetsCounter()
        {
            PullConfig config = MakeThreeTierConfig();
            PlayerState state = TestData.Funded(5);
            state.SetMisses("statue_a", 7);

            // Wagi 100/3/1, razem 104: rzut 103 trafia legendarną nagrodę naturalnie (to "rzadka lub lepsza").
            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom(103));

            Assert.AreEqual("reward_legendary", result.Outcomes[0].RewardId);
            Assert.IsFalse(result.Outcomes[0].Guaranteed);
            Assert.AreEqual(0, state.GetMisses("statue_a"));
        }

        [Test]
        public void Guarantee_Enabled_WithoutEligibleReward_FailsBeforeCharging()
        {
            PullConfig config = TestData.MakeInSeason("statue_a", "A", new GuaranteeRule(true, 5, Rarity.Legendary),
                TestData.Entry("reward_common", Rarity.Common, 1, 100),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 1));
            PlayerState state = TestData.Funded(10);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            PullResult result = PullEngine.Pull(state, config, 1, rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.InvalidPool, result.Error);
            Assert.IsTrue(TestData.Has(result.Issues, IssueCode.GuaranteeWithoutEligibleReward, IssueSeverity.Error));
            StringAssert.Contains("Statua statue_a", result.ErrorMessage);
            Assert.AreEqual(0, rng.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Guarantee_FailedPull_DoesNotChangeCounter()
        {
            PullConfig config = TestData.Guarded("statue_a", 20);
            PlayerState state = TestData.Funded(0);
            state.SetMisses("statue_a", 5);

            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom());

            Assert.IsFalse(result.Success);
            Assert.AreEqual(5, state.GetMisses("statue_a"));
        }

        [Test]
        public void Guarantee_InsideTenPulls_CanTriggerMoreThanOnce()
        {
            PullConfig config = TestData.Guarded("statue_a", 5);
            PlayerState state = TestData.Funded(10);

            // Próby 1-4 to nietrafienia, 5 jest gwarantowana, 6-9 nietrafienia, 10 znowu gwarantowana.
            PullResult result = PullEngine.Pull(state, config, 10, new ScriptedRandom());

            Assert.AreEqual(2, result.GuaranteesTriggered);
            Assert.IsTrue(result.Outcomes[4].Guaranteed);
            Assert.IsTrue(result.Outcomes[9].Guaranteed);
            Assert.AreEqual(0, state.GetMisses("statue_a"));
        }

        private static PullConfig MakeThreeTierConfig()
        {
            return TestData.MakeInSeason("statue_a", "A", new GuaranteeRule(true, 20, Rarity.Rare),
                TestData.Entry("reward_common", Rarity.Common, 1, 100),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 3),
                TestData.Entry("reward_legendary", Rarity.Legendary, 1, 1));
        }
    }
}
