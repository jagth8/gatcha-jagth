using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Tłumaczenia okna gracza (polski, angielski, japoński): wybór języka, szablony i odmiana.
    public class RuntimeTextsTests
    {
        private Func<string, string> savedTranslator;
        private TextLanguage savedLanguage;

        [SetUp]
        public void SetUp()
        {
            savedTranslator = Texts.Translator;
            savedLanguage = RuntimeTexts.Current;
            Texts.Translator = null;
            RuntimeTexts.Current = TextLanguage.Polish;
        }

        [TearDown]
        public void TearDown()
        {
            Texts.Translator = savedTranslator;
            RuntimeTexts.Current = savedLanguage;
        }

        [Test]
        public void Polish_LeavesTextsUnchanged()
        {
            Assert.AreEqual("Wróć", Texts.T("Wróć"));
            Assert.AreEqual("Pula: Wiosna", Texts.F("Pula: {0}", "Wiosna"));
        }

        [Test]
        public void English_TranslatesButtonsAndTemplates()
        {
            RuntimeTexts.Current = TextLanguage.English;
            Assert.AreEqual("Back", Texts.T("Wróć"));
            Assert.AreEqual("Pool: Wiosna", Texts.F("Pula: {0}", "Wiosna"));
        }

        [Test]
        public void Japanese_TranslatesButtonsAndTemplates()
        {
            RuntimeTexts.Current = TextLanguage.Japanese;
            Assert.AreEqual("戻る", Texts.T("Wróć"));
            Assert.AreEqual("プール: Wiosna", Texts.F("Pula: {0}", "Wiosna"));
        }

        [Test]
        public void UnknownText_StaysAsIs()
        {
            RuntimeTexts.Current = TextLanguage.English;
            Assert.AreEqual("Nazwa własna potwora", Texts.T("Nazwa własna potwora"));
        }

        [Test]
        public void Tokens_UsesEnglishAndJapaneseForms()
        {
            RuntimeTexts.Current = TextLanguage.English;
            Assert.AreEqual("1 token", PolishText.Tokens(1));
            Assert.AreEqual("2 tokens", PolishText.Tokens(2));
            Assert.AreEqual("5 tokens", PolishText.Tokens(5));
            RuntimeTexts.Current = TextLanguage.Japanese;
            Assert.AreEqual("3 トークン", PolishText.Tokens(3));
        }

        [Test]
        public void Rarity_IsTranslated()
        {
            RuntimeTexts.Current = TextLanguage.English;
            Assert.AreEqual("legendary", RarityLabels.Polish(Rarity.Legendary));
        }

        [Test]
        public void Add_OverridesOrExtendsTheTable()
        {
            RuntimeTexts.Current = TextLanguage.English;
            RuntimeTexts.Add("Moja waluta", "My currency", "私の通貨");
            Assert.AreEqual("My currency", Texts.T("Moja waluta"));
        }

        [Test]
        public void LanguageCodes_RoundTrip()
        {
            Assert.AreEqual(TextLanguage.English, RuntimeTexts.FromCode("en"));
            Assert.AreEqual(TextLanguage.Japanese, RuntimeTexts.FromCode("ja-JP"));
            Assert.AreEqual(TextLanguage.Polish, RuntimeTexts.FromCode("xx"));
            Assert.AreEqual("ja", RuntimeTexts.Code(TextLanguage.Japanese));
        }

        [Test]
        public void EveryTemplateKeepsItsPlaceholders()
        {
            var bad = new List<string>();
            foreach (KeyValuePair<string, string[]> pair in RuntimeTextTable.Entries)
            {
                string expected = Placeholders(pair.Key);
                for (int i = 0; i < pair.Value.Length; i++)
                {
                    if (string.IsNullOrEmpty(pair.Value[i]))
                        bad.Add("(pusty) " + pair.Key);
                    else if (Placeholders(pair.Value[i]) != expected)
                        bad.Add(pair.Key + " → " + pair.Value[i]);
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        private static string Placeholders(string text)
        {
            var found = new SortedSet<string>();
            foreach (Match m in Regex.Matches(text, @"\{\d+\}"))
                found.Add(m.Value);
            return string.Join(",", found);
        }
    }
}
