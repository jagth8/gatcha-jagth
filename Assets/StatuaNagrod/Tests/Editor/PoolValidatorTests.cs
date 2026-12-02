using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class PoolValidatorTests
    {
        [Test]
        public void Validate_ExamplePool_HasNoErrors()
        {
            var issues = PoolValidator.Validate(TestData.Standard());

            Assert.IsFalse(PoolValidator.HasErrors(issues));
        }

        [Test]
        public void Validate_MissingRewardId_IsErrorThatNamesStatueAndPool()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(), TestData.Entry("", Rarity.Common, 1, 10));

            var issues = PoolValidator.Validate(config);

            ValidationIssue issue = TestData.Find(issues, IssueCode.MissingRewardId);
            Assert.IsNotNull(issue);
            Assert.AreEqual(IssueSeverity.Error, issue.Severity);
            Assert.AreEqual(1, issue.EntryIndex);
            StringAssert.Contains("Statua statue_test", issue.Message);
            StringAssert.Contains("Pula statue_test", issue.Message);
            StringAssert.Contains("wpis 2", issue.Message);
        }

        [Test]
        public void Validate_NegativeWeight_IsError()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(-5), TestData.Candy());

            var issues = PoolValidator.Validate(config);

            ValidationIssue issue = TestData.Find(issues, IssueCode.NegativeWeight);
            Assert.IsNotNull(issue);
            Assert.AreEqual(IssueSeverity.Error, issue.Severity);
            StringAssert.Contains("ujemna", issue.Message);
        }

        [Test]
        public void Validate_TotalWeightZero_IsError()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(0), TestData.Candy(0));

            var issues = PoolValidator.Validate(config);

            Assert.IsTrue(TestData.Has(issues, IssueCode.ZeroTotalWeight, IssueSeverity.Error));
        }

        [Test]
        public void Validate_EmptyPool_IsError()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off);

            var issues = PoolValidator.Validate(config);

            Assert.IsTrue(TestData.Has(issues, IssueCode.EmptyPool, IssueSeverity.Error));
        }

        [Test]
        public void Validate_EntryWithZeroWeight_IsAllowed()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(10), TestData.Dye(0));

            var issues = PoolValidator.Validate(config);

            Assert.IsFalse(PoolValidator.HasErrors(issues));
        }

        [Test]
        public void Validate_NonPositiveAmount_IsError()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Entry("reward_coin", Rarity.Common, 0, 10));

            var issues = PoolValidator.Validate(config);

            Assert.IsTrue(TestData.Has(issues, IssueCode.NonPositiveAmount, IssueSeverity.Error));
        }

        [Test]
        public void Validate_SameRewardTwice_IsOnlyAWarning()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off,
                TestData.Coin(10), TestData.Coin(20));

            var issues = PoolValidator.Validate(config);

            Assert.IsFalse(PoolValidator.HasErrors(issues));
            Assert.IsTrue(TestData.Has(issues, IssueCode.DuplicateReward, IssueSeverity.Warning));
        }

        [Test]
        public void Validate_MissingStatueId_IsError()
        {
            PullConfig config = TestData.Make("", GuaranteeRule.Off, TestData.Coin());

            var issues = PoolValidator.Validate(config);

            Assert.IsTrue(TestData.Has(issues, IssueCode.MissingStatueId, IssueSeverity.Error));
        }

        [Test]
        public void Validate_GuaranteeWithoutEligibleReward_IsError()
        {
            PullConfig config = TestData.Make("statue_test", new GuaranteeRule(true, 20, Rarity.Rare),
                TestData.Coin(), TestData.Candy());

            var issues = PoolValidator.Validate(config);

            ValidationIssue issue = TestData.Find(issues, IssueCode.GuaranteeWithoutEligibleReward);
            Assert.IsNotNull(issue);
            Assert.AreEqual(IssueSeverity.Error, issue.Severity);
            StringAssert.Contains("gwarancja", issue.Message);
            StringAssert.Contains("Statua statue_test", issue.Message);
        }

        [Test]
        public void Validate_GuaranteeEligibleRewardWithZeroWeight_DoesNotCount()
        {
            PullConfig config = TestData.Make("statue_test", new GuaranteeRule(true, 20, Rarity.Rare),
                TestData.Coin(), TestData.Dye(0));

            var issues = PoolValidator.Validate(config);

            Assert.IsTrue(TestData.Has(issues, IssueCode.GuaranteeWithoutEligibleReward, IssueSeverity.Error));
        }

        [Test]
        public void Validate_GuaranteeDisabled_DoesNotRequireRareReward()
        {
            PullConfig config = TestData.Make("statue_test", GuaranteeRule.Off, TestData.Coin());

            var issues = PoolValidator.Validate(config);

            Assert.IsFalse(PoolValidator.HasErrors(issues));
        }

        [Test]
        public void Validate_MessageIncludesSeasonWhenSet()
        {
            PullConfig config = TestData.MakeInSeason("statue_test", "C", GuaranteeRule.Off);

            var issues = PoolValidator.Validate(config);

            ValidationIssue issue = TestData.Find(issues, IssueCode.EmptyPool);
            StringAssert.Contains("pora C", issue.Message);
        }
    }
}
