using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Osobne salda walut w PlayerState (kryształy, monety, ...). Pusty identyfikator waluty to żetony (pole tokens).
    public class CurrencyBalanceTests
    {
        [Test]
        public void Tokens_UseLegacyField()
        {
            var state = new PlayerState { tokens = 7 };

            Assert.AreEqual(7, state.GetBalance(string.Empty));
            Assert.AreEqual(7, state.GetBalance(null));

            state.AddBalance(string.Empty, 3);

            Assert.AreEqual(10, state.tokens);
            Assert.AreEqual(0, state.currencyBalances.Count);
        }

        [Test]
        public void TwoCurrencies_AreIndependent()
        {
            var state = new PlayerState();

            state.AddBalance("krysztaly", 5);
            state.AddBalance("monety", 20);
            state.AddBalance("krysztaly", 2);

            Assert.AreEqual(7, state.GetBalance("krysztaly"));
            Assert.AreEqual(20, state.GetBalance("monety"));
            Assert.AreEqual(0, state.tokens);
            Assert.AreEqual(0, state.GetBalance("nieznana"));
        }

        [Test]
        public void AddBalance_ClampsAtZeroAndMax()
        {
            var state = new PlayerState();
            state.AddBalance("krysztaly", 5);

            state.AddBalance("krysztaly", -100);
            Assert.AreEqual(0, state.GetBalance("krysztaly"));

            state.AddBalance("krysztaly", int.MaxValue);
            state.AddBalance("krysztaly", int.MaxValue);
            Assert.AreEqual(int.MaxValue, state.GetBalance("krysztaly"));
        }

        [Test]
        public void TrySpend_FailsWithoutChange()
        {
            var state = new PlayerState();
            state.AddBalance("krysztaly", 4);

            Assert.IsFalse(state.TrySpend("krysztaly", 5));
            Assert.IsFalse(state.TrySpend("krysztaly", -1));
            Assert.AreEqual(4, state.GetBalance("krysztaly"));

            Assert.IsTrue(state.TrySpend("krysztaly", 4));
            Assert.AreEqual(0, state.GetBalance("krysztaly"));
        }

        [Test]
        public void TrySpend_TokensUseLegacyField()
        {
            var state = new PlayerState { tokens = 3 };

            Assert.IsTrue(state.TrySpend(string.Empty, 2));
            Assert.AreEqual(1, state.tokens);
            Assert.IsFalse(state.TrySpend(string.Empty, 2));
            Assert.AreEqual(1, state.tokens);
        }

        [Test]
        public void Sanitize_MergesDuplicatesAndDropsEmptyIds()
        {
            var state = new PlayerState();
            state.currencyBalances.Add(new CurrencyBalanceEntry { currencyId = "monety", amount = 5 });
            state.currencyBalances.Add(new CurrencyBalanceEntry { currencyId = "monety", amount = 6 });
            state.currencyBalances.Add(new CurrencyBalanceEntry { currencyId = string.Empty, amount = 9 });
            state.currencyBalances.Add(new CurrencyBalanceEntry { currencyId = null, amount = 9 });
            state.currencyBalances.Add(null);
            state.currencyBalances.Add(new CurrencyBalanceEntry { currencyId = "krysztaly", amount = -4 });

            state.Sanitize();

            Assert.AreEqual(11, state.GetBalance("monety"));
            Assert.AreEqual(0, state.GetBalance("krysztaly"));
            Assert.AreEqual(0, state.tokens);
        }

        [Test]
        public void Sanitize_NullListBecomesEmpty()
        {
            var state = new PlayerState { currencyBalances = null };

            state.Sanitize();

            Assert.IsNotNull(state.currencyBalances);
            Assert.AreEqual(0, state.currencyBalances.Count);
        }

        [Test]
        public void CopyFrom_IsDeep()
        {
            var original = new PlayerState();
            original.AddBalance("monety", 8);

            PlayerState copy = original.Clone();
            copy.AddBalance("monety", 2);

            Assert.AreEqual(8, original.GetBalance("monety"));
            Assert.AreEqual(10, copy.GetBalance("monety"));
        }

        [Test]
        public void OldSaveWithoutList_Loads()
        {
            PlayerState loaded = JsonUtility.FromJson<PlayerState>("{\"tokens\":7,\"totalPulls\":3}");
            loaded.Sanitize();

            Assert.AreEqual(7, loaded.tokens);
            Assert.AreEqual(0, loaded.GetBalance("krysztaly"));
            Assert.AreEqual(0, loaded.currencyBalances.Count);
            Assert.AreEqual(0, loaded.statueBanners.Count);
        }

        [Test]
        public void RoundTrip_ThroughSaveCodec()
        {
            var state = new PlayerState { tokens = 2 };
            state.AddBalance("krysztaly", 5);
            state.AddBalance("monety", 9);

            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(SaveCodec.Serialize(state), out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(2, loaded.tokens);
            Assert.AreEqual(5, loaded.GetBalance("krysztaly"));
            Assert.AreEqual(9, loaded.GetBalance("monety"));
        }
    }
}
