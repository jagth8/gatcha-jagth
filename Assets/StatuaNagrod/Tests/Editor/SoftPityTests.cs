using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace StatuaNagrod.Tests
{
    // Miękka gwarancja: im więcej nietrafień z rzędu, tym większa szansa na rzadką nagrodę.
    // Pula wzorcowa: zwykła 90 / rzadka 10 (szansa na rzadką 10 %), twarda gwarancja przy N = 10 (po 9 nietrafieniach),
    // miękka od 3 nietrafień, +10 punktów proc. na każde kolejne. Liczby są policzone ręcznie:
    //   3 nietrafienia: 20 %, 4: 30 %, 5: 40 %, ..., 8: 70 %, a 9 nietrafień to już twarda gwarancja.
    public class SoftPityTests
    {
        private const string StatueId = "statue_soft";

        private static GuaranteeRule SoftRule()
        {
            return new GuaranteeRule(true, 10, Rarity.Rare, 3, 1000);
        }

        private static PullConfig Config(GuaranteeRule rule)
        {
            return TestData.Make(StatueId, rule,
                TestData.Entry("reward_common", Rarity.Common, 1, 90),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 10));
        }

        private static PlayerState StateWithMisses(int misses, int tokens = 100)
        {
            PlayerState state = TestData.Funded(tokens);
            state.SetMisses(StatueId, misses);
            return state;
        }

        // ------------------------------------------------------------------ liczby i kroki

        [TestCase(5.0, 500)]
        [TestCase(0.01, 1)]
        [TestCase(12.5, 1250)]
        [TestCase(100.0, 10000)]
        [TestCase(150.0, 10000)]
        [TestCase(-3.0, 0)]
        [TestCase(double.NaN, 0)]
        public void ToBasisPoints_ConvertsAndClamps(double percentagePoints, int expected)
        {
            Assert.AreEqual(expected, SoftPityMath.ToBasisPoints(percentagePoints));
        }

        [TestCase(0, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(8, 6)]
        public void Steps_CountFromTheStartingMiss(int misses, int expected)
        {
            Assert.AreEqual(expected, SoftPityMath.Steps(SoftRule(), misses));
        }

        [Test]
        public void Steps_AreZero_WhenSoftPityIsNotConfigured()
        {
            Assert.AreEqual(0, SoftPityMath.Steps(new GuaranteeRule(true, 10, Rarity.Rare), 8));
            Assert.AreEqual(0, SoftPityMath.Steps(new GuaranteeRule(true, 10, Rarity.Rare, 3, 0), 8));
            Assert.AreEqual(0, SoftPityMath.Steps(new GuaranteeRule(true, 10, Rarity.Rare, 0, 1000), 8));
        }

        [Test]
        public void Steps_AreZero_WhenGuaranteeIsOff()
        {
            Assert.AreEqual(0, SoftPityMath.Steps(new GuaranteeRule(false, 10, Rarity.Rare, 3, 1000), 8));
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(8, true)]
        [TestCase(9, false)] // twarda gwarancja wyprzedza podbicie
        [TestCase(40, false)]
        public void Applies_OnlyBetweenSoftStartAndHardGuarantee(int misses, bool expected)
        {
            Assert.AreEqual(expected, SoftPityMath.Applies(SoftRule(), misses));
        }

        [Test]
        public void TargetBasisPoints_AddsStepsAndStopsAtOneHundredPercent()
        {
            Assert.AreEqual(2000, SoftPityMath.TargetBasisPoints(1000, 1, 1000));
            Assert.AreEqual(7000, SoftPityMath.TargetBasisPoints(1000, 6, 1000));
            Assert.AreEqual(10000, SoftPityMath.TargetBasisPoints(1000, 50, 1000));
            Assert.AreEqual(1000, SoftPityMath.TargetBasisPoints(1000, 0, 1000));
            Assert.AreEqual(1000, SoftPityMath.TargetBasisPoints(1000, -4, 1000));
            Assert.AreEqual(10000, SoftPityMath.TargetBasisPoints(1000, int.MaxValue, int.MaxValue));
        }

        // ------------------------------------------------------------------ wagi i szanse

        [Test]
        public void Weights_BelowTheStart_AreThePlainWeights()
        {
            CollectionAssert.AreEqual(new long[] { 90, 10 }, SoftPityMath.Weights(Config(SoftRule()), 2));
            CollectionAssert.AreEqual(new long[] { 90, 10 }, SoftPityMath.Weights(Config(SoftRule()), 0));
        }

        [Test]
        public void Weights_FirstSteps_GiveTwentyAndThirtyPercent()
        {
            PullConfig config = Config(SoftRule());

            // 3 nietrafienia: 20 % rzadkiej = 90 : 360 w skróconych liczbach.
            CollectionAssert.AreEqual(new long[] { 360, 90 }, SoftPityMath.Weights(config, 3));
            // 4 nietrafienia: 30 %.
            CollectionAssert.AreEqual(new long[] { 630, 270 }, SoftPityMath.Weights(config, 4));
        }

        [Test]
        public void Percentages_FollowTheStepsExactly()
        {
            PullConfig config = Config(SoftRule());

            Assert.AreEqual(10.0, SoftPityMath.RareOrBetterPercent(config, 0), 1e-9);
            Assert.AreEqual(10.0, SoftPityMath.RareOrBetterPercent(config, 2), 1e-9);
            Assert.AreEqual(20.0, SoftPityMath.RareOrBetterPercent(config, 3), 1e-9);
            Assert.AreEqual(30.0, SoftPityMath.RareOrBetterPercent(config, 4), 1e-9);
            Assert.AreEqual(70.0, SoftPityMath.RareOrBetterPercent(config, 8), 1e-9);

            double[] atThree = SoftPityMath.Percentages(config, 3);
            Assert.AreEqual(80.0, atThree[0], 1e-9);
            Assert.AreEqual(20.0, atThree[1], 1e-9);
        }

        [Test]
        public void Weights_InTheHardGuaranteePull_AreThePlainWeights()
        {
            CollectionAssert.AreEqual(new long[] { 90, 10 }, SoftPityMath.Weights(Config(SoftRule()), 9));
        }

        [Test]
        public void Weights_KeepProportionsInsideEachGroup()
        {
            // Pula: zwykła 60, niezwykła 30, rzadka 8, legendarna 2. Szansa na rzadką lub lepszą: 10 %. Od 1 nietrafienia +10 pkt.
            PullConfig config = TestData.Make(StatueId, new GuaranteeRule(true, 20, Rarity.Rare, 1, 1000),
                TestData.Entry("reward_common", Rarity.Common, 1, 60),
                TestData.Entry("reward_uncommon", Rarity.Uncommon, 1, 30),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 8),
                TestData.Entry("reward_legendary", Rarity.Legendary, 1, 2));

            double[] chances = SoftPityMath.Percentages(config, 1);

            Assert.AreEqual(53.3333333333, chances[0], 1e-6);
            Assert.AreEqual(26.6666666667, chances[1], 1e-6);
            Assert.AreEqual(16.0, chances[2], 1e-9);
            Assert.AreEqual(4.0, chances[3], 1e-9);
            Assert.AreEqual(100.0, chances[0] + chances[1] + chances[2] + chances[3], 1e-9);
        }

        [Test]
        public void Weights_AtOneHundredPercent_LeaveOnlyRareRewards()
        {
            PullConfig config = Config(new GuaranteeRule(true, 10, Rarity.Rare, 1, 10000));

            CollectionAssert.AreEqual(new long[] { 0, 10 }, SoftPityMath.Weights(config, 1));
        }

        [Test]
        public void Weights_NothingToBoost_WhenThereAreNoRareRewards()
        {
            PullConfig config = TestData.Make(StatueId, SoftRule(),
                TestData.Entry("reward_a", Rarity.Common, 1, 90),
                TestData.Entry("reward_b", Rarity.Uncommon, 1, 10));

            CollectionAssert.AreEqual(new long[] { 90, 10 }, SoftPityMath.Weights(config, 5));
        }

        [Test]
        public void Weights_NothingToBoost_WhenEveryRewardIsRare()
        {
            PullConfig config = TestData.Make(StatueId, SoftRule(),
                TestData.Entry("reward_a", Rarity.Rare, 1, 90),
                TestData.Entry("reward_b", Rarity.Legendary, 1, 10));

            CollectionAssert.AreEqual(new long[] { 90, 10 }, SoftPityMath.Weights(config, 5));
        }

        [Test]
        public void Weights_IgnoreZeroAndNegativeWeights()
        {
            PullConfig config = TestData.Make(StatueId, new GuaranteeRule(true, 10, Rarity.Rare, 1, 1000),
                TestData.Entry("reward_common", Rarity.Common, 1, 90),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 10),
                TestData.Entry("reward_off", Rarity.Rare, 1, 0),
                TestData.Entry("reward_negative", Rarity.Rare, 1, -5));

            long[] weights = SoftPityMath.Weights(config, 1);

            Assert.AreEqual(0L, weights[2]);
            Assert.AreEqual(0L, weights[3]);
            Assert.AreEqual(20.0, SoftPityMath.RareOrBetterPercent(config, 1), 1e-9);
        }

        [Test]
        public void Weights_AreLeftAloneWhenTheNumbersWouldOverflow()
        {
            PullConfig config = TestData.Make(StatueId, new GuaranteeRule(true, 10, Rarity.Rare, 1, 1000),
                TestData.Entry("reward_common", Rarity.Common, 1, int.MaxValue),
                TestData.Entry("reward_common2", Rarity.Common, 1, int.MaxValue),
                TestData.Entry("reward_rare", Rarity.Rare, 1, int.MaxValue),
                TestData.Entry("reward_rare2", Rarity.Rare, 1, int.MaxValue));

            long[] weights = SoftPityMath.Weights(config, 1);

            CollectionAssert.AreEqual(new long[] { int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue }, weights);
        }

        // ------------------------------------------------------------------ losowanie jedną liczbą

        [Test]
        public void Pick_UsesExactlyOneRoll_AndReducesTheWeights()
        {
            var rng = new ScriptedRandom(3);

            int picked = SoftPityMath.Pick(new long[] { 360, 90 }, rng);

            Assert.AreEqual(0, picked); // skrócone do 4 : 1, rzut 3 to jeszcze zwykła
            Assert.AreEqual(1, rng.Calls);
        }

        [Test]
        public void Pick_LastRollOfTheReducedRange_IsTheRareReward()
        {
            Assert.AreEqual(1, SoftPityMath.Pick(new long[] { 360, 90 }, new ScriptedRandom(4)));
        }

        [Test]
        public void Pick_ReturnsMinusOne_WhenAllWeightsAreZero()
        {
            var rng = new ScriptedRandom();

            Assert.AreEqual(-1, SoftPityMath.Pick(new long[] { 0, 0 }, rng));
            Assert.AreEqual(0, rng.Calls);
        }

        // ------------------------------------------------------------------ silnik losowania

        [Test]
        public void Engine_BoostedPull_TurnsTheSameRollIntoARareReward()
        {
            PlayerState state = StateWithMisses(3);

            // Rzut 4 z zakresu 0..4 po podbiciu (zwykła 4 : rzadka 1) to rzadka. Bez podbicia (9 : 1) byłaby zwykła.
            PullResult result = PullEngine.Pull(state, Config(SoftRule()), 1, new ScriptedRandom(4));

            Assert.IsTrue(result.Success, result.ErrorMessage);
            PullOutcome outcome = result.Outcomes[0];
            Assert.AreEqual("reward_rare", outcome.RewardId);
            Assert.IsTrue(outcome.SoftBoosted);
            Assert.IsFalse(outcome.Guaranteed);
            Assert.AreEqual(0, state.GetMisses(StatueId));
        }

        [Test]
        public void Engine_BelowTheStart_SameRollGivesACommonRewardAndIsNotBoosted()
        {
            PlayerState state = StateWithMisses(2);

            PullResult result = PullEngine.Pull(state, Config(SoftRule()), 1, new ScriptedRandom(4));

            PullOutcome outcome = result.Outcomes[0];
            Assert.AreEqual("reward_common", outcome.RewardId);
            Assert.IsFalse(outcome.SoftBoosted);
            Assert.AreEqual(3, state.GetMisses(StatueId));
        }

        [Test]
        public void Engine_BoostedMiss_StillRaisesTheCounter()
        {
            PlayerState state = StateWithMisses(3);

            PullResult result = PullEngine.Pull(state, Config(SoftRule()), 1, new ScriptedRandom(0));

            Assert.AreEqual("reward_common", result.Outcomes[0].RewardId);
            Assert.IsTrue(result.Outcomes[0].SoftBoosted);
            Assert.AreEqual(4, state.GetMisses(StatueId));
        }

        [Test]
        public void Engine_HardGuaranteePull_IsNotMarkedAsSoftBoosted()
        {
            PlayerState state = StateWithMisses(9);

            PullResult result = PullEngine.Pull(state, Config(SoftRule()), 1, new ScriptedRandom(0));

            PullOutcome outcome = result.Outcomes[0];
            Assert.IsTrue(outcome.Guaranteed);
            Assert.IsFalse(outcome.SoftBoosted);
            Assert.AreEqual("reward_rare", outcome.RewardId);
        }

        [Test]
        public void Engine_WithoutSoftPity_BehavesAsBefore()
        {
            PlayerState state = StateWithMisses(5);
            PullConfig config = Config(new GuaranteeRule(true, 10, Rarity.Rare));

            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom(4));

            Assert.AreEqual("reward_common", result.Outcomes[0].RewardId);
            Assert.IsFalse(result.Outcomes[0].SoftBoosted);
        }

        [Test]
        public void Engine_SoftSettingsWithGuaranteeOff_DoNothing()
        {
            PlayerState state = StateWithMisses(5);
            PullConfig config = Config(new GuaranteeRule(false, 10, Rarity.Rare, 3, 1000));

            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom(4));

            Assert.AreEqual("reward_common", result.Outcomes[0].RewardId);
            Assert.IsFalse(result.Outcomes[0].SoftBoosted);
            Assert.AreEqual(5, state.GetMisses(StatueId)); // gwarancja wyłączona = licznik się nie rusza
        }

        [Test]
        public void Engine_UsesOneRandomNumberPerPull_AlsoWhenBoosted()
        {
            PlayerState state = StateWithMisses(3);
            var rng = new ScriptedRandom(0, 0, 0, 0, 0);

            PullResult result = PullEngine.Pull(state, Config(SoftRule()), 5, rng);

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(5, rng.Calls);
        }

        [Test]
        public void Engine_MultiPull_GivesTheSameAsSinglePulls()
        {
            PullConfig config = Config(SoftRule());
            PlayerState multi = StateWithMisses(0, 400);
            PlayerState singles = StateWithMisses(0, 400);
            var multiRng = new SplitMix64Random(2024);
            var singleRng = new SplitMix64Random(2024);

            PullEngine.Pull(multi, config, 200, multiRng);
            for (int i = 0; i < 200; i++)
                PullEngine.Pull(singles, config, 1, singleRng);

            TestData.AssertSameState(singles, multi);
        }

        [Test]
        public void Engine_AverageSeriesLength_MatchesTheCalculator()
        {
            // Pula zwykła 9 / rzadka 1, twarda gwarancja przy N = 4, miękka od 1 nietrafienia, +40 pkt proc. na nietrafienie.
            // Ręcznie: szansa na rzadką w kolejnych próbach 10 %, 50 %, 90 %, 100 % (twarda), średnio 2,395 próby.
            PullConfig config = TestData.Make(StatueId, new GuaranteeRule(true, 4, Rarity.Rare, 1, 4000),
                TestData.Entry("reward_common", Rarity.Common, 1, 9),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 1));

            var rng = new SplitMix64Random(777);
            const int chains = 20000;
            long totalPulls = 0;
            for (int chain = 0; chain < chains; chain++)
            {
                PlayerState state = TestData.Funded(100);
                int pulls = 0;
                while (true)
                {
                    PullResult result = PullEngine.Pull(state, config, 1, rng);
                    pulls++;
                    if (result.Outcomes[0].RewardId == "reward_rare")
                        break;
                    Assert.Less(pulls, 5, "twarda gwarancja musi zakończyć serię najpóźniej w 4. próbie");
                }
                totalPulls += pulls;
            }

            double average = totalPulls / (double)chains;
            PullCalculation expected = PullCalculator.Calculate(config, new[] { 1 });

            // Błąd standardowy średniej to około 0,007, więc tolerancja 0,05 ma duży zapas.
            Assert.AreEqual(expected.ExpectedPulls, average, 0.05);
        }

        // ------------------------------------------------------------------ kalkulator

        private static PullConfig ChainConfig(GuaranteeRule rule)
        {
            return TestData.Make(StatueId, rule,
                TestData.Entry("reward_common", Rarity.Common, 1, 9),
                TestData.Entry("reward_rare", Rarity.Rare, 1, 1));
        }

        [Test]
        public void Calculator_SoftPity_MatchesHandCalculation()
        {
            // Próby: 10 %, 50 %, 90 %, 100 %. Przeżycie po kolejnych próbach: 0,9; 0,45; 0,045; 0.
            // Średnia = 1 + 0,9 + 0,45 + 0,045 = 2,395.
            PullCalculation result = PullCalculator.Calculate(ChainConfig(new GuaranteeRule(true, 4, Rarity.Rare, 1, 4000)), new[] { 1 });

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(0.1, result.NormalChance, 1e-12);
            Assert.AreEqual(1.0, result.GuaranteedChance, 1e-12);
            Assert.AreEqual(2.395, result.ExpectedPulls, 1e-9);
            Assert.AreEqual(0.1, result.ChanceWithin(1), 1e-12);
            Assert.AreEqual(0.55, result.ChanceWithin(2), 1e-12);
            Assert.AreEqual(0.955, result.ChanceWithin(3), 1e-12);
            Assert.AreEqual(1.0, result.ChanceWithin(4), 1e-12);
            Assert.AreEqual(1.0, result.ChanceWithin(5), 1e-12);
        }

        [Test]
        public void Calculator_WithoutSoftPity_IsSlowerThanWithIt()
        {
            // Bez miękkiej gwarancji: 1 + 0,9 + 0,81 + 0,729 = 3,439.
            PullCalculation plain = PullCalculator.Calculate(ChainConfig(new GuaranteeRule(true, 4, Rarity.Rare)), new[] { 1 });
            PullCalculation soft = PullCalculator.Calculate(ChainConfig(new GuaranteeRule(true, 4, Rarity.Rare, 1, 4000)), new[] { 1 });

            Assert.AreEqual(3.439, plain.ExpectedPulls, 1e-9);
            Assert.Less(soft.ExpectedPulls, plain.ExpectedPulls);
        }

        [Test]
        public void Calculator_SoftPity_RespectsTheStartingCounter()
        {
            // Start od 2 nietrafień: pierwsza próba ma 90 %, a jeśli nie wyszła, następna jest już twarda.
            PullCalculation result = PullCalculator.Calculate(
                ChainConfig(new GuaranteeRule(true, 4, Rarity.Rare, 1, 4000)), new[] { 1 }, 2);

            Assert.AreEqual(0.9, result.ChanceWithin(1), 1e-12);
            Assert.AreEqual(1.0, result.ChanceWithin(2), 1e-12);
            Assert.AreEqual(1.1, result.ExpectedPulls, 1e-9);
        }

        [Test]
        public void Calculator_SoftPityOff_GivesTheSameAsBefore()
        {
            PullCalculation result = PullCalculator.Calculate(ChainConfig(new GuaranteeRule(true, 2, Rarity.Rare)), new[] { 1 });

            Assert.AreEqual(1.9, result.ExpectedPulls, 1e-9);
        }

        // ------------------------------------------------------------------ walidacja

        [Test]
        public void Validator_NoSoftSettings_NoSoftWarnings()
        {
            List<ValidationIssue> issues = PoolValidator.Validate(Config(new GuaranteeRule(true, 10, Rarity.Rare)));

            Assert.IsFalse(TestData.Has(issues, IssueCode.SoftPityNeedsGuarantee, IssueSeverity.Warning));
            Assert.IsFalse(TestData.Has(issues, IssueCode.InvalidSoftPity, IssueSeverity.Warning));
            Assert.IsFalse(TestData.Has(issues, IssueCode.SoftPityNeverStarts, IssueSeverity.Warning));
        }

        [Test]
        public void Validator_GoodSoftSettings_NoWarnings()
        {
            List<ValidationIssue> issues = PoolValidator.Validate(Config(SoftRule()));

            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void Validator_SoftStartAtTheLastUsefulMiss_IsFine()
        {
            // N = 10: twarda gwarancja po 9 nietrafieniach, więc ostatni sensowny start to 8.
            List<ValidationIssue> issues = PoolValidator.Validate(Config(new GuaranteeRule(true, 10, Rarity.Rare, 8, 500)));

            Assert.IsFalse(TestData.Has(issues, IssueCode.SoftPityNeverStarts, IssueSeverity.Warning));
        }

        [Test]
        public void Validator_SoftStartTooLate_WarnsButDoesNotBlock()
        {
            List<ValidationIssue> issues = PoolValidator.Validate(Config(new GuaranteeRule(true, 10, Rarity.Rare, 9, 500)));

            Assert.IsTrue(TestData.Has(issues, IssueCode.SoftPityNeverStarts, IssueSeverity.Warning));
            Assert.IsFalse(PoolValidator.HasErrors(issues));
        }

        [Test]
        public void Validator_SoftSettingsWithoutGuarantee_Warns()
        {
            List<ValidationIssue> issues = PoolValidator.Validate(Config(new GuaranteeRule(false, 10, Rarity.Rare, 3, 1000)));

            Assert.IsTrue(TestData.Has(issues, IssueCode.SoftPityNeedsGuarantee, IssueSeverity.Warning));
            Assert.IsFalse(PoolValidator.HasErrors(issues));
        }

        [TestCase(3, 0)]
        [TestCase(0, 500)]
        [TestCase(-2, 500)]
        public void Validator_BrokenSoftSettings_Warn(int start, int stepBasisPoints)
        {
            List<ValidationIssue> issues = PoolValidator.Validate(
                Config(new GuaranteeRule(true, 10, Rarity.Rare, start, stepBasisPoints)));

            Assert.IsTrue(TestData.Has(issues, IssueCode.InvalidSoftPity, IssueSeverity.Warning));
            Assert.IsFalse(PoolValidator.HasErrors(issues));
        }

        [Test]
        public void Validator_NewCodes_AreAppendedAtTheEnd()
        {
            Assert.Less((int)IssueCode.UnknownSeasonId, (int)IssueCode.SoftPityNeedsGuarantee);
            Assert.Less((int)IssueCode.SoftPityNeedsGuarantee, (int)IssueCode.InvalidSoftPity);
            Assert.Less((int)IssueCode.InvalidSoftPity, (int)IssueCode.SoftPityNeverStarts);
        }

        // ------------------------------------------------------------------ widok gracza

        [Test]
        public void View_BeforeTheStart_ExplainsWhenTheChanceStartsToGrow()
        {
            StatueView view = StatueView.Create(StateWithMisses(1), Config(SoftRule()));

            Assert.IsTrue(view.SoftPityEnabled);
            Assert.IsFalse(view.SoftPityActive);
            Assert.AreEqual(3, view.SoftPityStart);
            StringAssert.Contains("zaczyna rosnąć po 3 nietrafieniach", view.GuaranteeText);
            Assert.AreEqual(10.0, view.Rows[1].CurrentPercent, 1e-9);
        }

        [Test]
        public void View_WhenBoosted_ShowsTheRaisedChanceInTextAndRows()
        {
            StatueView view = StatueView.Create(StateWithMisses(4), Config(SoftRule()));

            Assert.IsTrue(view.SoftPityActive);
            Assert.AreEqual(10.0, view.RareChanceBasePercent, 1e-9);
            Assert.AreEqual(30.0, view.RareChanceNowPercent, 1e-9);
            StringAssert.Contains("30,00 %", view.GuaranteeText);
            StringAssert.Contains("zwykle 10,00 %", view.GuaranteeText);

            // Wiersz „Szansa teraz” pokazuje szansę podbitą, a „zwykła” zostaje taka jak w puli.
            Assert.AreEqual(30.0, view.Rows[1].CurrentPercent, 1e-9);
            Assert.AreEqual(70.0, view.Rows[0].CurrentPercent, 1e-9);
            Assert.AreEqual(10.0, view.Rows[1].NormalPercent, 1e-9);
        }

        [Test]
        public void View_HardGuaranteePull_IsNotSoftBoosted()
        {
            StatueView view = StatueView.Create(StateWithMisses(9), Config(SoftRule()));

            Assert.IsTrue(view.NextPullGuaranteed);
            Assert.IsFalse(view.SoftPityActive);
            StringAssert.Contains("Gwarancja aktywna", view.GuaranteeText);
        }

        [Test]
        public void View_WithoutSoftPity_HasNoSoftText()
        {
            StatueView view = StatueView.Create(StateWithMisses(5), Config(new GuaranteeRule(true, 10, Rarity.Rare)));

            Assert.IsFalse(view.SoftPityEnabled);
            Assert.IsFalse(view.SoftPityActive);
            StringAssert.DoesNotContain("rosnąć", view.GuaranteeText);
            StringAssert.DoesNotContain("rośnie", view.GuaranteeText);
        }

        // ------------------------------------------------------------------ symulator

        [Test]
        public void Simulator_CountsBoostedPulls_AndSeesMoreRareHitsThanThePlainPool()
        {
            SimulationResult result = SimulationRunner.Run(Config(SoftRule()), 20000, 99);

            Assert.IsTrue(result.Success, result.ErrorMessage);
            SimulationReport report = result.Report;
            Assert.IsTrue(report.SoftPityEnabled);
            Assert.AreEqual(3, report.SoftPityStart);
            Assert.AreEqual(10.0, report.SoftPityStepPercent, 1e-9);
            Assert.Greater(report.SoftBoostedPulls, 0L);
            // Czysta pula daje 10 %, a z miękką i twardą gwarancją średnio wyraźnie więcej.
            Assert.Greater(report.RareOrBetterPercent, report.NormalRareOrBetterPercent + 3.0);
            StringAssert.Contains("Miękka gwarancja: włączona", report.ToText());
        }

        [Test]
        public void Simulator_WithoutSoftPity_ReportsNoBoostedPulls()
        {
            SimulationResult result = SimulationRunner.Run(Config(new GuaranteeRule(true, 10, Rarity.Rare)), 2000, 5);

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.IsFalse(result.Report.SoftPityEnabled);
            Assert.AreEqual(0L, result.Report.SoftBoostedPulls);
            StringAssert.DoesNotContain("Miękka gwarancja", result.Report.ToText());
        }

        // ------------------------------------------------------------------ dane (ScriptableObject → PullConfig)

        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private PullConfig FactoryConfig(bool guarantee, bool soft, int start, float stepPercent)
        {
            RewardDefinition reward = assets.Reward("reward_rare", Rarity.Rare, "Rzadka");
            RewardPool pool = assets.Pool("Pula", assets.Entry(reward, 1, 10));
            StatueDefinition statue = assets.Statue("statue_f", "Statua F", pool);

            var so = new SerializedObject(statue);
            SerializedProperty settings = so.FindProperty("guarantee");
            settings.FindPropertyRelative("enabled").boolValue = guarantee;
            settings.FindPropertyRelative("threshold").intValue = 12;
            settings.FindPropertyRelative("softEnabled").boolValue = soft;
            settings.FindPropertyRelative("softStart").intValue = start;
            settings.FindPropertyRelative("softStepPercent").floatValue = stepPercent;
            so.ApplyModifiedPropertiesWithoutUndo();

            return PullConfigFactory.FromStatue(statue, "A");
        }

        [Test]
        public void Factory_CopiesSoftSettings_WhenEnabled()
        {
            GuaranteeRule rule = FactoryConfig(true, true, 5, 2.5f).Guarantee;

            Assert.IsTrue(rule.SoftEnabled);
            Assert.AreEqual(5, rule.SoftStart);
            Assert.AreEqual(250, rule.SoftStepBasisPoints);
        }

        [Test]
        public void Factory_LeavesSoftSettingsEmpty_WhenSwitchedOff()
        {
            GuaranteeRule rule = FactoryConfig(true, false, 5, 2.5f).Guarantee;

            Assert.IsFalse(rule.SoftEnabled);
            Assert.IsFalse(rule.HasSoftSettings);
        }

        [Test]
        public void Factory_SoftSwitchedOnWithoutGuarantee_IsNotActive_ButIsRemembered()
        {
            GuaranteeRule rule = FactoryConfig(false, true, 5, 2.5f).Guarantee;

            Assert.IsFalse(rule.SoftEnabled);
            Assert.IsTrue(rule.HasSoftSettings);
        }

        [Test]
        public void Data_DefaultsKeepSoftPityOff()
        {
            var settings = new GuaranteeSettings();

            Assert.IsFalse(settings.softEnabled);
        }
    }
}
