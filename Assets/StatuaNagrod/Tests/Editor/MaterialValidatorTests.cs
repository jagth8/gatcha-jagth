using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Kontrola materiałów w „Kontroli projektu”: ID, tabele dropów i ręczne kombinacje.
    public class MaterialValidatorTests
    {
        private readonly TestAssets assets = new TestAssets();
        private RewardDefinition coin;
        private RewardDefinition star;

        [SetUp]
        public void SetUp()
        {
            coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            star = assets.Reward("reward_rainbow_star", Rarity.Legendary, "Tęczowa gwiazda");
        }

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private MaterialDefinition Good(string id, string name)
        {
            return assets.Material(id, name, "Potwór", assets.Drop(coin, 100, 5000), assets.Drop(star, 3, 5000));
        }

        private StatueDefinition NewStatue()
        {
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 5, 10));
            return assets.Statue("statue_materialy", "Statua materiałów", pool);
        }

        private static List<ProjectIssue> Check(MaterialDefinition[] materials, params StatueDefinition[] statues)
        {
            return MaterialValidator.Validate(materials, statues);
        }

        private static List<ProjectIssue> WithCode(List<ProjectIssue> issues, IssueCode code)
        {
            var result = new List<ProjectIssue>();
            foreach (ProjectIssue issue in issues)
            {
                if (issue.Issue.Code == code)
                    result.Add(issue);
            }
            return result;
        }

        [Test]
        public void Validate_MissingId_IsError()
        {
            MaterialDefinition material = Good("", "Bez ID");

            List<ProjectIssue> found = WithCode(Check(new[] { material }), IssueCode.MissingMaterialId);

            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(IssueSeverity.Error, found[0].Issue.Severity);
            Assert.AreSame(material, found[0].Target);
            StringAssert.StartsWith("Materiał „Bez ID” (ID: brak ID): ", found[0].Issue.Message);
        }

        [Test]
        public void Validate_DuplicateId_ReportsBoth()
        {
            MaterialDefinition first = Good("material_x", "Pierwszy");
            MaterialDefinition second = Good("material_x", "Drugi");

            List<ProjectIssue> found = WithCode(Check(new[] { first, second }), IssueCode.DuplicateMaterialId);

            Assert.AreEqual(2, found.Count);
            Assert.AreSame(first, found[0].Target);
            Assert.AreSame(second, found[1].Target);
            StringAssert.Contains("„Drugi”", found[0].Issue.Message);
            StringAssert.Contains("„Pierwszy”", found[1].Issue.Message);
        }

        [Test]
        public void Validate_AllZeroStrengths_IsError()
        {
            MaterialDefinition material = assets.Material("material_pusty", "Pusty Kamień", "Golem",
                assets.Drop(coin, 10, 0), assets.Drop(star, 1, 0));

            List<ProjectIssue> found = WithCode(Check(new[] { material }), IssueCode.EmptyMaterialDropTable);

            Assert.AreEqual(1, found.Count);
            Assert.AreSame(material, found[0].Target);
            StringAssert.StartsWith("Materiał „Pusty Kamień” (ID: material_pusty): ", found[0].Issue.Message);
        }

        [Test]
        public void Validate_CombinationWithSingleMaterial_IsError()
        {
            MaterialDefinition a = Good("material_a", "Alfa");
            MaterialDefinition b = Good("material_b", "Beta");
            StatueDefinition statue = NewStatue();
            assets.SetMaterials(statue, new[] { a, b }, 5, 1);
            assets.AddCombination(statue, new[] { a }, assets.Drop(coin, 100, 1000));

            List<ProjectIssue> found = WithCode(Check(new[] { a, b }, statue), IssueCode.MaterialCombinationInvalid);

            Assert.AreEqual(1, found.Count);
            Assert.AreSame(statue, found[0].Target);
            StringAssert.StartsWith("Statua „Statua materiałów”, kombinacja „Alfa”: ", found[0].Issue.Message);
        }

        [Test]
        public void Validate_CombinationMaterialNotAccepted_IsError()
        {
            MaterialDefinition a = Good("material_a", "Alfa");
            MaterialDefinition b = Good("material_b", "Beta");
            StatueDefinition statue = NewStatue();
            assets.SetMaterials(statue, new[] { a }, 5, 1);
            assets.AddCombination(statue, new[] { a, b }, assets.Drop(coin, 100, 1000));

            List<ProjectIssue> found = WithCode(Check(new[] { a, b }, statue), IssueCode.MaterialCombinationInvalid);

            Assert.AreEqual(1, found.Count);
            StringAssert.Contains("„Beta”", found[0].Issue.Message);
            StringAssert.StartsWith("Statua „Statua materiałów”, kombinacja „Alfa + Beta”: ", found[0].Issue.Message);
        }

        [Test]
        public void Validate_CleanSetup_NoIssues()
        {
            MaterialDefinition a = Good("material_a", "Alfa");
            MaterialDefinition b = Good("material_b", "Beta");
            StatueDefinition statue = NewStatue();
            assets.SetMaterials(statue, new[] { a, b }, 5, 1);
            assets.AddCombination(statue, new[] { a, b }, assets.Drop(coin, 100, 4000), assets.Drop(star, 3, 6000));

            List<ProjectIssue> issues = Check(new[] { a, b }, statue);

            Assert.AreEqual(0, issues.Count);
        }

        // --- dodatkowe sprawdzenia (poza listą z planu) ---

        [Test]
        public void Validate_DropWithoutReward_IsError()
        {
            MaterialDefinition material = assets.Material("material_a", "Alfa", "Smok",
                assets.Drop(null, 1, 5000), assets.Drop(coin, 100, 5000));

            List<ProjectIssue> found = WithCode(Check(new[] { material }), IssueCode.MissingRewardId);

            Assert.AreEqual(1, found.Count);
            StringAssert.Contains("drop 1", found[0].Issue.Message);
        }

        [Test]
        public void Validate_CombinationRepeatedMaterial_IsError()
        {
            MaterialDefinition a = Good("material_a", "Alfa");
            StatueDefinition statue = NewStatue();
            assets.SetMaterials(statue, new[] { a }, 5, 1);
            assets.AddCombination(statue, new[] { a, a }, assets.Drop(coin, 100, 1000));

            List<ProjectIssue> found = WithCode(Check(new[] { a }, statue), IssueCode.MaterialCombinationInvalid);

            Assert.AreEqual(1, found.Count);
            StringAssert.Contains("dwa razy", found[0].Issue.Message);
        }

        [Test]
        public void Validate_CombinationAllZeroStrengths_IsError()
        {
            MaterialDefinition a = Good("material_a", "Alfa");
            MaterialDefinition b = Good("material_b", "Beta");
            StatueDefinition statue = NewStatue();
            assets.SetMaterials(statue, new[] { a, b }, 5, 1);
            assets.AddCombination(statue, new[] { a, b }, assets.Drop(coin, 100, 0));

            List<ProjectIssue> found = WithCode(Check(new[] { a, b }, statue), IssueCode.MaterialCombinationInvalid);

            Assert.AreEqual(1, found.Count);
            StringAssert.Contains("suma sił", found[0].Issue.Message);
        }
    }
}
