using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Kontrola banerów statuy: ID, wyróżnione nagrody spoza puli, udział bez wyróżnionych i błędne oferty wymiany.
    public class ProjectValidatorBannerTests
    {
        private readonly TestAssets assets = new TestAssets();

        private RewardDefinition coin;
        private RewardDefinition dye;
        private StatueDefinition statue;

        [SetUp]
        public void SetUp()
        {
            coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            dye = assets.Reward("reward_dye", Rarity.Rare, "Barwnik");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 5, 90), assets.Entry(dye, 1, 10));
            statue = assets.Statue("statue_a", "Statua A", pool);
        }

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private List<ProjectIssue> Check()
        {
            return ProjectValidator.Validate(new[] { statue }, new RewardDefinition[0]);
        }

        private static int Count(List<ProjectIssue> issues, IssueCode code)
        {
            int count = 0;
            foreach (ProjectIssue issue in issues)
            {
                if (issue.Issue.Code == code)
                    count++;
            }
            return count;
        }

        [Test]
        public void Validate_CorrectBanner_HasNoIssues()
        {
            BannerDefinition banner = assets.Banner("banner_a", "Baner A", null, new[] { dye }, 50, assets.Offer(dye, 1, 10));
            assets.SetBanners(statue, banner);

            Assert.AreEqual(0, Check().Count);
        }

        [Test]
        public void Validate_BannerWithoutId_ReportsMissingId()
        {
            assets.SetBanners(statue, assets.Banner("", "Baner", null, new[] { dye }, 50));

            Assert.AreEqual(1, Count(Check(), IssueCode.BannerMissingId));
        }

        [Test]
        public void Validate_TwoBannersWithTheSameId_ReportsDuplicateOnce()
        {
            assets.SetBanners(statue,
                assets.Banner("banner_a", "Pierwszy", null, new[] { dye }, 50),
                assets.Banner("banner_a", "Drugi", null, new[] { dye }, 50));

            Assert.AreEqual(1, Count(Check(), IssueCode.BannerDuplicateId));
        }

        [Test]
        public void Validate_FeaturedRewardOutsideStatuePool_ReportsNotInPool()
        {
            RewardDefinition outsider = assets.Reward("reward_outsider", Rarity.Legendary, "Obca");
            assets.SetBanners(statue, assets.Banner("banner_a", "Baner", null, new[] { outsider }, 50));

            Assert.AreEqual(1, Count(Check(), IssueCode.BannerFeaturedNotInPool));
        }

        [Test]
        public void Validate_FeaturedRewardInTheBannersOwnPool_IsAccepted()
        {
            RewardDefinition outsider = assets.Reward("reward_outsider", Rarity.Legendary, "Obca");
            RewardPool bannerPool = assets.Pool("Pula banera", assets.Entry(coin, 5, 90), assets.Entry(outsider, 1, 10));
            assets.SetBanners(statue, assets.Banner("banner_a", "Baner", bannerPool, new[] { outsider }, 50));

            Assert.AreEqual(0, Count(Check(), IssueCode.BannerFeaturedNotInPool));
        }

        [Test]
        public void Validate_ShareWithoutFeaturedRewards_ReportsNoFeatured()
        {
            assets.SetBanners(statue, assets.Banner("banner_a", "Baner", null, new RewardDefinition[0], 50));

            Assert.AreEqual(1, Count(Check(), IssueCode.BannerNoFeatured));
        }

        [Test]
        public void Validate_ZeroShareWithoutFeaturedRewards_IsNotReported()
        {
            assets.SetBanners(statue, assets.Banner("banner_a", "Baner", null, new RewardDefinition[0], 0));

            Assert.AreEqual(0, Count(Check(), IssueCode.BannerNoFeatured));
        }

        [Test]
        public void Validate_OfferWithoutRewardOrWithZeroCost_ReportsEachBadOffer()
        {
            assets.SetBanners(statue, assets.Banner("banner_a", "Baner", null, new[] { dye }, 50,
                assets.Offer(null, 1, 10),
                assets.Offer(dye, 1, 0),
                assets.Offer(dye, 1, 10)));

            Assert.AreEqual(2, Count(Check(), IssueCode.BannerOfferInvalid));
        }
    }
}
