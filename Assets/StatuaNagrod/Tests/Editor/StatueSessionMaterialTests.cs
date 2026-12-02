using System;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Użycie materiałów w sesji statuy: ochrona przed podwójnym kliknięciem, zapis i przywracanie stanu.
    public class StatueSessionMaterialTests
    {
        private static StatueSession NewSession(PlayerState state, IRandomSource rng, IStateSaver saver = null,
            MaterialConfig materialConfig = null, double cooldown = 0.5)
        {
            return new StatueSession(state, TestData.Standard(), rng, saver, new PullGate(cooldown),
                materialConfig ?? MaterialTestData.Standard());
        }

        private static PlayerState StockedWithTokens(int tokens = 100)
        {
            PlayerState state = MaterialTestData.Stocked();
            state.tokens = tokens;
            return state;
        }

        [Test]
        public void UseMaterials_Success_SavesOnceAndSpendsNoTokens()
        {
            PlayerState state = StockedWithTokens(100);
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, new ScriptedRandom(), saver);

            SessionPullResult result = session.UseMaterials(
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId), 0.0);

            Assert.AreEqual(PullStatus.Ok, result.Status, result.Message);
            Assert.AreEqual(1, saver.Calls);
            Assert.AreEqual(0, result.TokensSpent);
            Assert.AreEqual(0, result.GuaranteesTriggered);
            Assert.AreEqual(2, result.Outcomes.Count);
            Assert.AreEqual(100, state.tokens);
            Assert.AreEqual(100, saver.TokensSeenAtLastSave);
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.KielId));
            Assert.AreSame(result, session.LastResult);
        }

        [Test]
        public void UseMaterials_SaveFails_RestoresMaterialsRewardsAndHistory()
        {
            PlayerState state = StockedWithTokens(100);
            PlayerState before = state.Clone();
            var saver = new FakeSaver { Succeed = false };
            StatueSession session = NewSession(state, new ScriptedRandom(), saver);

            SessionPullResult result = session.UseMaterials(
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId), 0.0);

            Assert.AreEqual(PullStatus.SaveFailed, result.Status);
            Assert.AreEqual(0, result.Outcomes.Count);
            Assert.AreEqual(1, saver.Calls);
            StringAssert.Contains("materiały", result.Message);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(5, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(5, state.GetMaterialAmount(MaterialTestData.KielId));
            Assert.AreEqual(0, state.history.Count);
        }

        [Test]
        public void UseMaterials_SaverThrows_Restores()
        {
            PlayerState state = StockedWithTokens(100);
            PlayerState before = state.Clone();
            var saver = new FakeSaver { Throw = true };
            StatueSession session = NewSession(state, new ScriptedRandom(), saver);

            SessionPullResult result = session.UseMaterials(MaterialTestData.Ids(MaterialTestData.LuskaId), 0.0);

            Assert.AreEqual(PullStatus.SaveFailed, result.Status);
            StringAssert.Contains("dysk jest pełny", result.Message);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void UseMaterials_DoubleClick_SecondIsBusy()
        {
            PlayerState state = StockedWithTokens(100);
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, new ScriptedRandom(), saver);
            string[] ids = MaterialTestData.Ids(MaterialTestData.LuskaId);

            SessionPullResult first = session.UseMaterials(ids, 0.0);
            SessionPullResult second = session.UseMaterials(ids, 0.1);

            Assert.AreEqual(PullStatus.Ok, first.Status);
            Assert.AreEqual(PullStatus.Busy, second.Status);
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(1, saver.Calls);
            Assert.AreSame(first, session.LastResult);
        }

        [Test]
        public void UseMaterials_SharesGateWithPull()
        {
            PlayerState state = StockedWithTokens(100);
            StatueSession session = NewSession(state, new ScriptedRandom());

            SessionPullResult pull = session.PullSingle(0.0);
            SessionPullResult materials = session.UseMaterials(MaterialTestData.Ids(MaterialTestData.LuskaId), 0.1);

            Assert.AreEqual(PullStatus.Ok, pull.Status);
            Assert.AreEqual(PullStatus.Busy, materials.Status);
            Assert.AreEqual(5, state.GetMaterialAmount(MaterialTestData.LuskaId));
        }

        [Test]
        public void UseMaterials_NotEnough_ReportsStatus()
        {
            PlayerState state = MaterialTestData.Stocked(5, 0);
            state.tokens = 100;
            PlayerState before = state.Clone();
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, new ScriptedRandom(), saver);

            SessionPullResult result = session.UseMaterials(
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId), 0.0);

            Assert.AreEqual(PullStatus.NotEnoughMaterials, result.Status);
            StringAssert.Contains("Kieł Wilka", result.Message);
            Assert.AreEqual(0, saver.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void UseMaterials_DropWithoutReward_ReportsInvalidPool()
        {
            PlayerState state = StockedWithTokens(100);
            PlayerState before = state.Clone();
            var saver = new FakeSaver();
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat(MaterialTestData.LuskaId, "Łuska Smoka",
                    MaterialTestData.Drop(string.Empty, Rarity.Common, 1, 5000))
            });
            StatueSession session = NewSession(state, new ScriptedRandom(), saver, config);

            SessionPullResult result = session.UseMaterials(MaterialTestData.Ids(MaterialTestData.LuskaId), 0.0);

            Assert.AreEqual(PullStatus.InvalidPool, result.Status);
            StringAssert.Contains("Łuska Smoka", result.Message);
            Assert.AreEqual(0, saver.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void UseMaterials_NoMaterialConfig_InvalidRequest()
        {
            PlayerState state = StockedWithTokens(100);
            var saver = new FakeSaver();
            var session = new StatueSession(state, TestData.Standard(), new ScriptedRandom(), saver, new PullGate(0.5));

            SessionPullResult result = session.UseMaterials(MaterialTestData.Ids(MaterialTestData.LuskaId), 0.0);

            Assert.IsFalse(session.HasMaterials);
            Assert.IsNull(session.MaterialConfig);
            Assert.AreEqual(PullStatus.InvalidRequest, result.Status);
            Assert.AreEqual("Ta statua nie przyjmuje materiałów.", result.Message);
            Assert.AreEqual(0, saver.Calls);
            Assert.AreEqual(5, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.Throws<InvalidOperationException>(() => session.BuildMaterialView(MaterialTestData.Ids()));
        }

        [Test]
        public void BuildMaterialView_DelegatesToConfig()
        {
            PlayerState state = StockedWithTokens(100);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, rng, saver);

            MaterialView view = session.BuildMaterialView(MaterialTestData.Ids(MaterialTestData.LuskaId));

            Assert.IsTrue(session.HasMaterials);
            Assert.AreEqual(2, view.Slots.Count);
            Assert.AreEqual("Łuska Smoka", view.Slots[0].Name);
            Assert.AreEqual(5, view.Slots[0].Owned);
            Assert.IsTrue(view.Slots[0].Selected);
            Assert.AreEqual(1, view.Draws);
            Assert.IsTrue(view.CanUse);
            Assert.AreEqual(0, rng.Calls);
            Assert.AreEqual(0, saver.Calls);
            TestData.AssertSameState(before, state);
        }

        // ---------------------------------------------------------------- ilości i „Powtórz z tymi samymi”

        private static MaterialStack[] Stack(int luska, int kiel)
        {
            return new[]
            {
                new MaterialStack(MaterialTestData.LuskaId, luska),
                new MaterialStack(MaterialTestData.KielId, kiel)
            };
        }

        [Test]
        public void RepeatMaterials_NothingUsedYet_FailsWithoutTouchingState()
        {
            PlayerState state = StockedWithTokens(100);
            PlayerState before = state.Clone();
            StatueSession session = NewSession(state, new ScriptedRandom());

            SessionPullResult result = session.RepeatMaterials(0.0);

            Assert.AreEqual(PullStatus.InvalidRequest, result.Status);
            Assert.AreEqual(0, session.LastMaterials.Count);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void RepeatMaterials_AfterUse_UsesSameMaterialsAndAmountsAgain()
        {
            PlayerState state = StockedWithTokens(100);
            var saver = new FakeSaver();
            StatueSession session = NewSession(state, new ScriptedRandom(), saver);

            SessionPullResult first = session.UseMaterials(Stack(2, 1), 0.0);
            SessionPullResult again = session.RepeatMaterials(1.0);

            Assert.AreEqual(PullStatus.Ok, first.Status, first.Message);
            Assert.AreEqual(PullStatus.Ok, again.Status, again.Message);
            Assert.AreEqual(3, again.Outcomes.Count);
            Assert.AreEqual(1, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(3, state.GetMaterialAmount(MaterialTestData.KielId));
            Assert.AreEqual(2, saver.Calls);
            Assert.AreEqual(100, state.tokens);
            Assert.AreEqual(2, session.LastMaterials.Count);
        }

        [Test]
        public void RepeatMaterials_NotEnoughLeft_ReportsStatusAndChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked(3, 5);
            StatueSession session = NewSession(state, new ScriptedRandom());
            session.UseMaterials(new[] { new MaterialStack(MaterialTestData.LuskaId, 2) }, 0.0);
            PlayerState before = state.Clone();

            SessionPullResult result = session.RepeatMaterials(1.0);

            Assert.AreEqual(PullStatus.NotEnoughMaterials, result.Status);
            Assert.AreEqual(1, state.GetMaterialAmount(MaterialTestData.LuskaId));
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void UseMaterials_Failure_DoesNotOverwriteLastMaterials()
        {
            PlayerState state = MaterialTestData.Stocked(5, 5);
            StatueSession session = NewSession(state, new ScriptedRandom());
            session.UseMaterials(new[] { new MaterialStack(MaterialTestData.LuskaId, 1) }, 0.0);

            SessionPullResult failed = session.UseMaterials(new[] { new MaterialStack(MaterialTestData.KielId, 6) }, 1.0);

            Assert.AreEqual(PullStatus.NotEnoughMaterials, failed.Status);
            Assert.AreEqual(1, session.LastMaterials.Count);
            Assert.AreEqual(MaterialTestData.LuskaId, session.LastMaterials[0].MaterialId);
        }

        [Test]
        public void SetLastMaterials_RestoresRepeatAfterNewSession()
        {
            PlayerState state = MaterialTestData.Stocked(5, 5);
            StatueSession session = NewSession(state, new ScriptedRandom());
            session.SetLastMaterials(new[] { new MaterialStack(MaterialTestData.KielId, 2) });

            SessionPullResult result = session.RepeatMaterials(0.0);

            Assert.AreEqual(PullStatus.Ok, result.Status, result.Message);
            Assert.AreEqual(3, state.GetMaterialAmount(MaterialTestData.KielId));
            Assert.AreEqual(2, result.Outcomes.Count);
        }
    }
}
