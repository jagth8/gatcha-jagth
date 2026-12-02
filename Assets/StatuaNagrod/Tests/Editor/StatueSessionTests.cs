using System;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zapis do testów: zlicza wywołania i zapamiętuje, jaki stan dostał.
    internal sealed class FakeSaver : IStateSaver
    {
        public bool Succeed = true;
        public bool Throw;
        public string Error = "dysk jest pełny";
        public int Calls;
        public int TokensSeenAtLastSave = -1;

        public bool TrySave(PlayerState state, out string error)
        {
            Calls++;
            TokensSeenAtLastSave = state.tokens;
            if (Throw)
                throw new InvalidOperationException(Error);

            error = Succeed ? string.Empty : Error;
            return Succeed;
        }
    }

    // Sesja statuy: to, co dzieje się po kliknięciu w oknie gracza. Bez Unity, bez sceny.
    public class StatueSessionTests
    {
        private static StatueSession NewSession(PlayerState state, PullConfig config, IRandomSource rng,
            IStateSaver saver = null, double cooldown = 0.5)
        {
            return new StatueSession(state, config, rng, saver, new PullGate(cooldown));
        }

        // --- Tworzenie i otwieranie ---

        [Test]
        public void Constructor_RejectsMissingArguments()
        {
            PlayerState state = TestData.Funded(1);
            PullConfig config = TestData.Standard();
            var rng = new ScriptedRandom();

            Assert.Throws<ArgumentNullException>(() => new StatueSession(null, config, rng));
            Assert.Throws<ArgumentNullException>(() => new StatueSession(state, null, rng));
            Assert.Throws<ArgumentNullException>(() => new StatueSession(state, config, null));
        }

        [Test]
        public void BuildView_OpeningTheWindow_ConsumesNothing()
        {
            PlayerState state = TestData.Funded(100);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, TestData.Standard(), rng, saver);

            session.BuildView();
            session.BuildView();

            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls, "samo otwarcie okna nie losuje");
            Assert.AreEqual(0, saver.Calls, "samo otwarcie okna nie zapisuje");
            Assert.IsNull(session.LastResult);
        }

        // --- Zwykłe losowanie ---

        [Test]
        public void PullSingle_ChargesOneTokenAndGrantsTheReward()
        {
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom(0);   // rzut 0 = pierwszy wpis = 5 monet
            StatueSession session = NewSession(state, TestData.Standard(), rng);

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.Ok, result.Status);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, result.Outcomes.Count);
            Assert.AreEqual(1, result.TokensSpent);
            Assert.AreEqual(99, state.tokens);
            Assert.AreEqual(5, state.GetAmount("reward_coin"));
            Assert.AreSame(result, session.LastResult);
        }

        [Test]
        public void PullMulti_ChargesTenTokensAndMakesTenPulls()
        {
            PlayerState state = TestData.Funded(100);
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom());

            SessionPullResult result = session.PullMulti(10.0);

            Assert.AreEqual(PullStatus.Ok, result.Status);
            Assert.AreEqual(10, result.Outcomes.Count);
            Assert.AreEqual(10, result.TokensSpent);
            Assert.AreEqual(90, state.tokens);
            Assert.AreEqual(50, state.GetAmount("reward_coin"), "10 prób po 5 monet");
        }

        [Test]
        public void PullMulti_GivesTheSameStateAsTenSinglePulls_ForTheSameSeed()
        {
            PlayerState multiState = TestData.Funded(100);
            StatueSession multi = NewSession(multiState, TestData.Standard(), new SplitMix64Random(2024));
            multi.PullMulti(0.0);

            PlayerState singleState = TestData.Funded(100);
            StatueSession single = NewSession(singleState, TestData.Standard(), new SplitMix64Random(2024));
            for (int i = 0; i < 10; i++)
            {
                SessionPullResult result = single.PullSingle(i * 10.0);   // odstępy większe niż cooldown
                Assert.AreEqual(PullStatus.Ok, result.Status);
            }

            TestData.AssertSameState(singleState, multiState);
        }

        // --- Podwójne kliknięcie ---

        [Test]
        public void DoubleClick_SecondClickIsBusy_AndChargesNothing()
        {
            PlayerState state = TestData.Funded(100);
            var rng = new ScriptedRandom(0, 0);
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, TestData.Standard(), rng, saver);

            SessionPullResult first = session.PullSingle(10.0);
            SessionPullResult second = session.PullSingle(10.1);

            Assert.AreEqual(PullStatus.Ok, first.Status);
            Assert.AreEqual(PullStatus.Busy, second.Status);
            Assert.IsFalse(second.Success);
            Assert.AreEqual(99, state.tokens, "pobrano tylko jeden żeton");
            Assert.AreEqual(1, rng.Calls, "wylosowano tylko raz");
            Assert.AreEqual(1, saver.Calls, "zapisano tylko raz");
            Assert.AreEqual(1, state.history.Count);
        }

        [Test]
        public void DoubleClick_BusyAnswer_DoesNotReplaceTheLastResult()
        {
            StatueSession session = NewSession(TestData.Funded(100), TestData.Standard(), new ScriptedRandom());

            SessionPullResult first = session.PullSingle(10.0);
            session.PullSingle(10.1);

            Assert.AreSame(first, session.LastResult, "okno ma dalej pokazywać pierwszy, udany wynik");
        }

        [Test]
        public void DoubleClick_MultiThenSingle_InsideCooldown_ChargesOnlyTheFirst()
        {
            PlayerState state = TestData.Funded(100);
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom());

            session.PullMulti(10.0);
            SessionPullResult second = session.PullSingle(10.1);

            Assert.AreEqual(PullStatus.Busy, second.Status);
            Assert.AreEqual(90, state.tokens);
        }

        [Test]
        public void SecondClick_AfterCooldown_IsAccepted()
        {
            PlayerState state = TestData.Funded(100);
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom());

            session.PullSingle(10.0);
            SessionPullResult second = session.PullSingle(10.5);

            Assert.AreEqual(PullStatus.Ok, second.Status);
            Assert.AreEqual(98, state.tokens);
        }

        // --- Odrzucone próby ---

        [Test]
        public void NotEnoughTokens_ChangesNothing_AndDoesNotDraw()
        {
            PlayerState state = TestData.Funded(0);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, TestData.Standard(), rng, saver);

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.NotEnoughTokens, result.Status);
            Assert.That(result.Message, Does.Contain("Za mało żetonów"));
            Assert.AreEqual(0, result.Outcomes.Count);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
            Assert.AreEqual(0, saver.Calls);
            Assert.AreSame(result, session.LastResult);
        }

        [Test]
        public void NotEnoughTokensForMulti_ChargesNothingAndGrantsNothing()
        {
            PlayerState state = TestData.Funded(9);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();
            StatueSession session = NewSession(state, TestData.Standard(), rng);

            SessionPullResult result = session.PullMulti(10.0);

            Assert.AreEqual(PullStatus.NotEnoughTokens, result.Status);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void InvalidPool_IsRejectedBeforeCharging_AndNamesStatueAndPool()
        {
            PullConfig config = TestData.Make("statue_zepsuta", GuaranteeRule.Off, TestData.Coin(0), TestData.Candy(0));
            PlayerState state = TestData.Funded(100);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();
            StatueSession session = NewSession(state, config, rng);

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.InvalidPool, result.Status);
            Assert.That(result.Message, Does.Contain("statue_zepsuta"));
            Assert.That(result.Message, Does.Contain("Pula statue_zepsuta"));
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void InvalidRequest_ZeroPulls_IsRejected()
        {
            PlayerState state = TestData.Funded(100);
            PlayerState before = state.Clone();
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom());

            SessionPullResult result = session.Pull(0, 10.0);

            Assert.AreEqual(PullStatus.InvalidRequest, result.Status);
            TestData.AssertSameState(before, state);
        }

        // --- Zapis ---

        [Test]
        public void Save_IsCalledOnceAfterASuccessfulPull_WithTheFinalState()
        {
            PlayerState state = TestData.Funded(100);
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom(), saver);

            session.PullMulti(10.0);

            Assert.AreEqual(1, saver.Calls, "cała seria ×10 to jeden zapis");
            Assert.AreEqual(90, saver.TokensSeenAtLastSave, "zapis dostaje stan po zakończeniu operacji");
        }

        [Test]
        public void SaveFailure_RestoresThePreviousState_AndShowsAMessage()
        {
            PlayerState state = TestData.Funded(100);
            state.AddReward("reward_candy", 2);
            state.SetMisses("statue_test", 4);
            PlayerState before = state.Clone();
            var saver = new FakeSaver { Succeed = false, Error = "dysk jest pełny" };
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom(), saver);

            SessionPullResult result = session.PullMulti(10.0);

            Assert.AreEqual(PullStatus.SaveFailed, result.Status);
            Assert.IsFalse(result.Success);
            Assert.That(result.Message, Does.Contain("dysk jest pełny"));
            Assert.That(result.Message, Does.Contain("poprzedni stan"));
            Assert.AreEqual(0, result.Outcomes.Count, "nie pokazujemy nagród, których nie zapisano");
            Assert.AreEqual(0, result.TokensSpent);
            TestData.AssertSameState(before, state);
            Assert.AreSame(result, session.LastResult);
        }

        [Test]
        public void SaveFailure_WithEmptyError_StillGivesAReadableMessage()
        {
            var saver = new FakeSaver { Succeed = false, Error = string.Empty };
            StatueSession session = NewSession(TestData.Funded(100), TestData.Standard(), new ScriptedRandom(), saver);

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.SaveFailed, result.Status);
            Assert.That(result.Message, Does.Contain("nieznany błąd"));
        }

        [Test]
        public void SaverThrowing_IsTreatedLikeASaveFailure()
        {
            PlayerState state = TestData.Funded(100);
            PlayerState before = state.Clone();
            var saver = new FakeSaver { Throw = true, Error = "brak uprawnień" };
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom(), saver);

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.SaveFailed, result.Status);
            Assert.That(result.Message, Does.Contain("brak uprawnień"));
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void AfterSaveFailure_ThePlayerCanTryAgain_WhenSavingWorks()
        {
            PlayerState state = TestData.Funded(100);
            var saver = new FakeSaver { Succeed = false };
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom(), saver);

            SessionPullResult failed = session.PullSingle(10.0);
            saver.Succeed = true;
            SessionPullResult retried = session.PullSingle(11.0);

            Assert.AreEqual(PullStatus.SaveFailed, failed.Status);
            Assert.AreEqual(PullStatus.Ok, retried.Status);
            Assert.AreEqual(99, state.tokens, "po nieudanym zapisie pobrano żeton tylko raz");
            Assert.AreEqual(1, state.history.Count);
        }

        [Test]
        public void WithoutASaver_PullingStillWorks()
        {
            PlayerState state = TestData.Funded(100);
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom(), null);

            Assert.AreEqual(PullStatus.Ok, session.PullSingle(10.0).Status);
            Assert.AreEqual(99, state.tokens);
        }

        // --- Gwarancja w widoku i w losowaniu ---

        [Test]
        public void Guarantee_ViewTurnsActive_AndTheGuaranteedPullGivesTheRareReward()
        {
            PullConfig config = TestData.Guarded("statue_g", 3);
            PlayerState state = TestData.Funded(100);
            StatueSession session = NewSession(state, config, new ScriptedRandom(), null, 0);

            session.PullSingle(1.0);
            session.PullSingle(2.0);

            StatueView armed = session.BuildView();
            Assert.IsTrue(armed.NextPullGuaranteed, "po 2 nietrafieniach przy N = 3 następna próba jest gwarantowana");
            Assert.That(armed.GuaranteeText, Does.Contain("aktywna"));

            SessionPullResult third = session.PullSingle(3.0);

            Assert.AreEqual(PullStatus.Ok, third.Status);
            Assert.IsTrue(third.Outcomes[0].Guaranteed);
            Assert.AreEqual("reward_rare", third.Outcomes[0].RewardId);
            Assert.AreEqual(1, third.GuaranteesTriggered);

            StatueView reset = session.BuildView();
            Assert.IsFalse(reset.NextPullGuaranteed, "po rzadkiej nagrodzie licznik jest wyzerowany");
            Assert.AreEqual(0, reset.Misses);
        }

        [Test]
        public void Guarantee_RejectedPull_DoesNotMoveTheCounter()
        {
            PullConfig config = TestData.Guarded("statue_g", 3);
            PlayerState state = TestData.Funded(0);
            state.SetMisses("statue_g", 2);
            PlayerState before = state.Clone();
            StatueSession session = NewSession(state, config, new ScriptedRandom());

            session.PullSingle(1.0);

            TestData.AssertSameState(before, state);
            Assert.AreEqual(2, state.GetMisses("statue_g"));
        }

        [Test]
        public void ViewAfterPull_ShowsTheNewBalance()
        {
            PlayerState state = TestData.Funded(100);
            StatueSession session = NewSession(state, TestData.Standard(), new ScriptedRandom());

            session.PullMulti(1.0);

            Assert.AreEqual(90, session.BuildView().Tokens);
        }
    }
}
