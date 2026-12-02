using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class SpecialItemEngineTests
    {
        private static SpecialItemConfig Config(string[] statues, params PoolEntrySnapshot[] entries)
        {
            var chest = new PullConfig("s1", "Statua", "Skrzynka", "", 0, 1, GuaranteeRule.Off, entries);
            return new SpecialItemConfig("klucz", "Złoty klucz", 1, statues, chest);
        }

        private static PoolEntrySnapshot Entry(string id, Rarity rarity, int weight)
        {
            return new PoolEntrySnapshot(id, id, rarity, 1, weight);
        }

        [Test]
        public void Use_ZuzywaPrzedmiotIDajeNagrode()
        {
            var state = new PlayerState();
            state.AddSpecial("klucz", 2);
            var cfg = Config(null, Entry("a", Rarity.Common, 1), Entry("b", Rarity.Legendary, 1));

            SpecialItemResult r = SpecialItemEngine.Use(state, cfg, "s1", new ScriptedRandom(1));

            Assert.IsTrue(r.Success);
            Assert.AreEqual("b", r.Outcomes[0].RewardId);
            Assert.AreEqual(1, state.GetSpecialAmount("klucz"));
            Assert.AreEqual(1, state.GetAmount("b"));
        }

        [Test]
        public void Use_WieleLosowan_DajeTyleNagrodIBezZmianySalda()
        {
            var state = new PlayerState();
            state.AddSpecial("klucz", 1);
            var chest = new PullConfig("s1", "Statua", "Skrzynka", "", 0, 1, GuaranteeRule.Off,
                new[] { Entry("a", Rarity.Common, 1), Entry("b", Rarity.Legendary, 1) });
            var cfg = new SpecialItemConfig("klucz", "Złoty klucz", 1, null, chest, 3);

            SpecialItemResult r = SpecialItemEngine.Use(state, cfg, "s1", new ScriptedRandom(0, 1, 0));

            Assert.IsTrue(r.Success);
            Assert.AreEqual(3, r.Outcomes.Count);
            Assert.AreEqual(0, state.GetSpecialAmount("klucz"));
            Assert.AreEqual(0, state.GetBalance(chest.CurrencyId));
        }

        [Test]
        public void Use_BrakPrzedmiotu_BladIBezZmian()
        {
            var state = new PlayerState();
            var rng = new ScriptedRandom();
            SpecialItemResult r = SpecialItemEngine.Use(state, Config(null, Entry("a", Rarity.Common, 1)), "s1", rng);
            Assert.IsFalse(r.Success);
            Assert.AreEqual(SpecialItemError.NotEnough, r.Error);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Use_NieakceptowanaStatua_BladPrzedmiotZostaje()
        {
            var state = new PlayerState();
            state.AddSpecial("klucz", 1);
            var cfg = Config(new[] { "inna" }, Entry("a", Rarity.Common, 1));
            SpecialItemResult r = SpecialItemEngine.Use(state, cfg, "s1", new ScriptedRandom());
            Assert.AreEqual(SpecialItemError.WrongStatue, r.Error);
            Assert.AreEqual(1, state.GetSpecialAmount("klucz"));
        }

        [Test]
        public void Use_PustaSkrzynka_BladPrzedmiotZostaje()
        {
            var state = new PlayerState();
            state.AddSpecial("klucz", 1);
            SpecialItemResult r = SpecialItemEngine.Use(state, Config(null), "s1", new ScriptedRandom());
            Assert.AreEqual(SpecialItemError.EmptyChest, r.Error);
            Assert.AreEqual(1, state.GetSpecialAmount("klucz"));
        }

        [Test]
        public void Use_PulaZSamymiZerowymiWagami_BladPrzedmiotZostaje()
        {
            var state = new PlayerState();
            state.AddSpecial("klucz", 1);
            SpecialItemResult r = SpecialItemEngine.Use(state, Config(null, Entry("a", Rarity.Common, 0)), "s1", new ScriptedRandom());
            Assert.IsFalse(r.Success);
            Assert.AreEqual(1, state.GetSpecialAmount("klucz"));
        }

        [Test]
        public void Use_NieUzywaGwarancjiAniKosztu()
        {
            var state = new PlayerState();
            state.AddSpecial("klucz", 1);
            state.tokens = 5;
            Assert.IsTrue(SpecialItemEngine.Use(state, Config(null, Entry("a", Rarity.Common, 1)), "s1", new ScriptedRandom(0)).Success);
            Assert.AreEqual(5, state.tokens);
            Assert.AreEqual(0, state.GetMisses("s1"));
        }
    }
}
