using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Kreator „Dodaj nowy baner” w Studio: identyfikatory z nazwy, brakujące wyróżnione nagrody, pula banera,
    // wypełnianie assetów i dopisywanie banera do statuy. Bez okien, na obiektach tworzonych tylko na czas testu.
    public class BannerBuilderTests
    {
        private readonly TestAssets assets = new TestAssets();
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
            foreach (Object item in created)
            {
                if (item != null)
                    Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        private static void SetCustomGuarantee(RewardPool pool, int index, int strength)
        {
            var so = new SerializedObject(pool);
            SerializedProperty entry = so.FindProperty("entries").GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("customGuaranteeWeight").boolValue = true;
            entry.FindPropertyRelative("guaranteeWeight").intValue = strength;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private Sprite NewSprite()
        {
            var texture = new Texture2D(2, 2);
            created.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            created.Add(sprite);
            return sprite;
        }

        private RewardPool NewEmptyPool()
        {
            var pool = ScriptableObject.CreateInstance<RewardPool>();
            created.Add(pool);
            return pool;
        }

        private BannerDefinition NewBanner()
        {
            var banner = ScriptableObject.CreateInstance<BannerDefinition>();
            created.Add(banner);
            return banner;
        }

        // --- Slug ---

        [Test]
        public void Slug_ConvertsPolishLettersAndSeparators()
        {
            Assert.AreEqual("wiosenny_pickup_luska", BannerBuilder.Slug("Wiosenny Pickup Łuska"));
            Assert.AreEqual("zolc_gesla_jazn", BannerBuilder.Slug("Żółć gęślą jaźń"));
            Assert.AreEqual("acelnoszz", BannerBuilder.Slug("ĄĆĘŁŃÓŚŹŻ"));
        }

        [Test]
        public void Slug_CollapsesAndTrimsSeparators()
        {
            Assert.AreEqual("baner_1", BannerBuilder.Slug("  Baner #1 !! "));
            Assert.AreEqual("a_b", BannerBuilder.Slug("a---b"));
        }

        [Test]
        public void Slug_KeepsDigits()
        {
            Assert.AreEqual("event_2026", BannerBuilder.Slug("Event 2026"));
        }

        [Test]
        public void Slug_EmptyOrOnlySymbols_ReturnsDefaultId()
        {
            Assert.AreEqual(BannerBuilder.DefaultBannerId, BannerBuilder.Slug(null));
            Assert.AreEqual(BannerBuilder.DefaultBannerId, BannerBuilder.Slug(string.Empty));
            Assert.AreEqual(BannerBuilder.DefaultBannerId, BannerBuilder.Slug("   "));
            Assert.AreEqual(BannerBuilder.DefaultBannerId, BannerBuilder.Slug("!!!"));
        }

        // --- UniqueId ---

        [Test]
        public void UniqueId_FreeId_IsKept()
        {
            Assert.AreEqual("wiosna", BannerBuilder.UniqueId("wiosna", new[] { "lato" }));
            Assert.AreEqual("wiosna", BannerBuilder.UniqueId("wiosna", null));
        }

        [Test]
        public void UniqueId_Taken_AppendsNextFreeNumber()
        {
            Assert.AreEqual("wiosna_2", BannerBuilder.UniqueId("wiosna", new[] { "wiosna" }));
            Assert.AreEqual("wiosna_3", BannerBuilder.UniqueId("wiosna", new[] { "wiosna", "wiosna_2" }));
        }

        [Test]
        public void UniqueId_IgnoresCaseAndEmptyEntries()
        {
            Assert.AreEqual("wiosna_2", BannerBuilder.UniqueId("wiosna", new[] { "WIOSNA", null, string.Empty }));
        }

        [Test]
        public void UniqueId_BlankBase_UsesDefaultId()
        {
            Assert.AreEqual(BannerBuilder.DefaultBannerId, BannerBuilder.UniqueId("  ", null));
            Assert.AreEqual(BannerBuilder.DefaultBannerId + "_2", BannerBuilder.UniqueId(null, new[] { BannerBuilder.DefaultBannerId }));
        }

        // --- MissingFromPool ---

        [Test]
        public void MissingFromPool_NullPool_ReturnsAllFeaturedWithoutDuplicates()
        {
            RewardDefinition a = assets.Reward("a", Rarity.Rare, "A");
            RewardDefinition b = assets.Reward("b", Rarity.Rare, "B");

            List<RewardDefinition> missing = BannerBuilder.MissingFromPool(null, new[] { a, b, a, null });

            CollectionAssert.AreEqual(new[] { a, b }, missing);
        }

        [Test]
        public void MissingFromPool_AllInPool_ReturnsNothing()
        {
            RewardDefinition a = assets.Reward("a", Rarity.Rare, "A");
            RewardPool pool = assets.Pool("Pula", assets.Entry(a, 1, 1));

            Assert.AreEqual(0, BannerBuilder.MissingFromPool(pool, new[] { a }).Count);
        }

        [Test]
        public void MissingFromPool_KeepsOrderOfFeatured()
        {
            RewardDefinition a = assets.Reward("a", Rarity.Common, "A");
            RewardDefinition b = assets.Reward("b", Rarity.Rare, "B");
            RewardDefinition c = assets.Reward("c", Rarity.Legendary, "C");
            RewardPool pool = assets.Pool("Pula", assets.Entry(b, 1, 1));

            CollectionAssert.AreEqual(new[] { c, a }, BannerBuilder.MissingFromPool(pool, new[] { c, b, a }));
        }

        [Test]
        public void MissingFromPool_NoFeatured_ReturnsEmptyList()
        {
            Assert.AreEqual(0, BannerBuilder.MissingFromPool(NewEmptyPool(), null).Count);
        }

        // --- FillBannerPool ---

        [Test]
        public void FillBannerPool_CopiesSourceEntriesAndAddsMissingOnes()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardDefinition gem = assets.Reward("gem", Rarity.Rare, "Klejnot");
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardPool source = assets.Pool("Pula statuy", assets.Entry(coin, 5, 70), assets.Entry(gem, 1, 2));
            SetCustomGuarantee(source, 1, 300);
            RewardPool target = NewEmptyPool();

            BannerBuilder.FillBannerPool(target, "Pula banera: Wiosna", source, new[] { crown });

            Assert.AreEqual("Pula banera: Wiosna", target.DisplayName);
            Assert.AreEqual(3, target.Entries.Count);
            Assert.AreSame(coin, target.Entries[0].reward);
            Assert.AreEqual(5, target.Entries[0].amount);
            Assert.AreEqual(70, target.Entries[0].weight);
            Assert.AreSame(gem, target.Entries[1].reward);
            Assert.IsTrue(target.Entries[1].customGuaranteeWeight);
            Assert.AreEqual(300, target.Entries[1].guaranteeWeight);
            Assert.AreSame(crown, target.Entries[2].reward);
            Assert.AreEqual(1, target.Entries[2].amount);
            Assert.AreEqual(1, target.Entries[2].weight);
            Assert.IsFalse(target.Entries[2].customGuaranteeWeight);
        }

        [Test]
        public void FillBannerPool_DoesNotChangeTheSourcePool()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardPool source = assets.Pool("Pula statuy", assets.Entry(coin, 5, 70));

            BannerBuilder.FillBannerPool(NewEmptyPool(), "Pula", source, new[] { crown });

            Assert.AreEqual(1, source.Entries.Count);
            Assert.AreSame(coin, source.Entries[0].reward);
        }

        [Test]
        public void FillBannerPool_NullSource_ContainsOnlyTheExtraRewards()
        {
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardPool target = NewEmptyPool();

            BannerBuilder.FillBannerPool(target, "Pula", null, new[] { crown, null });

            Assert.AreEqual(1, target.Entries.Count);
            Assert.AreSame(crown, target.Entries[0].reward);
        }

        [Test]
        public void FillBannerPool_CalledTwice_ReplacesInsteadOfAppending()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardPool source = assets.Pool("Pula statuy", assets.Entry(coin, 1, 1));
            RewardPool target = NewEmptyPool();

            BannerBuilder.FillBannerPool(target, "Pula", source, new[] { crown });
            BannerBuilder.FillBannerPool(target, "Pula", source, new[] { crown });

            Assert.AreEqual(2, target.Entries.Count);
        }

        // --- FillBanner ---

        [Test]
        public void FillBanner_WritesEveryField()
        {
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardDefinition gem = assets.Reward("gem", Rarity.Rare, "Klejnot");
            RewardPool pool = NewEmptyPool();
            Sprite art = NewSprite();
            BannerDefinition banner = NewBanner();

            BannerBuilder.FillBanner(banner, new BannerSettings
            {
                Id = "wiosna",
                DisplayName = "Wiosenny pickup",
                Art = art,
                Pool = pool,
                Featured = new List<RewardDefinition> { crown, gem },
                SharePercent = 70,
                MinRarity = Rarity.Legendary,
                GuaranteeFeatured = false,
                PointsPerPull = 3
            });

            Assert.AreEqual("wiosna", banner.Id);
            Assert.AreEqual("Wiosenny pickup", banner.DisplayName);
            Assert.AreSame(art, banner.BannerArt);
            Assert.AreSame(pool, banner.Pool);
            Assert.AreEqual(2, banner.FeaturedRewards.Count);
            Assert.AreSame(crown, banner.FeaturedRewards[0]);
            Assert.AreSame(gem, banner.FeaturedRewards[1]);
            Assert.AreEqual(70, banner.FeaturedSharePercent);
            Assert.AreEqual(Rarity.Legendary, banner.MinRarity);
            Assert.IsFalse(banner.GuaranteeFeatured);
            Assert.AreEqual(3, banner.PointsPerPull);
        }

        [Test]
        public void FillBanner_DefaultSettings_MatchTheBannerDefaults()
        {
            var settings = new BannerSettings();

            Assert.AreEqual(50, settings.SharePercent);
            Assert.AreEqual(Rarity.Rare, settings.MinRarity);
            Assert.IsTrue(settings.GuaranteeFeatured);
            Assert.AreEqual(1, settings.PointsPerPull);
        }

        [Test]
        public void FillBanner_ClampsShareAndPoints()
        {
            BannerDefinition banner = NewBanner();

            BannerBuilder.FillBanner(banner, new BannerSettings { Id = "a", SharePercent = 150, PointsPerPull = -2 });
            Assert.AreEqual(100, banner.FeaturedSharePercent);
            Assert.AreEqual(0, banner.PointsPerPull);

            BannerBuilder.FillBanner(banner, new BannerSettings { Id = "a", SharePercent = -5, PointsPerPull = 4 });
            Assert.AreEqual(0, banner.FeaturedSharePercent);
            Assert.AreEqual(4, banner.PointsPerPull);
        }

        [Test]
        public void FillBanner_SkipsNullFeaturedAndReplacesOnSecondCall()
        {
            RewardDefinition a = assets.Reward("a", Rarity.Rare, "A");
            RewardDefinition b = assets.Reward("b", Rarity.Rare, "B");
            BannerDefinition banner = NewBanner();

            BannerBuilder.FillBanner(banner, new BannerSettings { Id = "x", Featured = new List<RewardDefinition> { null, a, b } });
            Assert.AreEqual(2, banner.FeaturedRewards.Count);

            BannerBuilder.FillBanner(banner, new BannerSettings { Id = "x", Featured = new List<RewardDefinition> { b } });
            Assert.AreEqual(1, banner.FeaturedRewards.Count);
            Assert.AreSame(b, banner.FeaturedRewards[0]);
        }

        // --- FillReward ---

        [Test]
        public void FillReward_WritesIdNameIconAndRarity()
        {
            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            created.Add(reward);
            Sprite icon = NewSprite();

            BannerBuilder.FillReward(reward, "reward_korona", "Korona", icon, Rarity.Legendary);

            Assert.AreEqual("reward_korona", reward.Id);
            Assert.AreEqual("Korona", reward.DisplayName);
            Assert.AreSame(icon, reward.Icon);
            Assert.AreEqual(Rarity.Legendary, reward.Rarity);
        }

        // --- AttachToStatue ---

        [Test]
        public void AttachToStatue_AddsTheBannerOnlyOnce()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);
            BannerDefinition banner = NewBanner();

            Assert.IsTrue(BannerBuilder.AttachToStatue(statue, banner));
            Assert.IsFalse(BannerBuilder.AttachToStatue(statue, banner));

            Assert.AreEqual(1, statue.Banners.Count);
            Assert.AreSame(banner, statue.Banners[0]);
        }

        [Test]
        public void AttachToStatue_KeepsExistingBanners()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);
            BannerDefinition first = NewBanner();
            BannerDefinition second = NewBanner();

            BannerBuilder.AttachToStatue(statue, first);
            BannerBuilder.AttachToStatue(statue, second);

            Assert.AreEqual(2, statue.Banners.Count);
            Assert.AreSame(first, statue.Banners[0]);
            Assert.AreSame(second, statue.Banners[1]);
        }

        [Test]
        public void AttachToStatue_NullArguments_ReturnFalse()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);

            Assert.IsFalse(BannerBuilder.AttachToStatue(null, NewBanner()));
            Assert.IsFalse(BannerBuilder.AttachToStatue(statue, null));
        }

        // --- cały przepływ kreatora ---

        [Test]
        public void WholeFlow_FeaturedOutsideStatuePool_GetsOwnPoolAndWorksInTheGame()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardDefinition gem = assets.Reward("gem", Rarity.Rare, "Klejnot");
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardPool basePool = assets.Pool("Pula statuy", assets.Entry(coin, 5, 90), assets.Entry(gem, 1, 10));
            StatueDefinition statue = assets.Statue("statue_x", "Statua", basePool);

            List<RewardDefinition> featured = new List<RewardDefinition> { crown, gem };
            List<RewardDefinition> missing = BannerBuilder.MissingFromPool(statue.BasePool, featured);
            Assert.AreEqual(1, missing.Count);

            RewardPool bannerPool = NewEmptyPool();
            BannerBuilder.FillBannerPool(bannerPool, "Pula banera", statue.BasePool, missing);
            BannerDefinition banner = NewBanner();
            BannerBuilder.FillBanner(banner, new BannerSettings { Id = "wiosna", DisplayName = "Wiosna", Pool = bannerPool, Featured = featured });
            BannerBuilder.AttachToStatue(statue, banner);

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", PullModifiers.None, "wiosna");

            Assert.IsNotNull(config.Banner);
            Assert.AreEqual("wiosna", config.Banner.Id);
            Assert.AreEqual(3, config.Entries.Count);
            Assert.IsTrue(config.Entries.Any(entry => entry.RewardId == "crown"));
            CollectionAssert.AreEquivalent(new[] { "crown", "gem" }, config.Banner.FeaturedRewardIds);
        }
    }
}
