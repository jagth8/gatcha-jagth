using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Odmiana „żeton” w napisach okna gracza: 1 żeton, 2 żetony, 5 żetonów.
    public class PolishTextTests
    {
        [TestCase(0, "0 żetonów")]
        [TestCase(1, "1 żeton")]
        [TestCase(2, "2 żetony")]
        [TestCase(3, "3 żetony")]
        [TestCase(4, "4 żetony")]
        [TestCase(5, "5 żetonów")]
        [TestCase(10, "10 żetonów")]
        [TestCase(11, "11 żetonów")]
        [TestCase(12, "12 żetonów")]
        [TestCase(13, "13 żetonów")]
        [TestCase(14, "14 żetonów")]
        [TestCase(21, "21 żetonów")]
        [TestCase(22, "22 żetony")]
        [TestCase(24, "24 żetony")]
        [TestCase(25, "25 żetonów")]
        [TestCase(100, "100 żetonów")]
        [TestCase(101, "101 żetonów")]
        [TestCase(102, "102 żetony")]
        [TestCase(112, "112 żetonów")]
        public void Tokens_UsesTheCorrectPolishForm(long count, string expected)
        {
            Assert.AreEqual(expected, PolishText.Tokens(count));
        }

        [Test]
        public void Materials_UsesPolishPlurals()
        {
            Assert.AreEqual("1 materiał", PolishText.Materials(1));
            Assert.AreEqual("3 materiały", PolishText.Materials(3));
            Assert.AreEqual("5 materiałów", PolishText.Materials(5));
            Assert.AreEqual("12 materiałów", PolishText.Materials(12));
        }

        [Test]
        public void Plural_WorksForOtherWords()
        {
            Assert.AreEqual("próba", PolishText.Plural(1, "próba", "próby", "prób"));
            Assert.AreEqual("próby", PolishText.Plural(3, "próba", "próby", "prób"));
            Assert.AreEqual("prób", PolishText.Plural(10, "próba", "próby", "prób"));
        }
    }
}
