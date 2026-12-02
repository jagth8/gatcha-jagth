using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Wyszukiwarka w oknie edytora: bez polskich znaków i wielkości liter, kilka słów to „i”.
    public class SearchTextTests
    {
        [Test]
        public void Normalize_FoldsPolishLettersAndCase()
        {
            Assert.AreEqual("luska zolc zazolc", SearchText.Normalize("ŁUSKA Żółć zażółć"));
            Assert.AreEqual(string.Empty, SearchText.Normalize(null));
        }

        [Test]
        public void Matches_FindsWordWithoutPolishLetters()
        {
            Assert.IsTrue(SearchText.Matches("lusk", "Łuska Smoka"));
            Assert.IsTrue(SearchText.Matches("ŁUSKA", "luska smoka"));
        }

        [Test]
        public void Matches_EveryWordMustAppearSomewhere()
        {
            Assert.IsTrue(SearchText.Matches("smok lusk", "Łuska", "Potwór Smok"));
            Assert.IsFalse(SearchText.Matches("smok wilk", "Łuska", "Potwór Smok"));
        }

        [Test]
        public void Matches_EmptyQueryMatchesEverything()
        {
            Assert.IsTrue(SearchText.Matches(string.Empty, "cokolwiek"));
            Assert.IsTrue(SearchText.Matches("   ", "cokolwiek"));
            Assert.IsTrue(SearchText.Matches(null));
        }

        [Test]
        public void Matches_NullFieldsAreSkipped()
        {
            Assert.IsTrue(SearchText.Matches("smok", null, "Smok"));
            Assert.IsFalse(SearchText.Matches("smok", null, null));
        }
    }
}
