using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;

namespace StatuaNagrod.EditorTools
{
    public enum EditorLanguage
    {
        Polish = 0,
        English = 1,
        Japanese = 2
    }

    // Języki narzędzia (okna edytora). Wybór pamięta EditorPrefs (na tym komputerze, nie w projekcie).
    // Kluczem tłumaczenia jest polski tekst dokładnie tak, jak stoi w kodzie: Loc.T("Pula").
    // Brak wpisu w tabeli = tekst zostaje po polsku, więc pominięte tłumaczenie niczego nie psuje.
    // Tabele leżą w klasach LocTexts* (Editor/Localization/LocTexts*.cs); Loc znajduje je sam, bez rejestracji.
    public static class Loc
    {
        private const string PrefKey = "StatuaNagrod.EditorLanguage";

        // [0] = angielski, [1] = japoński.
        private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
        private static readonly List<string> conflicts = new List<string>();
        private static bool tableReady;
        private static bool languageReady;
        private static EditorLanguage current;

        public static event Action LanguageChanged;

        public static EditorLanguage Current
        {
            get
            {
                if (!languageReady)
                {
                    int saved = EditorPrefs.GetInt(PrefKey, (int)EditorLanguage.Polish);
                    current = Enum.IsDefined(typeof(EditorLanguage), saved) ? (EditorLanguage)saved : EditorLanguage.Polish;
                    languageReady = true;
                }
                return current;
            }
            set
            {
                if (languageReady && current == value)
                    return;

                current = value;
                languageReady = true;
                EditorPrefs.SetInt(PrefKey, (int)value);
                if (LanguageChanged != null)
                    LanguageChanged();
            }
        }

        // Nazwy języków zawsze we własnym języku, żeby dało się je odczytać po pomyłkowym przełączeniu.
        public static string NameOf(EditorLanguage language)
        {
            switch (language)
            {
                case EditorLanguage.English: return "English";
                case EditorLanguage.Japanese: return "日本語";
                default: return "Polski";
            }
        }

        public static string T(string polish)
        {
            return T(polish, Current);
        }

        public static string T(string polish, EditorLanguage language)
        {
            if (string.IsNullOrEmpty(polish) || language == EditorLanguage.Polish)
                return polish;

            EnsureTable();
            string[] entry;
            if (!table.TryGetValue(polish, out entry))
                return polish;

            string text = language == EditorLanguage.English ? entry[0] : entry[1];
            return string.IsNullOrEmpty(text) ? polish : text;
        }

        // Szablon z {0}, {1}… tłumaczy się jako całość, bo szyk zdania w innym języku bywa inny.
        public static string F(string polishFormat, params object[] args)
        {
            string format = T(polishFormat);
            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return string.Format(polishFormat, args);
            }
        }

        // Dla testów i diagnostyki.
        public static bool HasEntry(string polish)
        {
            EnsureTable();
            return table.ContainsKey(polish);
        }

        public static IReadOnlyDictionary<string, string[]> Entries
        {
            get
            {
                EnsureTable();
                return table;
            }
        }

        public static IReadOnlyList<string> Conflicts
        {
            get
            {
                EnsureTable();
                return conflicts;
            }
        }

        private static void EnsureTable()
        {
            if (tableReady)
                return;

            tableReady = true;
            foreach (Type type in typeof(Loc).Assembly.GetTypes())
            {
                if (!type.IsAbstract || !type.IsSealed || !type.Name.StartsWith("LocTexts", StringComparison.Ordinal))
                    continue;

                MethodInfo fill = type.GetMethod("Fill", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                    null, new[] { typeof(Action<string, string, string>) }, null);
                if (fill != null)
                    fill.Invoke(null, new object[] { new Action<string, string, string>(Add) });
            }
        }

        private static void Add(string polish, string english, string japanese)
        {
            string[] existing;
            if (table.TryGetValue(polish, out existing))
            {
                if (existing[0] != english || existing[1] != japanese)
                    conflicts.Add(polish);
                return;
            }
            table[polish] = new[] { english, japanese };
        }
    }
}
