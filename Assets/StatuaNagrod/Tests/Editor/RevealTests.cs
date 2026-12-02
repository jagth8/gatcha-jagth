using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Plan odsłaniania nagród po losowaniu: czasy, wyróżnienia i skracanie długich serii.
    // Ustawienia domyślne: 0,2 s do pierwszej nagrody, 0,12 s odstępu, 0,35 s dodatkowej przerwy po rzadkiej, całość do 2,5 s.
    public class RevealPlannerTests
    {
        private static PullOutcome Out(int index, Rarity rarity, bool guaranteed = false)
        {
            return new PullOutcome(index + 1, "reward_" + index, "Nazwa " + index, rarity, 1, guaranteed);
        }

        private static List<PullOutcome> Many(int count, Rarity rarity)
        {
            var list = new List<PullOutcome>();
            for (int i = 0; i < count; i++)
                list.Add(Out(i, rarity));
            return list;
        }

        [Test]
        public void Plan_NullOrEmpty_GivesNoSteps()
        {
            Assert.AreEqual(0, RevealPlanner.Plan(null, RevealTimings.Default).Count);
            Assert.AreEqual(0, RevealPlanner.Plan(new List<PullOutcome>(), RevealTimings.Default).Count);
        }

        [Test]
        public void Plan_SingleReward_ArrivesAfterTheFirstDelay()
        {
            List<RevealStep> steps = RevealPlanner.Plan(Many(1, Rarity.Common), RevealTimings.Default);

            Assert.AreEqual(1, steps.Count);
            Assert.AreEqual(0.2, steps[0].TimeSeconds, 1e-9);
            Assert.AreEqual(0, steps[0].Index);
            Assert.AreEqual(1, steps[0].Total);
            Assert.IsTrue(steps[0].IsLast);
        }

        [Test]
        public void Plan_TenCommons_AreSpacedEvenly()
        {
            List<RevealStep> steps = RevealPlanner.Plan(Many(10, Rarity.Common), RevealTimings.Default);

            Assert.AreEqual(10, steps.Count);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(0.2 + 0.12 * i, steps[i].TimeSeconds, 1e-9);
                Assert.AreEqual(i, steps[i].Index);
                Assert.AreEqual(10, steps[i].Total);
                Assert.AreEqual(i == 9, steps[i].IsLast);
            }
        }

        [Test]
        public void Plan_RareReward_AddsAPauseBeforeTheNextOne()
        {
            var outcomes = new List<PullOutcome> { Out(0, Rarity.Common), Out(1, Rarity.Rare), Out(2, Rarity.Common) };

            List<RevealStep> steps = RevealPlanner.Plan(outcomes, RevealTimings.Default);

            Assert.AreEqual(0.2, steps[0].TimeSeconds, 1e-9);
            Assert.AreEqual(0.32, steps[1].TimeSeconds, 1e-9);
            Assert.AreEqual(0.79, steps[2].TimeSeconds, 1e-9);
            Assert.IsFalse(steps[0].IsHighlight);
            Assert.IsTrue(steps[1].IsHighlight);
            Assert.IsFalse(steps[2].IsHighlight);
        }

        [Test]
        public void Plan_GuaranteedReward_IsAHighlightEvenWhenCommon()
        {
            List<RevealStep> steps = RevealPlanner.Plan(new List<PullOutcome> { Out(0, Rarity.Common, true) }, RevealTimings.Default);

            Assert.IsTrue(steps[0].IsHighlight);
        }

        [Test]
        public void Plan_HighlightFromLegendary_DoesNotHighlightRare()
        {
            var timings = new RevealTimings(0.2, 0.12, 0.35, 2.5, Rarity.Legendary);
            var outcomes = new List<PullOutcome> { Out(0, Rarity.Rare), Out(1, Rarity.Legendary) };

            List<RevealStep> steps = RevealPlanner.Plan(outcomes, timings);

            Assert.IsFalse(steps[0].IsHighlight);
            Assert.IsTrue(steps[1].IsHighlight);
        }

        [Test]
        public void Plan_TooLong_IsScaledDownToTheLimit()
        {
            // Dziesięć rzadkich: surowo ostatnia nagroda wypadałaby po 0,2 + 9 * 0,47 = 4,43 s, a limit to 2,5 s.
            List<RevealStep> steps = RevealPlanner.Plan(Many(10, Rarity.Rare), RevealTimings.Default);

            Assert.AreEqual(2.5, steps[9].TimeSeconds, 1e-9);
            Assert.AreEqual(0.2 * 2.5 / 4.43, steps[0].TimeSeconds, 1e-9);
            for (int i = 1; i < steps.Count; i++)
                Assert.Greater(steps[i].TimeSeconds, steps[i - 1].TimeSeconds);
        }

        [Test]
        public void Plan_MaxTotalZero_MeansNoLimit()
        {
            var timings = new RevealTimings(0.2, 0.12, 0.35, 0, Rarity.Rare);

            List<RevealStep> steps = RevealPlanner.Plan(Many(10, Rarity.Rare), timings);

            Assert.AreEqual(4.43, steps[9].TimeSeconds, 1e-9);
        }

        [Test]
        public void Plan_ShortSeries_IsNotStretchedToTheLimit()
        {
            List<RevealStep> steps = RevealPlanner.Plan(Many(3, Rarity.Common), RevealTimings.Default);

            Assert.AreEqual(0.44, steps[2].TimeSeconds, 1e-9);
        }

        [Test]
        public void Plan_Instant_PutsEverythingAtTimeZero()
        {
            List<RevealStep> steps = RevealPlanner.Plan(Many(10, Rarity.Rare), RevealTimings.Instant);

            Assert.AreEqual(10, steps.Count);
            foreach (RevealStep step in steps)
                Assert.AreEqual(0.0, step.TimeSeconds, 1e-12);
        }

        [Test]
        public void Plan_NullTimings_UseTheDefaults()
        {
            List<RevealStep> steps = RevealPlanner.Plan(Many(1, Rarity.Common), null);

            Assert.AreEqual(0.2, steps[0].TimeSeconds, 1e-9);
        }

        [Test]
        public void Plan_SkipsNullOutcomes_AndRenumbers()
        {
            var outcomes = new List<PullOutcome> { null, Out(0, Rarity.Common), null, Out(1, Rarity.Common) };

            List<RevealStep> steps = RevealPlanner.Plan(outcomes, RevealTimings.Default);

            Assert.AreEqual(2, steps.Count);
            Assert.AreEqual(0, steps[0].Index);
            Assert.AreEqual(1, steps[1].Index);
            Assert.AreEqual(2, steps[0].Total);
            Assert.IsTrue(steps[1].IsLast);
        }

        [Test]
        public void Plan_KeepsTheOrderOfTheAttempts()
        {
            var outcomes = new List<PullOutcome> { Out(0, Rarity.Rare), Out(1, Rarity.Common), Out(2, Rarity.Uncommon) };

            List<RevealStep> steps = RevealPlanner.Plan(outcomes, RevealTimings.Default);

            Assert.AreEqual("reward_0", steps[0].Outcome.RewardId);
            Assert.AreEqual("reward_1", steps[1].Outcome.RewardId);
            Assert.AreEqual("reward_2", steps[2].Outcome.RewardId);
        }

        [Test]
        public void Timings_BadValues_BecomeZero()
        {
            var timings = new RevealTimings(-1, double.NaN, double.PositiveInfinity, -5, Rarity.Rare);

            Assert.AreEqual(0.0, timings.FirstDelaySeconds);
            Assert.AreEqual(0.0, timings.IntervalSeconds);
            Assert.AreEqual(0.0, timings.HighlightPauseSeconds);
            Assert.AreEqual(0.0, timings.MaxTotalSeconds);
            Assert.IsTrue(timings.IsInstant);
        }

        [Test]
        public void Timings_Defaults_HaveTheDocumentedValues()
        {
            RevealTimings timings = RevealTimings.Default;

            Assert.AreEqual(0.2, timings.FirstDelaySeconds);
            Assert.AreEqual(0.12, timings.IntervalSeconds);
            Assert.AreEqual(0.35, timings.HighlightPauseSeconds);
            Assert.AreEqual(2.5, timings.MaxTotalSeconds);
            Assert.AreEqual(Rarity.Rare, timings.HighlightFromRarity);
            Assert.IsFalse(timings.IsInstant);
            Assert.IsTrue(RevealTimings.Instant.IsInstant);
        }

        [Test]
        public void Step_WithoutOutcome_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RevealStep(0, 1, null, 0, false));
        }
    }

    // Odliczanie czasu: każdy krok wychodzi dokładnie raz i we właściwej kolejności.
    public class RevealSequencerTests
    {
        private static RevealSequencer Sequencer(int count)
        {
            var outcomes = new List<PullOutcome>();
            for (int i = 0; i < count; i++)
                outcomes.Add(new PullOutcome(i + 1, "reward_" + i, "Nazwa " + i, Rarity.Common, 1, false));

            // Czasy: 0,2 / 0,32 / 0,44 / ...
            return new RevealSequencer(RevealPlanner.Plan(outcomes, RevealTimings.Default));
        }

        [Test]
        public void Advance_BeforeTheFirstStep_GivesNothing()
        {
            RevealSequencer sequencer = Sequencer(3);

            Assert.AreEqual(0, sequencer.Advance(0.19).Count);
            Assert.AreEqual(0, sequencer.Revealed);
            Assert.IsFalse(sequencer.IsFinished);
        }

        [Test]
        public void Advance_ReachingAStep_GivesIt()
        {
            RevealSequencer sequencer = Sequencer(3);

            List<RevealStep> due = sequencer.Advance(0.2);

            Assert.AreEqual(1, due.Count);
            Assert.AreEqual(0, due[0].Index);
            Assert.AreEqual(1, sequencer.Revealed);
        }

        [Test]
        public void Advance_AccumulatesAcrossCalls()
        {
            RevealSequencer sequencer = Sequencer(3);

            Assert.AreEqual(0, sequencer.Advance(0.1).Count);
            Assert.AreEqual(1, sequencer.Advance(0.1).Count);
            Assert.AreEqual(0.2, sequencer.ElapsedSeconds, 1e-9);
        }

        [Test]
        public void Advance_ABigStep_GivesAllDueStepsInOrder()
        {
            RevealSequencer sequencer = Sequencer(3);

            List<RevealStep> due = sequencer.Advance(10);

            Assert.AreEqual(3, due.Count);
            Assert.AreEqual(0, due[0].Index);
            Assert.AreEqual(1, due[1].Index);
            Assert.AreEqual(2, due[2].Index);
            Assert.IsTrue(sequencer.IsFinished);
        }

        [Test]
        public void Advance_AfterTheEnd_GivesNothing()
        {
            RevealSequencer sequencer = Sequencer(2);
            sequencer.Advance(10);

            Assert.AreEqual(0, sequencer.Advance(10).Count);
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        public void Advance_NegativeOrNaN_IsIgnored(double delta)
        {
            RevealSequencer sequencer = Sequencer(3);
            sequencer.Advance(0.1);

            sequencer.Advance(delta);

            Assert.AreEqual(0.1, sequencer.ElapsedSeconds, 1e-9);
        }

        [Test]
        public void Complete_GivesTheRemainingStepsOnce()
        {
            RevealSequencer sequencer = Sequencer(4);
            sequencer.Advance(0.2);

            List<RevealStep> rest = sequencer.Complete();

            Assert.AreEqual(3, rest.Count);
            Assert.AreEqual(1, rest[0].Index);
            Assert.IsTrue(sequencer.IsFinished);
            Assert.AreEqual(0, sequencer.Complete().Count);
            Assert.AreEqual(0, sequencer.Advance(10).Count);
        }

        [Test]
        public void EmptySequencer_IsFinishedAtOnce()
        {
            var sequencer = new RevealSequencer(null);

            Assert.IsTrue(sequencer.IsFinished);
            Assert.AreEqual(0, sequencer.Total);
            Assert.AreEqual(0, sequencer.Advance(1).Count);
            Assert.AreEqual(0, sequencer.Complete().Count);
        }

        [Test]
        public void EveryStepComesOutExactlyOnce_WhateverTheMixOfAdvanceAndComplete()
        {
            for (int stopAfter = 0; stopAfter < 40; stopAfter++)
            {
                RevealSequencer sequencer = Sequencer(10);
                var seen = new List<int>();

                for (int tick = 0; tick < stopAfter; tick++)
                {
                    foreach (RevealStep step in sequencer.Advance(0.05))
                        seen.Add(step.Index);
                }
                foreach (RevealStep step in sequencer.Complete())
                    seen.Add(step.Index);

                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, seen, "po " + stopAfter + " tikach");
            }
        }
    }

    // Dyrygent oprawy: zdarzenia w dobrej kolejności, nic nie ginie, błędy cudzego kodu nie psują losowania.
    public class RevealDirectorTests
    {
        // Wzorcowa pula (moneta / cukierek / rzadki barwnik): rzut 0 = moneta, 14 = cukierek, 19 = rzadki barwnik.
        private static SessionPullResult Pull(params long[] rolls)
        {
            var session = new StatueSession(TestData.Funded(1000), TestData.Standard(), new ScriptedRandom(rolls));
            return session.Pull(rolls.Length, 0);
        }

        private static RevealDirector Director(RevealTimings timings = null)
        {
            return new RevealDirector { Timings = timings ?? new RevealTimings(0.2, 0.1, 0.0, 0, Rarity.Rare) };
        }

        private sealed class Recorder
        {
            public readonly List<string> Log = new List<string>();
            public readonly List<PullStartedInfo> Started = new List<PullStartedInfo>();
            public readonly List<RewardRevealedInfo> Revealed = new List<RewardRevealedInfo>();
            public readonly List<PullFinishedInfo> Finished = new List<PullFinishedInfo>();

            public Recorder(RevealDirector director)
            {
                director.PullStarted += info => { Started.Add(info); Log.Add("start"); };
                director.RewardRevealed += info => { Revealed.Add(info); Log.Add("reveal" + info.Index); };
                director.PullFinished += info => { Finished.Add(info); Log.Add("finish"); };
            }
        }

        private static void Begin(RevealDirector director, SessionPullResult result, bool fromMaterials = false)
        {
            director.Begin("statue_test", "Statua statue_test", "A", fromMaterials, result);
        }

        // ------------------------------------------------------------------ start

        [Test]
        public void Begin_RaisesPullStarted_WithTheDetailsOfThePull()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 19, 14));

            Assert.AreEqual(1, recorder.Started.Count);
            PullStartedInfo info = recorder.Started[0];
            Assert.AreEqual("statue_test", info.StatueId);
            Assert.AreEqual("Statua statue_test", info.StatueName);
            Assert.AreEqual("A", info.SeasonId);
            Assert.IsFalse(info.FromMaterials);
            Assert.AreEqual(3, info.PullCount);
            Assert.AreEqual(3, info.Outcomes.Count);
            Assert.AreEqual(3, info.TokensSpent);
            Assert.AreEqual(Rarity.Rare, info.HighestRarity);
        }

        [Test]
        public void Begin_DoesNotRevealAnythingBeforeTheFirstDelay()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 19, 14));

            Assert.AreEqual(0, recorder.Revealed.Count);
            Assert.IsTrue(director.IsRunning);
            Assert.AreEqual(3, director.Total);
            Assert.AreEqual(0, director.Revealed);
        }

        [Test]
        public void Begin_FromMaterialsFlag_ReachesEveryEvent()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 14), true);

            Assert.IsTrue(recorder.Started[0].FromMaterials);
            foreach (RewardRevealedInfo info in recorder.Revealed)
                Assert.IsTrue(info.FromMaterials);
            Assert.IsTrue(recorder.Finished[0].FromMaterials);
        }

        [Test]
        public void Begin_FailedOrMissingResult_RaisesNothing()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            var broke = new StatueSession(TestData.Funded(0), TestData.Standard(), new ScriptedRandom(0));

            Begin(director, broke.Pull(1, 0));
            Begin(director, null);

            Assert.AreEqual(0, recorder.Log.Count);
            Assert.IsFalse(director.IsRunning);
        }

        [Test]
        public void Begin_BusyResult_RaisesNothing()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            var session = new StatueSession(TestData.Funded(100), TestData.Standard(), new ScriptedRandom(0, 0),
                null, new PullGate(0.5));
            session.Pull(1, 0);

            SessionPullResult busy = session.Pull(1, 0.1);
            Begin(director, busy);

            Assert.AreEqual(PullStatus.Busy, busy.Status);
            Assert.AreEqual(0, recorder.Log.Count);
        }

        // ------------------------------------------------------------------ odsłanianie w czasie

        [Test]
        public void Tick_RevealsRewardsOneByOneInOrder_ThenFinishes()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            Begin(director, Pull(0, 19, 14));

            director.Tick(0.2);
            CollectionAssert.AreEqual(new[] { "start", "reveal0" }, recorder.Log);
            director.Tick(0.1);
            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1" }, recorder.Log);
            director.Tick(0.1);

            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1", "reveal2", "finish" }, recorder.Log);
            Assert.IsFalse(director.IsRunning);
            foreach (RewardRevealedInfo info in recorder.Revealed)
                Assert.IsFalse(info.Skipped);
            Assert.IsFalse(recorder.Finished[0].Skipped);
        }

        [Test]
        public void Tick_ABigStep_RevealsEverythingInOneGo()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            Begin(director, Pull(0, 19, 14));

            director.Tick(100);

            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1", "reveal2", "finish" }, recorder.Log);
        }

        [Test]
        public void Tick_WhenNothingRuns_DoesNothing()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);

            director.Tick(5);

            Assert.AreEqual(0, recorder.Log.Count);
        }

        [Test]
        public void Revealed_CountsUpWhileRunning()
        {
            RevealDirector director = Director();
            Begin(director, Pull(0, 19, 14));

            director.Tick(0.2);
            Assert.AreEqual(1, director.Revealed);
            director.Tick(0.1);
            Assert.AreEqual(2, director.Revealed);
            Assert.AreEqual(3, director.Total);
        }

        [Test]
        public void Revealed_CarriesTheDataOfTheOutcome()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 19));

            RewardRevealedInfo coin = recorder.Revealed[0];
            Assert.AreEqual("reward_coin", coin.RewardId);
            Assert.AreEqual("Nazwa reward_coin", coin.RewardName);
            Assert.AreEqual(Rarity.Common, coin.Rarity);
            Assert.AreEqual(5, coin.Amount);
            Assert.IsFalse(coin.Guaranteed);
            Assert.IsFalse(coin.IsHighlight);
            Assert.IsFalse(coin.IsLast);
            Assert.AreEqual(0, coin.Index);
            Assert.AreEqual(2, coin.Total);
            Assert.AreEqual("statue_test", coin.StatueId);
            Assert.AreEqual("A", coin.SeasonId);

            RewardRevealedInfo dye = recorder.Revealed[1];
            Assert.AreEqual("reward_rare_dye", dye.RewardId);
            Assert.AreEqual(Rarity.Rare, dye.Rarity);
            Assert.IsTrue(dye.IsHighlight);
            Assert.IsTrue(dye.IsLast);
        }

        [Test]
        public void Finished_CarriesTheSummaryOfTheSeries()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 0, 19));

            PullFinishedInfo info = recorder.Finished[0];
            Assert.AreEqual(3, info.PullCount);
            Assert.AreEqual(2, info.Summary.Count);
            Assert.AreEqual("reward_rare_dye", info.Summary[0].RewardId);
            Assert.AreEqual(10L, info.Summary[1].TotalAmount);
        }

        [Test]
        public void Timings_Null_UseTheDefaults()
        {
            var director = new RevealDirector { Timings = null };
            var recorder = new Recorder(director);
            Begin(director, Pull(0));

            director.Tick(0.19);
            Assert.AreEqual(0, recorder.Revealed.Count);
            director.Tick(0.02);

            Assert.AreEqual(1, recorder.Revealed.Count);
        }

        // ------------------------------------------------------------------ bez czekania

        [Test]
        public void Instant_RevealsEverythingDuringBegin()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 19, 14));

            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1", "reveal2", "finish" }, recorder.Log);
            Assert.IsFalse(director.IsRunning);
            foreach (RewardRevealedInfo info in recorder.Revealed)
                Assert.IsFalse(info.Skipped);
        }

        // ------------------------------------------------------------------ pominięcie

        [Test]
        public void Flush_RevealsTheRestAsSkipped_AndFinishes()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            Begin(director, Pull(0, 19, 14));
            director.Tick(0.2);

            director.Flush();

            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1", "reveal2", "finish" }, recorder.Log);
            Assert.IsFalse(recorder.Revealed[0].Skipped);
            Assert.IsTrue(recorder.Revealed[1].Skipped);
            Assert.IsTrue(recorder.Revealed[2].Skipped);
            Assert.IsTrue(recorder.Finished[0].Skipped);
            Assert.IsFalse(director.IsRunning);
        }

        [Test]
        public void Flush_Twice_OrWhenIdle_DoesNothingMore()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);

            director.Flush();
            Begin(director, Pull(0, 14));
            director.Flush();
            int events = recorder.Log.Count;
            director.Flush();
            director.Tick(10);

            Assert.AreEqual(events, recorder.Log.Count);
        }

        [Test]
        public void Begin_WhileRunning_FinishesThePreviousSeriesFirst()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            Begin(director, Pull(0, 14));

            Begin(director, Pull(19));

            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1", "finish", "start" }, recorder.Log);
            Assert.IsTrue(director.IsRunning);
            Assert.AreEqual(1, director.Total);
            Assert.IsTrue(recorder.Revealed[0].Skipped);
        }

        [Test]
        public void EveryRewardIsRevealedExactlyOnce_WhateverTheMixOfTickAndFlush()
        {
            var rolls = new long[] { 0, 14, 19, 0, 0, 14, 19, 0, 14, 0 };
            for (int ticks = 0; ticks < 15; ticks++)
            {
                RevealDirector director = Director();
                var recorder = new Recorder(director);
                Begin(director, Pull(rolls));

                for (int i = 0; i < ticks; i++)
                    director.Tick(0.1);
                director.Flush();

                var indexes = new List<int>();
                foreach (RewardRevealedInfo info in recorder.Revealed)
                    indexes.Add(info.Index);
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, indexes, "po " + ticks + " tikach");
                Assert.AreEqual(1, recorder.Finished.Count);
            }
        }

        // ------------------------------------------------------------------ błędy cudzego kodu

        [Test]
        public void ThrowingHandler_DoesNotStopTheOthers_AndIsReported()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            var errors = new List<Exception>();
            director.ErrorHandler = errors.Add;
            director.PullStarted += info => { throw new InvalidOperationException("błąd w starcie"); };
            director.RewardRevealed += info => { throw new InvalidOperationException("błąd w nagrodzie"); };
            var recorder = new Recorder(director);

            Begin(director, Pull(0, 14));

            CollectionAssert.AreEqual(new[] { "start", "reveal0", "reveal1", "finish" }, recorder.Log);
            Assert.AreEqual(3, errors.Count);
            Assert.AreEqual("błąd w starcie", errors[0].Message);
        }

        [Test]
        public void ThrowingHandler_WithoutErrorHandler_IsSwallowed()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            director.PullStarted += info => { throw new InvalidOperationException(); };
            var recorder = new Recorder(director);

            Assert.DoesNotThrow(() => Begin(director, Pull(0)));
            Assert.AreEqual(3, recorder.Log.Count);
        }

        [Test]
        public void ThrowingErrorHandler_DoesNotBreakTheReveal()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            director.ErrorHandler = ex => { throw new InvalidOperationException("błąd w zgłaszaniu"); };
            director.RewardRevealed += info => { throw new InvalidOperationException(); };
            var recorder = new Recorder(director);

            Assert.DoesNotThrow(() => Begin(director, Pull(0, 14)));
            Assert.AreEqual(1, recorder.Finished.Count);
        }

        [Test]
        public void HandlerThatFlushesInsideAReveal_CausesNoDuplicates()
        {
            RevealDirector director = Director();
            var recorder = new Recorder(director);
            bool flushed = false;
            director.RewardRevealed += info =>
            {
                if (!flushed && !info.Skipped)
                {
                    flushed = true;
                    director.Flush();
                }
            };
            Begin(director, Pull(0, 14, 19));

            director.Tick(0.2);
            director.Tick(10);

            var indexes = new List<int>();
            foreach (RewardRevealedInfo info in recorder.Revealed)
                indexes.Add(info.Index);
            indexes.Sort();
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, indexes);
            Assert.AreEqual(1, recorder.Finished.Count);
        }

        [Test]
        public void UnsubscribedHandler_IsNotCalled()
        {
            RevealDirector director = Director(RevealTimings.Instant);
            int calls = 0;
            Action<PullStartedInfo> handler = info => calls++;
            director.PullStarted += handler;
            director.PullStarted -= handler;

            Begin(director, Pull(0));

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void NoSubscribers_IsFine()
        {
            RevealDirector director = Director(RevealTimings.Instant);

            Assert.DoesNotThrow(() => Begin(director, Pull(0, 14, 19)));
        }
    }
}
