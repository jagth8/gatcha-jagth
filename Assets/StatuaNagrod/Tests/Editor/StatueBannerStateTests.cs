using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Aktywny baner osobno dla każdej statuy (PlayerState.statueBanners) i zgodność ze starym polem activeBannerId.
    public class StatueBannerStateTests
    {
        private static bool Has(string id)
        {
            return id == "banner_a" || id == "banner_b";
        }

        [Test]
        public void TwoStatues_KeepSeparateActiveBanners()
        {
            var state = new PlayerState();

            state.SetActiveBanner("statua_a", "banner_a");
            state.SetActiveBanner("statua_b", "banner_b");

            Assert.AreEqual("banner_a", state.GetActiveBannerId("statua_a", Has));
            Assert.AreEqual("banner_b", state.GetActiveBannerId("statua_b", Has));
        }

        [Test]
        public void NoEntry_NoLegacy_ReturnsEmpty()
        {
            var state = new PlayerState();

            Assert.AreEqual(string.Empty, state.GetActiveBannerId("statua_a", Has));
        }

        [Test]
        public void LegacyGlobalBanner_AppliesOnlyWhenStatueHasIt()
        {
            var state = new PlayerState { activeBannerId = "banner_a" };

            Assert.AreEqual("banner_a", state.GetActiveBannerId("statua_a", id => id == "banner_a"));
            Assert.AreEqual(string.Empty, state.GetActiveBannerId("statua_b", id => false));
        }

        [Test]
        public void OwnEntry_WinsOverLegacy()
        {
            var state = new PlayerState { activeBannerId = "banner_a" };
            state.SetActiveBanner("statua_a", "banner_b");

            Assert.AreEqual("banner_b", state.GetActiveBannerId("statua_a", Has));
        }

        [Test]
        public void EmptyBannerId_RemovesEntry()
        {
            var state = new PlayerState();
            state.SetActiveBanner("statua_a", "banner_a");

            state.SetActiveBanner("statua_a", string.Empty);

            Assert.AreEqual(0, state.statueBanners.Count);
            Assert.AreEqual(string.Empty, state.GetActiveBannerId("statua_a", Has));
        }

        [Test]
        public void SetActiveBanner_ReplacesExistingEntry()
        {
            var state = new PlayerState();
            state.SetActiveBanner("statua_a", "banner_a");

            state.SetActiveBanner("statua_a", "banner_b");

            Assert.AreEqual(1, state.statueBanners.Count);
            Assert.AreEqual("banner_b", state.GetActiveBannerId("statua_a", Has));
        }

        [Test]
        public void Sanitize_LastDuplicateWins_AndDropsEmpty()
        {
            var state = new PlayerState();
            state.statueBanners.Add(new StatueBannerEntry { statueId = "statua_a", bannerId = "banner_a" });
            state.statueBanners.Add(new StatueBannerEntry { statueId = "statua_a", bannerId = "banner_b" });
            state.statueBanners.Add(new StatueBannerEntry { statueId = string.Empty, bannerId = "banner_a" });
            state.statueBanners.Add(new StatueBannerEntry { statueId = "statua_b", bannerId = string.Empty });
            state.statueBanners.Add(null);

            state.Sanitize();

            Assert.AreEqual(1, state.statueBanners.Count);
            Assert.AreEqual("banner_b", state.GetActiveBannerId("statua_a", Has));
        }

        [Test]
        public void Sanitize_NullListBecomesEmpty()
        {
            var state = new PlayerState { statueBanners = null };

            state.Sanitize();

            Assert.IsNotNull(state.statueBanners);
        }

        [Test]
        public void CopyFrom_CopiesList_Deep()
        {
            var original = new PlayerState();
            original.SetActiveBanner("statua_a", "banner_a");

            PlayerState copy = original.Clone();
            copy.SetActiveBanner("statua_a", "banner_b");

            Assert.AreEqual("banner_a", original.GetActiveBannerId("statua_a", Has));
            Assert.AreEqual("banner_b", copy.GetActiveBannerId("statua_a", Has));
        }

        [Test]
        public void RoundTrip_ThroughSaveCodec()
        {
            var state = new PlayerState { activeBannerId = "banner_a" };
            state.SetActiveBanner("statua_b", "banner_b");

            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(SaveCodec.Serialize(state), out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual("banner_b", loaded.GetActiveBannerId("statua_b", Has));
            Assert.AreEqual("banner_a", loaded.GetActiveBannerId("statua_a", Has));
        }
    }
}
