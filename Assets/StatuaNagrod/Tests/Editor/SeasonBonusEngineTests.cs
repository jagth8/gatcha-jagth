using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class SeasonBonusEngineTests
    {
        private static BonusDropSnapshot Drop(string id, int amount, double chance)
        {
            return new BonusDropSnapshot(id, id, Rarity.Rare, amount, chance);
        }

        [Test]
        public void PustaLista_NieZuzywaLosowania()
        {
            var state = new PlayerState();
            var rng = new ScriptedRandom();
            List<PullOutcome> r = SeasonBonusEngine.Roll(state, new BonusDropSnapshot[0], 3, rng, 1);
            Assert.AreEqual(0, r.Count);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void ZeroProb_NieZuzywaLosowania()
        {
            var state = new PlayerState();
            var rng = new ScriptedRandom();
            List<PullOutcome> r = SeasonBonusEngine.Roll(state, new[] { Drop("x", 1, 100) }, 0, rng, 1);
            Assert.AreEqual(0, r.Count);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Szansa100_ZawszeDaje_BezLosowania()
        {
            var state = new PlayerState();
            var rng = new ScriptedRandom();
            List<PullOutcome> r = SeasonBonusEngine.Roll(state, new[] { Drop("x", 2, 100) }, 3, rng, 1);
            Assert.AreEqual(3, r.Count);
            Assert.AreEqual(6, state.GetAmount("x"));
            Assert.IsTrue(r[0].IsBonus);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Szansa0_NigdyNieDaje_BezLosowania()
        {
            var state = new PlayerState();
            var rng = new ScriptedRandom();
            List<PullOutcome> r = SeasonBonusEngine.Roll(state, new[] { Drop("x", 1, 0) }, 5, rng, 1);
            Assert.AreEqual(0, r.Count);
            Assert.AreEqual(0, state.GetAmount("x"));
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void SzansaPosrednia_RzutPonizejProguDaje_PowyzejNie()
        {
            var state = new PlayerState();
            // 25 % = prog 25000: rzut 24999 trafia, 25000 nie.
            var rng = new ScriptedRandom(24999, 25000);
            List<PullOutcome> r = SeasonBonusEngine.Roll(state, new[] { Drop("x", 1, 25) }, 2, rng, 1);
            Assert.AreEqual(1, r.Count);
            Assert.AreEqual(1, state.GetAmount("x"));
            Assert.AreEqual(2, rng.Calls);
        }

        [Test]
        public void NumeracjaProb_ZaczynaSieOdFirstIndex()
        {
            var state = new PlayerState();
            List<PullOutcome> r = SeasonBonusEngine.Roll(state, new[] { Drop("x", 1, 100), Drop("y", 1, 100) }, 1, new ScriptedRandom(), 4);
            Assert.AreEqual(4, r[0].Index);
            Assert.AreEqual(5, r[1].Index);
        }

        [Test]
        public void Sesja_DokladaBonusyDoWynikow()
        {
            var state = new PlayerState();
            state.AddBalance(string.Empty, 10);
            var cfg = new PullConfig("s1", "Statua", "Pula", "", 1, 1, GuaranteeRule.Off,
                new[] { TestData.Entry("a", Rarity.Common, 1, 1) });
            var session = new StatueSession(state, cfg, new ScriptedRandom(0));
            session.SetBonuses(new[] { Drop("bonus", 3, 100) });

            SessionPullResult r = session.Pull(1, 0);

            Assert.IsTrue(r.Success);
            Assert.AreEqual(2, r.Outcomes.Count);
            Assert.IsFalse(r.Outcomes[0].IsBonus);
            Assert.IsTrue(r.Outcomes[1].IsBonus);
            Assert.AreEqual(3, state.GetAmount("bonus"));
        }

        [Test]
        public void Sesja_BezBonusow_NieZmieniaWynikow()
        {
            var state = new PlayerState();
            state.AddBalance(string.Empty, 10);
            var cfg = new PullConfig("s1", "Statua", "Pula", "", 1, 1, GuaranteeRule.Off,
                new[] { TestData.Entry("a", Rarity.Common, 1, 1) });
            var session = new StatueSession(state, cfg, new ScriptedRandom(0));

            SessionPullResult r = session.Pull(1, 0);

            Assert.AreEqual(1, r.Outcomes.Count);
        }
    }
}
