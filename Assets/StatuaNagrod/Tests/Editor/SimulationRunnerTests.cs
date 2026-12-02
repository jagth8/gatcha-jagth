using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class SimulationRunnerTests
    {
        private const int Seed = 12345;

        private static string HitsOf(SimulationReport report)
        {
            var parts = new List<string>();
            foreach (SimulationRow row in report.Rows)
                parts.Add(row.Hits.ToString());
            return string.Join(",", parts);
        }

        [Test]
        public void Run_SameSeedAndConfig_GivesIdenticalReport()
        {
            SimulationResult a = SimulationRunner.Run(TestData.Standard(), 5000, Seed);
            SimulationResult b = SimulationRunner.Run(TestData.Standard(), 5000, Seed);

            Assert.IsTrue(a.Success);
            Assert.IsTrue(b.Success);
            Assert.AreEqual(a.Report.ToText(), b.Report.ToText());
        }

        [Test]
        public void Run_DifferentSeeds_GiveDifferentHitCounts()
        {
            SimulationResult a = SimulationRunner.Run(TestData.Standard(), 20000, 1);
            SimulationResult b = SimulationRunner.Run(TestData.Standard(), 20000, 2);

            Assert.AreNotEqual(HitsOf(a.Report), HitsOf(b.Report));
        }

        [Test]
        public void Run_HitsSumToTrials_AndGuaranteedHitsSumToGuaranteesTriggered()
        {
            SimulationResult result = SimulationRunner.Run(TestData.Guarded("statue_g", 20), 30000, Seed);

            long hitSum = 0;
            long guaranteedSum = 0;
            foreach (SimulationRow row in result.Report.Rows)
            {
                hitSum += row.Hits;
                guaranteedSum += row.GuaranteedHits;
            }

            Assert.AreEqual(30000, result.Report.CompletedTrials);
            Assert.AreEqual(30000, hitSum);
            Assert.AreEqual(result.Report.GuaranteesTriggered, guaranteedSum);
            Assert.Greater(result.Report.GuaranteesTriggered, 0);
        }

        [Test]
        public void Run_WithoutGuarantee_TriggersNoGuarantees()
        {
            SimulationResult result = SimulationRunner.Run(TestData.Standard(), 20000, Seed);

            Assert.AreEqual(0, result.Report.GuaranteesTriggered);
            foreach (SimulationRow row in result.Report.Rows)
                Assert.AreEqual(0, row.GuaranteedHits);
        }

        [Test]
        public void Run_ScaledWeights_GiveTheSameHitsForTheSameSeed()
        {
            PullConfig tens = TestData.Make("statue_t", GuaranteeRule.Off,
                TestData.Coin(70), TestData.Candy(20), TestData.Dye(10));
            PullConfig units = TestData.Make("statue_t", GuaranteeRule.Off,
                TestData.Coin(7), TestData.Candy(2), TestData.Dye(1));

            SimulationResult a = SimulationRunner.Run(tens, 10000, Seed);
            SimulationResult b = SimulationRunner.Run(units, 10000, Seed);

            Assert.AreEqual(HitsOf(a.Report), HitsOf(b.Report));
        }

        [Test]
        public void Run_WithoutGuarantee_ObservedChancesAreCloseToPoolChances()
        {
            SimulationResult result = SimulationRunner.Run(TestData.Standard(), 100000, Seed);

            IReadOnlyList<SimulationRow> rows = result.Report.Rows;
            Assert.AreEqual(70.0, rows[0].NormalChancePercent, 1e-9);
            Assert.AreEqual(25.0, rows[1].NormalChancePercent, 1e-9);
            Assert.AreEqual(5.0, rows[2].NormalChancePercent, 1e-9);
            Assert.AreEqual(70.0, rows[0].ObservedPercent, 1.0);
            Assert.AreEqual(25.0, rows[1].ObservedPercent, 1.0);
            Assert.AreEqual(5.0, rows[2].ObservedPercent, 0.5);
        }

        [Test]
        public void Run_WithGuarantee_RareShareMatchesTheory_AndPoolChanceStaysTheSame()
        {
            // Pula 100 : 1 (zwykła : rzadka), gwarancja N = 20.
            // Średnia długość cyklu między rzadkimi to suma q^(k-1) dla k = 1..20 = 18,226 (q = 100/101).
            // Udział rzadkich = 1 / 18,226 = 5,4867 %. Udział prób gwarantowanych = q^19 / 18,226 = 4,5415 %.
            SimulationResult result = SimulationRunner.Run(TestData.Guarded("statue_g", 20), 200000, Seed);
            SimulationReport report = result.Report;
            SimulationRow common = report.Rows[0];
            SimulationRow rare = report.Rows[1];

            Assert.AreEqual(1.0 / 101.0 * 100.0, rare.NormalChancePercent, 1e-6, "szansa samej puli się nie zmienia");
            Assert.AreEqual(100.0, rare.GuaranteedChancePercent, 1e-9);
            Assert.AreEqual(0.0, common.GuaranteedChancePercent, 1e-9);

            Assert.AreEqual(5.4867, rare.ObservedPercent, 0.4, "wynik po gwarancji jest wyraźnie wyższy niż szansa puli");
            Assert.AreEqual(5.4867, report.RareOrBetterPercent, 0.4);
            Assert.AreEqual(4.5415, report.GuaranteesPercent, 0.4);
            Assert.Greater(rare.ObservedPercent, rare.NormalChancePercent * 4);
        }

        [Test]
        public void Run_GivesTheSameCountsAsPullingOneByOneWithTheSameSeed()
        {
            PullConfig config = TestData.Guarded("statue_g", 20);
            const int trials = 3000;

            SimulationResult result = SimulationRunner.Run(config, trials, Seed);

            PlayerState state = TestData.Funded(trials);
            var rng = new SplitMix64Random(Seed);
            long commonHits = 0;
            long rareHits = 0;
            long guarantees = 0;
            for (int i = 0; i < trials; i++)
            {
                PullResult pull = PullEngine.Pull(state, config, 1, rng);
                Assert.IsTrue(pull.Success);
                PullOutcome outcome = pull.Outcomes[0];
                if (outcome.RewardId == "reward_common")
                    commonHits++;
                else
                    rareHits++;
                if (outcome.Guaranteed)
                    guarantees++;
            }

            Assert.AreEqual(commonHits, result.Report.Rows[0].Hits);
            Assert.AreEqual(rareHits, result.Report.Rows[1].Hits);
            Assert.AreEqual(guarantees, result.Report.GuaranteesTriggered);
        }

        [Test]
        public void Run_WithCostAbovePerPull_StillRunsAllTrials()
        {
            var config = new PullConfig("statue_c", "Statua statue_c", "Pula statue_c", "A", 3, 10,
                GuaranteeRule.Off, new[] { TestData.Coin(), TestData.Candy() });

            SimulationResult result = SimulationRunner.Run(config, 2500, Seed);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2500, result.Report.CompletedTrials);
        }

        [Test]
        public void Run_InvalidPool_FailsWithMessageNamingStatueAndPool()
        {
            PullConfig config = TestData.Make("statue_bad", GuaranteeRule.Off, TestData.Coin(0), TestData.Candy(0));

            SimulationResult result = SimulationRunner.Run(config, 1000, Seed);

            Assert.IsFalse(result.Success);
            Assert.IsNull(result.Report);
            StringAssert.Contains("Statua statue_bad", result.ErrorMessage);
            StringAssert.Contains("Pula statue_bad", result.ErrorMessage);
            Assert.IsTrue(TestData.Has(result.Issues, IssueCode.ZeroTotalWeight, IssueSeverity.Error));
        }

        [Test]
        public void Run_GuaranteeWithoutRareReward_FailsAndSaysWhy()
        {
            PullConfig config = TestData.Make("statue_bad", new GuaranteeRule(true, 20, Rarity.Rare),
                TestData.Coin(), TestData.Candy());

            SimulationResult result = SimulationRunner.Run(config, 1000, Seed);

            Assert.IsFalse(result.Success);
            StringAssert.Contains("gwarancja", result.ErrorMessage);
            Assert.IsTrue(TestData.Has(result.Issues, IssueCode.GuaranteeWithoutEligibleReward, IssueSeverity.Error));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Run_TrialsBelowOne_Fails(int trials)
        {
            SimulationResult result = SimulationRunner.Run(TestData.Standard(), trials, Seed);

            Assert.IsFalse(result.Success);
            Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage));
        }

        [Test]
        public void Run_TrialsAboveMaximum_Fails()
        {
            SimulationResult result = SimulationRunner.Run(TestData.Standard(), SimulationRunner.MaxTrials + 1, Seed);

            Assert.IsFalse(result.Success);
        }

        [Test]
        public void Run_Cancel_ReturnsPartialReportMarkedAsCanceled()
        {
            int calls = 0;

            SimulationResult result = SimulationRunner.Run(TestData.Standard(), 5000, Seed, done =>
            {
                calls++;
                return false;
            });

            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.Report.Canceled);
            Assert.AreEqual(1, calls);
            Assert.AreEqual(SimulationRunner.BatchSize, result.Report.CompletedTrials);
            Assert.AreEqual(5000, result.Report.RequestedTrials);

            long hitSum = 0;
            foreach (SimulationRow row in result.Report.Rows)
                hitSum += row.Hits;
            Assert.AreEqual(SimulationRunner.BatchSize, hitSum);
            StringAssert.Contains("przerwano", result.Report.ToText());
        }

        [Test]
        public void Run_ProgressCallback_ReportsGrowingCounts_AndSkipsTheFinalBatch()
        {
            var seen = new List<int>();

            SimulationResult result = SimulationRunner.Run(TestData.Standard(), 2500, Seed, done =>
            {
                seen.Add(done);
                return true;
            });

            Assert.IsTrue(result.Success);
            Assert.IsFalse(result.Report.Canceled);
            Assert.AreEqual(2500, result.Report.CompletedTrials);
            CollectionAssert.AreEqual(new[] { 1000, 2000 }, seen);
        }

        [Test]
        public void ReportText_ContainsStatuePoolSeedAndEveryReward()
        {
            SimulationResult result = SimulationRunner.Run(TestData.Standard(), 5000, Seed);

            string text = result.Report.ToText();

            StringAssert.Contains("Statua statue_test", text);
            StringAssert.Contains("Pula statue_test", text);
            StringAssert.Contains("pora A", text);
            StringAssert.Contains("ziarno: 12345", text);
            StringAssert.Contains("Nazwa reward_coin", text);
            StringAssert.Contains("Nazwa reward_candy", text);
            StringAssert.Contains("Nazwa reward_rare_dye", text);
            StringAssert.Contains("70,00 %", text);
            StringAssert.Contains("Gwarancja: wyłączona", text);
        }

        [Test]
        public void ReportText_WithGuarantee_ShowsThresholdAndTriggeredCount()
        {
            SimulationResult result = SimulationRunner.Run(TestData.Guarded("statue_g", 20), 5000, Seed);

            string text = result.Report.ToText();

            StringAssert.Contains("Gwarancja: włączona", text);
            StringAssert.Contains("próba nr 20 po 19 nietrafieniach", text);
            StringAssert.Contains("Gwarancja zadziałała: " + result.Report.GuaranteesTriggered + " razy", text);
        }
    }
}
