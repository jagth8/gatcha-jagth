using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zamiana prawdziwych assetów (materiały i statua) na migawkę MaterialConfig.
    public class MaterialConfigFactoryTests
    {
        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private StatueDefinition NewStatue()
        {
            RewardDefinition coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 5, 10));
            return assets.Statue("statue_materialy", "Statua materiałów", pool);
        }

        private MaterialDefinition NewLuska(out RewardDefinition eye, out RewardDefinition coin)
        {
            eye = assets.Reward("reward_dragon_eye", Rarity.Rare, "Oko smoka");
            coin = assets.Reward("reward_coin_big", Rarity.Common, "Moneta");
            return assets.Material("material_luska_smoka", "Łuska Smoka", "Smok",
                assets.Drop(eye, 1, 3000), assets.Drop(coin, 100, 7000));
        }

        [Test]
        public void FromStatue_MapsMaterialsAndDrops()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, coin;
            MaterialDefinition luska = NewLuska(out eye, out coin);
            assets.SetMaterials(statue, new[] { luska }, 5, 1);

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);

            Assert.AreEqual("statue_materialy", config.StatueId);
            Assert.AreEqual(1, config.Materials.Count);
            MaterialSnapshot material = config.Materials[0];
            Assert.AreEqual("material_luska_smoka", material.Id);
            Assert.AreEqual("Łuska Smoka", material.Name);
            Assert.AreEqual("Smok", material.MonsterName);
            Assert.AreEqual(2, material.Drops.Count);
            Assert.AreEqual("reward_dragon_eye", material.Drops[0].RewardId);
            Assert.AreEqual(1, material.Drops[0].Amount);
            Assert.AreEqual(3000, material.Drops[0].Weight);
            Assert.AreEqual("reward_coin_big", material.Drops[1].RewardId);
            Assert.AreEqual(100, material.Drops[1].Amount);
            Assert.AreEqual(7000, material.Drops[1].Weight);
        }

        [Test]
        public void FromStatue_NoMaterials_EmptyConfig()
        {
            StatueDefinition statue = NewStatue();

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);

            Assert.IsFalse(statue.AcceptsMaterials);
            Assert.AreEqual(0, config.Materials.Count);
            Assert.AreEqual(0, config.Combinations.Count);
        }

        [Test]
        public void FromStatue_SameAssetTwice_CountedOnce()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, coin;
            MaterialDefinition luska = NewLuska(out eye, out coin);
            assets.SetMaterials(statue, new[] { luska, luska }, 5, 1);

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);

            Assert.AreEqual(1, config.Materials.Count);
        }

        [Test]
        public void FromStatue_Defaults()
        {
            StatueDefinition statue = NewStatue();

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);

            Assert.AreEqual(5, statue.MaxMaterials);
            Assert.AreEqual(1, statue.DrawsPerMaterial);
            Assert.AreEqual(5, config.MaxMaterials);
            Assert.AreEqual(1, config.DrawsPerMaterial);
        }

        [Test]
        public void FromStatue_MaxMaterialsOutOfRange_IsClamped()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, coin;
            MaterialDefinition luska = NewLuska(out eye, out coin);

            assets.SetMaterials(statue, new[] { luska }, 99, 0);
            MaterialConfig tooHigh = MaterialConfigFactory.FromStatue(statue);

            assets.SetMaterials(statue, new[] { luska }, 0, 4);
            MaterialConfig tooLow = MaterialConfigFactory.FromStatue(statue);

            Assert.AreEqual(5, tooHigh.MaxMaterials);
            Assert.AreEqual(1, tooHigh.DrawsPerMaterial);
            Assert.AreEqual(1, tooLow.MaxMaterials);
            Assert.AreEqual(4, tooLow.DrawsPerMaterial);
        }

        [Test]
        public void FromStatue_Combination_MapsIdsAndDrops()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, coin;
            MaterialDefinition luska = NewLuska(out eye, out coin);
            MaterialDefinition kiel = assets.Material("material_kiel_wilka", "Kieł Wilka", "Wilk",
                assets.Drop(coin, 100, 5000));
            assets.SetMaterials(statue, new[] { luska, kiel }, 5, 1);
            assets.AddCombination(statue, new[] { luska, kiel }, assets.Drop(eye, 1, 2500), assets.Drop(coin, 100, 7500));

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);

            Assert.AreEqual(1, config.Combinations.Count);
            CombinationSnapshot combination = config.Combinations[0];
            CollectionAssert.AreEqual(new[] { "material_luska_smoka", "material_kiel_wilka" }, combination.MaterialIds);
            Assert.AreEqual(2, combination.Drops.Count);
            Assert.AreEqual("reward_dragon_eye", combination.Drops[0].RewardId);
            Assert.AreEqual(2500, combination.Drops[0].Weight);
            Assert.AreEqual(7500, combination.Drops[1].Weight);
        }
    }
}
