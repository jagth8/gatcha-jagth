using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Punkty banera i wymiana: punkty rosną z każdą próbą za żetony, a wymiana zamienia je na nagrodę z oferty.
    public class ExchangeTests
    {
        private const string StatueId = "statue_x";

        private static BannerRule Banner(int pointsPerPull = 2, int cost = 10, int amount = 1)
        {
            var offers = new[] { new ExchangeOffer("reward_featured", "Wyróżniona", Rarity.Legendary, amount, cost) };
            return new BannerRule("banner_a", "Baner A", new[] { "reward_featured" }, 0, Rarity.Rare, false, pointsPerPull, offers);
        }

        private static PullConfig Config(BannerRule banner)
        {
            return new PullConfig(StatueId, "Statua x", "Pula x", "A", 1, 10, GuaranteeRule.Off,
                new[] { TestData.Coin(), TestData.Candy() }, null, null, null, banner);
        }

        // --- Punkty ---

        [Test]
        public void Pull_WithBanner_EarnsPointsForEveryTry()
        {
            PlayerState state = TestData.Funded(100);

            PullResult result = PullEngine.Pull(state, Config(Banner(2)), 10, new ScriptedRandom());

            Assert.AreEqual(20, result.PointsEarned);
            Assert.AreEqual(20, state.GetPoints("banner_a"));
        }

        [Test]
        public void Pull_BannerWithoutPoints_EarnsNothing()
        {
            PlayerState state = TestData.Funded(100);

            PullResult result = PullEngine.Pull(state, Config(Banner(0)), 5, new ScriptedRandom());

            Assert.AreEqual(0, result.PointsEarned);
            Assert.AreEqual(0, state.bannerPoints.Count);
        }

        [Test]
        public void Pull_WithoutBanner_EarnsNothing()
        {
            PlayerState state = TestData.Funded(100);

            PullResult result = PullEngine.Pull(state, Config(null), 5, new ScriptedRandom());

            Assert.AreEqual(0, result.PointsEarned);
            Assert.AreEqual(0, state.bannerPoints.Count);
        }

        [Test]
        public void Pull_FailedOperation_KeepsThePoints()
        {
            PlayerState state = TestData.Funded(2);
            state.AddPoints("banner_a", 7);

            PullResult result = PullEngine.Pull(state, Config(Banner(2)), 5, new ScriptedRandom());

            Assert.IsFalse(result.Success);
            Assert.AreEqual(7, state.GetPoints("banner_a"));
        }

        [Test]
        public void Points_AreKeptSeparatelyPerBanner()
        {
            var state = new PlayerState();
            state.AddPoints("banner_a", 5);
            state.AddPoints("banner_b", 3);

            Assert.AreEqual(5, state.GetPoints("banner_a"));
            Assert.AreEqual(3, state.GetPoints("banner_b"));
            Assert.AreEqual(0, state.GetPoints("banner_c"));
        }

        [Test]
        public void PlayerState_CloneAndSanitize_KeepPoints()
        {
            var state = new PlayerState();
            state.AddPoints("banner_a", 5);

            PlayerState copy = state.Clone();
            copy.bannerPoints.Add(new BannerPointsEntry { bannerId = "banner_a", points = 4 });
            copy.bannerPoints.Add(new BannerPointsEntry { bannerId = "", points = 9 });
            copy.bannerPoints.Add(new BannerPointsEntry { bannerId = "banner_b", points = -3 });
            copy.Sanitize();

            Assert.AreEqual(9, copy.GetPoints("banner_a"), "duplikaty się sumują");
            Assert.AreEqual(0, copy.GetPoints("banner_b"), "ujemne punkty znikają");
            Assert.AreEqual(1, copy.bannerPoints.Count);
        }

        // --- Wymiana ---

        [Test]
        public void Exchange_Success_SpendsPointsAndGivesTheReward()
        {
            PlayerState state = new PlayerState();
            state.AddPoints("banner_a", 25);

            ExchangeResult result = ExchangeEngine.Exchange(state, Banner(2, 10, 3), "reward_featured", 2);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(20, result.PointsSpent);
            Assert.AreEqual(5, result.PointsLeft);
            Assert.AreEqual(5, state.GetPoints("banner_a"));
            Assert.AreEqual(6, state.GetAmount("reward_featured"), "2 wymiany po 3 sztuki");
            Assert.AreEqual(6, result.Outcome.Amount);
            Assert.AreEqual(Rarity.Legendary, result.Outcome.Rarity);
        }

        [Test]
        public void Exchange_NotEnoughPoints_ChangesNothing()
        {
            PlayerState state = new PlayerState();
            state.AddPoints("banner_a", 9);

            ExchangeResult result = ExchangeEngine.Exchange(state, Banner(2, 10), "reward_featured");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(ExchangeError.NotEnoughPoints, result.Error);
            Assert.AreEqual(9, state.GetPoints("banner_a"));
            Assert.AreEqual(0, state.GetAmount("reward_featured"));
        }

        [Test]
        public void Exchange_ExactPoints_EmptiesTheBalance()
        {
            PlayerState state = new PlayerState();
            state.AddPoints("banner_a", 10);

            ExchangeResult result = ExchangeEngine.Exchange(state, Banner(2, 10), "reward_featured");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(0, state.GetPoints("banner_a"));
            Assert.AreEqual(0, state.bannerPoints.Count);
        }

        [Test]
        public void Exchange_UnknownOfferNoBannerAndBadTimes_AreRejected()
        {
            PlayerState state = new PlayerState();
            state.AddPoints("banner_a", 100);

            Assert.AreEqual(ExchangeError.UnknownOffer, ExchangeEngine.Exchange(state, Banner(), "reward_nothing").Error);
            Assert.AreEqual(ExchangeError.NoBanner, ExchangeEngine.Exchange(state, null, "reward_featured").Error);
            Assert.AreEqual(ExchangeError.InvalidRequest, ExchangeEngine.Exchange(state, Banner(), "reward_featured", 0).Error);
            Assert.AreEqual(100, state.GetPoints("banner_a"));
        }

        // --- Sesja ---

        [Test]
        public void Session_Exchange_SavesAndReturnsTheReward()
        {
            PlayerState state = TestData.Funded(10);
            state.AddPoints("banner_a", 30);
            var saver = new FakeSaver();
            var session = new StatueSession(state, Config(Banner(2, 10)), new ScriptedRandom(), saver, new PullGate(0.0));

            SessionPullResult result = session.Exchange("reward_featured", 1, 1.0);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("reward_featured", result.Outcomes[0].RewardId);
            Assert.AreEqual(20, state.GetPoints("banner_a"));
            Assert.AreEqual(1, saver.Calls);
        }

        [Test]
        public void Session_Exchange_SaveFailureRestoresPointsAndInventory()
        {
            PlayerState state = TestData.Funded(10);
            state.AddPoints("banner_a", 30);
            var saver = new FakeSaver { Succeed = false };
            var session = new StatueSession(state, Config(Banner(2, 10)), new ScriptedRandom(), saver, new PullGate(0.0));

            SessionPullResult result = session.Exchange("reward_featured", 1, 1.0);

            Assert.AreEqual(PullStatus.SaveFailed, result.Status);
            Assert.AreEqual(30, state.GetPoints("banner_a"));
            Assert.AreEqual(0, state.GetAmount("reward_featured"));
        }

        [Test]
        public void Session_Exchange_NotEnoughPoints_HasItsOwnStatus()
        {
            var state = TestData.Funded(10);
            var session = new StatueSession(state, Config(Banner(2, 10)), new ScriptedRandom(), null, new PullGate(0.0));

            SessionPullResult result = session.Exchange("reward_featured", 1, 1.0);

            Assert.AreEqual(PullStatus.NotEnoughPoints, result.Status);
        }

        [Test]
        public void View_ShowsBannerPointsAndOffers()
        {
            PlayerState state = TestData.Funded(10);
            state.AddPoints("banner_a", 12);

            StatueView view = StatueView.Create(state, Config(Banner(2, 10)));

            Assert.AreEqual("Baner A", view.BannerName);
            Assert.AreEqual(12, view.BannerPoints);
            Assert.AreEqual(2, view.PointsPerPull);
            Assert.AreEqual(1, view.ExchangeOffers.Count);
        }

        [Test]
        public void View_WithoutBanner_HasNoBannerData()
        {
            StatueView view = StatueView.Create(TestData.Funded(10), Config(null));

            Assert.AreEqual(string.Empty, view.BannerName);
            Assert.AreEqual(0, view.BannerPoints);
            Assert.AreEqual(0, view.ExchangeOffers.Count);
        }
    }
}
