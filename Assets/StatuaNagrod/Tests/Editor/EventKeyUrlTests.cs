using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class EventKeyUrlTests
    {
        [TestCase("https://example.com/klucze.json", true)]
        [TestCase("http://localhost:8080/k.json", true)]
        [TestCase("http://127.0.0.1/k.json", true)]
        [TestCase("http://example.com/k.json", false)]
        [TestCase("ftp://example.com/k.json", false)]
        [TestCase("file:///C:/k.json", false)]
        [TestCase("example.com", false)]
        [TestCase("", false)]
        [TestCase("   ", false)]
        public void IsValid(string url, bool expected)
        {
            string error;
            Assert.AreEqual(expected, EventKeyUrl.IsValid(url, out error));
            if (!expected)
                Assert.IsNotEmpty(error);
        }
    }
}
