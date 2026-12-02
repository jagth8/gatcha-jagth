using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Pula liczona z włożonych materiałów: średnia znormalizowanych tabel, scalanie, kombinacje ręczne i błędy.
    public class MaterialPoolBuilderTests
    {
        private const double Tolerance = 1e-9;

        private static MaterialPool BuildOk(MaterialConfig config, params string[] ids)
        {
            MaterialPoolResult result = MaterialPoolBuilder.Build(config, ids);
            Assert.IsTrue(result.Success, result.Message);
            return result.Pool;
        }

        [Test]
        public void Build_SpecExample_GivesSixtyTwentyFiveFifteen()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), MaterialTestData.LuskaId, MaterialTestData.KielId);

            Assert.AreEqual(3, pool.Entries.Count);
            Assert.AreEqual("reward_coin", pool.Entries[0].RewardId);
            Assert.AreEqual(100, pool.Entries[0].Amount);
            Assert.AreEqual("reward_rainbow_star", pool.Entries[1].RewardId);
            Assert.AreEqual(3, pool.Entries[1].Amount);
            Assert.AreEqual("reward_dragon_eye", pool.Entries[2].RewardId);
            Assert.AreEqual(1, pool.Entries[2].Amount);
            Assert.AreEqual(60.0, pool.Percentages[0], Tolerance);
            Assert.AreEqual(25.0, pool.Percentages[1], Tolerance);
            Assert.AreEqual(15.0, pool.Percentages[2], Tolerance);
            Assert.IsFalse(pool.IsManual);
        }

        [Test]
        public void Build_OrderOfInsertion_DoesNotMatter()
        {
            MaterialConfig config = MaterialTestData.Standard();

            MaterialPool first = BuildOk(config, MaterialTestData.LuskaId, MaterialTestData.KielId);
            MaterialPool second = BuildOk(config, MaterialTestData.KielId, MaterialTestData.LuskaId);

            Assert.AreEqual(first.Entries.Count, second.Entries.Count);
            for (int i = 0; i < first.Entries.Count; i++)
            {
                Assert.AreEqual(first.Entries[i].RewardId, second.Entries[i].RewardId);
                Assert.AreEqual(first.Entries[i].Amount, second.Entries[i].Amount);
                Assert.AreEqual(first.Entries[i].Weight, second.Entries[i].Weight);
            }
        }

        [Test]
        public void Build_SameRewardDifferentAmount_NotMerged()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "A", MaterialTestData.Drop("reward_coin", Rarity.Common, 100, 5000)),
                MaterialTestData.Mat("m_b", "B", MaterialTestData.Drop("reward_coin", Rarity.Common, 5, 5000))
            });

            MaterialPool pool = BuildOk(config, "m_a", "m_b");

            Assert.AreEqual(2, pool.Entries.Count);
            Assert.AreEqual(50.0, pool.Percentages[0], Tolerance);
            Assert.AreEqual(50.0, pool.Percentages[1], Tolerance);
        }

        [Test]
        public void Build_SingleMaterial_ReturnsOwnTable()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), MaterialTestData.LuskaId);

            Assert.AreEqual(2, pool.Entries.Count);
            Assert.AreEqual("reward_dragon_eye", pool.Entries[0].RewardId);
            Assert.AreEqual(30.0, pool.Percentages[0], Tolerance);
            Assert.AreEqual(70.0, pool.Percentages[1], Tolerance);
        }

        [Test]
        public void Build_EqualVote_BigStrengthsDoNotDominate()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "A", MaterialTestData.Drop("reward_a", Rarity.Common, 1, 100)),
                MaterialTestData.Mat("m_b", "B", MaterialTestData.Drop("reward_b", Rarity.Common, 1, 10000))
            });

            MaterialPool pool = BuildOk(config, "m_a", "m_b");

            Assert.AreEqual(50.0, pool.Percentages[0], Tolerance);
            Assert.AreEqual(50.0, pool.Percentages[1], Tolerance);
        }

        [Test]
        public void Build_TinyStrength_KeepsNonZeroWeight()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "A",
                    MaterialTestData.Drop("reward_big", Rarity.Common, 1, 10000),
                    MaterialTestData.Drop("reward_tiny", Rarity.Legendary, 1, 1))
            });

            MaterialPool pool = BuildOk(config, "m_a");

            Assert.AreEqual(2, pool.Entries.Count);
            Assert.Greater(pool.Entries[1].Weight, 0);
            double total = 0;
            foreach (double percent in pool.Percentages)
                total += percent;
            Assert.AreEqual(100.0, total, Tolerance);
        }

        [Test]
        public void Build_ZeroStrengthDrop_IsSkipped()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "A",
                    MaterialTestData.Drop("reward_a", Rarity.Common, 1, 5000),
                    MaterialTestData.Drop("reward_zero", Rarity.Common, 1, 0))
            });

            MaterialPool pool = BuildOk(config, "m_a");

            Assert.AreEqual(1, pool.Entries.Count);
            Assert.AreEqual("reward_a", pool.Entries[0].RewardId);
        }

        [Test]
        public void Build_ManualCombination_OverridesAutomatic()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() },
                new[]
                {
                    MaterialTestData.Combo(MaterialTestData.Ids(MaterialTestData.KielId, MaterialTestData.LuskaId),
                        MaterialTestData.Drop("reward_coin", Rarity.Common, 100, 1),
                        MaterialTestData.Drop("reward_dragon_eye", Rarity.Rare, 1, 3))
                });

            MaterialPool pool = BuildOk(config, MaterialTestData.LuskaId, MaterialTestData.KielId);

            Assert.IsTrue(pool.IsManual);
            Assert.AreEqual(2, pool.Entries.Count);
            Assert.AreEqual(25.0, pool.Percentages[0], Tolerance);
            Assert.AreEqual(75.0, pool.Percentages[1], Tolerance);
        }

        [Test]
        public void Build_ManualCombination_NotUsedForOtherSet()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1,
                new[]
                {
                    MaterialTestData.LuskaSmoka(),
                    MaterialTestData.KielWilka(),
                    MaterialTestData.Mat("m_x", "X", MaterialTestData.Drop("reward_x", Rarity.Common, 1, 1000))
                },
                new[]
                {
                    MaterialTestData.Combo(MaterialTestData.Ids(MaterialTestData.KielId, MaterialTestData.LuskaId),
                        MaterialTestData.Drop("reward_coin", Rarity.Common, 100, 1))
                });

            MaterialPool pool = BuildOk(config, MaterialTestData.LuskaId, MaterialTestData.KielId, "m_x");

            Assert.IsFalse(pool.IsManual);
        }

        [Test]
        public void Build_ManualCombinationAllZero_Fails()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() },
                new[]
                {
                    MaterialTestData.Combo(MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId),
                        MaterialTestData.Drop("reward_coin", Rarity.Common, 100, 0))
                });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config,
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.EmptyDropTable, result.Error);
        }

        [Test]
        public void Build_EmptyTable_FailsWithMaterialName()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat(MaterialTestData.LuskaId, "Łuska Smoka"),
                MaterialTestData.KielWilka()
            });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config,
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.EmptyDropTable, result.Error);
            StringAssert.Contains("Łuska Smoka", result.Message);
        }

        [Test]
        public void Build_AllStrengthsZero_Fails()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "Zerowy", MaterialTestData.Drop("reward_a", Rarity.Common, 1, 0))
            });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config, MaterialTestData.Ids("m_a"));

            Assert.AreEqual(MaterialError.EmptyDropTable, result.Error);
            StringAssert.Contains("Zerowy", result.Message);
        }

        [Test]
        public void Build_DropWithoutRewardId_FailsWithMaterialName()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "Alfa",
                    MaterialTestData.Drop(string.Empty, Rarity.Common, 1, 5000),
                    MaterialTestData.Drop("reward_a", Rarity.Common, 1, 5000))
            });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config, MaterialTestData.Ids("m_a"));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.InvalidDrop, result.Error);
            StringAssert.Contains("Alfa", result.Message);
            StringAssert.Contains("bez przypisanej nagrody", result.Message);
        }

        [Test]
        public void Build_DropWithAmountBelowOne_Fails()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "Alfa", MaterialTestData.Drop("reward_a", Rarity.Common, 0, 5000))
            });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config, MaterialTestData.Ids("m_a"));

            Assert.AreEqual(MaterialError.InvalidDrop, result.Error);
            StringAssert.Contains("Alfa", result.Message);
            StringAssert.Contains("ilością mniejszą niż 1", result.Message);
        }

        [Test]
        public void Build_ZeroStrengthDropWithoutReward_IsIgnored()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("m_a", "Alfa",
                    MaterialTestData.Drop(string.Empty, Rarity.Common, 1, 0),
                    MaterialTestData.Drop("reward_a", Rarity.Common, 1, 5000))
            });

            MaterialPool pool = BuildOk(config, "m_a");

            Assert.AreEqual(1, pool.Entries.Count);
            Assert.AreEqual("reward_a", pool.Entries[0].RewardId);
        }

        [Test]
        public void Build_ManualCombinationDropWithoutReward_Fails()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() },
                new[]
                {
                    MaterialTestData.Combo(MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId),
                        MaterialTestData.Drop(string.Empty, Rarity.Common, 1, 1000))
                });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config,
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId));

            Assert.AreEqual(MaterialError.InvalidDrop, result.Error);
            StringAssert.Contains("Ręczna pula", result.Message);
            StringAssert.Contains("bez przypisanej nagrody", result.Message);
        }

        [Test]
        public void Build_DuplicateMaterial_Fails()
        {
            MaterialPoolResult result = MaterialPoolBuilder.Build(MaterialTestData.Standard(),
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.LuskaId));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.InvalidSelection, result.Error);
        }

        [Test]
        public void Build_UnknownMaterial_Fails()
        {
            MaterialPoolResult result = MaterialPoolBuilder.Build(MaterialTestData.Standard(),
                MaterialTestData.Ids("material_nie_ma"));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.UnknownMaterial, result.Error);
            StringAssert.Contains("material_nie_ma", result.Message);
        }

        [Test]
        public void Build_NoMaterials_Fails()
        {
            MaterialConfig config = MaterialTestData.Standard();

            Assert.AreEqual(MaterialError.InvalidSelection,
                MaterialPoolBuilder.Build(config, new string[0]).Error);
            Assert.AreEqual(MaterialError.InvalidSelection,
                MaterialPoolBuilder.Build(config, null).Error);
        }

        [Test]
        public void Build_MoreThanMax_Fails()
        {
            MaterialConfig config = MaterialTestData.Config(2, 1, new[]
            {
                MaterialTestData.LuskaSmoka(),
                MaterialTestData.KielWilka(),
                MaterialTestData.Mat("m_x", "X", MaterialTestData.Drop("reward_x", Rarity.Common, 1, 1000))
            });

            MaterialPoolResult result = MaterialPoolBuilder.Build(config,
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId, "m_x"));

            Assert.AreEqual(MaterialError.InvalidSelection, result.Error);
            StringAssert.Contains("2 materiały", result.Message);
        }
    }
}
