using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class RaritySharesTests
    {
        [Test]
        public void Compute_SumujeDo100()
        {
            var entries = new List<PoolEntrySnapshot>
            {
                new PoolEntrySnapshot("a", "a", Rarity.Common, 1, 70),
                new PoolEntrySnapshot("b", "b", Rarity.Rare, 1, 20),
                new PoolEntrySnapshot("c", "c", Rarity.Legendary, 1, 10)
            };
            double[] shares = RarityShares.Compute(entries);
            Assert.AreEqual(70, shares[0], 1e-9);
            Assert.AreEqual(0, shares[1], 1e-9);
            Assert.AreEqual(20, shares[2], 1e-9);
            Assert.AreEqual(10, shares[3], 1e-9);
        }

        [Test]
        public void Compute_PustaPulaDajeZera()
        {
            double[] shares = RarityShares.Compute(new List<PoolEntrySnapshot>());
            Assert.AreEqual(0, shares[0] + shares[1] + shares[2] + shares[3], 1e-9);
        }

        [Test]
        public void TryToWeights_WagiOdwzorowujaProcenty()
        {
            // 2 pospolite (60%), 3 rzadkie (30%), 1 legendarna (10%)
            int[] w;
            string error;
            Assert.IsTrue(RarityShares.TryToWeights(new double[] { 60, 0, 30, 10 }, new[] { 2, 0, 3, 1 }, out w, out error), error);

            var entries = new List<PoolEntrySnapshot>
            {
                new PoolEntrySnapshot("a1", "a1", Rarity.Common, 1, w[0]),
                new PoolEntrySnapshot("a2", "a2", Rarity.Common, 1, w[0]),
                new PoolEntrySnapshot("r1", "r1", Rarity.Rare, 1, w[2]),
                new PoolEntrySnapshot("r2", "r2", Rarity.Rare, 1, w[2]),
                new PoolEntrySnapshot("r3", "r3", Rarity.Rare, 1, w[2]),
                new PoolEntrySnapshot("l", "l", Rarity.Legendary, 1, w[3])
            };
            double[] shares = RarityShares.Compute(entries);
            Assert.AreEqual(60, shares[0], 1e-9);
            Assert.AreEqual(30, shares[2], 1e-9);
            Assert.AreEqual(10, shares[3], 1e-9);
        }

        [Test]
        public void TryToWeights_OdrzucaProcentDlaRzadkosciBezNagrod()
        {
            int[] w;
            string error;
            Assert.IsFalse(RarityShares.TryToWeights(new double[] { 90, 0, 0, 10 }, new[] { 1, 0, 0, 0 }, out w, out error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryToWeights_OdrzucaSumeInnaNiz100()
        {
            int[] w;
            string error;
            Assert.IsFalse(RarityShares.TryToWeights(new double[] { 50, 0, 0, 10 }, new[] { 1, 0, 0, 1 }, out w, out error));
        }

        [Test]
        public void TryToWeights_OdrzucaNaNIUjemne()
        {
            int[] w;
            string error;
            Assert.IsFalse(RarityShares.TryToWeights(new double[] { double.NaN, 0, 0, 100 }, new[] { 1, 0, 0, 1 }, out w, out error));
            Assert.IsFalse(RarityShares.TryToWeights(new double[] { -10, 0, 0, 110 }, new[] { 1, 0, 0, 1 }, out w, out error));
        }
    }
}
