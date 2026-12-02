using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Losowanie płaci z salda waluty statuy. Każda waluta ma osobne saldo, a każda statua własną cenę.
    public class CurrencyPullTests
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

        private static PullConfig Config(string statueId, int cost, CurrencyName currency, string currencyId)
        {
            return new PullConfig(statueId, "Statua", "Pula", "A", cost, 10, GuaranteeRule.Off,
                new[] { TestData.Coin(), TestData.Candy(), TestData.Dye() }, currency: currency, currencyId: currencyId);
        }

        private static CurrencyName Crystals()
        {
            return new CurrencyName("kryształ", "kryształy", "kryształów");
        }

        private static CurrencyName Coins()
        {
            return new CurrencyName("moneta", "monety", "monet");
        }

        private CurrencyDefinition NewCurrency(string id, string one, string few, string many)
        {
            var currency = ScriptableObject.CreateInstance<CurrencyDefinition>();
            created.Add(currency);
            BannerBuilder.FillCurrency(currency, one, few, many, null);
            var so = new SerializedObject(currency);
            so.FindProperty("id").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            return currency;
        }

        [Test]
        public void Pull_PaysFromStatueCurrencyBalance()
        {
            var state = new PlayerState { tokens = 50 };
            state.AddBalance("krysztaly", 10);
            state.AddBalance("monety", 30);

            PullResult result = PullEngine.Pull(state, Config("a", 2, Crystals(), "krysztaly"), 3, new SplitMix64Random(1));

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(6, result.TokensSpent);
            Assert.AreEqual(4, result.TokensLeft);
            Assert.AreEqual(4, state.GetBalance("krysztaly"));
            Assert.AreEqual(30, state.GetBalance("monety"));
            Assert.AreEqual(50, state.tokens);
        }

        [Test]
        public void SameCurrency_DifferentPrices_ShareOneBalance()
        {
            var state = new PlayerState();
            state.AddBalance("monety", 20);

            PullResult cheap = PullEngine.Pull(state, Config("a", 1, Coins(), "monety"), 1, new SplitMix64Random(2));
            PullResult dear = PullEngine.Pull(state, Config("b", 5, Coins(), "monety"), 1, new SplitMix64Random(3));

            Assert.IsTrue(cheap.Success && dear.Success);
            Assert.AreEqual(14, state.GetBalance("monety"));
        }

        [Test]
        public void NotEnoughOfCurrency_FailsWithManyFormAndNoStateChange()
        {
            var state = new PlayerState { tokens = 1000 };
            state.AddBalance("krysztaly", 1);
            PlayerState before = state.Clone();

            PullResult result = PullEngine.Pull(state, Config("a", 2, Crystals(), "krysztaly"), 1, new SplitMix64Random(4));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(PullError.NotEnoughTokens, result.Error);
            StringAssert.Contains("Za mało kryształów", result.ErrorMessage);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void DefaultCurrency_StillUsesTokensField()
        {
            var state = new PlayerState { tokens = 5 };
            state.AddBalance("krysztaly", 99);

            PullResult result = PullEngine.Pull(state, Config("a", 1, null, string.Empty), 2, new SplitMix64Random(5));

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.AreEqual(3, state.tokens);
            Assert.AreEqual(99, state.GetBalance("krysztaly"));
        }

        [Test]
        public void StatueView_ShowsBalanceOfStatueCurrency()
        {
            var state = new PlayerState { tokens = 100 };
            state.AddBalance("krysztaly", 3);

            StatueView view = StatueView.Create(state, Config("a", 2, Crystals(), "krysztaly"));

            Assert.AreEqual(3, view.Tokens);
            Assert.IsTrue(view.CanPullSingle);
            Assert.IsFalse(view.CanPullMulti);
            StringAssert.Contains("Za mało kryształów", view.MultiBlockedReason);
        }

        [Test]
        public void PullConfig_CurrencyIdDefaultsToEmpty()
        {
            Assert.AreEqual(string.Empty, TestData.Standard().CurrencyId);
        }

        [Test]
        public void Factory_PassesCurrencyId()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 1, 1));
            StatueDefinition statue = assets.Statue("statue_x", "Statua", pool);
            Assert.AreEqual(string.Empty, PullConfigFactory.FromStatue(statue, "A").CurrencyId);

            CurrencyDefinition crystals = NewCurrency("krysztaly", "kryształ", "kryształy", "kryształów");
            var so = new SerializedObject(statue);
            so.FindProperty("currency").objectReferenceValue = crystals;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual("krysztaly", statue.CurrencyId);
            Assert.AreEqual("krysztaly", PullConfigFactory.FromStatue(statue, "A").CurrencyId);
        }

        [Test]
        public void CurrencyDefinition_IdAndStartingAmountDefaults()
        {
            var currency = ScriptableObject.CreateInstance<CurrencyDefinition>();
            created.Add(currency);

            Assert.AreEqual(string.Empty, currency.Id);
            Assert.AreEqual(0, currency.StartingAmount);
        }
    }
}
