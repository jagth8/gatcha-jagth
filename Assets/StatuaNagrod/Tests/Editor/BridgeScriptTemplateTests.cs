using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Generator skryptu „połączenie z ekwipunkiem”: poprawna nazwa klasy i kompletny szablon.
    public class BridgeScriptTemplateTests
    {
        [Test]
        public void Sanitize_StripsPolishLetters()
        {
            Assert.AreEqual("MojaStatuaZolc", BridgeScriptTemplate.SanitizeIdentifier("moja statua żółć"));
        }

        [Test]
        public void Sanitize_DigitFirstGetsUnderscore()
        {
            Assert.AreEqual("_2Ekwipunek", BridgeScriptTemplate.SanitizeIdentifier("2 ekwipunek"));
        }

        [Test]
        public void Sanitize_EmptyUsesDefault()
        {
            Assert.AreEqual("StatuaPolaczenie", BridgeScriptTemplate.SanitizeIdentifier(string.Empty));
            Assert.AreEqual("StatuaPolaczenie", BridgeScriptTemplate.SanitizeIdentifier("   "));
            Assert.AreEqual("StatuaPolaczenie", BridgeScriptTemplate.SanitizeIdentifier(null));
            Assert.AreEqual("StatuaPolaczenie", BridgeScriptTemplate.SanitizeIdentifier("!!! ???"));
        }

        [Test]
        public void Sanitize_SpacesBecomePascalCase()
        {
            Assert.AreEqual("MojEkwipunekGry", BridgeScriptTemplate.SanitizeIdentifier("mój ekwipunek gry"));
            Assert.AreEqual("Ekwipunek_Gry", BridgeScriptTemplate.SanitizeIdentifier("Ekwipunek_Gry"));
        }

        [Test]
        public void Generate_ContainsClassNameAndNamespace()
        {
            string text = BridgeScriptTemplate.Generate("mój most", "MojaGra.Statuy");

            StringAssert.Contains("public sealed class MojMost : MonoBehaviour", text);
            StringAssert.Contains("namespace MojaGra.Statuy", text);
        }

        [Test]
        public void Generate_NoNamespaceWhenEmpty()
        {
            string text = BridgeScriptTemplate.Generate("Most", string.Empty);

            StringAssert.DoesNotContain("namespace ", text);
            StringAssert.Contains("public sealed class Most : MonoBehaviour", text);
        }

        [Test]
        public void Generate_SubscribesAndUnsubscribes()
        {
            string text = BridgeScriptTemplate.Generate("Most", null);

            StringAssert.Contains("StatueEvents.OnPullStarted += HandlePullStarted;", text);
            StringAssert.Contains("StatueEvents.OnPullStarted -= HandlePullStarted;", text);
        }

        [Test]
        public void Generate_HasInventoryMarkerAndCurrencyMethods()
        {
            string text = BridgeScriptTemplate.Generate("Most", null);

            StringAssert.Contains(BridgeScriptTemplate.InventoryMarker, text);
            StringAssert.Contains("OnRewardGranted(string rewardId, int amount)", text);
            StringAssert.Contains("public int GetCurrency(CurrencyDefinition currency)", text);
            StringAssert.Contains("public void AddCurrency(CurrencyDefinition currency, int amount)", text);
        }

        [Test]
        public void Generate_BracesBalanced()
        {
            foreach (string ns in new[] { string.Empty, "A.B" })
            {
                string text = BridgeScriptTemplate.Generate("Most", ns);
                int open = 0;
                int close = 0;
                foreach (char c in text)
                {
                    if (c == '{') open++;
                    if (c == '}') close++;
                }
                Assert.AreEqual(open, close, "namespace: '" + ns + "'");
            }
        }
    }
}
