using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zwiększona szansa i mnożnik ilości przechodzą przez prawdziwe assety: PullConfigFactory, MaterialConfigFactory
    // i dalej do losowania. Pula wzorcowa: moneta 70 (ilość 5), cukierek 25 (ilość 1), rzadki barwnik 5 (ilość 1).
    public class RateUpFactoryTests
    {
        private readonly TestAssets assets = new TestAssets();

        private RewardDefinition coin;
        private RewardDefinition candy;
        private RewardDefinition dye;

        [SetUp]
        public void SetUp()
        {
            coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            candy = assets.Reward("reward_candy", Rarity.Uncommon, "Cukierek");
            dye = assets.Reward("reward_rare_dye", Rarity.Rare, "Rzadki barwnik");
        }

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private StatueDefinition NewStatue()
        {
            RewardPool pool = assets.Pool("Pula",
                assets.Entry(coin, 5, 70),
                assets.Entry(candy, 1, 25),
                assets.Entry(dye, 1, 5));
            return assets.Statue("statue_rateup", "Statua rate-up", pool);
        }

        // Statua z włączonym rate-upem: barwnik +100 % na poziom.
        private StatueDefinition NewBoostedStatue(int maxLevel = 10)
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, maxLevel, assets.Rule(dye, 100));
            return statue;
        }

        private static int[] Weights(PullConfig config)
        {
            var result = new int[config.Entries.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = config.Entries[i].Weight;
            return result;
        }

        private static int[] Amounts(PullConfig config)
        {
            var result = new int[config.Entries.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = config.Entries[i].Amount;
            return result;
        }

        // ------------------------------------------------------------------ PullConfigFactory

        [Test]
        public void FromStatue_WithoutModifiers_IsTheOldBehaviour()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A");

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            CollectionAssert.AreEqual(new[] { 5, 1, 1 }, Amounts(config));
            Assert.AreEqual(0, config.RateUps.Count);
            Assert.IsTrue(config.Modifiers.IsNone);
        }

        [Test]
        public void FromStatue_NoneModifiers_EqualTheTwoArgumentOverload()
        {
            StatueDefinition statue = NewBoostedStatue();

            PullConfig a = PullConfigFactory.FromStatue(statue, "A");
            PullConfig b = PullConfigFactory.FromStatue(statue, "A", PullModifiers.None);

            CollectionAssert.AreEqual(Weights(a), Weights(b));
            CollectionAssert.AreEqual(Amounts(a), Amounts(b));
        }

        [Test]
        public void FromStatue_NullModifiers_AreTreatedAsNone()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A", null);

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            Assert.IsTrue(config.Modifiers.IsNone);
        }

        [Test]
        public void FromStatue_OgnikLevel_BoostsTheRuleReward()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A", new PullModifiers(1));

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(config));
            CollectionAssert.AreEqual(new[] { 5, 1, 1 }, Amounts(config));
            Assert.AreEqual(1, config.Modifiers.OgnikLevel);
            Assert.AreEqual(1, config.RateUps.Count);
            Assert.AreEqual("reward_rare_dye", config.RateUps[0].RewardId);
            Assert.AreEqual("Rzadki barwnik", config.RateUps[0].RewardName);
            Assert.AreEqual(100, config.RateUps[0].BonusPercent);
        }

        [Test]
        public void FromStatue_HigherLevel_GivesHigherChance()
        {
            StatueDefinition statue = NewBoostedStatue();

            PullConfig levelOne = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(1));
            PullConfig levelThree = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(3));

            double one = PoolChances.ForNormalPull(levelOne)[2];
            double three = PoolChances.ForNormalPull(levelThree)[2];
            Assert.Greater(one, 5.0);
            Assert.Greater(three, one);
        }

        [Test]
        public void FromStatue_LevelZero_DoesNotBoost()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A", new PullModifiers(0));

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            Assert.AreEqual(0, config.RateUps.Count);
        }

        [Test]
        public void FromStatue_RateUpDisabled_IgnoresTheLevel()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, false, 10, assets.Rule(dye, 100));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(5));

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            Assert.AreEqual(0, config.RateUps.Count);
            Assert.AreEqual(5, config.Modifiers.OgnikLevel);
        }

        [Test]
        public void FromStatue_DefaultStatue_HasRateUpOff()
        {
            StatueDefinition statue = NewStatue();

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(9));

            Assert.IsFalse(statue.RateUp.enabled);
            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
        }

        [Test]
        public void FromStatue_LevelAboveMax_UsesMaxLevel()
        {
            StatueDefinition statue = NewBoostedStatue(2);

            PullConfig atMax = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(2));
            PullConfig above = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(9));

            CollectionAssert.AreEqual(new[] { 14, 5, 3 }, Weights(atMax));
            CollectionAssert.AreEqual(Weights(atMax), Weights(above));
            Assert.AreEqual(200, above.RateUps[0].BonusPercent);
            Assert.AreEqual(9, above.Modifiers.OgnikLevel);
        }

        [Test]
        public void FromStatue_RuleWithoutReward_ChangesNothing()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(null, 100));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(3));

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            Assert.AreEqual(0, config.RateUps.Count);
        }

        [Test]
        public void FromStatue_RuleForRewardNotInPool_ChangesNothing()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition stranger = assets.Reward("reward_obca", Rarity.Legendary, "Obca");
            assets.SetRateUp(statue, true, 10, assets.Rule(stranger, 100));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(3));

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            Assert.AreEqual(0, config.RateUps.Count);
        }

        [Test]
        public void FromStatue_ZeroPercentRule_ChangesNothing()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(dye, 0));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(3));

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
        }

        [Test]
        public void FromStatue_TwoRules_BoostBothRewards()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(candy, 20), assets.Rule(dye, 100));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(1));

            CollectionAssert.AreEqual(new[] { 7, 3, 1 }, Weights(config));
            Assert.AreEqual(2, config.RateUps.Count);
        }

        [Test]
        public void FromStatue_DuplicateRules_FirstWins()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, true, 10, assets.Rule(dye, 100), assets.Rule(dye, 900));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(1));

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(config));
        }

        [Test]
        public void FromStatue_RateUpAlsoWorksOnASeasonPool()
        {
            StatueDefinition statue = NewBoostedStatue();
            RewardPool seasonPool = assets.Pool("Pula pory",
                assets.Entry(coin, 3, 50),
                assets.Entry(dye, 1, 50));
            assets.SetSeasonSlot(statue, 0, "A", seasonPool);

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(1));

            // Wagi 50 / 50 * 2 = 100, czyli 5000 / 10000, dzielnik 5000.
            CollectionAssert.AreEqual(new[] { 1, 2 }, Weights(config));
        }

        [Test]
        public void FromStatue_RuleForRewardOutsideTheSeasonPool_ChangesNothingThere()
        {
            StatueDefinition statue = NewBoostedStatue();
            RewardPool seasonPool = assets.Pool("Pula pory",
                assets.Entry(coin, 3, 50),
                assets.Entry(candy, 1, 50));
            assets.SetSeasonSlot(statue, 0, "A", seasonPool);

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(4));

            CollectionAssert.AreEqual(new[] { 50, 50 }, Weights(config));
            Assert.AreEqual(0, config.RateUps.Count);
        }

        // ------------------------------------------------------------------ mnożnik ilości

        [Test]
        public void FromStatue_QuantityMultiplier_ScalesAmountsButNotWeights()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewStatue(), "A", new PullModifiers(0, 10));

            CollectionAssert.AreEqual(new[] { 50, 10, 10 }, Amounts(config));
            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            Assert.AreEqual(10, config.Modifiers.QuantityMultiplier);
            Assert.AreEqual(0, config.RateUps.Count);
        }

        [Test]
        public void FromStatue_LevelAndMultiplier_WorkTogether()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A", new PullModifiers(1, 10));

            CollectionAssert.AreEqual(new[] { 14, 5, 2 }, Weights(config));
            CollectionAssert.AreEqual(new[] { 50, 10, 10 }, Amounts(config));
        }

        [Test]
        public void FromStatue_MultiplierOnStatueWithRateUpOff_StillScalesAmounts()
        {
            StatueDefinition statue = NewStatue();
            assets.SetRateUp(statue, false, 10, assets.Rule(dye, 100));

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(3, 10));

            CollectionAssert.AreEqual(new[] { 70, 25, 5 }, Weights(config));
            CollectionAssert.AreEqual(new[] { 50, 10, 10 }, Amounts(config));
        }

        [Test]
        public void FromStatue_MultiplierClampsHugeAmounts()
        {
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 1000000000, 10));
            StatueDefinition statue = assets.Statue("statue_huge", "Statua", pool);

            PullConfig config = PullConfigFactory.FromStatue(statue, "A", new PullModifiers(0, 10));

            Assert.AreEqual(int.MaxValue, config.Entries[0].Amount);
        }

        // ------------------------------------------------------------------ MaterialConfigFactory

        private MaterialDefinition NewLuska(out RewardDefinition eye, out RewardDefinition bigCoin)
        {
            eye = assets.Reward("reward_dragon_eye", Rarity.Rare, "Oko smoka");
            bigCoin = assets.Reward("reward_coin_big", Rarity.Common, "Duża moneta");
            return assets.Material("material_luska_smoka", "Łuska Smoka", "Smok",
                assets.Drop(eye, 1, 3000), assets.Drop(bigCoin, 100, 7000));
        }

        [Test]
        public void MaterialFactory_Multiplier_ScalesDropAmountsButNotStrength()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, bigCoin;
            MaterialDefinition luska = NewLuska(out eye, out bigCoin);
            assets.SetMaterials(statue, new[] { luska }, 5, 1);

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue, new PullModifiers(0, 10));

            IReadOnlyList<PoolEntrySnapshot> drops = config.Materials[0].Drops;
            Assert.AreEqual(10, drops[0].Amount);
            Assert.AreEqual(1000, drops[1].Amount);
            Assert.AreEqual(3000, drops[0].Weight);
            Assert.AreEqual(7000, drops[1].Weight);
        }

        [Test]
        public void MaterialFactory_Multiplier_ScalesCombinationDrops()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, bigCoin;
            MaterialDefinition luska = NewLuska(out eye, out bigCoin);
            assets.SetMaterials(statue, new[] { luska }, 5, 1);
            assets.AddCombination(statue, new[] { luska }, assets.Drop(eye, 2, 100));

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue, new PullModifiers(0, 10));

            Assert.AreEqual(1, config.Combinations.Count);
            Assert.AreEqual(20, config.Combinations[0].Drops[0].Amount);
            Assert.AreEqual(100, config.Combinations[0].Drops[0].Weight);
        }

        [Test]
        public void MaterialFactory_OgnikLevel_DoesNotChangeMaterialDrops()
        {
            StatueDefinition statue = NewBoostedStatue();
            RewardDefinition eye, bigCoin;
            MaterialDefinition luska = NewLuska(out eye, out bigCoin);
            assets.SetMaterials(statue, new[] { luska }, 5, 1);

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue, new PullModifiers(5, 1));

            IReadOnlyList<PoolEntrySnapshot> drops = config.Materials[0].Drops;
            Assert.AreEqual(1, drops[0].Amount);
            Assert.AreEqual(100, drops[1].Amount);
            Assert.AreEqual(3000, drops[0].Weight);
            Assert.AreEqual(7000, drops[1].Weight);
        }

        [Test]
        public void MaterialFactory_NullOrNoneModifiers_MatchTheOneArgumentOverload()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition eye, bigCoin;
            MaterialDefinition luska = NewLuska(out eye, out bigCoin);
            assets.SetMaterials(statue, new[] { luska }, 5, 1);

            MaterialConfig plain = MaterialConfigFactory.FromStatue(statue);
            MaterialConfig withNull = MaterialConfigFactory.FromStatue(statue, null);
            MaterialConfig withNone = MaterialConfigFactory.FromStatue(statue, PullModifiers.None);

            Assert.AreEqual(plain.Materials[0].Drops[1].Amount, withNull.Materials[0].Drops[1].Amount);
            Assert.AreEqual(plain.Materials[0].Drops[1].Amount, withNone.Materials[0].Drops[1].Amount);
            Assert.AreEqual(100, plain.Materials[0].Drops[1].Amount);
        }

        // ------------------------------------------------------------------ prosto do losowania

        [Test]
        public void Pull_UsesBoostedWeights_RollTwentyIsValidAndGivesTheDye()
        {
            // Po podbiciu suma wag to 21. Przed podbiciem rzut 20 byłby poza zakresem (suma 20) i rzuciłby wyjątek.
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A", new PullModifiers(1));
            PlayerState state = TestData.Funded(10);

            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom(20));

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual("reward_rare_dye", result.Outcomes[0].RewardId);
            Assert.AreEqual(1, state.GetAmount("reward_rare_dye"));
        }

        [Test]
        public void Pull_Multiplier_ShowsInOutcomeAndInventory()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewStatue(), "A", new PullModifiers(0, 10));
            PlayerState state = TestData.Funded(10);

            PullResult result = PullEngine.Pull(state, config, 1, new ScriptedRandom(0));

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual("reward_coin", result.Outcomes[0].RewardId);
            Assert.AreEqual(50, result.Outcomes[0].Amount);
            Assert.AreEqual(50, state.GetAmount("reward_coin"));
        }

        [Test]
        public void Pull_Multiplier_DoesNotChangeTheCost()
        {
            PullConfig plain = PullConfigFactory.FromStatue(NewStatue(), "A");
            PullConfig scaled = PullConfigFactory.FromStatue(NewStatue(), "A", new PullModifiers(0, 10));

            Assert.AreEqual(plain.CostPerPull, scaled.CostPerPull);
            Assert.AreEqual(plain.MultiPullCost, scaled.MultiPullCost);
        }

        [Test]
        public void Pull_TenAtOnce_WithMultiplier_GivesTenTimesTheSingles()
        {
            PullConfig config = PullConfigFactory.FromStatue(NewStatue(), "A", new PullModifiers(0, 10));
            PlayerState state = TestData.Funded(100);

            PullResult result = PullEngine.Pull(state, config, 10, new ScriptedRandom());

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(10, result.Outcomes.Count);
            Assert.AreEqual(500, state.GetAmount("reward_coin"));
            Assert.AreEqual(10, result.TokensSpent);
        }

        [Test]
        public void Pull_LevelOne_ReallyRaisesTheDyeFrequency()
        {
            // Bez podbicia barwnik pada w 5 % losowań (około 1000 z 20000), po podbiciu w 2/21 (około 1905).
            PullConfig config = PullConfigFactory.FromStatue(NewBoostedStatue(), "A", new PullModifiers(1));
            PlayerState state = TestData.Funded(20000);
            var rng = new SplitMix64Random(2024);

            int dyes = 0;
            for (int i = 0; i < 20000; i++)
            {
                PullResult result = PullEngine.Pull(state, config, 1, rng);
                Assert.IsTrue(result.Success, result.ErrorMessage);
                if (result.Outcomes[0].RewardId == "reward_rare_dye")
                    dyes++;
            }

            Assert.AreEqual(1905, dyes, 250);
        }
    }
}
