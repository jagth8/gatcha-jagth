using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using StatuaNagrod.EditorTools;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Pilnują tłumaczeń narzędzia (Loc): każdy tekst opakowany w Loc.T / Loc.F ma wpis po angielsku i japońsku,
    // szablony {0} zgadzają się we wszystkich językach, a brak wpisu zostawia tekst po polsku.
    public class LocalizationTests
    {
        private EditorLanguage savedLanguage;

        [SetUp]
        public void SetUp()
        {
            savedLanguage = Loc.Current;
        }

        [TearDown]
        public void TearDown()
        {
            Loc.Current = savedLanguage;
        }

        private static readonly Regex CallPattern = new Regex("Loc\\.[TF]\\(\\s*\"((?:[^\"\\\\\\n]|\\\\.)*)\"", RegexOptions.Compiled);
        private static readonly Regex TextsPattern = new Regex("Texts\\.[TF]\\(\\s*\"((?:[^\"\\\\\\n]|\\\\.)*)\"", RegexOptions.Compiled);
        private static readonly Regex PlaceholderPattern = new Regex("\\{\\d+\\}", RegexOptions.Compiled);

        private static string Unescape(string literal)
        {
            return literal.Replace("\\\"", "\"").Replace("\\n", "\n").Replace("\\\\", "\\");
        }

        private static string EditorSourceFolder()
        {
            foreach (string file in Directory.GetFiles(Application.dataPath, "StatuaNagrod.Editor.asmdef", SearchOption.AllDirectories))
                return Path.GetDirectoryName(file);

            Assert.Fail("Nie znaleziono pliku StatuaNagrod.Editor.asmdef pod Assets.");
            return null;
        }

        private static List<string> PlaceholdersOf(string text)
        {
            var found = new List<string>();
            foreach (Match match in PlaceholderPattern.Matches(text))
                found.Add(match.Value);
            found.Sort(StringComparer.Ordinal);
            return found;
        }

        [Test]
        public void EveryLocalizedLiteralInEditorSourcesHasTranslation()
        {
            var missing = new List<string>();
            foreach (string file in Directory.GetFiles(EditorSourceFolder(), "*.cs", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file).StartsWith("LocTexts", StringComparison.Ordinal))
                    continue;

                string source = File.ReadAllText(file);
                foreach (Match match in CallPattern.Matches(source))
                {
                    string key = Unescape(match.Groups[1].Value);
                    if (!Loc.HasEntry(key))
                        missing.Add(Path.GetFileName(file) + ": " + key);
                }
            }

            Assert.IsEmpty(missing, "Brak tłumaczenia dla:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryTextsLiteralInRuntimeSourcesHasTranslation()
        {
            string addonFolder = Path.GetDirectoryName(EditorSourceFolder());
            var missing = new List<string>();
            foreach (string folder in new[] { "Runtime", "Gameplay", "Demo" })
            {
                string path = Path.Combine(addonFolder, folder);
                if (!Directory.Exists(path))
                    continue;

                foreach (string file in Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories))
                {
                    // Texts.cs ma przykłady w komentarzu.
                    if (Path.GetFileName(file) == "Texts.cs")
                        continue;

                    string source = File.ReadAllText(file);
                    foreach (Match match in TextsPattern.Matches(source))
                    {
                        string key = Unescape(match.Groups[1].Value);
                        if (!Loc.HasEntry(key) && !RuntimeTextTable.Entries.ContainsKey(key))
                            missing.Add(Path.GetFileName(file) + ": " + key);
                    }
                }
            }

            Assert.IsEmpty(missing, "Brak tłumaczenia dla:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryEntryHasEnglishAndJapanese()
        {
            foreach (KeyValuePair<string, string[]> entry in Loc.Entries)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value[0]), "Brak angielskiego: " + entry.Key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value[1]), "Brak japońskiego: " + entry.Key);
            }
        }

        [Test]
        public void PlaceholdersMatchInAllLanguages()
        {
            foreach (KeyValuePair<string, string[]> entry in Loc.Entries)
            {
                List<string> polish = PlaceholdersOf(entry.Key);
                CollectionAssert.AreEqual(polish, PlaceholdersOf(entry.Value[0]), "Angielski: " + entry.Key);
                CollectionAssert.AreEqual(polish, PlaceholdersOf(entry.Value[1]), "Japoński: " + entry.Key);
            }
        }

        [Test]
        public void NoConflictingDuplicateEntries()
        {
            Assert.IsEmpty(Loc.Conflicts, "Ten sam polski tekst ma dwa różne tłumaczenia:\n" + string.Join("\n", Loc.Conflicts));
        }

        [Test]
        public void PolishReturnsTextUnchanged()
        {
            Loc.Current = EditorLanguage.Polish;
            Assert.AreEqual("Pula", Loc.T("Pula"));
        }

        [Test]
        public void EnglishAndJapaneseUseTheTable()
        {
            Assert.AreEqual("Pool", Loc.T("Pula", EditorLanguage.English));
            Assert.AreEqual("プール", Loc.T("Pula", EditorLanguage.Japanese));
        }

        [Test]
        public void UnknownTextFallsBackToPolish()
        {
            const string unknown = "Tego tekstu nie ma w żadnej tabeli 123";
            Assert.AreEqual(unknown, Loc.T(unknown, EditorLanguage.English));
            Assert.AreEqual(unknown, Loc.T(unknown, EditorLanguage.Japanese));
        }

        [Test]
        public void NullAndEmptyAreReturnedAsIs()
        {
            Assert.IsNull(Loc.T(null, EditorLanguage.English));
            Assert.AreEqual(string.Empty, Loc.T(string.Empty, EditorLanguage.Japanese));
        }

        [Test]
        public void FormatUsesTheTranslatedTemplate()
        {
            Loc.Current = EditorLanguage.English;
            Assert.AreEqual("Materials of this statue: Ognik", Loc.F("Materiały tej statuy: {0}", "Ognik"));

            Loc.Current = EditorLanguage.Polish;
            Assert.AreEqual("Materiały tej statuy: Ognik", Loc.F("Materiały tej statuy: {0}", "Ognik"));
        }

        [Test]
        public void ChangingLanguageRaisesEventOnlyOnChange()
        {
            Loc.Current = EditorLanguage.Polish;
            int raised = 0;
            Action handler = () => raised++;
            Loc.LanguageChanged += handler;
            try
            {
                Loc.Current = EditorLanguage.Polish;
                Assert.AreEqual(0, raised);
                Loc.Current = EditorLanguage.Japanese;
                Assert.AreEqual(1, raised);
            }
            finally
            {
                Loc.LanguageChanged -= handler;
            }
        }

        [Test]
        public void RarityNamesAreTranslated()
        {
            Assert.AreEqual("rare", Loc.T(RarityLabels.Polish(Rarity.Rare), EditorLanguage.English));
            Assert.AreEqual("レア", Loc.T(RarityLabels.Polish(Rarity.Rare), EditorLanguage.Japanese));
        }
    }
}
