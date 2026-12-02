using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Logika kreatora „Nowa statua”: identyfikatory oraz wypełnianie statuy, jej puli i waluty.
    public class StatueBuilderTests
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

        private T Make<T>() where T : ScriptableObject
        {
            T item = ScriptableObject.CreateInstance<T>();
            created.Add(item);
            return item;
        }

        // --- Identyfikatory ---

        [Test]
        public void UniqueId_AppendsSuffixCaseInsensitive()
        {
            string id = StatueBuilder.UniqueId("statua_ognika", new[] { "Statua_Ognika", "statua_ognika_2" });

            Assert.AreEqual("statua_ognika_3", id);
        }

        [Test]
        public void UniqueId_EmptyFallsBackToStatua()
        {
            Assert.AreEqual("statua", StatueBuilder.UniqueId(string.Empty, new string[0]));
            Assert.AreEqual("statua", StatueBuilder.UniqueId("   ", null));
            Assert.AreEqual("statua_2", StatueBuilder.UniqueId(null, new[] { "statua" }));
        }

        [Test]
        public void UniqueCurrencyId_AvoidsDuplicates()
        {
            Assert.AreEqual("krysztaly", StatueBuilder.UniqueCurrencyId("krysztaly", new string[0]));
            Assert.AreEqual("krysztaly_2", StatueBuilder.UniqueCurrencyId("krysztaly", new[] { "krysztaly" }));
            Assert.AreEqual("waluta", StatueBuilder.UniqueCurrencyId(string.Empty, new string[0]));
        }

        // --- Statua ---

        [Test]
        public void FillStatue_SetsFieldsAndAssignsPool()
        {
            var statue = Make<StatueDefinition>();
            var pool = Make<RewardPool>();
            var currency = Make<CurrencyDefinition>();
            var settings = new StatueSettings
            {
                Id = "statua_x",
                DisplayName = "Statua X",
                Currency = currency,
                CostPerPull = 3,
                MultiPullCount = 5
            };

            StatueBuilder.FillStatue(statue, settings, pool);

            Assert.AreEqual("statua_x", statue.Id);
            Assert.AreEqual("Statua X", statue.DisplayName);
            Assert.AreSame(currency, statue.Currency);
            Assert.AreEqual(3, statue.TokenCostPerPull);
            Assert.AreEqual(5, statue.MultiPullCount);
            Assert.AreSame(pool, statue.BasePool);
        }

        [Test]
        public void FillStatue_ClampsCostAndMultiPull()
        {
            var statue = Make<StatueDefinition>();

            StatueBuilder.FillStatue(statue, new StatueSettings { Id = "s", DisplayName = "S", CostPerPull = 0, MultiPullCount = 1 }, null);

            Assert.AreEqual(1, statue.TokenCostPerPull);
            Assert.AreEqual(2, statue.MultiPullCount);
            Assert.IsNull(statue.BasePool);
            Assert.AreEqual(string.Empty, statue.CurrencyId);
        }

        [Test]
        public void FillStatue_NewStatueHasNoBanners()
        {
            var statue = Make<StatueDefinition>();

            StatueBuilder.FillStatue(statue, new StatueSettings { Id = "s", DisplayName = "S" }, null);

            Assert.AreEqual(0, statue.Banners.Count);
        }

        // --- Pula ---

        [Test]
        public void FillStatuePool_Empty()
        {
            var pool = Make<RewardPool>();

            StatueBuilder.FillStatuePool(pool, "Pula X", null);

            Assert.AreEqual("Pula X", pool.DisplayName);
            Assert.AreEqual(0, pool.Entries.Count);
        }

        [Test]
        public void FillStatuePool_CopyKeepsEntriesAndGuaranteeFields()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardDefinition gem = assets.Reward("gem", Rarity.Legendary, "Klejnot");
            RewardPool source = assets.Pool("Źródło", assets.Entry(coin, 3, 70), assets.Entry(gem, 1, 5));
            var so = new UnityEditor.SerializedObject(source);
            UnityEditor.SerializedProperty second = so.FindProperty("entries").GetArrayElementAtIndex(1);
            second.FindPropertyRelative("customGuaranteeWeight").boolValue = true;
            second.FindPropertyRelative("guaranteeWeight").intValue = 40;
            so.ApplyModifiedPropertiesWithoutUndo();
            var target = Make<RewardPool>();

            StatueBuilder.FillStatuePool(target, "Kopia", source);

            Assert.AreEqual(2, target.Entries.Count);
            Assert.AreSame(coin, target.Entries[0].reward);
            Assert.AreEqual(3, target.Entries[0].amount);
            Assert.AreEqual(70, target.Entries[0].weight);
            Assert.IsTrue(target.Entries[1].customGuaranteeWeight);
            Assert.AreEqual(40, target.Entries[1].guaranteeWeight);
            Assert.AreEqual(2, source.Entries.Count, "źródło nie może się zmienić");
        }

        [Test]
        public void FillStatuePool_SecondCallReplaces()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardPool source = assets.Pool("Źródło", assets.Entry(coin, 1, 1));
            var target = Make<RewardPool>();

            StatueBuilder.FillStatuePool(target, "Kopia", source);
            StatueBuilder.FillStatuePool(target, "Kopia", source);

            Assert.AreEqual(1, target.Entries.Count);
        }

        // --- Waluta ---

        [Test]
        public void FillCurrency_SetsIdAndStartingAmount()
        {
            var currency = Make<CurrencyDefinition>();

            BannerBuilder.FillCurrency(currency, "kryształ", "kryształy", "kryształów", null, "krysztaly", 25);

            Assert.AreEqual("krysztaly", currency.Id);
            Assert.AreEqual(25, currency.StartingAmount);
            Assert.AreEqual("kryształów", currency.Names.Many);
        }

        [Test]
        public void FillCurrency_OldOverloadKeepsIdUntouched()
        {
            var currency = Make<CurrencyDefinition>();

            BannerBuilder.FillCurrency(currency, "moneta", "monety", "monet", null);

            Assert.AreEqual(string.Empty, currency.Id);
            Assert.AreEqual(0, currency.StartingAmount);
        }
    }
}
