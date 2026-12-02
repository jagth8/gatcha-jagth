using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Kontrola całego projektu: powtórzone ID, błędne pule pór i wskazanie, który asset jest winny.
    public class ProjectValidatorTests
    {
        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        // Poprawna statua z własną, poprawną pulą. Suffix daje nagrodom unikalne ID.
        private StatueDefinition ValidStatue(string id, string suffix)
        {
            RewardPool pool = assets.Pool("Pula " + suffix,
                assets.Entry(assets.Reward("reward_coin_" + suffix, Rarity.Common, "Moneta"), 5, 70),
                assets.Entry(assets.Reward("reward_candy_" + suffix, Rarity.Uncommon, "Cukierek"), 1, 30));
            return assets.Statue(id, "Statua " + suffix, pool);
        }

        private static List<ProjectIssue> Check(params StatueDefinition[] statues)
        {
            return ProjectValidator.Validate(statues, new RewardDefinition[0]);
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
        public void Validate_CorrectStatue_HasNoIssues()
        {
            List<ProjectIssue> issues = Check(ValidStatue("statue_a", "a"));

            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void Validate_SeasonWithoutOwnPool_FallsBackToBasePool_WithoutIssues()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            assets.SetSeasonSlot(statue, 0, "A", null);

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void Validate_TwoStatuesWithTheSameId_ReportsBothAsErrors()
        {
            StatueDefinition first = ValidStatue("statue_same", "a");
            StatueDefinition second = ValidStatue("statue_same", "b");

            List<ProjectIssue> issues = Check(first, second);

            Assert.AreEqual(2, Count(issues, IssueCode.DuplicateStatueId));
            var targets = new List<UnityEngine.Object>();
            foreach (ProjectIssue issue in issues)
            {
                if (issue.Issue.Code != IssueCode.DuplicateStatueId)
                    continue;
                Assert.AreEqual(IssueSeverity.Error, issue.Issue.Severity);
                StringAssert.Contains("statue_same", issue.Issue.Message);
                targets.Add(issue.Target);
            }
            CollectionAssert.AreEquivalent(new UnityEngine.Object[] { first, second }, targets);
        }

        [Test]
        public void Validate_TwoRewardsWithTheSameId_ReportsBothAsErrors()
        {
            RewardDefinition first = assets.Reward("reward_same", Rarity.Common, "Pierwsza");
            RewardDefinition second = assets.Reward("reward_same", Rarity.Rare, "Druga");

            List<ProjectIssue> issues = ProjectValidator.Validate(new StatueDefinition[0], new[] { first, second });

            Assert.AreEqual(2, Count(issues, IssueCode.DuplicateRewardAssetId));
            foreach (ProjectIssue issue in issues)
            {
                Assert.AreEqual(IssueSeverity.Error, issue.Issue.Severity);
                StringAssert.Contains("reward_same", issue.Issue.Message);
            }
        }

        [Test]
        public void Validate_SeasonPoolWithZeroWeights_IsReportedForThatSeasonAndPool()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            RewardPool broken = assets.Pool("Pula pory A",
                assets.Entry(assets.Reward("reward_x", Rarity.Common, "Iks"), 1, 0));
            assets.SetSeasonSlot(statue, 0, "A", broken);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.ZeroTotalWeight);
            Assert.IsNotNull(issue);
            Assert.AreEqual(IssueSeverity.Error, issue.Issue.Severity);
            StringAssert.Contains("Statua a", issue.Issue.Message);
            StringAssert.Contains("Pula pory A", issue.Issue.Message);
            StringAssert.Contains("pora A", issue.Issue.Message);
            Assert.AreSame(broken, issue.Target);
        }

        [Test]
        public void Validate_SeasonUsingTheBasePoolAsset_DoesNotReportTheSameProblemTwice()
        {
            RewardPool broken = assets.Pool("Pula zerowa",
                assets.Entry(assets.Reward("reward_x", Rarity.Common, "Iks"), 1, 0));
            StatueDefinition statue = assets.Statue("statue_a", "Statua a", broken);
            assets.SetSeasonSlot(statue, 0, "A", broken);

            List<ProjectIssue> issues = Check(statue);

            Assert.AreEqual(1, Count(issues, IssueCode.ZeroTotalWeight));
        }

        [Test]
        public void Validate_StatueWithoutPool_PointsAtTheStatue()
        {
            StatueDefinition statue = assets.Statue("statue_none", "Statua bez puli", null);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.EmptyPool);
            Assert.IsNotNull(issue);
            StringAssert.Contains("Statua bez puli", issue.Issue.Message);
            Assert.AreSame(statue, issue.Target);
        }

        [Test]
        public void Validate_StatueWithoutId_PointsAtTheStatue()
        {
            StatueDefinition statue = ValidStatue("", "a");

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.MissingStatueId);
            Assert.IsNotNull(issue);
            StringAssert.Contains("brak ID", issue.Issue.Message);
            Assert.AreSame(statue, issue.Target);
        }

        [Test]
        public void Validate_BasePoolWithZeroWeights_PointsAtThePool()
        {
            RewardPool broken = assets.Pool("Pula zerowa",
                assets.Entry(assets.Reward("reward_x", Rarity.Common, "Iks"), 1, 0));
            StatueDefinition statue = assets.Statue("statue_a", "Statua a", broken);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.ZeroTotalWeight);
            Assert.IsNotNull(issue);
            StringAssert.Contains("Pula zerowa", issue.Issue.Message);
            Assert.AreSame(broken, issue.Target);
        }

        [Test]
        public void Validate_RewardWithoutId_PointsAtThatReward()
        {
            RewardDefinition withId = assets.Reward("reward_ok", Rarity.Common, "Dobra");
            RewardDefinition withoutId = assets.Reward("", Rarity.Common, "Bez ID");
            RewardPool pool = assets.Pool("Pula", assets.Entry(withId, 1, 10), assets.Entry(withoutId, 1, 10));
            StatueDefinition statue = assets.Statue("statue_a", "Statua a", pool);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.MissingRewardId);
            Assert.IsNotNull(issue);
            Assert.AreEqual(1, issue.Issue.EntryIndex);
            Assert.AreSame(withoutId, issue.Target);
        }

        [Test]
        public void Validate_EntryWithoutReward_PointsAtThePool()
        {
            RewardDefinition withId = assets.Reward("reward_ok", Rarity.Common, "Dobra");
            RewardPool pool = assets.Pool("Pula z dziurą", assets.Entry(withId, 1, 10), assets.Entry(null, 1, 10));
            StatueDefinition statue = assets.Statue("statue_a", "Statua a", pool);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.MissingRewardId);
            Assert.IsNotNull(issue);
            Assert.AreSame(pool, issue.Target);
        }

        [Test]
        public void Validate_DuplicateSeasonId_IsOnlyAWarning()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            assets.SetSeasonSlot(statue, 1, "A", null);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.DuplicateSeasonId);
            Assert.IsNotNull(issue);
            Assert.AreEqual(IssueSeverity.Warning, issue.Issue.Severity);
            Assert.AreSame(statue, issue.Target);
        }

        [Test]
        public void Validate_SeasonSlotWithoutId_IsOnlyAWarning()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            assets.SetSeasonSlot(statue, 2, "", null);

            List<ProjectIssue> issues = Check(statue);

            ProjectIssue issue = Find(issues, IssueCode.MissingSeasonId);
            Assert.IsNotNull(issue);
            Assert.AreEqual(IssueSeverity.Warning, issue.Issue.Severity);
        }

        // --- ID pór roku a katalog pór ---

        [Test]
        public void Validate_SeasonIdMissingFromCatalog_ReportsWarning()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            assets.SetSeasonSlot(statue, 0, "X", null);
            var known = new HashSet<string> { "A", "B", "C", "D" };

            List<ProjectIssue> issues = ProjectValidator.Validate(new[] { statue }, new RewardDefinition[0], known);

            Assert.AreEqual(1, Count(issues, IssueCode.UnknownSeasonId));
            ProjectIssue issue = Find(issues, IssueCode.UnknownSeasonId);
            Assert.AreEqual(IssueSeverity.Warning, issue.Issue.Severity);
            StringAssert.Contains("„X”", issue.Issue.Message);
            StringAssert.Contains("A, B, C, D", issue.Issue.Message);
            Assert.AreSame(statue, issue.Target);
        }

        [Test]
        public void Validate_AllSeasonIdsInCatalog_HasNoIssues()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            var known = new HashSet<string> { "A", "B", "C", "D" };

            List<ProjectIssue> issues = ProjectValidator.Validate(new[] { statue }, new RewardDefinition[0], known);

            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void Validate_WithoutCatalog_DoesNotCheckSeasonIds()
        {
            StatueDefinition statue = ValidStatue("statue_a", "a");
            assets.SetSeasonSlot(statue, 0, "X", null);

            List<ProjectIssue> issues = ProjectValidator.Validate(new[] { statue }, new RewardDefinition[0], null);

            Assert.AreEqual(0, Count(issues, IssueCode.UnknownSeasonId));
        }

        [Test]
        public void KnownSeasonIds_NoCatalogsOrEmptyCatalog_ReturnsNull()
        {
            Assert.IsNull(ProjectValidator.KnownSeasonIds(new SeasonCatalog[0]));
            Assert.IsNull(ProjectValidator.KnownSeasonIds(new[] { assets.Catalog() }));
        }

        [Test]
        public void KnownSeasonIds_TwoCatalogs_ReturnsUnion()
        {
            SeasonCatalog first = assets.Catalog(assets.Season("A", "Wiosna", UnityEngine.Color.red));
            SeasonCatalog second = assets.Catalog(
                assets.Season("A", "Wiosna 2", UnityEngine.Color.red),
                assets.Season("B", "Lato", UnityEngine.Color.yellow));

            HashSet<string> ids = ProjectValidator.KnownSeasonIds(new[] { first, second });

            CollectionAssert.AreEquivalent(new[] { "A", "B" }, ids);
        }
    }
}
