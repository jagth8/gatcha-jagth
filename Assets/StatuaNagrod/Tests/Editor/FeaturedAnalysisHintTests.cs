using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class FeaturedAnalysisHintTests
    {
        private static PullConfig Config(params PoolEntrySnapshot[] entries)
        {
            var banner = new BannerRule("b", "Baner", new[] { "a" }, 50, Rarity.Rare, true);
            return new PullConfig("s", "Statua", "Pula", "", 1, 10, GuaranteeRule.Off, entries, null, null, "Poziom", banner);
        }

        [Test]
        public void IsTrivial_PulaTylkoZWyroznionych_True()
        {
            var cfg = Config(new PoolEntrySnapshot("a", "A", Rarity.Legendary, 1, 1));
            Assert.IsTrue(FeaturedAnalyzer.IsTrivial(cfg));
        }

        [Test]
        public void IsTrivial_PulaMieszana_False()
        {
            var cfg = Config(new PoolEntrySnapshot("a", "A", Rarity.Legendary, 1, 1),
                new PoolEntrySnapshot("b", "B", Rarity.Common, 1, 10));
            Assert.IsFalse(FeaturedAnalyzer.IsTrivial(cfg));
        }

        [Test]
        public void IsTrivial_ZwyklaNagrodaZWagaZero_NieLiczySie()
        {
            var cfg = Config(new PoolEntrySnapshot("a", "A", Rarity.Legendary, 1, 1),
                new PoolEntrySnapshot("b", "B", Rarity.Common, 1, 0));
            Assert.IsTrue(FeaturedAnalyzer.IsTrivial(cfg));
        }
    }
}
