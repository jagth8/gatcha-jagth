using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Kontrola projektu ostrzega o regułach zwiększonej szansy, które nic nie zmienią. To tylko ostrzeżenia.
    public class RateUpValidatorTests
    {
        private readonly TestAssets assets = new TestAssets();

        private RewardDefinition coin;
        private RewardDefinition dye;

        [SetUp]
        public void SetUp()
        {
            coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            dye = assets.Reward("reward_rare_dye", Rarity.Rare, "Rzadki barwnik");
        }

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private StatueDefinition NewStatue()
        {
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 5, 95), assets.Entry(dye, 1, 5));
            return assets.Statue("statue_rateup", "Statua rate-up", pool);
        }

        private static List<ProjectIssue> Check(StatueDefinition statue)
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

        private static ProjectIssue Find(List<ProjectIssue> issues, IssueCode code)
        {
            foreach (ProjectIssue issue in issues)
            {
                if (issue.Issue.Code == code)
                    return issue;
            }
            return null;
        }

        [Test]
        public void Validate_GoodRule_HasNoIssues()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(dye, 25));

            Assert.AreEqual(0, Check(statue).Count);
        }

        [Test]
        public void Validate_RateUpDisabled_IgnoresBadRules()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, false, 10, assets.Rule(null, 0), assets.Rule(dye, 0));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(0, Count(issues, IssueCode.RateUpEmptyRule));
            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void Validate_EnabledWithNoRules_WarnsAboutAnEmptyList()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10);

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(1, Count(issues, IssueCode.RateUpEmptyRule));
            Assert.AreEqual(IssueSeverity.Warning, Find(issues, IssueCode.RateUpEmptyRule).Issue.Severity);
        }

        [Test]
        public void Validate_RuleWithoutReward_Warns()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(null, 25));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(1, Count(issues, IssueCode.RateUpEmptyRule));
            Assert.AreEqual(IssueSeverity.Warning, Find(issues, IssueCode.RateUpEmptyRule).Issue.Severity);
        }

        [Test]
        public void Validate_RuleWithZeroPercent_Warns()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(dye, 0));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(1, Count(issues, IssueCode.RateUpEmptyRule));
        }

        [Test]
        public void Validate_SameRewardTwice_WarnsAboutTheSecondRule()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(dye, 25), assets.Rule(dye, 50));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(1, Count(issues, IssueCode.RateUpDuplicateReward));
            Assert.AreEqual(IssueSeverity.Warning, Find(issues, IssueCode.RateUpDuplicateReward).Issue.Severity);
        }

        [Test]
        public void Validate_RewardNotInAnyPool_Warns()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition stranger = assets.Reward("reward_obca", Rarity.Legendary, "Obca");
            assets.SetRateUp(statue, true, 10, assets.Rule(stranger, 25));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(1, Count(issues, IssueCode.RateUpRewardNotInPool));
            Assert.AreEqual(IssueSeverity.Warning, Find(issues, IssueCode.RateUpRewardNotInPool).Issue.Severity);
        }

        [Test]
        public void Validate_RewardOnlyInASeasonPool_IsFine()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition seasonal = assets.Reward("reward_sezonowa", Rarity.Legendary, "Sezonowa");
            RewardPool seasonPool = assets.Pool("Pula pory", assets.Entry(coin, 5, 90), assets.Entry(seasonal, 1, 10));
            assets.SetSeasonSlot(statue, 1, "B", seasonPool);
            assets.SetRateUp(statue, true, 10, assets.Rule(seasonal, 25));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(0, Count(issues, IssueCode.RateUpRewardNotInPool));
        }

        [Test]
        public void Validate_SeveralProblems_AreAllReported()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition stranger = assets.Reward("reward_obca", Rarity.Legendary, "Obca");
            assets.SetRateUp(statue, true, 10,
                assets.Rule(null, 10), assets.Rule(dye, 0), assets.Rule(stranger, 10), assets.Rule(coin, 10), assets.Rule(coin, 20));

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(2, Count(issues, IssueCode.RateUpEmptyRule));
            Assert.AreEqual(1, Count(issues, IssueCode.RateUpRewardNotInPool));
            Assert.AreEqual(1, Count(issues, IssueCode.RateUpDuplicateReward));
        }

        [Test]
        public void Validate_RateUpWarnings_NeverCountAsErrors()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(null, 0), assets.Rule(dye, 0));

            foreach (ProjectIssue issue in Check(statue))
                Assert.AreNotEqual(IssueSeverity.Error, issue.Issue.Severity);
        }

        [Test]
        public void IssueCodes_NewRateUpCodes_AreAppendedAtTheEnd()
        {
            // Stare numery kodów nie mogą się przesunąć, więc nowe kody są zawsze na końcu listy.
            Assert.Less((int)IssueCode.InvalidSoftPity, (int)IssueCode.RateUpEmptyRule);
            Assert.Less((int)IssueCode.RateUpEmptyRule, (int)IssueCode.RateUpDuplicateReward);
            Assert.Less((int)IssueCode.RateUpDuplicateReward, (int)IssueCode.RateUpRewardNotInPool);
        }
    }
}
