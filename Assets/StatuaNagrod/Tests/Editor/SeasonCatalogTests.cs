using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Katalog pór roku: wyszukiwanie po ID, nazwy, kolory i przechodzenie do następnej pory.
    public class SeasonCatalogTests
    {
        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private SeasonCatalog FourSeasons()
        {
            return assets.Catalog(
                assets.Season("A", "Wiosna", Color.green),
                assets.Season("B", "Lato", Color.yellow),
                assets.Season("C", "Jesień", Color.red),
                assets.Season("D", "Zima", Color.blue));
        }

        // --- Wyszukiwanie ---

        [Test]
        public void FindById_ReturnsTheMatchingSeason()
        {
            SeasonCatalog catalog = FourSeasons();

            SeasonDefinition season = catalog.FindById("C");

            Assert.IsNotNull(season);
            Assert.AreEqual("Jesień", season.DisplayName);
        }

        [TestCase("Z")]
        [TestCase("a")]
        [TestCase("")]
        [TestCase(null)]
        public void FindById_UnknownOrEmpty_ReturnsNull(string id)
        {
            Assert.IsNull(FourSeasons().FindById(id));
        }

        [Test]
        public void FindById_SkipsMissingEntriesAndSeasonsWithoutId()
        {
            SeasonCatalog catalog = assets.Catalog(
                null,
                assets.Season(string.Empty, "Bez ID", Color.white),
                assets.Season("B", "Lato", Color.yellow));

            Assert.AreEqual("Lato", catalog.FindById("B").DisplayName);
            Assert.IsNull(catalog.FindById(string.Empty));
        }

        [Test]
        public void FindById_DuplicateIds_ReturnsTheFirst()
        {
            SeasonCatalog catalog = assets.Catalog(
                assets.Season("A", "Pierwsza", Color.white),
                assets.Season("A", "Druga", Color.black));

            Assert.AreEqual("Pierwsza", catalog.FindById("A").DisplayName);
        }

        [Test]
        public void Contains_ReflectsFindById()
        {
            SeasonCatalog catalog = FourSeasons();

            Assert.IsTrue(catalog.Contains("D"));
            Assert.IsFalse(catalog.Contains("Q"));
        }

        // --- Nazwy i kolory ---

        [Test]
        public void NameOf_KnownSeason_ReturnsItsName()
        {
            Assert.AreEqual("Zima", FourSeasons().NameOf("D"));
        }

        [Test]
        public void NameOf_UnknownId_ReturnsTheIdItself()
        {
            Assert.AreEqual("Q", FourSeasons().NameOf("Q"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void NameOf_Empty_ReturnsEmptyText(string id)
        {
            Assert.AreEqual(string.Empty, FourSeasons().NameOf(id));
        }

        [Test]
        public void ColorOf_KnownSeason_ReturnsItsColor_ElseFallback()
        {
            SeasonCatalog catalog = FourSeasons();

            Assert.AreEqual(Color.red, catalog.ColorOf("C", Color.gray));
            Assert.AreEqual(Color.gray, catalog.ColorOf("Q", Color.gray));
            Assert.AreEqual(Color.gray, catalog.ColorOf(string.Empty, Color.gray));
        }

        // --- Lista ID ---

        [Test]
        public void Ids_AreInOrderWithoutEmptyAndDuplicates()
        {
            SeasonCatalog catalog = assets.Catalog(
                assets.Season("B", "Lato", Color.yellow),
                null,
                assets.Season(string.Empty, "Bez ID", Color.white),
                assets.Season("A", "Wiosna", Color.green),
                assets.Season("B", "Lato 2", Color.yellow));

            CollectionAssert.AreEqual(new[] { "B", "A" }, catalog.Ids());
        }

        // --- Następna pora ---

        [TestCase("A", "B")]
        [TestCase("B", "C")]
        [TestCase("C", "D")]
        public void NextId_GoesToTheFollowingSeason(string current, string expected)
        {
            Assert.AreEqual(expected, FourSeasons().NextId(current));
        }

        [Test]
        public void NextId_AfterTheLast_WrapsToTheFirst()
        {
            Assert.AreEqual("A", FourSeasons().NextId("D"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Q")]
        public void NextId_EmptyOrUnknown_StartsFromTheFirst(string current)
        {
            Assert.AreEqual("A", FourSeasons().NextId(current));
        }

        [Test]
        public void NextId_EmptyCatalog_ReturnsEmptyText()
        {
            Assert.AreEqual(string.Empty, assets.Catalog().NextId("A"));
        }

        [Test]
        public void NextId_SingleSeason_StaysOnIt()
        {
            SeasonCatalog catalog = assets.Catalog(assets.Season("A", "Jedyna", Color.white));

            Assert.AreEqual("A", catalog.NextId("A"));
        }

        [Test]
        public void NextId_FourStepsFromTheFirst_ComesBackToIt()
        {
            SeasonCatalog catalog = FourSeasons();
            string id = "A";

            for (int i = 0; i < 4; i++)
                id = catalog.NextId(id);

            Assert.AreEqual("A", id);
        }
    }
}
