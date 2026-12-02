using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Własne szanse w próbie gwarantowanej: przeliczanie wpisanego procentu, waga gwarancji we wpisie,
    // szanse w oknie i losowanie. Bez własnej wagi wszystko działa jak dotąd (proporcjonalnie do zwykłych wag).
    public class GuaranteeWeightTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object item in created)
            {
                if (item != null)
                    UnityEngine.Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        private static int Sum(int[] values)
        {
            int total = 0;
            foreach (int value in values)
                total += value;
            return total;
        }

        // --- GuaranteeWeightMath.SetPercent ---

        [Test]
        public void SetPercent_SingleReward_IsAlwaysAllOfTheChance()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 5 }, 0, 30.0);

            Assert.AreEqual(new[] { GuaranteeWeightMath.Scale }, result);
        }

        [Test]
        public void SetPercent_TwoRewards_EditedGetsTypedPercent_OtherGetsTheRest()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 50, 50 }, 0, 30.0);

            Assert.AreEqual(new[] { 3000, 7000 }, result);
        }

        [Test]
        public void SetPercent_OtherRewards_KeepTheirProportion()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 50, 30, 20 }, 0, 20.0);

            Assert.AreEqual(new[] { 2000, 4800, 3200 }, result);
        }

        [Test]
        public void SetPercent_KeepsTwoDecimalPlaces()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 1, 1, 1 }, 0, 12.34);

            Assert.AreEqual(1234, result[0]);
            Assert.AreEqual(GuaranteeWeightMath.Scale, Sum(result));
        }

        [Test]
        public void SetPercent_SumIsAlwaysExactlyScale()
        {
            int[][] cases =
            {
                new[] { 1, 1, 1 },
                new[] { 7, 11, 13, 17 },
                new[] { 1, 2 },
                new[] { 999, 1, 5 }
            };

            foreach (int[] weights in cases)
            {
                for (int edited = 0; edited < weights.Length; edited++)
                {
                    for (double percent = 0.0; percent <= 100.0; percent += 0.37)
                    {
                        int[] result = GuaranteeWeightMath.SetPercent(weights, edited, percent);
                        Assert.AreEqual(GuaranteeWeightMath.Scale, Sum(result),
                            "wagi " + weights.Length + ", wpis " + edited + ", " + percent + " %");
                    }
                }
            }
        }

        [Test]
        public void SetPercent_HundredPercent_ZeroesTheOthers()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 50, 30, 20 }, 1, 100.0);

            Assert.AreEqual(new[] { 0, 10000, 0 }, result);
        }

        [Test]
        public void SetPercent_ZeroPercent_OthersShareEverything()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 50, 30, 20 }, 0, 0.0);

            Assert.AreEqual(new[] { 0, 6000, 4000 }, result);
        }

        [Test]
        public void SetPercent_OthersAllZero_SplitTheRestEvenly()
        {
            int[] even = GuaranteeWeightMath.SetPercent(new[] { 100, 0, 0 }, 0, 40.0);
            int[] odd = GuaranteeWeightMath.SetPercent(new[] { 100, 0, 0 }, 0, 10.01);

            Assert.AreEqual(new[] { 4000, 3000, 3000 }, even);
            Assert.AreEqual(new[] { 1001, 4500, 4499 }, odd);
        }

        [Test]
        public void SetPercent_RewardWithZeroWeight_StaysAtZero()
        {
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 50, 0, 50 }, 0, 40.0);

            Assert.AreEqual(new[] { 4000, 0, 6000 }, result);
        }

        [Test]
        public void SetPercent_LeftoverUnit_GoesToTheLargestFraction()
        {
            // Pozostałe 10,00 % dzielą się 2 : 1, czyli 666,67 i 333,33 setnych procenta.
            int[] result = GuaranteeWeightMath.SetPercent(new[] { 10, 2, 1 }, 0, 90.0);

            Assert.AreEqual(new[] { 9000, 667, 333 }, result);
        }

        [Test]
        public void SetPercent_OutOfRangeInput_IsClamped()
        {
            Assert.AreEqual(10000, GuaranteeWeightMath.SetPercent(new[] { 1, 1 }, 0, 150.0)[0]);
            Assert.AreEqual(0, GuaranteeWeightMath.SetPercent(new[] { 1, 1 }, 0, -5.0)[0]);
            Assert.AreEqual(0, GuaranteeWeightMath.SetPercent(new[] { 1, 1 }, 0, double.NaN)[0]);
        }

        [Test]
        public void SetPercent_RejectsBadArguments()
        {
            Assert.Throws<System.ArgumentNullException>(() => GuaranteeWeightMath.SetPercent(null, 0, 10.0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GuaranteeWeightMath.SetPercent(new[] { 1, 1 }, 2, 10.0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GuaranteeWeightMath.SetPercent(new[] { 1, 1 }, -1, 10.0));
        }

        // --- GuaranteeWeightMath.ToWeight (niezależny suwak 0–100 → waga w setnych procenta) ---

        [Test]
        public void ToWeight_ConvertsPercentToHundredths()
        {
            Assert.AreEqual(0, GuaranteeWeightMath.ToWeight(0.0));
            Assert.AreEqual(3050, GuaranteeWeightMath.ToWeight(30.5));
            Assert.AreEqual(6410, GuaranteeWeightMath.ToWeight(64.1));
            Assert.AreEqual(10000, GuaranteeWeightMath.ToWeight(100.0));
        }

        [Test]
        public void ToWeight_RoundsToTwoDecimals()
        {
            Assert.AreEqual(3333, GuaranteeWeightMath.ToWeight(33.333));
            Assert.AreEqual(3334, GuaranteeWeightMath.ToWeight(33.336));
        }

        [Test]
        public void ToWeight_ClampsAndTreatsNaNAsZero()
        {
            Assert.AreEqual(0, GuaranteeWeightMath.ToWeight(-5.0));
            Assert.AreEqual(10000, GuaranteeWeightMath.ToWeight(250.0));
            Assert.AreEqual(0, GuaranteeWeightMath.ToWeight(double.NaN));
        }

        [Test]
        public void IndependentWeights_ChangingOneDoesNotChangeTheOther()
        {
            // Suwak jednej nagrody ustawiony na 0, drugi zostaje 35,90: tylko szansa (stosunek) się zmienia, nie wartość suwaka.
            var rare = TestData.Entry("rare_a", Rarity.Rare, 1, 5, 0);
            var legendary = TestData.Entry("leg_b", Rarity.Legendary, 1, 3, GuaranteeWeightMath.ToWeight(35.9));
            Assert.AreEqual(0, rare.GuaranteeWeight);
            Assert.AreEqual(3590, legendary.GuaranteeWeight);
            Assert.AreEqual(0, rare.EffectiveGuaranteeWeight);
            Assert.AreEqual(3590, legendary.EffectiveGuaranteeWeight);
        }

        // --- PoolEntrySnapshot i reguła gwarancji ---

        [Test]
        public void Snapshot_WithoutCustomWeight_UsesNormalWeight()
        {
            PoolEntrySnapshot entry = TestData.Entry("reward_rare", Rarity.Rare, 1, 7);

            Assert.IsFalse(entry.HasCustomGuaranteeWeight);
            Assert.AreEqual(-1, entry.GuaranteeWeight);
            Assert.AreEqual(7, entry.EffectiveGuaranteeWeight);
        }

        [Test]
        public void Snapshot_NegativeNormalWeight_CountsAsZeroInGuarantee()
        {
            PoolEntrySnapshot entry = TestData.Entry("reward_rare", Rarity.Rare, 1, -3);

            Assert.AreEqual(0, entry.EffectiveGuaranteeWeight);
        }

        [Test]
        public void Snapshot_CustomWeight_OverridesNormalWeight_EvenWhenZero()
        {
            PoolEntrySnapshot custom = TestData.Entry("reward_rare", Rarity.Rare, 1, 7, 30);
            PoolEntrySnapshot zero = TestData.Entry("reward_rare", Rarity.Rare, 1, 7, 0);

            Assert.IsTrue(custom.HasCustomGuaranteeWeight);
            Assert.AreEqual(30, custom.EffectiveGuaranteeWeight);
            Assert.IsTrue(zero.HasCustomGuaranteeWeight);
            Assert.AreEqual(0, zero.EffectiveGuaranteeWeight);
        }

        [Test]
        public void Snapshot_NegativeCustomArgument_MeansNoCustomWeight()
        {
            PoolEntrySnapshot entry = TestData.Entry("reward_rare", Rarity.Rare, 1, 7, -5);

            Assert.IsFalse(entry.HasCustomGuaranteeWeight);
            Assert.AreEqual(-1, entry.GuaranteeWeight);
        }

        [Test]
        public void IsEligible_UsesGuaranteeWeight_AndStillRequiresRarity()
        {
            var rule = new GuaranteeRule(true, 20, Rarity.Rare);

            Assert.IsFalse(rule.IsEligible(TestData.Entry("a", Rarity.Rare, 1, 5, 0)), "rzadka, ale waga gwarancji 0");
            Assert.IsTrue(rule.IsEligible(TestData.Entry("b", Rarity.Rare, 1, 0, 3)), "zwykła waga 0, ale gwarancja > 0");
            Assert.IsFalse(rule.IsEligible(TestData.Entry("c", Rarity.Common, 1, 5, 10)), "za niska rzadkość");
            Assert.IsTrue(rule.IsEligible(TestData.Entry("d", Rarity.Legendary, 1, 5)), "bez własnej wagi: jak dotąd");
        }

        // --- Szanse w oknie ---

        private static PullConfig TwoRaresConfig(int customA, int customB)
        {
            return TestData.Make("statue_g", new GuaranteeRule(true, 2, Rarity.Rare),
                TestData.Entry("reward_common", Rarity.Common, 1, 70),
                TestData.Entry("reward_rare_a", Rarity.Rare, 1, 5, customA),
                TestData.Entry("reward_rare_b", Rarity.Rare, 1, 5, customB));
        }

        [Test]
        public void Chances_GuaranteedPull_UsesCustomWeights_NormalPullDoesNot()
        {
            PullConfig config = TwoRaresConfig(30, 70);

            double[] guaranteed = PoolChances.ForGuaranteedPull(config);
            double[] normal = PoolChances.ForNormalPull(config);

            Assert.AreEqual(0.0, guaranteed[0], 1e-9);
            Assert.AreEqual(30.0, guaranteed[1], 1e-9);
            Assert.AreEqual(70.0, guaranteed[2], 1e-9);
            Assert.AreEqual(87.5, normal[0], 1e-9);
            Assert.AreEqual(6.25, normal[1], 1e-9);
            Assert.AreEqual(6.25, normal[2], 1e-9);
        }

        [Test]
        public void Chances_WithoutCustomWeights_GuaranteeStaysProportionalToNormalWeights()
        {
            PullConfig config = TestData.Make("statue_g", new GuaranteeRule(true, 2, Rarity.Rare),
                TestData.Entry("reward_common", Rarity.Common, 1, 70),
                TestData.Entry("reward_rare_a", Rarity.Rare, 1, 5),
                TestData.Entry("reward_rare_b", Rarity.Rare, 1, 15));

            double[] guaranteed = PoolChances.ForGuaranteedPull(config);

            Assert.AreEqual(25.0, guaranteed[1], 1e-9);
            Assert.AreEqual(75.0, guaranteed[2], 1e-9);
        }

        [Test]
        public void View_ShowsCustomGuaranteePercent_AndUsesItWhenGuaranteeIsActive()
        {
            PullConfig config = TwoRaresConfig(30, 70);
            PlayerState state = TestData.Funded(10);
            state.SetMisses("statue_g", 1);

            StatueView view = StatueView.Create(state, config);

            Assert.IsTrue(view.NextPullGuaranteed);
            Assert.AreEqual(30.0, view.Rows[1].GuaranteedPercent, 1e-9);
            Assert.AreEqual(30.0, view.Rows[1].CurrentPercent, 1e-9);
            Assert.AreEqual(70.0, view.Rows[2].CurrentPercent, 1e-9);
            Assert.AreEqual(0.0, view.Rows[0].CurrentPercent, 1e-9);
        }

        // --- Losowanie ---

        [Test]
        public void Engine_GuaranteedPull_PicksAccordingToCustomWeights()
        {
            // Wagi gwarancji 1 : 3. Rzut 3 daje drugą rzadką nagrodę. Bez własnych wag (5 : 5, po skróceniu 1 : 1)
            // rzut 3 byłby poza zakresem i ScriptedRandom by go odrzucił.
            PullConfig config = TwoRaresConfig(1, 3);
            PlayerState state = TestData.Funded(10);
            var rng = new ScriptedRandom(0, 3);

            PullEngine.Pull(state, config, 1, rng);
            PullResult second = PullEngine.Pull(state, config, 1, rng);

            Assert.IsTrue(second.Success);
            Assert.IsTrue(second.Outcomes[0].Guaranteed);
            Assert.AreEqual("reward_rare_b", second.Outcomes[0].RewardId);
        }

        [Test]
        public void Engine_GuaranteedPull_LowRoll_PicksFirstRare()
        {
            PullConfig config = TwoRaresConfig(1, 3);
            PlayerState state = TestData.Funded(10);
            var rng = new ScriptedRandom(0, 0);

            PullEngine.Pull(state, config, 1, rng);
            PullResult second = PullEngine.Pull(state, config, 1, rng);

            Assert.AreEqual("reward_rare_a", second.Outcomes[0].RewardId);
        }

        [Test]
        public void Engine_NormalPull_IgnoresCustomGuaranteeWeights()
        {
            // Zwykła próba liczy się ze zwykłych wag: 70 : 5 : 5 po skróceniu daje 14 : 1 : 1 (razem 16).
            // Rzut 15 trafia drugą rzadką nagrodę. Gdyby użyto wag gwarancji (70 : 1 : 3), ten rzut wybrałby monetę.
            PullConfig config = TwoRaresConfig(1, 3);
            PlayerState state = TestData.Funded(10);
            var rng = new ScriptedRandom(15);

            PullResult result = PullEngine.Pull(state, config, 1, rng);

            Assert.IsFalse(result.Outcomes[0].Guaranteed);
            Assert.AreEqual("reward_rare_b", result.Outcomes[0].RewardId);
        }

        [Test]
        public void Engine_RewardWithZeroNormalWeight_CanStillComeFromGuarantee()
        {
            PullConfig config = TestData.Make("statue_g", new GuaranteeRule(true, 2, Rarity.Rare),
                TestData.Entry("reward_common", Rarity.Common, 1, 100),
                TestData.Entry("reward_pity_only", Rarity.Rare, 1, 0, 5));
            PlayerState state = TestData.Funded(10);
            var rng = new ScriptedRandom(0, 0);

            PullResult first = PullEngine.Pull(state, config, 1, rng);
            PullResult second = PullEngine.Pull(state, config, 1, rng);

            Assert.AreEqual("reward_common", first.Outcomes[0].RewardId);
            Assert.IsTrue(second.Outcomes[0].Guaranteed);
            Assert.AreEqual("reward_pity_only", second.Outcomes[0].RewardId);
        }

        [Test]
        public void Engine_AllGuaranteeWeightsZero_IsRejectedAndNothingChanges()
        {
            PullConfig config = TwoRaresConfig(0, 0);
            PlayerState state = TestData.Funded(10);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            var issues = PoolValidator.Validate(config);
            PullResult result = PullEngine.Pull(state, config, 1, rng);

            Assert.IsTrue(TestData.Has(issues, IssueCode.GuaranteeWithoutEligibleReward, IssueSeverity.Error));
            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.InvalidPool, result.Error);
            Assert.AreEqual(0, rng.Calls);
            TestData.AssertSameState(before, state);
        }

        // --- Zamiana prawdziwych obiektów na migawkę ---

        [Test]
        public void Factory_CopiesCustomGuaranteeWeight_OnlyWhenTheBoxIsChecked()
        {
            RewardDefinition common = MakeReward("reward_common", Rarity.Common);
            RewardDefinition rare = MakeReward("reward_rare", Rarity.Rare);

            var pool = ScriptableObject.CreateInstance<RewardPool>();
            created.Add(pool);
            var poolSerialized = new SerializedObject(pool);
            SerializedProperty entries = poolSerialized.FindProperty("entries");
            entries.arraySize = 2;
            SetEntry(entries.GetArrayElementAtIndex(0), common, 1, 100, false, 77);
            SetEntry(entries.GetArrayElementAtIndex(1), rare, 1, 5, true, 40);
            poolSerialized.ApplyModifiedPropertiesWithoutUndo();

            var statue = ScriptableObject.CreateInstance<StatueDefinition>();
            created.Add(statue);
            statue.EnsureSeasonSlots();
            var statueSerialized = new SerializedObject(statue);
            statueSerialized.FindProperty("id").stringValue = "statue_x";
            statueSerialized.FindProperty("basePool").objectReferenceValue = pool;
            statueSerialized.ApplyModifiedPropertiesWithoutUndo();

            PullConfig config = PullConfigFactory.FromStatue(statue, null);

            Assert.IsFalse(config.Entries[0].HasCustomGuaranteeWeight, "pole odznaczone: wartość 77 jest ignorowana");
            Assert.AreEqual(-1, config.Entries[0].GuaranteeWeight);
            Assert.IsTrue(config.Entries[1].HasCustomGuaranteeWeight);
            Assert.AreEqual(40, config.Entries[1].GuaranteeWeight);
        }

        [Test]
        public void NewPoolEntry_StartsWithoutCustomGuaranteeWeight()
        {
            var entry = new PoolEntry();

            Assert.IsFalse(entry.customGuaranteeWeight);
        }

        private RewardDefinition MakeReward(string id, Rarity rarity)
        {
            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            created.Add(reward);

            var serialized = new SerializedObject(reward);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("displayName").stringValue = "Nazwa " + id;
            serialized.FindProperty("rarity").enumValueIndex = (int)rarity;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return reward;
        }

        private static void SetEntry(SerializedProperty entry, RewardDefinition reward, int amount, int weight,
            bool custom, int guaranteeWeight)
        {
            entry.FindPropertyRelative("reward").objectReferenceValue = reward;
            entry.FindPropertyRelative("amount").intValue = amount;
            entry.FindPropertyRelative("weight").intValue = weight;
            entry.FindPropertyRelative("customGuaranteeWeight").boolValue = custom;
            entry.FindPropertyRelative("guaranteeWeight").intValue = guaranteeWeight;
        }
    }
}
